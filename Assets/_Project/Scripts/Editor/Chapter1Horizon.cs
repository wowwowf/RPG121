using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// How far can you see north from anywhere the player actually stands? The distant
/// range has to sit outside the terrain and clear the escarpments, so this measures
/// the map's extent and the first thing a north-going ray hits from six points.
/// Read-only.
/// </summary>
public static class Chapter1Horizon
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static void Cast(StringBuilder sb, string label, Vector3 from, float pitchDeg)
    {
        var dir = Quaternion.Euler(-pitchDeg, 0f, 0f) * Vector3.forward;   // world +Z is north
        if (Physics.Raycast(from, dir, out RaycastHit hit, 900f, ~0, QueryTriggerInteraction.Ignore))
            sb.AppendLine($"HORIZON {label} pitch={pitchDeg} hit={hit.distance:F1}m {hit.collider.name} " +
                          $"y={hit.point.y:F1}");
        else
            sb.AppendLine($"HORIZON {label} pitch={pitchDeg} open to 900m");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sb = new StringBuilder();

        var terrain = Terrain.activeTerrain;
        if (terrain)
        {
            var td = terrain.terrainData;
            sb.AppendLine($"HORIZON terrain pos={terrain.transform.position} size={td.size} " +
                          $"res={td.heightmapResolution}");
        }
        else sb.AppendLine("HORIZON no active terrain");

        var min = new Vector3(1e9f, 1e9f, 1e9f);
        var max = new Vector3(-1e9f, -1e9f, -1e9f);
        int n = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r.enabled) continue;
            if (r.GetComponentInParent<Terrain>()) continue;
            min = Vector3.Min(min, r.bounds.min);
            max = Vector3.Max(max, r.bounds.max);
            n++;
        }
        sb.AppendLine($"HORIZON renderers={n} extent min={min} max={max} size={max - min}");

        var hut = GameObject.Find("Chapter1 StoneHut");
        Vector3 c = hut ? hut.transform.position : new Vector3(128f, 21f, 187f);
        var bridge = GameObject.Find("Bridge");
        Vector3 b = bridge ? bridge.transform.position : new Vector3(128f, 14.5f, 120f);

        var points = new (string label, Vector3 p)[]
        {
            ("bridge",      new Vector3(b.x, b.y + 1.7f, b.z)),
            ("south-bank",  new Vector3(128f, 21f, 100f)),
            ("spawn",       new Vector3(128f, 21.6f, 177f)),
            ("hut-door",    new Vector3(c.x, c.y + 1.7f, c.z)),
            ("hut-back",    new Vector3(c.x, c.y + 1.7f, c.z + 6f)),
            ("map-centre",  new Vector3(128f, 21f, 160f)),
        };

        foreach (var pt in points)
        {
            Cast(sb, pt.label, pt.p, 0f);
            Cast(sb, pt.label, pt.p, -4f);      // slightly upward
            Cast(sb, pt.label, pt.p, -12f);     // more upward, towards a ridge line
            Cast(sb, pt.label, pt.p, -25f);
        }

        Debug.Log(sb.ToString());
        Debug.Log("HORIZON done");
        EditorApplication.Exit(0);
    }
}
