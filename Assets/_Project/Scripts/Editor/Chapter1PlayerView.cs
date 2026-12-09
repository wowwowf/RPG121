using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Renders the two frames that matter most for acceptance: the camera the player
/// actually starts with (CameraOrbit's own geometry, on the spawn point) and the
/// doorway as he walks up to it. Uses the component's serialised values so the shot
/// cannot drift away from what the game does.
/// </summary>
public static class Chapter1PlayerView
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/seclude";
    const int RW = 1280, RH = 720;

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
        EditorSceneManager.OpenScene(ScenePath);

        var spawn = GameObject.Find("PlayerSpawn");
        Vector3 p = spawn ? spawn.transform.position : new Vector3(128f, 21.59f, 177f);

        var orbit = Camera.main.GetComponent<RPG.Core.CameraOrbit>();
        float dist = 4.5f, pitch = 18f, pivotUp = 0.6f, yaw = 0f;
        if (orbit)
        {
            var so = new SerializedObject(orbit);
            dist = so.FindProperty("distance").floatValue;
            pitch = so.FindProperty("pitch").floatValue;
            pivotUp = so.FindProperty("pivotOffset").vector3Value.y;
            yaw = Camera.main.transform.eulerAngles.y;
        }
        Debug.Log($"PLAYERVIEW spawn={p} dist={dist} pitch={pitch} yaw={yaw}");

        Vector3 pivot = p + Vector3.up * pivotUp;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 cam = pivot + rot * Vector3.back * dist;

        Snap("v-spawn", cam, pivot);
        // the same camera geometry once he has walked to the doorway
        var door = GameObject.Find("Chapter1 door mark");
        if (door)
        {
            Vector3 d = door.transform.position;
            Vector3 stand = d + (d - new Vector3(124.8f, d.y, 186.9f)).normalized * -9f;
            Vector3 pv = stand + Vector3.up * pivotUp;
            Snap("v-door", pv + rot * Vector3.back * dist, pv);
        }

        Debug.Log("PLAYERVIEW done");
        EditorApplication.Exit(0);
    }
}
