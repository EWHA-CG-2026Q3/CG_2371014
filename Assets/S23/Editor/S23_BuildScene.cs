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
        Bounds gb = new Bounds(ground.transform.position, Vector3.one);
        foreach (var r in ground.GetComponentsInChildren<Renderer>(true)) gb.Encapsulate(r.bounds);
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

        // 데크 윗면 높이: 임시 MeshCollider로 아래로 레이를 쏴서 측정
        var temp = new System.Collections.Generic.List<MeshCollider>();
        foreach (var mf in pavilion.GetComponentsInChildren<MeshFilter>())
            if (mf.gameObject.activeInHierarchy) temp.Add(mf.gameObject.AddComponent<MeshCollider>());
        Physics.SyncTransforms();

        // ── 덩굴 줄기(Spline Extrude) ────────────────────
        float baseY = all.min.y, topY = rb.min.y + 0.2f;
        Vector3 pillar = new Vector3(rb.max.x - 0.15f, baseY, rb.min.z + 0.15f);
        var stem = BuildStem(pillar, topY - baseY);

        // ── 나뭇잎(bilinear patch) ───────────────────────
        // 줄기 위에서 레이로 데크 높이를 잰 뒤, 데크 위 0.8m·1.5m 지점에 잎을 붙임
        float deckY = DeckHeight(new Vector3(rb.center.x, all.max.y + 5f, rb.min.z - 2.5f), baseY);
        BuildLeaf("Leaf1", pillar + new Vector3(0.00f, deckY - baseY + 0.8f, 0f), 0f, 55f);
        BuildLeaf("Leaf2", pillar + new Vector3(0.00f, deckY - baseY + 1.5f, 0f), -20f, 50f);

        // ── 셰이더 비교용 고래 두 마리 ────────────────────
        BuildShaderDemo(new Vector3(rb.center.x, deckY, rb.min.z - 2.5f));

        foreach (var c in temp) Object.DestroyImmediate(c);

        // ── S22 실습(Spline Animate, 선분 t 지점, S자 곡선)도 같은 씬에 추가 ──
        S23_S22Parts.AddTo(all, gb);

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
        var c00 = Corner("Corner00", root.transform, new Vector3(x0, y - 0.05f, z0));
        var c10 = Corner("Corner10", root.transform, new Vector3(x1, y + 0.45f, z0));
        var c01 = Corner("Corner01", root.transform, new Vector3(x0, y + 0.45f, z1));
        var c11 = Corner("Corner11", root.transform, new Vector3(x1, y - 0.05f, z1));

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

    static void BuildLeaf(string name, Vector3 pos, float yaw, float tiltZ)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0, yaw, tiltZ);   // tiltZ: 줄기에서 옆으로 뻗게 기울임
        // 좌우는 좁게, 위아래는 길게 (줄기에 붙는 쪽이 아래)
        var c00 = Corner("Corner00", root.transform, root.transform.TransformPoint(new Vector3(-0.03f, 0.00f, 0.00f)));
        var c10 = Corner("Corner10", root.transform, root.transform.TransformPoint(new Vector3( 0.03f, 0.03f, 0.00f)));
        var c01 = Corner("Corner01", root.transform, root.transform.TransformPoint(new Vector3(-0.22f, 0.50f, 0.12f)));
        var c11 = Corner("Corner11", root.transform, root.transform.TransformPoint(new Vector3( 0.22f, 0.60f, 0.18f)));

        var patch = new GameObject("LeafPatch");
        patch.transform.SetParent(root.transform, false);
        patch.AddComponent<MeshFilter>();
        var mr = patch.AddComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LeafMat);
        var bp = patch.AddComponent<S23_BilinearPatch_Finish>();
        bp.corner00 = c00; bp.corner10 = c10; bp.corner01 = c01; bp.corner11 = c11;
        bp.uSegments = 8; bp.vSegments = 8;
    }

    // 위에서 아래로 레이를 쏴서 데크 윗면 높이를 구함 (못 찾으면 fallback)
    static float DeckHeight(Vector3 from, float fallback)
    {
        return Physics.Raycast(from, Vector3.down, out var hit, 100f) ? hit.point.y : fallback + 0.6f;
    }

    const string WhaleFbx = "Assets/ThirdParty/Models/smeerws_2018-03-03_09-02-26wal.fbx";

    static GameObject SpawnWhale(string name, Vector3 feetPos, Material[] mats)
    {
        var whale = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WhaleFbx));
        whale.name = name;
        whale.transform.position = feetPos;
        // 키가 약 1m가 되도록 크기를 맞추고, 발 밑이 feetPos에 오게 올림
        whale.transform.rotation = Quaternion.AngleAxis(-90f, Vector3.right) * Quaternion.Euler(0, 0, -90f);   // FBX가 꼬리를 위로 세워 두어서 옆으로 눕힘 (머리 왼쪽, 꼬리 오른쪽)
        var rs = whale.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float k = 1.0f / Mathf.Max(0.0001f, b.size.y);
        whale.transform.localScale *= k;
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        whale.transform.position += new Vector3(0, feetPos.y - b.min.y, 0);
        foreach (var r in rs) r.sharedMaterials = mats;
        return whale;
    }

    static void BuildShaderDemo(Vector3 center)
    {
        // 왼쪽: 세 재질을 Mesh Renderer에 겹쳐 올림 (기대와 다르게 나오는지 확인하는 용도)
        SpawnWhale("Whale_ThreeMaterialsStacked", center + new Vector3(-1.3f, 0, 0), new[]
        {
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_ToonShading/Mat_S20_Toon_Finish.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_ToonShading/Mat_S20_Outline_Finish.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S20/S20_Blinn_Phong/S20_Mirror_Rim_VertexColor_Flow/Mat_S20_VertexColor_Finish.mat"),
        });
        // 오른쪽: 합친 셰이더, 재질 칸 하나
        SpawnWhale("Whale_MergedShader", center + new Vector3(1.3f, 0, 0), new[]
        {
            AssetDatabase.LoadAssetAtPath<Material>("Assets/S23/S23_Shader/Mat_S23_ToonOutlineVertexColor.mat"),
        });
    }
}
