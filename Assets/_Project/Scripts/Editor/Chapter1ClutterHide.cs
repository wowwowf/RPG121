using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Hides the root-plate props and the leftover placeholder volumes, with before/after
/// frames from the same three eye-level cameras.
///
/// Evidence for the target: the five complaint screenshots all show flat, thin, dark
/// panels - some lying in the shallows as a radial burst, some leaning at odd angles
/// against rocks. In the scene the only active props with that shape are the scanned
/// root plates under the eight "Roots following the bank" nodes (root_cluster_01,
/// pine_roots_a/b): thin scanned sheets 1.9-4.7 m across, sitting at y 19.6-21.7 while
/// the creek surface is at 19.94, i.e. half in the water. The wooden buttress/hanging
/// strand groups that would otherwise fit are already inactive, so they cannot be what
/// is on screen.
///
/// Only Renderer.enabled is touched. GameObjects, colliders and waypoint volumes stay
/// alive, so navigation and triggers keep working and this is one click to undo.
///
/// Run: -executeMethod Chapter1ClutterHide.Run
/// Writes: outputs/Chapter1/clutter/{before,after}-{0,1,2}.png + hidden.txt
/// </summary>
public static class Chapter1ClutterHide
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/clutter/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.34f, 0.37f);

        var camGo = new GameObject("HIDE_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        var rt = new RenderTexture(520, 320, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        Vector3[] eyes = { new Vector3(128f, 22.2f, 196f), new Vector3(133f, 22.0f, 176f), new Vector3(122f, 22.0f, 188f) };
        Vector3[] aims = { new Vector3(126f, 20.8f, 186f), new Vector3(125f, 20.8f, 182f), new Vector3(129f, 20.8f, 184f) };

        for (int k = 0; k < eyes.Length; k++)
            Shoot(dir, $"before-{k}", cam, rt, eyes[k], aims[k]);

        var log = new StringBuilder("hidden renderers:\n");
        var targets = new List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r || !r.enabled || !r.gameObject.scene.IsValid()) continue;
            var m = r.sharedMaterial;
            string mat = m ? m.name : "";
            var b = r.bounds;
            float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));

            bool rootPlate = mat.StartsWith("pine_roots") || mat.StartsWith("root_cluster");
            // Placeholder volumes: a cube or plane left with Unity's default material.
            bool placeholder = mat == "Default-Material" && big > 2f;
            if (!rootPlate && !placeholder) continue;

            targets.Add(r);
            log.AppendLine($"{b.center:F1}\t{b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\t{mat}\t{HidePath(r)}");
        }

        foreach (var r in targets) r.enabled = false;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        for (int k = 0; k < eyes.Length; k++)
            Shoot(dir, $"after-{k}", cam, rt, eyes[k], aims[k]);

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        File.WriteAllText(Path.Combine(dir, "hidden.txt"), log.ToString());
        Debug.Log($"HIDE done: {targets.Count} renderers switched off");
        EditorApplication.Exit(0);
    }

    static void Shoot(string dir, string name, Camera cam, RenderTexture rt, Vector3 eye, Vector3 aim)
    {
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.LookRotation(aim - eye, Vector3.up);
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

    static string HidePath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
