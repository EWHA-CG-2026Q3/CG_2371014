using System.Collections.Generic;
using UnityEngine;

// 석등(돌탑) 코드 메시: 층마다 몸통(위가 살짝 좁은 각기둥)과 지붕돌(바깥으로 펼쳐진 고리 + 경사면)을 쌓고, 위로 갈수록 줄어듦
// 정점, 삼각형 목록, UV를 모두 코드로 만들고, 면마다 정점을 따로 둠 → 모서리가 각져 보이고 돌 텍스처가 면마다 이어짐
// Inspector의 sides(몇 각), tiers(몇 층), shrink(줄어드는 비율) 등을 바꾸면 모양이 바뀜
//
//          ▲            finial: 꼭대기 장식(원뿔)
//        ──────         지붕돌 윗면: 다음 층 몸통과 같은 반지름
//         ╱  ╲          지붕돌 경사면 (아래가 넓음)
//   ──────────────      지붕돌 아랫면: 몸통에서 바깥으로 펼쳐진 고리 (아래를 향함)
//       │    │          몸통 (아래 반지름 rb, 위 반지름 rb × 0.9)
//       └────┘
//   이 구조를 tiers번 반복, 반지름은 층마다 shrink 배로 줄어듦
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_StoneTower : MonoBehaviour
{
    [Header("형태를 정하는 값 (바꾸면 모양이 바뀜)")]
    [SerializeField, Range(3, 12)] int sides = 6;                    // 몇 각 탑인가
    [SerializeField, Range(1, 8)] int tiers = 4;                     // 몇 층인가
    [SerializeField] float baseRadius = 0.5f;                        // 맨 아래 몸통의 반지름
    [SerializeField, Range(0.5f, 0.95f)] float shrink = 0.8f;        // 층마다 반지름이 줄어드는 비율
    [SerializeField] float bodyHeight = 0.3f;                        // 몸통 높이
    [SerializeField] float roofHeight = 0.12f;                       // 지붕돌 높이
    [SerializeField, Range(1.1f, 2f)] float roofOverhang = 1.5f;     // 지붕돌이 몸통보다 얼마나 넓게 펼쳐지는지
    [SerializeField] float finialHeight = 0.25f;                     // 꼭대기 장식 높이
    [Header("텍스처")]
    [SerializeField] float textureRepeatPerMeter = 1.2f;             // 1m에 텍스처가 몇 번 반복되는지

    public int TriangleCount => tris.Count / 3;
    public float TotalHeight { get; private set; }

    Mesh mesh;
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();

    void OnEnable()
    {
        Build();
    }

#if UNITY_EDITOR
    // Inspector에서 값을 바꾸면 바로 다시 만듦 (OnValidate 안에서 바로 메시를 바꾸면 경고가 나서 한 박자 늦춤)
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Build(); };
    }
