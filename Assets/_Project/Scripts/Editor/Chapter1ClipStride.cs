using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Measures how far each locomotion clip actually carries the feet, offline.
///
/// Unity's clip.apparentSpeed is derived from the root motion curve, which for an
/// in-place clip is not the same thing as how far the feet travel - and the feet
/// are what the ground sees. The difference is the skate. This plays each clip a
/// whole cycle in fixed steps with the rig standing still and adds up the distance
/// the planted foot covers; dividing by the cycle length gives the cadence to feed
/// into playback rate.
///
/// Run: -executeMethod Chapter1ClipStride.Run
/// </summary>
public static class Chapter1ClipStride
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var player = GameObject.Find("TestPlayer");
        if (!player) { Debug.LogError("STRIDE no player"); EditorApplication.Exit(1); return; }
        var anim = player.GetComponentInChildren<Animator>();
        if (!anim) { Debug.LogError("STRIDE no animator"); EditorApplication.Exit(1); return; }

        // In the editor nothing renders, and CullUpdateTransforms would then freeze
        // every bone - the measurement would read exactly zero.
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var l = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        var r = anim.GetBoneTransform(HumanBodyBones.RightFoot);

        var sb = new StringBuilder("STRIDE\n");
        foreach (var name in new[] { "Walking", "run.001" })
        {
            var clip = Find(anim, name);
            if (clip == null) { sb.AppendLine($"  '{name}' not found"); continue; }

            float len = clip.length;
            const int steps = 480;
            float dt = len / steps;

            anim.Play(name, 0, 0f);
            anim.Update(0.0001f);
            anim.Update(0f);
            Vector3 lp = l.position, rp = r.position;

            float total = 0f, plantedSteps = 0f, lowest = 0f;
            for (int i = 0; i < steps; i++)
            {
                anim.Update(dt);
                Vector3 lp2 = l.position, rp2 = r.position;

                bool leftLow = lp.y <= rp.y;
                var a = leftLow ? lp : rp;
                var b = leftLow ? lp2 : rp2;
                float d = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                total += d;

                // the foot is "planted" when it sits in the bottom third of its swing
                float y = leftLow ? lp.y : rp.y;
                lowest = Mathf.Min(lowest, y);
                plantedSteps += 1f;

                lp = lp2; rp = rp2;
            }

            float perCycle = total;
            float cadence = perCycle / len;
            sb.AppendLine($"  '{name}' length {len:F3}s steps {steps}");
            sb.AppendLine($"    foot travel over one cycle {perCycle:F3} m");
            sb.AppendLine($"    => cadence {cadence:F3} m/s   (Unity apparentSpeed {clip.apparentSpeed:F3})");
        }

        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/stride.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static AnimationClip Find(Animator anim, string name)
    {
        var rac = anim.runtimeAnimatorController;
        if (!rac) return null;
        foreach (var c in rac.animationClips)
            if (c.name == name) return c;
        return null;
    }
}
