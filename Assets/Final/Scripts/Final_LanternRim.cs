using System.Collections.Generic;
using UnityEngine;

// 청사초롱의 테: 등의 아래·위 둘레에 두르는 금빛 띠 (각진 단면의 고리)
// 등(Mid_HangingLantern)과 같은 행렬 MatrixAt(time)을 매 프레임 정점에 곱해서 등의 흔들림과 돎을 그대로 따라감
// 금빛 Blinn-Phong 셰이더(CG/Final_GoldTrim)를 입혀서 빛이 비칠 때 반사광 하이라이트가 생김
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_LanternRim : MonoBehaviour
{
    [SerializeField] Mid_HangingLantern lantern;   // 따라갈 청사초롱
    [SerializeField] Mid_LanternMesh shape;        // 청사초롱의 모양(반지름, 높이)
    [SerializeField] float bandHeight = 0.035f;    // 띠의 높이
    [SerializeField] float bandThickness = 0.016f; // 띠가 등 바깥으로 튀어나온 두께

    Mesh mesh;
    Vector3[] baseVertices;
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<int> tris = new List<int>();

    void Awake()
    {
        Build();
    }

    void Update()
    {
        ApplyAt(Time.time);
    }

    public void Build()
    {
        verts.Clear(); tris.Clear();
        float height = shape.Height;
        AddRing(0f, shape.BottomRadius);        // 아래 테
        AddRing(height, shape.TopRadius);       // 위 테

        mesh = new Mesh { name = "Final_LanternRim" };
        mesh.hideFlags = HideFlags.HideAndDontSave;
        baseVertices = verts.ToArray();
        mesh.SetVertices(baseVertices);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    public void ApplyAt(float time)
    {
        if (mesh == null) Build();
        mesh.vertices = Mid_Matrix.MultiplyPoints(lantern.MatrixAt(time), baseVertices);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    // 높이 y, 반지름 r인 등 둘레에 단면이 네모난 띠를 두름: 바깥면, 윗면, 아랫면 (면마다 정점을 따로 둠)
    void AddRing(float y, float r)
    {
        int n = shape.Sides;
        float yTop = y + bandHeight * 0.5f, yBottom = y - bandHeight * 0.5f;
        float rOut = r + bandThickness;
        float rIn = r - 0.002f;
        for (int i = 0; i < n; i++)
        {
            float a0 = 2f * Mathf.PI * i / n, a1 = 2f * Mathf.PI * (i + 1) / n;
            Vector3 dir0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 dir1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            float mid = 0.5f * (a0 + a1);
            Vector3 outward = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid));

            Vector3 oBottom0 = dir0 * rOut + Vector3.up * yBottom, oBottom1 = dir1 * rOut + Vector3.up * yBottom;
            Vector3 oTop0 = dir0 * rOut + Vector3.up * yTop, oTop1 = dir1 * rOut + Vector3.up * yTop;
            Vector3 iTop0 = dir0 * rIn + Vector3.up * yTop, iTop1 = dir1 * rIn + Vector3.up * yTop;
            Vector3 iBottom0 = dir0 * rIn + Vector3.up * yBottom, iBottom1 = dir1 * rIn + Vector3.up * yBottom;

            AddQuad(oBottom0, oBottom1, oTop1, oTop0, outward);              // 바깥면
            AddQuad(oTop0, oTop1, iTop1, iTop0, Vector3.up);                 // 윗면
            AddQuad(iBottom0, iBottom1, oBottom1, oBottom0, Vector3.down);   // 아랫면
        }
    }

    // 사각형 a-b-c-d를 facing 쪽에서 보이도록 순서를 맞춰 추가 (정점 4개를 새로 만듦)
    void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f) { Vector3 t = b; b = d; d = t; }
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
    }
}
