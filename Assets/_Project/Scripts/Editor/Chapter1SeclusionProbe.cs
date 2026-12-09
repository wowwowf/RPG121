using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Read-only survey for the "make the hut feel remote" pass.
///
/// Two questions this answers before anything is moved or hidden:
///   1. how big are the vegetation prefabs, so a screen of trees can be sized sanely;
///   2. what does the player actually see off the sides of the approach, and looking
///      north from behind the hut - i.e. which of the sanctuary pieces are in frame.
///
/// Nothing is saved. Output goes to outputs/Chapter1/seclude.
/// </summary>
public static class Chapter1SeclusionProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/seclude";

    const int RW = 1280, RH = 720;

    static Transform hut;

    static Vector3 Local(float x, float y, float z) => hut.TransformPoint(new Vector3(x, y, z));

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var camera = Camera.main;
        camera.transform.position = pos;
        camera.transform.rotation = Quaternion.LookRotation(look - pos);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Path.Combine(Out, label + ".png"), tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static void PrefabSize(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) { Debug.Log($"SECLUDE prefab missing {path}"); return; }
        var go = (GameObject)UnityEngine.Object.Instantiate(prefab);
        go.transform.position = new Vector3(0f, -5000f, 0f);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) { Debug.Log($"SECLUDE {go.name} no renderer"); }
        else
        {
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            Debug.Log($"SECLUDE prefab {go.name} size={b.size} renderers={rs.Length}");
        }
        UnityEngine.Object.DestroyImmediate(go);
    }

    static readonly string[] Sanctuary =
    {
        "statue", "gallery", "arch", "masonry", "monument", "alabaster",
        "memorial", "castle_door", "pier", "gate", "chapel", "sanctum",
        "carved", "footing", "frieze", "column", "plinth", "capital"
    };

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var go = GameObject.Find("Chapter1 StoneHut");
        if (!go) { Debug.LogError("SECLUDE no hut"); EditorApplication.Exit(1); return; }
        hut = go.transform;

        PrefabSize("Assets/_Project/Prefabs/AncientForest_Oak.prefab");
        PrefabSize("Assets/_Project/Prefabs/AncientForest_ScotsPine.prefab");
        PrefabSize("Assets/_Project/Prefabs/AncientForest_LadyFern.prefab");
        PrefabSize("Assets/_Project/Prefabs/AncientForest_RiverRock.prefab");

        var mark = GameObject.Find("Chapter1 door mark");
        Vector3 door = mark ? mark.transform.position : Local(-0.90f, 0f, 2.35f);
        Vector3 out3 = door - hut.position; out3.y = 0f; out3.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, out3).normalized;
        Vector3 eye = Vector3.up * 1.60f;

        // what the player faces on the way in, and what sits to either side of him
        Vector3 stand = door + out3 * 12f;
        Snap("p-approach-l", stand + eye, door + eye - side * 9f);
        Snap("p-approach-r", stand + eye, door + eye + side * 9f);
        Snap("p-door-back", door + out3 * 2.0f + eye, door + out3 * 20f - side * 4f + eye);

        // behind the building: the direction the story points (the northern mountain)
        Snap("p-north", Local(0f, 1.70f, -8.5f), Local(0f, 2.60f, -40f));
        // east face: the sanctuary pieces are all on this side
        Snap("p-east", Local(9.0f, 1.70f, 0.5f), Local(30f, 2.20f, 0.5f));
        // looking back south from the hut, i.e. what the player leaves behind him
        Snap("p-south", Local(0f, 1.70f, -7f), Local(0f, 2.00f, 26f));

        // inventory: every renderer within 30 m of the hut that reads as built stone
        var hits = new List<(string name, float dist, Vector3 size)>();
        foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (mf.transform.IsChildOf(hut)) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) continue;
            bool built = false;
            foreach (var k in Sanctuary)
                if (mf.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { built = true; break; }
            if (!built) continue;
            var b = r.bounds;
            float d = Vector3.Distance(hut.position, b.center);
            if (d > 30f) continue;
            hits.Add((mf.name, d, b.size));
        }
        hits.Sort((a, b) => a.dist.CompareTo(b.dist));
        foreach (var h in hits)
            Debug.Log($"SECLUDE built {h.dist:F1}m {h.name} size={h.size}");

        Debug.Log("SECLUDE done");
        EditorApplication.Exit(0);
    }
}
