using UnityEngine;

// 연못 둘레에 크기가 다른 돌을 두름: 타원(연못 가장자리)을 따라 각도를 돌며 점을 놓고, 점마다 납작한 구를 변형해 돌로 씀
// 돌 하나 = 정점을 난수로 흔든 UV 구 메시 (반지름 ±25%), 크기·기울기·바깥으로 벗어난 거리도 돌마다 다름
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_PondStones : MonoBehaviour
{
    [SerializeField] Vector2 pondRadii = new Vector2(3.55f, 2.55f);   // 연못 가장자리 타원의 반지름 (x, z)
    [SerializeField, Range(8, 60)] int count = 26;
    [SerializeField] float minSize = 0.14f, maxSize = 0.4f;
    [SerializeField] Vector2 skipAngle = new Vector2(115f, 165f);     // 이 각도 범위는 비워 둠 (석등 자리)
    [SerializeField] Vector2 skipAngle2 = new Vector2(235f, 305f);    // 정자 쪽 앞면은 소원 문양 데칼이 닿으므로 비워 둠
    [SerializeField] int seed = 7;

    Mesh mesh;

    void OnEnable() { Build(); }
    void OnDisable() { if (mesh != null) DestroyImmediate(mesh); }

    void Build()
    {
        var random = new System.Random(seed);
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        const int lat = 7, lon = 10;

        for (int n = 0; n < count; n++)
        {
            float angle = 360f * n / count + ((float)random.NextDouble() - 0.5f) * 8f;
            if (angle > skipAngle.x && angle < skipAngle.y) continue;
            if (angle > skipAngle2.x && angle < skipAngle2.y) continue;
            float rad = angle * Mathf.Deg2Rad;
            float offset = 1f + (float)random.NextDouble() * 0.12f;
            Vector3 center = new Vector3(Mathf.Cos(rad) * pondRadii.x * offset, 0f, Mathf.Sin(rad) * pondRadii.y * offset);
            float size = Mathf.Lerp(minSize, maxSize, Mathf.Pow((float)random.NextDouble(), 1.5f));
            Quaternion rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            Vector3 squash = new Vector3(1f + (float)random.NextDouble() * 0.3f, 0.8f + (float)random.NextDouble() * 0.3f, 1f);

            int start = vertices.Count;
            for (int i = 0; i <= lat; i++)
            {
                float theta = Mathf.PI * 0.5f * i / lat;   // 위쪽 반구만 (바닥에 묻힘)
                for (int j = 0; j < lon; j++)
                {
                    float phi = 2f * Mathf.PI * j / lon;
                    float bump = 0.75f + (float)random.NextDouble() * 0.5f;
                    Vector3 dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    vertices.Add(center + rotation * Vector3.Scale(dir * (size * bump), squash) - new Vector3(0f, size * 0.12f, 0f));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = start + i * lon + j, b = start + i * lon + (j + 1) % lon;
                    int c = a + lon, d = b + lon;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
        }

        if (mesh == null) { mesh = new Mesh { name = "Final_PondStones", hideFlags = HideFlags.HideAndDontSave }; }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
