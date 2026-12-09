using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Hides the bridgehead ground candidates one at a time so the pale plate in
// the frame can be pinned to an actual object instead of guessed at.
[InitializeOnLoad]
public static class Chapter1Mask
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/Chapter1/mask"));
    static readonly string[] Names =
    {
        "Weathered stone fragments", "Slabs at the forest floor", "Worn route through the ruin",
        "Rainwashed moss and leaf litter", "Root apron beneath the alder", "Shallow water in worn depressions",
        "Exposed rock at stream bank"
    };
    static int stage, next;
    static Vector3 foot;

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString("Chapter1Mask", "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1Mask() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1Mask", "") != "run") return;
        if (!EditorApplication.isPlaying || Time.frameCount < next) return;
        try
        {
            var player = GameObject.Find("TestPlayer");
            var cc = player.GetComponent<CharacterController>();
            var orbit = Camera.main.GetComponent<RPG.Core.CameraOrbit>();
            if (orbit) orbit.enabled = false;
            if (Time.frameCount < 4)
            {
                cc.enabled = false;
                player.transform.position = new Vector3(128f, 21.6f, 139f);
                cc.enabled = true;
            }
            var cam = Camera.main;
            cam.transform.position = player.transform.position + new Vector3(0f, 1.62f, -5.4f);
            cam.transform.rotation = Quaternion.Euler(-2f, 0f, 0f);
            cam.fieldOfView = 54f;

            if (stage < Names.Length)
            {
                var go = GameObject.Find(Names[stage]);
                var r = go ? go.GetComponent<Renderer>() : null;
                if (r) r.enabled = false;
                var rt = RenderTexture.GetTemporary(1200, 675, 24);
                var prior = RenderTexture.active;
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(1200, 675, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1200, 675), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(Output, "no-" + stage + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null; RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(tex);
                if (r) r.enabled = true;
                Debug.Log("CHAPTER1 MASK no-" + stage + " = " + Names[stage] + (go ? "" : " MISSING"));
            }
            else
            {
                SessionState.SetString("Chapter1Mask", "");
                EditorApplication.Exit(0);
                return;
            }
            stage++;
            next = Time.frameCount + 6;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SessionState.SetString("Chapter1Mask", "");
            EditorApplication.Exit(2);
        }
    }
}
