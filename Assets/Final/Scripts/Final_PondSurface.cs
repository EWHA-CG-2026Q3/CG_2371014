using UnityEngine;

// 달빛 연못 수면: 제어점 격자(n × n)로 만든 Bézier 곡면 메시
//
//   S(u, v) = Σᵢ Σⱼ  Bᵢ(u) · Bⱼ(v) · Pᵢⱼ        (i, j = 0 … n−1)
//   Bᵢ(t)  = C(n−1, i) · tⁱ · (1−t)^(n−1−i)      (Bernstein 다항식)
//
// S23의 BilinearPatch는 네 모서리만 섞는 2×2 곡면이지만, 여기서는 제어점을 3×3~8×8로 늘려 차수를 높이고
// 제어점의 높이를 시간에 따라 움직여서 곡면이 물결치게 함. 곡면은 제어점을 지나지 않고 부드럽게 따라가기만 함
// (모서리 4개만 제어점을 지남). 가장자리 제어점은 조금만 움직여서 둘레는 잔잔하게 둠
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_PondSurface : MonoBehaviour
{
    [Header("제어점 격자")]
    [SerializeField, Range(3, 8)] int controlCount = 5;            // 한 변의 제어점 수 (곡면의 차수 = 이 값 − 1)
    [SerializeField] Vector2 size = new Vector2(7f, 5f);           // 연못의 가로(x), 세로(z) 크기 (m)
    [SerializeField, Range(0f, 1f)] float roundness = 1f;           // 제어점 격자를 원으로 펴는 정도 (0 = 사각형, 1 = 타원)
    [Header("물결")]
    [SerializeField] float amplitude = 0.09f;                      // 제어점이 위아래로 움직이는 크기 (m)
    [SerializeField] float speed = 0.8f;                           // 물결 빠르기
    [SerializeField, Range(0f, 1f)] float edgeCalm = 0.25f;        // 가장자리 제어점이 움직이는 비율
    [Header("곡면을 그리는 격자")]
    [SerializeField, Range(8, 64)] int resolution = 32;            // 곡면을 몇 칸으로 나눠 그릴지
    [SerializeField] float uvTiling = 3f;

    Mesh mesh;
    Vector3[] vertices;
    Vector2[] uv;
    int builtResolution = -1;

    void OnEnable()
    {
        EnsureMesh();
        Rebuild(Time.realtimeSinceStartup);
    }

    void Update()
    {
        Rebuild(Time.realtimeSinceStartup);
    }

    void EnsureMesh()
    {
        if (mesh != null) return;
        mesh = new Mesh { name = "Final_PondSurface" };
        mesh.hideFlags = HideFlags.HideAndDontSave;   // 씬에 저장하지 않고, 켜질 때마다 코드로 다시 만듦
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // time 시각의 곡면을 계산해서 메시에 반영
    public void Rebuild(float time)
    {
        EnsureMesh();
        int n = controlCount;
        int degree = n - 1;
        int res = resolution;

        // 1단계: 제어점 격자 P[i, j]
        Vector3[,] P = new Vector3[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                float fi = (float)i / degree;    // 0 ~ 1
                float fj = (float)j / degree;
                // 격자 위치 (−1 ~ 1)
                float nx = (fi - 0.5f) * 2f;
                float nz = (fj - 0.5f) * 2f;

                // 정사각형 격자를 원(타원)으로 펴는 사상: (x, z) → (x·√(1 − z²/2), z·√(1 − x²/2))
                // 모서리 제어점도 원 위에 놓여서 연못 둘레가 둥글어짐. roundness가 0이면 사각형, 1이면 완전한 타원
                float ex = nx * Mathf.Sqrt(1f - nz * nz * 0.5f);
                float ez = nz * Mathf.Sqrt(1f - nx * nx * 0.5f);
                float x = Mathf.Lerp(nx, ex, roundness) * size.x * 0.5f;
                float z = Mathf.Lerp(nz, ez, roundness) * size.y * 0.5f;

                // 제어점의 높이: 위상이 다른 사인파 두 개를 더함
                float wave = Mathf.Sin(time * speed + i * 1.7f + j * 1.1f)
                           + 0.5f * Mathf.Sin(time * speed * 1.6f - i * 0.9f + j * 2.3f);
                bool edge = i == 0 || j == 0 || i == degree || j == degree;
                float y = amplitude * wave * (edge ? edgeCalm : 1f);

                P[i, j] = new Vector3(x, y, z);
            }
        }

        // 2단계: Bernstein 값을 미리 계산 B[칸 번호, i]
        float[,] B = new float[res + 1, n];
        for (int a = 0; a <= res; a++)
        {
            float t = (float)a / res;
            for (int i = 0; i < n; i++)
                B[a, i] = Binomial(degree, i) * Mathf.Pow(t, i) * Mathf.Pow(1f - t, degree - i);
        }

        // 3단계: 곡면 위의 점 S(u, v) = ΣΣ Bᵢ(u) Bⱼ(v) Pᵢⱼ
        int count = (res + 1) * (res + 1);
        if (builtResolution != res || vertices == null || vertices.Length != count)
        {
            vertices = new Vector3[count];
            uv = new Vector2[count];
            int[] triangles = new int[res * res * 6];
            int tt = 0;
            for (int b = 0; b < res; b++)
            {
                for (int a = 0; a < res; a++)
                {
                    int p0 = b * (res + 1) + a;   // 아래 왼쪽
                    int p1 = p0 + 1;              // 아래 오른쪽
                    int p2 = p0 + (res + 1);      // 위 왼쪽
                    int p3 = p2 + 1;              // 위 오른쪽
                    triangles[tt++] = p0; triangles[tt++] = p2; triangles[tt++] = p1;   // 위(+y)에서 볼 때 시계 방향
                    triangles[tt++] = p1; triangles[tt++] = p2; triangles[tt++] = p3;
                }
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            builtResolution = res;
        }

        for (int b = 0; b <= res; b++)
        {
            for (int a = 0; a <= res; a++)
            {
                Vector3 s = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    float bu = B[a, i];
                    for (int j = 0; j < n; j++)
                        s += bu * B[b, j] * P[i, j];
                }
                int index = b * (res + 1) + a;
                vertices[index] = s;
                uv[index] = new Vector2((float)a / res, (float)b / res) * uvTiling;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.RecalculateNormals();   // 매 프레임 곡면 모양이 바뀌므로 normal도 다시 계산 → 물결에 따라 반사가 달라짐
        mesh.RecalculateBounds();
    }

    // 이항계수 C(n, k)
    static float Binomial(int n, int k)
    {
        float result = 1f;
        for (int i = 1; i <= k; i++)
            result = result * (n - k + i) / i;
        return result;
    }
}
