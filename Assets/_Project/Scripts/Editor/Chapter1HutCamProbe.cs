using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RPG.Core;

// Puts the player inside the hut and asks the real third-person boom where it
// ends up at several pitch angles, then compares that with the ceiling.
//
// Why: the player reported "the camera goes through the roof inside the hut".
// The room had colliders for floor and walls but none for the roof, so the
// boom's sphere cast had nothing to stop it going up. This measures the result
// instead of trusting the fix.
//
// Run: -executeMethod Chapter1HutCamProbe.Run
[InitializeOnLoad]
public static class Chapter1HutCamProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const float ROOF = 3.40f;

    // pitch, yaw, then "how far from the middle of the room the player stands"
    static readonly float[] Pitch = { 18f, 40f, 60f, 70f, 18f };
    static readonly float[] Yaw = { 0f, 0f, 0f, 0f, 180f };
    static readonly Vector3[] Spot =
    {
        new Vector3(0f, 0f, -0.6f), new Vector3(0f, 0f, -0.6f), new Vector3(0f, 0f, -0.6f),
        new Vector3(0f, 0f, -0.6f), new Vector3(0.6f, 0f, -1.2f)
    };

    static int phase, frames;
    static GameObject hut, player;
    static CameraOrbit orbit;
    static FieldInfo pitchField, yawField;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString("Chapter1HutCamProbe", "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1HutCamProbe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1HutCamProbe", "") != "run") return;
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (player == null)
            {
                hut = GameObject.Find("Chapter1 StoneHut");
                player = GameObject.Find("TestPlayer");
                if (!hut || !player) { Finish("missing hut or player"); return; }
                orbit = Camera.main.GetComponent<CameraOrbit>();
                if (!orbit) { Finish("no CameraOrbit"); return; }
                pitchField = typeof(CameraOrbit).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic);
                yawField = typeof(CameraOrbit).GetField("yaw", BindingFlags.Instance | BindingFlags.NonPublic);
                // Batchmode runs the loop at a very small delta time, so the boom's
                // smoothing crawls and never arrives. Snap it: the question is where
                // the boom *settles*, not how it gets there.
                var smooth = typeof(CameraOrbit).GetField("followSmooth", BindingFlags.Instance | BindingFlags.NonPublic);
                if (smooth != null) smooth.SetValue(orbit, 1e5f);

                var move = player.GetComponent<RPG.Core.PlayerMove>();
                if (move) move.enabled = false;   // stand still, no gravity fight

                var cc = player.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                // floor of the hut is its own origin, capsule bottom sits 1 m below it
                player.transform.position = hut.transform.TransformPoint(Spot[0]) + Vector3.up * 1.005f;
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (cc) cc.enabled = true;
                Physics.SyncTransforms();

                frames = 0;
                Debug.Log("HUTCAM begin roof world y = " + (hut.transform.position.y + ROOF).ToString("F2"));
                return;
            }

            if (frames == 0)
            {
                pitchField.SetValue(orbit, Pitch[phase]);
                yawField.SetValue(orbit, Yaw[phase]);
                var cc = player.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                player.transform.position = hut.transform.TransformPoint(Spot[phase]) + Vector3.up * 1.005f;
                if (cc) cc.enabled = true;
                Physics.SyncTransforms();
            }

            frames++;
            if (frames < 40) return;   // let the boom lerp in and settle

            float roofY = hut.transform.position.y + ROOF;
            var cam = Camera.main.transform.position;
            // is the camera still over the plan of the room, or did it leave a wall?
            Vector3 local = hut.transform.InverseTransformPoint(cam);
            bool overRoom = Mathf.Abs(local.x) < 2.90f && Mathf.Abs(local.z) < 2.20f;
            Debug.Log($"HUTCAM pitch={Pitch[phase]:F0} yaw={Yaw[phase]:F0} cam y={cam.y:F2} " +
                      $"roof y={roofY:F2} headroom={(roofY - cam.y):F2} overRoom={overRoom} " +
                      $"local=({local.x:F2},{local.y:F2},{local.z:F2})");

            phase++; frames = 0;
            if (phase >= Pitch.Length) Finish("done");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish("exception");
        }
    }

    static void Finish(string why)
    {
        Debug.Log("HUTCAM END " + why);
        SessionState.SetString("Chapter1HutCamProbe", "");
        EditorApplication.Exit(0);
    }
}