#endif

    public void Build()
    {
        verts.Clear(); uvs.Clear(); tris.Clear();

        float y = 0f;
        float r = baseRadius;

        // 맨 아래 바닥면: 아래를 향함
        AddCap(y, r, Vector3.down);

        for (int t = 0; t < tiers; t++)
        {
            float rTop = r * 0.9f;                       // 몸통은 위로 갈수록 살짝 좁아짐
            AddFrustum(y, y + bodyHeight, r, rTop);      // 1. 몸통 (각기둥)
            y += bodyHeight;

            float rOut = r * roofOverhang;               // 지붕돌의 가장 넓은 반지름
            AddRing(y, rTop, rOut);                      // 2. 지붕돌 아랫면: 몸통에서 바깥으로 펼쳐진 고리
            float rNext = r * shrink;                    // 다음 층 몸통의 아래 반지름
            AddFrustum(y, y + roofHeight, rOut, rNext);  // 3. 지붕돌 경사면
            y += roofHeight;

            r = rNext;                                   // 층마다 줄어듦
        }

        AddCap(y, r, Vector3.up);                        // 맨 위 덮개
        AddCone(y, r * 0.5f, y + finialHeight);          // 꼭대기 장식
        TotalHeight = y + finialHeight;

        if (mesh == null)
        {
            mesh = new Mesh { name = "Final_StoneTower" };
            mesh.hideFlags = HideFlags.HideAndDontSave;   // 씬에 저장하지 않고, 켜질 때마다 코드로 다시 만듦
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();     // 면마다 정점이 따로라서 면마다 normal이 하나 → 각져 보임
        mesh.RecalculateTangents();    // Normal Map이 제대로 보이려면 tangent가 필요 (UV와 normal을 쓰므로 그 뒤에 호출)
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 옆면: 아래 반지름 r0 → 위 반지름 r1인 n각 뿔대의 옆면 n개
    void AddFrustum(float y0, float y1, float r0, float r1)
    {
        float slantHeight = Mathf.Sqrt((y1 - y0) * (y1 - y0) + (r0 - r1) * (r0 - r1));
        for (int i = 0; i < sides; i++)
        {
            float a0 = 2f * Mathf.PI * i / sides;
            float a1 = 2f * Mathf.PI * (i + 1) / sides;
            Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);   // 아래 왼쪽
            Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);   // 아래 오른쪽
            Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);   // 위 오른쪽
            Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);   // 위 왼쪽

            // 이 면이 바깥을 향하는 방향: 수평으로 바깥 + 경사만큼 위(또는 아래)
            float mid = 0.5f * (a0 + a1);
            Vector3 facing = new Vector3(Mathf.Cos(mid), (r0 - r1) / Mathf.Max(0.0001f, y1 - y0), Mathf.Sin(mid));

            // UV: 면의 실제 크기(m)에 텍스처 반복 수를 곱함 → 층마다 면 크기가 달라도 돌 무늬 크기가 비슷함
            float w = 0.5f * ((b1 - b0).magnitude + (t1 - t0).magnitude) * textureRepeatPerMeter;
            float h = slantHeight * textureRepeatPerMeter;
            AddQuad(b0, b1, t1, t0, new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h), facing);
        }
    }

    // 지붕돌 아랫면: 안쪽 반지름 rIn ~ 바깥 반지름 rOut의 고리, 아래를 향함
    void AddRing(float y, float rIn, float rOut)
    {
        for (int i = 0; i < sides; i++)
        {
            float a0 = 2f * Mathf.PI * i / sides;
            float a1 = 2f * Mathf.PI * (i + 1) / sides;
            Vector3 i0 = new Vector3(Mathf.Cos(a0) * rIn, y, Mathf.Sin(a0) * rIn);
            Vector3 i1 = new Vector3(Mathf.Cos(a1) * rIn, y, Mathf.Sin(a1) * rIn);
            Vector3 o1 = new Vector3(Mathf.Cos(a1) * rOut, y, Mathf.Sin(a1) * rOut);
            Vector3 o0 = new Vector3(Mathf.Cos(a0) * rOut, y, Mathf.Sin(a0) * rOut);
            AddQuad(i0, i1, o1, o0, PlanarUV(i0), PlanarUV(i1), PlanarUV(o1), PlanarUV(o0), Vector3.down);
        }
    }

    // 바닥/덮개: 가운데 점 + 이웃한 두 점으로 이은 삼각형 n개 (삼각형 부채꼴)
    void AddCap(float y, float r, Vector3 facing)
    {
        Vector3 center = new Vector3(0f, y, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = 2f * Mathf.PI * i / sides;
            float a1 = 2f * Mathf.PI * (i + 1) / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, y, Mathf.Sin(a0) * r);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * r, y, Mathf.Sin(a1) * r);
            AddTriangle(center, p0, p1, PlanarUV(center), PlanarUV(p0), PlanarUV(p1), facing);
        }
    }

    // 꼭대기 장식: 반지름 r의 원 위에서 꼭짓점 apexY까지 모이는 삼각형 n개
    void AddCone(float y, float r, float apexY)
    {
        Vector3 apex = new Vector3(0f, apexY, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = 2f * Mathf.PI * i / sides;
            float a1 = 2f * Mathf.PI * (i + 1) / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, y, Mathf.Sin(a0) * r);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * r, y, Mathf.Sin(a1) * r);
            float mid = 0.5f * (a0 + a1);
            Vector3 facing = new Vector3(Mathf.Cos(mid), r / Mathf.Max(0.0001f, apexY - y), Mathf.Sin(mid));
            float s = textureRepeatPerMeter;
            AddTriangle(p0, p1, apex, new Vector2(0, 0), new Vector2(r * s, 0), new Vector2(r * 0.5f * s, (apexY - y) * s), facing);
        }
    }

    Vector2 PlanarUV(Vector3 p)
    {
        return new Vector2(p.x, p.z) * textureRepeatPerMeter;   // 위에서 내려다본 좌표를 그대로 UV로 (바닥/덮개/고리용)
    }

    // 삼각형을 추가: 이 삼각형만의 정점 3개를 새로 만듦(공유하지 않음). facing 쪽에서 보이도록 순서를 맞춤
    void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 facing)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f)
        {
            (b, c) = (c, b);
            (ub, uc) = (uc, ub);
        }
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
    }

    // 사각형 a-b-c-d를 삼각형 2개로 (정점 4개를 새로 만듦)
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 facing)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f)
        {
            (b, d) = (d, b);
            (ub, ud) = (ud, ub);
        }
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
    }
}
