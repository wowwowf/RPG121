using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Locomotion tuning for the test player: a calmer walking speed, a looser turn,
/// and a model height that matches the capsule instead of overhanging it.
/// </summary>
public static class TunePlayer
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var player = GameObject.Find("TestPlayer");
        if (!player) { Debug.LogError("TUNE no player"); EditorApplication.Exit(1); return; }

        var move = player.GetComponent<RPG.Core.PlayerMove>();
        if (move)
        {
            var so = new SerializedObject(move);
            so.FindProperty("walkSpeed").floatValue = 2.15f;
            so.FindProperty("runSpeed").floatValue = 4.70f;
            so.FindProperty("acceleration").floatValue = 16f;
            so.FindProperty("rotateSpeed").floatValue = 620f;
            so.FindProperty("airControl").floatValue = 0.35f;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("TUNE walk=2.15 run=4.70 accel=16 rotate=620");
        }

        var cc = player.GetComponent<CharacterController>();
        if (cc) Debug.Log($"TUNE capsule height={cc.height} radius={cc.radius} center={cc.center}");

        // the imported model is ~1.11 m tall at scale 1; 1.71 puts him at ~1.90 m
        var model = player.transform.childCount > 0 ? player.transform.GetChild(0) : null;
        if (model)
        {
            var s = model.localScale;
            model.localScale = new Vector3(1.71f, 1.71f, 1.71f);
            model.localPosition = new Vector3(0f, -1.0f, 0f);
            Debug.Log($"TUNE model scale {s.x:F2} -> 1.71, localY={model.localPosition.y}");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("TUNE SAVED");
        EditorApplication.Exit(0);
    }
}
