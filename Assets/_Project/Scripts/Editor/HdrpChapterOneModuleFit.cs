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

public static class HdrpChapterOneModuleFit
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string ModuleRoot = "Assets/_Project/Art/Models/Chapter1/RouteModules";

    public static void Audit()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        var alder = GameObject.Find("Alder v02 - natural arch");
        var terrain = Terrain.activeTerrain;
        var lines = new List<string>();
        foreach (var root in new[] { hut, alder })
        {
            lines.Add($"{root.name}: world position {root.transform.position:F3} rotation {root.transform.eulerAngles:F2} scale {root.transform.lossyScale:F3}");
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                lines.Add($"RENDERER {renderer.name} enabled={renderer.enabled} {renderer.bounds} local={RelativeBounds(renderer.gameObject, root.transform)}");
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                lines.Add($"COLLIDER {collider.name} enabled={collider.enabled} center={collider.bounds.center:F3} size={collider.bounds.size:F3}");
        }
        var hutMesh = hut.transform.Find("Tripo hut candidate").GetComponentInChildren<MeshFilter>();
        var temporary = hutMesh.gameObject.AddComponent<MeshCollider>();
        temporary.sharedMesh = hutMesh.sharedMesh;
        Physics.SyncTransforms();
        lines.Add("Stone hut front depth: columns in local x [-3.4,3.4], step .2m. # near facade, . open, - ray misses.");
        for (int row = 0; row <= 18; row++)
        {
            float y = row * .2f + .1f;
            string pattern = "";
            for (int col = 0; col <= 34; col++)
            {
                float x = (col - 17) * .2f;
                var ray = new Ray(hut.transform.TransformPoint(new Vector3(x, y, 6)), -hut.transform.forward);
                pattern += temporary.Raycast(ray, out var hit, 14) ? (hit.distance < 4.6f ? "#" : ".") : "-";
            }
            lines.Add($"{y:F1} {pattern}");
        }
        Object.DestroyImmediate(temporary);

        var shell = alder.GetComponent<MeshCollider>();
        lines.Add("Alder cross sections at x=128: left+right wall distances from route centre; terrain-relative y.");
        for (int z = 140; z <= 160; z++)
        {
            var point = new Vector3(128, 0, z);
            point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
            var cells = new List<string>();
            foreach (float height in new[] { .4f, 1.4f, 2.4f, 4.4f })
            {
                var origin = point + Vector3.up * height;
                float left = shell.Raycast(new Ray(origin, Vector3.left), out var l, 12) ? l.distance : -1f;
                float right = shell.Raycast(new Ray(origin, Vector3.right), out var r, 12) ? r.distance : -1f;
                cells.Add($"{left:F1}/{right:F1}");
            }
            float ceiling = shell.Raycast(new Ray(point + Vector3.up * .6f, Vector3.up), out var c, 20) ? c.distance + .6f : -1;
            lines.Add($"z={z} ground={point.y:F2} walls={string.Join(" ", cells)} roof={ceiling:F1}");
        }
        File.WriteAllLines("verification/chapter-one-module-fit-audit.txt", lines);
    }

    public static void PreviewAlder()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var alder = GameObject.Find("Alder v02 - natural arch");
        Capture("alder-before", (128f, 143f, 127f, 153f), (128f, 148f, 126f, 156f), (128f, 155f, 129f, 146f));
        var material = AlderMaterial(alder);
        var piece = CreateModule(alder.transform, "Alder hollow trial", "AlderHollow", 0, material);
        piece.transform.SetParent(null, true);
        var filter = piece.GetComponentInChildren<MeshFilter>();
        var collision = filter.gameObject.AddComponent<MeshCollider>();
        collision.sharedMesh = filter.sharedMesh;
        var old = alder.GetComponent<MeshCollider>();
        var candidates = new List<(float score, Vector3 point, Vector3 size, float yaw)>();
        foreach (float yaw in new[] { 0, 180f })
        foreach (float width in new[] { 8.9f, 10.7f, 12.1f })
        foreach (float height in new[] { 5.5f, 6.4f })
        foreach (float x in new[] { 126.5f, 127.6f, 128.6f, 129.5f })
        foreach (float z in new[] { 148.8f, 150.3f })
        {
            var center = new Vector3(x, 17.85f, z);
            var size = new Vector3(width, height, 8.4f);
            Fit(piece, center, size, Quaternion.Euler(0, yaw, 0), null);
            Physics.SyncTransforms();
            if (!AlderClear(collision, terrain))
                continue;
            float score = 0;
            int visible = 0;
            for (float sampleZ = 145.5f; sampleZ <= 152.5f; sampleZ += 1)
            {
                foreach (float h in new[] { .9f, 1.9f, 3.2f })
                {
                    var origin = Ground(terrain, 128, sampleZ, h);
                    foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.up })
                    {
                        var ray = new Ray(origin, side);
                        if (!old.Raycast(ray, out var previous, 9) || !collision.Raycast(ray, out var next, 9))
                            continue;
                        float reveal = previous.distance - next.distance;
                        if (reveal > .06f && reveal < .90f)
                        {
                            score += 1 - Mathf.Abs(reveal - .32f);
                            visible++;
                        }
                        else if (reveal >= .90f)
                            score -= (reveal - .88f) * 2;
                    }
                }
            }
            if (visible >= 5)
                candidates.Add((score, center, size, yaw));
        }

        string results = string.Join("\n", candidates.OrderByDescending(item => item.score).Take(8).Select(item =>
            $"{item.score:F2} position={item.point:F3} size={item.size:F3} yaw={item.yaw:F0}"));
        File.WriteAllText("verification/alder-module-fit-candidates.txt", results);
        if (candidates.Count == 0)
            throw new InvalidOperationException("No alder inset passed route clearance and surface overlap.");

        var fit = candidates.OrderByDescending(item => item.score).First();
        Fit(piece, fit.point, fit.size, Quaternion.Euler(0, fit.yaw, 0), null);
        Capture("alder-candidate", (128f, 143f, 127f, 153f), (128f, 148f, 126f, 156f), (128f, 155f, 129f, 146f));
        Debug.Log($"ALDER PREVIEW {fit.point:F3} {fit.size:F3} yaw={fit.yaw} score={fit.score:F1}; scene not saved.");
    }

    static bool AlderClear(MeshCollider mesh, Terrain terrain)
    {
        for (float z = 142; z < 156; z += .24f)
        foreach (float x in new[] { 127.48f, 128f, 128.52f })
        foreach (float height in new[] { .18f, .48f, .9f, 1.30f, 1.83f, 2.08f })
        {
            var position = Ground(terrain, x, z, height);
            if (mesh.Raycast(new Ray(position, Vector3.forward), out _, .25f) ||
                mesh.Raycast(new Ray(position + Vector3.forward * .25f, Vector3.back), out _, .25f))
                return false;
        }
        return true;
    }

    static Vector3 Ground(Terrain terrain, float x, float z, float offset)
    {
        var p = new Vector3(x, 0, z);
        p.y = terrain.SampleHeight(p) + terrain.transform.position.y + offset;
        return p;
    }

    static Material ModuleMaterial(string module, Color tint)
    {
        var root = $"{ModuleRoot}/{module}";
        void Import(string path, bool normal, bool linear)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            int size = module == "AlderHollow" ? 2048 : 1024;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.sRGBTexture == !linear && importer.maxTextureSize == size)
                return;
            importer.textureType = type;
            importer.sRGBTexture = !linear;
            importer.maxTextureSize = size;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        Import(root + "/BaseColor.jpg", false, false);
        Import(root + "/Normal.jpg", true, true);
        Import(root + "/Mask.png", false, true);
        var path = root + "/" + module + " HDRP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/BaseColor.jpg"));
        material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Normal.jpg"));
        material.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Mask.png"));
        material.SetFloat("_NormalScale", .68f);
        material.SetFloat("_SmoothnessRemapMax", .55f);
        material.SetFloat("_EnableGeometricSpecularAA", 1);
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    static GameObject CreateModule(Transform parent, string name, string module, int level, Material material)
    {
        var holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModuleRoot}/{module}/{module}_LOD{level}.fbx");
        if (!asset)
            throw new InvalidOperationException($"Required imported mesh is missing: {module} LOD{level}");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        return holder;
    }

    static void Fit(GameObject piece, Vector3 bottomCenter, Vector3 size, Quaternion rotation, Transform parent)
    {
        var motion = piece.transform;
        motion.SetParent(parent, false);
        motion.localPosition = Vector3.zero;
        motion.localRotation = Quaternion.identity;
        motion.localScale = Vector3.one;
        var bounds = RelativeBounds(piece, motion);
        motion.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        motion.localRotation = rotation;
        var offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        motion.localPosition = bottomCenter - rotation * Vector3.Scale(offset, motion.localScale);
    }

    static void Capture(string tag, params (float x, float z, float targetX, float targetZ)[] views)
    {
        var camera = Camera.main;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var terrain = Terrain.activeTerrain;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var oldPosition = camera.transform.position;
        var oldRotation = camera.transform.rotation;
        float oldFov = camera.fieldOfView;
        float oldWeight = north.weight;
        try
        {
            target.Create();
            var request = new RenderPipeline.StandardRequest { destination = target };
            camera.fieldOfView = 58;
            north.weight = .95f;
            for (int index = 0; index < views.Length; index++)
            {
                var view = views[index];
                var eye = Ground(terrain, view.x, view.z, 1.85f);
                var look = Ground(terrain, view.targetX, view.targetZ, 1.70f);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int sample = 0; sample < 12; sample++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/ch1-module-{tag}-{index}.jpg", image.EncodeToJPG(92));
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            camera.fieldOfView = oldFov;
            north.weight = oldWeight;
            RenderTexture.active = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var alder = GameObject.Find("Alder v02 - natural arch");
        var hut = GameObject.Find("Chapter1 StoneHut");
        var terrain = Terrain.activeTerrain;
        if (alder.transform.Find("Alder hollow inset") || hut.transform.Find("Stone hut masonry and eave detail"))
            throw new InvalidOperationException("The route modules are already present.");

        var inset = new GameObject("Alder hollow inset");
        var position = new Vector3(126.5f, 17.85f, 148.8f);
        var size = new Vector3(12.1f, 6.4f, 8.4f);
        PlaceLod(inset.transform, "Organic tunnel lining", "AlderHollow", AlderMaterial(alder),
            position, size, Quaternion.identity);
        var near = inset.transform.GetChild(0).GetChild(0).GetComponentInChildren<MeshFilter>();
        var test = near.gameObject.AddComponent<MeshCollider>();
        test.sharedMesh = near.sharedMesh;
        Physics.SyncTransforms();
        if (!AlderClear(test, terrain))
            throw new InvalidOperationException("The fitted alder module intersects the route prism.");
        Object.DestroyImmediate(test);
        inset.transform.SetParent(alder.transform, true);

        var group = PlaceHut(hut);
        var door = group.transform.Find("Door lintel and jambs").GetChild(0).GetComponentInChildren<MeshFilter>();
        var doorTest = door.gameObject.AddComponent<MeshCollider>();
        doorTest.sharedMesh = door.sharedMesh;
        Physics.SyncTransforms();
        for (float x = 1.18f; x <= 1.86f; x += .11f)
        for (float y = .24f; y <= 2.03f; y += .15f)
        {
            var point = hut.transform.TransformPoint(new Vector3(x, y, 3.45f));
            if (doorTest.Raycast(new Ray(point, -hut.transform.forward), out _, 1.30f) ||
                doorTest.Raycast(new Ray(point - hut.transform.forward * 1.3f, hut.transform.forward), out _, 1.30f))
                throw new InvalidOperationException($"Door surround intrudes at local x={x:F2}, y={y:F2}.");
        }
        Object.DestroyImmediate(doorTest);

        Capture("alder-installed", (128f, 143f, 127f, 153f), (128f, 148f, 126f, 156f), (128f, 155f, 129f, 146f));
        CaptureHut("hut-installed");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save tested route modules.");
        Debug.Log("CHAPTER ONE MODULES INSTALLED; alder and doorway clearance checked; original collision kept.");
    }

    public static void ApplyHutFoundation()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        const string groupName = "Stone hut foundation rubble";
        if (GameObject.Find(groupName))
            throw new InvalidOperationException("Foundation rubble already installed.");
        var terrain = Terrain.activeTerrain;
        CaptureHut("foundation-before", true);
        var group = new GameObject(groupName);
        group.transform.SetParent(hut.transform, true);
        Physics.SyncTransforms();
        var random = new System.Random(18744);
        const string scan = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_";
        for (int index = 0; index < 15; index++)
        {
            float x = -3.25f + index * .46f;
            float z = -3.01f - (float)random.NextDouble() * .27f;
            var point = hut.transform.TransformPoint(new Vector3(x, 0, z));
            float ground = HdrpSouthGroundPass.Surface(terrain, point.x, point.z);
            if (ground < hut.transform.position.y - .55f || ground > hut.transform.position.y + .7f)
                continue;
            HdrpSouthGroundPass.Place(group.transform, terrain, scan + random.Next(6) + ".fbx",
                "002_NorthGate_Scanned ruin assets", point.x, point.z,
                .15f + (float)random.NextDouble() * .27f, (float)random.NextDouble() * 360);
        }
        if (group.transform.childCount < 4)
            throw new InvalidOperationException("Insufficient foundation placements.");
        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        CaptureHut("foundation-after", true);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save stone hut foundation.");
        Debug.Log($"HUT FOUNDATION saved {group.transform.childCount} embedded rocks.");
    }

    public static void ApplyRearEave()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        var details = hut.transform.Find("Stone hut masonry and eave detail");
        if (!details || details.Find("Rear slate eaves"))
            throw new InvalidOperationException("Unexpected stone hut detail hierarchy.");
        var material = AssetDatabase.LoadAssetAtPath<Material>($"{ModuleRoot}/StoneEave/StoneEave HDRP.mat");
        if (!material)
            throw new InvalidOperationException("Stone eave material missing.");
        CaptureHut("rear-eaves-before", true);
        var rear = new GameObject("Rear slate eaves");
        rear.transform.SetParent(details, false);
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 2.36f;
            PlaceLod(rear.transform, $"Rear eave section {i + 1}", "StoneEave", material,
                new Vector3(x, 2.98f, -2.78f), new Vector3(2.50f, .34f, .69f), Quaternion.Euler(17, 180, 0));
        }
        CaptureHut("rear-eaves-after", true);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the rear stone hut eaves.");
        Debug.Log("REAR EAVES saved: three reused existing LOD modules, no extra collision.");
    }

    public static void ApplyAlderRootContact()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string destination = "Assets/_Project/HDRP/Forest alder root contact terrain.asset";
        var terrain = Terrain.activeTerrain;
        var source = terrain.terrainData;
        var root = GameObject.Find("Alder hollow inset");
        if (!root || source.alphamapLayers != 8 || File.Exists(destination))
            throw new InvalidOperationException("Unexpected alder root terrain state.");
        Capture("alder-ground-before", (128f, 143f, 127f, 153f), (128f, 148f, 126f, 156f), (128f, 155f, 129f, 146f));
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), destination))
            throw new IOException("Unable to make an alder root terrain copy.");

        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(destination);
        int width = data.alphamapWidth;
        int height = data.alphamapHeight;
        var weights = data.GetAlphamaps(0, 0, width, height);
        var origin = terrain.transform.position;
        var roots = new[]
        {
            new Vector2(123.45f, 145.8f), new Vector2(124.20f, 148.5f),
            new Vector2(124.45f, 151.6f), new Vector2(129.55f, 145.8f),
            new Vector2(129.85f, 149.0f), new Vector2(131.25f, 152.0f)
        };
        int touched = 0;
        for (int row = 0; row < height; row++)
        {
            float worldZ = origin.z + row * data.size.z / (height - 1);
            if (worldZ < 141 || worldZ > 157)
                continue;
            for (int col = 0; col < width; col++)
            {
                float worldX = origin.x + col * data.size.x / (width - 1);
                float shoulder = Mathf.Abs(worldX - 128);
                if (shoulder < 1.06f || shoulder > 7)
                    continue;
                var point = new Vector2(worldX, worldZ);
                float nearest = roots.Min(candidate => (point - candidate).sqrMagnitude);
                float noise = Mathf.PerlinNoise(worldX * .84f + 11, worldZ * .73f);
                float influence = (1 - Mathf.SmoothStep(0, 1, nearest / 8.2f)) *
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.06f, 2.1f, shoulder));
                float blend = influence * Mathf.Lerp(.26f, .67f, noise);
                if (blend < .025f)
                    continue;
                for (int layer = 0; layer < data.alphamapLayers; layer++)
                    weights[row, col, layer] *= 1 - blend;
                float moss = Mathf.Lerp(.12f, .52f, noise);
                weights[row, col, 5] += blend * (.78f - moss);
                weights[row, col, 6] += blend * moss;
                weights[row, col, 7] += blend * .22f;
                touched++;
            }
        }
        if (touched < 100)
        {
            AssetDatabase.DeleteAsset(destination);
            throw new InvalidOperationException($"Only {touched} alder root texels painted.");
        }
        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
        Capture("alder-ground-after", (128f, 143f, 127f, 153f), (128f, 148f, 126f, 156f), (128f, 155f, 129f, 146f));
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save alder root ground contact.");
        Debug.Log($"ALDER GROUND CONTACT painted {touched} texels; heightmap and route collision retained.");
    }

    public static void ApplyRootSeamDebris()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        const string name = "Alder root seam ground cover";
        if (GameObject.Find(name) || !GameObject.Find("Alder hollow inset"))
            throw new InvalidOperationException("Unexpected alder scene state.");
        var group = new GameObject(name);
        var positions = new[]
        {
            new Vector2(124.75f, 145.6f), new Vector2(124.62f, 146.6f),
            new Vector2(124.57f, 149.1f), new Vector2(125.02f, 150.6f),
            new Vector2(130.67f, 150.6f), new Vector2(131.18f, 151.4f),
            new Vector2(130.95f, 152.2f), new Vector2(131.90f, 153.2f)
        };
        Physics.SyncTransforms();
        for (int i = 0; i < positions.Length; i++)
        {
            var point = positions[i];
            float y = HdrpSouthGroundPass.Surface(terrain, point.x, point.y);
            if (Physics.CheckSphere(new Vector3(point.x, y + .30f, point.y), .18f,
                ~0, QueryTriggerInteraction.Ignore))
                continue;
            HdrpSouthGroundPass.Place(group.transform, terrain,
                $"Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_{i % 6}.fbx",
                "002_NorthGate_Scanned ruin assets", point.x, point.y, .12f + .04f * (i % 3), i * 61f);
        }
        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (group.transform.childCount == 0)
            throw new InvalidOperationException("No visible alder seam placements.");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save alder root ground cover.");
    }

    static Material AlderMaterial(GameObject alder) => alder.GetComponent<MeshRenderer>().sharedMaterials[0];

    public static void PreviewHut()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        CaptureHut("hut-before");
        var group = PlaceHut(hut);
        CaptureHut("hut-candidate");
        Debug.Log($"STONE HUT PREVIEW {group.transform.childCount} LOD detail groups; scene not saved.");
    }

    static GameObject PlaceHut(GameObject hut)
    {
        var group = new GameObject("Stone hut masonry and eave detail");
        group.transform.SetParent(hut.transform, false);
        var door = ModuleMaterial("StoneDoorFrame", new Color(.69f, .71f, .68f));
        var window = ModuleMaterial("StoneWindowFrame", new Color(.69f, .71f, .68f));
        var eave = ModuleMaterial("StoneEave", new Color(.73f, .73f, .71f));
        PlaceLod(group.transform, "Door lintel and jambs", "StoneDoorFrame", door,
            new Vector3(1.6f, .02f, 2.73f), new Vector3(2.26f, 2.93f, .50f), Quaternion.identity);
        PlaceLod(group.transform, "Window lintel and sill", "StoneWindowFrame", window,
            new Vector3(-1.04f, 1.36f, 2.70f), new Vector3(2.38f, 1.36f, .43f), Quaternion.identity);
        for (int segment = 0; segment < 3; segment++)
        {
            float x = (segment - 1) * 2.36f;
            PlaceLod(group.transform, $"Slate eave section {segment + 1}", "StoneEave", eave,
                new Vector3(x, 2.99f, 2.79f), new Vector3(2.50f, .36f, .73f), Quaternion.Euler(17, 0, 0));
        }
        return group;
    }

    static void PlaceLod(Transform parent, string name, string module, Material material,
        Vector3 bottomCenter, Vector3 size, Quaternion rotation)
    {
        var group = new GameObject(name);
        group.transform.SetParent(parent, false);
        var levels = new LOD[2];
        for (int level = 0; level < levels.Length; level++)
        {
            var piece = CreateModule(group.transform, $"LOD {level}", module, level, material);
            Fit(piece, bottomCenter, size, rotation, group.transform);
            var renderers = piece.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            levels[level] = new LOD(level == 0 ? .13f : .018f, renderers);
        }
        var lod = group.AddComponent<LODGroup>();
        lod.SetLODs(levels);
        lod.RecalculateBounds();
    }

    static void CaptureHut(string tag, bool rear = false)
    {
        var camera = Camera.main;
        var north = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var hut = GameObject.Find("Chapter1 StoneHut").transform;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var original = camera.transform.position;
        var rotation = camera.transform.rotation;
        float oldWeight = north.weight;
        float oldFov = camera.fieldOfView;
        try
        {
            target.Create();
            var request = new RenderPipeline.StandardRequest { destination = target };
            north.weight = 1;
            camera.fieldOfView = 53;
            var views = new[]
            {
                (new Vector3(-.5f, 2f, 10.0f), new Vector3(0, 2.1f, 2.7f)),
                (new Vector3(3.1f, 2f, 7.4f), new Vector3(.8f, 2.2f, 2.7f)),
                (new Vector3(-2.8f, 2.2f, 7.5f), new Vector3(-.7f, 2.1f, 2.7f))
            };
            if (rear)
                views = new[]
                {
                    (new Vector3(-2.8f, 2.1f, -7.7f), new Vector3(-.5f, 2.1f, -2.8f)),
                    (new Vector3(-5.0f, 2.45f, -6.2f), new Vector3(-.3f, 2.2f, -2.8f)),
                    (new Vector3(-4.5f, 2.8f, -11.2f), new Vector3(-1.3f, 2.6f, -2.8f))
                };
            for (int index = 0; index < views.Length; index++)
            {
                var eye = hut.TransformPoint(views[index].Item1);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(hut.TransformPoint(views[index].Item2) - eye));
                for (int frame = 0; frame < 12; frame++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/ch1-module-{tag}-{index}.jpg", image.EncodeToJPG(92));
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(original, rotation);
            camera.fieldOfView = oldFov;
            north.weight = oldWeight;
            RenderTexture.active = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    static Bounds RelativeBounds(GameObject parent, Transform frame)
    {
        Bounds bounds = default;
        bool found = false;
        foreach (var filter in parent.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.sharedMesh)
                continue;
            var local = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var factor = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                var position = frame.InverseTransformPoint(filter.transform.TransformPoint(local.center + Vector3.Scale(local.extents, factor)));
                if (!found)
                {
                    bounds = new Bounds(position, Vector3.zero);
                    found = true;
                }
                else
                    bounds.Encapsulate(position);
            }
        }
        return found ? bounds : throw new InvalidOperationException($"No mesh bounds for {parent.name}");
    }
}







