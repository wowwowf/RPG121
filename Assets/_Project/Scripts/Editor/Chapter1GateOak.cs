using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The north gate's east half has an oak growing through the passage: measured, a lane
/// at x=128.6 is stopped by "AncientForest_Oak" at z=152.86 while the centre is clear.
/// This reports that tree (Report) and, on the user's word, moves it clear of the gate
/// (Move) - trunk, crown and the leaf cards that belong to it, all by the same offset.
///
/// Batch: -executeMethod Chapter1GateOak.Report   /   Chapter1GateOak.Move
/// </summary>
public static class Chapter1GateOak
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    // the volume the player has to get through
    static readonly Bounds Passage = new Bounds(new Vector3(127.8f, 21.0f, 151.5f), new Vector3(7.0f, 8.0f, 14.0f));

    static void Open()
    {
        var s = EditorSceneManager.GetActiveScene();
        if (s.path != ScenePath) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static List<GameObject> Oaks()
    {
        var outList = new List<GameObject>();
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (!c || !c.enabled || !c.gameObject.scene.IsValid()) continue;
            if (c.gameObject.name.IndexOf("Oak", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (!Passage.Intersects(c.bounds)) continue;
            if (!outList.Contains(c.gameObject)) outList.Add(c.gameObject);
        }
        return outList;
    }

    [MenuItem("Chapter1/4. 报告 门洞里的树")]
    public static void Report()
    {
        Open();
        var sb = new StringBuilder("OAKREPORT\n");
        foreach (var t in Oaks())
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.transform.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var col = t.GetComponentInChildren<Collider>(true);
            sb.AppendLine($"  '{t.name}' pos={t.transform.position.ToString("F2")} bounds={b.min.ToString("F2")}..{b.max.ToString("F2")} " +
                          $"renderers={rs.Length} collider={(col ? col.GetType().Name : "none")} " +
                          $"prefab={PrefabUtility.IsPartOfPrefabInstance(t)} parent='{PName(t.transform)}'");
        }
        var cards = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)
            .Where(m => m && m.sharedMesh && m.name == "TOK_Foliage" && m.gameObject.scene.IsValid() &&
                        m.GetComponent<Renderer>() && Passage.Intersects(m.GetComponent<Renderer>().bounds))
            .Select(m => m.GetComponent<Renderer>()).ToList();
        // who owns the spot that stopped the x=128.6 lane
        var probe = new Vector3(128.6f, 21.2f, 152.86f);
        sb.AppendLine($"  colliders covering {probe}:");
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (!c || !c.enabled || !c.gameObject.scene.IsValid()) continue;
            if (!c.bounds.Contains(probe)) continue;
            sb.AppendLine($"    '{c.gameObject.name}' ({c.GetType().Name}) bounds={c.bounds.min.ToString("F2")}..{c.bounds.max.ToString("F2")} " +
                          $"owner='{c.transform.name}' root='{PName(c.transform)}'");
        }
        sb.AppendLine($"  leaf cards in the passage: {cards.Count}");
        foreach (var c in cards)
            sb.AppendLine($"    card bounds={c.bounds.min.ToString("F2")}..{c.bounds.max.ToString("F2")} parent='{PName(c.transform)}'");
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/oak-report.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    [MenuItem("Chapter1/5. 移开 门洞里的树")]
    public static void Move()
    {
        Open();
        var sb = new StringBuilder("OAKMOVE\n");
        var delta = new Vector3(3.4f, 0f, 0f);            // east, out through the gate wall

        foreach (var t in Oaks())
        {
            var before = t.transform.position;
            var rsOld = t.GetComponentsInChildren<Renderer>(true);
            var crown = rsOld.Length > 0 ? rsOld[0].bounds : new Bounds(before, Vector3.one);
            foreach (var r in rsOld) crown.Encapsulate(r.bounds);

            // lift/lower to the new ground so the trunk is not buried or floating
            t.transform.position = before + delta;
            var terrain = Terrain.activeTerrain;
            float g = terrain.SampleHeight(t.transform.position) + terrain.transform.position.y;
            if (Physics.Raycast(new Vector3(t.transform.position.x, g + 12f, t.transform.position.z),
                                Vector3.down, out RaycastHit h, 30f, ~0, QueryTriggerInteraction.Ignore))
                t.transform.position = new Vector3(t.transform.position.x, h.point.y + (before.y - GroundAt(before)), t.transform.position.z);
            sb.AppendLine($"  moved '{t.name}' {before.ToString("F2")} -> {t.transform.position.ToString("F2")}");

            // its leaf cards are separate objects: take the ones that share its crown
            var expanded = crown; expanded.Expand(1.0f);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (!mf || !mf.sharedMesh || mf.name != "TOK_Foliage" || !mf.gameObject.scene.IsValid()) continue;
                var r = mf.GetComponent<Renderer>();
                if (!r) continue;
                var c = r.bounds.center;
                if (!expanded.Contains(c)) continue;
                mf.transform.position += delta;
                sb.AppendLine($"    card '{PName(mf.transform)}' centre {c.ToString("F2")} -> {mf.transform.position.ToString("F2")}");
            }
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        sb.AppendLine("OAKMOVE saved");
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/oak-move.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }


    [MenuItem("Chapter1/4b. 查 东侧车道被谁挡")]
    public static void Probe()
    {
        Open();
        var sb = new StringBuilder("OAKPROBE\n");
        float rad = 0.32f, hgt = 2f, half = hgt * 0.5f - rad;
        foreach (float lane in new[] { 128.0f, 128.6f, 129.2f })
        {
            sb.AppendLine($"lane x={lane}");
            for (float z = 155.5f; z >= 149.0f; z -= 0.5f)
            {
                float top = 40f;
                if (!Physics.Raycast(new Vector3(lane, top, z), Vector3.down, out RaycastHit g, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 p = new Vector3(lane, g.point.y + hgt * 0.5f, z);
                Vector3 a = p + Vector3.down * half, b = p + Vector3.up * half;
                if (Physics.CapsuleCast(a, b, rad * 0.95f, Vector3.forward * -1f, out RaycastHit hit, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                    sb.AppendLine($"  z={z:F1} ground={g.point.y:F2} groundOn='{g.collider.name}' -> hit '{hit.collider.name}' " +
                                  $"({hit.collider.GetType().Name}) at {hit.point.ToString("F2")} bounds={hit.collider.bounds.min.ToString("F2")}..{hit.collider.bounds.max.ToString("F2")} " +
                                  $"root='{PName(hit.collider.transform)}'");
            }
        }
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/oak-probe.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static string PName(Transform t) => t && t.parent ? t.parent.name : "-";

    static float GroundAt(Vector3 p, float from = 0f)
    {
        if (Physics.Raycast(new Vector3(p.x, p.y + 12f, p.z), Vector3.down, out RaycastHit h, 30f, ~0, QueryTriggerInteraction.Ignore))
            return h.point.y;
        var t = Terrain.activeTerrain;
        return t.SampleHeight(p) + t.transform.position.y;
    }
}
