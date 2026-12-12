using System;
using RPG.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

[InitializeOnLoad]
public static class ForestWalkingCheck
{
    private const string Forest = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    private const string Key = "ForestWalkingCheck";
    private static Transform player;
    private static int frames;
    private static bool returning;

    static ForestWalkingCheck() => EditorApplication.update += Tick;

    public static void ApplyShadowBudget()
    {
        var scene = EditorSceneManager.OpenScene(Forest);
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        if (!sun.shadowResolution.useOverride || sun.shadowResolution.@override != 2304)
            throw new InvalidOperationException("Unexpected directional light shadow baseline");
        sun.shadowResolution.@override = 1536;
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Forest scene save failed");
        Debug.Log("Forest directional shadow resolution: 1536");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(Forest);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
        try
        {
            if (!player)
            {
                player = GameObject.FindWithTag("Player").transform;
                var controller = player.GetComponent<CharacterController>();
                var terrain = Terrain.activeTerrain;
                var start = new Vector3(128, 0, 25);
                start.y = terrain.SampleHeight(start) + terrain.transform.position.y + 1.02f;
                controller.enabled = false;
                player.SetPositionAndRotation(start, Quaternion.identity);
                controller.enabled = true;
                SimClock.Manual = true;
                PlayerInputOverride.Active = true;
                PlayerInputOverride.UseWorldDirection = true;
            }

            float z = player.position.z;
            if (!returning && z >= 204)
            {
                returning = true;
                Debug.Log("NO JUMP reached north " + player.position);
            }
            if (returning && z <= 25)
            {
                Debug.Log("NO JUMP PASS production movement completed entire round trip " + player.position);
                Finish(0);
                return;
            }
            float laneX = z < 181 ? 128 : 129;
            PlayerInputOverride.Run = z < 95 || z > 143;
            PlayerInputOverride.WorldDirection =
                new Vector3(laneX - player.position.x, 0, returning ? -3 : 3).normalized;
            if (++frames > 12000)
                throw new TimeoutException("No-jump route stopped at " + player.position);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(2);
        }
    }

    private static void Finish(int result)
    {
        PlayerInputOverride.Active = false;
        SimClock.Manual = false;
        SessionState.SetBool(Key, false);
        EditorApplication.Exit(result);
    }
}
