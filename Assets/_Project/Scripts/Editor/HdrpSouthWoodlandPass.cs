using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

public static class HdrpSouthWoodlandPass
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string TreePath = "Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree/";
    const string TerrainPath = "Assets/_Project/HDRP/South woodland terrain.asset";
    const string RootName = "South woodland infill";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        if (GameObject.Find(RootName) || File.Exists(TerrainPath))
            throw new InvalidOperationException("A woodland pass already exists.");

        Capture(terrain, "before");
        var previous = terrain.terrainData;
        var terrainCollider = terrain.GetComponent<TerrainCollider>();
        var originalColliderData = terrainCollider.terrainData;
        var root = new GameObject(RootName);
        bool terrainCreated = false;
        try
        {
            var points = Plant(terrain, root.transform);
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(previous), TerrainPath))
                throw new IOException("Unable to copy the current terrain.");
            terrainCreated = true;
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
            int count = Paint(terrain, data, points);
            terrain.terrainData = data;
            terrainCollider.terrainData = data;
            terrain.Flush();
            Capture(terrain, "after");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unable to save the woodland scene.");
            Debug.Log($"SOUTH WOODLAND PASS: {points.Count} trees, {count} painted texels.");
        }
        catch
        {
            terrain.terrainData = previous;
            terrainCollider.terrainData = originalColliderData;
            Object.DestroyImmediate(root);
            if (terrainCreated)
                AssetDatabase.DeleteAsset(TerrainPath);
            throw;
        }
    }

    public static void FinishUnderstory()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var woodland = GameObject.Find(RootName).transform;
        if (woodland.Find("Fern clusters"))
            throw new InvalidOperationException("Fern clusters already exist.");

        var source = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
            .First(renderer => renderer.name.Contains("fern", StringComparison.OrdinalIgnoreCase)
                && renderer.enabled && renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh
                && renderer.sharedMaterials.All(material => material && material.shader.name.StartsWith("HDRP/"))
                && renderer.bounds.size.y > .12f && renderer.bounds.size.y < 1.2f);
        var mesh = source.GetComponent<MeshFilter>().sharedMesh;
        var root = new GameObject("Fern clusters");
        root.transform.SetParent(woodland, false);
        var random = new Random(341210);
        float Between(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        int total = 0;
        foreach (Transform tree in woodland)
        {
            if (tree == root.transform)
                continue;
            var cluster = new GameObject($"Understory at {tree.name}");
            cluster.transform.SetParent(root.transform, false);
            cluster.transform.position = tree.position;
            var renderers = new List<Renderer>();
            float heading = Between(0, 360);
            for (int index = 0; index < 3; index++)
            {
                float angle = (heading + Between(-40, 40)) * Mathf.Deg2Rad;
                float distance = 1.25f + index * Between(.85f, 1.2f);
                float x = tree.position.x + Mathf.Cos(angle) * distance;
                float z = tree.position.z + Mathf.Sin(angle) * distance;
                if (Mathf.Abs(x - RoadCenter(z)) < 5.8f || (x > 124 && x < 148 && Mathf.Abs(z - 50.5f) < 6f))
                    continue;
                var ground = Ground(terrain, x, z, 0);
                if (Physics.OverlapSphere(ground + Vector3.up * .38f, .35f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(collider => collider is not TerrainCollider))
                    continue;
                var plant = new GameObject("Fern");
                plant.transform.SetParent(cluster.transform, false);
                plant.transform.SetPositionAndRotation(ground, Quaternion.Euler(0, Between(0, 360), 0) * source.transform.rotation);
                plant.transform.localScale = source.transform.lossyScale * Between(.7f, 1.25f);
                plant.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = plant.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                plant.transform.position += Vector3.up * (ground.y - renderer.bounds.min.y - .03f);
                renderers.Add(renderer);
                total++;
            }
            if (renderers.Count == 0)
            {
                Object.DestroyImmediate(cluster);
                continue;
            }
            var lod = cluster.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.04f, renderers.ToArray()) });
            lod.RecalculateBounds();
        }
        Capture(terrain, "after");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the woodland understory.");
        Debug.Log($"SOUTH WOODLAND UNDERSTORY: {total} ferns.");
    }

    static List<Vector2> Plant(Terrain terrain, Transform root)
    {
        var random = new Random(301210);
        float Between(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        var occupied = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
            .Where(renderer => renderer.enabled && renderer.bounds.size.y > 4 &&
                 (renderer.name.Contains("trunk", StringComparison.OrdinalIgnoreCase) ||
                  renderer.name.Contains("tree", StringComparison.OrdinalIgnoreCase) ||
                  renderer.name.Contains("bark", StringComparison.OrdinalIgnoreCase)))
            .Select(renderer => new Vector2(renderer.bounds.center.x, renderer.bounds.center.z)).ToArray();
        var treeModels = new[] { "WoodlandTree_LOD0", "WoodlandTree_LOD1" }
            .Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(TreePath + name + ".fbx")).ToArray();
        var materials = new[] { "Woodland bark", "Woodland branches", "Woodland foliage" }
            .Select(name => AssetDatabase.LoadAssetAtPath<Material>(TreePath + name + ".mat")).ToArray();
        if (treeModels.Any(model => !model) || materials.Any(material => !material))
            throw new InvalidOperationException("Missing shared woodland assets.");

        Physics.SyncTransforms();
        var planted = new List<Vector2>();
        // Sweep both sides from the south entrance to the bridge approach.
        for (int band = 0; band < 5; band++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int count = 0;
                for (int attempt = 0; attempt < 92 && count < 4; attempt++)
                {
                    float z = 14 + band * 18 + Between(0, 18);
                    float x = RoadCenter(z) + side * Between(8, 36);
                    if (z > 88 && Mathf.Abs(x - 128) < 14)
                        continue;
                    if (x > 124 && x < 148 && Mathf.Abs(z - 50.5f) < 6)
                        continue;

                    var point = new Vector2(x, z);
                    if (planted.Any(other => (other - point).sqrMagnitude < 46) ||
                        occupied.Any(other => (other - point).sqrMagnitude < 23))
                        continue;

                    var position = Ground(terrain, x, z, 0);
                    var local = position - terrain.transform.position;
                    var data = terrain.terrainData;
                    if (local.x < 1 || local.z < 1 || local.x >= data.size.x - 1 || local.z >= data.size.z - 1 ||
                        position.y < 12f || data.GetSteepness(local.x / data.size.x, local.z / data.size.z) > 28)
                        continue;
                    if (Physics.OverlapSphere(position + Vector3.up * 1.4f, 1.15f, ~0, QueryTriggerInteraction.Ignore)
                        .Any(collider => collider is not TerrainCollider))
                        continue;

                    var tree = new GameObject($"Woodland tree {planted.Count + 1:00}");
                    tree.transform.SetParent(root, false);
                    tree.transform.SetPositionAndRotation(position - Vector3.up * .12f, Quaternion.Euler(0, Between(0, 360), 0));
                    var levels = new Renderer[2][];
                    for (int level = 0; level < levels.Length; level++)
                    {
                        var model = (GameObject)PrefabUtility.InstantiatePrefab(treeModels[level], tree.transform);
                        levels[level] = model.GetComponentsInChildren<Renderer>();
                        foreach (var renderer in levels[level])
                        {
                            renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                            {
                                string name = material ? material.name.ToLowerInvariant() : "";
                                return materials[name.Contains("leaves") ? 2 : name.Contains("branch") ? 1 : 0];
                            }).ToArray();
                            if (level == 1)
                                renderer.shadowCastingMode = ShadowCastingMode.Off;
                        }
                    }

                    var bounds = levels[0][0].bounds;
                    foreach (var renderer in levels[0])
                        bounds.Encapsulate(renderer.bounds);
                    float height = count == 0 ? Between(7, 9.5f) : Between(10, 15);
                    float scale = height / bounds.size.y;
                    tree.transform.localScale = Vector3.one * scale;
                    tree.transform.position += Vector3.up * ((position.y - .12f - bounds.min.y) * scale);
                    var group = tree.AddComponent<LODGroup>();
                    group.SetLODs(new[] { new LOD(.19f, levels[0]), new LOD(.025f, levels[1]) });
                    group.RecalculateBounds();
                    var trunk = tree.AddComponent<CapsuleCollider>();
                    trunk.radius = .3f / scale;
                    trunk.height = 3f / scale;
                    trunk.center = new Vector3(0, (position.y + 1.4f - tree.transform.position.y) / scale, 0);
                    planted.Add(point);
                    count++;
                }
            }
        }
        if (planted.Count < 24)
            throw new InvalidOperationException($"Only {planted.Count} suitable tree positions found.");
        return planted;
    }

    static int Paint(Terrain terrain, TerrainData data, List<Vector2> trees)
    {
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var paint = data.GetAlphamaps(0, 0, width, height);
        if (data.alphamapLayers < 4)
            throw new InvalidOperationException("The south forest terrain layers are missing.");
        int changed = 0;
        var origin = terrain.transform.position;
        for (int row = 0; row < height; row++)
        {
            float z = origin.z + row * data.size.z / (height - 1);
            if (z < 12 || z > 106)
                continue;
            for (int col = 0; col < width; col++)
            {
                float x = origin.x + col * data.size.x / (width - 1);
                float edge = Mathf.Abs(x - RoadCenter(z));
                if (edge < 4.3f || edge > 46 || (x > 124 && x < 148 && Mathf.Abs(z - 50.5f) < 5))
                    continue;
                var point = new Vector2(x, z);
                float distance = trees.Min(tree => (tree - point).sqrMagnitude);
                float woodland = 1 - Ramp(16, 130, distance);
                float texture = Mathf.PerlinNoise(x * .31f + 13, z * .27f + 31);
                float blend = woodland * Ramp(4.3f, 8, edge) * Ramp(12, 22, z) *
                    (1 - Ramp(94, 106, z)) * Mathf.Lerp(.35f, .74f, texture);
                if (blend < .025f)
                    continue;
                for (int layer = 0; layer < data.alphamapLayers; layer++)
                    paint[row, col, layer] *= 1 - blend;
                paint[row, col, 0] += blend * .09f;
                paint[row, col, 1] += blend * .13f;
                paint[row, col, 2] += blend * .19f;
                paint[row, col, 3] += blend * .59f;
                changed++;
            }
        }
        data.SetAlphamaps(0, 0, paint);
        return changed;
    }

    static float RoadCenter(float z) => 128 + Mathf.Sin((z - 100) * .065f) * 3.2f;
    static float Ramp(float start, float end, float value) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

    static Vector3 Ground(Terrain terrain, float x, float z, float eye) =>
        new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + eye, z);

    static void Capture(Terrain terrain, string stage)
    {
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        float fov = camera.fieldOfView;
        var active = RenderTexture.active;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        float northWeight = north.weight;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            target.Create();
            north.weight = 0;
            camera.fieldOfView = 58;
            Directory.CreateDirectory("verification");
            var request = new RenderPipeline.StandardRequest { destination = target };
            var views = new[]
            {
                (124f, 26f, 114f, 51f), (128f, 50f, 151f, 74f),
                (125f, 75f, 128f, 105f), (143f, 86f, 162f, 65f)
            };
            for (int index = 0; index < views.Length; index++)
            {
                var (x, z, targetX, targetZ) = views[index];
                var eye = Ground(terrain, x, z, 2.1f);
                camera.transform.SetPositionAndRotation(eye,
                    Quaternion.LookRotation(Ground(terrain, targetX, targetZ, 2.2f) - eye));
                for (int frame = 0; frame < 10; frame++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/south-woodland-{stage}-{index + 1}.png", image.EncodeToPNG());
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            north.weight = northWeight;
            RenderTexture.active = active;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }
}

