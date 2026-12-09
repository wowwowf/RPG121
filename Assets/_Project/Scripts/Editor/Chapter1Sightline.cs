using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// What you can actually see from eye level, ranked.
///
/// Casts a fan of rays from eight standing positions around the creek bank and, for each
/// ray, finds the nearest renderer whose world bounds it enters - no colliders involved,
/// so props without physics still count. Every ray votes for exactly one object, which
/// makes the result a visibility ranking rather than a list of everything nearby.
///
/// The complaints are all about flat, large, dark shapes, so the ranking is filtered to
/// objects that are both wide and thin. Whatever tops that list is the thing on screen.
///
/// Read-only. Run: -executeMethod Chapter1Sightline.Run
/// Writes: outputs/Chapter1/sightline/visible.txt
/// </summary>
public static class Chapter1Sightline
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/sightline/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
            .Where(r => r && r.enabled && r.gameObject.scene.IsValid() && r.gameObject.activeInHierarchy)
            .ToArray();
        Debug.Log($"SIGHT {all.Length} active renderers");

        // Standing positions on the bank, at head height, all around the patch.
        Vector3[] eyes =
        {
            new Vector3(128f, 22.0f, 196f), new Vector3(128f, 21.8f, 178f),
            new Vector3(120f, 21.6f, 186f), new Vector3(136f, 21.8f, 186f),
            new Vector3(124f, 21.4f, 168f), new Vector3(132f, 21.6f, 200f),
            new Vector3(118f, 21.4f, 176f), new Vector3(140f, 21.8f, 176f),
        };

        var votes = new Dictionary<Renderer, int>();
        var nearest = new Dictionary<Renderer, float>();
        int rays = 0;

        foreach (var eye in eyes)
        {
            for (int a = 0; a < 48; a++)
            {
                for (int p = 0; p < 2; p++)
                {
                    float yaw = a * Mathf.PI * 2f / 48f;
                    float pitch = p == 0 ? -0.06f : -0.22f;
                    var ray = new Ray(eye, new Vector3(Mathf.Cos(yaw), pitch, Mathf.Sin(yaw)).normalized);
                    rays++;

                    Renderer best = null;
                    float bestD = float.MaxValue;
                    foreach (var r in all)
                    {
                        var b = r.bounds;
                        if (!b.IntersectRay(ray, out float d)) continue;
                        if (d < 0f) d = 0f;
                        if (d >= bestD) continue;
                        bestD = d; best = r;
                    }
                    if (!best) continue;
                    votes[best] = votes.TryGetValue(best, out int v) ? v + 1 : 1;
                    if (!nearest.ContainsKey(best) || bestD < nearest[best]) nearest[best] = bestD;
                }
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine($"rays {rays}, eyes {eyes.Length}, renderers hit {votes.Count}");
        sb.AppendLine();
        sb.AppendLine("=== flat and large (min dimension < 0.35 x max, max > 1.2 m), by votes ===");
        foreach (var kv in votes.OrderByDescending(k => k.Value))
        {
            var r = kv.Key;
            var b = r.bounds;
            float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float min = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
            if (max <= 1.2f || min > max * 0.35f) continue;
            sb.AppendLine($"votes {kv.Value,4} d={nearest[r],5:F1} {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} at {b.center:F1} "
                + $"mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} shader={(r.sharedMaterial && r.sharedMaterial.shader ? r.sharedMaterial.shader.name : "-")} "
                + $"enabled={r.enabled} {ObjPath(r)}");
        }
        sb.AppendLine();
        sb.AppendLine("=== everything hit, by votes ===");
        foreach (var kv in votes.OrderByDescending(k => k.Value))
        {
            var r = kv.Key;
            var b = r.bounds;
            sb.AppendLine($"votes {kv.Value,4} d={nearest[r],5:F1} {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} at {b.center:F1} "
                + $"mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} {ObjPath(r)}");
        }

        File.WriteAllText(Path.Combine(dir, "visible.txt"), sb.ToString());
        Debug.Log("SIGHT done");
        EditorApplication.Exit(0);
    }

    static string ObjPath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
