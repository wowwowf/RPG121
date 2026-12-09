using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Isolates which surface forms the bridgehead ground by hiding one candidate
// at a time and re-rendering the same camera.
[InitializeOnLoad]
public static class Chapter1Probe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/Chapter1/probe"));
    static int stage, next;
    static GameObject floor, apron, terrainGo;

    static void Snap(string label)
    {
        var cam = Camera.main;
        var rt = RenderTexture.GetTemporary(1600, 900, 24);
        var prior = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(Output, label + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(tex);
        Debug.Log("CHAPTER1 PROBE SNAP " + label);
    }

    public static void Run()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetString("Chapter1Probe", "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1Probe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1Probe", "") != "run") return;
        if (!EditorApplication.isPlaying || Time.frameCount < next) return;
        try
        {
            var player = GameObject.Find("TestPlayer");
            var orbit = Camera.main.GetComponent<RPG.Core.CameraOrbit>();
            if (orbit) orbit.enabled = false;
            if (floor == null)
            {
                floor = GameObject.Find("Rainwashed moss and leaf litter");
                apron = GameObject.Find("Root apron beneath the alder");
                terrainGo = Terrain.activeTerrain.gameObject;
                var cc = player.GetComponent<CharacterController>();
                var foot = new Vector3(128f, 80f, 120f);
                Physics.SyncTransforms();
                if (Physics.Raycast(foot, Vector3.down, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore)) foot = hit.point;
                cc.enabled = false; player.transform.position = foot + Vector3.up * 0.06f; cc.enabled = true;
            }
            var f = player.transform.position;
            var cam = Camera.main;
            cam.transform.position = f + new Vector3(0f, 1.62f, -5.4f);
            cam.transform.rotation = Quaternion.Euler(-2f, 0f, 0f);
            cam.fieldOfView = 54f;
            cam.cullingMask = ~0;

            switch (stage)
            {
                case 0: Snap("probe-all"); break;
                case 1:
                    var fp = floor.GetComponent<Renderer>(); fp.enabled = false;
                    Snap("probe-no-floor"); fp.enabled = true; break;
                case 2:
                    var ar = apron.GetComponent<Renderer>(); ar.enabled = false;
                    Snap("probe-no-apron"); ar.enabled = true; break;
                case 3:
                    var t = Terrain.activeTerrain;
                    foreach (var layer in t.terrainData.terrainLayers)
                        Debug.Log("CHAPTER1 LAYER " + layer.name + " path=" + AssetDatabase.GetAssetPath(layer) + " remap=" + layer.diffuseRemapMax);
                    t.enabled = false;
                    Snap("probe-no-terrain"); t.enabled = true; break;
                case 4:
                    Snap("probe-done");
                    SessionState.SetString("Chapter1Probe", "");
                    EditorApplication.Exit(0); return;
            }
            stage++; next = Time.frameCount + 6;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SessionState.SetString("Chapter1Probe", "");
            EditorApplication.Exit(2);
        }
    }
}
