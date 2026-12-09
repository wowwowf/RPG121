using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Palette render: every object drawn flat, in a colour chosen by what family it belongs
/// to. No lighting, no textures - just silhouettes and colour codes.
///
/// This is the fastest way out of the "which object is that dark panel" loop. At ship
/// exposure every candidate is a black rectangle, so the pictures cannot tell bark from
/// stone from a placeholder cube. With family colours they can: a stray board comes out
/// orange (root/bark/wood), magenta (default material), or something else entirely, and
/// the colour alone rules two of the three out.
///
/// Never saves the scene.
///
/// Run: -executeMethod Chapter1IdMap.Run
/// Writes: outputs/Chapter1/idmap/{0..3}.png + legend.txt
/// </summary>
public static class Chapter1IdMap
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/idmap/";

    static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
    {
        { "DEFAULT", new Color(1f, 0f, 1f) },      // magenta - default / unassigned material
        { "WOOD", new Color(1f, 0.45f, 0f) },      // orange  - bark, root, plank, heartwood
        { "STONE", new Color(0.55f, 0.55f, 0.62f) },// grey    - masonry, cliff, boulder
        { "PLANT", new Color(0.15f, 0.75f, 0.25f) },// green   - ferns, grass, moss, leaves
        { "WATER", new Color(0.15f, 0.4f, 1f) },    // blue    - water, reflections, pools
        { "GLOW", new Color(1f, 1f, 0.7f) },        // cream   - lamps, shafts, flames, rays
        { "GROUND", new Color(0.3f, 0.28f, 0.35f) },// violet  - terrain, paths, floors
        { "MARK", new Color(1f, 0.2f, 0.55f) },     // pink    - waypoints, triggers
        { "ACTOR", new Color(1f, 0.95f, 0.1f) },    // yellow  - characters, animated models
        { "OTHER", new Color(0.12f, 0.12f, 0.14f) },// near black - everything else
    };

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var shader = Shader.Find("Unlit/Color");
        if (!shader) { Debug.LogError("IDMAP no Unlit/Color"); EditorApplication.Exit(1); return; }

        var originals = new List<KeyValuePair<Renderer, Material>>();
        var clones = new List<Material>();
        var counts = new Dictionary<string, int>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r || !r.enabled || !r.gameObject.scene.IsValid()) continue;
            if (!r.gameObject.activeInHierarchy) continue;

            string fam = Family(r);
            counts[fam] = counts.TryGetValue(fam, out int c) ? c + 1 : 1;

            var mat = new Material(shader) { name = "idmap " + fam };
            mat.color = Palette[fam];
            originals.Add(new KeyValuePair<Renderer, Material>(r, r.sharedMaterial));
            clones.Add(mat);
            r.sharedMaterial = mat;
        }

        var camGo = new GameObject("ID_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        var rt = new RenderTexture(520, 320, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        // Same patch the complaints come from, plus the hut approach.
        var views = new[]
        {
            new[] { new Vector3(128f, 22.2f, 200f), new Vector3(126f, 20.6f, 186f) },
            new[] { new Vector3(120f, 21.6f, 180f), new Vector3(128f, 20.4f, 188f) },
            new[] { new Vector3(135f, 21.8f, 188f), new Vector3(126f, 20.4f, 180f) },
            new[] { new Vector3(128f, 21.6f, 170f), new Vector3(128f, 20.4f, 182f) },
        };
        for (int k = 0; k < views.Length; k++)
        {
            cam.transform.position = views[k][0];
            cam.transform.rotation = Quaternion.LookRotation(views[k][1] - views[k][0], Vector3.up);
            Shoot(dir, k.ToString(), cam, rt);
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);

        foreach (var kv in originals)
            if (kv.Key) kv.Key.sharedMaterial = kv.Value;
        foreach (var m in clones)
            if (m) Object.DestroyImmediate(m);

        var legend = new StringBuilder("family\trgb\trenderers\n");
        foreach (var kv in Palette)
            legend.AppendLine($"{kv.Key}\t{ColorUtility.ToHtmlStringRGB(kv.Value)}\t{(counts.TryGetValue(kv.Key, out int n) ? n : 0)}");
        File.WriteAllText(Path.Combine(dir, "legend.txt"), legend.ToString());
        Debug.Log($"IDMAP done, families: {string.Join(",", counts.Select(kv => kv.Key + "=" + kv.Value))}");
        EditorApplication.Exit(0);
    }

    static string Family(Renderer r)
    {
        var m = r.sharedMaterial;
        string mat = m ? m.name : "";
        string n = r.name;
        string all = mat + " " + n;

        if (n.Contains("Waypoint") || mat.Contains("Waypoint")) return "MARK";
        if (mat == "Default-Material" || mat == "" || mat == "Default") return "DEFAULT";
        if (all.Contains("tripo") || r is SkinnedMeshRenderer) return "ACTOR";
        if (all.Contains("water") || all.Contains("Water") || all.Contains("reflection") || all.Contains("pools")) return "WATER";
        if (all.Contains("lantern") || all.Contains("flame") || all.Contains("Shaft") || all.Contains("Rays")
            || all.Contains("pollen") || all.Contains("Amber")) return "GLOW";
        if (all.Contains("bark") || all.Contains("Bark") || all.Contains("wood") || all.Contains("Wood")
            || all.Contains("root") || all.Contains("Root") || all.Contains("heartwood") || all.Contains("willow")
            || all.Contains("plank") || all.Contains("BridgeWood") || all.Contains("rubble") && false) return "WOOD";
        if (all.Contains("fern") || all.Contains("Fern") || all.Contains("grass") || all.Contains("moss")
            || all.Contains("Moss") || all.Contains("flower") || all.Contains("leaf") || all.Contains("Foliage")
            || all.Contains("tree") || all.Contains("Tree") || all.Contains("pine") || all.Contains("sedge")) return "PLANT";
        if (all.Contains("ground") || all.Contains("Ground") || all.Contains("path") || all.Contains("litter")
            || all.Contains("flagstone") || all.Contains("Terrain") || all.Contains("surface")) return "GROUND";
        if (all.Contains("stone") || all.Contains("masonry") || all.Contains("cliff") || all.Contains("rock")
            || all.Contains("Rock") || all.Contains("limestone") || all.Contains("Wall") || all.Contains("slate")) return "STONE";
        return "OTHER";
    }

    static void Shoot(string dir, string name, Camera cam, RenderTexture rt)
    {
        var prior = RenderTexture.active;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prior;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
