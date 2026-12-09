using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RuinShots
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../outputs/Chapter1/ruin";

    // Derived from the hut's own transform, so the shots follow the building when
    // it is moved or rebuilt instead of aiming at empty ground a metre away.
    static Transform hut;

    static Vector3 Local(float x, float y, float z)
    {
        return hut.TransformPoint(new Vector3(x, y, z));
    }

    // 1280x720 by default: the contact sheets are read at a glance, and the full
    // 1920 frames are only worth rendering once a pass is signed off.
    static int RW = 1280, RH = 720;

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
        var go = GameObject.Find("Chapter1 StoneHut");
        if (!go) { Debug.LogError("SHOTS no hut"); EditorApplication.Exit(1); return; }
        hut = go.transform;

        var mark = GameObject.Find("Chapter1 door mark");
        Vector3 door = mark ? mark.transform.position : Local(-0.90f, 0f, 2.35f);
        Vector3 table = Local(0.10f, 0f, -0.20f);
        // the door sits on the side of the hut that faces away from its centre
        Vector3 out3 = (door - hut.position); out3.y = 0f; out3.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, out3).normalized;
        Debug.Log($"SHOTS hut={hut.position} door={door} out={out3} table={table}");

        Snap("a-approach", door + out3 * 11.0f - side * 3.6f + Vector3.up * 1.65f, door + Vector3.up * 1.30f);
        Snap("b-door", door + out3 * 4.6f + Vector3.up * 1.60f, door + Vector3.up * 1.15f);
        // from inside the doorway, so the shot shows the room the player walks into
        Snap("c-table", door - out3 * 2.55f + Vector3.up * 1.50f, table + Vector3.up * 1.00f);
        // the whole room read from the back corner towards the door
        Snap("e-room", Local(-2.05f, 1.72f, -1.75f), Local(1.40f, 1.05f, 1.60f));
        Snap("d-outside", Local(-8.60f, 2.85f, 9.20f), Local(0f, 1.20f, 0f));
        // roof: the corbelled courses are the whole point of this pass, so they get
        // a three-quarter view from above and a look straight down the skylight
        Snap("g-roof", Local(-7.20f, 8.20f, 12.60f), Local(0f, 3.30f, 0f));
        Snap("h-skylight", Local(0.10f, 11.40f, 3.80f), Local(0.10f, 4.10f, -0.20f));

        // four walls from the middle of the room: the quickest way to see what poked
        // through the walls when the footprint grew
        string[] walls = { "east", "west", "door", "back" };
        Vector3[] lookAt = { new Vector3(2.90f, 1.55f, 0f), new Vector3(-2.90f, 1.55f, 0f),
                             new Vector3(0f, 1.55f, 2.90f), new Vector3(0f, 1.55f, -2.90f) };
        for (int i = 0; i < walls.Length; i++)
            Snap("f-room-" + walls[i], Local(0f, 1.60f, 0f), Local(lookAt[i].x, lookAt[i].y, lookAt[i].z));
        Debug.Log("RUINSHOTS done");
        EditorApplication.Exit(0);
    }
}
