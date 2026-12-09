using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pushes the tuning values onto the live scene instance.
//
// Why this exists: changing a [SerializeField] default in C# does nothing to components
// that are already serialized in a scene - Unity keeps the stored value and ignores the
// field initializer. The previous round's cadence fix looked applied and was not.
public static class ProtagonistTuningApply
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var targets = Object.FindObjectsByType<ProtagonistMoveAnimation>(FindObjectsInactive.Include);
        if (targets.Length == 0) { Debug.LogError("[Tuning] no ProtagonistMoveAnimation in scene"); return; }

        foreach (var t in targets)
        {
            var so = new SerializedObject(t);
            Set(so, "walkCadence", 1.68f);
            Set(so, "runCadence", 4.23f);
            // The lean now pitches forward instead of rolling sideways, so the numbers mean
            // what they say. Walk 5 deg, run 13 deg, both under the head.
            Set(so, "walkLean", 5f);
            Set(so, "runLean", 13f);
            Set(so, "neckCompensation", 0.75f);
            // Playback window widened a little: 0.65..1.9 was set for the old 5.20 run
            // cadence, which needed a 0.9x rate. With the real cadence the rate sits
            // near 1, and the clamp was fighting the closed loop at the ends.
            Set(so, "minPlayback", 0.7f);
            Set(so, "maxPlayback", 1.9f);
            Set(so, "cadenceLoop", 0f);
            Set(so, "loopGain", 0.6f);
            Set(so, "loopRange", 0.35f);
            Set(so, "footIK", 1f);
            Set(so, "ikRange", 0.16f);
            Set(so, "ikFadeFrom", 0.10f);
            Set(so, "ikSmooth", 20f);
            Set(so, "footRoll", 0.35f);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Tuning] applied to {t.name} under {t.transform.parent?.name}");
        }

        // The scene stores 2.15 for walk speed, not the 1.85 the cadence fix asked for -
        // changing a field initializer never reached the serialized component, so the walk
        // clip was playing 1.37x fast. Feet were planted by the playback-rate match, but the
        // gait still read as hurried. This is the missing half of that fix.
        var move = Object.FindAnyObjectByType<RPG.Core.PlayerMove>(FindObjectsInactive.Include);
        if (move)
        {
            var so = new SerializedObject(move);
            var p = so.FindProperty("walkSpeed");
            if (p != null)
            {
                Debug.Log($"[Tuning] walkSpeed {p.floatValue:F2} -> 1.85");
                p.floatValue = 1.85f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }


        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[Tuning] saved");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    private static void Set(SerializedObject so, string field, float value)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[Tuning] field missing: {field}"); return; }
        if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value > 0.5f;
        else p.floatValue = value;
    }
}
