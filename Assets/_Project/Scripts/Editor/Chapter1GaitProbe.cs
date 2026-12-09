using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RPG.Core;

/// <summary>
/// Walks the protagonist in a straight line with no keyboard and measures the two
/// numbers that decide whether locomotion reads as 3A or as a skating model:
///
///   slide  - how far the planted foot travels relative to the ground, in m/s.
///            Zero is the goal; anything above ~0.15 is visible.
///   sole   - how far the planted foot sits from the ground, in metres.
///            The foot IK should hold this inside a couple of centimetres.
///
/// A batch editor runs unthrottled at ~3000 fps; the probe holds each frame to
/// 1/60 s so the animator advances at a real rate and deltaTime is usable.
///
/// Run: -executeMethod Chapter1GaitProbe.Run
/// </summary>
[InitializeOnLoad]
public static class Chapter1GaitProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Key = "Chapter1GaitProbe";
    const float Warmup = 1.5f, WalkEnd = 4.5f, RunEnd = 7.5f;   // seconds

    static GameObject player;
    static Animator anim;
    static ProtagonistMoveAnimation gait;
    static Transform ankleL, ankleR;
    static Transform toeL, toeR;
    static float t0;
    static float flatRise;
    static RenderTexture tinyRT;
    static bool inPlace, havePrev;
    static Vector3 prevFoot;
    static float clipLen, walkLen = 1f, runLen = 1f;
    static int frames;
    static int FrameHold;
    static readonly List<string> trace = new List<string>();
    static readonly List<float> slideWalk = new List<float>();
    static readonly List<float> slideRun = new List<float>();
    static readonly List<float> soleWalk = new List<float>();
    static readonly List<float> soleRun = new List<float>();
    static Vector3 startPos;
    static float walkTrim, runTrim;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString(Key, "run");
        // A batch editor has no display to wait on, so frames arrive every ~0.2 ms.
        // Neither captureDeltaTime nor captureFramerate changes that, and stepping
        // the animator by hand after disabling it does not advance a humanoid state
        // machine at all (measured: foot positions identical to six decimals).
        // The only thing that works is to make the editor actually take 1/60 s per
        // frame, by sleeping in the update loop. Crude, but it exercises the real
        // runtime path with a real deltaTime.
        FrameHold = 14;
        EditorApplication.EnterPlaymode();
    }

    static Chapter1GaitProbe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString(Key, "") != "run") return;
        if (!EditorApplication.isPlaying) return;

        try
        {
            if (!player)
            {
                player = GameObject.Find("TestPlayer");
                if (!player) { Finish("no player"); return; }
                anim = player.GetComponentInChildren<Animator>();
                gait = player.GetComponentInChildren<ProtagonistMoveAnimation>();
                if (!anim || !gait) { Finish("no animator or gait script"); return; }
                ankleL = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                ankleR = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                toeL = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                toeR = anim.GetBoneTransform(HumanBodyBones.RightToes);
                // The rig ships with CullUpdateTransforms: when nothing renders the
                // character, Unity keeps the root moving and leaves every bone where
                // it was. In a headless editor that is always, so bone positions are
                // frozen and every gait number reads zero for the wrong reason.
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // A headless editor renders nothing, and even AlwaysAnimate is not
                // enough here: the humanoid retarget step only runs for something the
                // renderer has actually drawn this frame. A 64x64 dummy render costs
                // almost nothing and makes the bones move.
                var cam = Camera.main;
                if (cam) { tinyRT = new RenderTexture(64, 64, 16); cam.targetTexture = tinyRT; }

                startPos = player.transform.position;
                t0 = Time.time;

                // A/B switch: with the loop off, the trim stays 1 and the slide is
                // whatever the clip constants alone give. Needed to tell "the loop
                // fixed it" from "it was already fine and the loop drifted".
                if (System.Environment.GetEnvironmentVariable("GAIT_NOIK") == "1")
                {
                    var fi = typeof(ProtagonistMoveAnimation).GetField("footIK",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    fi?.SetValue(gait, false);
                    Debug.Log("GAIT probe: foot IK disabled");
                }
                if (System.Environment.GetEnvironmentVariable("GAIT_NOLOOP") == "1")
                {
                    var f = typeof(ProtagonistMoveAnimation).GetField("cadenceLoop",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    f?.SetValue(gait, false);
                    Debug.Log("GAIT probe: cadence loop disabled");
                }

                // walk straight ahead, camera-independent (override bypasses the axis input)
                PlayerInputOverride.Active = true;
                PlayerInputOverride.Horizontal = 0f;
                PlayerInputOverride.Vertical = 1f;
                PlayerInputOverride.Run = false;

                inPlace = System.Environment.GetEnvironmentVariable("GAIT_INPLACE") == "1";
                if (inPlace)
                {
                    // Force each clip through a fixed phase with the body standing
                    // still. Whatever the planted foot does then *is* the stride, with
                    // no playback rate and no controller in between - the number every
                    // other measurement in this file is derived from.
                    PlayerInputOverride.Vertical = 0f;
                    // The override zeroes the input, but the controller still coasts to
                    // a stop over a few frames and the accumulated distance turns every
                    // "foot speed" into "foot speed plus body speed". Switching the
                    // mover off is the only way to be sure the body is still.
                    var mover = player.GetComponent<PlayerMove>();
                    if (mover) mover.enabled = false;
                    clipLen = anim.runtimeAnimatorController.animationClips
                        .Length > 0 ? anim.runtimeAnimatorController.animationClips[0].length : 1f;
                    foreach (var c in anim.runtimeAnimatorController.animationClips)
                    {
                        if (c.name == "Walking") walkLen = c.length;
                        if (c.name == "run.001") runLen = c.length;
                    }
                }
                // Fixed world axis: steering by camera yaw is not reliable in a probe,
                // because CameraOrbit.Start overwrites the yaw after the first frames.
                PlayerInputOverride.UseWorldDirection = true;
                PlayerInputOverride.WorldDirection = FlattestDirection(player.transform.position, out flatRise);
                Debug.Log($"GAIT probe: direction {PlayerInputOverride.WorldDirection} rise {flatRise:F2} m over 24 m");
            }

            // Before anything else: a render is what makes the humanoid retarget step
            // run, and every early return below would otherwise skip it.
            if (tinyRT != null)
            {
                var c = Camera.main;
                if (c) { c.targetTexture = tinyRT; c.Render(); c.targetTexture = null; }
            }

            float t = Time.time - t0;
            bool run = t > WalkEnd;

            if (inPlace)
            {
                // Push the clip by hand and read the lower foot's ground speed.
                float phase = run ? (t - WalkEnd) / Mathf.Max(runLen, 0.01f) : t / Mathf.Max(walkLen, 0.01f);
                anim.Play(run ? "run.001" : "Walking", 0, phase % 1f);

                float hL = ankleL.position.y, hR = ankleR.position.y;
                bool left = hL <= hR;
                Vector3 now = left ? ankleL.position : ankleR.position;
                if (havePrev)
                {
                    Vector3 d = Vector3.ProjectOnPlane(now - prevFoot, Vector3.up);
                    float v = new Vector2(d.x, d.z).magnitude / Mathf.Max(Time.deltaTime, 1e-5f);
                    (run ? slideRun : slideWalk).Add(v);
                    (run ? soleRun : soleWalk).Add(Mathf.Abs(now.y - prevFoot.y));
                }
                prevFoot = now; havePrev = true;

                if (t > RunEnd) Finish(null);
                return;
            }
            if (run && !PlayerInputOverride.Run)
            {
                walkTrim = gait.CadenceTrim;
                PlayerInputOverride.Run = true;
            }

            if (t > Warmup && frames % 30 == 0 && trace.Count < 40)
            {
                var v = player.GetComponent<CharacterController>().velocity;
                var st = anim.GetCurrentAnimatorStateInfo(0);
                trace.Add($"    f{frames} t{t:F2} moveSpeed={anim.GetFloat(Animator.StringToHash("MoveSpeed")):F2} " +
                          $"state=t{st.tagHash}/n{st.normalizedTime:F2} animSpeed={anim.speed:F2} " +
                          $"gap {gait.GapL:F3}/{gait.GapR:F3} raw {gait.RawSlideL:F5}/{gait.RawSlideR:F5} " +
                          $"speed {new Vector2(v.x, v.z).magnitude:F2} dt {Time.deltaTime:F5} footY {ankleL.position.y:F4}/{ankleR.position.y:F4}");
            }

            if (FrameHold > 0) System.Threading.Thread.Sleep(FrameHold);

            frames++;
            if (t > Warmup)
            {
                if (run) { slideRun.Add(Mathf.Abs(gait.SupportSlide)); soleRun.Add(Sole()); }
                else { slideWalk.Add(Mathf.Abs(gait.SupportSlide)); soleWalk.Add(Sole()); }
            }

            if (t > RunEnd) { runTrim = gait.CadenceTrim; Finish(null); }
        }
        catch (System.Exception e)
        {
            Finish("exception " + e.Message);
        }
    }

    /// <summary>
    /// Picks the compass direction with the smallest height change over the length
    /// of the run. On a slope the foot sinks into the terrain, the "planted foot"
    /// test fires on a foot that is actually swinging, and the slide numbers become
    /// meaningless. Cheap to compute, and it keeps the probe valid wherever the map
    /// moves next.
    /// </summary>
    static Vector3 FlattestDirection(Vector3 at, out float rise)
    {
        var t = Terrain.activeTerrain;
        rise = 0f;
        if (!t) return Vector3.right;

        Vector3 best = Vector3.right;
        float bestRange = float.MaxValue;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

            // A clear lane beats a flat one: a flat lane that runs into the hut
            // stops the character at six metres and the run phase has no samples.
            var blocked = false;
            foreach (var h in Physics.SphereCastAll(at + Vector3.up * 0.9f, 0.35f, d, 23f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(player.transform)) { blocked = true; break; }
            if (blocked) continue;

            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = 0; k <= 8; k++)
            {
                float h = t.SampleHeight(at + d * (k * 3f)) + t.transform.position.y;
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            if (hi - lo < bestRange) { bestRange = hi - lo; best = d; }
        }
        rise = bestRange;
        return best;
    }

    /// <summary>Distance from the lower ankle to the ground, minus the ankle height.</summary>
    static float Sole()
    {
        float a = AnkleGap(ankleL), b = AnkleGap(ankleR);
        return Mathf.Abs(a) < Mathf.Abs(b) ? Mathf.Abs(a) : Mathf.Abs(b);
    }

    static float AnkleGap(Transform ankle)
    {
        var o = new Vector3(ankle.position.x, ankle.position.y + 0.4f, ankle.position.z);
        var hits = Physics.RaycastAll(o, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(player.transform)) continue;
            if (h.point.y > best) best = h.point.y;
        }
        if (best == float.NegativeInfinity) return 0f;
        return ankle.position.y - best - (gait ? gait.AnkleHeightUsed : 0.085f);
    }

    static void Finish(string error)
    {
        SessionState.SetString(Key, "");

        PlayerInputOverride.Active = false;
        PlayerInputOverride.Run = false;
        PlayerInputOverride.Vertical = 0f;
        PlayerInputOverride.UseWorldDirection = false;
        if (tinyRT) { tinyRT.Release(); tinyRT = null; }

        var sb = new StringBuilder("GAIT\n");
        if (error != null) sb.AppendLine("  error: " + error);
        sb.AppendLine($"  lane direction {PlayerInputOverride.WorldDirection}  rise {flatRise:F2} m over 24 m");
        if (gait)
        {
            sb.AppendLine($"  cadenceTrim walk {walkTrim:F3}  run {runTrim:F3}   (1 = clips exact)");
            sb.AppendLine($"  ik ticks {gait.IKTicks}  weights {gait.IKWeightL:F2}/{gait.IKWeightR:F2}  ankleHeight {gait.AnkleHeightUsed:F3}");
        }
        SimClock.Manual = false;
        if (player) sb.AppendLine($"  travelled {Vector3.Distance(startPos, player.transform.position):F2} m");
        foreach (var l in trace) sb.AppendLine(l);
        Stat(sb, "walk", slideWalk, soleWalk, 1.85f);
        Stat(sb, "run ", slideRun, soleRun, 4.70f);

        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/gait.txt")), sb.ToString());

        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Stat(StringBuilder sb, string label, List<float> slide, List<float> sole, float speed)
    {
        if (slide.Count == 0) { sb.AppendLine($"  {label}: no samples"); return; }
        double sum = 0, rms = 0;
        for (int i = 0; i < slide.Count; i++) { sum += slide[i]; rms += slide[i] * slide[i]; }
        double mean = sum / slide.Count, m = System.Math.Sqrt(rms / slide.Count);

        double ssum = 0;
        for (int i = 0; i < sole.Count; i++) ssum += sole[i];
        double smean = sole.Count > 0 ? ssum / sole.Count : 0;

        sb.AppendLine($"  {label}: slide mean {mean:F3} m/s  rms {m:F3}  ({100.0 * mean / speed:F1}% of {speed:F2} m/s)   " +
                      $"sole gap mean {smean:F3} m   samples {slide.Count}");
    }
}
