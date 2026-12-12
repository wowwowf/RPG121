using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal sealed class GealModelRefinement : AssetPostprocessor
{
    internal const string ModelPath = "Assets/_Project/Art/Models/Protagonist-Unity-v01/tripo_convert_dcd1b414-745b-4c1c-a52f-73589f8bbc55.fbx";
    private const string SculptPath = "Assets/_Project/Art/Models/Protagonist-Unity-v01/GealSculptOffsets.csv";
    private const float UvPrecision = 100000f;

    public override uint GetVersion() => 5;

    private void OnPostprocessModel(GameObject model)
    {
        if (assetPath != ModelPath)
            return;

        context.DependsOnSourceAsset(SculptPath);
        var offsets = LoadSculpt();
        var bones = model.GetComponentsInChildren<Transform>(true);
        Transform Bone(string name) => bones.First(bone => bone.name.EndsWith(":" + name, StringComparison.Ordinal));
        Vector3 Direction(Vector3 direction)
        {
            Vector3 local = model.transform.InverseTransformDirection(direction);
            local.y = 0f;
            return local.normalized;
        }
        Vector3 forward = Direction(Bone("LeftToeBase").position - Bone("LeftFoot").position
            + Bone("RightToeBase").position - Bone("RightFoot").position);
        Vector3 left = Direction(Bone("LeftShoulder").position - Bone("RightShoulder").position);
        forward = (forward - left * Vector3.Dot(forward, left)).normalized;

        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = skin.sharedMesh;
            Matrix4x4 toModel = model.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            Matrix4x4 toMesh = toModel.inverse;
            Vector3[] vertices = mesh.vertices;
            float floor = vertices.Min(point => toModel.MultiplyPoint3x4(point).y);
            float height = vertices.Max(point => toModel.MultiplyPoint3x4(point).y) - floor;
            Vector2[] uv = mesh.uv;
            Vector3[] normals = mesh.normals;
            if (height <= 0f || uv.Length != vertices.Length || normals.Length != vertices.Length)
                throw new InvalidOperationException("Geal's FBX needs valid bounds, UVs and normals.");

            int repairs = CloseScalpHoles(mesh, vertices, toModel, floor, height);
            var key = new Vector3Int[vertices.Length];
            var moves = new Dictionary<Vector3Int, (Vector3 Offset, int Samples)>();
            var matched = new HashSet<Vector2Int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                key[i] = Vector3Int.RoundToInt(toModel.MultiplyPoint3x4(vertices[i]) * (100000f / height));
                var uvKey = Vector2Int.RoundToInt(uv[i] * UvPrecision);
                if (!offsets.TryGetValue(uvKey, out var delta))
                    continue;

                matched.Add(uvKey);
                moves.TryGetValue(key[i], out var move);
                move.Offset += delta;
                move.Samples++;
                moves[key[i]] = move;
            }
            if (matched.Count < offsets.Count * .94f)
                throw new InvalidOperationException($"Geal's sculpt is for a different source UV layout ({matched.Count}/{offsets.Count} matches).");

            int[] triangles = mesh.triangles;
            var oldSurface = SurfaceNormals(vertices, triangles, key, moves);
            int adjusted = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (!moves.TryGetValue(key[i], out var move))
                    continue;
                Vector3 delta = move.Offset / move.Samples;
                vertices[i] += toMesh.MultiplyVector(height * (delta.x * left + delta.y * Vector3.up + delta.z * forward));
                adjusted++;
            }

            var newSurface = SurfaceNormals(vertices, triangles, key, moves);
            for (int i = 0; i < normals.Length; i++)
            {
                if (!oldSurface.TryGetValue(key[i], out Vector3 before) ||
                    !newSurface.TryGetValue(key[i], out Vector3 after))
                    continue;
                normals[i] = (normals[i] + after.normalized - before.normalized).normalized;
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Debug.Log($"Geal sculpt: {adjusted} vertices moved, {matched.Count}/{offsets.Count} sculpt samples matched, {repairs} scalp openings closed.");
        }
    }

    private static Dictionary<Vector2Int, Vector3> LoadSculpt()
    {
        var offsets = new Dictionary<Vector2Int, Vector3>();
        var culture = CultureInfo.InvariantCulture;
        foreach (string row in File.ReadLines(SculptPath))
        {
            string[] fields = row.Split(',');
            var uv = new Vector2Int(int.Parse(fields[0], culture), int.Parse(fields[1], culture));
            offsets.Add(uv, new Vector3(float.Parse(fields[2], culture), float.Parse(fields[3], culture),
                float.Parse(fields[4], culture)));
        }
        return offsets;
    }

    private static Dictionary<Vector3Int, Vector3> SurfaceNormals(Vector3[] vertices, int[] triangles, Vector3Int[] key,
        Dictionary<Vector3Int, (Vector3 Offset, int Samples)> moves)
    {
        var normals = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Vector3 normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            Add(key[a], normal);
            Add(key[b], normal);
            Add(key[c], normal);
        }
        return normals;

        void Add(Vector3Int position, Vector3 normal)
        {
            if (!moves.ContainsKey(position))
                return;
            normals.TryGetValue(position, out Vector3 sum);
            normals[position] = sum + normal;
        }
    }

    private static int CloseScalpHoles(Mesh mesh, Vector3[] vertices, Matrix4x4 toModel, float floor, float height)
    {
        // Count edges in position space so the hair's UV seams are not mistaken for holes.
        if (mesh.subMeshCount != 1)
            return 0;

        var modelPositions = new Vector3[vertices.Length];
        var welded = new Vector3Int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 position = toModel.MultiplyPoint3x4(vertices[i]);
            modelPositions[i] = position;
            welded[i] = Vector3Int.RoundToInt(position * (100000f / height));
        }

        var triangles = new List<int>(mesh.GetTriangles(0));
        var boundary = new Dictionary<(Vector3Int, Vector3Int), (int Start, int End, int Uses)>();
        void Count(int start, int end)
        {
            if (Mathf.Min(modelPositions[start].y, modelPositions[end].y) < floor + height * .907f)
                return;

            var a = welded[start];
            var b = welded[end];
            if (a == b)
                return;
            bool ordered = a.x != b.x ? a.x < b.x : a.y != b.y ? a.y < b.y : a.z < b.z;
            var key = ordered ? (a, b) : (b, a);
            boundary[key] = boundary.TryGetValue(key, out var entry)
                ? (entry.Start, entry.End, entry.Uses + 1)
                : (start, end, 1);
        }

        for (int i = 0; i < triangles.Count; i += 3)
        {
            Count(triangles[i], triangles[i + 1]);
            Count(triangles[i + 1], triangles[i + 2]);
            Count(triangles[i + 2], triangles[i]);
        }

        var outgoing = boundary.Values.Where(edge => edge.Uses == 1).ToLookup(edge => welded[edge.Start]);
        var visited = new HashSet<Vector3Int>();
        int closed = 0;
        Vector2[] uv = mesh.uv;
        // Keep the outer silhouette intact. Only cap small, simple, genuinely closed openings.
        foreach (var group in outgoing)
        {
            if (visited.Contains(group.Key))
                continue;
            var loop = new List<int>();
            var start = group.Key;
            var next = start;
            bool complete = false;
            while (visited.Add(next))
            {
                var edges = outgoing[next];
                if (edges.Count() != 1)
                    break;
                var edge = edges.First();
                loop.Add(edge.Start);
                next = welded[edge.End];
                if (next == start)
                {
                    complete = true;
                    break;
                }
            }

            if (!complete || loop.Count < 3 || loop.Count > 64)
                continue;
            int first = loop[0];
            if (loop.Any(i => Vector3.Distance(modelPositions[i], modelPositions[first]) > height * .028f ||
                Vector2.Distance(uv[i], uv[first]) > .22f))
                continue;

            for (int i = 1; i + 1 < loop.Count; i++)
            {
                triangles.Add(first);
                triangles.Add(loop[i + 1]);
                triangles.Add(loop[i]);
            }
            closed++;
        }

        mesh.SetTriangles(triangles, 0, false);
        return closed;
    }

}
