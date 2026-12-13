using System.Collections.Generic;
using UnityEngine;

// 마당 벤치: 상자(Box) 여러 개를 한 메시로 모아 만든 나무 벤치
// 앞다리 2개(팔걸이까지 이어짐), 뒤다리 2개(등받이까지 이어지는 긴 기둥), 좌석 판 6장, 등받이 판 3장,
// 팔걸이, 옆 받침대, 앞뒤 가로대로 구성되어 모든 부품이 서로 맞닿아 이어짐
// 상자 하나 = 정점 24개(면마다 normal이 달라 정점을 나눔), 삼각형 12개
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_YardBench : MonoBehaviour
{
    [SerializeField] float width = 1.6f;        // 가로 길이
    [SerializeField] float seatHeight = 0.44f;  // 좌석 높이
    [SerializeField] float depth = 0.46f;       // 앉는 판 깊이
    [SerializeField] float backHeight = 0.92f;  // 등받이 기둥 높이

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
        float post = 0.06f;                       // 다리 굵기
        float legX = hw - post * 0.5f;
        float front = hd - post * 0.5f, rear = -hd + post * 0.5f;
        float armHeight = seatHeight + 0.22f;

        // 앞다리 2개: 바닥에서 팔걸이까지
        foreach (float sx in new[] { -1f, 1f })
        {
            Box(new Vector3(sx * legX, armHeight * 0.5f, front), new Vector3(post, armHeight, post));
            // 뒤다리 2개: 바닥에서 등받이 맨 위까지 한 기둥으로
            Box(new Vector3(sx * legX, backHeight * 0.5f, rear), new Vector3(post, backHeight, post));
            // 옆 받침대 (앞다리와 뒤다리를 이음) 두 줄: 좌석 아래, 가로대 높이
            Box(new Vector3(sx * legX, seatHeight - 0.07f, 0f), new Vector3(0.04f, 0.07f, depth - 0.02f));
            Box(new Vector3(sx * legX, 0.14f, 0f), new Vector3(0.035f, 0.05f, depth - 0.02f));
            // 팔걸이: 앞다리 위에서 뒤다리까지 이어짐
            Box(new Vector3(sx * (legX + 0.01f), armHeight + 0.015f, 0f), new Vector3(0.09f, 0.04f, depth + 0.06f));
        }
        // 앞뒤 가로대 (좌우 다리를 이음)
        Box(new Vector3(0f, seatHeight - 0.07f, front), new Vector3(width - post, 0.06f, 0.04f));
        Box(new Vector3(0f, seatHeight - 0.07f, rear), new Vector3(width - post, 0.06f, 0.04f));
        Box(new Vector3(0f, 0.14f, front), new Vector3(width - post, 0.045f, 0.035f));
        Box(new Vector3(0f, 0.14f, rear), new Vector3(width - post, 0.045f, 0.035f));

        // 좌석 판 6장: 앞에서 뒤로 나란히, 판 사이는 가는 틈
        int slats = 6;
        float gap = 0.012f;
        float slatDepth = (depth - post - gap * (slats - 1)) / slats;
        for (int i = 0; i < slats; i++)
        {
            float z = -hd + post * 0.5f + slatDepth * 0.5f + i * (slatDepth + gap);
            Box(new Vector3(0f, seatHeight, z), new Vector3(width - 0.02f, 0.04f, slatDepth));
        }

        // 등받이: 위 가로대 + 판 3장 (뒤다리 사이를 채움)
        float backX = width - post * 2f;
        Box(new Vector3(0f, backHeight - 0.05f, rear), new Vector3(backX + 0.04f, 0.1f, 0.045f));          // 맨 위 넓은 판
        for (int i = 0; i < 3; i++)
            Box(new Vector3(0f, seatHeight + 0.17f + i * 0.13f, rear + 0.002f * i), new Vector3(backX, 0.09f, 0.035f));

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

    // 중심 center, 크기 size인 상자를 추가: 6면 × 정점 4개, 면마다 바깥쪽 normal
    void Box(Vector3 center, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        AddFace(center, Vector3.right, Vector3.up * h.y, Vector3.forward * h.z, h.x);
        AddFace(center, Vector3.left, Vector3.up * h.y, Vector3.back * h.z, h.x);
        AddFace(center, Vector3.up, Vector3.forward * h.z, Vector3.right * h.x, h.y);
        AddFace(center, Vector3.down, Vector3.right * h.x, Vector3.forward * h.z, h.y);
        AddFace(center, Vector3.forward, Vector3.right * h.x, Vector3.up * h.y, h.z);
        AddFace(center, Vector3.back, Vector3.up * h.y, Vector3.right * h.x, h.z);
    }

    // normal 방향 면: 중심에서 normal로 distance만큼 간 곳에 u, v 방향으로 펼친 사각형
    // (u × v)가 normal과 같은 방향이 되도록 두 축을 골라 두었음 → 바깥에서 볼 때 시계 반대 방향 감기
    void AddFace(Vector3 center, Vector3 normal, Vector3 u, Vector3 v, float distance)
    {
        if (Vector3.Dot(Vector3.Cross(u, v), normal) < 0f) { Vector3 t = u; u = v; v = t; }
        Vector3 c = center + normal * distance;
        int start = vertices.Count;
        vertices.Add(c - u - v); vertices.Add(c + u - v); vertices.Add(c + u + v); vertices.Add(c - u + v);
        for (int i = 0; i < 4; i++) normals.Add(normal);
        uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
    }
}
