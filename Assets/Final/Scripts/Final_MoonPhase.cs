using UnityEngine;

// 달의 위상: 태양이 달을 비추는 방향(_SunDir)을 셰이더(CG/Final_MoonPhase)에 넘겨 줌
// 달은 관찰자를 향한 면이 보이므로, 태양 방향 = 관찰자 쪽 방향과 옆 방향(오른쪽)을 phaseAngle로 섞은 것
//   phaseAngle 0°  : 태양이 관찰자 뒤 → 보름달
//   phaseAngle 90° : 태양이 옆 → 반달
// autoCycle이 켜져 있으면 두 각도 사이를 천천히 오가며 달이 차고 이움
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class Final_MoonPhase : MonoBehaviour
{
    [SerializeField] bool autoCycle = true;
    [SerializeField, Range(0f, 180f)] float phaseAngle = 40f;                 // autoCycle이 꺼져 있을 때의 위상 각도
    [SerializeField] Vector2 cycleRange = new Vector2(15f, 85f);              // autoCycle이 오가는 각도 범위
    [SerializeField] float cycleSeconds = 40f;                                // 한 번 차고 이우는 데 걸리는 시간
    [SerializeField] Vector3 viewPoint = new Vector3(0f, 1.6f, 6f);           // 달을 바라보는 기준 위치 (정자 앞마당)

    MeshRenderer meshRenderer;

    void Update()
    {
        ApplyAt(Time.time);
    }

    public void ApplyAt(float time)
    {
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        Material material = meshRenderer.sharedMaterial;
        if (material == null || !material.HasProperty("_SunDir")) return;

        float angle = autoCycle
            ? Mathf.Lerp(cycleRange.x, cycleRange.y, 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * time / cycleSeconds))
            : phaseAngle;

        Vector3 toViewer = (viewPoint - transform.position).normalized;       // 달에서 관찰자를 보는 방향
        Vector3 right = Vector3.Cross(toViewer, Vector3.up).normalized;       // 관찰자 화면의 오른쪽
        float rad = angle * Mathf.Deg2Rad;
        Vector3 sunDirection = Mathf.Cos(rad) * toViewer + Mathf.Sin(rad) * right;
        material.SetVector("_SunDir", sunDirection);
    }
}
