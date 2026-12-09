using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Fires horizontal rays west from the strip between the hut and the cliff,
/// and reports what they hit. If a stretch of visibly solid rock answers "nothing"
/// then that stretch really is open air and needs a surface of its own.</summary>
public static class Chapter1CliffProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut").transform;
        var sb = new StringBuilder();
        sb.AppendLine($"CLIFFP hut={V(hut.position)}");

        for (float z = 183f; z <= 190f; z += 0.8f)
            for (float y = 21.2f; y <= 23.6f; y += 0.8f)
            {
                var o = new Vector3(127.6f, y, z);
                var hits = Physics.RaycastAll(o, Vector3.left, 9f, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                var line = $"CLIFFP from {V(o)} west: ";
                if (hits.Length == 0) line += "NOTHING";
                else
                    foreach (var h in hits)
                        line += $"{h.distance:F2}m {h.collider.name} | ";
                sb.AppendLine(line);
            }
        Debug.Log(sb.ToString());
        Debug.Log("CLIFFP done");
        EditorApplication.Exit(0);
    }
}
