using UnityEngine;

// 풍등의 상승 구간을 직선 보간 대신 3차 Bézier 곡선으로 바꾸고, 곡선의 진행 방향으로 풍등이 기울어지게 함
// (Mid_LanternFlight를 이어받아 ApplyAt만 새로 씀: 점화와 별이 되는 구간, 불꽃(자식)과 별자리 연결은 그대로)
//
//   위치:  B(s) = (1−s)³·P0 + 3(1−s)²s·P1 + 3(1−s)s²·P2 + s³·P3
//          P0 = 마당 출발점, P3 = 맡은 별, P1과 P2는 제어점
//          P1은 출발점 위쪽에서 옆으로 벌어지고, P2는 별에 닿기 직전 반대쪽에서 들어옴 → S자로 휘는 경로
//   회전:  접선 B′(s)를 위쪽(0, 1, 0)과 섞은 방향으로 풍등의 위쪽 축을 기울임 (Rz, Rx)
//          → 곡선이 휘는 쪽으로 풍등이 몸을 기울이며 날아감
//   행렬:  M = T(위치) × Rz × Rx × Ry(천천히 도는 회전) × S(크기)
public class Final_LanternFlight : Mid_LanternFlight
{
    [Header("곡선 경로 (3차 Bézier)")]
    [SerializeField] float swingWidth = 2.6f;                      // 경로가 옆으로 휘는 정도 (m)
    [SerializeField, Range(0f, 1f)] float leanStrength = 0.45f;    // 진행 방향으로 기울어지는 정도 (0 = 안 기울임)
    [SerializeField] float wobble = 0.12f;                         // 바람에 살짝 흔들리는 폭 (m)

    [Header("풍등마다 다르게")]
    [SerializeField] float sizeMultiplier = 1f;                    // 이 풍등의 크기 배율
    const float IgniteSpan = 0.14f;                                // 점화 구간을 길게: 땅에서 갑자기 생기지 않고 커지며 떠오름
    const float IgniteLift = 0.05f;                                // 점화 동안 곡선을 따라 미리 올라가는 비율

    public override void ApplyAt(float time)
    {
        if (lanternMesh == null) lanternMesh = GetComponent<Mid_LanternMesh>();
        if (lanternMesh.BaseVertices == null) lanternMesh.Build();

        // 한살이 진행도 u: 0 → 1을 계속 반복
        float u = Mathf.Repeat(time + phase, period) / period;

        Vector3 p0 = startPoint;
        Vector3 p3 = constellation != null
            ? constellation.GetStarPosition(starIndex)
            : startPoint + new Vector3(0f, 12f, 15f);
        ControlPoints(p0, p3, out Vector3 p1, out Vector3 p2);

        Vector3 position;
        Vector3 tangent = Vector3.up;
        float scale;

        if (u < IgniteSpan)
        {
            // 점화: 땅에서 불이 켜지며 서서히 커지고, 커지는 동안 곡선을 따라 조금 떠오름
            float k = u / IgniteSpan;
            float smooth = Mathf.SmoothStep(0f, 1f, k);
            position = Bezier(p0, p1, p2, p3, IgniteLift * smooth);
            tangent = BezierTangent(p0, p1, p2, p3, IgniteLift * smooth).normalized;
            scale = smooth;
            becameStar = false;
        }
        else if (u < RiseEnd)
        {
            // 상승: 점화가 끝난 자리(IgniteLift)에서 별까지 Bézier 곡선을 따라감. 위로 갈수록 느려지도록 ease-out
            float k = (u - IgniteSpan) / (RiseEnd - IgniteSpan);
            float s = IgniteLift + (1f - IgniteLift) * (1f - (1f - k) * (1f - k));
            position = Bezier(p0, p1, p2, p3, s);
            tangent = BezierTangent(p0, p1, p2, p3, s).normalized;
            // 바람에 살짝 흔들림: 출발과 도착에서는 0, 가운데에서 가장 큼
            position.x += Mathf.Sin(time * 0.8f + phase) * wobble * Mathf.Sin(Mathf.PI * s);
            scale = 1f;
            becameStar = false;
        }
        else
        {
            // 별이 됨: 별 위치에서 작아지며 사라짐. 이 구간에 들어서는 순간 별이 켜짐
            float k = (u - RiseEnd) / (1f - RiseEnd);
            position = p3;
            scale = 1f - Mathf.SmoothStep(0f, 1f, k);
            if (!becameStar)
            {
                becameStar = true;
                if (constellation != null) constellation.Ignite(starIndex, time);
            }
        }

        // 위쪽 축을 접선 쪽으로 기울임: Rz(+)는 위쪽을 −x로, Rx(+)는 위쪽을 +z로 눕히므로 부호를 맞춤
        Vector3 tiltDir = Vector3.Slerp(Vector3.up, tangent, leanStrength);
        float rollZ = -Mathf.Atan2(tiltDir.x, tiltDir.y) * Mathf.Rad2Deg
                    + Mathf.Sin(time * 1.3f + phase * 2f) * tiltAngle * 0.4f;
        float pitchX = Mathf.Atan2(tiltDir.z, tiltDir.y) * Mathf.Rad2Deg;
        float spin = (time + phase) * spinSpeed;

        // M = T × Rz × Rx × Ry × S
        CurrentMatrix = Mid_Matrix.Multiply(
            Mid_Matrix.Translate(position),
            Mid_Matrix.RotateZ(rollZ),
            Mid_Matrix.RotateX(pitchX),
            Mid_Matrix.RotateY(spin),
            Mid_Matrix.Scale(Vector3.one * (scale * sizeMultiplier)));
        CurrentScale = scale;

        Mesh mesh = lanternMesh.Mesh;
        mesh.vertices = Mid_Matrix.MultiplyPoints(CurrentMatrix, lanternMesh.BaseVertices);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // 제어점 P1, P2: 풍등마다 옆으로 벌어지는 쪽(side)이 번갈아 달라서 경로가 서로 다름
    void ControlPoints(Vector3 p0, Vector3 p3, out Vector3 p1, out Vector3 p2)
    {
        Vector3 d = p3 - p0;
        Vector3 right = Vector3.Cross(d, Vector3.up).normalized;
        float side = starIndex % 2 == 0 ? 1f : -1f;
        p1 = p0 + Vector3.up * (0.5f * d.y) + right * (swingWidth * side);
        p2 = p3 - d.normalized * (0.3f * d.magnitude) - right * (swingWidth * 0.7f * side);
    }

    public static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float s)
    {
        float r = 1f - s;
        return r * r * r * p0 + 3f * r * r * s * p1 + 3f * r * s * s * p2 + s * s * s * p3;
    }

    // 도함수 B′(s): 곡선이 나아가는 방향
    public static Vector3 BezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float s)
    {
        float r = 1f - s;
        return 3f * r * r * (p1 - p0) + 6f * r * s * (p2 - p1) + 3f * s * s * (p3 - p2);
    }
}
