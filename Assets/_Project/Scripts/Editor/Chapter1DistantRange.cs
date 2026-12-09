using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the ring of distant ridges that closes the horizon outside the terrain.
///
/// The terrain is 256 x 256 with its highest ground around y 60, and every north-going
/// ray from the playable area hits a bank within 30 m - so a mountain has to live
/// outside the terrain and stand taller than its rim. That is what this is: one mesh
/// ring at 300..520 m, its ridge line a sum of sines with one deliberate peak to the
/// north, drawn with an unlit haze shader because the scene's exp2 fog would otherwise
/// erase anything past 150 m.
///
/// Idempotent: rebuilds "Chapter1 Distant range" from scratch, then saves.
/// </summary>
public static class Chapter1DistantRange
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string ShaderPath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/DistantRange.shader";
    const string MatPath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/DistantRange.mat";
    const string RootName = "Chapter1 Distant range";

    // map centre and the ring, all in world space
    const float CX = 128f, CZ = 128f;
    const float RIn = 250f, ROut = 900f;   // starts at the terrain rim, ends past the far clip of the boom
    const int Seg = 320;          // around
    const int Rings = 14;         // foot to crest

    const string Out = "../../outputs/Chapter1/north";
    const int RW = 1280, RH = 720;

    // --- ridge profile -------------------------------------------------------
    // Base height + three sines + a single peak to the north (+Z, i.e. angle PI/2).
    static float Ridge(float a)
    {
        float north = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f) * Mathf.Deg2Rad, 2f)
                                / (2f * 0.20f * 0.20f));
        return 104f
             + 32f * Mathf.Sin(3f * a + 1.1f)
             + 21f * Mathf.Sin(7f * a + 2.3f)
             + 10f * Mathf.Sin(13f * a + 0.7f)
             + 7f * Mathf.Sin(23f * a + 0.3f)
             + 118f * north;                       // the northern mountain
    }

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var camera = Camera.main;
        camera.transform.position = pos;
        camera.transform.rotation = Quaternion.LookRotation(look - pos);
        camera.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Path.Combine(Out, label + ".png"), tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);
    }

    static Mesh Build()
    {
        var verts = new Vector3[(Seg + 1) * Rings];
        var uvs = new Vector2[verts.Length];
        var tris = new int[Seg * (Rings - 1) * 6];

        for (int r = 0; r < Rings; r++)
        {
            float t = r / (float)(Rings - 1);
            float radius = Mathf.Lerp(RIn, ROut, Mathf.Pow(t, 0.85f));
            for (int s = 0; s <= Seg; s++)
            {
                float a = s / (float)Seg * Mathf.PI * 2f;
                float crest = Ridge(a);

                // silhouette, not a surface: the profile rises fast then flattens to the crest
                // The first ring is sunk so the mesh passes under the terrain rim; without
                // that, standing on high ground shows the skirt hanging in mid-air. The
                // slope then rises slowly over 650 m, which is what keeps it reading as
                // distance instead of as a wall at the edge of the map.
                float y;
                if (r == 0) y = -80f;
                else
                {
                    float k = Mathf.Pow((r - 1) / (float)(Rings - 2), 0.55f);
                    y = Mathf.Lerp(-60f, crest, k);
                    y += Mathf.Sin(a * 9f + r * 1.7f) * 26f * (1f - k) * k * 4f;   // spurs and gullies
                }

                int i = r * (Seg + 1) + s;
                verts[i] = new Vector3(CX + Mathf.Cos(a) * radius, y, CZ + Mathf.Sin(a) * radius);
                uvs[i] = new Vector2(s / (float)Seg, t);
            }
        }

        int w = 0;
        for (int r = 0; r < Rings - 1; r++)
            for (int s = 0; s < Seg; s++)
            {
                int a0 = r * (Seg + 1) + s, a1 = a0 + 1;
                int b0 = (r + 1) * (Seg + 1) + s, b1 = b0 + 1;
                tris[w++] = a0; tris[w++] = b0; tris[w++] = a1;
                tris[w++] = a1; tris[w++] = b0; tris[w++] = b1;
            }

        var mesh = new Mesh { name = "DistantRange" };
        mesh.indexFormat = verts.Length > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Removes the ring. It was built to prove whether a range can be seen
    /// from the map at all; the answer was no, and the sliver that did show through the
    /// canopy read as a blue cut-out, so the object does not stay in the scene.</summary>
    public static void Clear()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var old = GameObject.Find(RootName);
        if (old) { Object.DestroyImmediate(old); Debug.Log("RANGE removed"); }
        else Debug.Log("RANGE nothing to remove");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorApplication.Exit(0);
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var old = GameObject.Find(RootName);
        if (old) Object.DestroyImmediate(old);

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (!shader) { Debug.LogError("RANGE shader missing"); EditorApplication.Exit(1); return; }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.shader = shader;
        mat.SetColor("_Foot", new Color(0.165f, 0.255f, 0.335f));
        mat.SetColor("_Peak", new Color(0.115f, 0.175f, 0.235f));
        mat.SetColor("_Mist", new Color(0.150f, 0.275f, 0.365f));
        mat.SetFloat("_MistHeight", 240f);
        mat.SetFloat("_MistAmount", 0.34f);
        mat.SetFloat("_Fade", 0.10f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        var go = new GameObject(RootName);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = Build();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        Debug.Log($"RANGE built verts={mf.sharedMesh.vertexCount} rings={Rings} seg={Seg}");

        // frames: where the range should actually be seen from
        var hut = GameObject.Find("Chapter1 StoneHut");
        Vector3 c = hut ? hut.transform.position : new Vector3(128f, 21f, 187f);
        Snap("r-bridge", new Vector3(128f, 16.2f, 120f), new Vector3(128f, 40f, 400f));
        Snap("r-south-bank", new Vector3(128f, 21f, 100f), new Vector3(128f, 50f, 400f));
        Snap("r-map-centre", new Vector3(128f, 40f, 160f), new Vector3(128f, 55f, 400f));
        Snap("r-hut-north", new Vector3(c.x, c.y + 22f, c.z + 6f), new Vector3(c.x, c.y + 40f, c.z + 300f));
        Snap("r-edge", new Vector3(128f, 62f, 250f), new Vector3(128f, 90f, 700f));
        Snap("r-look-up", new Vector3(128f, 21.6f, 177f), new Vector3(128f, 90f, 520f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("RANGE SAVED");
        EditorApplication.Exit(0);
    }
}
