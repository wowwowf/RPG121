using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Names every renderer within 14 m of the hut, with its hierarchy path, so the two
/// things still visible off the approach - a ring on the wall to the east and a
/// standing figure to the south-east - can be identified instead of guessed at.
/// Read-only.
/// </summary>
public static class Chapter1EastAudit
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("EAST no hut"); EditorApplication.Exit(1); return; }

        var list = new List<(float d, string path, Vector3 c, Vector3 size, bool on)>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (r.transform.IsChildOf(hut.transform)) continue;
            if (r.GetComponentInParent<Terrain>()) continue;
            float d = Vector3.Distance(hut.transform.position, r.bounds.center);
            if (d > 14f) continue;
            list.Add((d, Path(r.transform), r.bounds.center, r.bounds.size, r.enabled));
        }
        list.Sort((a, b) => a.d.CompareTo(b.d));

        foreach (var e in list)
            Debug.Log($"EAST {e.d:F1}m {(e.on ? "on " : "off")} {e.path}  centre={e.c} size={e.size}");
        Debug.Log($"EAST total {list.Count}");
        Debug.Log("EAST done");
        EditorApplication.Exit(0);
    }
}
