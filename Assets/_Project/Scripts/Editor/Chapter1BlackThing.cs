using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Names the big black shape that fills the game view.
///
/// Every earlier attempt tried to recognise the shape on a rendered picture and
/// match it back to a name. This one skips the picture: it takes the live game
/// camera, projects every renderer's world bounds into viewport space, and asks
/// which objects actually cover the centre of the frame and are nearest the lens.
/// Geometry answers by itself, colliders or not.
///
/// Run: -executeMethod Chapter1BlackThing.Run
/// Writes: outputs/Chapter1/black/p0.png, p1.png (candidates hidden)
/// </summary>
[InitializeOnLoad]
public static class Chapter1BlackThing
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/black/";
    const string Key = "Chapter1BlackThing";

    static float t0;
    static int stage;
    static RenderTexture rt;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString(Key, "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1BlackThing() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString(Key, "") != "run") return;
        if (!EditorApplication.isPlaying) return;
        if (t0 == 0f) t0 = Time.realtimeSinceStartup;

        float t = Time.realtimeSinceStartup - t0;
        try
        {
            if (stage == 0 && t > 1.6f)
            {
                stage = 1;
                var cam = Camera.main;
                if (!cam) { Debug.LogError("BLACK no camera"); Finish(null); return; }

                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
                Directory.CreateDirectory(dir);
                if (rt == null) rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);

                Shoot(dir, "p0", cam);

                Vector3 eye = cam.transform.position;
                Debug.Log($"BLACK camera pos={eye:F2} forward={cam.transform.forward:F2} fov={cam.fieldOfView:F0} distToPlayer={(GameObject.Find("TestPlayer").transform.position - eye).magnitude:F2}");

                // Everything whose world bounds cover the frame centre, nearest first.
                var covering = new List<(float d, Renderer r)>();
                var nearest = new List<(float d, Renderer r)>();
                foreach (var r in Object.FindObjectsByType<Renderer>())
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var b = r.bounds;
                    float d = Vector3.Distance(eye, b.center);
                    nearest.Add((d, r));
                    if (CoversCentre(cam, b)) covering.Add((d, r));
                }
                covering.Sort((a, b) => a.d.CompareTo(b.d));
                nearest.Sort((a, b) => a.d.CompareTo(b.d));

                var sb = new StringBuilder();
                sb.AppendLine($"BLACK covering centre: {covering.Count}");
                for (int i = 0; i < Mathf.Min(15, covering.Count); i++)
                    sb.AppendLine($"  [{i}] d={covering[i].d:F2} {Describe(covering[i].r)}");
                sb.AppendLine("BLACK nearest 12 renderers:");
                for (int i = 0; i < Mathf.Min(12, nearest.Count); i++)
                    sb.AppendLine($"  [{i}] d={nearest[i].d:F2} {Describe(nearest[i].r)}");
                Debug.Log(sb.ToString());
                File.WriteAllText(Path.Combine(dir, "covering.txt"), sb.ToString());
            }
            else if (stage == 1 && t > 2.6f)
            {
                stage = 2;
                var cam = Camera.main;
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));

                int hidden = 0;
                foreach (var r in Object.FindObjectsByType<Renderer>())
                {
                    string n = NameOf(r);
                    if (n.StartsWith("dead_tree_trunk_02") || n.StartsWith("tree_stump_02"))
                    {
                        r.enabled = false;
                        hidden++;
                        Debug.Log($"BLACK hiding {n} at {r.bounds.center:F1} size={r.bounds.size:F1}");
                    }
                }
                Debug.Log($"BLACK hidden count={hidden}");
                if (cam) Shoot(dir, "p1", cam);
                Finish(null);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("BLACK failed: " + e);
            Finish(e.Message);
        }
    }

    static bool CoversCentre(Camera cam, Bounds b)
    {
        // Sample the middle band of the box rather than the corners: a long shape
        // can straddle the frame without any of its corners landing inside it.
        Vector3 c = b.center;
        Vector3 e = b.extents;
        for (int i = 0; i <= 2; i++)
            for (int j = 0; j <= 2; j++)
                for (int k = 0; k <= 2; k++)
                {
                    Vector3 p = c + new Vector3(e.x * (i - 1), e.y * (j - 1), e.z * (k - 1));
                    var v = cam.WorldToViewportPoint(p);
                    if (v.z > 0f && v.x > 0.2f && v.x < 0.8f && v.y > 0.2f && v.y < 0.8f) return true;
                }
        return false;
    }

    static string NameOf(Renderer r)
    {
        if (r is SkinnedMeshRenderer) return r.gameObject.name + " (skinned)";
        string n = r.gameObject.name;
        if (n == "default" || string.IsNullOrEmpty(n)) n = ParentName(r.transform);
        return n;
    }

    static string ParentName(Transform t)
    {
        var p = t.parent;
        int guard = 0;
        while (p != null && guard++ < 8)
        {
            if (!string.IsNullOrEmpty(p.name) && p.name != "default") return t.name + " <- " + p.name;
            p = p.parent;
        }
        return t.name;
    }

    static string Describe(Renderer r)
    {
        var b = r.bounds;
        var m = r.sharedMaterial;
        string mesh = "-";
        var mf = r.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh) mesh = mf.sharedMesh.name;
        return $"{NameOf(r)} | path={PathOf(r.transform)} | mesh={mesh} | mat={(m ? m.name : "-")} | shader={(m ? m.shader.name : "-")} | size={b.size:F1} | at={b.center:F1}";
    }

    static string PathOf(Transform t)
    {
        string s = t.name;
        int guard = 0;
        while (t.parent != null && guard++ < 6) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static void Shoot(string dir, string name, Camera cam)
    {
        var prior = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prior;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log($"BLACK wrote {name}.png");
    }

    static void Finish(string error)
    {
        SessionState.SetString(Key, "");
        if (error != null) { Debug.LogError("BLACK error: " + error); EditorApplication.Exit(1); return; }
        Debug.Log("BLACK done");
        EditorApplication.Exit(0);
    }
}
