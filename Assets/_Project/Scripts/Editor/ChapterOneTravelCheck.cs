using System;
using System.IO;
using RPG.Core;
using RPG.Save;
using RPG.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ChapterOneTravelCheck
{
    private const string State = "ChapterOneTravelCheck";
    private static int ticks;
    private static Vector3 savedPoint;
    private static string Name => SceneManager.GetActiveScene().name;

    static ChapterOneTravelCheck() => EditorApplication.update += Tick;

    public static void Run()
    {
        string save = Environment.GetEnvironmentVariable("HUANZHOU_QA_SAVE_PATH");
        if (string.IsNullOrWhiteSpace(save) || File.Exists(save))
            throw new InvalidOperationException("Use a fresh isolated save file");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Screens/MainMenu.unity");
        SessionState.SetInt(State, 1);
        EditorApplication.EnterPlaymode();
    }

    public static void BuildWindows()
    {
        string output = Path.GetFullPath("verification/CheckpointWindows/Huanzhou.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var sceneList = Array.FindAll(EditorBuildSettings.scenes, item => item.enabled);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(sceneList, item => item.path),
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64
        });
        Debug.Log($"CHECKPOINT WINDOWS BUILD {report.summary.result} errors={report.summary.totalErrors} scenes={sceneList.Length}");
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 2);
    }
    private static void Tick()
    {
        int step = SessionState.GetInt(State, 0);
        if (step == 0 || !EditorApplication.isPlaying) return;
        if (++ticks > 12000) { Finish(2, "Timed out: " + step); return; }
        try
        {
            if (step == 1 && Name == SceneLoader.MainMenu)
            {
                var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
                if (!menu || menu.continueButton.interactable) return;
                menu.newGameButton.onClick.Invoke();
                Step(2);
            }
            else if (step == 2 && Name == SceneLoader.BorrowSpring && SavedAt(Name))
            {
                GameManager.I.Travel(SceneLoader.NorthGate, null);
                Step(7);
            }
            else if (step == 7 && Name == SceneLoader.NorthGate && SavedAt(Name))
            {
                Assert(Mathf.Abs(Player().position.z - 32) < 2, "new game forest spawn");
                Cross("South road to town");
                Step(3);
            }
            else if (step == 3 && Name == SceneLoader.Town && SavedAt(Name))
            {
                Assert(Vector3.Distance(Player().position, GameObject.Find("Road from the previous map").transform.position) < 1, "town arrival");
                Cross("Road to Ancient Forest");
                Step(4);
            }
            else if (step == 4 && Name == SceneLoader.NorthGate && SavedAt(Name))
            {
                Assert(Mathf.Abs(Player().position.z - 15) < 1, "forest return arrival");
                var character = Player().GetComponent<CharacterController>();
                character.Move(Vector3.forward * 2);
                character.transform.rotation = Quaternion.Euler(0, 45, 0);
                savedPoint = character.transform.position;
                Assert(savedPoint.z > 16, "manual checkpoint must differ from portal arrival");
                GameManager.I.SetFlag("qa_checkpoint");
                Assert(GameManager.I.SavePlayerCheckpoint(Player()), "manual save");
                SceneLoader.Go(SceneLoader.MainMenu);
                Step(5);
            }
            else if (step == 5 && Name == SceneLoader.MainMenu)
            {
                var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
                if (!menu || !menu.continueButton.interactable) return;
                GameManager.I.Save = new SaveData();
                menu.continueButton.onClick.Invoke();
                Step(6);
            }
            else if (step == 6 && Name == SceneLoader.NorthGate && GameManager.I.HasFlag("qa_checkpoint"))
            {
                if (Vector3.Distance(Player().position, savedPoint) > 0.4f) return;
                Assert(Mathf.Abs(Mathf.DeltaAngle(Player().eulerAngles.y, 45)) < 1, "checkpoint yaw");
                Finish(0, "PASS main menu, new game, both physical triggers, both arrivals, checkpoint and continue");
            }
        }
        catch (Exception e) { Finish(2, e.ToString()); }
    }

    private static Transform Player() => GameObject.FindWithTag("Player").transform;

    private static bool SavedAt(string scene)
    {
        var save = SaveSystem.Load();
        return save != null && save.sceneName == scene && save.hasPos && !GameManager.I.InTransit;
    }

    private static void Cross(string portalName)
    {
        var player = Player();
        var portal = GameObject.Find(portalName).transform;
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        var start = portal.position + portal.forward * 1.35f;
        player.position = start;
        cc.enabled = true;
        Physics.SyncTransforms();
        cc.Move(-portal.forward * 1.35f);
    }

    private static void Step(int step) => SessionState.SetInt(State, step);

    private static void Assert(bool valid, string description)
    {
        if (!valid) throw new InvalidOperationException(description);
    }

    private static void Finish(int code, string message)
    {
        Debug.Log("TRAVEL CHECK " + message);
        Step(0);
        EditorApplication.Exit(code);
    }
}



