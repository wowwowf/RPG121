using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The trunks the player can walk through. Tree meshes in this scene carry at most
/// one thin capsule round the stem, so the root flare and every leaning limb are
/// open air - which is what the player saw as "a rock on the left you can walk
/// into". This gives each nearby trunk its own mesh surface. Foliage cards are
/// skipped on purpose: leaves should not stop anyone.
/// </summary>
public static class Chapter1TrunkFix
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);

        MonoBehaviour move = null;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if (m && m.GetType().Name == "PlayerMove") { move = m; break; }
        if (!move) { Debug.LogError("TRUNK no player"); EditorApplication.Exit(1); return; }
        var player = move.transform.position;

        int added = 0, skipped = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            var mesh = mf.sharedMesh;
            if (!mesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            string n = mf.name.ToLowerInvariant();
            string p = mf.transform.parent ? mf.transform.parent.name.ToLowerInvariant() : "";
            bool trunk = n.Contains("oak") || n.Contains("pine") || n.Contains("alder") ||
                         n.Contains("willow") || n.Contains("trunk") || n.Contains("bole") ||
                         p.Contains("oak") || p.Contains("pine") || p.Contains("alder") || p.Contains("willow");
            if (!trunk) continue;
            if (n.Contains("foliage") || p.Contains("foliage") || n.Contains("canopy") || n.Contains("crown")) { skipped++; continue; }
            if (mf.GetComponent<MeshCollider>()) { skipped++; continue; }

            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) { skipped++; continue; }
            if (Vector3.Distance(r.bounds.ClosestPoint(player), player) > 26f) continue;
            int tris = mesh.triangles.Length / 3;
            if (tris > 40000 || mesh.vertexCount < 40) { skipped++; continue; }

            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = false;
            added++;
            Debug.Log($"TRUNK sealed '{mf.name}' <{(mf.transform.parent ? mf.transform.parent.name : "-")}> tris={tris} bounds={V(r.bounds.min)}..{V(r.bounds.max)}");
        }
        Debug.Log($"TRUNK sealed {added}, skipped {skipped}");
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("TRUNK SAVED");
        EditorApplication.Exit(0);
    }
}

