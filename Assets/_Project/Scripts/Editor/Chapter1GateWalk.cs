using System;
using System.Text;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Sweeps the player's capsule from the north side of the gate through to the bridge,
/// with step-up handling like a CharacterController, and reports the first thing that
/// genuinely stops him (and how high off the ground it is).
/// Edit-mode, no play mode needed: Physics.CapsuleCast works outside play.
///
/// Batch: -executeMethod Chapter1GateWalk.Run
/// </summary>
public static class Chapter1GateWalk
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    [MenuItem("Chapter1/3. 试走 门洞")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var sb = new StringBuilder();
        var player = GameObject.Find("TestPlayer");
        var cc = player ? player.GetComponent<CharacterController>() : null;
        float rad = cc ? cc.radius : 0.32f;
        float hgt = cc ? cc.height : 2f;
        float step = cc ? cc.stepOffset : 0.4f;
        Vector3 ctr = cc ? cc.center : Vector3.zero;

        float half = hgt * 0.5f - rad;

        float GroundY(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out RaycastHit h, 60f, ~0, QueryTriggerInteraction.Ignore))
                return h.point.y;
            return float.NaN;
        }

        // start on the north approach, on the worn route
        float startY = GroundY(127.6f, 156.5f);
        Vector3 p = new Vector3(127.6f, startY + (hgt * 0.5f - ctr.y), 156.5f);
        Vector3 fwd = Vector3.forward * -1f;
        sb.AppendLine($"GATEWALK start={p.ToString("F2")} r={rad:F2} h={hgt:F2} step={step:F2} groundY={startY:F2}");

        bool stopped = false;
        for (int i = 0; i < 400 && p.z > 138.3f; i++)
        {
            // keep the capsule standing on the ground as the floor falls away
            float g = GroundY(p.x, p.z);
            if (!float.IsNaN(g)) p.y = g + (hgt * 0.5f - ctr.y);

            Vector3 a = p + ctr + Vector3.down * half;
            Vector3 b = p + ctr + Vector3.up * half;
            if (Physics.CapsuleCast(a, b, rad * 0.95f, fwd, out RaycastHit hit, 0.30f, ~0, QueryTriggerInteraction.Ignore))
            {
                float obstacleTop = hit.collider.bounds.max.y;
                bool stepped = false;
                // a CharacterController climbs anything within stepOffset of the floor it stands on
                for (float lift = 0.10f; lift <= step + 0.01f; lift += 0.10f)
                {
                    Vector3 q = p + Vector3.up * lift;
                    Vector3 qa = q + ctr + Vector3.down * half;
                    Vector3 qb = q + ctr + Vector3.up * half;
                    if (Physics.CapsuleCast(qa, qb, rad * 0.95f, fwd, 0.34f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float gq = GroundY(q.x + fwd.x * 0.2f, q.z + fwd.z * 0.2f);
                    if (float.IsNaN(gq) || q.y - (hgt * 0.5f - ctr.y) - gq > step + 0.05f) continue;
                    p = q + fwd * 0.22f;
                    stepped = true;
                    sb.AppendLine($"  stepped up {lift:F2} at z={p.z:F2} over '{hit.collider.name}' (top {obstacleTop:F2})");
                    break;
                }
                if (stepped) continue;

                float ground = GroundY(p.x + fwd.x * 0.4f, p.z + fwd.z * 0.4f);
                sb.AppendLine($"GATEWALK STOP at p={p.ToString("F2")} blocker='{hit.collider.name}' " +
                              $"({hit.collider.GetType().Name}) hitDist={hit.distance:F2} hitPoint={hit.point.ToString("F2")} " +
                              $"obstacleTop={obstacleTop:F2} groundAhead={(float.IsNaN(ground) ? "GAP" : ground.ToString("F2"))} " +
                              $"heightAboveGround={(float.IsNaN(ground) ? -1f : obstacleTop - ground):F2} parent='{(hit.collider.transform.parent ? hit.collider.transform.parent.name : "-")}'");
                stopped = true;
                break;
            }
            p += fwd * 0.28f;
        }

        sb.AppendLine(stopped ? "GATEWALK RESULT blocked" : $"GATEWALK RESULT clear, ended at {p.ToString("F2")}");

        // and the same run on two side lanes, in case the centre is clear but the way in is not
        foreach (float lane in new[] { 126.4f, 128.6f })
        {
            float y0 = GroundY(lane, 156.5f);
            Vector3 q = new Vector3(lane, y0 + (hgt * 0.5f - ctr.y), 156.5f);
            string first = "clear";
            for (int i = 0; i < 400 && q.z > 138.3f; i++)
            {
                float g = GroundY(q.x, q.z);
                if (!float.IsNaN(g)) q.y = g + (hgt * 0.5f - ctr.y);
                Vector3 qa = q + ctr + Vector3.down * half, qb = q + ctr + Vector3.up * half;
                if (Physics.CapsuleCast(qa, qb, rad * 0.95f, fwd, out RaycastHit h2, 0.30f, ~0, QueryTriggerInteraction.Ignore)
                    && h2.collider.bounds.max.y - GroundY(q.x + fwd.x * 0.3f, q.z + fwd.z * 0.3f) > step + 0.05f)
                { first = $"blocked by '{h2.collider.name}' ({h2.collider.GetType().Name}) at z={q.z:F2} hit={h2.point.ToString("F2")} bounds={h2.collider.bounds.min.ToString("F2")}..{h2.collider.bounds.max.ToString("F2")} colPos={h2.collider.transform.position.ToString("F2")} root='{(h2.collider.transform.parent ? h2.collider.transform.parent.name : "-")}'"; break; }
                q += fwd * 0.28f;
            }
            sb.AppendLine($"GATEWALK lane x={lane}: {first}");
        }

        Debug.Log(sb.ToString());
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "gate-walk.txt"), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
