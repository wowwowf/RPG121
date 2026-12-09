using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestTreePlanting
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity";
    private const string PrefabFolder = "Assets/_Project/Prefabs/";
    private const string GroupName = "AncientForest_GeneratedTrees";
    private const int Seed = 27183;
    private const int TreeCount = 128;

    [MenuItem("Tools/Ancient Forest/Plant Trees (Seed 27183)")]
    private static void Plant()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请在编辑模式打开 AncientForest 场景。", "确定");
            return;
        }

        GameObject oak = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "AncientForest_Oak.prefab");
        GameObject pine = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "AncientForest_ScotsPine.prefab");
        Terrain terrain = Array.Find(Terrain.activeTerrains, item => item.gameObject.scene == scene);
        GameObject[] roots = scene.GetRootGameObjects();
        if (oak == null || pine == null || terrain == null || terrain.terrainData == null ||
            terrain.transform.position != Vector3.zero ||
            Mathf.Abs(terrain.terrainData.size.x - 256f) > 0.01f ||
            Mathf.Abs(terrain.terrainData.size.z - 256f) > 0.01f ||
            Array.Exists(roots, item => item.name == GroupName))
        {
            EditorUtility.DisplayDialog("Ancient Forest",
                "请检查两个树木预制件、地形位置和尺寸，或确认场景中是否已存在生成组。", "确定");
            return;
        }

        var samples = new List<Vector2>();
        foreach (GameObject item in roots)
        {
            if (item.name.IndexOf("oak", StringComparison.OrdinalIgnoreCase) >= 0 ||
                item.name.IndexOf("pine", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Vector3 position = item.transform.position;
                samples.Add(new Vector2(position.x, position.z));
            }
        }

        var random = new System.Random(Seed);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Plant Ancient Forest Trees");
        int planted = 0;
        try
        {
            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Create generated trees group");
            for (int attempt = 0; attempt < 6000 && planted < TreeCount; attempt++)
            {
                bool north = planted % 5 < 3;
                float x = 12f + 232f * (float)random.NextDouble();
                float z = (north ? 149f : 24f) + 91f * (float)random.NextDouble();
                var point = new Vector2(x, z);
                if (!CanPlant(point, samples, terrain.terrainData)) continue;

                bool isPine = random.NextDouble() < (north ? 0.82 : 0.12);
                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(isPine ? pine : oak, group.transform);
                tree.transform.position = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)), z);
                tree.transform.rotation = Quaternion.Euler(0f, 360f * (float)random.NextDouble(), 0f);
                float scale = (isPine ? 1.02f : 0.82f) + 0.35f * (float)random.NextDouble();
                tree.transform.localScale *= scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tree.transform);
                Undo.RegisterCreatedObjectUndo(tree, "Plant tree");
                if (isPine && tree.GetComponentInChildren<Collider>() == null)
                {
                    CapsuleCollider trunk = Undo.AddComponent<CapsuleCollider>(tree);
                    trunk.center = new Vector3(0f, 1.5f, 0f);
                    trunk.radius = 0.32f;
                    trunk.height = 3f;
                }

                samples.Add(point);
                planted++;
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

        EditorUtility.DisplayDialog("Ancient Forest", $"已生成 {planted} / {TreeCount} 棵树，种子 {Seed}。", "确定");
    }

    private static bool CanPlant(Vector2 point, List<Vector2> samples, TerrainData terrain)
    {
        float x = point.x;
        float z = point.y;
        float mainRouteX = 126f + 19f * Mathf.Sin((z - 22f) / 30f);
        float creekZ = 128f + 14f * Mathf.Sin(x / 34f);
        float branchZ = 87f + 0.31f * (x - 135f);
        if (Mathf.Abs(x - mainRouteX) < 12f || Mathf.Abs(z - creekZ) < 14f ||
            (z > 85f && z < 155f && Mathf.Abs(x - 128f) < 11f) ||
            (x > 123f && x < 182f && Mathf.Abs(z - branchZ) < 10f) ||
            (point - new Vector2(126f, 22f)).sqrMagnitude < 16f * 16f ||
            (point - new Vector2(138f, 232f)).sqrMagnitude < 19f * 19f ||
            terrain.GetSteepness(x / 256f, z / 256f) > 27f)
            return false;

        foreach (Vector2 sample in samples)
        {
            if ((point - sample).sqrMagnitude < 11f * 11f) return false;
        }

        return true;
    }
}
