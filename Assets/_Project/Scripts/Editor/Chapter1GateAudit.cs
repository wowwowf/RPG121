using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Read-only. Walks the north gate's passage with the player's own capsule and
/// reports, metre by metre: where the floor steps, where the capsule is already
/// inside something (which is what makes a CharacterController refuse to move),
/// and which renderers hang down into head height over walkable ground.
/// Nothing is modified. Writes work/reports/gate-audit.txt and logs the same text.
///
/// Menu: Chapter1 / 1. 测量 门洞通行
/// Batch: -executeMethod Chapter1GateAudit.Run
/// </summary>
public static class Chapter1GateAudit
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    // the passage between the gate's two faces, and on out onto the bridge deck
    const float X0 = 123.0f, X1 = 132.0f;
    const float Z0 = 158.0f, Z1 = 135.0f;
    const float STEP = 0.5f;

    [MenuItem("Chapter1/1. 测量 门洞通行")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var sb = new StringBuilder();
        sb.AppendLine($"GATEAUDIT play={EditorApplication.isPlaying} scene={scene.path}");

        // ---- the capsule the game actually uses -----------------------------
        var player = GameObject.Find("TestPlayer");
        if (!player)
        {
            var mv = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .FirstOrDefault(m => m && m.GetType().Name == "PlayerMove");
            if (mv) player = mv.gameObject;
        }
        var cc = player ? player.GetComponent<CharacterController>() : null;
        float rad = cc ? cc.radius : 0.3f;
        float hgt = cc ? cc.height : 1.8f;
        Vector3 ctr = cc ? cc.center : new Vector3(0f, 0.9f, 0f);
        float stepOffset = cc ? cc.stepOffset : 0.3f;
        sb.AppendLine($"GATEAUDIT capsule radius={rad:F3} height={hgt:F3} center={ctr} step={stepOffset:F2} " +
                      $"player={(player ? player.transform.position.ToString() : "none")}");

        var probeGo = new GameObject("__gateProbe");
        var probe = probeGo.AddComponent<CapsuleCollider>();
        probe.radius = rad; probe.height = hgt; probe.center = ctr;
        probeGo.hideFlags = HideFlags.HideAndDontSave;

        var terrain = Terrain.activeTerrain;
        float Ground(float x, float z, out string what)
        {
            what = "-";
            float top = (terrain ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f) + 8f;
            if (Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit h, 30f, ~0, QueryTriggerInteraction.Ignore))
            {
                what = h.collider.name;
                return h.point.y;
            }
            return float.NaN;
        }

        // ---- 1. floor profile ------------------------------------------------
        float[] lanes = { 124.5f, 126.0f, 126.9f, 127.6f, 129.0f, 130.5f };
        sb.AppendLine("GATEAUDIT -- floor profile (only jumps > 0.25 m, gaps, and the centre lane are listed)");
        foreach (float lane in lanes)
        {
            float prev = float.NaN; string prevName = "-";
            for (float z = Z0; z >= Z1; z -= STEP)
            {
                float y = Ground(lane, z, out string nm);
                bool jump = !float.IsNaN(y) && !float.IsNaN(prev) && Mathf.Abs(y - prev) > 0.25f;
                bool gap = float.IsNaN(y);
                if (jump || gap || Mathf.Abs(lane - 127.6f) < 0.01f)
                    sb.AppendLine($"  x={lane:F1} z={z:F2} y={(float.IsNaN(y) ? "GAP" : y.ToString("F2"))} " +
                                  $"on='{nm}'" + (jump ? $" JUMP from {prev:F2} ('{prevName}') d={y - prev:F2}" : "") +
                                  (gap ? " NO GROUND" : ""));
                prev = y; prevName = nm;
            }
        }

        // ---- 2. is the capsule already inside something? ---------------------
        sb.AppendLine("GATEAUDIT -- capsule penetration (spots where a CharacterController gets wedged)");
        var byName = new Dictionary<string, int>();
        for (float x = X0; x <= X1; x += 1.0f)
        {
            for (float z = Z0; z >= Z1; z -= STEP)
            {
                float y = Ground(x, z, out _);
                if (float.IsNaN(y)) continue;
                // the player's origin sits at the capsule's centre, so stand the capsule on the ground
                Vector3 feet = new Vector3(x, y + (hgt * 0.5f - ctr.y) + 0.06f, z);
                probeGo.transform.position = feet;
                probeGo.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                Vector3 wc = feet + ctr;
                Vector3 a = wc + Vector3.down * (hgt * 0.5f - rad);
                Vector3 b = wc + Vector3.up * (hgt * 0.5f - rad);
                var hits = Physics.OverlapCapsule(a, b, rad * 0.98f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var other in hits)
                {
                    if (!other || !other.enabled) continue;
                    if (other == probe) continue;
                    if (Physics.ComputePenetration(probe, feet, Quaternion.identity,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 pdir, out float dist))
                    {
                        if (dist < 0.02f) continue;
                        byName.TryGetValue(other.name, out int n);
                        byName[other.name] = n + 1;
                        if (n > 2) continue;                       // first few per object are enough
                        sb.AppendLine($"  x={x:F1} z={z:F2} ground={y:F2} depth={dist:F3} dir={pdir} " +
                                      $"'{other.name}' ({other.GetType().Name}) bounds={other.bounds.min}..{other.bounds.max} " +
                                      $"parent='{(other.transform.parent ? other.transform.parent.name : "-")}'");
                    }
                }
            }
        }
        sb.AppendLine("GATEAUDIT -- most frequent penetrators: " +
                      string.Join(", ", byName.OrderByDescending(k => k.Value).Take(8)
                                          .Select(k => $"{k.Key}x{k.Value}")));

        // ---- 3. what hangs into head height over the passage -----------------
        sb.AppendLine("GATEAUDIT -- renderers reaching into the passage at body height");
        var rows = new List<string>();
        for (float z = Z0; z >= Z1; z -= STEP * 2f)
        {
            for (float x = X0; x <= X1; x += 1.5f)
            {
                float y = Ground(x, z, out _);
                if (float.IsNaN(y)) continue;
                var band = new Bounds(new Vector3(x, y + 1.3f, z), new Vector3(1.6f, 2.2f, 1.6f));
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                {
                    if (!r.enabled || !r.gameObject.scene.IsValid()) continue;
                    if (r is ParticleSystemRenderer) continue;
                    if (r.transform.IsChildOf(probeGo.transform)) continue;
                    if (!band.Intersects(r.bounds)) continue;
                    var mat = r.sharedMaterial;
                    rows.Add($"{r.transform.name} | root='{Root(r.transform)}' | mat='{(mat ? mat.name : "-")}' | " +
                             $"bounds={F(r.bounds.min)}..{F(r.bounds.max)} | " +
                             $"col={(r.GetComponent<Collider>() ? "y" : "n")} | d={Vector3.Distance(r.bounds.center, new Vector3(x, y + 1.3f, z)):F2}");
                }
            }
        }
        foreach (var line in rows.Distinct().Take(70)) sb.AppendLine("  " + line);
        sb.AppendLine($"GATEAUDIT -- {rows.Distinct().Count()} distinct renderers in the band");

        // ---- 4. where the player is standing right now ----------------------
        if (player)
        {
            Vector3 p = player.transform.position;
            sb.AppendLine($"GATEAUDIT -- player now {p} (x in passage={p.x >= X0 && p.x <= X1}, z in passage={p.z >= Z1 && p.z <= Z0})");
            probeGo.transform.position = p;
            Physics.SyncTransforms();
            Vector3 wc = p + ctr;
            var hits = Physics.OverlapCapsule(wc + Vector3.down * (hgt * 0.5f - rad), wc + Vector3.up * (hgt * 0.5f - rad),
                                              rad * 0.98f, ~0, QueryTriggerInteraction.Ignore);
            sb.AppendLine($"GATEAUDIT -- player overlaps {hits.Length}: " +
                          string.Join(", ", hits.Where(o => o && o.enabled).Select(o => o.name)));
            foreach (var other in hits)
            {
                if (!other || !other.enabled) continue;
                if (Physics.ComputePenetration(probe, p, Quaternion.identity, other, other.transform.position,
                        other.transform.rotation, out Vector3 d, out float dist))
                    sb.AppendLine($"  PLAYER-IN '{other.name}' depth={dist:F3} dir={d} " +
                                  $"bounds={other.bounds.min}..{other.bounds.max}");
            }
        }

        UnityEngine.Object.DestroyImmediate(probeGo);
        sb.AppendLine("GATEAUDIT done");

        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports"));
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "gate-audit.txt"), sb.ToString());
        Debug.Log(sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static string Root(Transform t)
    {
        while (t.parent) t = t.parent;
        return t.name;
    }

    static string F(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
}
