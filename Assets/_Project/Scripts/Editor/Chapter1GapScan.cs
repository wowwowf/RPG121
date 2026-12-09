using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Reads the north zone the way the player meets it: stands where the player is
/// standing, looks where the camera is looking, and reports (a) every mesh within
/// arm's reach that has no collision, (b) every collider with nothing drawn on it,
/// and (c) a global list of drawn-but-intangible volumes big enough to walk into.
/// Written to answer "the rock on the left can be walked through".
/// </summary>
public static class Chapter1GapScan
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    static bool Foliage(string n)
    {
        n = n.ToLowerInvariant();
        return n.Contains("grass") || n.Contains("fern") || n.Contains("flower") ||
               n.Contains("moss") || n.Contains("pollen") || n.Contains("petal") ||
               n.Contains("leaf") || n.Contains("_02") || n.Contains("_01") ||
               n.Contains("reed") || n.Contains("sedge") || n.Contains("clover");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);

        MonoBehaviour move = null;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if (m && m.GetType().Name == "PlayerMove") { move = m; break; }
        if (!move) { Debug.LogError("GAP no player"); EditorApplication.Exit(1); return; }

        var player = move.transform;
        var cam = Camera.main;
        Vector3 look = cam ? cam.transform.forward : player.forward;
        look.y = 0f; look.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, look).normalized;
        Debug.Log($"GAP player={V(player.position)} cam={(cam ? V(cam.transform.position) : "none")} look={V(look)} right={V(right)}");

        // ---- what is within reach of the player -----------------------------
        var near = new List<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r.enabled || !r.gameObject.scene.IsValid()) continue;
            if (r.GetComponentInParent<Terrain>()) continue;
            var b = r.bounds;
            float d = Vector3.Distance(b.ClosestPoint(player.position), player.position);
            if (d > 9f) continue;

            var cols = r.GetComponentsInChildren<Collider>(true);
            int live = 0;
            foreach (var c in cols) if (c.enabled && c.gameObject.activeInHierarchy) live++;
            float vol = b.size.x * b.size.y * b.size.z;
            bool noCol = live == 0;
            if (Foliage(r.name) && vol < 1.2f) continue;

            near.Add($"{r.name} <{(r.transform.parent ? r.transform.parent.name : "-")}> d={d:F2} vol={vol:F1} " +
                     $"col={live} bounds={V(b.min)}..{V(b.max)}{(noCol ? "  << INTANGIBLE" : "")}");
        }
        near.Sort();
        var sb = new StringBuilder();
        sb.AppendLine($"GAP near-player meshes ({near.Count}):");
        foreach (var s in near) sb.AppendLine("  " + s);
        Debug.Log(sb.ToString());

        // ---- the exact piece the camera is looking at on the left -----------
        // Left of the view, 1.5-4 m ahead, hip to head height: sample a small grid
        // and name every mesh whose geometry occupies those points, using a ray
        // from the sample point back towards the camera so it can hit both faces.
        var probe = new List<string>();
        for (float ang = -70f; ang <= 10f; ang += 10f)
            for (float dist = 1.5f; dist <= 5.0f; dist += 0.5f)
                for (float h = 0.6f; h <= 2.4f; h += 0.6f)
                {
                    var dir = Quaternion.AngleAxis(ang, Vector3.up) * look;
                    var p = player.position + dir * dist;
                    p.y = player.position.y + h;
                    var hits = Physics.RaycastAll(p, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var hh in hits)
                        probe.Add($"{hh.collider.name} @ {V(hh.point)}");
                }
        var byName = new Dictionary<string, int>();
        foreach (var s in probe)
        {
            var n = s.Split('@')[0].Trim();
            byName.TryGetValue(n, out int c);
            byName[n] = c + 1;
        }
        var sb2 = new StringBuilder();
        sb2.AppendLine($"GAP colliders under the left-front footprint ({probe.Count} hits, {byName.Count} names):");
        foreach (var kv in byName) sb2.AppendLine($"  {kv.Key} x{kv.Value}");

        // ---- anything drawn but not solid, big enough to walk into ----------
        var ghosts = new List<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r.enabled || !r.gameObject.scene.IsValid()) continue;
            if (r.GetComponentInParent<Terrain>()) continue;
            if (Foliage(r.name)) continue;
            var b = r.bounds;
            if (b.size.x * b.size.y * b.size.z < 2f) continue;
            var cols = r.GetComponentsInChildren<Collider>(true);
            int live = 0;
            foreach (var c in cols) if (c.enabled) live++;
            if (live > 0) continue;
            if (Vector3.Distance(b.ClosestPoint(player.position), player.position) > 60f) continue;
            ghosts.Add($"{r.name} <{(r.transform.parent ? r.transform.parent.name : "-")}> " +
                       $"vol={b.size.x * b.size.y * b.size.z:F1} bounds={V(b.min)}..{V(b.max)}");
        }
        ghosts.Sort();
        sb2.AppendLine($"GAP drawn-but-not-solid volumes within 60 m ({ghosts.Count}):");
        foreach (var s in ghosts) sb2.AppendLine("  " + s);

        // ---- solids with nothing drawn on them ------------------------------
        var unseen = new List<string>();
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (!c.enabled || !c.gameObject.scene.IsValid()) continue;
            if (c is TerrainCollider) continue;
            var r = c.GetComponent<Renderer>();
            if (r && r.enabled) continue;
            var rs = c.GetComponentsInChildren<Renderer>(true);
            bool drawn = false;
            foreach (var rr in rs) if (rr.enabled) { drawn = true; break; }
            if (drawn) continue;
            var b = c.bounds;
            if (Vector3.Distance(b.ClosestPoint(player.position), player.position) > 40f) continue;
            unseen.Add($"{c.name} ({c.GetType().Name}) <{(c.transform.parent ? c.transform.parent.name : "-")}> bounds={V(b.min)}..{V(b.max)}");
        }
        unseen.Sort();
        sb2.AppendLine($"GAP invisible colliders within 40 m ({unseen.Count}):");
        foreach (var s in unseen) sb2.AppendLine("  " + s);

        Debug.Log(sb2.ToString());
        Debug.Log("GAP done");

        // keep the report on disk as well; the console truncates
        var path = "../outputs/Chapter1/ruin/gapscan.txt";
        System.IO.Directory.CreateDirectory("../outputs/Chapter1/ruin");
        System.IO.File.WriteAllText(path, sb.ToString() + sb2.ToString());
        EditorApplication.Exit(0);
    }
}
