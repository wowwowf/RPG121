using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Chapter one, first art pass on the north bridgehead landmark:
// bark scale, the ground that carries the alder, and the light/fog hierarchy
// that the reference frame depends on. Everything is committed to the scene.
public static class Chapter1Pass
{
    const string Map = "Assets/_Project/Scenes/Maps/NorthGateSanctum/";
    const string Chapter = Map + "Chapter1/";
    const string ScenePath = Map + "NorthGate_Sanctum.unity";
    const string Output = "outputs/Chapter1";

    static readonly Vector3 Foot = new Vector3(127.7f, 0f, 150f);
    static Terrain terrain;
    static Transform group;

    static Vector3 Ground(float x, float z, float lift)
    {
        var p = new Vector3(x, 0f, z);
        p.y = terrain.SampleHeight(p) + terrain.transform.position.y + lift;
        return p;
    }

    static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    static T Saved<T>(T asset, string path) where T : UnityEngine.Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing) { AssetDatabase.CreateAsset(asset, path); return asset; }
        EditorUtility.CopySerialized(asset, existing);
        UnityEngine.Object.DestroyImmediate(asset);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    // ---------------------------------------------------------------- bark

    static Material BarkMaterial()
    {
        string bark = "Assets/_Project/Art/Models/AncientForest/BroadleafOak/Textures/";
        var mat = new Material(Shader.Find("Chapter1/Weathered bark"));
        var ald = "Assets/_Project/Scenes/Maps/NorthGateModels/Alder/";
        mat.SetTexture("_MainTex", Tex(ald + "basecolor.jpg"));
        mat.SetTexture("_BumpMap", Tex(ald + "normal.jpg"));
        mat.SetTexture("_Detail", Tex(bark + "T_nature-tree-broadleaf-kit_tree-oak-Bark-TOK_BaseColor.png"));
        mat.SetTexture("_DetailN", Tex(bark + "T_nature-tree-broadleaf-kit_tree-oak-Bark-TOK_Normal.png"));
        mat.SetFloat("_DetailScale", 7.5f);
        mat.SetFloat("_GrainStrength", 0.82f);
        mat.SetFloat("_Wet", 0.34f);
        mat.SetColor("_Color", new Color(0.86f, 0.88f, 0.86f));
        return Saved(mat, Chapter + "Alder weathered bark.mat");
    }

    static Material RootMaterial(Material bark)
    {
        // Roots sit lowest in the frame and hold the darkest value of the bark.
        var mat = new Material(bark);
        mat.SetFloat("_DetailScale", 11f);
        mat.SetFloat("_Wet", 0.46f);
        mat.SetColor("_Color", new Color(0.46f, 0.45f, 0.42f));
        return Saved(mat, Chapter + "Alder root bark.mat");
    }

    // ------------------------------------------------------------- ground

    static Material ApronMaterial()
    {
        var floor = AssetDatabase.LoadAssetAtPath<Material>(Map + "Damp forest floor.mat");
        var layers = terrain.terrainData.terrainLayers;
        var mat = new Material(Shader.Find("Chapter1/Wet root apron"));
        mat.SetTexture("_Soil", floor.GetTexture("_Soil"));
        mat.SetTexture("_Moss", floor.GetTexture("_Moss"));
        mat.SetTexture("_Rock", floor.GetTexture("_Stone"));
        mat.SetTexture("_MossN", layers[2].normalMapTexture);
        mat.SetTexture("_RockN", layers[5].normalMapTexture);
        mat.SetTexture("_SoilN", layers[1].normalMapTexture);
        mat.SetFloat("_Scale", 0.42f);
        mat.SetFloat("_Wetness", 0.62f);
        mat.SetColor("_Tint", new Color(0.92f, 0.96f, 0.93f));
        return Saved(mat, Chapter + "Root apron ground.mat");
    }

    static void Apron()
    {
        const int rings = 34, across = 72;
        const float outer = 9.6f;
        var verts = new List<Vector3>();
        var colours = new List<Color>();
        var tris = new List<int>();
        var rng = new System.Random(4242);

        for (int j = 0; j <= rings; j++)
        {
            float t = j / (float)rings;
            float r = outer * Mathf.Pow(t, 0.86f);
            for (int k = 0; k <= across; k++)
            {
                float a = k * Mathf.PI * 2f / across;
                float wobble = 1f + 0.10f * Mathf.Sin(a * 3f + 1.2f) + 0.06f * Mathf.Sin(a * 7f - 0.4f);
                float x = Foot.x + Mathf.Cos(a) * r * wobble;
                float z = Foot.z + Mathf.Sin(a) * r * wobble;

                // A crown of soil where the trunk leaves the ground, a hollow
                // where the drainage runs past it, and a clear lane for the path.
                float crown = Mathf.Pow(1f - Mathf.Clamp01(r / outer), 1.55f);
                float lane = Mathf.SmoothStep(1.7f, 2.9f, Mathf.Abs(x - 128f));
                float mound = crown * Mathf.Lerp(0.10f, 1.05f, lane);
                float hollow = Mathf.SmoothStep(0.55f, 2.4f, Mathf.Abs(r - 4.4f));
                float noise = (float)rng.NextDouble() - 0.5f;
                float lift = 0.085f + mound - (0.16f * (1f - hollow)) + noise * 0.05f * crown;

                verts.Add(Ground(x, z, lift));

                float edge = 1f - Mathf.SmoothStep(0.80f, 1f, t);       // fade the rim
                float mossy = Mathf.Clamp01(0.20f + 0.55f * crown + noise * 0.35f);
                float wet = Mathf.Clamp01(1.0f - crown * 0.9f) * (1f - lane * 0.35f);
                colours.Add(new Color(mossy, Mathf.Clamp01(0.30f + crown * 0.45f), wet * 0.9f, edge));

                if (j < rings && k < across)
                {
                    int v = j * (across + 1) + k;
                    tris.AddRange(new[] { v, v + across + 1, v + 1, v + 1, v + across + 1, v + across + 2 });
                }
            }
        }

        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetColors(colours);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var asset = Saved(mesh, Chapter + "Alder root apron.asset");

        var old = GameObject.Find("Root apron beneath the alder");
        if (old) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("Root apron beneath the alder");
        go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh = asset;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = ApronMaterial();
        meshRenderer.shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    // -------------------------------------------------------------- roots

    static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    static void ButtressRoots(Material bark)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        var boss = Ground(Foot.x, Foot.z, 0f);

        // angle, start height, radius, and how far the root runs before it
        // sinks into the bank. Two of them climb the broken walls.
        var roots = new[]
        {
            new Vector4(318f, 1.5f, 8.4f, 0.52f),
            new Vector4(232f, 1.4f, 8.0f, 0.50f),
            new Vector4(16f,  1.3f, 7.2f, 0.44f),
            new Vector4(158f, 1.3f, 7.0f, 0.46f),
            new Vector4(72f,  1.2f, 6.4f, 0.40f),
            new Vector4(268f, 1.2f, 6.8f, 0.42f),
            new Vector4(340f, 1.4f, 7.6f, 0.38f),
            new Vector4(205f, 1.3f, 6.2f, 0.36f)
        };

        foreach (var def in roots)
        {
            float angle = def.x * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float reach = def.z;
            float startHeight = def.y;
            float radius = def.w;

            var points = new List<Vector3>();
            const int steps = 26;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float r = Mathf.Lerp(3.0f, reach, Mathf.Pow(t, 0.82f));
                float x = Foot.x + dir.x * r;
                float z = Foot.z + dir.z * r;
                // The root leaves the trunk high, drops onto the bank, then
                // hugs the ground and finally disappears into it.
                float arc = Mathf.Sin(t * Mathf.PI * 0.9f + 0.25f);
                float height = startHeight * Mathf.Pow(1f - t, 1.65f) + arc * 0.55f * (1f - t) - 0.22f * t;
                points.Add(Ground(x, z, height));
            }

            int first = verts.Count;
            const int sides = 12;
            for (int i = 0; i <= steps; i++)
            {
                var p = points[i];
                var prev = points[Mathf.Max(0, i - 1)];
                var next = points[Mathf.Min(steps, i + 1)];
                var axis = (next - prev).normalized;
                if (axis.sqrMagnitude < 0.01f) axis = Vector3.up;
                var right = Vector3.Cross(axis, Vector3.up).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(axis, right);
                float t = i / (float)steps;
                float taper = Mathf.Lerp(radius, radius * 0.16f, Mathf.Pow(t, 0.7f));
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float ridges = 1f + 0.13f * Mathf.Sin(5f * a + t * 6f) + 0.06f * Mathf.Sin(9f * a - t * 3f);
                    var offset = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    verts.Add(p + offset * taper * ridges);
                    uvs.Add(new Vector2(s / (float)sides * 2.2f, t * 6f));
                    if (i < steps && s < sides)
                    {
                        int n = first + i * (sides + 1) + s;
                        tris.AddRange(new[] { n, n + 1, n + sides + 1, n + 1, n + sides + 2, n + sides + 1 });
                    }
                }
            }
        }

        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var asset = Saved(mesh, Chapter + "Alder buttress roots.asset");

        var old = GameObject.Find("Buttresses of the alder");
        if (old) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("Buttresses of the alder");
        go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh = asset;
        go.AddComponent<MeshRenderer>().sharedMaterial = bark;
    }

    // -------------------------------------------------------- hanging roots

    static void HangingRoots(Material bark)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        var rng = new System.Random(5511);
        var foot = Ground(Foot.x, Foot.z, 0f);

        // Strands drop out of the crown of the opening and stop clear of the
        // head height, so the passage stays walkable but the silhouette breaks.
        var strands = new[]
        {
            new Vector4(-2.15f, 0.0f, 7.0f, 2.55f),
            new Vector4(-1.15f, 0.6f, 7.6f, 2.35f),
            new Vector4(-0.25f, -0.4f, 7.9f, 2.75f),
            new Vector4(0.75f, 0.4f, 7.4f, 2.45f),
            new Vector4(1.85f, -0.2f, 6.9f, 2.60f),
            new Vector4(2.55f, 0.5f, 6.3f, 2.90f)
        };

        foreach (var def in strands)
        {
            var points = new List<Vector3>();
            const int steps = 16;
            float sway = (float)rng.NextDouble() * 2f - 1f;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float y = Mathf.Lerp(def.z, def.w, t);
                float x = def.x + Mathf.Sin(t * 3.1f + sway) * 0.11f * t;
                float z = def.y + Mathf.Cos(t * 2.4f + sway) * 0.13f * t;
                points.Add(foot + new Vector3(x, y, z + 0.2f));
            }

            int first = verts.Count;
            const int sides = 8;
            for (int i = 0; i <= steps; i++)
            {
                var p = points[i];
                var axis = (points[Mathf.Min(steps, i + 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                var right = Vector3.Cross(axis, Vector3.forward).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(axis, right);
                float t = i / (float)steps;
                float radius = Mathf.Lerp(0.17f, 0.045f, Mathf.Pow(t, 0.8f));
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var offset = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    verts.Add(p + offset * radius * (1f + 0.12f * Mathf.Sin(4f * a + t * 7f)));
                    uvs.Add(new Vector2(s / (float)sides * 1.4f, t * 5f));
                    if (i < steps && s < sides)
                    {
                        int n = first + i * (sides + 1) + s;
                        tris.AddRange(new[] { n, n + 1, n + sides + 1, n + 1, n + sides + 2, n + sides + 1 });
                    }
                }
            }
        }

        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var asset = Saved(mesh, Chapter + "Alder hanging roots.asset");

        var old = GameObject.Find("Hanging strands under the alder");
        if (old) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject("Hanging strands under the alder");
        go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh = asset;
        go.AddComponent<MeshRenderer>().sharedMaterial = bark;
    }

    // -------------------------------------------------------- rubble rim

    static void RimStones()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Map + "rock_moss_set_01.mat");
        var rng = new System.Random(9182);
        var old = GameObject.Find("Rubble around the alder foot");
        if (old) UnityEngine.Object.DestroyImmediate(old);
        var holder = new GameObject("Rubble around the alder foot").transform;
        holder.SetParent(group);
        for (int i = 0; i < 16; i++)
        {
            float a = i * 2.399f + 0.6f;
            float r = 4.4f + (float)rng.NextDouble() * 4.6f;
            float x = Foot.x + Mathf.Cos(a) * r;
            float z = Foot.z + Mathf.Sin(a) * r;
            if (Mathf.Abs(x - 128f) < 2.6f) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Map + "Scans/rock_moss_set_01_" + (i % 6) + ".fbx");
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var renderer = piece.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = mat;
            var b = renderer.bounds;
            float width = 0.55f + (float)rng.NextDouble() * 1.35f;
            var anchor = new GameObject("stone " + i).transform;
            anchor.SetParent(holder);
            piece.transform.SetParent(anchor, true);
            float scaleY = width * (0.42f + (float)rng.NextDouble() * 0.40f) / Mathf.Max(0.05f, b.size.y);
            anchor.localScale = new Vector3(width / Mathf.Max(0.05f, b.size.x), scaleY, width / Mathf.Max(0.05f, b.size.z));
            anchor.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            // Sink the scan so about a third of it stays buried in the bank.
            anchor.position = Ground(x, z, b.extents.y * scaleY - width * 0.30f);
        }
    }

    // ------------------------------------------------------------ light

    static void LightAndMist()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.300f, 0.360f, 0.440f);
        RenderSettings.ambientEquatorColor = new Color(0.130f, 0.155f, 0.170f);
        RenderSettings.ambientGroundColor = new Color(0.048f, 0.052f, 0.056f);
        RenderSettings.ambientIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.150f, 0.275f, 0.365f);
        RenderSettings.fogDensity = 0.0105f;

        // Absolute values, so re-running this pass does not compound.
        var table = new Dictionary<string, float>
        {
            { "Arch remains light", 1.50f },
            { "Blue light in north passage", 1.80f },
            { "Canopy break - silver bark", 3.40f },
            { "Canopy light on schist", 2.40f },
            { "Canopy reflection on meadow flowers", 2.60f },
            { "Cold light on roofless watch", 3.00f },
            { "Cold opening above the passage", 2.60f },
            { "Distant valley through arch", 1.20f },
            { "Far opening - skylight", 1.30f },
            { "Grazing light on carvings", 1.10f },
            { "Lantern spill across boards", 1.50f },
            { "Light around crown", 2.40f },
            { "Light entering the distant passage", 4.00f },
            { "NorthBridgeLantern_Test", 2.50f },
            { "Opening in canopy", 2.90f },
            { "Raking light on the wet bank", 2.20f },
            { "Reflected skylight", 0.80f },
            { "Reflected skylight on bridge", 0.70f },
            { "Sky bounce on southern approach", 1.40f },
            { "Sky break across the exposed roots", 4.60f },
            { "Sky reflected by damp limestone", 2.60f },
            { "Sun break on the memorial", 3.40f },
            { "Window bounce", 1.00f },
            { "Warm light on the southern bank", 2.30f },
            { "Cold rim behind the alder", 2.35f }
        };

        foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
        {
            if (table.TryGetValue(light.name, out float target))
            {
                light.intensity = target;
                continue;
            }
            if (light.type == LightType.Directional)
            {
                light.intensity = 0.30f;
                light.color = new Color(0.55f, 0.68f, 0.82f);
                continue;
            }
            Debug.Log("CHAPTER1 LIGHT NOT TABLED " + light.name + " " + light.intensity);
        }

        // The southern bank still holds the last of the daylight the harvest
        // was borrowed for; the player should feel the edge of it at the bridge.
        var warm = GameObject.Find("Warm light on the southern bank");
        if (warm) UnityEngine.Object.DestroyImmediate(warm);
        var sun = new GameObject("Warm light on the southern bank");
        sun.transform.SetParent(group);
        sun.transform.position = Ground(117f, 92f, 9.5f);
        sun.transform.LookAt(Ground(128.5f, 116f, 0.8f));
        var warmLight = sun.AddComponent<Light>();
        warmLight.type = LightType.Spot;
        warmLight.color = new Color(1f, 0.83f, 0.62f);
        warmLight.intensity = 2.30f;
        warmLight.range = 60f;
        warmLight.spotAngle = 58f;
        warmLight.innerSpotAngle = 30f;
        warmLight.renderMode = LightRenderMode.ForcePixel;
        warmLight.shadows = LightShadows.None;

        // The two canopy breaks were lighting the whole bank into pale sand.
        // Aim them narrowly at the trunk and the root shelf instead.
        var barkLight = GameObject.Find("Canopy break - silver bark");
        if (barkLight)
        {
            var l = barkLight.GetComponent<Light>();
            l.intensity = 2.55f;
            l.spotAngle = 40f;
            l.innerSpotAngle = 17f;
            l.shadows = LightShadows.Soft;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.18f;
            barkLight.transform.position = Ground(140.5f, 141.5f, 24f);
            barkLight.transform.LookAt(Ground(128.2f, 150.5f, 4.2f));
        }
        var rootLight = GameObject.Find("Sky break across the exposed roots");
        if (rootLight)
        {
            var l = rootLight.GetComponent<Light>();
            l.intensity = 3.10f;
            l.spotAngle = 46f;
            l.innerSpotAngle = 20f;
        }

        // One grazing key returns the bark relief without washing the bank.
        var trunk = GameObject.Find("Trunk key from the south west");
        if (trunk) UnityEngine.Object.DestroyImmediate(trunk);
        var key = new GameObject("Trunk key from the south west");
        key.transform.SetParent(group);
        key.transform.position = Ground(121.2f, 164.5f, 11.5f);
        key.transform.LookAt(Ground(128.4f, 150.2f, 6.2f));
        var keyLight = key.AddComponent<Light>();
        keyLight.type = LightType.Spot;
        keyLight.color = new Color(0.72f, 0.85f, 0.98f);
        keyLight.intensity = 2.45f;
        keyLight.range = 42f;
        keyLight.spotAngle = 46f;
        keyLight.innerSpotAngle = 18f;
        keyLight.renderMode = LightRenderMode.ForcePixel;
        keyLight.shadows = LightShadows.Soft;
        keyLight.shadowBias = 0.02f;
        keyLight.shadowNormalBias = 0.2f;

        // A cool edge from beyond the tree separates the trunk from the mist.
        var rim = GameObject.Find("Cold rim behind the alder");
        if (rim) UnityEngine.Object.DestroyImmediate(rim);
        var go = new GameObject("Cold rim behind the alder");
        go.transform.SetParent(group);
        go.transform.position = Ground(122.4f, 163.5f, 6.4f);
        go.transform.LookAt(Ground(127.7f, 150f, 3.2f));
        var rimLight = go.AddComponent<Light>();
        rimLight.type = LightType.Spot;
        rimLight.color = new Color(0.62f, 0.81f, 0.98f);
        rimLight.intensity = 2.35f;
        rimLight.range = 34f;
        rimLight.spotAngle = 64f;
        rimLight.innerSpotAngle = 30f;
        rimLight.renderMode = LightRenderMode.ForcePixel;
        rimLight.shadows = LightShadows.Soft;
        rimLight.shadowBias = 0.02f;
        rimLight.shadowNormalBias = 0.18f;

        var finish = Camera.main.GetComponent<NorthGateForestFinish>();
        var mat = new Material(Shader.Find("Hidden/Chapter1/Night forest finish"));
        mat.SetColor("_MistColour", new Color(0.145f, 0.290f, 0.395f));
        mat.SetFloat("_MistDensity", 0.0115f);
        mat.SetFloat("_MistReach", 82f);
        mat.SetFloat("_Vignette", 0.46f);
        mat.SetFloat("_Contrast", 1.05f);
        mat.SetFloat("_Lift", 0.012f);
        finish.finish = Saved(mat, Chapter + "Night forest finish.mat");
    }

    // ------------------------------------------------------- stray trees

    static void ClearIntrudingTrees()
    {
        var alder = GameObject.Find("Alder");
        if (!alder) return;
        var body = alder.GetComponentInChildren<Renderer>().bounds;
        body.Expand(-3f);
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
        {
            if (r.transform.root == alder.transform.root && r.transform.IsChildOf(alder.transform)) continue;
            var n = r.name.ToLower();
            if (!n.Contains("tree") && !n.Contains("pine") && !n.Contains("oak") && !n.Contains("willow") && !n.Contains("conifer")) continue;
            if (!r.bounds.Intersects(body)) continue;
            float d = Vector3.Distance(r.bounds.center, Foot);
            if (d > 12f) continue;
            Debug.Log("CHAPTER1 INTRUDING TREE " + r.name + " at " + r.bounds.center + " d=" + d);
            r.enabled = false;
        }
    }

    static void CliffWetness()
    {
        // The cliff scans read as smooth clay until they are pushed down to
        // wet, mossy stone; the left-hand mass is the frame's dark foreground.
        var rock = AssetDatabase.LoadAssetAtPath<Material>(Map + "rock_moss_set_01.mat");
        if (rock)
        {
            rock.SetColor("_Tint", new Color(0.60f, 0.66f, 0.64f));
            rock.SetFloat("_Wet", 0.44f);
            EditorUtility.SetDirty(rock);
        }

        // The bank's low-poly stone fragments sit right under the bridgehead
        // and were the pale plate in the frame; they have to go dark and wet.
        var fragments = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Scenes/Maps/NorthGateUnderstory/Weathered stone.mat");
        if (fragments)
        {
            fragments.SetColor("_Color", new Color(0.30f, 0.33f, 0.33f));
            fragments.SetFloat("_Glossiness", 0.32f);
            fragments.SetFloat("_Metallic", 0.05f);
            EditorUtility.SetDirty(fragments);
        }

        var cliff = AssetDatabase.LoadAssetAtPath<Material>(Map + "coastal_cliff_02.mat");
        if (!cliff) return;
        cliff.SetColor("_Tint", new Color(0.44f, 0.49f, 0.47f));
        cliff.SetFloat("_Wet", 0.52f);
        EditorUtility.SetDirty(cliff);
    }

    // ------------------------------------------------------------ terrain

    static void TerrainGround()
    {
        // The bare trail layer is what turns the bridgehead into a bright sand
        // bar. Repaint the ground around the alder as wet loam and moss so the
        // approach reads as a forest floor rather than a road.
        var terrainData = terrain.terrainData;
        int res = terrainData.alphamapResolution;
        float size = terrainData.size.x;
        float x0 = Mathf.Clamp((Foot.x - 30f) / size, 0f, 1f) * res;
        float z0 = Mathf.Clamp((Foot.z - 26f) / size, 0f, 1f) * res;
        float x1 = Mathf.Clamp((Foot.x + 30f) / size, 0f, 1f) * res;
        float z1 = Mathf.Clamp((Foot.z + 26f) / size, 0f, 1f) * res;
        int bx = Mathf.FloorToInt(x0), bz = Mathf.FloorToInt(z0);
        int bw = Mathf.CeilToInt(x1) - bx, bh = Mathf.CeilToInt(z1) - bz;
        if (bw <= 0 || bh <= 0) return;

        var maps = terrainData.GetAlphamaps(bx, bz, bw, bh);
        int layers = maps.GetLength(2);
        for (int j = 0; j < bh; j++)
            for (int i = 0; i < bw; i++)
            {
                float wx = (bx + i + 0.5f) / res * size;
                float wz = (bz + j + 0.5f) / res * size;
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(Foot.x, Foot.z));
                if (d > 22f) continue;
                float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 22f, d));
                float n = Mathf.PerlinNoise(wx * 0.31f, wz * 0.29f);

                // Pull the trail and the bare soil back, feed moss and root loam.
                float trail = maps[j, i, 4];
                float forest = maps[j, i, 1];
                float rock = maps[j, i, 5];
                float take = (trail * 0.72f + forest * 0.34f) * weight;
                maps[j, i, 4] = trail - take * 0.62f;
                maps[j, i, 1] = forest - take * 0.38f;
                maps[j, i, 5] = rock * (1f - weight * 0.35f);
                maps[j, i, 2] += take * (0.55f + 0.45f * n);          // moss hummocks
                maps[j, i, 3] += take * (0.45f - 0.25f * n);          // root loam
                maps[j, i, 0] += take * 0.22f * (1f - n);             // grass

                float sum = 0f;
                for (int l = 0; l < layers; l++) sum += maps[j, i, l];
                if (sum > 0.0001f)
                    for (int l = 0; l < layers; l++) maps[j, i, l] /= sum;
            }
        terrainData.SetAlphamaps(bx, bz, maps);
    }

    static void GroundPalette()
    {
        // The terrain layers ship at full brightness, which is why the bank
        // reads as dry sand under the cold light. Remap each layer down to a
        // damp forest palette and give the moss and loam a little sheen.
        var layers = terrain.terrainData.terrainLayers;
        var palette = new[]
        {
            new Vector4(0.40f, 0.46f, 0.39f, 0.08f),   // grass
            new Vector4(0.38f, 0.36f, 0.32f, 0.10f),   // forest ground
            new Vector4(0.52f, 0.64f, 0.50f, 0.20f),   // moss hummocks
            new Vector4(0.36f, 0.32f, 0.27f, 0.18f),   // root loam
            new Vector4(0.30f, 0.29f, 0.26f, 0.14f),   // worn stone trail
            new Vector4(0.48f, 0.53f, 0.53f, 0.22f)    // rock scree
        };
        for (int i = 0; i < layers.Length && i < palette.Length; i++)
        {
            var p = palette[i];
            layers[i].diffuseRemapMax = new Color(p.x, p.y, p.z, 1f);
            layers[i].smoothness = p.w;
            EditorUtility.SetDirty(layers[i]);
        }
    }

    // ------------------------------------------------------- tree footing

    static void SinkTreeFoot()
    {
        // GateModelsStudy pushed the scan down to the terrain and added an
        // outward "settle" so the base would not clip. Over a 43 m scale that
        // settle turns into a pale skirt lying on the bank like a sand plate.
        // Sink that skirt below the bank so the trunk really enters the ground.
        var alder = GameObject.Find("Alder");
        if (!alder) return;
        var filter = alder.GetComponent<MeshFilter>();
        // Always start from the pristine scan so the pass stays idempotent.
        var source = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Scenes/Maps/NorthGateModels/Alder/GroundedModel.asset");
        if (!source) source = filter.sharedMesh;
        var mesh = UnityEngine.Object.Instantiate(source);
        var vertices = mesh.vertices;
        var transform = alder.transform;
        var foot = new Vector2(Foot.x, Foot.z);
        int touched = 0;

        for (int i = 0; i < vertices.Length; i++)
        {
            var world = transform.TransformPoint(vertices[i]);
            float radius = Vector2.Distance(new Vector2(world.x, world.z), foot);
            if (radius < 1.4f) continue;
            float groundY = terrain.SampleHeight(world) + terrain.transform.position.y;
            float above = world.y - groundY;
            if (above > 3.4f || above < -1.5f) continue;
            float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 7.5f, radius)) * 3.4f;
            world.y -= sink;
            vertices[i] = transform.InverseTransformPoint(world);
            touched++;
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        var asset = Saved(mesh, Chapter + "Alder foot sunk into the bank.asset");
        filter.sharedMesh = asset;
        var collider = alder.GetComponent<MeshCollider>();
        if (collider) collider.sharedMesh = asset;
        Debug.Log("CHAPTER1 FOOT vertices sunk " + touched);
    }

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            terrain = Terrain.activeTerrain;
            var host = GameObject.Find("North bank - root beds and wall scree");
            group = host ? host.transform : GameObject.Find("North forest - completed environment").transform;
            Debug.Log("CHAPTER1 group " + group.name);

            var bark = BarkMaterial();
            var rootBark = RootMaterial(bark);
            var alder = GameObject.Find("Alder");
            foreach (var r in alder.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = bark;

            ClearIntrudingTrees();
            SinkTreeFoot();
            GroundPalette();
            TerrainGround();
            Apron();
            ButtressRoots(rootBark);
            HangingRoots(rootBark);
            RimStones();
            CliffWetness();
            LightAndMist();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            Debug.Log("CHAPTER1 PASS SAVED");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
    }
}
