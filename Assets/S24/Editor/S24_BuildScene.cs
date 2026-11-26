using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

// S24 실습 씬(Assets/S24/S24.unity)을 만들어 주는 에디터 스크립트.
// 메뉴: CG > S24 > Build Scene  (배치 모드: -executeMethod S24_BuildScene.Build)
public static class S24_BuildScene
{
    const string PavilionPrefab = "Assets/ThirdParty/Pavilion/Prefabs/Pavilion.prefab";
    const string GroundPrefab   = "Assets/ThirdParty/Pavilion/Prefabs/Plane_Ground.prefab";
    const string ShieldModel    = "Assets/S24/S24_AlphaBlending/Shield.fbx";
    const string WaterTexture   = "Assets/S24/S24_AlphaBlending/Water_seamless.png";
    const string ShaderGraph    = "Assets/S24/S24_SG_Shield.shadergraph";
    const string MaterialPath   = "Assets/S24/Mat_S24_SG_Shield.mat";
    const string ScenePath      = "Assets/S24/S24.unity";
    const string SkyMaterial    = "Assets/Mid/Materials/Mat_Mid_NightSky.mat";

    [MenuItem("CG/S24/Build Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        BuildBackground();

        var material = ShieldMaterial(ShaderGraph, MaterialPath);
        Shield("Shield", new Vector3(0f, 1.7f, -7.5f), material);

        var cam = Camera.main;
        cam.transform.position = new Vector3(0f, 1.85f, -11f);
        cam.transform.LookAt(new Vector3(0f, 1.65f, -7.5f));
        cam.fieldOfView = 45f;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[S24] scene saved: " + ScenePath);
    }

    // 투명한 실드 너머로 보일 배경: 바닥 + 정자
    public static void BuildBackground()
    {
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefab));
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PavilionPrefab));

        // 더하기(Additive) 블렌딩의 빛과 링이 잘 보이도록 어두운 저녁 하늘과 약한 햇빛을 씀
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterial);
        var sun = Object.FindFirstObjectByType<Light>();
        sun.intensity = 0.7f;
        sun.color = new Color(0.75f, 0.8f, 1f);
    }

    // 셰이더 그래프로 재질을 만들고(이미 있으면 그대로 둠) 물 텍스처를 넣음
    public static Material ShieldMaterial(string graphPath, string materialPath)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material != null) return material;

        material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(graphPath));
        material.SetTexture("_WaterTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterTexture));
        AssetDatabase.CreateAsset(material, materialPath);
        return material;
    }

    // 실드 하나: 메시 + MeshCollider + Trigger_OnClickPoint → Actor_SetImpactProperty 연결
    public static GameObject Shield(string name, Vector3 position, Material material)
    {
        Mesh mesh = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ShieldModel))
            if (asset is Mesh m) mesh = m;

        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // 볼록한 쪽이 카메라를 향함
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;

        var trigger = go.AddComponent<Trigger_OnClickPoint>();
        var actor = go.AddComponent<Actor_SetImpactProperty>();
        if (trigger.OnClick == null) trigger.OnClick = new UnityEngine.Events.UnityEvent<Vector3>();
        // Inspector에서 Dynamic Vector3의 Actor_SetImpact를 고른 것과 같음
        UnityEventTools.AddPersistentListener(trigger.OnClick, actor.Actor_SetImpact);
        return go;
    }
}
