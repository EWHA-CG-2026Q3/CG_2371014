using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

// S22 실습(Spline Animate, 선분 위의 t 지점, De Casteljau 곡선)을 담은 씬을 만들어 주는 에디터 스크립트.
// 메뉴: CG > S23 > Build S22 Practice Scene  (배치 모드: -executeMethod S23_BuildS22Practice.Build)
public static class S23_BuildS22Practice
{
    const string PavilionPrefab = "Assets/ThirdParty/Pavilion/Prefabs/Pavilion.prefab";
    const string GroundPrefab   = "Assets/ThirdParty/Pavilion/Prefabs/Plane_Ground.prefab";
    const string ScenePath      = "Assets/S23/S23_S22Practice.unity";

    [MenuItem("CG/S23/Build S22 Practice Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var ground = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefab));
        Bounds gb = new Bounds(ground.transform.position, Vector3.one);
        foreach (var r in ground.GetComponentsInChildren<Renderer>(true)) gb.Encapsulate(r.bounds);
        Debug.Log("[S22] ground bounds " + gb + " / pavilion " );
        var pavilion = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PavilionPrefab));
        Bounds all = new Bounds(pavilion.transform.position, Vector3.one);
        foreach (var r in pavilion.GetComponentsInChildren<Renderer>(true)) all.Encapsulate(r.bounds);
        Vector3 c = all.center;
        float baseY = all.min.y;
        float rad = Mathf.Max(all.extents.x, all.extents.z);

        // ── 실습 1: Spline을 따라 물체와 카메라 움직이기 ──────
        // 물체 경로: knot 6개, 높낮이가 있는 닫힌 고리 (파빌리온 둘레)
        var moverPath = MakeLoop("Spline_Mover", c, rad + 2.0f, baseY + 1.0f, 1.2f, 6, 0f);
        var mover = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mover.name = "Mover";
        mover.transform.localScale = Vector3.one * 0.6f;
        Object.DestroyImmediate(mover.GetComponent<Collider>());
        AddAnimate(mover, moverPath, 20f, SplineAnimate.AlignmentMode.SplineElement);

        // 카메라 경로: 물체 경로보다 크고 높은 고리. 카메라는 늘 Mover를 바라봄
        var shotPath = MakeLoop("Spline_Shot", c, rad + 7.0f, baseY + 4.0f, 1.5f, 6, 0.5f);
        var cam = Camera.main;
        cam.name = "ShotCamera";
        AddAnimate(cam.gameObject, shotPath, 30f, SplineAnimate.AlignmentMode.None);
        var look = cam.gameObject.AddComponent<S22_LookAtTarget>();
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

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[S22] scene saved: " + ScenePath);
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
    }
}
