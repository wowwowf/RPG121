using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestBridgeAssembly
{
    [MenuItem("Tools/Ancient Forest/Assemble Wooden Bridge")]
    private static void Assemble()
    {
        Scene scene = SceneManager.GetActiveScene();
        Transform module = Selection.activeTransform;
        Transform mount = module != null ? module.parent : null;
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null ||
            scene.path != "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity" ||
            mount == null || mount.name != "BridgeVisual" || mount.childCount != 1 ||
            mount.parent == null || mount.parent.name != "Bridge" ||
            module.gameObject.scene != scene || module.GetComponentInChildren<MeshRenderer>() == null)
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请在场景中选中 BridgeVisual 下唯一的木桥段。", "确定");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Assemble wooden bridge");
        Undo.RecordObject(module, "Position first bridge segment");
        module.localPosition = new Vector3(0f, 0f, -18f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(module);

        try
        {
            for (int i = 1; i < 10; i++)
            {
                GameObject segment = Object.Instantiate(module.gameObject, mount, false);
                Undo.RegisterCreatedObjectUndo(segment, "Create bridge segment");
                segment.name = $"BridgeSegment_{i + 1:00}";
                segment.transform.localPosition = new Vector3(0f, 0f, -18f + 4f * i);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = mount.gameObject;
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
