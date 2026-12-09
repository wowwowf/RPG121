using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Two kinds of evidence for the stray props, in one batch run:
///
/// 1. Mug shots - each suspect photographed alone, three-quarter view, neutral backdrop,
///    Render Face = Both (half of these are procedural tubes whose winding faces inward
///    and photograph as empty frames otherwise).
/// 2. Context shots - the creek bank the complaints come from, rendered from four angles
///    under a bright flat light, so a board can be located against landmarks.
///
/// Also records activeInHierarchy: a prop that is already switched off cannot be what
/// the player is seeing, and that has to be in the data rather than guessed.
///
/// Never saves the scene - layer/material/light changes are all temporary.
///
/// Run: -executeMethod Chapter1PropMug.Run
/// Writes: outputs/Chapter1/mug/{####.png, ctx-*.png, index.txt}
/// </summary>
public static class Chapter1PropMug
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/mug/";
    const int Layer = 30;
    const int Size = 320;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
            .Where(r => r && r.gameObject.scene.IsValid() && r.enabled)
            .ToList();

        var picks = all.Where(r => r.gameObject.activeInHierarchy).Where(Suspect).Take(80).ToList();

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        // Bright flat ambient: at the shipped night exposure every one of these reads as a
        // black rectangle, which is the whole problem, so identification needs daylight.
        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);

        var camGo = new GameObject("MUG_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;             // a disabled camera renders nothing, even via Render()
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.22f, 0.24f, 0.26f);
        cam.cullingMask = 1 << Layer;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 900f;

        var lightGo = new GameObject("MUG_LIGHT");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = 1.6f;

        var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var index = new StringBuilder("i\tname\tmat\tsize\tat\tpath\tverts\tcover\n");
        var layers = new Dictionary<Renderer, int>();

        for (int i = 0; i < picks.Count; i++)
        {
            var r = picks[i];
            layers[r] = r.gameObject.layer;
            SetLayer(r.transform, Layer);

            var original = r.sharedMaterial;
            Material flipped = null;
            if (original)
            {
                flipped = new Material(original) { name = original.name + " (mug)" };
                if (flipped.HasProperty("_Cull")) flipped.SetFloat("_Cull", 0f);
                r.sharedMaterial = flipped;
            }

            var b = r.bounds;
            float radius = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z));
            cam.orthographicSize = Mathf.Max(0.35f, radius * 1.15f);
            Vector3 look = (r.transform.rotation * new Vector3(0.55f, 0.25f, 1f)).normalized;
            cam.transform.position = b.center + look * (radius * 4f + 2f);
            cam.transform.rotation = Quaternion.LookRotation(-look, Vector3.up);
            light.transform.rotation = Quaternion.LookRotation(-look, Vector3.up);
            light.transform.Rotate(35f, 0f, 0f, Space.Self);

            float cover = Shoot(dir, $"{i:0000}", cam, rt);

            var mesh = r.GetComponent<MeshFilter>();
            index.AppendLine($"{i:0000}\t{r.name}\t{(original ? original.name : "-")}\t"
                + $"{b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\t{b.center:F1}\t{MugPath(r)}\t"
                + $"{(mesh && mesh.sharedMesh ? mesh.sharedMesh.vertexCount : -1)}\t{cover:F2}");

            SetLayer(r.transform, layers[r]);
            if (flipped) { r.sharedMaterial = original; Object.DestroyImmediate(flipped); }
        }

        // Context: the creek bank around the alder foot, which is where the player walks
        // and where the complaints come from. Bright light, original materials.
        cam.cullingMask = ~(1 << Layer);
        cam.orthographic = false;
        cam.fieldOfView = 55f;
        light.transform.rotation = Quaternion.Euler(58f, 40f, 0f);
        Vector3[] eyes =
        {
            new Vector3(128f, 30f, 190f),
            new Vector3(112f, 26f, 165f),
            new Vector3(146f, 26f, 178f),
            new Vector3(128f, 40f, 150f),
        };
        Vector3[] aims =
        {
            new Vector3(126f, 20f, 176f),
            new Vector3(124f, 20f, 155f),
            new Vector3(120f, 20f, 172f),
            new Vector3(128f, 20f, 175f),
        };
        for (int k = 0; k < eyes.Length; k++)
        {
            cam.transform.position = eyes[k];
            cam.transform.rotation = Quaternion.LookRotation(aims[k] - eyes[k], Vector3.up);
            Shoot(dir, $"ctx-{k}", cam, rt);
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
        Debug.Log($"MUG wrote {picks.Count} mugshots + 4 context frames, {all.Count} renderers total");
        EditorApplication.Exit(0);
    }

    static float Shoot(string dir, string name, Camera cam, RenderTexture rt)
    {
        var prior = RenderTexture.active;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();
        RenderTexture.active = prior;

        // How much of the frame is not backdrop. A blank frame means the camera missed the
        // object, and that has to be visible in the data rather than assumed away.
        var px = tex.GetPixels32();
        int lit = 0;
        for (int q = 0; q < px.Length; q += 7)
            if (Mathf.Abs(px[q].r - 56) + Mathf.Abs(px[q].g - 61) + Mathf.Abs(px[q].b - 66) > 24) lit++;
        float cover = lit * 7f / px.Length;

        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return cover;
    }

    /// <summary>Wooden, thin, low-poly or generically named: the families the complaints come
    /// from. Deliberately generous - this only decides what gets photographed, not hidden.</summary>
    static bool Suspect(Renderer r)
    {
        var b = r.bounds;
        float min = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
        float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (max < 0.4f) return false;
        if (max > 60f) return false;
        if (max > 8f && min / Mathf.Max(max, 0.001f) > 0.4f) return false; // big blobs: terrain

        var m = r.sharedMaterial;
        string mat = m ? m.name : "";
        string nm = r.name;

        bool woody = mat.Contains("bark") || mat.Contains("Bark") || mat.Contains("wood")
            || mat.Contains("Alder") || mat.Contains("heartwood") || mat.Contains("willow")
            || mat.Contains("root") || mat.Contains("Root");
        bool oddName = nm.Contains("Root") || nm.Contains("root") || nm.Contains("strand")
            || nm.Contains("Buttress") || nm.Contains("Crown")
            || nm.Contains("plank") || nm.Contains("Bridge") || nm.Contains("slab")
            || nm.Contains("Default") || mat.Contains("Default")
            || nm.Contains("Waypoint");
        return woody || oddName;
    }

    static void SetLayer(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
    }

    static string MugPath(Renderer r)
    {
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 6) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
