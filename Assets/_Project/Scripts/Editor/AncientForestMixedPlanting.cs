using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestMixedPlanting
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity";
    private const string PrefabFolder = "Assets/_Project/Prefabs/";
    private const string OriginalGroupName = "AncientForest_GeneratedTrees";
    private const string GroupName = "AncientForest_MixedTrees";
    private const int Seed = 62841;
    private const int TreeCount = 155;

    [MenuItem("Tools/Ancient Forest/Preview Mixed Forest (Seed 62841)")]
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
        GameObject original = Array.Find(roots, item => item.name == OriginalGroupName);
        try
        {
            if (original != null && original.activeSelf)
            {
                Undo.RecordObject(original, "Hide original planting");
                original.SetActive(false);
            }

            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Create generated trees group");
            for (int attempt = 0; attempt < 6000 && planted < TreeCount; attempt++)
            {
                float x = 8f + 240f * (float)random.NextDouble();
                float z = 12f + 232f * (float)random.NextDouble();
                var point = new Vector2(x, z);
                float grove = Mathf.PerlinNoise(8.7f + x / 32f, 4.2f + z / 32f);
                float density = Mathf.Lerp(0.10f, 0.95f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.33f, 0.68f, grove)));
                if (random.NextDouble() > density || !CanPlant(point, samples, terrain.terrainData, grove))
                    continue;

                float mix = Mathf.PerlinNoise(17.1f + x / 49f, 11.2f + z / 49f);
                float pineChance = Mathf.Clamp(0.5f + (mix - 0.5f) * 1.2f + (z - 128f) / 950f, 0.24f, 0.76f);
                bool isPine = random.NextDouble() < pineChance;
                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(isPine ? pine : oak, group.transform);
                tree.transform.position = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)), z);
                tree.transform.rotation = Quaternion.Euler(0f, 360f * (float)random.NextDouble(), 0f);
                float sizeRoll = (float)random.NextDouble();
                float scale = sizeRoll > 0.91f
                    ? Mathf.Lerp(1.27f, 1.58f, (float)random.NextDouble())
                    : Mathf.Lerp(0.62f, 1.25f, sizeRoll / 0.91f);
                if (isPine) scale *= 1.07f;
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

    private static bool CanPlant(Vector2 point, List<Vector2> samples, TerrainData terrain, float grove)
    {
        float x = point.x;
        float z = point.y;
        float mainRouteX = 126f + 19f * Mathf.Sin((z - 22f) / 30f);
        float creekZ = 128f + 14f * Mathf.Sin(x / 34f);
        float branchZ = 87f + 0.31f * (x - 135f);
        float trailMargin = 5f + 4f * Mathf.PerlinNoise(2.8f, z / 24f);
        float bankMargin = 5f + 5f * Mathf.PerlinNoise(x / 23f, 13.4f);
        if (Mathf.Abs(x - mainRouteX) < trailMargin || Mathf.Abs(z - creekZ) < bankMargin ||
            (z > 85f && z < 155f && Mathf.Abs(x - 128f) < 11f) ||
            (x > 123f && x < 182f && Mathf.Abs(z - branchZ) < 10f) ||
            (point - new Vector2(126f, 22f)).sqrMagnitude < 16f * 16f ||
            (point - new Vector2(138f, 232f)).sqrMagnitude < 19f * 19f ||
            terrain.GetSteepness(x / 256f, z / 256f) > 27f)
            return false;

        float spacing = Mathf.Lerp(10f, 5.5f, Mathf.InverseLerp(0.34f, 0.72f, grove));
        foreach (Vector2 sample in samples)
        {
            if ((point - sample).sqrMagnitude < spacing * spacing) return false;
        }

        return true;
    }
}
