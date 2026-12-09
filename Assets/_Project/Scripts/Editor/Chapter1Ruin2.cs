using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// Third pass over the ruin: real roof opening + slabs, physical light through the gap,
/// masonry joints on the stone, the alder's claw-like tubes taken out, hanging roots in.
/// Safe to re-run: every object it owns is rebuilt from scratch.
/// </summary>
public static class Chapter1Ruin2
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Chapter = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/";
    const string Models = "Assets/_Project/Art/Models/Chapter1/";

    static Transform group;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("RUIN2 no hut"); EditorApplication.Exit(1); return; }
        var hutY = hut.transform.position.y;
        var yaw = hut.transform.eulerAngles.y;

        var stone = Masonry(hut, "Chapter1 StoneHut.mat", new Color(0.62f, 0.68f, 0.72f));
        var wallMat = Masonry(GameObject.Find("Chapter1 WallA"), "Chapter1 WallA.mat", new Color(0.60f, 0.66f, 0.70f));
        var wallMatB = Masonry(GameObject.Find("Chapter1 WallB"), "Chapter1 WallB.mat", new Color(0.60f, 0.66f, 0.70f));
        ApplyMaterial(hut, stone);
        ApplyMaterial(GameObject.Find("Chapter1 WallA"), wallMat);
        ApplyMaterial(GameObject.Find("Chapter1 WallB"), wallMatB);

        // ---- roof: two surviving slabs, one finger apart, resting on the wall head
        foreach (var n in new[] { "Roof slab west", "Roof slab east" })
        {
            var old = GameObject.Find(n);
            if (old) Object.DestroyImmediate(old);
        }
        // the opening stays inside the wall head: slabs oversail it slightly and seal the room
        var rb = hut.GetComponentsInChildren<Renderer>();
        var hb = rb[0].bounds;
        for (int i = 1; i < rb.Length; i++) hb.Encapsulate(rb[i].bounds);
        var gap = 0.12f;
        var rise = hb.max.y - 1.02f;
        var innerX = hb.size.x * 0.372f;     // half of the roofed span; 1.86 m on the 5.0 m original, stays proportional if the hut is rescaled
        var depth = hb.size.z - 0.55f;
        var midX = hb.center.x;
        var midZ = hb.center.z;
        var westW = innerX - gap * 0.5f;
        Slab("Roof slab west", new Vector3(midX - gap * 0.5f - westW * 0.5f, hutY + rise, midZ),
             new Vector3(westW, 0.30f, depth), yaw, stone);
        Slab("Roof slab east", new Vector3(midX + gap * 0.5f + westW * 0.5f, hutY + rise + 0.03f, midZ),
             new Vector3(westW, 0.30f, depth - 0.08f), yaw, stone);
        Debug.Log($"RUIN2 roof rise={rise:F2} hbMax={hb.max.y:F2} depth={depth:F2}");

        // ---- table sits on the beam's axis
        var table = GameObject.Find("Chapter1 StoneTable");
        if (table)
        {
            var slot = hut.transform.TransformPoint(new Vector3(0f, 0f, 0.05f));
            table.transform.position = new Vector3(slot.x, hutY + 0.02f, slot.z);
            table.transform.rotation = Quaternion.Euler(0f, yaw + 4f, 0f);
        }

        // ---- the light now comes from above the slabs, so the gap does the shaping
        var lamp = GameObject.Find("Daylight through the roof crack");
        if (lamp)
        {
            lamp.transform.position = hut.transform.TransformPoint(new Vector3(0f, 6.4f, 0.05f));
            lamp.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            var l = lamp.GetComponent<Light>();
            l.intensity = 6.0f;
            l.range = 9f;
            l.spotAngle = 12f;
            l.innerSpotAngle = 7f;
            l.shadows = LightShadows.Soft;
        }

        var oldShaft = GameObject.Find("The last finger of morning");
        if (oldShaft) Object.DestroyImmediate(oldShaft);
        var shaftMat = AssetDatabase.LoadAssetAtPath<Material>(Chapter + "Daylight shaft.mat");
        if (shaftMat)
        {
            shaftMat.SetFloat("_Intensity", 0.04f);
            shaftMat.SetFloat("_Softness", 6f);
            shaftMat.SetColor("_Color", new Color(1f, 0.92f, 0.76f));
            EditorUtility.SetDirty(shaftMat);
        }
        var s0 = hut.transform.TransformPoint(new Vector3(0f, 3.28f, 0.05f));
        var bottom = hutY + 0.96f;
        ShaftQuad("The last finger of morning", new Vector3(s0.x, bottom, s0.z), yaw,
                  0.34f, 0.34f, s0.y - bottom, shaftMat);

        // ---- the claw: the procedural buttress tubes leave the frame
        var buttress = GameObject.Find("Buttresses of the alder");
        if (buttress)
        {
            buttress.SetActive(false);
            Debug.Log("RUIN2 buttress tubes hidden");
        }

        // the old procedural wires are replaced by the scanned strand bundle
        var wires = GameObject.Find("Hanging strands under the alder");
        if (wires) wires.SetActive(false);

        // the bridge lantern was lighting the whole north bank; keep it as a pool at the post
        foreach (var n in new[] { "NorthBridgeLantern_Test", "Lantern spill across boards" })
        {
            var go = GameObject.Find(n);
            var l = go ? go.GetComponent<Light>() : null;
            if (!l) continue;
            l.intensity = n == "NorthBridgeLantern_Test" ? 1.15f : 0.55f;
            l.range = Mathf.Min(l.range, 14f);
            EditorUtility.SetDirty(l);
        }

        // ---- hanging roots under the crown
        var rootsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "HangingRoots/HangingRoots.fbx");
        var rootMat = RootMaterial();
        var holder = GameObject.Find("Hanging roots under the alder crown");
        if (holder) Object.DestroyImmediate(holder);
        var hg = new GameObject("Hanging roots under the alder crown").transform;
        var ground = 0f;
        var terrain = Terrain.activeTerrain;
        if (terrain) ground = terrain.SampleHeight(new Vector3(127.7f, 0, 150.0f)) + terrain.transform.position.y;
        var places = new[]
        {
            new Vector4(126.35f, 149.55f, 6.85f, 0.92f),
            new Vector4(127.30f, 150.95f, 6.55f, 1.05f),
            new Vector4(128.75f, 149.20f, 7.10f, 0.85f),
            new Vector4(129.30f, 151.35f, 6.30f, 0.78f)
        };
        foreach (var p in places)
        {
            if (!rootsPrefab) break;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(rootsPrefab, hg);
            inst.name = $"Hanging roots {p.x:F1}/{p.y:F1}";
            // model is 3.2 m long with its pivot at the lowest tip, so lift it to the crown
            inst.transform.position = new Vector3(p.x, ground + p.z, p.y);
            inst.transform.rotation = Quaternion.Euler(0f, (p.x * 31f + p.y * 17f) % 360f, 0f);
            inst.transform.localScale = Vector3.one * p.w;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = rootMat;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
        }
        Debug.Log($"RUIN2 hanging roots placed {hg.childCount}");

        // ---- the pale rubble by the foot reads as chalk; bring it into the palette
        var rubble = GameObject.Find("Rubble around the alder foot");
        if (rubble) foreach (var r in rubble.GetComponentsInChildren<Renderer>())
        {
            var m = r.sharedMaterial;
            if (m && m.HasProperty("_Tint")) { m.SetColor("_Tint", new Color(0.52f, 0.56f, 0.55f)); EditorUtility.SetDirty(m); }
            if (m && m.HasProperty("_Wet")) { m.SetFloat("_Wet", 0.5f); EditorUtility.SetDirty(m); }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("RUIN2 SAVED");
        EditorApplication.Exit(0);
    }


    static void ShaftQuad(string name, Vector3 baseCentre, float yaw, float width, float depth, float height, Material mat)
    {
        var go = new GameObject(name);
        go.transform.position = baseCentre;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var verts = new List<Vector3>
        {
            new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
            new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f),
            new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f),
            new Vector3(0f, 1f, -0.5f), new Vector3(0f, 1f, 0.5f)
        };
        var uvs = new List<Vector2>
        {
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1),
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1)
        };
        var tris = new[] { 0,2,1, 2,3,1, 4,6,5, 6,7,5 };
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        go.transform.localScale = new Vector3(width, height, depth);
    }

    static Material Masonry(GameObject target, string assetName, Color tint)
    {
        var src = target ? target.GetComponentInChildren<MeshRenderer>().sharedMaterial : null;
        var mat = new Material(Shader.Find("Chapter1/Masonry detail"));
        if (src)
        {
            if (src.HasProperty("_MainTex")) mat.SetTexture("_MainTex", src.GetTexture("_MainTex"));
            if (src.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
        }
        mat.SetColor("_Color", tint);
        mat.SetFloat("_Course", 0.30f);
        mat.SetFloat("_Block", 0.58f);
        mat.SetFloat("_Joint", 0.028f);
        mat.SetFloat("_JointDark", 0.62f);
        mat.SetFloat("_Wet", 0.14f);
        mat.SetFloat("_Rough", 0.92f);
        var path = Chapter + assetName;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material RootMaterial()
    {
        var mat = new Material(Shader.Find("Standard"));
        var dir = Models + "HangingRoots/";
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "HangingRoots_basecolor.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "HangingRoots_normal.jpg");
        mat.SetTexture("_MainTex", albedo);
        if (normal) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Glossiness", 0.12f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetColor("_Color", new Color(0.62f, 0.64f, 0.62f));
        var path = Chapter + "Hanging roots.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void ApplyMaterial(GameObject go, Material mat)
    {
        if (!go) return;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
    }

    static GameObject Slab(string name, Vector3 pos, Vector3 size, float yaw, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.AddComponent<BoxCollider>();
        return go;
    }
}
