using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Stopwatch = System.Diagnostics.Stopwatch;
using Object = UnityEngine.Object;

public static class HdrpForestRouteTuning
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    const string PolishedTerrainPath = "Assets/_Project/HDRP/Forest route grounding terrain.asset";

    public static void ApplyBridgeRockClusters()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string groupName = "North bridge grounded scree clusters";
        if (GameObject.Find(groupName))
            throw new InvalidOperationException("Bridge scree already exists.");
        var terrain = Terrain.activeTerrain;
        CaptureBridgeView("scree-before");
        var group = new GameObject(groupName);
        var clusters = new[]
        {
            (115f, 136f), (119f, 138f), (137f, 136f), (141f, 139f), (145f, 140f)
        };
        const string scan = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_";
        var random = new System.Random(17109);
        Physics.SyncTransforms();
        foreach (var (x, z) in clusters)
        {
            for (int index = 0; index < 4; index++)
            {
                float px = x + (float)random.NextDouble() * 2.1f - 1.05f;
                float pz = z + (float)random.NextDouble() * 2.1f - 1.05f;
                float y = HdrpSouthGroundPass.Surface(terrain, px, pz);
                if (y < 14.8f || Mathf.Abs(px - 128f) < 6f ||
                    Array.Exists(Physics.OverlapSphere(new Vector3(px, y + .25f, pz), .32f,
                        ~0, QueryTriggerInteraction.Ignore), hit => hit is not TerrainCollider))
                    continue;

                float height = index == 0 ? .44f : .16f + (float)random.NextDouble() * .16f;
                int variant = random.Next(6);
                HdrpSouthGroundPass.Place(group.transform, terrain, scan + variant + ".fbx",
                    "002_NorthGate_Scanned ruin assets", px, pz, height, (float)random.NextDouble() * 360);
            }
        }
        if (group.transform.childCount < 5)
            throw new InvalidOperationException("Insufficient valid scree placements.");
        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        CaptureBridgeView("scree-after");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save bridge scree.");
        Debug.Log($"BRIDGE SCREE saved {group.transform.childCount} embedded stones.");
    }

    public static void ApplyBridgeWoodRoughness()
    {
        EditorSceneManager.OpenScene(ScenePath);
        const string folder = "Assets/_Project/HDRP";
        const string texture = "Assets/_Project/Art/Textures/old_wood_floor_diff_2k.jpg";
        string path = folder + "/Textures/Bridge plank grain mask.png";
        if (File.Exists(path))
            throw new InvalidOperationException("Bridge grain mask already exists.");

        var materials = new Material[4];
        for (int i = 0; i < materials.Length; i++)
            materials[i] = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/Materials/Bridge individual plank tone {i}.mat");
        if (Array.Exists(materials, material => !material))
            throw new InvalidOperationException("Bridge plank materials missing.");

        CaptureBridgeView("wood-before");
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!source.LoadImage(File.ReadAllBytes(texture)))
            throw new IOException("Unable to read the existing bridge timber scan.");
        const int size = 512;
        var mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size;
            float v = (y + .5f) / size;
            float grain = source.GetPixelBilinear(u, v).grayscale;
            float smoothness = Mathf.Lerp(.13f, .30f, Mathf.SmoothStep(0f, 1f, grain));
            pixels[y * size + x] = new Color32(0, 255, 128, (byte)Mathf.RoundToInt(smoothness * 255));
        }
        mask.SetPixels32(pixels);
        mask.Apply();
        File.WriteAllBytes(path, mask.EncodeToPNG());
        Object.DestroyImmediate(mask);
        Object.DestroyImmediate(source);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.SaveAndReimport();
        var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        foreach (var material in materials)
        {
            material.SetTexture("_MaskMap", asset);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
        }
        CaptureBridgeView("wood-after");
        AssetDatabase.SaveAssets();
        Debug.Log("BRIDGE GRAIN applied one shared mask to four plank materials.");
    }

    public static void ApplySouthVergeFinish()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var previous = terrain.terrainData;
        const string path = "Assets/_Project/HDRP/South route verge finish.asset";
        if (previous.alphamapLayers != 8 || File.Exists(path) ||
            !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(previous), path))
            throw new IOException("Unable to copy terrain for south verge finish.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        int w = data.alphamapWidth;
        int h = data.alphamapHeight;
        var paint = data.GetAlphamaps(0, 0, w, h);
        var origin = terrain.transform.position;
        for (int j = 0; j < h; j++)
        {
            float z = origin.z + j * data.size.z / (h - 1);
            float section = Ramp(22, 31, z) * (1 - Ramp(84, 94, z));
            if (section <= 0)
                continue;
            float center = 128 + Mathf.Sin((z - 100) * .065f) * 3.2f;
            for (int i = 0; i < w; i++)
            {
                float x = origin.x + i * data.size.x / (w - 1);
                if (x > 124 && x < 149 && Mathf.Abs(z - 50.5f) < 6)
                    continue;
                float edge = Mathf.Abs(x - center);
                float variation = Mathf.PerlinNoise(x * .42f + 16, z * .38f);
                float offset = edge + (variation - .5f) * .7f;
                float alpha = section * Ramp(2.4f, 3.5f, offset) * (1 - Ramp(4.3f, 6.4f, offset))
                    * Mathf.Lerp(.15f, .50f, variation);
                if (alpha < .02f)
                    continue;
                for (int k = 0; k < 8; k++)
                    paint[j, i, k] *= 1 - alpha;
                float litter = .30f + .30f * variation;
                paint[j, i, 1] += alpha * (.83f - litter);
                paint[j, i, 2] += alpha * .10f;
                paint[j, i, 3] += alpha * litter;
                paint[j, i, 4] += alpha * .07f;
            }
        }
        data.SetAlphamaps(0, 0, paint);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the south road verge.");
    }

    public static void ApplyHutExitVerge()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var previous = terrain.terrainData;
        const string path = "Assets/_Project/HDRP/Hut to north exit verge.asset";
        if (previous.alphamapLayers != 8 || File.Exists(path) ||
            !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(previous), path))
            throw new IOException("Unable to copy terrain for hut to north exit finish.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        int w = data.alphamapWidth;
        int h = data.alphamapHeight;
        var paint = data.GetAlphamaps(0, 0, w, h);
        var origin = terrain.transform.position;
        for (int j = 0; j < h; j++)
        {
            float z = origin.z + j * data.size.z / (h - 1);
            float section = Ramp(173, 179, z) * (1 - Ramp(201, 208, z));
            if (section <= 0)
                continue;
            float center = Mathf.Lerp(128, 129, Ramp(181, 190, z));
            for (int i = 0; i < w; i++)
            {
                float x = origin.x + i * data.size.x / (w - 1);
                if (x < 127f && ((z > 180f && z < 192f) || Mathf.Abs(z - 199f) < 5f))
                    continue;
                float edge = Mathf.Abs(x - center);
                float variation = Mathf.PerlinNoise(x * .42f + 16, z * .38f);
                float offset = edge + (variation - .5f) * .7f;
                float alpha = section * Ramp(2.4f, 3.5f, offset) * (1 - Ramp(4.3f, 6.4f, offset))
                    * Mathf.Lerp(.15f, .50f, variation);
                if (alpha < .02f)
                    continue;
                for (int k = 0; k < 8; k++)
                    paint[j, i, k] *= 1 - alpha;
                float moss = .14f + .24f * variation;
                paint[j, i, 5] += alpha * (.63f - moss);
                paint[j, i, 6] += alpha * moss;
                paint[j, i, 7] += alpha * .37f;

            }
        }
        data.SetAlphamaps(0, 0, paint);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the hut to north exit verge.");
    }

    public static void ApplyHutFootTraffic()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var original = terrain.terrainData;
        var hut = GameObject.Find("Chapter1 StoneHut").transform;
        const string path = "Assets/_Project/HDRP/North hut foot traffic terrain.asset";
        if (original.alphamapLayers != 8 || File.Exists(path) ||
            !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path))
            throw new IOException("Cannot copy the current forest terrain.");

        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = data.GetAlphamaps(0, 0, width, height);
        var origin = terrain.transform.position;
        for (int row = 0; row < height; row++)
        {
            float z = origin.z + row * data.size.z / (height - 1);
            if (z < 177 || z > 193)
                continue;
            for (int col = 0; col < width; col++)
            {
                float x = origin.x + col * data.size.x / (width - 1);
                if (x < 118 || x > 130)
                    continue;
                var local = hut.InverseTransformPoint(new Vector3(x, hut.position.y, z));
                float noise = Mathf.PerlinNoise(x * .83f + 15, z * .65f);
                float trailX = Mathf.Lerp(1.55f, -2.6f, Ramp(3.2f, 8.2f, local.z));
                float tread = (1 - Ramp(.42f, 2.1f, Mathf.Abs(local.x - trailX))) *
                    Ramp(2.72f, 3.2f, local.z) * (1 - Ramp(7.3f, 9.2f, local.z));
                float wallDistance = Mathf.Abs(Mathf.Max(Mathf.Abs(local.x) - 3.5f, Mathf.Abs(local.z) - 2.7f));
                float damp = (1 - Ramp(.10f, 1.18f, wallDistance)) *
                    (1 - Ramp(3.5f, 4.6f, Mathf.Abs(local.x))) *
                    (1 - Ramp(2.7f, 4.4f, Mathf.Abs(local.z))) * (1 - tread);
                float blend = .52f * tread + (.22f + .33f * noise) * damp;
                if (blend < .02f)
                    continue;
                float moss = Mathf.Lerp(.06f, .48f, damp);
                float stone = Mathf.Lerp(.17f, .33f, noise);
                for (int layer = 0; layer < 8; layer++)
                    weights[row, col, layer] *= 1 - blend;
                weights[row, col, 5] += blend * (1 - moss - stone);
                weights[row, col, 6] += blend * moss;
                weights[row, col, 7] += blend * stone;
            }
        }
        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the stone hut approach.");
    }

    public static void ReduceWoodlandSpecularAliasing()
    {
        const string path = "Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree/Woodland foliage.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material || !material.HasProperty("_EnableGeometricSpecularAA"))
            throw new InvalidOperationException("Expected HDRP woodland foliage.");
        material.SetFloat("_EnableGeometricSpecularAA", 1f);
        material.SetFloat("_SpecularAAScreenSpaceVariance", .16f);
        material.SetFloat("_SpecularAAThreshold", .21f);
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
    }

    public static void ApplyBridgeAbutment()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        const string name = "North bridge abutment stonework";
        if (GameObject.Find(name))
            throw new InvalidOperationException("Abutment detail already exists.");
        var group = new GameObject(name);
        const string models = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_";
        const string material = "002_NorthGate_Scanned ruin assets";
        var random = new System.Random(48271);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 8; i++)
            {
                // Start beside the deck and fan downslope toward the river.
                float x = 128f + side * (2.74f + i * .52f);
                float z = 139.2f - i * .45f + (float)random.NextDouble() * .30f;
                float y = HdrpSouthGroundPass.Surface(terrain, x, z);
                if (y < 14.4f || Physics.CheckSphere(new Vector3(x, y + .43f, z), .27f,
                    ~0, QueryTriggerInteraction.Ignore))
                    continue;
                float height = Mathf.Lerp(.60f, .21f, i / 7f);
                HdrpSouthGroundPass.Place(group.transform, terrain, models + random.Next(6) + ".fbx",
                    material, x, z, height, (float)random.NextDouble() * 360f);
            }
        }
        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (group.transform.childCount < 4)
            throw new InvalidOperationException("Insufficient exposed abutment area.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the bridge abutment.");
        Debug.Log($"BRIDGE ABUTMENT placed {group.transform.childCount} stones.");
    }

    public static void ApplyBridgeNorthSilhouette()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        const string name = "North bridge background canopy";
        const string directory = "Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree/";
        if (GameObject.Find(name))
            throw new InvalidOperationException("Canopy detail already placed.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(directory + "WoodlandTree_LOD0.fbx");
        var bark = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland bark.mat");
        var branches = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland branches.mat");
        var foliage = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland foliage.mat");
        if (!prefab || !bark || !branches || !foliage)
            throw new InvalidOperationException("Shared woodland LOD or materials missing.");

        var parent = new GameObject(name);
        var spots = new[]
        {
            (96f, 151f, 9f), (101f, 157f, 11.4f), (104f, 163f, 8.7f),
            (151f, 153f, 8.7f), (158f, 158f, 11.8f), (164f, 149f, 9.8f)
        };
        Physics.SyncTransforms();
        for (int i = 0; i < spots.Length; i++)
        {
            var (x, z, height) = spots[i];
            float y = HdrpSouthGroundPass.Surface(terrain, x, z);
            if (Physics.CheckSphere(new Vector3(x, y + 2, z), 1.1f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            var wrapper = new GameObject($"Canopy {i + 1}");
            wrapper.transform.SetParent(parent.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    string label = materials[slot].name.ToLowerInvariant();
                    materials[slot] = (label.Contains("leav") || label.Contains("foliage")) ? foliage : label.Contains("branch") ? branches : bark;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            float scale = height / bounds.size.y;
            wrapper.transform.localScale = Vector3.one * scale;
            wrapper.transform.position = new Vector3(x - bounds.center.x * scale, y - bounds.min.y * scale - .12f, z - bounds.center.z * scale);
            wrapper.transform.RotateAround(new Vector3(x, y, z), Vector3.up, 33 + i * 61);
            var lod = wrapper.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.024f, renderers) });
            lod.RecalculateBounds();
        }
        if (parent.transform.childCount < 2)
            throw new InvalidOperationException("Insufficient clear canopy placements.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save bridge background canopy.");
    }

    public static void ApplyRouteHorizonInfill()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        const string name = "South return and downstream canopy infill";
        const string directory = "Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree/";
        if (GameObject.Find(name))
            throw new InvalidOperationException("Canopy detail already placed.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(directory + "WoodlandTree_LOD0.fbx");
        var bark = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland bark.mat");
        var branches = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland branches.mat");
        var foliage = AssetDatabase.LoadAssetAtPath<Material>(directory + "Woodland foliage.mat");
        if (!prefab || !bark || !branches || !foliage)
            throw new InvalidOperationException("Shared woodland LOD or materials missing.");

        var parent = new GameObject(name);
        var spots = new[]
        {
            (111f, 14f, 12.5f), (116f, 9f, 10f), (121f, 5f, 10.8f), (135f, 5f, 12.1f), (142f, 10f, 11.2f), (149f, 13f, 10.5f),
            (163f, 143f, 10.7f), (169f, 147f, 12.8f), (174f, 150f, 11.8f), (181f, 152f, 13.4f)
        };
        Physics.SyncTransforms();
        for (int i = 0; i < spots.Length; i++)
        {
            var (x, z, height) = spots[i];
            float y = HdrpSouthGroundPass.Surface(terrain, x, z);
            if (Physics.CheckSphere(new Vector3(x, y + 2, z), 1.1f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            var wrapper = new GameObject($"Canopy {i + 1}");
            wrapper.transform.SetParent(parent.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    string label = materials[slot].name.ToLowerInvariant();
                    materials[slot] = (label.Contains("leav") || label.Contains("foliage")) ? foliage : label.Contains("branch") ? branches : bark;
                }
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            float scale = height / bounds.size.y;
            wrapper.transform.localScale = Vector3.one * scale;
            wrapper.transform.position = new Vector3(x - bounds.center.x * scale, y - bounds.min.y * scale - .12f, z - bounds.center.z * scale);
            wrapper.transform.RotateAround(new Vector3(x, y, z), Vector3.up, 33 + i * 61);
            var lod = wrapper.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.024f, renderers) });
            lod.RecalculateBounds();
        }
        if (parent.transform.childCount < 2)
            throw new InvalidOperationException("Insufficient clear canopy placements.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save bridge background canopy.");
    }

    public static void ApplyBridgeViewTalus()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string path = "Assets/_Project/HDRP/Forest bridge view talus terrain.asset";
        var terrain = Terrain.activeTerrain;
        var source = terrain.terrainData;
        if (source.alphamapLayers != 8 || File.Exists(path))
            throw new InvalidOperationException("Unexpected bridge view terrain state.");

        CaptureBridgeView("before");
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path))
            throw new IOException("Unable to copy terrain for the bridge bank finish.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = data.GetAlphamaps(0, 0, width, height);
        var origin = terrain.transform.position;
        int changed = 0;
        for (int row = 0; row < height; row++)
        {
            float v = row / (float)(height - 1);
            float z = origin.z + v * data.size.z;
            if (z < 129 || z > 148)
                continue;
            for (int col = 0; col < width; col++)
            {
                float u = col / (float)(width - 1);
                float x = origin.x + u * data.size.x;
                float shoulder = Mathf.Abs(x - 128);
                if (shoulder < 4.6f || shoulder > 27)
                    continue;
                float heightWorld = origin.y + data.GetInterpolatedHeight(u, v);
                float bank = Ramp(13.8f, 15.1f, heightWorld);
                float start = x < 128f ? 135.0f : 137.7f;
                float patch = Mathf.PerlinNoise(x * .32f + 9, z * .28f);
                float coarse = Mathf.PerlinNoise(x * .12f + 33, z * .13f);
                float runout = Ramp(start - 5 + coarse * 1.5f, start + 2.5f, z) * (1 - Ramp(143, 148, z));
                float outwards = Ramp(4.6f, 9.5f, shoulder) * (1 - Ramp(20f, 27f, shoulder));
                float slope = Ramp(7, 27, data.GetSteepness(u, v));
                float blend = bank * runout * outwards * Mathf.Lerp(.35f, .88f, slope) * Mathf.Lerp(.51f, 1, patch);
                if (blend < .025f)
                    continue;
                for (int layer = 0; layer < data.alphamapLayers; layer++)
                    weights[row, col, layer] *= 1 - blend;
                float stone = .29f + .42f * slope + .11f * patch;
                float moss = (1 - stone) * Mathf.Lerp(.23f, .62f, 1 - patch);
                weights[row, col, 5] += blend * (1 - stone - moss);
                weights[row, col, 6] += blend * moss;
                weights[row, col, 7] += blend * stone;
                changed++;
            }
        }
        if (changed < 120)
        {
            AssetDatabase.DeleteAsset(path);
            throw new InvalidOperationException($"Only {changed} bank texels affected.");
        }
        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
        CaptureBridgeView("after");
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save bridge bank ground finish.");
        Debug.Log($"BRIDGE TALUS PAINT {changed} texels; height and colliders unchanged.");
    }

    public static void ApplyNorthBankRunoff()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string path = "Assets/_Project/HDRP/North bridge runoff terrain.asset";
        var terrain = Terrain.activeTerrain;
        var source = terrain.terrainData;
        if (source.alphamapLayers != 8 || File.Exists(path))
            throw new InvalidOperationException("Unexpected bridge view terrain state.");


        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path))
            throw new IOException("Unable to copy terrain for the bridge bank finish.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = data.GetAlphamaps(0, 0, width, height);
        var origin = terrain.transform.position;
        int changed = 0;
        for (int row = 0; row < height; row++)
        {
            float v = row / (float)(height - 1);
            float z = origin.z + v * data.size.z;
            if (z < 129 || z > 148)
                continue;
            for (int col = 0; col < width; col++)
            {
                float u = col / (float)(width - 1);
                float x = origin.x + u * data.size.x;
                float shoulder = Mathf.Abs(x - 128);
                if (shoulder < 4.6f || shoulder > 27)
                    continue;
                float heightWorld = origin.y + data.GetInterpolatedHeight(u, v);
                float bank = Ramp(13.8f, 15.1f, heightWorld);
                float start = x < 128f ? 135.0f : 137.7f;
                float patch = Mathf.PerlinNoise((x + Mathf.Sin(z * .29f) * 1.2f) * .64f + 9, z * .09f);
                float coarse = Mathf.PerlinNoise(x * .12f + 33, z * .13f);
                float runout = Ramp(start - 5 + coarse * 1.5f, start + 2.5f, z) * (1 - Ramp(143, 148, z));
                float outwards = Ramp(4.6f, 9.5f, shoulder) * (1 - Ramp(20f, 27f, shoulder));
                float slope = Ramp(7, 27, data.GetSteepness(u, v));
                float blend = bank * runout * outwards * Mathf.Lerp(.35f, .88f, slope) * Ramp(.42f, .73f, patch);
                if (blend < .025f)
                    continue;
                for (int layer = 0; layer < data.alphamapLayers; layer++)
                    weights[row, col, layer] *= 1 - blend;
                float stone = .42f + .36f * slope + .10f * patch;
                float moss = (1 - stone) * Mathf.Lerp(.23f, .62f, 1 - patch);
                weights[row, col, 5] += blend * (1 - stone - moss);
                weights[row, col, 6] += blend * moss;
                weights[row, col, 7] += blend * stone;
                changed++;
            }
        }
        if (changed < 65)
        {
            AssetDatabase.DeleteAsset(path);
            throw new InvalidOperationException($"Only {changed} bank texels affected.");
        }
        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save bridge bank ground finish.");
        Debug.Log($"NORTH BANK RUNOFF {changed} texels; height and colliders unchanged.");
    }

    static void CaptureBridgeView(string stage)
    {
        var camera = Camera.main;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        float weight = north.weight;
        float fov = camera.fieldOfView;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            target.Create();
            camera.fieldOfView = 58;
            var request = new RenderPipeline.StandardRequest { destination = target };
            var views = new[]
            {
                (new Vector3(128, 17.5f, 112), new Vector3(128, 18.0f, 145), .35f),
                (new Vector3(128, 17.3f, 126), new Vector3(128, 18.4f, 145), .65f)
            };
            for (int i = 0; i < views.Length; i++)
            {
                var (eye, look, blend) = views[i];
                north.weight = blend;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int sample = 0; sample < 12; sample++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/bridge-view-talus-{stage}-{i}.jpg", image.EncodeToJPG(92));
            }
        }
        finally
        {
            RenderTexture.active = null;
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            north.weight = weight;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var previous = terrain.terrainData;
        var collider = terrain.GetComponent<TerrainCollider>();
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        if (previous.alphamapLayers != 8 || sun.shadowResolution.@override != 4096 || File.Exists(PolishedTerrainPath))
            throw new InvalidOperationException("Unexpected starting state for the route grounding pass.");

        CaptureGrounding(terrain, "before");
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(previous), PolishedTerrainPath))
            throw new IOException("Unable to copy terrain for route grounding.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(PolishedTerrainPath);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var alphas = data.GetAlphamaps(0, 0, width, height);
        var origin = terrain.transform.position;
        var river = GameObject.Find("CreekWater_Full");
        var waterMesh = river.GetComponent<MeshFilter>().sharedMesh.vertices;
        var points = Array.ConvertAll(waterMesh, river.transform.TransformPoint);
        int bridge = 0;
        int north = 0;

        for (int x = 0; x < width; x++)
        {
            float u = x / (float)(width - 1);
            float worldX = origin.x + u * data.size.x;
            if (worldX < 103 || worldX > 154)
                continue;

            float along = Mathf.InverseLerp(points[0].x, points[points.Length - 2].x, worldX) * (points.Length / 2 - 1);
            int section = Mathf.Min(Mathf.FloorToInt(along), points.Length / 2 - 2);
            var southEdge = Vector3.Lerp(points[section * 2], points[(section + 1) * 2], along - section);
            var northEdge = Vector3.Lerp(points[section * 2 + 1], points[(section + 1) * 2 + 1], along - section);
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float z = origin.z + v * data.size.z;
                if (z < 96 || z > 207)
                    continue;
                float center = Mathf.Lerp(128, 129, Ramp(181, 190, z));
                float distance = Mathf.Abs(worldX - center);
                float fine = Mathf.PerlinNoise(worldX * .79f + 17, z * .61f);
                float field = Mathf.PerlinNoise(worldX * .30f, z * .34f + 19);

                void Blend(float opacity, int soil, int moss, int stone, float mossWeight, float stoneWeight)
                {
                    for (int layer = 0; layer < data.alphamapLayers; layer++)
                        alphas[y, x, layer] *= 1 - opacity;
                    alphas[y, x, soil] += opacity * (1 - mossWeight - stoneWeight);
                    alphas[y, x, moss] += opacity * mossWeight;
                    alphas[y, x, stone] += opacity * stoneWeight;
                }

                bool northernShore = z > (northEdge.z + southEdge.z) * .5f;
                var edge = northernShore ? northEdge : southEdge;
                float riverSpan = Ramp(94, 103, z) * (1 - Ramp(134, 142, z));
                if (riverSpan > 0 && distance > 3.6f && distance < 23f)
                {
                    float relative = origin.y + data.GetInterpolatedHeight(u, v) - edge.y;
                    float narrowBank = Ramp(-.55f, .02f, relative) * (1 - Ramp(.45f, 2.8f, relative));
                    float opacity = narrowBank * riverSpan *
                        Ramp(3.6f, 6.2f, distance) * (1 - Ramp(18, 23, distance)) * (.40f + .42f * field);
                    if (opacity > .025f)
                    {
                        float stone = .24f + .46f * Ramp(.30f, .74f, fine);
                        Blend(opacity, northernShore ? 5 : 1, northernShore ? 6 : 2, northernShore ? 7 : 4,
                            .08f * Ramp(.14f, .78f, relative), stone);
                        bridge++;
                    }
                }

                if (z < 139 || distance < 2.5f || distance > 12 ||
                    (z > 194 && worldX < 124) || (z > 172 && z < 191 && worldX < 125))
                    continue;
                float verge = Ramp(2.5f, 4.6f, distance) * (1 - Ramp(7.5f, 12f, distance));
                float zone = Ramp(139, 144, z) * (1 - Ramp(201, 207, z));
                float inclination = data.GetSteepness(u, v);
                float stoneWeight = .14f + .41f * Ramp(11, 29, inclination) + .13f * fine;
                float mossWeight = (1 - stoneWeight) * (.26f + .30f * field);
                float effect = verge * zone * (.36f + .35f * field);
                if (effect > .025f)
                {
                    Blend(effect, 5, 6, 7, mossWeight, stoneWeight);
                    north++;
                }
            }
        }

        try
        {
            if (bridge == 0 || north == 0)
                throw new InvalidOperationException($"No shoreline or north verge texels hit: shoreline={bridge}; north={north}; water={points[0]} to {points[points.Length - 1]}.");
            data.SetAlphamaps(0, 0, alphas);
            terrain.terrainData = data;
            collider.terrainData = data;
            terrain.Flush();
            CaptureGrounding(terrain, "after");
            sun.shadowResolution.@override = 3072;
            EditorUtility.SetDirty(sun);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unable to save forest route grounding.");
            Debug.Log($"ROUTE GROUNDING shoreline={bridge} north verge={north}, directional shadow=3072.");
        }
        catch
        {
            terrain.terrainData = previous;
            collider.terrainData = previous;
            sun.shadowResolution.@override = 4096;
            AssetDatabase.DeleteAsset(PolishedTerrainPath);
            throw;
        }
    }

    static float Ramp(float start, float end, float value) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

    static void CaptureGrounding(Terrain terrain, string stage)
    {
        var camera = Camera.main;
        var originalPosition = camera.transform.position;
        var originalRotation = camera.transform.rotation;
        float originalFov = camera.fieldOfView;
        var volume = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        float originalWeight = volume.weight;
        var previousTarget = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var frame = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        target.Create();
        var request = new RenderPipeline.StandardRequest { destination = target };
        Vector3 Ground(float x, float z, float height) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + height, z);
        try
        {
            var views = new[]
            {
                ("shore", Ground(117, 105, 2.5f), Ground(128, 122, 1.5f), .25f),
                ("alder", Ground(128, 145, 1.7f), Ground(128, 158, .3f), .88f),
                ("hut", Ground(129, 169, 1.7f), Ground(125, 183, 1.3f), 1f),
                ("exit", Ground(129, 203, 1.8f), Ground(128, 187, .6f), 1f)
            };
            foreach (var (name, eye, look, weight) in views)
            {
                volume.weight = weight;
                camera.fieldOfView = 58;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int frameIndex = 0; frameIndex < 10; frameIndex++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                frame.Apply();
                File.WriteAllBytes($"verification/route-grounding-{name}-{stage}.jpg", frame.EncodeToJPG(92));
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
            camera.fieldOfView = originalFov;
            volume.weight = originalWeight;
            RenderTexture.active = previousTarget;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(frame);
        }
    }

    public static void RefineNorthLighting()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var lights = new[]
        {
            (GameObject.Find("Alder inner root bounce").GetComponent<Light>(), 1.18f),
            (GameObject.Find("Far opening - skylight").GetComponent<Light>(), 1.20f),
            (GameObject.Find("Chapter1 hut sky bounce").GetComponent<Light>(), 1.16f)
        };
        CaptureGrounding(terrain, "lighting-before");
        foreach (var (light, scale) in lights)
        {
            if (light.intensity <= 0 || !light.enabled)
                throw new InvalidOperationException($"Expected an active north bounce light: {light.name}");
            light.intensity *= scale;
            EditorUtility.SetDirty(light);
        }
        CaptureGrounding(terrain, "lighting-after");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save north lighting.");
        Debug.Log("ROUTE NORTH LIGHTING: adjusted three existing bounce lights.");
    }

    public static void ApplyThreeCascades()
    {
        var components = new List<HDShadowSettings>();
        foreach (string side in new[] { "South", "North" })
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/_Project/HDRP/{side}.asset");
            if (!profile.TryGet<HDShadowSettings>(out var shadow) || shadow.cascadeShadowSplitCount.value != 4)
                throw new InvalidOperationException($"Unexpected existing shadow cascade count in {side}.");
            components.Add(shadow);
        }
        foreach (var shadow in components)
        {
            shadow.cascadeShadowSplitCount.Override(3);
            shadow.cascadeShadowSplit0.Override(.11f);
            shadow.cascadeShadowSplit1.Override(.32f);
            EditorUtility.SetDirty(shadow);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("FOREST SHADOW CASCADES: three; first splits at 11% and 32%.");
    }

    public static void ApplyNorthShadowBudget()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var sunlight = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/HDRP/North.asset");
        if (sunlight.shadowResolution.@override != 3072 ||
            !profile.TryGet<HDShadowSettings>(out var shadow) || shadow.maxShadowDistance.value != 70f)
            throw new InvalidOperationException("Unexpected initial north shadow budget.");
        sunlight.shadowResolution.@override = 2560;
        shadow.maxShadowDistance.Override(55);
        EditorUtility.SetDirty(sunlight);
        EditorUtility.SetDirty(shadow);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the direction light setting.");
        AssetDatabase.SaveAssets();
        Debug.Log("FOREST NORTH SHADOW: 2560 direction shadow map, north 55m, south still 70m.");
    }

    public static void Compare()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var camera = Camera.main;
        var cameraData = camera.GetComponent<HDAdditionalCameraData>();
        var sun = GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();
        var terrain = Terrain.activeTerrain;
        var atmosphere = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var settings = cameraData.renderingPathCustomFrameSettings;
        var overrideMask = cameraData.renderingPathCustomFrameSettingsOverrideMask;
        var shadow = sun.shadowResolution.@override;
        var cascades = new List<(HDShadowSettings setting, int count, float split0, float split1, float distance)>();
        foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude))
            if (volume.sharedProfile != null && volume.profile.TryGet(out HDShadowSettings component) && component.cascadeShadowSplitCount.overrideState)
                cascades.Add((component, component.cascadeShadowSplitCount.value, component.cascadeShadowSplit0.value, component.cascadeShadowSplit1.value, component.maxShadowDistance.value));
        var taa = cameraData.TAAQuality;
        var target = new RenderTexture(1920, 1080, 24);
        var frame = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        target.Create();
        var report = new List<string> { "1080p synchronized render and GPU readback; comparative only." };
        string label = $"{shadow}-c{(cascades.Count == 0 ? 0 : cascades[0].count)}";
        var request = new RenderPipeline.StandardRequest { destination = target };

        Vector3 Ground(float x, float z, float height) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + height, z);

        void Submit()
        {
            RenderPipeline.SubmitRenderRequest(camera, request);
            var readback = AsyncGPUReadback.Request(target, 0);
            readback.WaitForCompletion();
            if (readback.hasError)
                throw new InvalidOperationException("HDRP GPU readback failed.");
        }

        try
        {
            var views = new[]
            {
                ("bridge", new Vector3(128, 17.2f, 125), Ground(128, 148, 2.0f), .60f),
                ("alder", Ground(128, 144, 1.8f), Ground(128, 157, 2.5f), .88f),
                ("hut", Ground(128, 171, 1.8f), Ground(125, 185, 1.7f), 1f),
                ("exit-back", Ground(129, 193, 2.6f), Ground(128, 175, 1.8f), 1f),
                ("sunlit-south", Ground(127, 73, 2.6f), Ground(128, 101, 1.8f), 0f)
            };
            string[] variants = shadow == 4096
                ? new[] { "base", "sun3072", "taa-medium", "fog-off", "transparent-ssr-off", "contact-off", "base-repeat" }
                : cascades.Count > 0 && cascades[0].count == 3
                    ? new[] { "base", "sun2560", "shadow55", "sun2560-shadow55", "base-repeat" }
                    : new[] { "base", "cascade3", "sun2560", "cascade3-repeat", "base-repeat" };
            foreach (var (name, eye, look, weight) in views)
            {
                atmosphere.weight = weight;
                camera.fieldOfView = 58;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                foreach (string variant in variants)
                {
                    sun.shadowResolution.@override = variant == "sun3072" ? 3072 : variant.StartsWith("sun2560", StringComparison.Ordinal) ? 2560 : shadow;
                    foreach (var (component, count, split0, split1, distance) in cascades)
                    {
                        bool three = variant.StartsWith("cascade3", StringComparison.Ordinal);
                        component.cascadeShadowSplitCount.value = three ? 3 : count;
                        component.cascadeShadowSplit0.value = three ? .11f : split0;
                        component.cascadeShadowSplit1.value = three ? .32f : split1;
                        component.maxShadowDistance.value = variant.EndsWith("shadow55", StringComparison.Ordinal) ? 55f : distance;
                    }
                    cameraData.TAAQuality = variant == "taa-medium" ? HDAdditionalCameraData.TAAQualityLevel.Medium : taa;
                    var flags = settings;
                    var mask = overrideMask;
                    void Disable(FrameSettingsField field)
                    {
                        flags.SetEnabled(field, false);
                        mask.mask[(uint)field] = true;
                    }
                    if (variant == "fog-off") Disable(FrameSettingsField.Volumetrics);
                    if (variant == "transparent-ssr-off") Disable(FrameSettingsField.TransparentSSR);
                    if (variant == "contact-off") Disable(FrameSettingsField.ContactShadows);
                    cameraData.renderingPathCustomFrameSettings = flags;
                    cameraData.renderingPathCustomFrameSettingsOverrideMask = mask;
                    for (int warmup = 0; warmup < 9; warmup++)
                        Submit();
                    var times = new double[14];
                    for (int index = 0; index < times.Length; index++)
                    {
                        var timer = Stopwatch.StartNew();
                        Submit();
                        times[index] = timer.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(times);
                    report.Add($"{name} {variant} median {times[7]:F2} ms");
                    if (variant == "base-repeat")
                        continue;
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    frame.Apply();
                    File.WriteAllBytes($"verification/route-tuning-{label}-{name}-{variant}.jpg", frame.EncodeToJPG(92));
                    RenderTexture.active = null;
                }
            }
            File.WriteAllLines($"verification/route-tuning-cost-{label}.txt", report);
        }
        finally
        {
            sun.shadowResolution.@override = shadow;
            cameraData.TAAQuality = taa;
            cameraData.renderingPathCustomFrameSettings = settings;
            cameraData.renderingPathCustomFrameSettingsOverrideMask = overrideMask;
            RenderTexture.active = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(frame);
        }
    }
}












