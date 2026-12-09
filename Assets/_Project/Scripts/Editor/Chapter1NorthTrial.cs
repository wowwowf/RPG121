using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Trial pass: switch off the masonry that stands three metres behind the hut and
/// render straight north from behind it. Nothing is saved - this is only to see
/// whether the ground and the sky open up there, which is the precondition for
/// putting a mountain on the horizon.
///
/// North is +Z in world space here: the bridge is at z 120, the hut at z 187, so the
/// whole chapter runs south to north. Earlier survey frames used the hut's local -Z,
/// which is 155 degrees off world north and looked at the wrong side entirely.
/// </summary>
public static class Chapter1NorthTrial
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/north";
    const int RW = 1280, RH = 720;

    static readonly string[] Candidates =
    {
        "Roofless watch and broken arch",
        "Watch gate masonry",
        "Daylight through broken ceiling",
        "Northern watch - broken gateway",
    };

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
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hutGo = GameObject.Find("Chapter1 StoneHut");
        if (!hutGo) { Debug.LogError("NORTH no hut"); EditorApplication.Exit(1); return; }
        var hut = hutGo.transform;
        Vector3 c = hut.position;

        float groundY = c.y;

        // control frames before anything is hidden
        Snap("a-before-eye", new Vector3(c.x, groundY + 1.70f, c.z + 6f), new Vector3(c.x, groundY + 2.00f, c.z + 70f));
        Snap("a-before-high", new Vector3(c.x, groundY + 26f, c.z + 40f), new Vector3(c.x, groundY + 2f, c.z - 4f));

        int hidden = 0;
        foreach (var rootGo in scene.GetRootGameObjects())
            foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
            {
                bool hit = false;
                foreach (var k in Candidates) if (tr.name == k) { hit = true; break; }
                if (!hit) continue;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var cc in tr.GetComponentsInChildren<Collider>(true)) cc.enabled = false;
                Debug.Log($"NORTH off {tr.name}");
                hidden++;
            }
        Debug.Log($"NORTH hidden={hidden}");

        Snap("b-after-eye", new Vector3(c.x, groundY + 1.70f, c.z + 6f), new Vector3(c.x, groundY + 2.00f, c.z + 70f));
        Snap("b-after-high", new Vector3(c.x, groundY + 26f, c.z + 40f), new Vector3(c.x, groundY + 2f, c.z - 4f));
        Snap("b-after-back", new Vector3(c.x + 2f, groundY + 1.70f, c.z + 14f), new Vector3(c.x, groundY + 2.2f, c.z - 2f));
        Snap("b-after-side", new Vector3(c.x + 16f, groundY + 3.0f, c.z + 6f), new Vector3(c.x, groundY + 2f, c.z + 2f));

        Debug.Log("NORTH done");
        EditorApplication.Exit(0);
    }
}
