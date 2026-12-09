using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestFernPlanting
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity";
    private const string PrefabPath = "Assets/_Project/Prefabs/AncientForest_LadyFern.prefab";
    private const string GroupName = "AncientForest_GeneratedFerns";
    private const int Seed = 45127;
    private const int TargetCount = 240;

    [MenuItem("Tools/Ancient Forest/Plant Ferns (Seed 45127)")]
    private static void Plant()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请先在编辑模式打开 AncientForest。", "确定");
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject trees = Array.Find(roots, item => item.name == "AncientForest_MixedTrees" && item.activeSelf);
        GameObject fern = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Terrain terrain = Array.Find(Terrain.activeTerrains, item => item.gameObject.scene == scene);
        if (fern == null || trees == null || trees.transform.childCount == 0 || terrain == null ||
            terrain.terrainData == null || terrain.transform.position != Vector3.zero ||
            Mathf.Abs(terrain.terrainData.size.x - 256f) > 0.01f ||
            Mathf.Abs(terrain.terrainData.size.z - 256f) > 0.01f ||
            Array.Exists(roots, item => item.name == GroupName))
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请检查蕨类预制件、混合树林、地形尺寸或已有蕨类生成组。", "确定");
            return;
        }

        var random = new System.Random(Seed);
        var positions = new List<Vector2>();
        var trunks = new List<Vector2>();
        foreach (Transform tree in trees.transform)
            trunks.Add(new Vector2(tree.position.x, tree.position.z));

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Plant Ancient Forest Ferns");
        try
        {
            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Create fern group");
            for (int patch = 0; patch < 250 && positions.Count < TargetCount; patch++)
            {
                Vector2 trunk = trunks[random.Next(trunks.Count)];
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                Vector2 center = trunk + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                    (3f + 5f * (float)random.NextDouble());
                int patchSize = random.Next(3, 8);
                for (int i = 0; i < patchSize && positions.Count < TargetCount; i++)
                {
                    Vector2 point = center + new Vector2((float)random.NextDouble() - 0.5f,
                        (float)random.NextDouble() - 0.5f) * 5f;
                    if (!CanPlant(point, terrain.terrainData, trunks, positions)) continue;

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(fern, group.transform);
                    Vector3 ground = new Vector3(point.x, 0f, point.y);
                    ground.y = terrain.SampleHeight(ground);
                    instance.transform.SetPositionAndRotation(ground,
                        Quaternion.Euler(0f, 360f * (float)random.NextDouble(), 0f));
                    instance.transform.localScale *= 0.65f + 0.55f * (float)random.NextDouble();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    Undo.RegisterCreatedObjectUndo(instance, "Plant fern");
                    positions.Add(point);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = group;
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }

        EditorUtility.DisplayDialog("Ancient Forest", $"已生成 {positions.Count} 株蕨类。", "确定");
    }

    private static bool CanPlant(Vector2 point, TerrainData terrain, List<Vector2> trunks, List<Vector2> ferns)
    {
        float x = point.x;
        float z = point.y;
        float route = 126f + 19f * Mathf.Sin((z - 22f) / 30f);
        float creek = 128f + 14f * Mathf.Sin(x / 34f);
        float branch = 87f + 0.31f * (x - 135f);
        if (x < 5f || x > 251f || z < 8f || z > 248f ||
            Mathf.Abs(x - route) < 4.5f || Mathf.Abs(z - creek) < 6f ||
            (z > 89f && z < 151f && Mathf.Abs(x - 128f) < 7f) ||
            (x > 123f && x < 182f && Mathf.Abs(z - branch) < 6f) ||
            (point - new Vector2(126f, 22f)).sqrMagnitude < 81f ||
            (point - new Vector2(138f, 232f)).sqrMagnitude < 144f ||
            terrain.GetSteepness(x / 256f, z / 256f) > 29f)
            return false;

        return !trunks.Exists(item => (point - item).sqrMagnitude < 1.3f * 1.3f) &&
            !ferns.Exists(item => (point - item).sqrMagnitude < 1.8f * 1.8f);
    }
}
