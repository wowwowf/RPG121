using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Confirms the trunk pick: casts the game camera's ray through the screen
/// point of the shape the player walked into and reports what solid it hits, and at
/// what distance. Before the trunk fix these rays went through into the far cliff.</summary>
public static class Chapter1HitTest
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        Vector2[] pts =
        {
            new Vector2(0.23f, 0.47f), new Vector2(0.19f, 0.56f),
            new Vector2(0.28f, 0.38f), new Vector2(0.14f, 0.62f)
        };
        var sb = new StringBuilder();
        foreach (var pt in pts)
        {
            var ray = cam.ScreenPointToRay(new Vector3(pt.x * 1920f, pt.y * 1080f));
            sb.AppendLine($"HIT screen {pt} ({(ray.direction * 8f + ray.origin)})");
            var hits = Physics.RaycastAll(ray, 16f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
                sb.AppendLine($"    {h.distance:F2} m  {h.collider.name} <{(h.collider.transform.parent ? h.collider.transform.parent.name : "-")}> {h.collider.GetType().Name}");
            if (hits.Length == 0) sb.AppendLine("    nothing solid within 16 m");
        }
        Debug.Log(sb.ToString());
        Debug.Log("HIT done");
        EditorApplication.Exit(0);
    }
}
