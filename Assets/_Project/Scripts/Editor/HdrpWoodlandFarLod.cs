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

public static class HdrpWoodlandFarLod
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Folder = "Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree";
    const string NearAsset = Folder + "/WoodlandTree_LOD1.fbx";
    const string FarAsset = Folder + "/WoodlandTree_LOD2.fbx";

    public static void Preview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Capture("before");
        int changed = Install();
        Capture("after");
        Debug.Log($"WOODLAND FAR LOD PREVIEW: {changed} tree groups; scene not saved.");
    }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        int changed = Install();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save woodland far LODs.");
        Debug.Log($"WOODLAND FAR LOD APPLIED: {changed} tree groups.");
    }

    public static void PreviewUnderstory()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Capture("understory-before");
        int changed = TuneUnderstory();
        Capture("understory-after");
        Debug.Log($"UNDERSTORY DISTANCE PREVIEW: {changed} short standalone plants. Scene not saved.");
    }

    public static void PreviewAlderRange()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var landmark = GameObject.Find("Alder v02 - natural arch").GetComponent<LODGroup>();
        var levels = landmark.GetLODs();
        if (levels.Length != 2)
            throw new InvalidOperationException("Unexpected ancient alder LOD layout.");
        Capture("alder-range-before", true);
        levels[0].screenRelativeTransitionHeight = .82f;
        landmark.SetLODs(levels);
        Capture("alder-range-after", true);
        Debug.Log("ALDER RANGE PREVIEW: same near mesh, earlier medium selection; scene not saved.");
    }

    public static void ApplyAlderRange()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var landmark = GameObject.Find("Alder v02 - natural arch").GetComponent<LODGroup>();
        var levels = landmark.GetLODs();
        if (levels.Length != 2 || Mathf.Abs(levels[0].screenRelativeTransitionHeight - .16f) > .01f)
            throw new InvalidOperationException("Unexpected ancient alder LOD layout.");
        levels[0].screenRelativeTransitionHeight = .82f;
        landmark.SetLODs(levels);
        EditorUtility.SetDirty(landmark);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the alder range.");
        Debug.Log("ALDER RANGE applied: 0.82 transition; collision and near mesh retained.");
    }

    public static void PreviewNorthFog()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        if (!north.profile.TryGet<Fog>(out var fog))
            throw new InvalidOperationException("North fog profile missing.");
        float original = fog.volumetricFogBudget;
        Capture("north-fog-before", true);
        fog.volumetricFogBudget = .12f;
        Capture("north-fog-after", true);
        fog.volumetricFogBudget = original;
        Capture("north-fog-repeat", true);
        Debug.Log($"NORTH FOG TRIAL initial budget {original:F2}; scene not saved.");
    }

    public static void PreviewExitCascades()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var local = GameObject.Find("North exit local shadow budget").GetComponent<Volume>();
        if (!local.profile.TryGet<HDShadowSettings>(out var shadow))
            throw new InvalidOperationException("Exit shadow profile missing.");
        Capture("exit-cascades-before", true);
        shadow.cascadeShadowSplitCount.Override(2);
        shadow.cascadeShadowSplit0.Override(.23f);
        Capture("exit-cascades-after", true);
        shadow.cascadeShadowSplitCount.overrideState = false;
        shadow.cascadeShadowSplit0.overrideState = false;
        Capture("exit-cascades-repeat", true);
        Debug.Log("EXIT CASCADES TRIAL local two cascades; scene not saved.");
    }

    public static void PreviewFineShadowBudget()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        var local = GameObject.Find("North exit local shadow budget").GetComponent<Volume>();
        if (!local.profile.TryGet<HDShadowSettings>(out var shadow))
            throw new InvalidOperationException("Exit shadow profile missing.");
        int oldResolution = sun.shadowResolution.@override;
        float oldDistance = shadow.maxShadowDistance.value;
        Capture("fine-shadow-before", true);
        sun.shadowResolution.@override = 2304;
        shadow.maxShadowDistance.value = 27f;
        Capture("fine-shadow-after", true);
        sun.shadowResolution.@override = oldResolution;
        shadow.maxShadowDistance.value = oldDistance;
        Capture("fine-shadow-repeat", true);
    }

    public static void ApplyFineShadowBudget()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        var local = GameObject.Find("North exit local shadow budget").GetComponent<Volume>();
        if (sun.shadowResolution.@override != 2560 ||
            !local.sharedProfile.TryGet<HDShadowSettings>(out var shadow) || shadow.maxShadowDistance.value != 32)
            throw new InvalidOperationException("Unexpected starting shadow budget.");
        sun.shadowResolution.@override = 2304;
        shadow.maxShadowDistance.Override(27);
        EditorUtility.SetDirty(sun);
        EditorUtility.SetDirty(shadow);
        EditorUtility.SetDirty(local.sharedProfile);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the final shadow comparison settings.");
        Debug.Log("FINE SHADOW BUDGET applied: 2304 atlas, exit distance 27m.");
    }

    public static void PreviewAlderShadowDistance()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        if (!north.profile.TryGet<HDShadowSettings>(out var shadows))
            throw new InvalidOperationException("North shadow settings missing.");
        float previous = shadows.maxShadowDistance.value;
        Capture("alder-distance-before", true, true);
        shadows.maxShadowDistance.value = 42;
        Capture("alder-distance-after", true, true);
        shadows.maxShadowDistance.value = previous;
        Capture("alder-distance-repeat", true, true);
    }

    static int TuneUnderstory()
    {
        int count = 0;
        foreach (var group in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
        {
            var levels = group.GetLODs();
            if (levels.Length != 1 || group.size * group.transform.lossyScale.magnitude > 5.0f ||
                levels[0].screenRelativeTransitionHeight < .0048f || levels[0].screenRelativeTransitionHeight > .0052f ||
                !(group.name.Contains("fern", StringComparison.OrdinalIgnoreCase) ||
                  group.name.Contains("flower", StringComparison.OrdinalIgnoreCase)))
                continue;
            levels[0].screenRelativeTransitionHeight = .011f;
            group.SetLODs(levels);
            EditorUtility.SetDirty(group);
            count++;
        }
        return count;
    }

    static int Install()
    {
        var farAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FarAsset);
        var farFilter = farAsset.GetComponentInChildren<MeshFilter>();
        var farMesh = farFilter.sharedMesh;
        var farSlots = farFilter.GetComponent<MeshRenderer>().sharedMaterials;
        var groups = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude);
        int changed = 0;
        foreach (var group in groups)
        {
            var lods = group.GetLODs();
            if (lods.Length != 2 || lods[0].screenRelativeTransitionHeight <= .10f || lods[1].screenRelativeTransitionHeight >= .10f)
                continue;

            var existing = lods[1].renderers
                .Select(renderer => renderer.GetComponent<MeshFilter>())
                .Where(filter => filter && AssetDatabase.GetAssetPath(filter.sharedMesh) == NearAsset).ToArray();
            if (existing.Length != 1 || lods[1].renderers.Length != 1)
                continue;

            var source = existing[0];
            var original = source.sharedMesh.bounds;
            var reduced = farMesh.bounds;
            if ((original.center - reduced.center).magnitude > original.size.magnitude * .025f ||
                (original.size - reduced.size).magnitude > original.size.magnitude * .08f)
                throw new InvalidOperationException($"Far mesh bounds do not match source: {original} vs {reduced}.");

            var parent = source.transform.parent;
            var piece = new GameObject("Woodland reduced distant crown");
            piece.transform.SetParent(parent, false);
            piece.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation);
            piece.transform.localScale = source.transform.localScale;
            piece.AddComponent<MeshFilter>().sharedMesh = farMesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            var shared = source.GetComponent<MeshRenderer>().sharedMaterials;
            renderer.sharedMaterials = farSlots.Select(material => shared.First(match =>
                Part(material.name) == Part(match.name))).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            float end = lods[1].screenRelativeTransitionHeight;
            lods[1].screenRelativeTransitionHeight = .10f;
            group.SetLODs(new[] { lods[0], lods[1], new LOD(end, new Renderer[] { renderer }) });
            group.RecalculateBounds();
            EditorUtility.SetDirty(group);
            changed++;
        }
        if (changed < 30)
            throw new InvalidOperationException($"Expected at least 30 applicable woodland LOD groups, found {changed}.");
        return changed;
    }

    static string Part(string name)
    {
        string lower = name.ToLowerInvariant();
        return lower.Contains("branch") ? "branch" : lower.Contains("leav") || lower.Contains("foliage") ? "leaf" : "trunk";
    }

    static void Capture(string stage, bool alderRange = false, bool alderExit = false)
    {
        var camera = Camera.main;
        var terrain = Terrain.activeTerrain;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var target = new RenderTexture(1920, 1080, 24);
        var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        target.Create();
        var request = new RenderPipeline.StandardRequest { destination = target };
        var rows = new List<string> { "1080p HDRP render and synchronized GPU readback; comparison only." };
        Vector3 Ground(float x, float z, float eye) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + eye, z);
        void Render()
        {
            RenderPipeline.SubmitRenderRequest(camera, request);
            var read = AsyncGPUReadback.Request(target, 0);
            read.WaitForCompletion();
            if (read.hasError)
                throw new InvalidOperationException("HDRP GPU readback failed.");
        }

        try
        {
            camera.fieldOfView = 58;
            var views = new[]
            {
                ("south", Ground(128, 50, 2.6f), Ground(123, 84, 2.0f), 0f),
                ("bridge", new Vector3(128, 17.3f, 124), Ground(126, 73, 2.0f), .55f),
                ("exit", Ground(129, 195, 2.7f), Ground(126, 169, 1.9f), 1f)
            };
            if (alderRange)
                views = new[]
                {
                    ("bridge-north", new Vector3(128, 17.3f, 124), Ground(126, 147, 8f), .55f),
                    ("alder-near", Ground(128, 143, 2.2f), Ground(126, 152, 5f), .86f),
                    ("exit-back", Ground(129, 196, 2.7f), Ground(126, 158, 6.5f), 1f),
                    ("sunlit-south", Ground(128, 70, 2.7f), Ground(125, 99, 2.5f), 0f)
                };
            if (alderExit)
                views = new[]
                {
                    ("alder-152", Ground(128, 152, 2.5f), Ground(128, 170, 1.8f), .88f),
                    ("alder-158", Ground(128, 158, 2.5f), Ground(125, 183, 1.8f), .96f),
                    ("alder-162", Ground(128, 162, 2.7f), Ground(125, 181, 1.75f), 1f)
                };
            foreach (var (name, eye, look, weight) in views)
            {
                north.weight = weight;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int warmup = 0; warmup < 12; warmup++)
                    Render();
                var samples = new double[20];
                for (int frame = 0; frame < samples.Length; frame++)
                {
                    var timer = Stopwatch.StartNew();
                    Render();
                    samples[frame] = timer.Elapsed.TotalMilliseconds;
                }
                Array.Sort(samples);
                rows.Add($"{name} median={samples[10]:F2}ms p95={samples[18]:F2}ms");
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/woodland-lod2-{name}-{stage}.jpg", image.EncodeToJPG(92));
                RenderTexture.active = null;
            }
            File.WriteAllLines($"verification/woodland-lod2-{stage}.txt", rows);
        }
        finally
        {
            RenderTexture.active = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }
}


