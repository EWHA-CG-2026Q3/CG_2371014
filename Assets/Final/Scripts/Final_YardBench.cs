using System.Collections.Generic;
using UnityEngine;

// 마당 벤치: 등받이 없는 투박한 통나무 벤치 (널빤지 상판 + 통나무 다리 + 밧줄 감김)
// 상자(Box)와 통나무(원기둥, 옆면 n각형)를 한 메시로 모아서 만듦
//   상판: 널빤지 4장을 나란히 놓되 가운데가 살짝 낮고 길이가 조금씩 달라 손으로 짠 느낌, 아래에 앞뒤 가로 받침 판
//   다리: 위에서 바깥쪽으로 벌어진 통나무 4개, 좌우 다리 사이에 통나무 가로대, 다리 위쪽에 밧줄 고리 감김
// 상자 = 정점 24개(면마다 normal이 달라 정점을 나눔), 통나무 = 옆면 n개의 사각형 + 위아래 뚜껑
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_YardBench : MonoBehaviour
{
    [SerializeField] float width = 1.5f;         // 상판 가로 길이
    [SerializeField] float seatHeight = 0.46f;   // 상판 윗면 높이
    [SerializeField] float depth = 0.52f;        // 상판 깊이
    [SerializeField, Range(5, 16)] int logSides = 8;   // 통나무 단면의 변 수

    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> triangles = new List<int>();
    Mesh mesh;

    void OnEnable() { Build(); }
    void OnDisable() { if (mesh != null) DestroyImmediate(mesh); }

    void Build()
    {
        vertices.Clear(); normals.Clear(); uvs.Clear(); triangles.Clear();
        float hw = width * 0.5f, hd = depth * 0.5f;
        float plankThickness = 0.06f;
        float topY = seatHeight - plankThickness * 0.5f;   // 상판 중심 높이

        // ── 상판: 널빤지 4장 (앞에서 뒤로), 가운데로 갈수록 살짝 낮고 길이가 다름 ──
        float[] lengthTrim = { 0f, 0.05f, 0.02f, 0.07f };        // 끝이 짧게 잘린 정도
        float[] dropY = { 0.012f, -0.006f, -0.006f, 0.012f };    // 바깥 판은 올라가고 가운데는 내려감 (살짝 오목)
        float plankDepth = depth / 4f;
        for (int i = 0; i < 4; i++)
        {
            float z = -hd + plankDepth * (i + 0.5f);
            float length = width - lengthTrim[i];
            float shift = (i % 2 == 0 ? -1f : 1f) * lengthTrim[i] * 0.5f;
            Quaternion tilt = Quaternion.Euler((i - 1.5f) * -1.2f, 0f, (i % 2 == 0 ? 0.8f : -0.8f));
            Box(new Vector3(shift, topY + dropY[i], z), new Vector3(length, plankThickness, plankDepth - 0.008f), tilt);
        }

        // ── 상판 아래 가로 받침 판 (앞뒤 두 장) ──
        Box(new Vector3(0f, topY - 0.07f, -hd + 0.07f), new Vector3(width - 0.2f, 0.09f, 0.05f), Quaternion.identity);
        Box(new Vector3(0f, topY - 0.07f, hd - 0.07f), new Vector3(width - 0.2f, 0.09f, 0.05f), Quaternion.identity);

        // ── 통나무 다리 4개: 위에서 바깥으로 살짝 벌어짐 ──
        float legR = 0.06f;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                Vector3 top = new Vector3(sx * (hw - 0.17f), seatHeight - plankThickness * 0.7f, sz * (hd - 0.1f));
                Vector3 bottom = new Vector3(sx * (hw - 0.1f), 0f, sz * (hd - 0.02f));
                Log(bottom, top, legR * 1.05f, legR);
                // 다리 위쪽 밧줄 감김 (얇고 굵은 고리 두 줄)
                for (int k = 0; k < 2; k++)
                {
                    float t = 0.72f + k * 0.1f;
                    Vector3 c = Vector3.Lerp(bottom, top, t);
                    Log(c - Vector3.up * 0.012f, c + Vector3.up * 0.012f, legR * 1.2f, legR * 1.2f);
                }
            }

        // ── 좌우 다리 사이 통나무 가로대 (앞다리-뒷다리를 잇는, 짧은 쪽 방향) ──
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * (hw - 0.135f);
            Log(new Vector3(x, 0.16f, -hd + 0.07f), new Vector3(x, 0.16f, hd - 0.07f), 0.032f, 0.032f);
        }
        // ── 한쪽 끝의 삐져나온 통나무 쐐기 ──
        Log(new Vector3(hw - 0.2f, topY - 0.075f, -hd - 0.08f), new Vector3(hw - 0.2f, topY - 0.075f, hd + 0.06f), 0.03f, 0.03f);

        if (mesh == null) mesh = new Mesh { name = "Final_YardBench", hideFlags = HideFlags.HideAndDontSave };
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // 중심 center, 크기 size, 회전 rotation인 상자
    void Box(Vector3 center, Vector3 size, Quaternion rotation)
    {
        Vector3 h = size * 0.5f;
        Face(center, rotation, Vector3.right, Vector3.up * h.y, Vector3.forward * h.z, h.x);
        Face(center, rotation, Vector3.left, Vector3.up * h.y, Vector3.back * h.z, h.x);
        Face(center, rotation, Vector3.up, Vector3.forward * h.z, Vector3.right * h.x, h.y);
        Face(center, rotation, Vector3.down, Vector3.right * h.x, Vector3.forward * h.z, h.y);
        Face(center, rotation, Vector3.forward, Vector3.right * h.x, Vector3.up * h.y, h.z);
        Face(center, rotation, Vector3.back, Vector3.up * h.y, Vector3.right * h.x, h.z);
    }

    void Face(Vector3 center, Quaternion rotation, Vector3 normal, Vector3 u, Vector3 v, float distance)
    {
        if (Vector3.Dot(Vector3.Cross(u, v), normal) < 0f) { Vector3 t = u; u = v; v = t; }
        Vector3 c = normal * distance;
        // UV는 미터 단위, 나뭇결(텍스처의 세로 방향)이 면의 긴 변을 따라 흐르게 함
        float lu = u.magnitude * 2f, lv = v.magnitude * 2f;
        Vector2[] st = { new Vector2(0, 0), new Vector2(lu, 0), new Vector2(lu, lv), new Vector2(0, lv) };
        for (int i = 0; i < 4; i++) if (lu >= lv) st[i] = new Vector2(st[i].y, st[i].x);
        Quad(center + rotation * (c - u - v), center + rotation * (c + u - v), center + rotation * (c + u + v), center + rotation * (c - u + v), rotation * normal, st);
    }

    // 사각형 a-b-c-d (반시계 방향, 바깥에서 볼 때), normal 한 개
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2[] uv = null)
    {
        int start = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        for (int i = 0; i < 4; i++) normals.Add(normal);
        if (uv == null) uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        uvs.AddRange(uv);
        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
    }

    // 통나무: 점 from에서 to까지, 아래 반지름 rFrom, 위 반지름 rTo인 n각기둥 (옆면은 면마다 normal이 다름)
    void Log(Vector3 from, Vector3 to, float rFrom, float rTo)
    {
        Vector3 axis = (to - from).normalized;
        Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 other = Vector3.Cross(axis, side);
        for (int i = 0; i < logSides; i++)
        {
            float a0 = 2f * Mathf.PI * i / logSides, a1 = 2f * Mathf.PI * (i + 1) / logSides;
            Vector3 d0 = side * Mathf.Cos(a0) + other * Mathf.Sin(a0);
            Vector3 d1 = side * Mathf.Cos(a1) + other * Mathf.Sin(a1);
            Vector3 n = (d0 + d1).normalized;
            Vector3 p0 = from + d0 * rFrom, p1 = from + d1 * rFrom, p2 = to + d1 * rTo, p3 = to + d0 * rTo;
            // (p1 − p0) × (p3 − p0)가 바깥쪽을 향하도록 순서를 맞춤
            float len = (to - from).magnitude, u0 = (float)i / logSides * 0.4f, u1 = (float)(i + 1) / logSides * 0.4f;
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p3 - p0), n) < 0f)
                Quad(p0, p3, p2, p1, n, new[] { new Vector2(u0, 0), new Vector2(u0, len), new Vector2(u1, len), new Vector2(u1, 0) });
            else
                Quad(p0, p1, p2, p3, n, new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, len), new Vector2(u0, len) });
            // 위아래 뚜껑 (삼각형 부채꼴을 사각형 두 개처럼 나누지 않고, 중심을 이용한 삼각형)
            Cap(from, p0, p1, -axis);
            Cap(to, p3, p2, axis);
        }
    }

    void Cap(Vector3 center, Vector3 a, Vector3 b, Vector3 normal)
    {
        int start = vertices.Count;
        vertices.Add(center); vertices.Add(a); vertices.Add(b);
        for (int i = 0; i < 3; i++) normals.Add(normal);
        uvs.Add(new Vector2(0.5f, 0.5f)); uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
        if (Vector3.Dot(Vector3.Cross(a - center, b - center), normal) >= 0f)
        { triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2); }
        else
        { triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1); }
    }
}
