using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using EditorMeshUtility = UnityEditor.ProBuilder.EditorMeshUtility;

// S26 실습 씬 두 개를 ProBuilder API로 만들어 주는 에디터 스크립트.
// 수업에서 마우스로 하는 편집(Extrude, Collapse, Weld, Bevel, Fill Hole, ...)을 같은 순서의 함수 호출로 옮김
//   Assets/S26/S26_ProBuilder.unity : 피라미드, 다이아몬드, 집, 컵
//   Assets/S26/S26_Landscape.unity  : S25 장면의 화로를 ProBuilder 화로로 바꾸고 상에 네 물체를 올림
// 메뉴: CG > S26 > ...  (배치 모드: -executeMethod S26_BuildScene.BuildAll)
public static class S26_BuildScene
{
    const string PracticeScene  = "Assets/S26/S26_ProBuilder.unity";
    const string SourceScene    = "Assets/S25/S25.unity";
    const string LandscapeScene = "Assets/S26/S26_Landscape.unity";
    const string MetalMat       = "Assets/S14/Materials/Mat_S14_FireBowl.mat";   // 기존 화로의 금속(녹) 재질
    const string FlowMat        = "Assets/S13/S13_Pavilion/Mat_S13_SG_Flow.mat";
    const float  Eps = 0.0005f;
    const float  FloorY = 0.088f;   // 화로 안쪽 바닥의 높이 (화로 pivot 기준)

    [MenuItem("CG/S26/Build All")]
    public static void BuildAll()
    {
        BuildPractice();
        BuildLandscape();
    }

    [MenuItem("CG/S26/Build ProBuilder Scene")]
    public static void BuildPractice()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // y는 네 물체의 바닥이 모두 0에 놓이도록 정함
        Pyramid().transform.position = new Vector3(-2.4f, 0.5f, 0f);
        Diamond().transform.position = new Vector3(-0.8f, 1.3f, 0f);
        House().transform.position   = new Vector3( 0.8f, 0.5f, 0f);
        Cup().transform.position     = new Vector3( 2.4f, 0.56f, 0f);

        var cam = Camera.main;
        cam.transform.position = new Vector3(1.6f, 3.0f, -5.6f);
        cam.transform.LookAt(new Vector3(0f, 0.6f, 0f));
        cam.fieldOfView = 45f;

