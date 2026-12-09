using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Close frames of the shape on the left of the view, to identify it from
/// its surface rather than from its silhouette: trunk bark, dressed rock, or the
/// worn road lifted off the terrain all look alike at eleven metres in the dark.</summary>
public static class Chapter1RockShot2
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/rock";
    static int RW = 1100, RH = 700;

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var camera = Camera.main;
        camera.transform.position = pos;
        camera.transform.rotation = Quaternion.LookRotation(look - pos);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Path.Combine(Out, label + ".png"), tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);
        Debug.Log($"ROCK2 {label} from {pos} to {look}");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        MonoBehaviour move = null;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if (m && m.GetType().Name == "PlayerMove") { move = m; break; }
        var p = move.transform.position;
        var cam = Camera.main;
        Vector3 look = cam.transform.forward; look.y = 0f; look.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, look).normalized;

        Vector3 target = p + look * 4.2f - right * 2.6f + Vector3.up * 2.6f;
        Snap("c-left-close", p + look * 0.6f + right * 1.2f + Vector3.up * 1.8f, target);
        Snap("d-left-side", p + look * 5.0f - right * 5.2f + Vector3.up * 3.2f, target);
        Snap("e-left-high", p + look * 1.5f - right * 4.0f + Vector3.up * 6.5f,
             p + look * 4.5f - right * 2.0f + Vector3.up * 2.0f);
        Debug.Log("ROCK2 done");
        EditorApplication.Exit(0);
    }
}
