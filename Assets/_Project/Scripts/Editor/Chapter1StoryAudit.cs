using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Read-only audit: does what is actually standing in the chapter-1 map match the
/// written main line? Nothing is modified. Every number printed here is measured.
///
/// Run: -executeMethod Chapter1StoryAudit.Run
/// </summary>
public static class Chapter1StoryAudit
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);

        var hut = all.FirstOrDefault(t => t.name == "Chapter 1 - ruin rebuild");
        if (!hut) { Debug.LogError("AUDIT no hut root"); return; }

        var rs = hut.GetComponentsInChildren<Renderer>(false);
        Bounds hb = rs.Length > 0 ? rs[0].bounds : new Bounds(hut.position, Vector3.one);
        foreach (var r in rs) hb.Encapsulate(r.bounds);

        Vector3 room = hut.TransformPoint(new Vector3(0f, 1.55f, 0f));
        Debug.Log($"AUDIT hut pos={hut.position} euler={hut.eulerAngles} size={hb.size} " +
                  $"min={hb.min} max={hb.max} roomCentre={room}");

        // ---- landmarks and distances -----------------------------------------
        string[] keys = { "gothic_statue", "large_castle_door", "Remains of the letter house", "Bridge",
                          "Northern watch", "Roofless watch", "astronomer", "Limestone memorial",
                          "northern gallery", "gallery pier", "Watch gate masonry", "Carved grey limestone",
                          "RuinsWaypoint", "PlayerSpawn", "Langtern", "Lantern", "North gate" };
        foreach (var t in all)
        {
            if (!keys.Any(k => t.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
            var r = t.GetComponent<Renderer>();
            var c = t.GetComponent<Collider>();
            var l = t.GetComponentInChildren<Light>(true);
            Debug.Log($"AUDIT LM {t.name} | world={t.position} d={Vector3.Distance(t.position, room):F1} " +
                      $"active={t.gameObject.activeInHierarchy} " +
                      $"rend={(r ? (r.enabled ? "on" : "off") : "-")} col={(c ? (c.enabled ? "on" : "off") : "-")} " +
                      $"light={(l ? l.type + "/" + l.intensity.ToString("F2") : "-")}");
        }

        // ---- anything solid or drawn within 6 m of the room centre -----------
        foreach (var t in all)
        {
            var r = t.GetComponent<Renderer>();
            if (!r) continue;
            if (t.IsChildOf(hut)) continue;
            float d = Vector3.Distance(t.position, room);
            if (d > 6f) continue;
            Debug.Log($"AUDIT NEAR6 {t.name} d={d:F2} rend={(r.enabled ? "on" : "off")} min={r.bounds.min} max={r.bounds.max}");
        }

        // ---- wall openings: 72 rays out from chest height ---------------------
        var log = new List<string>();
        for (int i = 0; i < 72; i++)
        {
            float a = i * 5f;
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * hut.forward;
            if (Physics.Raycast(room, dir, out RaycastHit hit, 9f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(hut)) continue;     // our own walls
                log.Add($"{a:F0}:{hit.collider.name}@{hit.distance:F1}");
            }
            else log.Add($"{a:F0}:OPEN");
        }
        Debug.Log("AUDIT WALLS " + string.Join(" | ", log));

        // ---- the story light -------------------------------------------------
        var lampT = all.FirstOrDefault(t => t.name.IndexOf("roof crack", StringComparison.OrdinalIgnoreCase) >= 0);
        var tableT = all.FirstOrDefault(t => t.name.IndexOf("stone table", StringComparison.OrdinalIgnoreCase) >= 0);
        if (lampT)
        {
            var l = lampT.GetComponent<Light>() ?? lampT.GetComponentInChildren<Light>(true);
            float tableY = tableT ? (tableT.GetComponent<Renderer>() ? tableT.GetComponent<Renderer>().bounds.max.y : 0.93f) : 0.93f;
            float drop = l ? l.transform.position.y - tableY : 0f;
            float dia = l ? 2f * Mathf.Tan(l.spotAngle * 0.5f * Mathf.Deg2Rad) * Mathf.Abs(drop) : 0f;
            Debug.Log($"AUDIT LIGHT {lampT.name} world={lampT.position} local={hut.InverseTransformPoint(lampT.position)} " +
                      $"type={(l ? l.type.ToString() : "-")} int={(l ? l.intensity.ToString("F2") : "-")} " +
                      $"range={(l ? l.range.ToString("F1") : "-")} spot={(l ? l.spotAngle.ToString("F1") : "-")} " +
                      $"col={(l ? l.color.ToString() : "-")} cookie={(l && l.cookie ? l.cookie.name : "none")} " +
                      $"dropToTable={drop:F2} coneDiameterAtTable={dia:F2}");
            if (tableT)
            {
                var tr = tableT.GetComponent<Renderer>();
                Debug.Log($"AUDIT TABLE {tableT.name} world={tableT.position} size={(tr ? tr.bounds.size.ToString() : "-")} " +
                          $"top={(tr ? tr.bounds.max.y.ToString("F2") : "-")} " +
                          $"mat={(tr && tr.sharedMaterial ? tr.sharedMaterial.name : "-")}");
            }
        }

        var shaft = all.FirstOrDefault(t => t.name.IndexOf("last finger", StringComparison.OrdinalIgnoreCase) >= 0);
        if (shaft)
        {
            var r = shaft.GetComponent<Renderer>();
            Debug.Log($"AUDIT SHAFT {shaft.name} world={shaft.position} size={(r ? r.bounds.size.ToString() : "-")} " +
                      $"min={(r ? r.bounds.min.ToString() : "-")} max={(r ? r.bounds.max.ToString() : "-")} " +
                      $"mat={(r && r.sharedMaterial ? r.sharedMaterial.name : "-")} rend={(r ? r.enabled : false)}");
        }

        // ---- anything that could be a pot / basin / flower --------------------
        string[] propKeys = { "pot", "basin", "bowl", "jar", "vase", "cup", "dish", "plate",
                              "sunflower", "seedling", "flowerpot", "planter" };
        foreach (var t in all)
        {
            if (!propKeys.Any(k => t.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
            var r = t.GetComponent<Renderer>();
            Debug.Log($"AUDIT PROP {t.name} world={t.position} d={Vector3.Distance(t.position, room):F1} " +
                      $"rend={(r ? (r ? "y" : "n") : "-")}");
        }

        // ---- bridge: where is it, and what light is on it ---------------------
        var bridge = all.FirstOrDefault(t => t.name == "Bridge");
        if (bridge)
        {
            var br = bridge.GetComponentsInChildren<Renderer>(false);
            Bounds bb = br.Length > 0 ? br[0].bounds : new Bounds(bridge.position, Vector3.one);
            foreach (var r in br) bb.Encapsulate(r.bounds);
            Debug.Log($"AUDIT BRIDGE pos={bridge.position} size={bb.size} min={bb.min} max={bb.max} " +
                      $"hutDelta={hut.position - bridge.position} dist={Vector3.Distance(hut.position, bridge.position):F1}");

            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                float d = Vector3.Distance(l.transform.position, bb.center);
                if (d > 22f) continue;
                Debug.Log($"AUDIT BLIGHT {l.name} d={d:F1} type={l.type} int={l.intensity:F2} " +
                          $"col={l.color} warm={l.color.r - l.color.b:F2} range={l.range:F1} " +
                          $"pos={l.transform.position} active={l.gameObject.activeInHierarchy} rend={l.enabled}");
            }
        }

        // ---- player ----------------------------------------------------------
        var pm = all.FirstOrDefault(t => t.name == "PlayerSpawn");
        if (pm) Debug.Log($"AUDIT SPAWN {pm.name} world={pm.position} dToHut={Vector3.Distance(pm.position, hut.position):F1}");
        var cam = Camera.main;
        if (cam) Debug.Log($"AUDIT CAM {cam.name} world={cam.transform.position}");

        Debug.Log("AUDIT done");
    }
}
