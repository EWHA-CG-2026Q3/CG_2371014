using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

// S22 실습(Spline Animate, 선분 위의 t 지점, De Casteljau 곡선)을 S23 씬에 추가해 주는 에디터 스크립트.
// S23_BuildScene.Build()가 호출함 (S22 실습이 S23 과제에 포함되므로 한 씬에 합침)
public static class S23_S22Parts
{
    // all: 파빌리온 전체 bounds, gb: 바닥판 bounds
    public static void AddTo(Bounds all, Bounds gb)
    {
        Vector3 c = all.center;
        float baseY = all.min.y;
        float rad = Mathf.Max(all.extents.x, all.extents.z);

        // ── 실습 1: Spline을 따라 물체와 카메라 움직이기 ──────
        // 물체 경로: knot 6개, 높낮이가 있는 닫힌 고리 (파빌리온 둘레)
        var moverPath = MakeLoop("Spline_Mover", c, rad + 2.0f, baseY + 2.2f, 0.8f, 6, 0f);
        var mover = MakeWhaleMover();
        AddAnimate(mover, moverPath, 20f, SplineAnimate.AlignmentMode.SplineElement);

        // 카메라 경로: 물체 경로보다 크고 높은 고리. 카메라는 늘 Mover를 바라봄
        var shotPath = MakeLoop("Spline_Shot", c, rad + 7.0f, baseY + 5.0f, 1.5f, 6, 0.5f);
        // Main Camera는 정지 화면(스크린샷)용으로 두고, 움직이는 ShotCamera를 따로 둠 (depth가 높아 Play 때 이 카메라가 보임)
        // 정지 화면이 필요하면 ShotCamera를 비활성화
        var camGo = new GameObject("ShotCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.depth = 1;
        AddAnimate(camGo, shotPath, 30f, SplineAnimate.AlignmentMode.None);
        var look = camGo.AddComponent<S22_LookAtTarget>();
        look.target = mover.transform;

        // ── 실습 2: 선분 위의 t 지점 (S22_Line) ──────────────
        Vector3 lineBase = new Vector3(gb.min.x + 2f, baseY + 0.8f, gb.min.z + 3f);   // 바닥 모서리 안쪽
        var a = Marker("A", lineBase + new Vector3(0, 0, 0), 0.3f);
        var b = Marker("B", lineBase + new Vector3(4, 0, 0), 0.3f);
        var m = Marker("Marker", lineBase + new Vector3(1, 0, 0), 0.22f);
        var lineGo = new GameObject("Line");
        var lr = lineGo.AddComponent<LineRenderer>();
        var line = lineGo.AddComponent<S22_Line>();
        line.pointA = a.transform; line.pointB = b.transform; line.marker = m.transform;
        line.t = 0.25f;

        // ── 실습 3: 제어점 4개(A, G1, G2, B)의 S자 곡선 (S22_Curve_Finish) ──
        Vector3 cb = new Vector3(gb.min.x + 2f, baseY + 0.3f, gb.min.z + 7f);
        var ca  = Marker("Curve_A",  cb + new Vector3(0, 0.5f, 0), 0.3f);
        var cg1 = Marker("Curve_G1", cb + new Vector3(0, 4.0f, 0), 0.25f, true);
        var cg2 = Marker("Curve_G2", cb + new Vector3(4, 0.0f, 0), 0.25f, true);
        var cbb = Marker("Curve_B",  cb + new Vector3(4, 3.5f, 0), 0.3f);
        var cm  = Marker("Curve_Marker", cb, 0.22f);
        var curveGo = new GameObject("Curve");
        curveGo.AddComponent<LineRenderer>();
        var curve = curveGo.AddComponent<S22_Curve_Finish>();
        curve.points = new[] { ca.transform, cg1.transform, cg2.transform, cbb.transform };
        curve.marker = cm.transform;
        curve.segments = 32;
        curve.t = 0.25f;

    }

    const string WhaleFbx = "Assets/ThirdParty/Models/smeerws_2018-03-03_09-02-26wal.fbx";

    // Mover: 빈 GameObject(Spline Animate가 움직임) 아래에 고래를 자식으로 둠.
    // 고래의 머리가 Mover의 앞쪽(+Z)을 향하게 돌려 두어서, Align To: Spline Element일 때 나아가는 쪽을 보게 함
    static GameObject MakeWhaleMover()
    {
        var mover = new GameObject("Mover");
        var whale = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WhaleFbx));
        whale.name = "Whale";
        // FBX는 꼬리를 위로 세워 두어서 눕힌 뒤(머리 -X 쪽), 머리가 +Z를 향하게 돌림
        whale.transform.rotation = Quaternion.Euler(0, 90f, 0) * Quaternion.AngleAxis(-90f, Vector3.right) * Quaternion.Euler(0, 0, -90f);
        var rs = whale.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        whale.transform.localScale *= 1.0f / Mathf.Max(0.0001f, b.size.y);          // 키 약 1m
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        whale.transform.position += mover.transform.position - b.center;             // 고래의 중심이 Mover 위치에 오게
        whale.transform.SetParent(mover.transform, true);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/S23/S23_Shader/Mat_S23_ToonOutlineVertexColor.mat");
        foreach (var r in rs) r.sharedMaterials = new[] { mat };
        return mover;
    }

    static GameObject Marker(string name, Vector3 pos, float size, bool cube = false)
    {
        var g = GameObject.CreatePrimitive(cube ? PrimitiveType.Cube : PrimitiveType.Sphere);
        g.name = name;
        g.transform.position = pos;
        g.transform.localScale = Vector3.one * size;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // 중심 center 둘레를 도는 닫힌 Spline. 반지름은 radius, 높이는 height±wave로 오르내림
    static SplineContainer MakeLoop(string name, Vector3 center, float radius, float height, float wave, int knots, float phase)
    {
        var go = new GameObject(name);
        var sc = go.AddComponent<SplineContainer>();
        var sp = sc.Spline;
        sp.Clear();
        for (int i = 0; i < knots; i++)
        {
            float ang = (i / (float)knots + phase / knots) * Mathf.PI * 2f;
            float rr = radius * (1f + 0.12f * Mathf.Sin(i * 2.3f));   // 모양이 너무 동그랗지 않게 흔들어 줌
            float y = height + wave * Mathf.Sin(i * 1.7f);
            sp.Add(new BezierKnot(new float3(center.x + Mathf.Cos(ang) * rr, y, center.z + Mathf.Sin(ang) * rr)), TangentMode.AutoSmooth);
        }
        sp.Closed = true;
        return sc;
    }

    static void AddAnimate(GameObject go, SplineContainer path, float duration, SplineAnimate.AlignmentMode align)
    {
        var anim = go.AddComponent<SplineAnimate>();
        anim.Container = path;
        anim.PlayOnAwake = true;
        anim.Loop = SplineAnimate.LoopMode.Loop;
        anim.AnimationMethod = SplineAnimate.Method.Time;
        anim.Duration = duration;
        anim.Easing = SplineAnimate.EasingMode.EaseInOut;
        anim.Alignment = align;
        anim.ObjectForwardAxis = SplineComponent.AlignAxis.ZAxis;   // 물체의 앞쪽(+Z)이 Spline이 나아가는 쪽
        anim.ObjectUpAxis = SplineComponent.AlignAxis.YAxis;

        // Play 첫 프레임에 원점(정자 한가운데)에서 튀지 않도록, 미리 Spline 시작점에 놓아 둠
        go.transform.position = path.EvaluatePosition(0f);
        if (align != SplineAnimate.AlignmentMode.None)
            go.transform.rotation = Quaternion.LookRotation((Vector3)path.EvaluateTangent(0f), Vector3.up);
    }
}
