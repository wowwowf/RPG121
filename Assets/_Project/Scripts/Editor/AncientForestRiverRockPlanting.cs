using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestRiverRockPlanting
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity";
    private const string PrefabPath = "Assets/_Project/Prefabs/AncientForest_RiverRock.prefab";
    private const string GroupName = "AncientForest_GeneratedRiverRocks";
    private const int Seed = 73921;

    [MenuItem("Tools/Ancient Forest/Place River Rocks (Seed 73921)")]
    private static void Place()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请先在编辑模式打开 AncientForest。", "确定");
            return;
        }

        GameObject rock = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Terrain terrain = Array.Find(Terrain.activeTerrains, item => item.gameObject.scene == scene);
        if (rock == null || terrain == null || terrain.terrainData == null ||
            terrain.transform.position != Vector3.zero ||
            Mathf.Abs(terrain.terrainData.size.x - 256f) > 0.01f ||
            Mathf.Abs(terrain.terrainData.size.z - 256f) > 0.01f ||
            Array.Exists(scene.GetRootGameObjects(), item => item.name == GroupName))
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请检查河石预制件、地形尺寸或已有的河石生成组。", "确定");
            return;
        }

        var random = new System.Random(Seed);
        var positions = new List<Vector2>();
        float[] clusterPositions = { 31f, 57f, 91f, 156f, 188f, 217f, 231f };
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Place Ancient Forest River Rocks");

        try
        {
            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Create river rock group");
            foreach (float clusterX in clusterPositions)
            {
                float bank = random.Next(2) == 0 ? -1f : 1f;
                int target = random.Next(3, 6);
                int placed = 0;
                for (int attempt = 0; attempt < 30 && placed < target; attempt++)
                {
                    float x = clusterX + 13f * ((float)random.NextDouble() - 0.5f);
                    float creekZ = 128f + 14f * Mathf.Sin(x / 34f);
                    float z = creekZ + bank * (5f + 8f * (float)random.NextDouble());
                    var point = new Vector2(x, z);
                    float routeX = 126f + 19f * Mathf.Sin((z - 22f) / 30f);
                    float branchZ = 87f + 0.31f * (x - 135f);
                    if (Mathf.Abs(x - routeX) < 8f || Mathf.Abs(x - 128f) < 14f ||
                        (x > 123f && x < 182f && Mathf.Abs(z - branchZ) < 7f) ||
                        positions.Exists(item => (point - item).sqrMagnitude < 2.5f * 2.5f))
                        continue;

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(rock, group.transform);
                    float scale = 0.45f + 0.7f * (float)random.NextDouble();
                    Vector3 normal = terrain.terrainData.GetInterpolatedNormal(x / 256f, z / 256f);
                    Vector3 ground = new Vector3(x, 0f, z);
                    ground.y = terrain.SampleHeight(ground);
                    Quaternion tilt = Quaternion.FromToRotation(Vector3.up, normal);
                    Quaternion spin = Quaternion.Euler(0f, 360f * (float)random.NextDouble(), 0f);
                    instance.transform.SetPositionAndRotation(ground - normal * (0.09f * scale), tilt * spin);
                    instance.transform.localScale *= scale;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    Undo.RegisterCreatedObjectUndo(instance, "Place river rock");
                    positions.Add(point);
                    placed++;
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

        EditorUtility.DisplayDialog("Ancient Forest", $"已布置 {positions.Count} 块河石。", "确定");
    }
}
