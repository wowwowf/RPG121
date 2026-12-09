using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Clears the north gate passage.
///
/// Measured cause (Chapter1GateAudit): the centre of the passage is blocked twice over -
///   1. "Chapter1 RootFlare" - a 4.5 m root lump I put at the alder's foot, 1.3 m proud of
///      the ground at z~150, sitting across the route. It is also the black mass seen from
///      the path. Hidden here, not deleted: the mesh and its transform stay, only the
///      renderer and the collider go off.
///   2. "Root apron beneath the alder" - a scanned root sheet whose MeshCollider stands ~1 m
///      above the floor across the same spot. The floor you stand on is the Terrain, so the
///      apron keeps its look and loses only its collider.
///
/// Then it re-runs the capsule sweep over the passage and renders two frames so the result
/// can be compared with the screenshots.
///
/// Menu: Chapter1 / 2. 清空 门洞通行     Batch: -executeMethod Chapter1GateClear.Run
/// </summary>
public static class Chapter1GateClear
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/gate";
    const int RW = 1280, RH = 720;

    [MenuItem("Chapter1/2. 清空 门洞通行")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var sb = new StringBuilder();
        sb.AppendLine($"GATECLEAR scene={scene.path}");

        // ---- 1. the root lump I added at the alder's foot --------------------
        var flare = GameObject.Find("Chapter1 RootFlare");
        if (flare)
        {
            foreach (var r in flare.GetComponentsInChildren<Renderer>(true))
            {
                sb.AppendLine($"  flare renderer '{r.name}' bounds={r.bounds.min}..{r.bounds.max} was={r.enabled}");
                r.enabled = false;
            }
            foreach (var c in flare.GetComponentsInChildren<Collider>(true))
            {
                sb.AppendLine($"  flare collider '{c.name}' ({c.GetType().Name}) was={c.enabled}");
                c.enabled = false;
            }
        }
        else sb.AppendLine("  flare MISSING");

        // ---- 2. the scanned root apron's collider ---------------------------
        var apron = GameObject.Find("Root apron beneath the alder");
        if (apron)
        {
            foreach (var c in apron.GetComponentsInChildren<Collider>(true))
            {
                sb.AppendLine($"  apron collider '{c.name}' ({c.GetType().Name}) was={c.enabled}");
                c.enabled = false;
            }
            var rs = apron.GetComponentsInChildren<Renderer>(true);
            sb.AppendLine($"  apron renderers kept on: {rs.Length} (look unchanged)");
        }
        else sb.AppendLine("  apron MISSING");

        Physics.SyncTransforms();

        // ---- 3. is the passage walkable now? --------------------------------
        var player = GameObject.Find("TestPlayer");
        var cc = player ? player.GetComponent<CharacterController>() : null;
        float rad = cc ? cc.radius : 0.32f, hgt = cc ? cc.height : 2f;
        Vector3 ctr = cc ? cc.center : Vector3.zero;

        var probeGo = new GameObject("__clearProbe") { hideFlags = HideFlags.HideAndDontSave };
        var probe = probeGo.AddComponent<CapsuleCollider>();
        probe.radius = rad; probe.height = hgt; probe.center = ctr;

        var terrain = Terrain.activeTerrain;
        float worst = 0f; string worstWho = "-";
        var who = new System.Collections.Generic.Dictionary<string, int>();
        for (float x = 125.0f; x <= 130.0f; x += 0.5f)
        {
            for (float z = 153.0f; z >= 145.0f; z -= 0.5f)
            {
                float top = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y + 8f;
                if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit h, 30f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                Vector3 origin = h.point + Vector3.up * (hgt * 0.5f - ctr.y + 0.06f);
                probeGo.transform.position = origin;
                probeGo.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                Vector3 wc = origin + ctr;
                var hits = Physics.OverlapCapsule(wc + Vector3.down * (hgt * 0.5f - rad),
                                                  wc + Vector3.up * (hgt * 0.5f - rad),
                                                  rad * 0.98f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var other in hits)
                {
                    if (!other || !other.enabled || other == probe) continue;
                    if (!Physics.ComputePenetration(probe, origin, Quaternion.identity, other,
                            other.transform.position, other.transform.rotation, out _, out float dist)) continue;
                    if (dist < 0.03f) continue;
                    who.TryGetValue(other.name, out int n); who[other.name] = n + 1;
                    if (dist > worst) { worst = dist; worstWho = $"{other.name} @ ({x:F1},{z:F1})"; }
                }
            }
        }
        UnityEngine.Object.DestroyImmediate(probeGo);
        sb.AppendLine($"GATECLEAR worst penetration left={worst:F3} at {worstWho}");
        sb.AppendLine("GATECLEAR remaining: " + string.Join(", ", who.Select(k => $"{k.Key}x{k.Value}")));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("GATECLEAR saved");

        // ---- 4. two frames to compare with the screenshots -------------------
        Vector3 g1 = Ground(127.6f, 156.5f);
        Snap("gate-passage-after", new Vector3(127.6f, g1.y + 2.55f, 156.5f), new Vector3(127.6f, g1.y + 1.2f, 145f));
        Vector3 g2 = Ground(126.0f, 153.5f);
        Snap("alder-foot-after", new Vector3(126.0f, g2.y + 2.35f, 153.5f), new Vector3(128.2f, g2.y + 0.6f, 149.6f));
        sb.AppendLine("GATECLEAR shots written");

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "gate-clear.txt"), sb.ToString());
        Debug.Log(sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static Vector3 Ground(float x, float z)
    {
        var t = Terrain.activeTerrain;
        float top = (t ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f) + 10f;
        if (Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit h, 40f, ~0, QueryTriggerInteraction.Ignore))
            return h.point;
        return new Vector3(x, top - 10f, z);
    }

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var cam = Camera.main;
        if (!cam) { Debug.Log("GATECLEAR no camera"); return; }
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos);
        cam.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, label + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
