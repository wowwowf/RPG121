using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Which meshes actually have geometry inside the hut's room? Bounds lie - a cliff
// mesh whose box overlaps the room may be nowhere near it. This counts real
// vertices inside the room volume and reports the worst offenders.
public static class Chapter1RoomVertices
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const float W = 7.30f, D = 5.90f, T = 0.72f, ROOF = 3.40f;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("ROOMVERT no hut"); EditorApplication.Exit(1); return; }

        var room = new Bounds(new Vector3(0f, ROOF * 0.5f, 0f),
                              new Vector3(W - 2f * T - 0.08f, ROOF - 0.05f, D - 2f * T - 0.08f));
        var toLocal = hut.transform.worldToLocalMatrix;
        Debug.Log($"ROOMVERT room local centre={room.center} size={room.size}");

        var hits = new List<(string name, int n, Vector3 deep, float minY, float maxY)>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh) continue;
            if (mf.transform.IsChildOf(hut.transform)) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (r && !r.enabled) continue;

            var verts = mf.sharedMesh.vertices;
            if (verts.Length > 400000) continue;      // skips terrain-sized monsters
            var m = toLocal * mf.transform.localToWorldMatrix;
            int n = 0; float deepest = 0f, minY = 99f, maxY = -99f;
            Vector3 sum = Vector3.zero;
            float overMinX = 0f, overMaxX = 0f, overMinZ = 0f, overMaxZ = 0f;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = m.MultiplyPoint3x4(verts[i]);
                if (!room.Contains(p)) continue;
                n++; sum += p;
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
                overMinX = Mathf.Max(overMinX, room.min.x + 0f - p.x + 0f);   // how far past the -x face
                overMaxX = Mathf.Max(overMaxX, p.x - room.max.x);
                overMinZ = Mathf.Max(overMinZ, room.min.z - p.z);
                overMaxZ = Mathf.Max(overMaxZ, p.z - room.max.z);
                // how far past the nearest interior face, roughly
                float d = Mathf.Min(Mathf.Min(room.max.x - p.x, p.x - room.min.x),
                                    Mathf.Min(room.max.z - p.z, p.z - room.min.z));
                deepest = Mathf.Max(deepest, d);
            }
            if (n == 0) continue;
            var root = Root(mf.transform);
            var mean = sum / n;
            var size = mf.sharedMesh.bounds.size;
            hits.Add(($"{mf.transform.name} (root {root.name}) | mean=({mean.x:F2},{mean.y:F2},{mean.z:F2}) " +
                      $"meshSize=({size.x:F1},{size.y:F1},{size.z:F1}) " +
                      $"past -x={overMinX:F2} +x={overMaxX:F2} -z={overMinZ:F2} +z={overMaxZ:F2}", n,
                      new Vector3(deepest, 0f, 0f), minY, maxY));
        }

        hits.Sort((a, b) => b.n.CompareTo(a.n));
        var sb = new StringBuilder();
        foreach (var h in hits)
            sb.AppendLine($"  {h.n,7} verts inside | up to {h.deep:F2} m past the face | y {h.minY:F2}..{h.maxY:F2} | {h.name}");
        Debug.Log($"ROOMVERT {hits.Count} meshes have vertices in the room:\n{sb}");

        Debug.Log("ROOMVERT done");
        EditorApplication.Exit(0);
    }

    static Transform Root(Transform t)
    {
        while (t.parent != null && t.parent.parent != null) t = t.parent;
        return t;
    }
}
