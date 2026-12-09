using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Hides large surfaces that have no texture at all, and shoots them framed by their own
/// bounds so the before/after needs no camera coordinates.
///
/// The five complaint screenshots show big flat panels with no material detail - not stone,
/// not bark, just a slab of grey. In the scene the only family that behaves that way is a
/// renderer whose material is a bare Standard shader with no albedo assigned: it takes no
/// texture, so it reads as an unlit panel whatever the lighting does. "Watch gate masonry"
/// (a 11.2 x 11.9 x 1.9 m wall, material literally named "Standard") is the example.
///
/// The rule is "Standard shader + no main texture + at least 1.5 m across", which is by
/// definition an unfinished surface rather than a design choice. Renderer.enabled only.
///
/// Run: -executeMethod Chapter1BareSurfaces.Run
/// Writes: outputs/Chapter1/bare/{list.txt, before-*.png, after-*.png}
/// </summary>
public static class Chapter1BareSurfaces
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/bare/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var hits = new List<Renderer>();
        var report = new StringBuilder("untextured large surfaces:\n");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r || !r.enabled || !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy) continue;
            var m = r.sharedMaterial;
            if (!m || !m.shader) continue;
            if (!m.shader.name.Contains("Standard")) continue;
            var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            if (tex) continue;
            var b = r.bounds;
            float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (big < 1.5f) continue;
            hits.Add(r);
            report.AppendLine($"{b.center:F1}\t{b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\tbig={big:F1}\tmat={m.name}\t{ObjPath(r)}");
        }
        report.AppendLine($"total {hits.Count}");

        // Frame each of the two largest from a person's height, so the pictures show what a
        // player standing nearby would see rather than an abstract mug shot.
        var camGo = new GameObject("BARE_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 800f;
        var rt = new RenderTexture(560, 340, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.34f, 0.34f, 0.37f);

        var biggest = hits.OrderByDescending(r => Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z))).Take(2).ToList();
        for (int k = 0; k < biggest.Count; k++)
        {
            var b = biggest[k].bounds;
            var eye = b.center + new Vector3(0f, -1.6f, 0f);
            float reach = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * 2.4f + 4f;
            eye.z -= reach;
            eye.y = Mathf.Min(eye.y, b.center.y + b.extents.y * 0.2f);
            Shoot(dir, $"before-{k}", cam, rt, eye, b.center);
        }

        foreach (var r in hits) r.enabled = false;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        for (int k = 0; k < biggest.Count; k++)
        {
            var b = biggest[k].bounds;
            var eye = b.center + new Vector3(0f, -1.6f, 0f);
            float reach = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * 2.4f + 4f;
            eye.z -= reach;
            eye.y = Mathf.Min(eye.y, b.center.y + b.extents.y * 0.2f);
            Shoot(dir, $"after-{k}", cam, rt, eye, b.center);
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        File.WriteAllText(Path.Combine(dir, "list.txt"), report.ToString());
        Debug.Log($"BARE hid {hits.Count} untextured surfaces");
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

    static string ObjPath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
