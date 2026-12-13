using UnityEngine;

// 밤하늘 배경 별: 북두칠성 말고도 희미한 별을 흩뿌려 하늘이 비어 보이지 않게 함
// 별은 장면 중심을 둘러싼 반구(위쪽 절반) 위의 점에 놓고, GL 사각형을 카메라 쪽으로 돌려 십자 모양으로 그림 (S06 GL)
// 점의 위치는 고정된 난수(seed)로 만들어 매번 같고, 별마다 밝기와 깜빡이는 빠르기를 다르게 줌
[ExecuteAlways]
public class Final_BackgroundStars : MonoBehaviour
{
    [SerializeField] Material glMaterial;                          // 더하기 블렌딩 Mid_GLLine 재질
    [SerializeField, Range(20, 400)] int count = 160;
    [SerializeField] float radius = 70f;                           // 별이 놓이는 반구의 반지름
    [SerializeField] Vector3 center = new Vector3(0f, 0f, 10f);
    [SerializeField] float minElevation = 8f;                      // 지평선 위 최소 각도 (도)
    [SerializeField] float size = 0.26f;
    [SerializeField] int seed = 2371014;
    [SerializeField] Color color = new Color(0.8f, 0.85f, 1f);

    Vector3[] directions;
    float[] brightness, speed;

    void Build()
    {
        var random = new System.Random(seed);
        directions = new Vector3[count];
        brightness = new float[count];
        speed = new float[count];
        for (int i = 0; i < count; i++)
        {
            float azimuth = (float)random.NextDouble() * 2f * Mathf.PI;
            // 위쪽 반구에 고르게: sin(고도)가 균일하게 되도록 뽑음
            float sinMin = Mathf.Sin(minElevation * Mathf.Deg2Rad);
            float sinElev = sinMin + (float)random.NextDouble() * (1f - sinMin);
            float cosElev = Mathf.Sqrt(1f - sinElev * sinElev);
            directions[i] = new Vector3(Mathf.Cos(azimuth) * cosElev, sinElev, Mathf.Sin(azimuth) * cosElev);
            brightness[i] = 0.25f + 0.75f * Mathf.Pow((float)random.NextDouble(), 2f);
            speed[i] = 0.6f + (float)random.NextDouble() * 1.8f;
        }
    }

    void OnRenderObject()
    {
        Camera cam = Camera.current != null ? Camera.current : Camera.main;
        if (glMaterial == null || cam == null) return;
        if (directions == null || directions.Length != count) Build();

        Vector3 right = cam.transform.right, up = cam.transform.up;
        glMaterial.SetPass(0);
        GL.Begin(GL.QUADS);
        for (int i = 0; i < count; i++)
        {
            float twinkle = 0.75f + 0.25f * Mathf.Sin(Time.time * speed[i] + i);
            GL.Color(color * (brightness[i] * twinkle * 0.7f));
            Vector3 p = center + directions[i] * radius;
            float s = size * (0.6f + brightness[i]);
            // 가는 십자 두 개 (가로, 세로)
            Quad(p, right * s, up * (s * 0.12f));
            Quad(p, right * (s * 0.12f), up * s);
        }
        GL.End();
    }

    static void Quad(Vector3 p, Vector3 a, Vector3 b)
    {
        GL.Vertex(p - a - b); GL.Vertex(p + a - b); GL.Vertex(p + a + b); GL.Vertex(p - a + b);
    }
}
