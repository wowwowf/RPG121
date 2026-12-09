using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Measures whether the torso actually leans sideways while the walk / run clips
// play, and whether the procedural forward lean adds to it or causes it.
//
// Why: the player reported "upper body tilts right when walking and running".
// The lean layer rotates each spine bone about its own local X, and if that axis
// is twisted relative to the character's right, a pure pitch becomes a pitch plus
// a roll. Rather than argue about it, this samples the real pose and reports:
//   - rest angle between each bone's local X and the character's right
//   - torso roll (deg, signed, about the character's forward axis) per clip
//   - torso roll with the lean layer on and off
//
// Run: -executeMethod Chapter1PoseProbe.Run
[InitializeOnLoad]
public static class Chapter1PoseProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static readonly string[] PhaseName =
    {
        "walk clip, lean off", "walk clip, lean on",
        "run  clip, lean off", "run  clip, lean on"
    };
    static readonly float[] PhaseParam = { 2.0f, 2.0f, 4.7f, 4.7f };
    static readonly float[] PhaseLean = { 0f, 1.85f, 0f, 4.7f };

    static int phase, frames, settle, lastFrame = -1;
    static Transform player, spine, chest, neck, head, hips;
    static Animator anim;
    static ProtagonistMoveAnimation animScript;
    static readonly List<float> rollChest = new List<float>();
    static readonly List<float> rollHead = new List<float>();
    static readonly List<float> pitchChest = new List<float>();

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString("Chapter1PoseProbe", "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1PoseProbe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1PoseProbe", "") != "run") return;
        if (!EditorApplication.isPlaying) return;
        // Editor update fires more often than the game loop; acting on every callback
        // multiplied the lean onto the same pose repeatedly and produced nonsense.
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            if (player == null)
            {
                var go = GameObject.Find("TestPlayer");
                if (!go) { Finish("no TestPlayer"); return; }
                player = go.transform;
                anim = go.GetComponentInChildren<Animator>();
                animScript = go.GetComponentInChildren<ProtagonistMoveAnimation>();
                if (!animScript) { Finish("no ProtagonistMoveAnimation"); return; }

                spine = anim.GetBoneTransform(HumanBodyBones.Spine);
                chest = anim.GetBoneTransform(HumanBodyBones.Chest);
                neck = anim.GetBoneTransform(HumanBodyBones.Neck);
                head = anim.GetBoneTransform(HumanBodyBones.Head);
                hips = anim.GetBoneTransform(HumanBodyBones.Hips);

                // Rest pose: how far each bone's own X axis is from the character's right.
                foreach (var t in new[] { hips, spine, chest, neck })
                    if (t)
                        Debug.Log($"POSEPROBE rest {t.name,-26} localX vs player.right = " +
                                  $"{Vector3.Angle(t.right, player.right):F1} deg, " +
                                  $"localY vs up = {Vector3.Angle(t.up, Vector3.up):F1} deg");

                // Drive the clips by hand: the move script is off, so nothing overwrites
                // the speed parameter and nothing leans the spine unless this probe asks.
                animScript.enabled = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // batchmode has no viewport
                Debug.Log($"POSEPROBE anim ctrl={anim.runtimeAnimatorController?.name} " +
                          $"speed={anim.speed} update={anim.updateMode} cull={anim.cullingMode} " +
                          $"observe={anim.GetCurrentAnimatorStateInfo(0).shortNameHash}");
                var move = go.GetComponent<RPG.Core.PlayerMove>();
                if (move) move.enabled = false;
                var orbit = Camera.main ? Camera.main.GetComponent<RPG.Core.CameraOrbit>() : null;
                if (orbit) orbit.enabled = false;

                phase = 0; frames = 0; settle = 40;
                Debug.Log("POSEPROBE begin");
                return;
            }

            var lean = typeof(ProtagonistMoveAnimation)
                .GetMethod("ApplyLean", BindingFlags.Instance | BindingFlags.NonPublic);
            anim.SetFloat("MoveSpeed", PhaseParam[phase]);

            // Let the state machine blend into the clip before judging it.
            if (settle > 0) { settle--; return; }

            // Applying the lean by hand is the whole point of the A/B: with the
            // component disabled nothing else touches the spine this frame.
            lean.Invoke(animScript, new object[] { PhaseLean[phase] });

            Vector3 right = player.right, fwd = player.forward, up = Vector3.up;
            float cRoll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(chest.up, right), -1f, 1f)) * Mathf.Rad2Deg;
            float hRoll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(head.up, right), -1f, 1f)) * Mathf.Rad2Deg;
            float cPitch = Mathf.Atan2(Vector3.Dot(chest.up, fwd), Vector3.Dot(chest.up, up)) * Mathf.Rad2Deg;
            rollChest.Add(cRoll); rollHead.Add(hRoll); pitchChest.Add(cPitch);

            frames++;
            if (frames < 70) return;   // ~1.2 s of samples per phase

            var st = anim.GetCurrentAnimatorStateInfo(0);
            Debug.Log($"POSEPROBE {PhaseName[phase]}  chest roll mean={Mean(rollChest):F2} " +
                      $"min={Min(rollChest):F2} max={Max(rollChest):F2} | head roll mean={Mean(rollHead):F2} " +
                      $"min={Min(rollHead):F2} max={Max(rollHead):F2} | chest pitch mean={Mean(pitchChest):F2} " +
                      $"| state={(st.shortNameHash == Animator.StringToHash("Walk") ? "Walk" : st.shortNameHash == Animator.StringToHash("Run") ? "Run" : st.shortNameHash == Animator.StringToHash("Idle") ? "Idle" : "other")} " +
                      $"norm={st.normalizedTime:F2} x={st.speedMultiplier:F2}");
            rollChest.Clear(); rollHead.Clear(); pitchChest.Clear();

            phase++;
            frames = 0;
            settle = 25;
            if (phase >= PhaseName.Length) { Finish("done"); return; }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish("exception");
        }
    }

    static void Finish(string why)
    {
        Debug.Log("POSEPROBE END " + why);
        SessionState.SetString("Chapter1PoseProbe", "");
        EditorApplication.Exit(0);
    }

    static float Mean(List<float> v) { float s = 0f; foreach (var x in v) s += x; return v.Count > 0 ? s / v.Count : 0f; }
    static float Min(List<float> v) { float m = 999f; foreach (var x in v) m = Mathf.Min(m, x); return v.Count > 0 ? m : 0f; }
    static float Max(List<float> v) { float m = -999f; foreach (var x in v) m = Mathf.Max(m, x); return v.Count > 0 ? m : 0f; }
}
