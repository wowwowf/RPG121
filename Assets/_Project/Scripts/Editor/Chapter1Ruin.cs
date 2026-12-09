using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Chapter1Ruin
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Models = "Assets/_Project/Art/Models/Chapter1/";
    const string Chapter = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/";

    static Transform group;

    static Vector3 GroundAt(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return new Vector3(x, t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y, z);
    }

    static Texture2D Tex(string path)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) Debug.Log("RUIN missing tex " + path);
        return tex;
    }

    static Texture2D TexNormal(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap)
        {
            imp.textureType = TextureImporterType.NormalMap;
            imp.SaveAndReimport();
        }
        return Tex(path);
    }

    static Material Stone(string stem, Color tint, float smoothness, float bump)
    {
        string dir = Models + stem + "/" + stem;
        var m = new Material(Shader.Find("Standard"));
        m.name = "Chapter1 " + stem;
        var bc = Tex(dir + "_basecolor.jpg");
        if (bc) m.SetTexture("_MainTex", bc);
        var n = TexNormal(dir + "_normal.jpg");
        if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", bump); }
        m.SetFloat("_Glossiness", smoothness);
        m.SetFloat("_Metallic", 0f);
        m.color = tint;
        return m;
    }

    static GameObject Spawn(string stem, Material mat, Vector3 pos, float yaw, float sink)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + stem + "/" + stem + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = "Chapter1 " + stem;
        go.transform.SetParent(group, false);
        go.transform.position = pos + Vector3.up * sink;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            if (!mf.GetComponent<Collider>() && mf.sharedMesh)
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
        return go;
    }

    static void Hide(string name)
    {
        int n = 0;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name != name || !go.scene.IsValid()) continue;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.enabled = false; n++; }
        }
        Debug.Log("RUIN hid " + name + " renderers=" + n);
    }

    static GameObject Slab(string name, Vector3 centre, Vector3 size, float yaw, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(group, false);
        go.transform.position = centre;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Shaft(string name, Vector3 baseCentre, float yaw, float width, float depth, float height, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(group, false);
        go.transform.position = baseCentre;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        // face across width (seen from the doorway)
        verts.Add(new Vector3(-width / 2f, 0f, 0f)); uvs.Add(new Vector2(0f, 0f));
        verts.Add(new Vector3(width / 2f, 0f, 0f)); uvs.Add(new Vector2(1f, 0f));
        verts.Add(new Vector3(-width / 2f, height, 0f)); uvs.Add(new Vector2(0f, 1f));
        verts.Add(new Vector3(width / 2f, height, 0f)); uvs.Add(new Vector2(1f, 1f));
        tris.AddRange(new[] { 0, 2, 1, 2, 3, 1 });
        // face along depth (seen from the side)
        int b = verts.Count;
        verts.Add(new Vector3(0f, 0f, -depth / 2f)); uvs.Add(new Vector2(0f, 0f));
        verts.Add(new Vector3(0f, 0f, depth / 2f)); uvs.Add(new Vector2(1f, 0f));
        verts.Add(new Vector3(0f, height, -depth / 2f)); uvs.Add(new Vector2(0f, 1f));
        verts.Add(new Vector3(0f, height, depth / 2f)); uvs.Add(new Vector2(1f, 1f));
        tris.AddRange(new[] { b, b + 2, b + 1, b + 2, b + 3, b + 1 });

        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var old = GameObject.Find("Chapter 1 - ruin rebuild");
        if (old) Object.DestroyImmediate(old);
        group = new GameObject("Chapter 1 - ruin rebuild").transform;

        var stone = Stone("StoneHut", new Color(0.88f, 0.92f, 0.97f), 0.22f, 1.0f);
        var tableMat = Stone("StoneTable", new Color(0.96f, 0.98f, 1.0f), 0.34f, 1.0f);
        var wallA = Stone("WallA", new Color(0.88f, 0.92f, 0.97f), 0.20f, 1.0f);
        var wallB = Stone("WallB", new Color(0.88f, 0.92f, 0.97f), 0.20f, 1.0f);
        var rootMat = Stone("RootFlare", new Color(0.72f, 0.74f, 0.72f), 0.18f, 1.2f);
        AssetDatabase.CreateFolder("Assets/_Project/Scenes/Maps/NorthGateSanctum", "Chapter1");
        foreach (var m in new[] { stone, tableMat, wallA, wallB, rootMat })
        {
            var path = Chapter + m.name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }

        // --- the letter house -------------------------------------------------
        var hutFoot = new Vector3(124.8f, 0f, 186.9f);
        var hutY = GroundAt(hutFoot.x, hutFoot.z).y + 0.10f;
        var hut = Spawn("StoneHut", stone, new Vector3(hutFoot.x, hutY, hutFoot.z), 180f, 0f);
        Hide("Remains of the letter house");
        Hide("Daylight register - old stone table");

        // the room's own axis, used by the table, the roof crack and the light
        var yaw = hut.transform.eulerAngles.y;
        var roomLocal = new Vector3(0f, 0f, 0.05f);
        var roomWorld = hut.transform.TransformPoint(roomLocal);
        var tableY = hutY + 0.02f;

        // two roof slabs survive above the room, one finger apart
        var slotLocal = new Vector3(0f, 2.62f, 0.05f);
        var slotWorld = hut.transform.TransformPoint(slotLocal);
        Slab("Roof slab west", slotWorld + hut.transform.TransformVector(new Vector3(-0.44f, 0f, 0f)),
             new Vector3(0.70f, 0.20f, 2.35f), yaw + 5f, stone);
        Slab("Roof slab east", slotWorld + hut.transform.TransformVector(new Vector3(0.44f, 0.02f, 0f)),
             new Vector3(0.70f, 0.20f, 2.30f), yaw - 4f, stone);

        // --- the register table ----------------------------------------------
        Spawn("StoneTable", tableMat, new Vector3(roomWorld.x, tableY, roomWorld.z), yaw + 4f, 0f);

        // --- the last finger of morning light ---------------------------------
        var shaftMat = new Material(Shader.Find("Chapter1/Light Shaft"));
        shaftMat.SetColor("_Color", new Color(1.0f, 0.90f, 0.72f));
        shaftMat.SetFloat("_Intensity", 0.34f);
        shaftMat.SetFloat("_Softness", 2.4f);
        AssetDatabase.DeleteAsset(Chapter + "Daylight shaft.mat");
        AssetDatabase.CreateAsset(shaftMat, Chapter + "Daylight shaft.mat");

        var top = new Vector3(slotWorld.x, hutY + 2.58f, slotWorld.z);
        Shaft("The last finger of morning", new Vector3(top.x, tableY + 0.93f, top.z), yaw,
              0.16f, 1.55f, top.y - (tableY + 0.93f), shaftMat);

        var lamp = new GameObject("Daylight through the roof crack");
        lamp.transform.SetParent(group, false);
        lamp.transform.position = top;
        lamp.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1.0f, 0.89f, 0.70f);
        light.intensity = 11.0f;
        light.range = 6f;
        light.spotAngle = 11f;
        light.innerSpotAngle = 4f;
        light.shadows = LightShadows.Soft;
        light.shadowBias = 0.02f;
        light.renderMode = LightRenderMode.ForcePixel;

        // --- broken walls framing the way in ----------------------------------
        var w1 = GroundAt(123.2f, 190.4f);
        Spawn("WallA", wallA, new Vector3(123.2f, w1.y, 190.4f), 18f, -0.40f);
        var w2 = GroundAt(134.2f, 198.6f);
        Spawn("WallB", wallB, new Vector3(134.2f, w2.y, 198.6f), -68f, -0.35f);

        // --- the alder's foot -------------------------------------------------
        var treeBase = new Vector3(127.7f, 0f, 150.0f);
        var ty = GroundAt(treeBase.x, treeBase.z).y;
        Spawn("RootFlare", rootMat, new Vector3(treeBase.x, ty, treeBase.z), 18f, -0.55f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        foreach (var n in new[] { "Chapter1 StoneHut", "Chapter1 StoneTable", "Chapter1 WallA", "Chapter1 WallB", "Chapter1 RootFlare" })
        {
            var go = GameObject.Find(n);
            if (!go) { Debug.Log("RUIN placed MISSING " + n); continue; }
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            Debug.Log(string.Format("RUIN placed {0} pos={1} minY={2:F2} maxY={3:F2} size={4}",
                n, go.transform.position.ToString("F2"), b.min.y, b.max.y, b.size.ToString("F2")));
        }
        Debug.Log("RUIN PASS SAVED");
        EditorApplication.Exit(0);
    }
}
