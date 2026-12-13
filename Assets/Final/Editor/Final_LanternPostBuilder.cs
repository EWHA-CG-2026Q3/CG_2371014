using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using EditorMeshUtility = UnityEditor.ProBuilder.EditorMeshUtility;

// ProBuilder 메시: 풍등을 매다는 등롱 지주 (정자 앞마당의 연못가에 서 있음)
// 큐브 하나에서 시작해서, 마우스로 하는 ProBuilder 편집(Extrude, 정점 이동)을 같은 순서의 함수 호출로 옮김
//   1. 큐브 (받침돌)
//   2. Extrude 위로 1.45 → 기둥, 위쪽 정점을 안쪽으로 모아 위로 갈수록 가늘게 (정점 이동)
//   3. Extrude 위로 0.22 → 목
//   4. Extrude 거리 0 + 정점을 바깥으로 → 챙(위로 갈수록 넓어지는 받침)
//   5. Extrude 위로 0.07 → 챙의 두께
//   6. Extrude 거리 0 + 정점을 안쪽·위로 → 낮은 지붕
//   7. Extrude 위로 0.12 → 꼭대기 꼭지
//   8. 목의 옆면 하나를 Extrude 0.9 → 팔(풍등을 매다는 가지), 끝을 살짝 내려 늘어지게 (정점 이동)
//   9. 팔 끝을 Extrude 거리 0 + 안쪽으로 → Extrude 0.1 → 풍등을 거는 못
// 결과는 ProBuilder 오브젝트 하나 (Hierarchy에서 오브젝트가 하나)
public static class Final_LanternPostBuilder
{
    const float Eps = 0.001f;

    [MenuItem("CG/Final/Select Lantern Post Wireframe Help")]
    static void Help() => Debug.Log("Final_LanternPost는 Final_Wishes 씬에 이미 놓여 있음. 다시 만들려면 Final_Setup 스크립트의 BuildItems를 실행함");

    // basePosition: 지주의 바닥이 놓일 자리. pegWorld: 풍등을 거는 못 끝의 월드 좌표
    public static ProBuilderMesh Build(Vector3 basePosition, Material material, out Vector3 pegWorld)
    {
        var m = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(0.3f, 0.3f, 0.3f));
        m.name = "Final_LanternPost";
        Apply(m);

        // 기둥 (Extrude 1) + 위로 갈수록 가늘게
        m.Extrude(FacesAtY(m, MaxY(m)), ExtrudeMethod.FaceNormal, 1.45f);
        Apply(m);
        float poleTop = MaxY(m);
        Move(m, VerticesAtY(m, poleTop), p => new Vector3(p.x * 0.55f, p.y, p.z * 0.55f));

        // 목 (Extrude 2)
        m.Extrude(new[] { TopFace(m) }, ExtrudeMethod.FaceNormal, 0.22f);
        Apply(m);
        float neckTop = MaxY(m);

        // 챙 (Extrude 3: 거리 0으로 밀고 정점을 바깥으로)
        ExtrudeAndMove(m, new[] { TopFace(m) }, p => new Vector3(p.x * 1.9f, p.y, p.z * 1.9f));
        // 챙의 두께 (Extrude 4)
        m.Extrude(new[] { TopFace(m) }, ExtrudeMethod.FaceNormal, 0.07f);
        Apply(m);
        // 낮은 지붕 (Extrude 5: 정점을 안쪽으로 모으고 위로)
        ExtrudeAndMove(m, new[] { TopFace(m) }, p => new Vector3(p.x * 0.35f, p.y + 0.1f, p.z * 0.35f));
        // 꼭지 (Extrude 6)
        m.Extrude(new[] { TopFace(m) }, ExtrudeMethod.FaceNormal, 0.12f);
        Apply(m);

        // 팔 (Extrude 7): 목의 옆면 중 -x 쪽을 향한 면
        var armFace = m.faces
            .Where(f => Mathf.Abs(Normal(m, f).y) < 0.2f && Center(m, f).y > poleTop + Eps && Center(m, f).y < neckTop - Eps)
            .OrderBy(f => Normal(m, f).x).First();
        m.Extrude(new[] { armFace }, ExtrudeMethod.FaceNormal, 0.9f);
        Apply(m);
        // 팔 끝을 살짝 내려 늘어지게 (정점 이동)
        Move(m, armFace.distinctIndexes.ToArray(), p => p + Vector3.down * 0.12f);

