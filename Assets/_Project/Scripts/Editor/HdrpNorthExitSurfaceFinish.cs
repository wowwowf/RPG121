using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

public static class HdrpNorthExitSurfaceFinish
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string MaterialFolder = "Assets/_Project/HDRP/Materials";

    public static void Audit()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var lines = new List<string>();
        foreach (var renderer in Candidates())
        {
            var materials = renderer.sharedMaterials.Select(material => material ?
                $"{material.name}|{AssetDatabase.GetAssetPath(material)}|" +
                $"smooth={Value(material, "_Smoothness"):F2}/{Value(material, "_SmoothnessRemapMax"):F2}" : "(none)");
            lines.Add($"{renderer.name} [{renderer.bounds.center:F2} size={renderer.bounds.size:F2}] {string.Join(", ", materials)}");
        }
        File.WriteAllLines("verification/north-exit-surface-audit.txt", lines);
    }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string sourcePath = MaterialFolder + "/021_coast_land_rocks_02.mat";
        const string destination = MaterialFolder + "/North exit damp limestone.mat";
        var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        if (!source || AssetDatabase.LoadAssetAtPath<Material>(destination))
            throw new InvalidOperationException("Unexpected north exit rock material state.");
        var selected = Candidates().Where(renderer => renderer.name == "Exposed rock at stream bank" &&
            renderer.bounds.center.z >= 174 && renderer.bounds.center.z <= 211 &&
            renderer.sharedMaterials.Contains(source)).ToArray();
        if (selected.Length != 5)
            throw new InvalidOperationException($"Unexpected north route rock set size: {selected.Length}.");

        Capture("before");
        var finish = new Material(source) { name = "North exit damp limestone" };
        finish.SetFloat("_Smoothness", .23f);
        finish.SetFloat("_SmoothnessRemapMin", .04f);
        finish.SetFloat("_SmoothnessRemapMax", .42f);
        finish.SetFloat("_NormalScale", .86f);
        finish.SetFloat("_EnableGeometricSpecularAA", 1f);
        HDMaterial.ValidateMaterial(finish);
        AssetDatabase.CreateAsset(finish, destination);
        foreach (var renderer in selected)
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material => material == source ? finish : material).ToArray();
            EditorUtility.SetDirty(renderer);
        }
        Capture("after");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the north exit finish.");
        Debug.Log($"NORTH EXIT DAMP LIMESTONE: {selected.Length} rock renderers; other shared materials preserved.");
    }

    static void Capture(string stage)
    {
        var camera = Camera.main;
        var terrain = Terrain.activeTerrain;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        float fov = camera.fieldOfView;
        float weight = north.weight;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        Vector3 Eye(float x, float z, float y) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + y, z);
        try
        {
            north.weight = 1;
            camera.fieldOfView = 58;
            target.Create();
            var request = new RenderPipeline.StandardRequest { destination = target };
            var views = new[]
            {
                (Eye(129, 194, 2.25f), Eye(133, 184, 2.0f)),
                (Eye(129, 185, 2.25f), Eye(133, 192, 1.4f)),
                (Eye(130, 199, 2.25f), Eye(132, 209, 1.65f))
            };
            for (int index = 0; index < views.Length; index++)
            {
                var (eye, look) = views[index];
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int frame = 0; frame < 12; frame++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/north-exit-surface-{stage}-{index}.jpg", image.EncodeToJPG(92));
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            north.weight = weight;
            RenderTexture.active = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    static float Value(Material material, string property) =>
        material.HasProperty(property) ? material.GetFloat(property) : -1;

    static MeshRenderer[] Candidates()
    {
        var zone = new Bounds(new Vector3(138, 25, 192), new Vector3(27, 16, 30));
        return Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)
            .Where(renderer => renderer.enabled && renderer.bounds.Intersects(zone) &&
                               renderer.bounds.size.sqrMagnitude >= .7f && renderer.bounds.size.sqrMagnitude < 1500)
            .OrderBy(renderer => (renderer.bounds.center - new Vector3(134, 23, 190)).sqrMagnitude)
            .ToArray();
    }
}

