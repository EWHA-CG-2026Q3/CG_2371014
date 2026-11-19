using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

// S23 과제 씬(Assets/S23/S23.unity)을 한 번에 만들어 주는 에디터 스크립트.
// 메뉴: CG > S23 > Build Scene  (배치 모드: -executeMethod S23_BuildScene.Build)
public static class S23_BuildScene
{
    const string PavilionPrefab = "Assets/ThirdParty/Pavilion/Prefabs/Pavilion.prefab";
    const string GroundPrefab   = "Assets/ThirdParty/Pavilion/Prefabs/Plane_Ground.prefab";
    const string LeafMat        = "Assets/S23/S23_BilinearPatch/Mat_S23_Leaf.mat";
    const string StemMat        = "Assets/S23/S23_BilinearPatch/Mat_S23_Spline.mat";
    const string RoofTex        = "Assets/ThirdParty/Pavilion/Textures/Roof.png";
    const string RoofNormal     = "Assets/ThirdParty/Pavilion/Textures/Roof_n.png";
    const string CanopyMat      = "Assets/S23/Mat_S23_Canopy.mat";
    const string ScenePath      = "Assets/S23/S23.unity";

    [MenuItem("CG/S23/Build Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ── 파빌리온 + 바닥 ──────────────────────────────
        var ground = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefab));
        var pavilion = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PavilionPrefab));
        pavilion.transform.position = Vector3.zero;

        // 원래 지붕(Pavilion_Roof)의 크기를 재고, 숨김
        Transform oldRoof = pavilion.transform.Find("Pavilion_Roof");
        Bounds rb = new Bounds(pavilion.transform.position, Vector3.one);
        if (oldRoof != null)
        {
            var rr = oldRoof.GetComponentInChildren<Renderer>();
            if (rr != null) rb = rr.bounds;
            oldRoof.gameObject.SetActive(false);
        }
        Bounds all = rb;
        foreach (var r in pavilion.GetComponentsInChildren<Renderer>(true)) all.Encapsulate(r.bounds);

        // ── 캐노피(bilinear patch) ──────────────────────
        BuildCanopy(rb);

        // ── 덩굴 줄기(Spline Extrude) ────────────────────
        float baseY = all.min.y, topY = rb.min.y + 0.2f;
        Vector3 pillar = new Vector3(rb.max.x - 0.15f, baseY, rb.min.z + 0.15f);
        var stem = BuildStem(pillar, topY - baseY);

        // ── 나뭇잎(bilinear patch) ───────────────────────
        BuildLeaf("Leaf1", pillar + new Vector3(0.05f, 1.2f, 0.05f), 20f);
        BuildLeaf("Leaf2", pillar + new Vector3(-0.05f, 2.1f, -0.02f), 200f);

        // ── 셰이더 비교용 구 두 개 ───────────────────────
        BuildShaderDemo(new Vector3(rb.center.x, baseY + 0.6f, rb.min.z - 2.5f));

        // ── 카메라 ───────────────────────────────────────
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(rb.center.x + 1f, baseY + 2.2f, rb.min.z - 7f);
            cam.transform.LookAt(new Vector3(rb.center.x, baseY + 2f, rb.center.z));
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[S23] scene saved: " + ScenePath);
    }

    static Transform Corner(string name, Transform parent, Vector3 worldPos)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, true);
        g.transform.position = worldPos;
        return g.transform;
    }

    static void BuildCanopy(Bounds rb)
    {
        var root = new GameObject("Canopy");
        float y = rb.max.y;
        // 안장(말안장) 모양: 대각선 두 코너는 높게, 나머지 두 코너는 낮게. 처마가 살짝 튀어나오게 0.3m 넓힘
        float x0 = rb.min.x - 0.3f, x1 = rb.max.x + 0.3f, z0 = rb.min.z - 0.3f, z1 = rb.max.z + 0.3f;
        var c00 = Corner("Corner00", root.transform, new Vector3(x0, y - 0.1f, z0));
        var c10 = Corner("Corner10", root.transform, new Vector3(x1, y + 0.9f, z0));
        var c01 = Corner("Corner01", root.transform, new Vector3(x0, y + 0.9f, z1));
        var c11 = Corner("Corner11", root.transform, new Vector3(x1, y - 0.1f, z1));

        var patch = new GameObject("CanopyPatch");
        patch.transform.SetParent(root.transform, false);
        patch.AddComponent<MeshFilter>();
        var mr = patch.AddComponent<MeshRenderer>();
        var bp = patch.AddComponent<S23_BilinearPatch_Finish>();
        bp.corner00 = c00; bp.corner10 = c10; bp.corner01 = c01; bp.corner11 = c11;
        bp.uSegments = 12; bp.vSegments = 12;
        mr.sharedMaterial = MakeCanopyMaterial();
    }

    static Material MakeCanopyMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(CanopyMat);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mat_S23_Canopy" };
            AssetDatabase.CreateAsset(m, CanopyMat);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RoofTex));
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>(RoofNormal);
        if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Cull", 0f);                     // Render Face: Both (위·아래 모두 보임)
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject BuildStem(Vector3 basePos, float height)
    {
        var go = new GameObject("Vine_Stem");
        go.transform.position = Vector3.zero;
        var sc = go.AddComponent<SplineContainer>();
        var sp = sc.Spline;
        sp.Clear();
        // 구불구불한 경로: 위로 올라가며 좌우로 흔들림
        float[] dx = { 0.00f, 0.18f, -0.12f, 0.15f, -0.08f, 0.10f };
        float[] dz = { 0.00f, -0.10f, 0.12f, -0.05f, 0.10f, 0.00f };
        for (int i = 0; i < dx.Length; i++)
        {
            float t = i / (float)(dx.Length - 1);
            var p = basePos + new Vector3(dx[i], t * height, dz[i]);
            sp.Add(new BezierKnot(new float3(p.x, p.y, p.z)), TangentMode.AutoSmooth);
        }
        var ex = go.AddComponent<SplineExtrude>();
        ex.Container = sc;
        ex.Radius = 0.03f;     // 얇은 줄기 (두꺼운 버전은 이 값을 0.08 정도로)
        ex.Sides = 8;
        ex.Capped = false;
        ex.SegmentsPerUnit = 8;
        ex.Rebuild();
        go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(StemMat);
        return go;
    }

    static void BuildLeaf(string name, Vector3 pos, float yaw)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0, yaw, 0);
        // 좌우는 좁게, 위아래는 길게 (줄기에 붙는 쪽이 아래)
        var c00 = Corner("Corner00", root.transform, root.transform.TransformPoint(new Vector3(-0.02f, 0.00f, 0.00f)));
        var c10 = Corner("Corner10", root.transform, root.transform.TransformPoint(new Vector3( 0.02f, 0.02f, 0.00f)));
        var c01 = Corner("Corner01", root.transform, root.transform.TransformPoint(new Vector3(-0.10f, 0.28f, 0.10f)));
        var c11 = Corner("Corner11", root.transform, root.transform.TransformPoint(new Vector3( 0.10f, 0.34f, 0.14f)));

        var patch = new GameObject("LeafPatch");
        patch.transform.SetParent(root.transform, false);
        patch.AddComponent<MeshFilter>();
        var mr = patch.AddComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LeafMat);
        var bp = patch.AddComponent<S23_BilinearPatch_Finish>();
        bp.corner00 = c00; bp.corner10 = c10; bp.corner01 = c01; bp.corner11 = c11;
        bp.uSegments = 8; bp.vSegments = 8;
    }

    static void BuildShaderDemo(Vector3 center)
    {
        var stacked = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stacked.name = "Sphere_ThreeMaterialsStacked";
        stacked.transform.position = center + new Vector3(-1.2f, 0, 0);
        Object.DestroyImmediate(stacked.GetComponent<Collider>());
        stacked.GetComponent<MeshRenderer>().sharedMaterials = new[]
        {
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_ToonShading/Mat_S20_Toon_Finish.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_ToonShading/Mat_S20_Outline_Finish.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_Mirror_Rim_VertexColor_Flow/Mat_S20_VertexColor_Finish.mat"),
        };

        var merged = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        merged.name = "Sphere_MergedShader";
        merged.transform.position = center + new Vector3(1.2f, 0, 0);
        Object.DestroyImmediate(merged.GetComponent<Collider>());
        merged.GetComponent<MeshRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S23/S23_Shader/Mat_S23_ToonOutlineVertexColor.mat");
    }
}
