using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Lists everything whose renderer bounds reach into the hut's interior volume -
// growing a building is not just a mesh job: the props that used to stand beside
// it end up inside it. Read-only, prints a report.
public static class Chapter1HutIntrusion
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    // interior of the rebuilt hut, in metres, relative to Chapter1 StoneHut
    const float W = 7.30f, D = 5.90f, T = 0.72f, ROOF = 3.40f;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("INTRUDE no hut"); EditorApplication.Exit(1); return; }

        // a box a little inside the walls, up to the ceiling
        Vector3 centre = hut.transform.TransformPoint(new Vector3(0f, ROOF * 0.5f, 0f));
        Vector3 half = new Vector3(W / 2f - T - 0.05f, ROOF * 0.5f, D / 2f - T - 0.05f);
        var room = new Bounds(centre, half * 2f);
        var roomLocal = new Bounds(new Vector3(0f, ROOF * 0.5f, 0f), half * 2f);
        Debug.Log($"INTRUDE room world centre={centre} size={room.size}");

        var sb = new StringBuilder();
        int n = 0, details = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r.enabled) continue;
            if (r.transform.IsChildOf(hut.transform)) continue;
            if (r is ParticleSystemRenderer) continue;
            if (r.GetComponentInParent<Camera>()) continue;
            if (r.GetComponentInParent<Light>()) continue;
            if (r.name.Contains("Chapter1 hut")) continue;

            if (!room.Intersects(r.bounds)) continue;
            // name it by its local position in the hut, that is what tells us where to look
            Vector3 lp = hut.transform.InverseTransformPoint(r.bounds.center);
            sb.AppendLine($"  {r.transform.name} | root={Root(r.transform).name} | " +
                          $"local=({lp.x:F2},{lp.y:F2},{lp.z:F2}) | size=({r.bounds.size.x:F2},{r.bounds.size.y:F2},{r.bounds.size.z:F2}) | " +
                          $"insideRoom={roomLocal.Contains(lp)}");
            n++;
            if (n > 60) { sb.AppendLine("  ...truncated"); break; }
        }
        Debug.Log($"INTRUDE {n} renderers intersect:\n{sb}");

        // terrain detail (grass / flowers painted on the ground) inside the footprint
        var t = Terrain.activeTerrain;
        if (t && t.terrainData)
        {
            var td = t.terrainData;
            var size = td.size;
            var origin = t.transform.position;
            int res = td.detailResolution;
            foreach (var layer in td.detailPrototypes)
            {
                var arr = td.GetDetailLayer(0, 0, res, res, System.Array.IndexOf(td.detailPrototypes, layer));
                int total = 0;
                for (int y = 0; y < res; y++)
                    for (int x = 0; x < res; x++)
                    {
                        if (arr[y, x] == 0) continue;
                        float wx = origin.x + (x + 0.5f) / res * size.x;
                        float wz = origin.z + (y + 0.5f) / res * size.z;
                        Vector3 lp = hut.transform.InverseTransformPoint(new Vector3(wx, 0f, wz));
                        if (Mathf.Abs(lp.x) < W / 2f - T && Mathf.Abs(lp.z) < D / 2f - T) total += arr[y, x];
                    }
                if (total > 0) { Debug.Log($"INTRUDE detail '{layer.prototype.name}' inside room = {total}"); details += total; }
            }
            Debug.Log($"INTRUDE detail total inside room = {details}");
        }

        Debug.Log("INTRUDE done");
        EditorApplication.Exit(0);
    }

    static Transform Root(Transform t)
    {
        while (t.parent != null && t.parent.parent != null) t = t.parent;
        return t;
    }
}
