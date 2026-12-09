using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Puts the fade component on the protagonist and proves it works: shoots him
/// clear, then drops a slab between him and the camera and shoots again. If the
/// alpha did not move, the image pair shows it and so does the log.
///
/// Run: -executeMethod Chapter1FadeApply.Run
/// </summary>
[InitializeOnLoad]
public static class Chapter1FadeApply
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/fade/";
    const string Key = "Chapter1FadeApply";
    const int RW = 960, RH = 540;

    static GameObject player;
    static ProtagonistVisibilityFade fade;
    static GameObject slab;
    static float t0;
    static int shots;
    static RenderTexture rt;

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);

        var model = GameObject.Find("TestPlayer");
        if (!model) { Debug.LogError("FADE no player"); EditorApplication.Exit(1); return; }
        var anim = model.GetComponentInChildren<Animator>();
        if (!anim) { Debug.LogError("FADE no animator"); EditorApplication.Exit(1); return; }

        var rig = anim.transform;
        var existing = rig.GetComponent<ProtagonistVisibilityFade>();
        if (!existing) existing = Undo.AddComponent<ProtagonistVisibilityFade>(rig.gameObject);
        if (!existing) { Debug.LogError("FADE could not add component"); EditorApplication.Exit(1); return; }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("FADE component attached and scene saved");

        SessionState.SetString(Key, "run");
        EditorApplication.EnterPlaymode();
    }

    static Chapter1FadeApply() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (SessionState.GetString(Key, "") != "run") return;
        if (!EditorApplication.isPlaying) return;

        try
        {
            if (!player)
            {
                player = GameObject.Find("TestPlayer");
                fade = player ? player.GetComponentInChildren<ProtagonistVisibilityFade>() : null;
                if (!fade) { Finish("no fade component"); return; }
                rt = new RenderTexture(RW, RH, 24);
                t0 = Time.time;
            }

            float t = Time.time - t0;

            if (t < 1.2f)
            {
                if (t > 0.9f && shots == 0) { Snap("a-clear"); shots = 1; }
                return;
            }

            if (slab == null)
            {
                // The real situation, reproduced with real behaviour: a wall goes up behind
                // him, CameraOrbit's own avoidance slams the camera into his back, and the
                // fade has to open a window through his shoulders. Nothing is frozen here -
                // if this shot works, wall-hugging in the hut works.
                var cam = Camera.main;
                if (!cam) { Finish("no camera"); return; }

                Vector3 chest = player.transform.position + Vector3.up * 1.15f;
                Vector3 back = (cam.transform.position - chest);
                back.y = 0f;
                if (back.sqrMagnitude < 0.01f) back = Vector3.back;
                back.Normalize();

                slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "FADE_PROBE_SLAB";
                slab.transform.position = chest + back * 1.35f;
                slab.transform.localScale = new Vector3(3.0f, 3.0f, 0.30f);
                slab.transform.rotation = Quaternion.LookRotation(back);

                // Warm sand, so "you can see the stone behind him through his back" is
                // legible in a dark night interior instead of being a black-on-black guess.
                var mat = slab.GetComponent<MeshRenderer>().material;
                mat.color = new Color(0.72f, 0.58f, 0.42f);
                mat.SetFloat("_Glossiness", 0.05f);

                Debug.Log($"FADE wall behind him at {slab.transform.position:F2} chest={chest:F2} cam={cam.transform.position:F2} camDist={Vector3.Distance(cam.transform.position, chest):F2}");
            }

            if (t > 2.4f && shots == 1)
            {
                // Same framing, fade off: this is what the player sees today - the man's
                // back fills the middle of the frame and whatever he stands in front of is
                // gone. Shot c opens the same view.
                fade.enabled = false;
                fade.ForceAlpha(1f);
                Snap("b-crammed-solid");
                shots = 2;
                return;
            }

            if (shots == 2)
            {
                // Hand control back, then give LateUpdate time to ramp the alpha. Snapping
                // in the same tick photographs alpha 1 - that was the first bug here - and
                // returning before the snap check stalled the whole run, the second one.
                if (t > 2.9f && !fade.enabled) fade.enabled = true;
                if (t > 3.4f) { Snap("c-crammed-faded"); shots = 3; }
                return;
            }

            if (t > 3.8f) Finish(null);
        }
        catch (System.Exception e) { Finish("exception " + e.Message); }
    }

    static void Snap(string label)
    {
        var cam = Camera.main;
        if (!cam) return;

        // Measure the camera-to-chest distance the component's trigger runs on, straight
        // from the transforms, so the number in the log cannot be a stale field.
        Vector3 chest = player.transform.position + Vector3.up * 1.15f;
        float gap = Vector3.Distance(cam.transform.position, chest);
        Debug.Log($"FADE snap {label} camPos={cam.transform.position:F2} euler={cam.transform.eulerAngles:F1} playerPos={player.transform.position:F2} gap={gap:F2} fadeDist={fade.Distance:F2}");

        var prior = RenderTexture.active;
        var priorTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, label + ".png"), tex.EncodeToPNG());
        cam.targetTexture = priorTarget;
        RenderTexture.active = prior;
        Object.DestroyImmediate(tex);
        Debug.Log($"FADE shot {label} gap={gap:F2} alpha={fade.Alpha:F2} blocked={fade.Blocked}");
    }

    static void Finish(string error)
    {
        SessionState.SetString(Key, "");
        if (slab) Object.DestroyImmediate(slab);
        if (rt) { rt.Release(); rt = null; }
        if (fade) Debug.Log($"FADE final alpha {fade.Alpha:F2}" + (error != null ? "  error: " + error : ""));
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
