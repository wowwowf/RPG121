using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Eye-level A/B on the creek bank: the same three views with and without the
/// "Roots following the bank" props, under flat daylight so the shapes read.
///
/// The mug shots say these are thin, flat, scanned root plates lying at or just above
/// the water line - which is what the stray dark boards in the player's screenshots
/// look like from a low camera. This run settles it by sight rather than by name.
///
/// Run: -executeMethod Chapter1RootCheck.Run
/// Writes: outputs/Chapter1/rootcheck/{all|noroot}-{0,1,2}.png
/// </summary>
public static class Chapter1RootCheck
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/rootcheck/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var priorAmbient = RenderSettings.ambientLight;
        var priorMode = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.40f, 0.43f);

        var camGo = new GameObject("ROOT_CAM");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = true;
        cam.orthographic = false;
        cam.fieldOfView = 50f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;

        var rt = new RenderTexture(560, 340, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        Vector3[] eyes = { new Vector3(129f, 21.6f, 190f), new Vector3(123.5f, 21.4f, 175f), new Vector3(131f, 21.3f, 193f) };
        Vector3[] aims = { new Vector3(126f, 20.2f, 184f), new Vector3(128f, 20.2f, 169f), new Vector3(126f, 20.3f, 197f) };

        for (int k = 0; k < eyes.Length; k++)
        {
            cam.transform.position = eyes[k];
            cam.transform.rotation = Quaternion.LookRotation(aims[k] - eyes[k], Vector3.up);
            Shoot(dir, $"all-{k}", cam, rt);
        }

        // Switch off the whole root-plate group and shoot the identical three views.
        var group = GameObject.Find("Roots following the bank");
        int off = 0;
        if (group)
        {
            foreach (var t in group.GetComponentsInChildren<Transform>(true))
            {
                if (!t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(false);
                off++;
            }
        }
        Debug.Log($"ROOTCHECK group={(group ? group.name : "MISSING")} disabled={off}");

        for (int k = 0; k < eyes.Length; k++)
        {
            cam.transform.position = eyes[k];
            cam.transform.rotation = Quaternion.LookRotation(aims[k] - eyes[k], Vector3.up);
            Shoot(dir, $"noroot-{k}", cam, rt);
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(rt);
        RenderSettings.ambientMode = priorMode;
        RenderSettings.ambientLight = priorAmbient;

        Debug.Log("ROOTCHECK done");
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