        EditorSceneManager.SaveScene(scene, PracticeScene);
        AssetDatabase.SaveAssets();
        Debug.Log("[S26] scene saved: " + PracticeScene);
    }

    // 피라미드: Cube + Collapse
    static ProBuilderMesh Pyramid()
    {
        var m = NewCube("PB_Pyramid", Vector3.one);
        Collapse(m, VerticesAtY(m, MaxY(m)));
        Paint(m, "Assets/S13/Materials/Mat_S13_PyramidGreen.mat");
        Finish(m);
        return m;
    }

    // 다이아몬드: Cube + Extrude + Collapse
    static ProBuilderMesh Diamond()
    {
        var m = NewCube("PB_Diamond", Vector3.one);

        // 윗면을 0.8 내려 두께 0.2인 납작한 판으로 만듦
        Move(m, VerticesAtY(m, MaxY(m)), p => p + Vector3.down * 0.8f);

        m.Extrude(FacesAtY(m, MaxY(m)), ExtrudeMethod.FaceNormal, 0.5f);
        Apply(m);
        Collapse(m, VerticesAtY(m, MaxY(m)));

        m.Extrude(FacesAtY(m, MinY(m)), ExtrudeMethod.FaceNormal, 0.8f);
        Apply(m);
        Collapse(m, VerticesAtY(m, MinY(m)));

        Paint(m, "Assets/S13/Materials/Mat_S13_DiamondCyan.mat");
        Finish(m);
        return m;
    }

    // 집: Cube + Extrude + Weld + 면별 재질
    static ProBuilderMesh House()
    {
        var m = NewCube("PB_House", Vector3.one);

        m.Extrude(FacesAtY(m, MaxY(m)), ExtrudeMethod.FaceNormal, 0.6f);   // 지붕 높이
        Apply(m);
        var top = VerticesAtY(m, MaxY(m));
        Move(m, top, p => new Vector3(p.x * 0.02f, p.y, p.z));               // X 폭을 0에 가깝게
        m.WeldVertices(top, 0.05f);                                          // 가까운 것끼리 합쳐 용마루가 됨
        Apply(m);

        var wall = LitMaterial("Assets/S26/Mat_S26_Wall.mat", new Color(0.92f, 0.84f, 0.66f), 0f, 0.15f);
        var roof = LitMaterial("Assets/S26/Mat_S26_Roof.mat", new Color(0.62f, 0.16f, 0.10f), 0f, 0.25f);
        // 지붕 면: 위를 비스듬히 향하는 두 면. 재질 번호(서브메시)를 1로, 나머지 벽은 0으로 둠
        foreach (var face in m.faces)
        {
            var n = Normal(m, face);
            face.submeshIndex = n.y > 0.1f && Mathf.Abs(n.x) > 0.1f ? 1 : 0;
        }
        m.GetComponent<MeshRenderer>().sharedMaterials = new[] { wall, roof };

        Finish(m);
        return m;
    }

    // 컵: Cylinder + Extrude + Bevel + Fill Hole + 스무딩
    static ProBuilderMesh Cup()
    {
        var m = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 24, 0.4f, 1f, 0);
        m.name = "PB_Cup";
        Apply(m);
        float bottom = MinY(m), top = MaxY(m);

        // 테두리: 윗면을 안쪽으로 줄여 Extrude (inset)
        var inner = FacesAtY(m, top);
        ExtrudeAndMove(m, inner, p => Radial(p, 0.34f, p.y));
        // 안쪽: 아래로 밀기. 바닥 두께 0.1을 남김
        ExtrudeAndMove(m, inner, p => new Vector3(p.x, bottom + 0.1f, p.z));

        // 굽: 아랫면을 조금 줄인 뒤 살짝 내림
        var foot = FacesAtY(m, bottom);
        ExtrudeAndMove(m, foot, p => Radial(p, 0.30f, p.y));
        ExtrudeAndMove(m, foot, p => p + Vector3.down * 0.06f);
        float footY = MinY(m);

        BevelLoop(m, top, 0.4f, 0.01f);     // 테두리 바깥 모서리
        BevelLoop(m, top, 0.34f, 0.01f);    // 테두리 안쪽 모서리
        BevelLoop(m, footY, 0.30f, 0.01f);  // 굽 모서리

        // 굽 바닥 면을 지웠다가 Fill Hole로 다시 막음
        m.DeleteFaces(FacesAtY(m, footY));
        Apply(m);
        FillBottomHole(m, footY);

        // 몸체 바깥은 1번, 안쪽 벽은 2번 스무딩 그룹. 테두리, Bevel 면, 바닥은 그룹 없음
        foreach (var face in m.faces)
        {
            var ys = face.distinctIndexes.Select(i => m.positions[i].y).ToArray();
            if (ys.Max() - ys.Min() < 0.5f) { face.smoothingGroup = 0; continue; }
            var c = Center(m, face);
            bool outward = Vector3.Dot(Normal(m, face), new Vector3(c.x, 0f, c.z)) > 0f;
            face.smoothingGroup = outward ? 1 : 2;
        }

        var cup = LitMaterial("Assets/S26/Mat_S26_Cup.mat", new Color(0.25f, 0.55f, 0.75f), 0f, 0.7f);
        m.GetComponent<MeshRenderer>().sharedMaterials = new[] { cup };
        foreach (var face in m.faces) face.submeshIndex = 0;

        Finish(m);
        return m;
    }

    [MenuItem("CG/S26/Build Landscape Scene")]
    public static void BuildLandscape()
    {
        // S25 장면을 열어 S26_Landscape로 따로 저장함 (원본은 바꾸지 않음)
        var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, LandscapeScene);

        var table = GameObject.Find("Table").transform;
        var oldBowl = table.Find("FireBowl");
        var bowl = FireBowl(oldBowl.position);
        bowl.transform.SetParent(table, true);

        // 기존 화로에 딸린 것(숯 두 개와 그 안의 Point Light, 연기)을 새 화로 아래로 옮기고 기존 화로는 끔
        foreach (var name in new[] { "Coal", "Coal (1)" })
        {
            var coal = table.Find(name);
            coal.SetParent(bowl.transform, true);
            // 파낸 바닥에 숯(지름 0.1)이 놓이도록 높이만 맞춤
            var p = coal.position;
            coal.position = new Vector3(p.x, bowl.transform.position.y + FloorY + 0.048f, p.z);
        }
        oldBowl.gameObject.SetActive(false);

        // 강의 씬처럼 상판에 S13의 흐르는 셰이더(SG_Flow)를 입힘. Play 모드에서 무늬가 흐름
        table.Find("Model/Cube_UpperPlate").GetComponent<MeshRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>(FlowMat);

        PlaceShapes(table, bowl.transform.position);

        // 화로와 네 물체가 잘 보이게 카메라를 상 가까이로 옮김
        var cam = Camera.main;
        var target = bowl.transform.position + new Vector3(0f, 0.1f, 0f);
        cam.transform.position = target + new Vector3(-0.47f, 0.34f, 0.63f);
        cam.transform.LookAt(target);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;

        // S25처럼 이 씬 전용 조명 데이터(Reflection Probe)를 새로 Bake함
        Lightmapping.lightingDataAsset = null;
        EditorSceneManager.SaveScene(scene);
        Lightmapping.Bake();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[S26] scene saved: " + LandscapeScene);
    }

    // 강의 씬처럼 실습한 네 물체를 작게 만들어 화로 둘레의 상판 위에 올림
    static void PlaceShapes(Transform table, Vector3 bowl)
    {
        var forward = new Vector3(0.6f, 0f, -0.8f);   // 카메라가 화로를 보는 방향
        var right = Vector3.Cross(Vector3.up, forward);

        // side: 화면 오른쪽(+)으로, near: 카메라 쪽으로 떨어진 거리
        void Place(ProBuilderMesh m, float scale, float side, float near, float yaw)
        {
            var t = m.transform;
            t.localScale = Vector3.one * scale;
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.position = new Vector3(bowl.x, 0f, bowl.z) + right * side - forward * near;
            // 바닥이 상판(y = 1.733)에 닿도록 높이를 맞춤
            t.position += Vector3.up * (1.733f - m.GetComponent<Renderer>().bounds.min.y);
            t.SetParent(table, true);
        }

        Place(Pyramid(), 0.10f,  -0.40f, 0.03f,  10f);
        var diamond = Diamond();
        Place(diamond, 0.09f,    -0.24f, 0.20f,  15f);
        // 밤 장면에서 다이아몬드가 묻히지 않도록 은은하게 빛나는 재질을 따로 입힘
        var glow = LitMaterial("Assets/S26/Mat_S26_DiamondGlow.mat", new Color(0.3f, 0.8f, 0.95f), 0f, 0.85f);
        glow.EnableKeyword("_EMISSION");
        glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        glow.SetColor("_EmissionColor", new Color(0.04f, 0.28f, 0.4f));
        diamond.GetComponent<MeshRenderer>().sharedMaterials = new[] { glow };
        Place(House(),   0.09f,   0.25f, 0.20f,  -5f);
        Place(Cup(),     0.11f,   0.40f, 0.03f,   0f);
    }

    // 화로: Extrude + Insert Edge Loop + Bevel + Merge Objects + 스무딩 + 면별 재질 + UV
    static ProBuilderMesh FireBowl(Vector3 oldPosition)
    {
        // 상판 위(y = 1.733)에 다리 끝이 닿도록 pivot을 바닥에 둠
        var foot = new Vector3(oldPosition.x, 1.733f, oldPosition.z);

        var m = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 18, 0.085f, 0.11f, 0);
        m.name = "PB_FireBowl";
        m.transform.position = foot;
        Apply(m);
        float shift = 0.06f - MinY(m);
        Move(m, Enumerable.Range(0, m.vertexCount), p => p + Vector3.up * shift);
        float low = MinY(m), high = MaxY(m);

        // Insert Edge Loop: 가운데에 한 줄, 위아래 절반에 한 줄씩
        InsertLoop(m, low, high);
        float mid = (low + high) * 0.5f;
        InsertLoop(m, low, mid);
        InsertLoop(m, mid, high);
        // 고리마다 반지름을 바꿔 가운데가 불룩한 몸체로 만듦
        float[] radius = { 0.085f, 0.130f, 0.152f, 0.148f, 0.132f };
        Move(m, Enumerable.Range(0, m.vertexCount), p =>
        {
            if (new Vector2(p.x, p.z).magnitude < Eps) return p;   // 뚜껑 가운데 점
            int ring = Mathf.RoundToInt((p.y - low) / (high - low) * 4f);
            return Radial(p, radius[ring], p.y);
        });

        // 테두리: 바깥으로 넓히고, 올리고, 안쪽으로 줄임
        var top = FacesAtY(m, high);
        ExtrudeAndMove(m, top, p => Radial(p, 0.166f, p.y));
        ExtrudeAndMove(m, top, p => p + Vector3.up * 0.016f);
        float rimY = high + 0.016f;
        ExtrudeAndMove(m, top, p => Radial(p, 0.136f, p.y));
        // 안쪽 파기
        ExtrudeAndMove(m, top, p => Radial(p, 0.085f, FloorY));

        BevelLoop(m, rimY, 0.166f, 0.004f);
        BevelLoop(m, rimY, 0.136f, 0.004f);

        var metal = AssetDatabase.LoadAssetAtPath<Material>(MetalMat);
        var dark = LitMaterial("Assets/S26/Mat_S26_FireBowlInside.mat", new Color(0.035f, 0.025f, 0.02f), 0f, 0.1f);

        foreach (var face in m.faces)
        {
            var ps = face.distinctIndexes.Select(i => m.positions[i]).ToArray();
            var c = Center(m, face);
            var n = Normal(m, face);
            bool vertical = ps.Max(p => p.y) - ps.Min(p => p.y) > 0.015f;
            float outward = Vector3.Dot(n, new Vector3(c.x, 0f, c.z).normalized);
            // 안쪽 면: 테두리보다 낮고 안을 향하는 벽과, 파낸 바닥
            bool inside = (vertical && outward < 0f) || ps.All(p => Mathf.Abs(p.y - FloorY) < Eps);
            face.submeshIndex = inside ? 1 : 0;

            // 몸체 바깥은 1번, 안쪽 벽은 2번 스무딩 그룹. 테두리, Bevel 면, 바닥은 각지게 둠
            bool body = vertical && c.y < high && outward > 0.3f;
            face.smoothingGroup = body ? 1 : (vertical && outward < 0f ? 2 : 0);

            // UV Editor: 테두리 윗면을 한 그룹으로 묶고 World Space, Tile로 녹 무늬를 이음
            if (ps.All(p => Mathf.Abs(p.y - rimY) < Eps))
            {
                var uv = face.uv;
                uv.useWorldSpace = true;
                uv.fill = AutoUnwrapSettings.Fill.Tile;
                uv.scale = new Vector2(0.5f, 0.5f);
                face.uv = uv;
                face.textureGroup = 1;
            }
        }
        m.GetComponent<MeshRenderer>().sharedMaterials = new[] { metal, dark };
        Apply(m);

        // 다리: 작은 Cube 3개를 그릇 밑에 놓고 Merge Objects
        var parts = new List<ProBuilderMesh> { m };
        for (int i = 0; i < 3; i++)
        {
            float angle = (90f + 120f * i) * Mathf.Deg2Rad;
            var leg = NewCube("Leg", new Vector3(0.032f, 0.082f, 0.032f));
            leg.transform.position = foot + new Vector3(Mathf.Cos(angle) * 0.105f, 0.041f, Mathf.Sin(angle) * 0.105f);
            leg.transform.rotation = Quaternion.Euler(0f, -(90f + 120f * i), 0f);
            leg.GetComponent<MeshRenderer>().sharedMaterials = new[] { metal };
            // 아래를 조금 가늘게 하고 바깥(leg의 +X)으로 벌림
            Move(leg, VerticesAtY(leg, MinY(leg)), p => new Vector3(p.x * 0.65f + 0.016f, p.y, p.z * 0.65f));
            parts.Add(leg);
        }
        var merged = CombineMeshes.Combine(parts, m);
        foreach (var part in parts.Skip(1)) UnityEngine.Object.DestroyImmediate(part.gameObject);
        if (merged.Count != 1) throw new InvalidOperationException("화로가 하나로 합쳐지지 않음");

        Finish(m);
        return m;
    }

    // ───── 편집 도우미 ─────

    static ProBuilderMesh NewCube(string name, Vector3 size)
    {
        var m = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        m.name = name;
        Apply(m);
        return m;
    }

    static void Paint(ProBuilderMesh m, string path) =>
        m.GetComponent<MeshRenderer>().sharedMaterials = new[] { AssetDatabase.LoadAssetAtPath<Material>(path) };

    static void Apply(ProBuilderMesh m)
    {
        m.ToMesh();
        m.Refresh();
    }

    static void Finish(ProBuilderMesh m)
    {
        m.ToMesh();
        m.Refresh();
        EditorMeshUtility.Optimize(m);
        EditorUtility.SetDirty(m);
        Debug.Log($"[S26] {m.name}: faces {m.faceCount}, vertices {m.vertexCount}, triangles {m.triangleCount}, " +
                  $"materials {m.GetComponent<MeshRenderer>().sharedMaterials.Length}, open edges {OpenEdges(m)}");
    }

    // 같은 자리의 정점(면마다 따로 있는 정점)까지 함께 옮김
    static void Move(ProBuilderMesh m, IEnumerable<int> indexes, Func<Vector3, Vector3> change)
    {
        var all = new List<int>();
        m.GetCoincidentVertices(indexes, all);
        var positions = m.positions.ToArray();
        foreach (int i in all.Distinct()) positions[i] = change(positions[i]);
        m.positions = positions;
        Apply(m);
    }

    // Shift + 이동/스케일: 먼저 거리 0으로 Extrude한 뒤 고른 면의 정점을 옮김
    static void ExtrudeAndMove(ProBuilderMesh m, Face[] faces, Func<Vector3, Vector3> change)
    {
        m.Extrude(faces, ExtrudeMethod.FaceNormal, 0f);
        Apply(m);
        Move(m, faces.SelectMany(f => f.distinctIndexes).ToArray(), change);
    }

    static void Collapse(ProBuilderMesh m, int[] indexes)
    {
        m.MergeVertices(indexes);
        Apply(m);
    }

    // y 높이 low~high를 잇는 세로 모서리들의 가운데를 이어 고리를 한 줄 넣음
    static void InsertLoop(ProBuilderMesh m, float low, float high)
    {
        var edges = UniqueEdges(m, (a, b) =>
            (Mathf.Abs(a.y - low) < Eps && Mathf.Abs(b.y - high) < Eps) ||
            (Mathf.Abs(b.y - low) < Eps && Mathf.Abs(a.y - high) < Eps))
            // 위아래를 잇되 대각선은 빼고 같은 방향의 모서리만 고름
            .Where(e => Vector2.Angle(new Vector2(m.positions[e.a].x, m.positions[e.a].z),
                                      new Vector2(m.positions[e.b].x, m.positions[e.b].z)) < 1f).ToList();
        m.Connect(edges);
        Apply(m);
    }

    // 높이 y, 반지름 r인 한 바퀴 모서리를 Bevel
    static void BevelLoop(ProBuilderMesh m, float y, float r, float amount)
    {
        bool On(Vector3 p) => Mathf.Abs(p.y - y) < Eps && Mathf.Abs(Radius(p) - r) < Eps;
        var edges = UniqueEdges(m, (a, b) => On(a) && On(b));
        if (edges.Count == 0) throw new InvalidOperationException($"{m.name}: Bevel할 모서리가 없음 (y {y}, r {r})");
        Bevel.BevelEdges(m, edges, amount);
        Apply(m);
    }

    // 구멍 가장자리의 점들을 이어 새 면을 만들고, 바깥(아래)을 보게 함
    static void FillBottomHole(ProBuilderMesh m, float y)
    {
        var rim = m.faces.SelectMany(f => f.distinctIndexes)
            .Where(i => Mathf.Abs(m.positions[i].y - y) < Eps)
            .GroupBy(i => Key(m.positions[i])).Select(g => g.First()).ToList();
        var face = m.CreatePolygon(rim, true);
        if (face == null) throw new InvalidOperationException("Fill Hole 실패");
        Apply(m);
        if (Normal(m, face).y > 0f) face.Reverse();
        Apply(m);
    }

    static List<Edge> UniqueEdges(ProBuilderMesh m, Func<Vector3, Vector3, bool> pick)
    {
        var found = new Dictionary<string, Edge>();
        foreach (var face in m.faces)
            foreach (var e in face.edges)
                if (pick(m.positions[e.a], m.positions[e.b]))
                    found[EdgeKey(m, e)] = e;
        return found.Values.ToList();
    }

    // 면 하나만 쓰는 모서리의 수. 0이면 구멍 없이 닫힌 메시
    static int OpenEdges(ProBuilderMesh m) =>
        m.faces.SelectMany(f => f.edges).GroupBy(e => EdgeKey(m, e)).Count(g => g.Count() == 1);

    static string Key(Vector3 p) =>
        $"{Mathf.RoundToInt(p.x * 10000)},{Mathf.RoundToInt(p.y * 10000)},{Mathf.RoundToInt(p.z * 10000)}";

    static string EdgeKey(ProBuilderMesh m, Edge e)
    {
        string a = Key(m.positions[e.a]), b = Key(m.positions[e.b]);
        return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
    }

    static float MaxY(ProBuilderMesh m) => m.faces.SelectMany(f => f.distinctIndexes).Max(i => m.positions[i].y);
    static float MinY(ProBuilderMesh m) => m.faces.SelectMany(f => f.distinctIndexes).Min(i => m.positions[i].y);

    static int[] VerticesAtY(ProBuilderMesh m, float y) =>
        m.faces.SelectMany(f => f.distinctIndexes).Where(i => Mathf.Abs(m.positions[i].y - y) < Eps).Distinct().ToArray();

    static Face[] FacesAtY(ProBuilderMesh m, float y) =>
        m.faces.Where(f => f.distinctIndexes.All(i => Mathf.Abs(m.positions[i].y - y) < Eps)).ToArray();

    static float Radius(Vector3 p) => new Vector2(p.x, p.z).magnitude;

    // 중심축에서의 거리를 r로 바꾸고 높이를 y로 둠 (가운데 점은 축 위에 그대로)
    static Vector3 Radial(Vector3 p, float r, float y)
    {
        var d = new Vector2(p.x, p.z).normalized * (Radius(p) < Eps ? 0f : r);
        return new Vector3(d.x, y, d.y);
    }

    static Vector3 Center(ProBuilderMesh m, Face face)
    {
        var sum = Vector3.zero;
        foreach (int i in face.distinctIndexes) sum += m.positions[i];
        return sum / face.distinctIndexes.Count;
    }

    static Vector3 Normal(ProBuilderMesh m, Face face)
    {
        var sum = Vector3.zero;
        var t = face.indexes;
        for (int i = 0; i < t.Count; i += 3)
            sum += Vector3.Cross(m.positions[t[i + 1]] - m.positions[t[i]], m.positions[t[i + 2]] - m.positions[t[i]]);
        return sum.normalized;
    }

    static Material LitMaterial(string path, Color baseColor, float metallic, float smoothness)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", baseColor);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    // 제출용 Scene 뷰: 실습 씬을 열고 Shaded Wireframe으로 네 물체가 한 화면에 오게 맞춤
    [MenuItem("CG/S26/Frame Scene View (제출 캡처용)")]
    public static void FrameSceneView()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (EditorSceneManager.GetActiveScene().path != PracticeScene) EditorSceneManager.OpenScene(PracticeScene);
        var view = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
        view.cameraMode = SceneView.GetBuiltinCameraMode(DrawCameraMode.TexturedWire);
        view.orthographic = false;
        view.LookAt(new Vector3(0f, 0.65f, 0f), Quaternion.Euler(22f, -15f, 0f), 2.6f, false, true);
        view.Focus();
        Selection.activeObject = null;
    }
}
