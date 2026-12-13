using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 연못 평면 반사: 수면(y = 높이)을 기준으로 카메라를 뒤집은 반사 카메라가 장면을 한 번 더 그려 RenderTexture에 담음
// 연못 셰이더(CG/Final_PondWater)가 이 그림을 화면 좌표로 읽어 수면에 입힘 → 석등·정자·풍등이 연못에 그대로 비침
//
//   수면의 평면 (n, d):  n = (0, 1, 0),  d = −높이
//   반사 행렬 R (4×4):   점 p를 수면 반대편으로 옮김  p′ = p − 2(n·p + d)·n
//   반사 카메라의 worldToCamera = 원래 카메라의 worldToCamera × R
//   (거울에 비치면 좌우 방향이 뒤집혀 삼각형 감기 순서가 반대가 되므로 GL.invertCulling을 켬)
[ExecuteAlways]
public class Final_PlanarReflection : MonoBehaviour
{
    [SerializeField] float waterHeight = 0.03f;
    [SerializeField, Range(0.2f, 1f)] float resolutionScale = 0.6f;   // 화면 크기 대비 반사 그림의 크기
    [SerializeField] LayerMask cullingMask = ~0;

    Camera reflectionCamera;
    RenderTexture target;
    static bool rendering;

    void OnEnable() { RenderPipelineManager.beginCameraRendering += OnBeginCamera; }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        if (reflectionCamera != null) DestroyImmediate(reflectionCamera.gameObject);
        if (target != null) { target.Release(); DestroyImmediate(target); }
    }

    void OnBeginCamera(ScriptableRenderContext context, Camera cam)
    {
        if (rendering || cam.cameraType == CameraType.Reflection || cam.cameraType == CameraType.Preview) return;
        if (cam.name == "FinalReflectionCamera") return;
        if (cam.transform.position.y <= waterHeight) return;   // 수면 아래에서는 반사 없음

        rendering = true;
        EnsureResources(cam);

        // 반사 행렬 (n = (0,1,0), d = −waterHeight)
        float d = -waterHeight;
        Matrix4x4 R = Matrix4x4.identity;
        R.m11 = -1f; R.m13 = -2f * d;   // y′ = −y − 2d

        reflectionCamera.CopyFrom(cam);
        reflectionCamera.name = "FinalReflectionCamera";
        reflectionCamera.cameraType = CameraType.Game;
        reflectionCamera.cullingMask = cullingMask;
        reflectionCamera.targetTexture = target;
        reflectionCamera.worldToCameraMatrix = cam.worldToCameraMatrix * R;

        // 수면 아래 물체를 잘라내는 비스듬한 근평면
        Vector3 planePos = new Vector3(0f, waterHeight, 0f);
        Vector4 plane = CameraSpacePlane(reflectionCamera, planePos, Vector3.up, 1f);
        reflectionCamera.projectionMatrix = cam.CalculateObliqueMatrix(plane);

        var data = reflectionCamera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.requiresDepthOption = CameraOverrideOption.Off;
        data.requiresColorOption = CameraOverrideOption.Off;

        GL.invertCulling = true;
        var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
        if (RenderPipeline.SupportsRenderRequest(reflectionCamera, request))
            RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
        GL.invertCulling = false;

        Shader.SetGlobalTexture("_FinalPondReflection", target);
        rendering = false;
    }

    void EnsureResources(Camera cam)
    {
        int w = Mathf.Max(64, (int)(cam.pixelWidth * resolutionScale));
        int h = Mathf.Max(64, (int)(cam.pixelHeight * resolutionScale));
        if (target == null || target.width != w || target.height != h)
        {
            if (target != null) { target.Release(); DestroyImmediate(target); }
            target = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "Final_PondReflection" };
            target.hideFlags = HideFlags.HideAndDontSave;
        }
        if (reflectionCamera == null)
        {
            var go = new GameObject("FinalReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
            reflectionCamera = go.AddComponent<Camera>();
            reflectionCamera.enabled = false;
        }
    }

    // 평면을 카메라 공간의 (법선, 거리)로 바꿈 (비스듬한 근평면 계산용)
    static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
    {
        Matrix4x4 m = cam.worldToCameraMatrix;
        Vector3 cpos = m.MultiplyPoint(pos);
        Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
        return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
    }
}
