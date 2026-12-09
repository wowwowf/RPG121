using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Names what is drawn at a given screen point. Raycasts skip anything without a
/// collider, which is exactly the thing being investigated, so this walks the game
/// camera's ray in 10 cm steps and reports every renderer whose bounds contain each
/// sample, smallest volume first - the smallest box that contains the point is
/// almost always the piece of geometry the player is looking at. It prints the
/// colliders on those renderers, so "solid or not" comes out with the name.
/// </summary>
public static class Chapter1Pick
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
    static string B(Bounds b) => $"{V(b.min)}..{V(b.max)}";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        if (!cam) { Debug.LogError("PICK no camera"); EditorApplication.Exit(1); return; }

        // normalised screen points on the shape in question (x right, y up)
        Vector2[] pts =
        {
            new Vector2(0.23f, 0.47f), new Vector2(0.20f, 0.55f),
            new Vector2(0.27f, 0.40f), new Vector2(0.16f, 0.60f)
        };

        var all = new List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            if (r.enabled && r.gameObject.scene.IsValid() && !r.GetComponentInParent<Terrain>()) all.Add(r);

        var sb = new StringBuilder();
        sb.AppendLine($"PICK cam={V(cam.transform.position)} fov={cam.fieldOfView} aspect={cam.aspect}");
        foreach (var pt in pts)
        {
            var ray = cam.ScreenPointToRay(new Vector3(pt.x * 1920f, pt.y * 1080f));
            sb.AppendLine($"PICK screen {pt} ray {V(ray.direction)}");
            for (float t = 0.6f; t < 14f; t += 0.2f)
            {
                var p = ray.GetPoint(t);
                var hits = new List<Renderer>();
                foreach (var r in all) if (r.bounds.Contains(p)) hits.Add(r);
                if (hits.Count == 0) continue;
                hits.Sort((a, b) => (a.bounds.size.x * a.bounds.size.y * a.bounds.size.z)
                    .CompareTo(b.bounds.size.x * b.bounds.size.y * b.bounds.size.z));
                var h = hits[0];
                var cols = h.GetComponentsInChildren<Collider>(true);
                int live = 0;
                foreach (var c in cols) if (c.enabled) live++;
                sb.AppendLine($"  t={t:F1} {V(p)} -> {h.name} <{(h.transform.parent ? h.transform.parent.name : "-")}> " +
                              $"vol={h.bounds.size.x * h.bounds.size.y * h.bounds.size.z:F1} col={live} bounds={B(h.bounds)}");
                break;
            }
        }
        Debug.Log(sb.ToString());
        Debug.Log("PICK done");
        EditorApplication.Exit(0);
    }
}
