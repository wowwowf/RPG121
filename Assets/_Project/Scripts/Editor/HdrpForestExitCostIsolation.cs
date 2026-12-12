using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Stopwatch = System.Diagnostics.Stopwatch;
using Object = UnityEngine.Object;

public static class HdrpForestExitCostIsolation
{
    const string Scene = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(Scene);
        var camera = Camera.main;
        var terrain = Terrain.activeTerrain;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var addedCamera = camera.GetComponent<HDAdditionalCameraData>();
        var baseFlags = addedCamera.renderingPathCustomFrameSettings;
        var baseMask = addedCamera.renderingPathCustomFrameSettingsOverrideMask;
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        var baseShadow = sun.shadowResolution.@override;
        var target = new RenderTexture(1920, 1080, 24);
        target.Create();
        var request = new RenderPipeline.StandardRequest { destination = target };
        var lines = new List<string> { "1080p comparative render + readback; isolated toggles and no scene save." };
        var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude)
            .Where(filter => filter.sharedMesh && filter.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled)
            .ToArray();
        var renderers = filters.Select(filter => filter.GetComponent<MeshRenderer>()).ToArray();
        Vector3 Eye(float x, float z, float height) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + height, z);
        var switched = new List<Renderer>();

        void Restore()
        {
            foreach (var renderer in switched)
                renderer.forceRenderingOff = false;
            switched.Clear();
            addedCamera.renderingPathCustomFrameSettings = baseFlags;
            addedCamera.renderingPathCustomFrameSettingsOverrideMask = baseMask;
            sun.shadowResolution.@override = baseShadow;
        }

        void Remove(IEnumerable<Renderer> remove)
        {
            foreach (var renderer in remove)
            {
                if (renderer.forceRenderingOff)
                    continue;
                renderer.forceRenderingOff = true;
                switched.Add(renderer);
            }
        }

        void Disable(FrameSettingsField field)
        {
            var flags = addedCamera.renderingPathCustomFrameSettings;
            var mask = addedCamera.renderingPathCustomFrameSettingsOverrideMask;
            flags.SetEnabled(field, false);
            mask.mask[(uint)field] = true;
            addedCamera.renderingPathCustomFrameSettings = flags;
            addedCamera.renderingPathCustomFrameSettingsOverrideMask = mask;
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

                foreach (string mode in new[] { "base", "no-direction-shadow", "no-ssr", "no-volumetrics", "no-alpha-foliage", "no-chapter-modules", "no-distant-south", "base-repeat" })
                {
                    Restore();
                    if (mode == "no-direction-shadow")
                        sun.shadowResolution.@override = 256;
                    if (mode == "no-ssr")
                    {
                        Disable(FrameSettingsField.SSR);
                        Disable(FrameSettingsField.TransparentSSR);
                    }
                    if (mode == "no-volumetrics")
                        Disable(FrameSettingsField.Volumetrics);
                    if (mode == "no-alpha-foliage")
                        Remove(renderers.Where(r => r.bounds.center.z >= 130 &&
                            r.sharedMaterials.Any(m => m && m.HasProperty("_AlphaCutoffEnable") && m.GetFloat("_AlphaCutoffEnable") > .5f)));
                    if (mode == "no-chapter-modules")
                        Remove(renderers.Where(r => IsBelow(r.transform, "Alder hollow inset") || IsBelow(r.transform, "Stone hut masonry and eave detail")));
                    if (mode == "no-distant-south")
                        Remove(renderers.Where(r => r.bounds.max.z < 100));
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
                    lines.Add($"view={index} {mode} median={samples[7]:F2} ms renderers={switched.Count}");
                }
            }
            File.WriteAllLines("verification/forest-exit-cost-isolation.txt", lines);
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
