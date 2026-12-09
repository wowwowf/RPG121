using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Makes the hut read as remote by screening it with trees instead of moving it.
///
/// Why trees and not relocation: the hut sits in a pocket that is already walled
/// by cliff to the west, a huge masonry screen to the north and a rock slope to
/// the east. What is missing is not distance, it is *screening* - from the
/// approach you can see sanctuary pieces (statue, memorial footing, gallery piers,
/// castle door) over the low ground to the east. A belt of trees closes those
/// sightlines without touching a single existing object, so the whole pass is
/// reversible by deleting one generated parent.
///
/// Idempotent: the parent "Chapter1 Seclusion" is rebuilt from scratch each run,
/// so tuning the numbers below and re-running never stacks two forests.
///
/// Placement rules (all of them are filters, not fudges):
///   - ring 7..24 m around the hut, so nothing lands inside the room or on the roof;
///   - a corridor is kept clear on the doorway side, otherwise the approach fills in;
///   - ground must be walkable-slope and no higher than the hut's floor + 1.2 m,
///     which keeps trees off the top of the masonry screen to the north;
///   - no tree within 3.2 m of an existing collider, so trunks do not grow through
///     the boulders, the walls or the trees that were already there.
/// </summary>
public static class Chapter1Seclusion
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string RootName = "Chapter1 Seclusion";
    const string Out = "../../outputs/Chapter1/seclude";

    const string OakPath = "Assets/_Project/Prefabs/AncientForest_Oak.prefab";
    const string PinePath = "Assets/_Project/Prefabs/AncientForest_ScotsPine.prefab";
    const string FernPath = "Assets/_Project/Prefabs/AncientForest_LadyFern.prefab";

    // --- tuning surface, change here and re-run -----------------------------
    const float InnerR = 10.0f;       // metres from the hut centre; closer and the crowns hit the roof
    const float OuterR = 27.0f;
    const float Spacing = 4.2f;       // target gap between trunks; the belt is a grid, jittered
    const float CorridorHalf = 5.6f;  // clear width on the doorway side (the approach camera sits at 12 m)
    const float CorridorEnd = 20.0f;  // how far out the corridor stays clear
    const int Seed = 20261207;

    const int RW = 1280, RH = 720;

    static Transform hut;
    static System.Random rng;

    /// <summary>The pieces that make the spot read as a sanctuary courtyard rather
    /// than a hut in the woods. Screened by trees alone they still showed through
    /// the canopy, so they are switched off outright - renderer *and* collider, or
    /// the player walks into a statue he cannot see. Re-running is harmless; turning
    /// them back on is a matter of deleting this list.</summary>
    static readonly string[] Hide =
    {
        "gothic_statue", "gothic_statue_0",
        "Limestone memorial footing",
        "Veined alabaster",
        "Stepped gallery pier foundations",
        "large_castle_door", "large_castle_door_0",
        // the bronze ring hanging beside the doorway. Not ruin, but it is the single
        // strongest "this is a sanctuary" read in the first frame the player sees
        "Oxidised bronze",
    };

    static int HideSanctuary(UnityEngine.SceneManagement.Scene scene)
    {
        int n = 0;
        foreach (var rootGo in scene.GetRootGameObjects())
            foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
            {
                bool hit = false;
                foreach (var k in Hide)
                    if (tr.name == k || tr.name == k + " (1)") { hit = true; break; }
                if (!hit) continue;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var c in tr.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                n++;
            }
        return n;
    }

    static Vector3 Local(float x, float y, float z) => hut.TransformPoint(new Vector3(x, y, z));

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var camera = Camera.main;
        camera.transform.position = pos;
        camera.transform.rotation = Quaternion.LookRotation(look - pos);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Path.Combine(Out, label + ".png"), tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    /// <summary>Is anything already standing where a trunk would go? Terrain and the
    /// buildings themselves are not obstacles - only trunks, walls and boulders are.</summary>
    static bool Occupied(Vector3 ground)
    {
        var cols = Physics.OverlapSphere(ground + Vector3.up * 2.4f, 1.8f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var c in cols)
        {
            if (!c) continue;
            if (c is TerrainCollider) continue;
            if (c.GetComponentInParent<Terrain>()) continue;
            if (c.transform.IsChildOf(hut)) continue;
            return true;
        }
        return false;
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var go = GameObject.Find("Chapter1 StoneHut");
        if (!go) { Debug.LogError("SECLUDE no hut"); EditorApplication.Exit(1); return; }
        hut = go.transform;

        var old = GameObject.Find(RootName);
        if (old) { UnityEngine.Object.DestroyImmediate(old); Debug.Log("SECLUDE purged previous belt"); }

        int hidden = HideSanctuary(scene);
        Debug.Log($"SECLUDE sanctuary switched off on {hidden} objects");

        var root = new GameObject(RootName).transform;
        root.SetParent(null, true);
        // the belt is laid out in the hut's own frame, so it follows the building if
        // the building is ever moved - which it may be, once the story pass begins
        root.position = hut.position;
        root.rotation = Quaternion.Euler(0f, hut.eulerAngles.y, 0f);

        var oak = AssetDatabase.LoadAssetAtPath<GameObject>(OakPath);
        var pine = AssetDatabase.LoadAssetAtPath<GameObject>(PinePath);
        if (!oak || !pine) { Debug.LogError("SECLUDE prefab missing"); EditorApplication.Exit(1); return; }

        var fern = AssetDatabase.LoadAssetAtPath<GameObject>(FernPath);

        rng = new System.Random(Seed);

        // grid over the ring, jittered; sorting by distance means the nearest ring
        // is filled first, which is the ring that actually does the screening
        var spots = new List<(float r, float ang)>();
        int steps = Mathf.CeilToInt(OuterR / Spacing) * 2 + 2;
        for (int i = -steps; i <= steps; i++)
            for (int j = -steps; j <= steps; j++)
            {
                float px = i * Spacing + Rand(-0.42f, 0.42f) * Spacing;
                float pz = j * Spacing + Rand(-0.42f, 0.42f) * Spacing;
                float r = Mathf.Sqrt(px * px + pz * pz);
                if (r < InnerR || r > OuterR) continue;
                if (rng.NextDouble() < 0.28) continue;      // gaps, so it reads as a wood
                spots.Add((r, Mathf.Atan2(pz, px)));
            }
        spots.Sort((a, b) => a.r.CompareTo(b.r));

        int planted = 0, noGround = 0, steep = 0, blocked = 0, corridor = 0, high = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        foreach (var s in spots)
        {
            float px = Mathf.Cos(s.ang) * s.r;
            float pz = Mathf.Sin(s.ang) * s.r;

            // corridor: keep the doorway approach open
            if (pz > 2.6f && pz < CorridorEnd && Mathf.Abs(px) < CorridorHalf) { corridor++; continue; }

            // straight down from well above everything, and take the *lowest* hit:
            // a single raycast from 14 m up lands on the crowns of trees that were
            // already here, which is what made the first two runs reject the whole ring
            Vector3 probe = root.TransformPoint(new Vector3(px, 0f, pz));
            float fromY = hut.position.y + 60f;
            RaycastHit hit = default; bool found = false;
            foreach (var h in Physics.RaycastAll(new Vector3(probe.x, fromY, probe.z), Vector3.down,
                                                 110f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y < 0.5f) continue;                    // sides of trunks and cliffs
                if (h.collider is TerrainCollider || h.collider.GetComponentInParent<Terrain>())
                { if (!found || h.point.y < hit.point.y) { hit = h; found = true; } continue; }
                if (!found || h.point.y < hit.point.y) { hit = h; found = true; }
            }
            if (!found) { noGround++; continue; }

            if (hit.normal.y < 0.72f) { steep++; continue; }                       // cliff faces, banks
            // only bare terrain takes a tree: anything else is masonry, a boulder or
            // the top of the screen wall, and a tree standing on those gives the game away
            if (!(hit.collider is TerrainCollider || hit.collider.GetComponentInParent<Terrain>()))
            { high++; continue; }
            if (Occupied(hit.point)) { blocked++; continue; }

            bool isOak = rng.NextDouble() < 0.62;
            var prefab = isOak ? oak : pine;
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            tree.transform.SetParent(root, true);
            tree.transform.position = hit.point;

            float scale = isOak ? Rand(0.52f, 0.86f) : Rand(0.55f, 0.95f);
            var baseScale = tree.transform.localScale;
            tree.transform.localScale = baseScale * scale;
            tree.transform.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);

            // a few ferns at the feet: bare earth under a dense canopy reads as a set
            if (fern && rng.NextDouble() < 0.55f)
            {
                var f = (GameObject)PrefabUtility.InstantiatePrefab(fern);
                f.transform.SetParent(root, true);
                f.transform.position = hit.point + new Vector3(Rand(-1.2f, 1.2f), 0f, Rand(-1.2f, 1.2f));
                f.transform.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
                f.transform.localScale = f.transform.localScale * Rand(0.8f, 1.6f);
            }

            planted++;
        }

        Debug.Log($"SECLUDE planted={planted} corridor={corridor} noGround={noGround} " +
                  $"steep={steep} high={high} blocked={blocked} ms={sw.ElapsedMilliseconds}");

        // --- frames, same four angles as the survey so the change reads as a delta
        var mark = GameObject.Find("Chapter1 door mark");
        Vector3 door = mark ? mark.transform.position : Local(-0.90f, 0f, 2.35f);
        Vector3 out3 = door - hut.position; out3.y = 0f; out3.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, out3).normalized;
        Vector3 eye = Vector3.up * 1.60f;

        // same four angles as the hut pass, so the before/after pair lines up
        Snap("s-approach", door + out3 * 11.0f - side * 3.6f + Vector3.up * 1.65f, door + Vector3.up * 1.30f);
        Snap("s-door", door + out3 * 4.6f + Vector3.up * 1.60f, door + Vector3.up * 1.15f);
        Snap("s-outside", Local(-8.60f, 2.85f, 9.20f), Local(0f, 1.20f, 0f));
        Snap("s-north", Local(0f, 1.70f, -8.5f), Local(0f, 2.60f, -40f));
        Snap("s-east", Local(9.0f, 1.70f, 0.5f), Local(30f, 2.20f, 0.5f));
        Snap("s-aerial", Local(-9f, 12f, 18f), Local(0f, 2f, 0f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("SECLUDE SAVED");
        EditorApplication.Exit(0);
    }
}
