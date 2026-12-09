using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The cliff west of the hut. When the footprint grew, this body was slid 1.3 m
/// out of the room; the slide exposed a straight cut face and left the block with
/// no mesh surface of its own (its colliders, if any, belong to a sibling), so the
/// player can walk into what reads as solid rock beside the door. This puts a mesh
/// collider on every large cliff/schist body near the hut that does not already
/// carry one.
/// </summary>
public static class Chapter1CliffSeal
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("CLIFF no hut"); EditorApplication.Exit(1); return; }
        var centre = hut.transform.position;

        int added = 0, already = 0, skipped = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            var mesh = mf.sharedMesh;
            if (!mesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            string n = mf.name.ToLowerInvariant();
            if (!(n.Contains("cliff") || n.Contains("schist") || n.Contains("outcrop") ||
                  n.Contains("ledge") || n.Contains("limestone") || n.Contains("rock face"))) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) continue;
            var b = r.bounds;
            if (Vector3.Distance(b.ClosestPoint(centre), centre) > 30f) continue;
            if (b.size.x * b.size.y * b.size.z < 40f) continue;
            int tris = mesh.triangles.Length / 3;
            if (tris > 250000) { skipped++; Debug.Log($"CLIFF skip '{mf.name}' {tris} tris"); continue; }
            if (mf.GetComponent<MeshCollider>()) { already++; continue; }

            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
            added++;
            Debug.Log($"CLIFF sealed '{mf.name}' <{(mf.transform.parent ? mf.transform.parent.name : "-")}> " +
                      $"tris={tris} bounds={V(b.min)}..{V(b.max)}");
        }
        Debug.Log($"CLIFF sealed {added}, already {already}, skipped {skipped}");
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("CLIFF SAVED");
        EditorApplication.Exit(0);
    }
}
