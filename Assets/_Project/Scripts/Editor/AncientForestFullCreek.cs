using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AncientForestFullCreek
{
    private const string Folder = "Assets/_Project/Scenes/Maps/AncientForest";
    private const string Name = "CreekWater_Full";

    [MenuItem("Tools/Ancient Forest/Preview Full Creek")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage() != null ||
            scene.path != Folder + "/AncientForest.unity")
            return;

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject sample = Array.Find(roots, item => item.name == "CreekWater_Test");
        Terrain terrain = Array.Find(Terrain.activeTerrains, item => item.gameObject.scene == scene);
        if (sample == null || !sample.TryGetComponent(out MeshRenderer source) ||
            source.sharedMaterial == null || terrain == null || terrain.terrainData == null ||
            terrain.transform.position != Vector3.zero || terrain.terrainData.size.x != 256f ||
            terrain.terrainData.size.z != 256f || Array.Exists(roots, item => item.name == Name))
        {
            EditorUtility.DisplayDialog("Ancient Forest", "请检查测试水面、地形或是否已生成完整溪流。", "确定");
            return;
        }

        const int sections = 129;
        var vertices = new Vector3[sections * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[(sections - 1) * 6];
        for (int i = 0; i < sections; i++)
        {
            float x = i * 2f;
            float center = 128f + 14f * Mathf.Sin(x / 34f);
            float bed = 0f;
            for (int offset = -6; offset <= 6; offset += 2)
                bed += terrain.SampleHeight(new Vector3(Mathf.Clamp(x + offset, 0f, 256f), 0f,
                    128f + 14f * Mathf.Sin(Mathf.Clamp(x + offset, 0f, 256f) / 34f)));
            float level = Mathf.Lerp(11.5f, bed / 7f + 4.6f,
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 32f, Mathf.Abs(x - 128f))));
            int vertex = i * 2;
            vertices[vertex] = new Vector3(x, level, center - 22f);
            vertices[vertex + 1] = new Vector3(x, level, center + 22f);
            uv[vertex] = new Vector2(x / 8f, 0f);
            uv[vertex + 1] = new Vector2(x / 8f, 1f);
            if (i == sections - 1) continue;
            int t = i * 6;
            triangles[t] = vertex;
            triangles[t + 1] = vertex + 1;
            triangles[t + 2] = vertex + 2;
            triangles[t + 3] = vertex + 2;
            triangles[t + 4] = vertex + 1;
            triangles[t + 5] = vertex + 3;
        }

        var mesh = new Mesh { name = Name, vertices = vertices, uv = uv, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + Name + ".asset"));

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Preview full creek");
        var creek = new GameObject(Name, typeof(MeshFilter), typeof(MeshRenderer));
        creek.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = creek.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Undo.RegisterCreatedObjectUndo(creek, "Create full creek");
        Undo.RecordObject(sample, "Hide test water");
        sample.SetActive(false);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = creek;
    }
}
