using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Stopwatch = System.Diagnostics.Stopwatch;
using Object = UnityEngine.Object;

public static class HdrpForestExitShadowDistanceTrial
{
    const string Scene = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Apply() => SaveLocalVolume("North exit local shadow budget",
        "North exit shadow budget", new Vector3(129, 23, 200), new Vector3(36, 24, 22), 10, 32);

    public static void ApplyAlderExit() => SaveLocalVolume("Alder exit local shadow budget",
        "Alder exit shadow budget", new Vector3(128, 23, 158), new Vector3(32, 25, 22), 8, 42);

    static void SaveLocalVolume(string name, string assetName, Vector3 position, Vector3 dimensions,
        float blendDistance, float shadowDistance)
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        string path = $"Assets/_Project/HDRP/{assetName}.asset";
        if (GameObject.Find(name) || File.Exists(path))
            throw new InvalidOperationException($"The shadow volume already exists: {name}.");

        var global = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = assetName;
        AssetDatabase.CreateAsset(profile, path);
        var shadows = profile.Add<HDShadowSettings>(false);
        shadows.maxShadowDistance.Override(shadowDistance);
        AssetDatabase.AddObjectToAsset(shadows, profile);
        EditorUtility.SetDirty(profile);

        var local = new GameObject(name);
        local.layer = global.gameObject.layer;
        local.transform.position = position;
        var bounds = local.AddComponent<BoxCollider>();
        bounds.isTrigger = true;
        bounds.size = dimensions;
        var volume = local.AddComponent<Volume>();
        volume.isGlobal = false;
        volume.priority = global.priority + 5;
        volume.blendDistance = blendDistance;
        volume.weight = 1;
        volume.sharedProfile = profile;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save local shadow budget.");
        Debug.Log($"ROUTE LOCAL SHADOW: {name}, {shadowDistance}m distance blended over {blendDistance}m.");
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(Scene);
        var camera = Camera.main;
        var terrain = Terrain.activeTerrain;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        if (!north.profile.TryGet<HDShadowSettings>(out var shadowDistance))
            throw new InvalidOperationException("North volume has no shadow override.");
        float originalDistance = shadowDistance.maxShadowDistance.value;
        var target = new RenderTexture(1920, 1080, 24);
        target.Create();
        var request = new RenderPipeline.StandardRequest { destination = target };
        var lines = new List<string> { "1080p comparative render + readback; isolated toggles and no scene save." };
        var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude)
            .Where(filter => filter.sharedMesh && filter.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled)
            .ToArray();
        Vector3 Eye(float x, float z, float height) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + height, z);

        void Restore()
        {
            shadowDistance.maxShadowDistance.value = originalDistance;
        }

        void Render()
        {
            RenderPipeline.SubmitRenderRequest(camera, request);
            var read = AsyncGPUReadback.Request(target, 0);
            read.WaitForCompletion();
            if (read.hasError)
                throw new InvalidOperationException("GPU readback failed.");
        }

        try
        {
            camera.fieldOfView = 58;
            north.weight = 1;
            var views = new[] { (129f, 193f, 126f, 178f), (129f, 188f, 124f, 168f) };
            int index = 0;
            foreach (var (x, z, lookX, lookZ) in views)
            {
                index++;
                var position = Eye(x, z, 2.7f);
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Eye(lookX, lookZ, 1.9f) - position));
                var planes = GeometryUtility.CalculateFrustumPlanes(camera);
                var visible = filters.Where(f => GeometryUtility.TestPlanesAABB(planes, f.GetComponent<MeshRenderer>().bounds)).ToArray();
                lines.Add($"View {index} potential visible meshes {visible.Length}; largest candidates (before LOD culling)");
                foreach (var f in visible.OrderByDescending(f => f.sharedMesh.vertexCount).Take(22))
                {
                    var renderer = f.GetComponent<MeshRenderer>();
                    string lod = f.GetComponentInParent<LODGroup>() ? "LOD" : "-";
                    lines.Add($"  {f.sharedMesh.vertexCount} verts {lod} {f.name} center={renderer.bounds.center:F1} size={renderer.bounds.size:F1}");
                }

                foreach (string mode in new[] { "base", "shadow45", "shadow38", "shadow32", "shadow38-repeat", "base-repeat" })
                {
                    Restore();
                    if (mode.StartsWith("shadow", StringComparison.Ordinal))
                        shadowDistance.maxShadowDistance.value = int.Parse(mode.Substring(6, 2));
                    for (int warmup = 0; warmup < 9; warmup++)
                        Render();
                    var samples = new double[14];
                    for (int sample = 0; sample < samples.Length; sample++)
                    {
                        var timer = Stopwatch.StartNew();
                        Render();
                        samples[sample] = timer.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(samples);
                    lines.Add($"view={index} {mode} median={samples[7]:F2} ms");
                    if (mode == "base-repeat" || mode.EndsWith("repeat", StringComparison.Ordinal)) continue;
                    RenderTexture.active = target;
                    var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes($"verification/exit-distance-{index}-{mode}.jpg", image.EncodeToJPG(91));
                    Object.DestroyImmediate(image);
                    RenderTexture.active = null;
                }
            }
            File.WriteAllLines("verification/forest-exit-shadow-distance.txt", lines);
        }
        finally
        {
            Restore();
            target.Release();
            Object.DestroyImmediate(target);
        }
    }

    static bool IsBelow(Transform transform, string name)
    {
        for (var node = transform; node != null; node = node.parent)
            if (node.name == name)
                return true;
        return false;
    }
}



