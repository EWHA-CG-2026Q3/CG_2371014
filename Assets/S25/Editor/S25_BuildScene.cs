using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// S25 과제 씬 두 개를 만들어 주는 에디터 스크립트.
//   Assets/S25/S25_Shields.unity : 원래 실드 / 미션 A / 미션 B
//   Assets/S25/S25.unity         : 중간 장면(Mid_Wishes)에 Reflection Probe와 데칼 웅덩이를 더함
// 메뉴: CG > S25 > ...  (배치 모드: -executeMethod S25_BuildScene.BuildAll)
public static class S25_BuildScene
{
    const string ShieldsScene = "Assets/S25/S25_Shields.unity";
    const string SourceScene  = "Assets/Mid/Mid_Wishes.unity";
    const string MainScene    = "Assets/S25/S25.unity";
    const string PuddleGraph  = "Assets/S25/S25_SG_Puddle.shadergraph";
    const string PuddleMat    = "Assets/S25/Mat_S25_SG_Puddle.mat";
    const string PuddlePrefab = "Assets/S25/S25_Decal_Puddle.prefab";

    [MenuItem("CG/S25/Build All")]
    public static void BuildAll()
    {
        BuildShields();
        BuildMain();
    }

    [MenuItem("CG/S25/Build Shields Scene")]
    public static void BuildShields()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        S24_BuildScene.BuildBackground();

