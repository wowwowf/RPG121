using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PaleTest
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/pale";

    static void Snap(string label)
    {
        var t = Terrain.activeTerrain;
        float y = t.SampleHeight(new Vector3(128f, 0f, 138f)) + t.transform.position.y + 1.62f;
        var camera = Camera.main;
        camera.transform.SetPositionAndRotation(new Vector3(128f, y, 132.6f), Quaternion.Euler(-2f, 0f, 0f));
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
        Snap("all");
        string[] names = { "Root apron beneath the alder", "Weathered stone fragments", "CreekWater_Full", "Rain pools in worn track", "AncientForest_GeneratedRiverRocks" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject target = null;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == names[i] && go.scene.IsValid() && go.GetComponentInChildren<Renderer>()) { target = go; break; }
            if (!target) { Debug.Log("PALE missing " + names[i]); continue; }
            var rs = target.GetComponentsInChildren<Renderer>(true);
            var was = new bool[rs.Length];
            for (int k = 0; k < rs.Length; k++) { was[k] = rs[k].enabled; rs[k].enabled = false; }
            Snap("no-" + (i + 1));
            for (int k = 0; k < rs.Length; k++) rs[k].enabled = was[k];
            Debug.Log("PALE " + (i + 1) + " " + names[i] + " n=" + rs.Length);
        }
        EditorApplication.Exit(0);
    }
}
