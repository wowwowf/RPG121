using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class HdrpSouthShoulderSample
{
    private const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    private const string TerrainPath = "Assets/_Project/HDRP/South road shoulder sample terrain.asset";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var source = terrain.terrainData;
        Capture(terrain, "before");
        if (source.alphamapLayers < 4 || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), TerrainPath))
            throw new InvalidOperationException("Unable to create south shoulder terrain copy.");

        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = data.GetAlphamaps(0, 0, width, height);
        int changed = 0;
        for (int row = 0; row < height; row++)
        {
            float z = terrain.transform.position.z + row * data.size.z / (height - 1);
            float extent = Ramp(58, 64, z) * (1 - Ramp(84, 91, z));
            if (extent <= 0)
                continue;

            float roadX = 128 + Mathf.Sin((z - 100) * .065f) * 3.2f;
            for (int col = 0; col < width; col++)
            {
                float x = terrain.transform.position.x + col * data.size.x / (width - 1);
                float offset = Mathf.Abs(x - roadX);
                float edge = 3.4f + Mathf.PerlinNoise(x * .22f, z * .22f) * 2.4f;
                float band = Ramp(3.4f, edge + 1.1f, offset) * (1 - Ramp(9, 15, offset));
                float cluster = Ramp(.36f, .72f, Mathf.PerlinNoise(x * .27f + 16, z * .24f));
                float blend = extent * band * cluster * .62f;
                if (blend < .025f)
                    continue;

                for (int layer = 0; layer < data.alphamapLayers; layer++)
                    weights[row, col, layer] *= 1 - blend;

                // Retain the existing terrain layer order: grass, soil, moss, litter.
                weights[row, col, 0] += blend * .13f;
                weights[row, col, 1] += blend * .25f;
                weights[row, col, 2] += blend * .14f;
                weights[row, col, 3] += blend * .48f;
                changed++;
            }
        }

        if (changed == 0)
            throw new InvalidOperationException("No shoulder texels were changed.");
        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
        Capture(terrain, "after");
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the shoulder sample scene.");
        Debug.Log($"SOUTH SHOULDER SAMPLE: {changed} changed texels; existing layers and heightmap retained.");
    }

    public static void CompareShadowDistance()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var shadowSettings = new System.Collections.Generic.List<(UnityEngine.Rendering.HighDefinition.HDShadowSettings setting, float distance)>();
        foreach (var volume in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude))
            if (volume.sharedProfile != null && volume.profile.TryGet(out UnityEngine.Rendering.HighDefinition.HDShadowSettings settings) && settings.maxShadowDistance.overrideState)
                shadowSettings.Add((settings, settings.maxShadowDistance.value));
        if (shadowSettings.Count == 0) throw new InvalidOperationException("No overridden shadow distances in scene volumes.");
        var camera = Camera.main;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var target = new RenderTexture(1920, 1080, 24);
        target.Create();
        try
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            var rows = new System.Collections.Generic.List<string>
            {
                $"1080p synchronized HDRP render and GPU readback, not standalone FPS; {SystemInfo.graphicsDeviceName}"
            };
            Vector3 Ground(float x, float z, float eye) =>
                new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + eye, z);
            void Render()
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
                var readback = AsyncGPUReadback.Request(target, 0);
                readback.WaitForCompletion();
                if (readback.hasError)
                    throw new InvalidOperationException("GPU readback failed.");
            }

            foreach (int z in new[] { 68, 125, 170 })
            {
                north.weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(90, 158, z));
                var eye = z == 125 ? new Vector3(128, 17.2f, 125) : Ground(128, z, 1.8f);
                var look = z == 125 ? new Vector3(128, 17, 154) : Ground(128, z + 17, 1.2f);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                camera.fieldOfView = 58;
                for (int pass = 0; pass < 4; pass++)
                {
                    bool baseline = pass == 0 || pass == 3;
                    string distance = baseline ? "base" : "70";
                    foreach (var entry in shadowSettings)
                        entry.setting.maxShadowDistance.value = baseline ? entry.distance : Mathf.Min(70, entry.distance);
                    for (int frame = 0; frame < 8; frame++)
                        Render();
                    var samples = new double[16];
                    for (int frame = 0; frame < samples.Length; frame++)
                    {
                        var clock = System.Diagnostics.Stopwatch.StartNew();
                        Render();
                        samples[frame] = clock.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(samples);
                    rows.Add($"z={z} pass={pass + 1} shadow={distance} median={samples[8]:F2}ms p95={samples[15]:F2}ms");
                    if (pass > 1)
                        continue;
                    RenderTexture.active = target;
                    var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes($"verification/forest-shadow-{z}-{distance}.png", image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    RenderTexture.active = null;
                }
            }
            File.WriteAllLines("verification/forest-shadow-ab.txt", rows);
        }
        finally
        {
            foreach (var entry in shadowSettings) entry.setting.maxShadowDistance.value = entry.distance;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    private static float Ramp(float start, float end, float value)
    {
        return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));
    }

    private static void Capture(Terrain terrain, string stage)
    {
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        var fov = camera.fieldOfView;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var weight = north.weight;
        var active = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            Vector3 Ground(float x, float z, float eye) =>
                new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + eye, z);
            north.weight = 0;
            camera.fieldOfView = 58;
            target.Create();
            Directory.CreateDirectory("verification");
            var request = new RenderPipeline.StandardRequest { destination = target };
            for (int view = 0; view < 2; view++)
            {
                var eye = view == 0 ? Ground(125, 75, 1.8f) : Ground(126, 68, 1.7f);
                var look = view == 0 ? Ground(128, 94, 1.1f) : Ground(122, 73, .1f);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int frame = 0; frame < 10; frame++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/south-shoulder-{stage}-{view}.png", image.EncodeToPNG());
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            north.weight = weight;
            RenderTexture.active = active;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
