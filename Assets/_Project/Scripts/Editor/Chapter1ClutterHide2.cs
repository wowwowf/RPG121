using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Second pass on the stray flat props, this time the hanging strands and the runoff
/// reflection strips, with a self-framed before/after for each of the first four.
///
/// Why these: after the root plates came out buried, the remaining candidates for "flat,
/// thin, dark, floating at odd angles" among active props are the five hanging root
/// strands (0.6-0.9 m wide cards, 2.5-3.4 m long, hanging in open air) and the two runoff
/// reflection strips (4.3 x 21.8 m and 3.6 x 32.5 m planes lying in the track). A
/// reflection plane at night is a long band of ripples with hard straight edges - which
/// is exactly the striped panel in the screenshots. Neither family carries a collider, so
/// switching the renderer off costs nothing in gameplay.
///
/// Renderer.enabled only; every GameObject, material and collider stays intact.
///
/// Run: -executeMethod Chapter1ClutterHide2.Run
/// Writes: outputs/Chapter1/clutter2/{list.txt, before-*.png, after-*.png}
/// </summary>
public static class Chapter1ClutterHide2
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/clutter2/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var targets = new List<Renderer>();
        var report = new StringBuilder("hidden:\n");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r || !r.enabled || !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy) continue;
            var m = r.sharedMaterial;
            string mat = m ? m.name : "";
            string nm = r.name;

            bool hanging = mat.StartsWith("Hanging roots") || nm.StartsWith("Hanging roots")
                || mat.Contains("root-drape");
            bool reflection = mat.Contains("Runoff reflection") || mat.Contains("Creek bed reflections")
                || nm.Contains("worn track") || nm.Contains("worn depressions");
            if (!hanging && !reflection) continue;

            targets.Add(r);
            var b = r.bounds;
            report.AppendLine($"{(hanging ? "hanging" : "reflection")}\t{b.center:F1}\t{b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\t{mat}\t{ObjPath(r)}");
        }
        report.AppendLine($"total {targets.Count}");

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.39f);

        var camGo = new GameObject("HIDE2_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 50f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 800f;
        var rt = new RenderTexture(420, 280, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var lightGo = new GameObject("HIDE2_LIGHT");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = Color.white;

        // Frame the four biggest, so the pair of pictures for each is unambiguous.
        var framed = targets.OrderByDescending(r => Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z)))
                            .Take(4).ToList();
        var framedBounds = framed.Select(r => r.bounds).ToList();

        for (int k = 0; k < framed.Count; k++)
            ShotAt(dir, $"before-{k}", cam, rt, light, framedBounds[k]);

        foreach (var r in targets) r.enabled = false;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        for (int k = 0; k < framed.Count; k++)
            ShotAt(dir, $"after-{k}", cam, rt, light, framedBounds[k]);

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        File.WriteAllText(Path.Combine(dir, "list.txt"), report.ToString());
        Debug.Log($"HIDE2 switched off {targets.Count} flat props");
        EditorApplication.Exit(0);
    }

    static void ShotAt(string dir, string name, Camera cam, RenderTexture rt, Light light, Bounds b)
    {
        float reach = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));
        Vector3 look = new Vector3(0.3f, 0.25f, 1f).normalized;
        Vector3 eye = b.center + look * (reach * 1.8f + 3f);
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.LookRotation(b.center - eye, Vector3.up);
        light.transform.rotation = Quaternion.LookRotation(-(b.center - eye), Vector3.up);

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

    static string ObjPath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
