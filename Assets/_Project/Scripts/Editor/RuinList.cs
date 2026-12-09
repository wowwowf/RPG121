using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RuinList
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/ruin-bounds.txt";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var near = new Vector3(126f, 21.5f, 188f);
        var list = new List<Renderer>();
        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (!r.gameObject.scene.IsValid()) continue;
            if (!r.enabled) continue;
            if (Vector3.Distance(r.bounds.center, near) < 22f) list.Add(r);
        }
        list.Sort((a, b) => Vector3.Distance(a.bounds.center, near).CompareTo(Vector3.Distance(b.bounds.center, near)));
        var sb = new StringBuilder();
        foreach (var r in list)
        {
            var b = r.bounds;
            sb.AppendLine(string.Format("{0,-42}|c={1}|sz={2}|d={3:F1}|mat={4}|shader={5}",
                r.gameObject.name, b.center.ToString("F1"), b.size.ToString("F2"),
                Vector3.Distance(b.center, near),
                r.sharedMaterial ? r.sharedMaterial.name : "null",
                r.sharedMaterial ? r.sharedMaterial.shader.name : "-"));
        }
        File.WriteAllText(Out, sb.ToString());
        Debug.Log("RUINLIST count=" + list.Count);
        EditorApplication.Exit(0);
    }
}
