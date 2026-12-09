using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Builds the locomotion state machine: Idle / Walk / Run with speed-driven transitions.
//
// One-shot clips (Start / Stop / Turn) are deliberately left out. They need a direction
// comparison against the character's facing to fire correctly; wired without that, they
// just twist in place and turn the graph into a spider web. Main loop first, garnish later.
public static class ProtagonistControllerBuild
{
    private const string ControllerPath = "Assets/_Project/Art/Animations/Protagonist_Locomotion.controller";
    private const string MixamoDir = "Assets/_Project/Art/Animations/Mixamo";

    public static void Run()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ctrl == null) { Debug.LogError("[Locomotion] controller not found"); return; }

        var walkClip = LoadClip("X Bot@Walking.fbx");
        var runClip = LoadClip("X Bot@Running.fbx");
        if (walkClip == null || runClip == null) { Debug.LogError("[Locomotion] clips not found"); return; }

        var sm = ctrl.layers[0].stateMachine;
        var idle = Find(sm, "Breathing Idle") ?? Find(sm, "Idle");
        var walk = Find(sm, "walk_001") ?? Find(sm, "Walk");
        var run = Find(sm, "run_001") ?? Find(sm, "Run");
        if (idle == null || walk == null || run == null)
        {
            Debug.LogError("[Locomotion] expected three states, found: " +
                           string.Join(", ", sm.states.Select(s => s.state.name)));
            return;
        }

        idle.name = "Idle";
        walk.name = "Walk";
        run.name = "Run";
        walk.motion = walkClip;
        run.motion = runClip;
        idle.motion ??= LoadClip("X Bot@Breathing Idle.fbx");

        // Rebuild from a clean slate so re-running this never stacks duplicate transitions.
        foreach (var s in new[] { idle, walk, run })
            foreach (var t in s.transitions.ToArray())
                s.RemoveTransition(t);

        Wire(idle, walk, AnimatorConditionMode.Greater, 0.10f, 0.18f);
        Wire(walk, idle, AnimatorConditionMode.Less, 0.10f, 0.20f);
        Wire(walk, run, AnimatorConditionMode.Greater, 2.40f, 0.16f);
        Wire(run, walk, AnimatorConditionMode.Less, 2.40f, 0.18f);

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Locomotion] Idle={idle.motion.name} Walk={walk.motion.name} Run={run.motion.name}, " +
                  $"transitions: {idle.transitions.Length}/{walk.transitions.Length}/{run.transitions.Length}");
    }

    private static void Wire(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, float duration)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;      // respond immediately instead of waiting for the clip to end
        t.exitTime = 0f;
        t.duration = duration;
        t.hasFixedDuration = true;
        t.AddCondition(mode, threshold, "MoveSpeed");
    }

    private static AnimatorState Find(AnimatorStateMachine sm, string name) =>
        sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);

    private static AnimationClip LoadClip(string file)
    {
        string path = $"{MixamoDir}/{file}";
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }
}