        // 못 (Extrude 8, 9): 팔 끝을 안쪽으로 줄이고 앞으로 밀어 풍등을 걸 못을 만듦
        var tip = Center(m, armFace);
        ExtrudeAndMove(m, new[] { armFace }, p => tip + (p - tip) * 0.45f);
        m.Extrude(new[] { armFace }, ExtrudeMethod.FaceNormal, 0.1f);
        Apply(m);
        Vector3 pegLocal = Center(m, armFace);

        // 바닥이 basePosition에 닿도록 놓음
        m.transform.position = new Vector3(basePosition.x, basePosition.y - MinY(m), basePosition.z);
        pegWorld = m.transform.TransformPoint(pegLocal);

        m.GetComponent<MeshRenderer>().sharedMaterial = material;
        m.ToMesh();
        m.Refresh();
        EditorMeshUtility.Optimize(m);
        EditorUtility.SetDirty(m);
        Debug.Log($"[Final] LanternPost: faces {m.faceCount}, vertices {m.vertexCount}, triangles {m.triangleCount}");
        return m;
    }

    // ───── 편집 도우미 (S26 실습의 도우미와 같은 호출을 씀) ─────
    static void Apply(ProBuilderMesh m)
    {
        m.ToMesh();
        m.Refresh();
    }

    // 같은 자리의 정점(면마다 따로 있는 정점)까지 함께 옮김
    static void Move(ProBuilderMesh m, IEnumerable<int> indexes, Func<Vector3, Vector3> change)
    {
        var all = new List<int>();
        m.GetCoincidentVertices(indexes, all);
        var positions = m.positions.ToArray();
        foreach (int i in all.Distinct()) positions[i] = change(positions[i]);
        m.positions = positions;
        Apply(m);
    }

    // 먼저 거리 0으로 Extrude한 뒤 고른 면의 정점을 옮김
    static void ExtrudeAndMove(ProBuilderMesh m, Face[] faces, Func<Vector3, Vector3> change)
    {
        m.Extrude(faces, ExtrudeMethod.FaceNormal, 0f);
        Apply(m);
        Move(m, faces.SelectMany(f => f.distinctIndexes).ToArray(), change);
    }

    static float MaxY(ProBuilderMesh m) => m.faces.SelectMany(f => f.distinctIndexes).Max(i => m.positions[i].y);
    static float MinY(ProBuilderMesh m) => m.faces.SelectMany(f => f.distinctIndexes).Min(i => m.positions[i].y);

    static int[] VerticesAtY(ProBuilderMesh m, float y) =>
        m.faces.SelectMany(f => f.distinctIndexes).Where(i => Mathf.Abs(m.positions[i].y - y) < Eps).Distinct().ToArray();

    static Face[] FacesAtY(ProBuilderMesh m, float y) =>
        m.faces.Where(f => f.distinctIndexes.All(i => Mathf.Abs(m.positions[i].y - y) < Eps)).ToArray();

    // 위를 향한 면 중 가장 높은 면
    static Face TopFace(ProBuilderMesh m) =>
        m.faces.Where(f => Normal(m, f).y > 0.9f).OrderByDescending(f => Center(m, f).y).First();

    static Vector3 Center(ProBuilderMesh m, Face face)
    {
        var sum = Vector3.zero;
        foreach (int i in face.distinctIndexes) sum += m.positions[i];
        return sum / face.distinctIndexes.Count;
    }

    static Vector3 Normal(ProBuilderMesh m, Face face)
    {
        var sum = Vector3.zero;
        var t = face.indexes;
        for (int i = 0; i < t.Count; i += 3)
            sum += Vector3.Cross(m.positions[t[i + 1]] - m.positions[t[i]], m.positions[t[i + 2]] - m.positions[t[i]]);
        return sum.normalized;
    }
}
