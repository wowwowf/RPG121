using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PaleHunt
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var near = new Vector3(134f, 19.5f, 156f);
        var sb = new StringBuilder();
        var list = new List<Renderer>();
        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (!r.gameObject.scene.IsValid() || !r.enabled) continue;
            if (Vector3.Distance(r.bounds.center, near) > 14f) continue;
            list.Add(r);
        }
        list.Sort((a, b) => (b.bounds.size.x * b.bounds.size.z).CompareTo(a.bounds.size.x * a.bounds.size.z));
        int shown = 0;
        foreach (var r in list)
        {
            var b = r.bounds;
            if (b.size.x * b.size.z < 4f) continue;
            var mat = r.sharedMaterial;
            sb.AppendLine(string.Format("{0,-46}|c={1}|sz={2}|mat={3}|shader={4}",
                r.gameObject.name, b.center.ToString("F1"), b.size.ToString("F2"),
                mat ? mat.name : "null", mat ? mat.shader.name : "-"));
            if (++shown > 30) break;
        }
        File.WriteAllText("../../outputs/Chapter1/pale-hunt.txt", sb.ToString());
        Debug.Log("PALEHUNT " + shown);
        EditorApplication.Exit(0);
    }
}
