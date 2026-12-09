using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Captures the three chapter-one compositions from the actual player camera,
// plus a plain top-down survey of the route, so composition decisions are made
// on real in-game frames rather than the scene view.
[InitializeOnLoad]
public static class Chapter1Survey
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/Chapter1"));
    static int stage, nextFrame;

    static Vector3 Stand(float x, float z)
    {
        Physics.SyncTransforms();
        if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.06f;
        var t = Terrain.activeTerrain;
        return new Vector3(x, t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y + 0.06f, z);
    }

    static void Shot(string label, Vector3 foot, float yaw, float pitch, float distance, float height)
    {
        var camera = Camera.main;
        var look = Quaternion.Euler(pitch, yaw, 0);
        camera.transform.SetPositionAndRotation(foot + Quaternion.Euler(0, yaw, 0) * new Vector3(0, height, -distance), look);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(1920, 1080, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        frame.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        frame.Apply();
        File.WriteAllBytes(Path.Combine(Output, label + ".png"), frame.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.Destroy(frame);
        Debug.Log("CHAPTER1 SHOT " + label + " foot=" + foot + " yaw=" + yaw);
    }

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetString("Chapter1Survey", "run");
            SessionState.SetInt("Chapter1Stage", 0);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
    }

    static Chapter1Survey() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString("Chapter1Survey", "") != "run") return;
        if (!EditorApplication.isPlaying || Time.frameCount < nextFrame) return;
        try
        {
            var player = GameObject.Find("TestPlayer");
            var body = player.GetComponent<CharacterController>();
            var orbit = Camera.main.GetComponent<RPG.Core.CameraOrbit>();
            if (orbit) orbit.enabled = false;

            if (stage == 0)
            {
                var foot = Stand(128f, 99f);
                body.enabled = false; player.transform.position = foot; body.enabled = true;
                player.transform.rotation = Quaternion.Euler(0, 0, 0);
                shot_foot = foot;
            }

            var f = shot_foot;
            switch (stage)
            {
                case 0: Shot("01-SouthApproach", f, 0f, -2f, 5.4f, 1.62f); break;
                case 1: Shot("02-BridgeCentre", f, 0f, -2f, 5.4f, 1.62f);
                    foreach (var probe in new[] { new Vector3(133f, 0f, 148f), new Vector3(131f, 0f, 155f), new Vector3(126f, 0f, 143f), new Vector3(134f, 0f, 160f), new Vector3(128f, 0f, 147f) })
                    {
                        var origin = new Vector3(probe.x, 60f, probe.z);
                        if (Physics.Raycast(origin, Vector3.down, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore))
                            Debug.Log("CHAPTER1 PROBE " + probe + " -> " + hit.collider.name + " [" + hit.collider.transform.root.name + "] y=" + hit.point.y.ToString("F2"));
                        else
                            Debug.Log("CHAPTER1 PROBE " + probe + " -> nothing");
                    }
                    break;
                case 2: Shot("03-BridgeNorth", f, 0f, -2f, 5.4f, 1.62f); break;
                case 3: Shot("04-RuinApproach", f, 0f, -1f, 5.4f, 1.62f); break;
                case 4: Shot("05-StoneTable", f, -30f, -8f, 3.2f, 1.5f); break;
                case 5:
                    {
                        var camera = Camera.main;
                        camera.transform.SetPositionAndRotation(new Vector3(128f, 96f, 160f), Quaternion.Euler(90f, 0f, 0f));
                        camera.fieldOfView = 60f;
                        var rt = RenderTexture.GetTemporary(1440, 1440, 24);
                        var prior = RenderTexture.active; camera.targetTexture = rt; camera.Render();
                        RenderTexture.active = rt;
                        var frame = new Texture2D(1440, 1440, TextureFormat.RGB24, false);
                        frame.ReadPixels(new Rect(0, 0, 1440, 1440), 0, 0); frame.Apply();
                        File.WriteAllBytes(Path.Combine(Output, "00-Survey.png"), frame.EncodeToPNG());
                        camera.targetTexture = null; RenderTexture.active = prior;
                        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(frame);
                        break;
                    }
                case 6:
                    {
                        // Walk the whole chapter-one route with the real controller.
                        var start = Stand(128f, 99f);
                        body.enabled = false; player.transform.position = start; body.enabled = true;
                        Physics.SyncTransforms();
                        var marks = new Vector3[5];
                        for (int leg = 0; leg < 4; leg++)
                        {
                            for (int i = 0; i < 240; i++)
                            {
                                body.Move(new Vector3(0f, -0.1f, 0.145f));
                            }
                            marks[leg] = player.transform.position;
                            Debug.Log("CHAPTER1 WALK leg " + leg + " at " + marks[leg]);
                        }
                        if (marks[3].z < 200f) throw new Exception("Route blocked before the ruins at " + marks[3]);
                        Debug.Log("CHAPTER1 WALK forward passed " + marks[3]);

                        for (int i = 0; i < 1000; i++)
                        {
                            body.Move(new Vector3(0f, -0.1f, -0.145f));
                            if (player.transform.position.z < 101f) break;
                        }
                        Debug.Log("CHAPTER1 WALK return at " + player.transform.position);
                        if (player.transform.position.z > 106f) throw new Exception("Return path blocked at " + player.transform.position);
                        Debug.Log("CHAPTER1 WALK COMPLETE");
                        SessionState.SetString("Chapter1Survey", "");
                        EditorApplication.Exit(0);
                        return;
                    }
            }

            stage++;
            var next = new[]
            {
                new Vector3(128f, 0f, 120f),   // bridge centre
                new Vector3(128f, 0f, 138f),   // north end of bridge
                new Vector3(128f, 0f, 168f),   // approach to the ruins
                new Vector3(126.4f, 0f, 182.5f) // in front of the stone table
            };
            if (stage >= 1 && stage <= 4)
            {
                var target = next[stage - 1];
                var foot = Stand(target.x, target.z);
                body.enabled = false; player.transform.position = foot; body.enabled = true;
                shot_foot = foot;
            }
            nextFrame = Time.frameCount + 8;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            SessionState.SetString("Chapter1Survey", "");
            EditorApplication.Exit(2);
        }
    }

    static Vector3 shot_foot;
}
