using UnityEngine;

// 달의 위상: 위상 각도(_PhaseAngle)를 셰이더(CG/Final_MoonPhase)에 넘겨 줌
// 셰이더가 카메라 기준으로 태양 방향을 만들기 때문에 어디서 봐도 같은 위상으로 보임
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

    MeshRenderer meshRenderer;

    void Update()
    {
        ApplyAt(Time.time);
    }

    public void ApplyAt(float time)
    {
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        Material material = meshRenderer.sharedMaterial;
        if (material == null || !material.HasProperty("_PhaseAngle")) return;

        float angle = autoCycle
            ? Mathf.Lerp(cycleRange.x, cycleRange.y, 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * time / cycleSeconds))
            : phaseAngle;

        material.SetFloat("_PhaseAngle", angle);
    }
}
