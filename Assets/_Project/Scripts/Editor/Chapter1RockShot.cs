using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Two frames from the saved game camera, identical except that the second has the
/// oak's foliage cards switched off. The point is to identify by subtraction: the
/// shape the player reported as a rock that can be walked through is either the
/// foliage or the cliff behind it, and turning one of them off says which.
/// </summary>
public static class Chapter1RockShot
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/rock";

    static void Snap(string label)
    {
        var camera = Camera.main;
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(1920, 1080, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Path.Combine(Out, label + ".png"), tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        if (!cam) { Debug.LogError("ROCKSHOT no camera"); EditorApplication.Exit(1); return; }
        Debug.Log($"ROCKSHOT cam={cam.transform.position} rot={cam.transform.eulerAngles}");

        Snap("a-vista");

        int off = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (!r.enabled || !r.gameObject.scene.IsValid()) continue;
            if (r.name != "TOK_Foliage") continue;
            r.enabled = false;
            off++;
        }
        Debug.Log($"ROCKSHOT foliage off={off}");
        Snap("b-no-foliage");

        Debug.Log("ROCKSHOT done");
        EditorApplication.Exit(0);
    }
}
