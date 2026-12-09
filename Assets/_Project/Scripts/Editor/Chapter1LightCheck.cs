using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Confirms the scene's own lighting is back: prints the RenderSettings block as
/// loaded from disk and shoots the same eye-level frame the game camera had, so the
/// picture can be compared with the one taken while the settings were broken.
///
/// Run: -executeMethod Chapter1LightCheck.Run
/// Writes: outputs/Chapter1/light/restored.png, flat.png (same frame, flat ambient)
/// </summary>
public static class Chapter1LightCheck
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/light/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var s = RenderSettings.ambientMode;
        Debug.Log($"LIGHT loaded mode={s} sky={RenderSettings.ambientSkyColor} equator={RenderSettings.ambientEquatorColor} ground={RenderSettings.ambientGroundColor} intensity={RenderSettings.ambientIntensity} fog={RenderSettings.fog}");

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var go = new GameObject("LIGHTCHECK_CAM");
        var cam = go.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 54f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 900f;
        cam.transform.position = new Vector3(128.40f, 21.84f, 172.73f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.11f, 0.99f), Vector3.up);

        var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
        Shoot(dir, "restored", cam, rt);

        var priorMode = RenderSettings.ambientMode;
        var priorSky = RenderSettings.ambientSkyColor;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.39f);
        Shoot(dir, "flat", cam, rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientSkyColor = priorSky;

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(rt);
        Debug.Log("LIGHT done");
        EditorApplication.Exit(0);
    }

    static void Shoot(string dir, string name, Camera cam, RenderTexture rt)
    {
        var prior = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prior;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log($"LIGHT wrote {name}.png");
    }
}
