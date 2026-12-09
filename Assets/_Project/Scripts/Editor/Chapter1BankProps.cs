using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Every flat, sizeable thing near head height on the creek bank, each photographed in
/// place - the object's own bounds set the camera, so nothing depends on my guessing a
/// viewpoint.
///
/// The root plates turned out to sit at y 19.6-21.7 under a bank that is higher than that,
/// i.e. buried - which is why hiding them changed nothing. So the filter here starts from
/// the height a standing player actually looks through and works outward in size.
///
/// Read-only. Run: -executeMethod Chapter1BankProps.Run
/// Writes: outputs/Chapter1/bank/{0000.png..., index.txt}
/// </summary>
public static class Chapter1BankProps
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/bank/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var picks = new List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r || !r.enabled || !r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy) continue;
            var b = r.bounds;
            if (b.center.x < 108f || b.center.x > 152f) continue;
            if (b.center.z < 158f || b.center.z > 210f) continue;
            if (b.max.y < 21.0f || b.min.y > 26.0f) continue;
            float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float min = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
            if (max < 1.0f) continue;
            if (min > max * 0.45f) continue;   // keep only the slab-like ones
            picks.Add(r);
        }
        picks = picks.OrderByDescending(r => Mathf.Max(r.bounds.size.x, Mathf.Max(r.bounds.size.y, r.bounds.size.z)))
                     .Take(24).ToList();

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.38f, 0.38f, 0.41f);

        var camGo = new GameObject("BANK_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 50f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 800f;
        var rt = new RenderTexture(360, 240, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        // A directional light from the camera side, bright enough that the surface reads.
        var lightGo = new GameObject("BANK_LIGHT");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.color = Color.white;

        var index = new StringBuilder("i\tname\tmat\tsize\tat\tpath\n");
        for (int i = 0; i < picks.Count; i++)
        {
            var r = picks[i];
            var b = r.bounds;
            float reach = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));

            // Look at the object from the direction the bank faces, slightly above it.
            Vector3 look = new Vector3(0.25f, 0.35f, 1f).normalized;
            Vector3 eye = b.center + look * (reach * 1.9f + 2.5f);
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation(b.center - eye, Vector3.up);
            light.transform.rotation = Quaternion.LookRotation(-(b.center - eye), Vector3.up);

            Shoot(dir, $"{i:0000}", cam, rt);
            index.AppendLine($"{i:0000}\t{r.name}\t{(r.sharedMaterial ? r.sharedMaterial.name : "-")}\t"
                + $"{b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\t{b.center:F1}\t{ObjPath(r)}");
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
        Debug.Log($"BANK shot {picks.Count} slab-like props near head height");
        EditorApplication.Exit(0);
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

    static string ObjPath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
