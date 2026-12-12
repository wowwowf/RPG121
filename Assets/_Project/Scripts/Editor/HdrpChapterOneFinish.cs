using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

public static class HdrpChapterOneFinish
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Folder = "Assets/_Project/HDRP/";
    const string Scan = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_";
    const string Stone = "002_NorthGate_Scanned ruin assets";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        const string rootName = "Chapter one environment finishing details";
        if (GameObject.Find(rootName))
            throw new InvalidOperationException("The finishing details already exist.");
        var terrain = Terrain.activeTerrain;
        var root = new GameObject(rootName);
        PaintGround(terrain);
        AddBridgeJoinery(root.transform);
        AddSetDressing(root.transform, terrain);
        BalanceLightAndWater();
        EditorUtility.SetDirty(terrain.terrainData);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the finished environment.");
        Debug.Log("CHAPTER ONE ENVIRONMENT FINISH SAVED");
    }

    static void PaintGround(Terrain terrain)
    {
        const string path = Folder + "Chapter one environment finish terrain.asset";
        var source = terrain.terrainData;
        if (source.alphamapLayers != 8 || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path))
            throw new IOException("Unable to make the finishing terrain copy.");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        var weights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        var origin = terrain.transform.position;
        var contacts = new[]
        {
            new Vector2(124.7f, 147.4f), new Vector2(124.9f, 150.8f),
            new Vector2(130.1f, 146.3f), new Vector2(130.8f, 151.9f)
        };
        for (int row = 0; row < data.alphamapHeight; row++)
        {
            float z = origin.z + data.size.z * row / (data.alphamapHeight - 1);
            if (z < 14 || z > 208)
                continue;
            for (int column = 0; column < data.alphamapWidth; column++)
            {
                float x = origin.x + data.size.x * column / (data.alphamapWidth - 1);
                if (Mathf.Abs(x - 128) > 30 || (x > 124 && Mathf.Abs(z - 50.5f) < 6f) ||
                    (x < 126 && Mathf.Abs(z - 199f) < 5f))
                    continue;

                float noise = Mathf.PerlinNoise(x * .74f + 11, z * .64f);
                if (z < 96)
                {
                    float route = 128 + Mathf.Sin((z - 100) * .065f) * 3.2f;
                    float ruts = 1 - Rise(.12f, .59f, Mathf.Abs(Mathf.Abs(x - route) - (.87f + .15f * noise)));
                    float wear = ruts * Rise(14, 22, z) * (1 - Rise(87, 96, z)) * (.13f + .18f * noise);
                    Blend(weights, row, column, wear, 1, .76f, 3, .08f, 4, .16f);
                }
                if (z > 96 && z < 146)
                {
                    float y = terrain.SampleHeight(new Vector3(x, 0, z)) + origin.y;
                    float approach = Mathf.Abs(x - 128);
                    float shore = Rise(12.5f, 13.8f, y) * (1 - Rise(14.4f, 16.4f, y)) *
                        Rise(3.6f, 7, approach) * Rise(96, 106, z) * (1 - Rise(138, 146, z));
                    bool north = z > 120f;
                    Blend(weights, row, column, shore * (.21f + .32f * noise),
                        north ? 5 : 1, .59f, north ? 6 : 2, .13f, north ? 7 : 4, .28f);

                    float landing = Mathf.Max(1 - Rise(1.0f, 3.6f, Mathf.Abs(z - 100.3f)),
                        1 - Rise(1.0f, 3.6f, Mathf.Abs(z - 139.5f))) * (1 - Rise(1.1f, 2.5f, approach));
                    bool northLanding = z > 120;
                    Blend(weights, row, column, landing * (.25f + .17f * noise),
                        northLanding ? 5 : 1, .48f, northLanding ? 6 : 3, .10f, northLanding ? 7 : 4, .42f);
                }
                if (z > 143 && z < 155)
                {
                    var point = new Vector2(x, z);
                    float distance = float.MaxValue;
                    foreach (var contact in contacts)
                        distance = Mathf.Min(distance, (contact - point).sqrMagnitude);
                    float root = (1 - Rise(.35f, 3.2f, distance)) * Rise(1.05f, 2.2f, Mathf.Abs(x - 128));
                    Blend(weights, row, column, root * (.21f + .32f * noise), 5, .42f, 6, .46f, 7, .12f);
                }
            }
        }

        data.SetAlphamaps(0, 0, weights);
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        terrain.Flush();
    }

    static void Blend(float[,,] weights, int row, int column, float opacity,
        int first, float a, int second, float b, int third, float c)
    {
        if (opacity < .015f)
            return;
        for (int layer = 0; layer < 8; layer++)
            weights[row, column, layer] *= 1 - opacity;
        weights[row, column, first] += opacity * a;
        weights[row, column, second] += opacity * b;
        weights[row, column, third] += opacity * c;
    }

    static void AddBridgeJoinery(Transform parent)
    {
        var timber = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Materials/Bridge weathered support timber.mat");
        if (!timber)
            throw new InvalidOperationException("The shared bridge timber material is missing.");
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var source = cube.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(cube);
        var pieces = new List<CombineInstance>();
        foreach (float z in new[] { 105.7f, 112.0f, 118.3f, 124.6f, 130.9f, 137.2f })
        foreach (float side in new[] { -1, 1 })
        {
            float deck = 14.75028f + (z - 120) * .047159f;
            var position = new Vector3(128 + side * 1.92f, deck - .22f, z);
            pieces.Add(new CombineInstance
            {
                mesh = source,
                transform = Matrix4x4.TRS(position, Quaternion.Euler(2.7f, 0, 0), new Vector3(.24f, .24f, .31f))
            });
        }
        var mesh = new Mesh { name = "Bridge timber beam ends" };
        mesh.CombineMeshes(pieces.ToArray(), true, true);
        AssetDatabase.CreateAsset(mesh, Folder + "RouteReliefMeshes/Bridge timber beam ends.asset");
        var rail = new GameObject(mesh.name);
        rail.transform.SetParent(parent, false);
        rail.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = rail.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = timber;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void AddSetDressing(Transform parent, Terrain terrain)
    {
        var zones = new[]
        {
            (119.4f, 132.2f, .41f), (116.8f, 131.0f, .54f), (142.1f, 133.7f, .48f),
            (145.3f, 135.2f, .57f), (111.6f, 148.1f, .86f), (148.1f, 146.5f, .77f),
            (123.1f, 181.9f, .22f), (122.4f, 182.6f, .28f), (126.3f, 182.3f, .24f),
            (131.9f, 188.5f, .40f), (132.2f, 195.1f, .53f), (133.7f, 202.3f, .61f)
        };
        Physics.SyncTransforms();
        for (int i = 0; i < zones.Length; i++)
        {
            var (x, z, size) = zones[i];
            var point = new Vector3(x, HdrpSouthGroundPass.Surface(terrain, x, z) + size * .5f, z);
            if (Physics.CheckSphere(point, size * .35f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            HdrpSouthGroundPass.Place(parent, terrain, Scan + (i % 6) + ".fbx",
                Stone, x, z, size, 23 + i * 61f);
        }
        foreach (var renderer in parent.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BalanceLightAndWater()
    {
        var treeBounce = GameObject.Find("Alder inner root bounce").GetComponent<Light>();
        var hutBounce = GameObject.Find("Chapter1 hut sky bounce").GetComponent<Light>();
        treeBounce.intensity *= .92f;
        hutBounce.intensity *= 1.09f;
        var water = GameObject.Find("CreekWater_Full").GetComponent<WaterSurface>();
        water.largeBand0Multiplier *= .91f;
        water.causticsIntensity *= .84f;
        var mist = GameObject.Find("Creek moisture pocket").GetComponent<LocalVolumetricFog>();
        var parameters = mist.parameters;
        parameters.meanFreePath *= 1.13f;
        parameters.distanceFadeStart = 55;
        parameters.distanceFadeEnd = 95;
        mist.parameters = parameters;
        EditorUtility.SetDirty(treeBounce);
        EditorUtility.SetDirty(hutBounce);
        EditorUtility.SetDirty(water);
        EditorUtility.SetDirty(mist);
    }

    public static void SetSouthHorizonAnchors()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var root = GameObject.Find("South return and downstream canopy infill").transform;
        var anchors = new[]
        {
            new Vector2(112, 28), new Vector2(117, 21), new Vector2(122, 16),
            new Vector2(135, 17), new Vector2(141, 22), new Vector2(147, 26)
        };
        for (int i = 0; i < anchors.Length; i++)
        {
            var tree = root.Find($"Canopy {i + 1}");
            if (!tree)
                continue;
            var target = anchors[i];
            var renderer = tree.GetComponentInChildren<MeshRenderer>();
            var bounds = renderer.bounds;
            float y = HdrpSouthGroundPass.Surface(terrain, target.x, target.y);
            tree.position += new Vector3(target.x - bounds.center.x, y - .10f - bounds.min.y, target.y - bounds.center.z);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save corrected south horizon.");
    }

    public static void TuneAlderApproachShadows()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var owner = GameObject.Find("Alder exit local shadow budget");
        var bounds = owner.GetComponent<BoxCollider>();
        var volume = owner.GetComponent<Volume>();
        if (!volume.sharedProfile.TryGet<HDShadowSettings>(out var shadows) ||
            !Mathf.Approximately(shadows.maxShadowDistance.value, 38))
            throw new InvalidOperationException("Unexpected alder shadow baseline.");

        // Earlier blend on the bridge approach, with the north end in the same place.
        bounds.center += Vector3.back * 4;
        bounds.size += Vector3.forward * 8;
        shadows.maxShadowDistance.Override(36);
        EditorUtility.SetDirty(shadows);
        EditorUtility.SetDirty(volume.sharedProfile);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save alder approach shadows.");
        AssetDatabase.SaveAssets();
    }

    public static void FinishAlderSeamAndDownstream()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var alder = GameObject.Find("Alder hollow inset");
        if (!alder || GameObject.Find("Downstream bank outcrops"))
            throw new InvalidOperationException("Unexpected finishing scene state.");
        var renderers = alder.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length < 2)
            throw new InvalidOperationException("Both alder inset detail levels must be present.");

        // Use the existing world-projected bark at the same scale. Only reduce the
        // inset's grazing highlights so its edge recedes into the original trunk.
        var source = renderers[0].sharedMaterial;
        const string materialPath = Folder + "Materials/Alder inset blended bark.mat";
        var finish = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        bool create = !finish;
        if (create) finish = new Material(source) { name = "Alder inset blended bark" };
        var tint = source.GetColor("_BaseColor");
        finish.SetColor("_BaseColor", new Color(tint.r * .88f, tint.g * .90f, tint.b * .91f, tint.a));
        finish.SetFloat("_NormalScale", source.GetFloat("_NormalScale") * .83f);
        finish.SetFloat("_SmoothnessRemapMax", source.GetFloat("_SmoothnessRemapMax") * .86f);
        HDMaterial.ValidateMaterial(finish);
        if (create) AssetDatabase.CreateAsset(finish, materialPath);
        EditorUtility.SetDirty(finish);
        foreach (var renderer in renderers)
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == source)
                    slots[i] = finish;
            renderer.sharedMaterials = slots;
        }

        // Build interrupted rock shelves from the low banks, beside the channel.
        // Existing river geometry and all water-wall colliders remain in place.
        var holder = new GameObject("Downstream bank outcrops");
        Physics.SyncTransforms();
        float originY = terrain.transform.position.y;
        for (int i = 0; i < 7; i++)
        {
            float x = 164 + i * 6.2f;
            float best = float.MaxValue;
            float bank = 143;
            for (float z = 127; z <= 166; z += .5f)
            {
                float height = terrain.SampleHeight(new Vector3(x, 0, z)) + originY;
                float score = Mathf.Abs(height - 13.6f) + Mathf.Abs(z - (140 + i * .75f)) * .035f;
                if (height < 10.8f || height > 20f || score >= best)
                    continue;
                best = score;
                bank = z;
            }
            if (best == float.MaxValue)
                continue;
            HdrpSouthGroundPass.Place(holder.transform, terrain, Scan + (i % 6) + ".fbx", Stone,
                x, bank, 1.45f + .55f * (i % 3), 47f + i * 41);
        }
        if (holder.transform.childCount < 3)
            throw new InvalidOperationException("Insufficient positions along the downstream shore.");
        foreach (var renderer in holder.GetComponentsInChildren<MeshRenderer>())
            renderer.shadowCastingMode = ShadowCastingMode.Off;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Unable to save the two final scene refinements.");
        Debug.Log($"SEAM AND DOWNSTREAM: {renderers.Length} inset renderers, {holder.transform.childCount} outcrops.");
    }

    public static void CaptureReverseViews()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var terrain = Terrain.activeTerrain;
        var camera = Camera.main;
        var atmosphere = GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
        var output = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        Vector3 At(float x, float z) => new Vector3(x,
            terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + 2.05f, z);
        var views = new[]
        {
            ("south-return", At(128, 76), At(128, 47), 0f),
            ("s01", At(128, 50), At(140, 50), 0f),
            ("bridge-side", new Vector3(128, 17.4f, 121), new Vector3(150, 13.4f, 131), .45f),
            ("alder-return", At(128, 155), At(128, 145), .90f),
            ("hut-side", At(129, 192), At(125, 187), 1f),
            ("exit-return", At(129, 203), At(128, 180), 1f),
            ("n01", At(129, 199), At(118, 199), 1f)
        };
        try
        {
            output.Create();
            var request = new RenderPipeline.StandardRequest { destination = output };
            foreach (var (name, eye, look, weight) in views)
            {
                atmosphere.weight = weight;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
                for (int i = 0; i < 12; i++)
                    RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = output;
                image.ReadPixels(new Rect(0, 0, output.width, output.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"verification/chapter-one-finish-{name}.jpg", image.EncodeToJPG(92));
            }
        }
        finally
        {
            RenderTexture.active = null;
            output.Release();
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(output);
        }
    }

    static float Rise(float start, float end, float value) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));
}





