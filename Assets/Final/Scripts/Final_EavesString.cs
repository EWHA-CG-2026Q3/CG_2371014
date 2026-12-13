using UnityEngine;

// 처마 끝 풍등 줄: 처마의 한 점에서 마당의 기둥(석등, 등롱 지주)으로 늘어진 곡선 줄
// 줄은 2차 Bézier 곡선 B(t) = (1−t)²·A + 2(1−t)t·C + t²·B 로 그림 (C는 가운데에서 sag의 두 배만큼 아래에 둔 제어점)
// 줄에 매달린 작은 풍등들은 이 스크립트의 자식 오브젝트로 두고, 각자 줄 위의 점에서 흔들림 (Mid_HangingLantern)
[ExecuteAlways]
public class Final_EavesString : MonoBehaviour
{
    [SerializeField] Vector3 anchorA = new Vector3(2.45f, 4.05f, 4.75f);   // 처마 쪽 끝
    [SerializeField] Vector3 anchorB = new Vector3(4.6f, 2.25f, 8.7f);     // 마당 기둥 쪽 끝
    [SerializeField] float sag = 0.9f;                                      // 줄 가운데가 처지는 깊이 (m)
    [SerializeField] Material glMaterial;                                   // 줄을 그릴 Mid_GLLine 재질
    [SerializeField] Color stringColor = new Color(0.75f, 0.55f, 0.28f);
    [SerializeField] float width = 0.025f;                                  // 줄 굵기 (m)
    [SerializeField, Range(8, 64)] int segments = 40;

    // 줄 위의 점: t = 0은 A, t = 1은 B
    public static Vector3 PointAt(Vector3 a, Vector3 b, float sag, float t)
    {
        Vector3 control = (a + b) * 0.5f + Vector3.down * (2f * sag);
        float r = 1f - t;
        return r * r * a + 2f * r * t * control + t * t * b;
    }

    public Vector3 PointAt(float t) => PointAt(anchorA, anchorB, sag, t);

    void OnRenderObject()
    {
        Camera cam = Camera.current != null ? Camera.current : Camera.main;
        if (glMaterial == null || cam == null) return;

        glMaterial.SetPass(0);
        GL.Begin(GL.QUADS);
        GL.Color(stringColor);
        Vector3 previous = PointAt(0f);
        for (int i = 1; i <= segments; i++)
        {
            Vector3 next = PointAt((float)i / segments);
            // 선 방향과 카메라 방향에 모두 수직인 쪽으로 두께를 줌 (카메라를 향한 얇은 사각형)
            Vector3 side = Vector3.Cross(next - previous, previous - cam.transform.position).normalized * (width * 0.5f);
            GL.Vertex(previous - side);
            GL.Vertex(previous + side);
            GL.Vertex(next + side);
            GL.Vertex(next - side);
            previous = next;
        }
        GL.End();
    }
}
