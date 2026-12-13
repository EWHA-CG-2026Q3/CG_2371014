using UnityEngine;

// 이름표 오브젝트가 풍등을 따라다니게 함
// 풍등은 Transform이 아니라 메시 정점에 행렬을 곱해서 움직이므로, 풍등 오브젝트의 Transform은 원점에 그대로 있음
// 그래서 풍등의 행렬(CurrentMatrix)에 풍등 안의 한 점(0, 0.3, 0)을 곱한 자리를 이름표 위치로 씀
[DefaultExecutionOrder(200)]   // 풍등이 이번 프레임의 행렬을 계산한 다음에 실행
public class Final_FollowLantern : MonoBehaviour
{
    [SerializeField] Mid_LanternFlight lantern;
    [SerializeField] Vector3 localPoint = new Vector3(0f, 0.3f, 0f);

    void LateUpdate()
    {
        if (lantern == null) return;
        transform.position = Mid_Matrix.MultiplyPoint(lantern.CurrentMatrix, localPoint);
    }
}
