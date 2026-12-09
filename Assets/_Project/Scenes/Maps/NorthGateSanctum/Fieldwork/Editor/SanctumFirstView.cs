using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class SanctumFirstView
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    private static readonly string FramedKey = "NorthGate.FirstGalleryView.v2." + Application.dataPath;

    static SanctumFirstView()
    {
        if (!Application.isBatchMode && !EditorPrefs.GetBool(FramedKey))
            EditorApplication.update += FrameGallery;
    }

    private static void FrameGallery()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var view = SceneView.lastActiveSceneView;
        if (!view) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;
        var player = GameObject.Find("TestPlayer");
        if (!player) return;
        var pivot = player.transform.position + new Vector3(2.1f, 1.8f, 9.4f);
        view.LookAtDirect(pivot, Quaternion.Euler(-2, 11, 0), 6.7f);
        view.Repaint();
        EditorPrefs.SetBool(FramedKey, true);
        EditorApplication.update -= FrameGallery;
        Debug.Log("NorthGate: opened playable gallery scene and framed the memorial.");
    }
}
