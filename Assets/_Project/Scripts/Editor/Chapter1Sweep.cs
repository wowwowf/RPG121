using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Photo survey of the creek bank: eight eye-level views on a ring, all looking inward.
///
/// Every complaint so far comes from this patch and none of them can be tied to an
/// object by name, so the patch gets surveyed the way a person would walk it - standing
/// height, flat light - and the offending shapes get located on the pictures first.
///
/// Run: -executeMethod Chapter1Sweep.Run
/// Writes: outputs/Chapter1/sweep/{0..7}.png
/// </summary>
public static class Chapter1Sweep
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/sweep/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.45f);

        var camGo = new GameObject("SWEEP_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;

        var rt = new RenderTexture(520, 320, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        // The patch: creek bank around the alder foot and the hut approach.
        var centre = new Vector3(127f, 20.5f, 182f);
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI * 0.25f;
            var eye = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 9f;
            eye.y = 22.2f;
            var aim = centre + new Vector3(-Mathf.Cos(a), -0.6f, -Mathf.Sin(a)) * 2f;
            aim.y = 20.6f;
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation(aim - eye, Vector3.up);
            Shoot(dir, k.ToString(), cam, rt);
            Debug.Log($"SWEEP {k} eye={eye:F1} heading={Quaternion.LookRotation(aim - eye, Vector3.up).eulerAngles.y:F0}");
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;
        Debug.Log("SWEEP done");
        EditorApplication.Exit(0);
    }

    static void Shoot(string dir, string name, Camera cam, RenderTexture rt)
    {
        var prior = RenderTexture.active;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prior;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
