using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Answers "what is the black thing filling the view" by shooting rays out of the
/// live game camera instead of comparing pictures.
///
/// The earlier probe ranked objects by bounding-box size, which is why it kept
/// naming 40-metre trees that merely happened to be near the lens. Here a 7x5 grid
/// of rays leaves the camera and every collider they hit is counted; whoever owns
/// most of the frame wins by occupancy, not by size. The winner is then repainted
/// magenta so the answer can also be seen, and the whole hierarchy above it is
/// logged so the exact object can be found in the scene file.
///
/// Run: -executeMethod Chapter1WhoBlocks.Run
/// Writes: outputs/Chapter1/block/before.png, marked.png, after.png
/// </summary>
[InitializeOnLoad]
public static class Chapter1WhoBlocks
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/block/";
    const string Key = "Chapter1WhoBlocks";

    static float t0;
    static int stage;
    static RenderTexture rt;
    static Material magenta;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString(Key, "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1WhoBlocks() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString(Key, "") != "run") return;
        if (!EditorApplication.isPlaying) return;
        if (t0 == 0f) t0 = Time.realtimeSinceStartup;

        float t = Time.realtimeSinceStartup - t0;
        try
        {
            if (stage == 0 && t > 1.8f)
            {
                stage = 1;
                var cam = Camera.main;
                if (!cam) { Finish("no camera"); return; }

                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
                Directory.CreateDirectory(dir);
                if (rt == null) rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);

                Shoot(dir, "before", cam);
                Debug.Log($"BLOCK cam pos={cam.transform.position:F2} fwd={cam.transform.forward:F2} player={PlayerPos():F2} dist={(PlayerPos() - cam.transform.position).magnitude:F2}");

                // Occupancy by raycast: whoever owns the most rays is what you cannot see past.
                var owner = new Dictionary<Renderer, int>();
                var dist = new Dictionary<Renderer, float>();
                int miss = 0, playerHits = 0;
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 7; x++)
                    {
                        Vector3 vp = new Vector3(0.1f + x * 0.1333f, 0.1f + y * 0.2f, 0f);
                        Ray ray = cam.ViewportPointToRay(vp);
                        if (!Physics.Raycast(ray, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)) { miss++; continue; }
                        var r = hit.collider.GetComponentInParent<Renderer>();
                        if (r == null) r = hit.collider.GetComponent<Renderer>();
                        if (r != null && IsPlayer(r.transform)) { playerHits++; continue; }
                        if (r == null) continue;
                        owner.TryGetValue(r, out int c);
                        owner[r] = c + 1;
                        dist[r] = Mathf.Min(dist.TryGetValue(r, out float d) ? d : 999f, hit.distance);
                    }

                // Bounds fallback for anything without a collider.
                foreach (var r in Object.FindObjectsByType<Renderer>())
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (IsPlayer(r.transform)) continue;
                    if (owner.ContainsKey(r)) continue;
                    if (CoversCentre(cam, r.bounds))
                    {
                        owner[r] = 0;
                        dist[r] = Vector3.Distance(cam.transform.position, r.bounds.center);
                    }
                }

                var list = new List<KeyValuePair<Renderer, int>>(owner);
                list.Sort((a, b) =>
                {
                    int c = b.Value.CompareTo(a.Value);
                    if (c != 0) return c;
                    return dist[a.Key].CompareTo(dist[b.Key]);
                });

                var sb = new StringBuilder();
                sb.AppendLine($"BLOCK rays=35 miss={miss} playerHits={playerHits} distinct={list.Count}");
                for (int i = 0; i < Mathf.Min(12, list.Count); i++)
                {
                    var r = list[i].Key;
                    sb.AppendLine($"  [{i}] rays={list[i].Value,2} d={dist[r]:F2} {Describe(r)}");
                }
                Debug.Log(sb.ToString());
                File.WriteAllText(Path.Combine(dir, "ranking.txt"), sb.ToString());

                if (list.Count > 0)
                {
                    var top = list[0].Key;
                    sb.Clear();
                    sb.AppendLine($"BLOCK top = {Describe(top)}");
                    sb.AppendLine("BLOCK hierarchy:");
                    var tr = top.transform;
                    int guard = 0;
                    while (tr != null && guard++ < 12)
                    {
                        sb.AppendLine($"   {tr.name}  active={tr.gameObject.activeSelf} tag={tr.tag} at={tr.position:F2}");
                        tr = tr.parent;
                    }
                    var root = PrefabRoot(top.gameObject);
                    sb.AppendLine($"BLOCK prefab root = {(root ? root.name : "-")}");
                    Debug.Log(sb.ToString());
                    File.AppendAllText(Path.Combine(dir, "ranking.txt"), sb.ToString());

                    if (magenta == null)
                    {
                        magenta = new Material(Shader.Find("Unlit/Color")) { name = "BLOCK_MARK" };
                        magenta.color = new Color(1f, 0f, 1f, 1f);
                    }
                    foreach (var kv in owner)
                        if (kv.Value >= 2)
                        {
                            if (kv.Key is SkinnedMeshRenderer smr) { smr.sharedMaterial = magenta; }
                            else kv.Key.sharedMaterial = magenta;
                        }
                    Shoot(dir, "marked", cam);
                }
            }
            else if (stage == 1 && t > 2.6f)
            {
                stage = 2;
                var cam = Camera.main;
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
                var board = new List<Renderer>();
                foreach (var r in Object.FindObjectsByType<Renderer>())
                    if (r.sharedMaterial != null && r.sharedMaterial.name == "BLOCK_MARK") board.Add(r);
                foreach (var r in board) r.enabled = false;
                Debug.Log($"BLOCK temporarily hidden {board.Count} renderer(s) for the after shot");
                if (cam) Shoot(dir, "after", cam);
                Finish(null);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("BLOCK failed: " + e);
            Finish(e.Message);
        }
    }

    static Vector3 PlayerPos()
    {
        var p = GameObject.Find("TestPlayer");
        return p ? p.transform.position : Vector3.zero;
    }

    static bool IsPlayer(Transform t)
    {
        for (int i = 0; i < 12 && t != null; i++, t = t.parent)
        {
            if (t.name == "TestPlayer") return true;
            if (t.GetComponent<CharacterController>() != null) return true;
        }
        return false;
    }

    static GameObject PrefabRoot(GameObject go)
    {
        var t = go.transform;
        GameObject best = null;
        int guard = 0;
        while (t != null && guard++ < 12)
        {
            var pf = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            if (pf) best = pf;
            t = t.parent;
        }
        return best;
    }

    static bool CoversCentre(Camera cam, Bounds b)
    {
        Vector3 c = b.center, e = b.extents;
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

    static string Describe(Renderer r)
    {
        var m = r.sharedMaterial;
        var mf = r.GetComponent<MeshFilter>();
        string mesh = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer s && s.sharedMesh ? s.sharedMesh.name : "-");
        return $"{r.gameObject.name} | path={PathOf(r.transform)} | mesh={mesh} | mat={(m ? m.name : "-")} | shader={(m ? m.shader.name : "-")} | size={r.bounds.size:F1} | at={r.bounds.center:F1}";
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
        Debug.Log($"BLOCK wrote {name}.png");
    }

    static void Finish(string error)
    {
        SessionState.SetString(Key, "");
        if (error != null) { Debug.LogError("BLOCK error: " + error); EditorApplication.Exit(1); return; }
        Debug.Log("BLOCK done");
        EditorApplication.Exit(0);
    }
}
