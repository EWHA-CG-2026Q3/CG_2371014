using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

// 카메라 경로: 제어점(knot)을 직접 놓은 Spline을 따라 카메라가 장면의 요구 항목들을 차례로 보여 줌
//   위치: Spline 위의 점 S(t) (t는 0~1, 경로를 따라 균일하게 진행)
//   바라보는 곳: LookKey 목록의 물체들을 시간 순서로 따라가며, 각 구간의 앞 절반은 그 물체를 계속 바라보고
//               뒤 절반에 다음 물체 쪽으로 부드럽게(smoothstep) 고개를 돌림
// Play 중 P 키로 시작하고 끔. 시작하면 SceneWalker의 카메라와 이동을 잠시 끄고 이 카메라로 바꿈
[RequireComponent(typeof(SplineContainer))]
public class Final_CameraPath : MonoBehaviour
{
    [System.Serializable]
    public struct LookKey
    {
        public string label;       // 이 구간이 보여 주는 항목 (설명용)
        [Range(0f, 1f)] public float t;   // 경로 진행도 (0 = 시작, 1 = 끝)
        public Transform target;   // 바라볼 물체
        public Vector3 offset;     // 물체 위치에서 얼마나 떨어진 곳을 볼지
    }

    [SerializeField] Camera pathCamera;
    [SerializeField] Camera walkerCamera;
    [SerializeField] Behaviour walkerController;      // 경로 중에 끌 SceneWalker
    [SerializeField] float duration = 70f;            // 경로를 한 바퀴 도는 데 걸리는 시간 (초)
    [SerializeField] float holdAtEnd = 1.5f;          // 끝에서 잠시 멈추는 시간
    [SerializeField] bool playOnStart = false;
    [SerializeField] LookKey[] looks;

    SplineContainer container;
    bool playing;
    float elapsed;

    void Awake()
    {
        container = GetComponent<SplineContainer>();
    }

    void Start()
    {
        if (pathCamera != null) pathCamera.enabled = false;
        if (playOnStart) Begin();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.pKey.wasPressedThisFrame)
        {
            if (playing) End(); else Begin();
        }
        if (!playing) return;

        elapsed += Time.deltaTime;
        ApplyAt(Mathf.Clamp01(elapsed / duration));
        if (elapsed >= duration + holdAtEnd) End();
    }

    void Begin()
    {
        if (container == null) container = GetComponent<SplineContainer>();
        elapsed = 0f;
        playing = true;
        if (walkerCamera != null) walkerCamera.enabled = false;
        if (walkerController != null) walkerController.enabled = false;
        pathCamera.enabled = true;
        ApplyAt(0f);
    }

    void End()
    {
        playing = false;
        pathCamera.enabled = false;
        if (walkerCamera != null) walkerCamera.enabled = true;
        if (walkerController != null) walkerController.enabled = true;
    }

    // 진행도 t에서 카메라의 위치와 방향을 정함
    public void ApplyAt(float t)
    {
        if (container == null) container = GetComponent<SplineContainer>();
        Vector3 position = container.EvaluatePosition(t);
        Vector3 look = LookPointAt(t);
        pathCamera.transform.position = position;
        Vector3 direction = look - position;
        if (direction.sqrMagnitude > 0.0001f)
            pathCamera.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    Vector3 LookPointAt(float t)
    {
        if (looks == null || looks.Length == 0) return transform.position;
        if (t <= looks[0].t) return PointOf(looks[0]);
        for (int i = 0; i < looks.Length - 1; i++)
        {
            if (t > looks[i + 1].t) continue;
            float u = Mathf.InverseLerp(looks[i].t, looks[i + 1].t, t);   // 이 구간에서의 진행 (0~1)
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, u));   // 앞 절반은 머물고 뒤 절반에 돌림
            return Vector3.Lerp(PointOf(looks[i]), PointOf(looks[i + 1]), blend);
        }
        return PointOf(looks[looks.Length - 1]);
    }

    static Vector3 PointOf(LookKey key)
    {
        return (key.target != null ? key.target.position : Vector3.zero) + key.offset;
    }

#if UNITY_EDITOR
    // Scene 뷰에서 경로와 제어점이 보이게 그림 (경로: 노란 선, 제어점: 파란 구)
    void OnDrawGizmos()
    {
        var sc = GetComponent<SplineContainer>();
        if (sc == null || sc.Spline == null || sc.Spline.Count < 2) return;

        Gizmos.color = new Color(1f, 0.85f, 0.2f);
        Vector3 previous = sc.EvaluatePosition(0f);
        for (int i = 1; i <= 120; i++)
        {
            Vector3 next = sc.EvaluatePosition(i / 120f);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }

        Gizmos.color = new Color(0.4f, 0.6f, 1f);
        for (int i = 0; i < sc.Spline.Count; i++)
            Gizmos.DrawSphere(sc.transform.TransformPoint(sc.Spline[i].Position), 0.12f);
    }
#endif
}
