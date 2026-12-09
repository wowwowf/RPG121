using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RuinIdentify
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static string Out => "../../outputs/Chapter1/ruin-id";

    static Vector3 Ground(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return new Vector3(x, t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y + 0.06f, z);
    }

    static void Shot(string label, Vector3 foot, float yaw, float pitch, float distance, float height)
    {
        var camera = Camera.main;
        var look = Quaternion.Euler(pitch, yaw, 0);
        camera.transform.SetPositionAndRotation(foot + Quaternion.Euler(0, yaw, 0) * new Vector3(0, height, -distance), look);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(1600, 900, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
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
        var f = Ground(126.4f, 182.5f);
        Shot("00-all", f, -30f, -8f, 3.2f, 1.5f);

        string[] names =
        {
            "Roofless watch and broken arch", "Carved grey limestone", "Limestone memorial footing",
            "Rain polished flagstones", "Daylight register - old stone table", "Alder embedded in the chapel",
            "Weathered stone fragments"
        };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject target = null;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == names[i] && go.scene.IsValid() && go.GetComponentInChildren<Renderer>())
                { target = go; break; }
            if (target == null) { Debug.Log("IDENT missing " + names[i]); continue; }
            var rs = target.GetComponentsInChildren<Renderer>();
            var was = new bool[rs.Length];
            for (int k = 0; k < rs.Length; k++) { was[k] = rs[k].enabled; rs[k].enabled = false; }
            Shot("no-" + (i + 1), f, -30f, -8f, 3.2f, 1.5f);
            for (int k = 0; k < rs.Length; k++) rs[k].enabled = was[k];
            Debug.Log("IDENT " + (i + 1) + " = " + names[i] + " renderers=" + rs.Length);
        }
        Debug.Log("IDENTIFY done");
        EditorApplication.Exit(0);
    }
}
