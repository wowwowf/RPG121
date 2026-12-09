using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Looks at the two hollow boles and the alder from the inside, to check which of them
/// is the black shell the player ends up standing in.
///
/// Run: -executeMethod Chapter1BoleViews.Run
/// Writes: outputs/Chapter1/bole/{0..5}.png
/// </summary>
public static class Chapter1BoleViews
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/bole/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);

        foreach (var n in new[] { "Hollow bole east", "Hollow bole west", "Alder", "Alder embedded in the chapel" })
        {
            var go = GameObject.Find(n);
            if (!go) { Debug.Log($"BOLE {n} not found"); continue; }
            var rs = go.GetComponentsInChildren<Renderer>(true);
            string info = "";
            foreach (var r in rs) info += $"\n    {r.name} enabled={r.enabled} active={r.gameObject.activeInHierarchy} bounds.center={r.bounds.center:F1} size={r.bounds.size:F1} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")}";
            Debug.Log($"BOLE {n} at {go.transform.position:F1} lossyScale={go.transform.lossyScale:F2} renderers={rs.Length}{info}");
        }

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);

        var go2 = new GameObject("BOLE_CAM");
        var cam = go2.AddComponent<Camera>();
        cam.enabled = true;
        cam.fieldOfView = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;

        var rt = new RenderTexture(800, 480, 24, RenderTextureFormat.ARGB32);

        // Standing inside the hollow bole cluster, four headings.
        Vector3 inside = new Vector3(125f, 20.2f, 150f);
        for (int k = 0; k < 4; k++)
        {
            float a = k * 90f * Mathf.Deg2Rad;
            var dirV = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            cam.transform.position = inside;
            cam.transform.rotation = Quaternion.LookRotation(dirV, Vector3.up);
            Shoot(dir, k.ToString(), cam, rt);
            Debug.Log($"BOLE shot {k} from {inside} heading={a * Mathf.Rad2Deg:F0}");
        }

        // Two more: the alder landmark from the south, and the chapel alder.
        cam.transform.position = new Vector3(127.7f, 21.5f, 168f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.1f, -1f), Vector3.up);
        Shoot(dir, "4-alder-from-south", cam, rt);

        cam.transform.position = new Vector3(136.5f, 27f, 184f);
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.05f, 1f), Vector3.up);
        Shoot(dir, "5-chapel-alder", cam, rt);

        Object.DestroyImmediate(go2);
        Object.DestroyImmediate(rt);
        Debug.Log("BOLE done");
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
    }
}
