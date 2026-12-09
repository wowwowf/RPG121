using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Walks the character at the doorway from outside, with the real CharacterController,
// and reports where he ends up. The doorway is checked geometrically already, but
// "the colliders allow it" and "the capsule actually gets through" are two different
// claims, and this one was wrong once before.
//
// Run: -executeMethod Chapter1HutWalkProbe.Run
[InitializeOnLoad]
public static class Chapter1HutWalkProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static int frames;
    static GameObject hut, player;
    static CharacterController cc;
    static Vector3 dir;
    static float vy;
    static Vector3 last;
    static int stuckFor;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString("Chapter1HutWalkProbe", "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1HutWalkProbe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1HutWalkProbe", "") != "run") return;
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (player == null)
            {
                hut = GameObject.Find("Chapter1 StoneHut");
                player = GameObject.Find("TestPlayer");
                if (!hut || !player) { Finish("missing hut or player"); return; }
                var move = player.GetComponent<RPG.Core.PlayerMove>();
                if (move) move.enabled = false;     // drive the capsule directly
                cc = player.GetComponent<CharacterController>();

                // stand well outside the door, on the ground
                Vector3 start = hut.transform.TransformPoint(new Vector3(1.40f, 0f, 4.80f));
                var terrain = Terrain.activeTerrain;
                float g = terrain.SampleHeight(start) + terrain.transform.position.y;
                if (cc) cc.enabled = false;
                player.transform.position = new Vector3(start.x, g + 1.02f, start.z);
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (cc) cc.enabled = true;
                Physics.SyncTransforms();

                Vector3 target = hut.transform.TransformPoint(new Vector3(0.4f, 0f, -0.6f));
                dir = target - player.transform.position; dir.y = 0f; dir.Normalize();
                last = player.transform.position;
                frames = 0; stuckFor = 0; vy = 0f;
                Debug.Log($"HUTWALK start={player.transform.position} target={target}");
                return;
            }

            // Batchmode runs the editor loop at a very small delta time (measured ~0.6 ms),
            // so a real dt would move the capsule a fraction of a millimetre per frame.
            // Step at 60 fps instead: same motion, countable frames.
            const float dt = 1f / 60f;
            vy = cc.isGrounded ? -2f : Mathf.Max(-12f, vy - 22f * dt);
            cc.Move((dir * 1.5f + Vector3.up * vy) * dt);
            frames++;

            float advance = Vector3.Distance(new Vector3(player.transform.position.x, 0f, player.transform.position.z),
                                             new Vector3(last.x, 0f, last.z));
            last = player.transform.position;
            stuckFor = advance < 0.004f ? stuckFor + 1 : 0;

            Vector3 lp = hut.transform.InverseTransformPoint(player.transform.position);
            if (frames % 60 == 0)
                Debug.Log($"HUTWALK f{frames} local=({lp.x:F2},{lp.y:F2},{lp.z:F2}) vy={vy:F1} stuck={stuckFor}");

            // arrived: standing on the floor inside the room
            if (Mathf.Abs(lp.x) < 2.6f && lp.z < 1.6f && lp.y > 0.9f && lp.y < 1.3f)
            {
                Debug.Log($"HUTWALK INSIDE local=({lp.x:F2},{lp.y:F2},{lp.z:F2}) after {frames} frames");
                Finish("inside");
                return;
            }
            if (frames > 1200 || stuckFor > 90)
            {
                Debug.Log($"HUTWALK STUCK local=({lp.x:F2},{lp.y:F2},{lp.z:F2}) stuck={stuckFor}");
                Finish("stuck");
                return;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish("exception");
        }
    }

    static void Finish(string why)
    {
        Debug.Log("HUTWALK END " + why);
        SessionState.SetString("Chapter1HutWalkProbe", "");
        EditorApplication.Exit(0);
    }
}