        // 왼쪽부터 원래 실드, 미션 A, 미션 B
        string[] names  = { "Original", "MissionA", "MissionB" };
        string[] graphs =
        {
            "Assets/S24/S24_SG_Shield.shadergraph",
            "Assets/S25/S25_SG_Shield_MissionA.shadergraph",
            "Assets/S25/S25_SG_Shield_MissionB.shadergraph",
        };
        string[] labels = { "Original", "A: Opacity 0", "B: Ring Fade" };

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 2.1f;
            var material = S24_BuildScene.ShieldMaterial(graphs[i], $"Assets/S25/Mat_S25_Shield_{names[i]}.mat");
            S24_BuildScene.Shield("Shield_" + names[i], new Vector3(x, 1.8f, -7.5f), material);
            Label(labels[i], new Vector3(x, 0.75f, -8.4f));
        }

        var cam = Camera.main;
        cam.transform.position = new Vector3(0f, 1.9f, -12.6f);
        cam.transform.LookAt(new Vector3(0f, 1.55f, -7.5f));
        cam.fieldOfView = 45f;

        EditorSceneManager.SaveScene(scene, ShieldsScene);
        AssetDatabase.SaveAssets();
        Debug.Log("[S25] scene saved: " + ShieldsScene);
    }

    static void Label(string text, Vector3 position)
    {
        var go = new GameObject("Label " + text);
        go.transform.position = position;
        var mesh = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.font = font;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        mesh.text = text;
        mesh.fontSize = 64;
        mesh.characterSize = 0.035f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.color = Color.white;
    }

    [MenuItem("CG/S25/Build Main Scene")]
    public static void BuildMain()
    {
        // 중간 장면을 열어 S25 씬으로 따로 저장함 (원본은 바꾸지 않음)
        var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, MainScene);

        UseYardCamera();
        AddYardLamps();
        var ground = GameObject.Find("Plane_Ground");
        AddPuddleSpawner(ground, PuddleDecalPrefab());
        AddReflectionProbe(ground);

        // 프로브를 Bake함. 결과(LightingData, 큐브맵)는 Assets/S25/S25/에 저장되고 씬이 그 파일을 가리킴
        // 중간 장면의 조명 데이터는 건드리지 않도록 연결을 먼저 끊음
        Lightmapping.lightingDataAsset = null;
        EditorSceneManager.SaveScene(scene);
        Lightmapping.Bake();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[S25] scene saved: " + MainScene);
    }

    // 마당에서 낮은 각도로 정자를 바라보는 고정 카메라. 클릭·드래그가 걷기 조작과 겹치지 않게 SceneWalker는 끔
    static void UseYardCamera()
    {
        var walker = GameObject.Find("SceneWalker");
        var original = walker.GetComponentInChildren<Camera>();
        var camGo = Object.Instantiate(original.gameObject);   // 카메라 설정(포스트프로세싱 등)을 그대로 복사
        camGo.name = "Main Camera";
        walker.SetActive(false);

        camGo.transform.position = new Vector3(0.4f, 0.85f, 13f);
        camGo.transform.LookAt(new Vector3(0f, 0.6f, 6f));
        camGo.GetComponent<Camera>().fieldOfView = 55f;
    }

    // 마당의 등불 두 개: 밤에도 웅덩이에 비칠 밝은 물체 (움직이지 않으므로 Baked 프로브에 담김)
    static void AddYardLamps()
    {
        var post = LitMaterial("Assets/S25/Mat_S25_LampPost.mat", new Color(0.12f, 0.07f, 0.04f), Color.black);
        var red  = LitMaterial("Assets/S25/Mat_S25_LampRed.mat",  new Color(0.5f, 0.08f, 0.04f), new Color(5f, 1.1f, 0.35f));
        var blue = LitMaterial("Assets/S25/Mat_S25_LampBlue.mat", new Color(0.05f, 0.12f, 0.5f), new Color(0.45f, 1.4f, 5f));

        var root = new GameObject("S25_YardLamps");
        YardLamp(root.transform, "Lamp_Red",  new Vector3(-2.4f, 0f, 6.2f), post, red,  new Color(1f, 0.55f, 0.3f));
        YardLamp(root.transform, "Lamp_Blue", new Vector3( 2.4f, 0f, 6.2f), post, blue, new Color(0.4f, 0.6f, 1f));
    }

    static void YardLamp(Transform root, string name, Vector3 foot, Material postMat, Material lampMat, Color lightColor)
    {
        var lamp = new GameObject(name);
        lamp.transform.SetParent(root, false);
        lamp.transform.position = foot;
        Part(lamp.transform, PrimitiveType.Cylinder, "Post", new Vector3(0f, 0.7f, 0f),  new Vector3(0.1f, 0.7f, 0.1f),    postMat);
        Part(lamp.transform, PrimitiveType.Cylinder, "Body", new Vector3(0f, 1.62f, 0f), new Vector3(0.38f, 0.22f, 0.38f), lampMat);
        Part(lamp.transform, PrimitiveType.Cylinder, "Cap",  new Vector3(0f, 1.87f, 0f), new Vector3(0.46f, 0.03f, 0.46f), postMat);

        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(lamp.transform, false);
        light.transform.localPosition = new Vector3(0f, 1.62f, 0.35f);
        light.type = LightType.Point;
        light.color = lightColor;
        light.intensity = 4f;
        light.range = 6f;
    }

    static void Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // 바닥 클릭을 가로막지 않게 함
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;     // 안에 둔 조명을 가리지 않게 함
    }

    static Material LitMaterial(string path, Color baseColor, Color emission)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", baseColor);
        if (emission.maxColorComponent > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject PuddleDecalPrefab()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(PuddleMat);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(PuddleGraph));
            AssetDatabase.CreateAsset(material, PuddleMat);
        }

        var go = new GameObject("S25_Decal_Puddle");
        var projector = go.AddComponent<DecalProjector>();
        projector.material = material;
        projector.size = new Vector3(1.4f, 1.4f, 0.5f);   // Width, Height, Projection Depth
        projector.pivot = Vector3.zero;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PuddlePrefab);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // 바닥을 클릭하거나 끌면 웅덩이 데칼을 찍음
    static void AddPuddleSpawner(GameObject ground, GameObject prefab)
    {
        var spawner = new GameObject("DecalSpawner").AddComponent<Actor_SpawnDecal>();
        spawner.DecalPrefab = prefab;
        spawner.AlignToPath = true;

        // 클릭용 Trigger는 수업처럼 꺼 둠. 드래그용은 누른 순간에도 한 번 찍으므로 클릭도 함께 처리함
        var click = ground.AddComponent<Trigger_OnClickSurface>();
        if (click.OnClick == null) click.OnClick = new UnityEngine.Events.UnityEvent<Vector3, Vector3>();
        UnityEventTools.AddPersistentListener(click.OnClick, spawner.SpawnAt);
        click.enabled = false;

        var drag = ground.AddComponent<Trigger_OnDragSurface>();
        drag.Spacing = 0.45f;
        if (drag.OnDrag == null) drag.OnDrag = new UnityEngine.Events.UnityEvent<Vector3, Vector3>();
        if (drag.OnDragEnd == null) drag.OnDragEnd = new UnityEngine.Events.UnityEvent();
        UnityEventTools.AddPersistentListener(drag.OnDrag, spawner.SpawnAt);
        UnityEventTools.AddPersistentListener(drag.OnDragEnd, spawner.EndPath);
    }

    static void AddReflectionProbe(GameObject ground)
    {
        // 비칠 물체: 바닥, 정자, 돌 책상, 정자 안 등, 마당 등불
        foreach (var name in new[] { "Plane_Ground", "Pavilion", "Table", "Lamp_Light", "S25_YardLamps" })
        {
            var root = GameObject.Find(name);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags | StaticEditorFlags.ReflectionProbeStatic);
            }
        }

        var go = new GameObject("ReflectionProbe_Yard");
        go.transform.position = new Vector3(0f, 1.0f, 8f);
        var probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;
        probe.resolution = 1024;
        probe.hdr = true;
        probe.boxProjection = true;
        // 상자: 정자 뒷면(z = 4.6)부터 카메라 뒤(z = 15)까지. 정자가 상자 벽에 오게 해 비친 위치가 덜 어긋남
        Vector3 min = new Vector3(-6f, -0.1f, 4.6f);
        Vector3 max = new Vector3(6f, 6f, 15f);
        probe.size = max - min;
        probe.center = (min + max) * 0.5f - go.transform.position;
    }
}
