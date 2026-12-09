using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Re-imports the rebuilt StoneHut and reports where the new wall window ended up,
/// then shoots it from inside and from outside. The window is cut in build_hut.py,
/// so the only thing worth checking here is that the opening survived the FBX
/// round trip at the right place and the right size - and that it does not let a
/// player through (collision is still a solid box wall on purpose).
///
/// Run: -executeMethod Chapter1WindowShot.Run
/// </summary>
public static class Chapter1WindowShot
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Fbx = "Assets/_Project/Art/Models/Chapter1/StoneHut/StoneHut.fbx";
    const string Out = "../../../outputs/Chapter1/window/";
    const int RW = 960, RH = 540;

    // the opening as cut in build_hut.py, in the model's own coordinates
    const float W = 7.30f, D = 5.90f, T = 0.72f;

    public static void Run()
    {
        AssetDatabase.ImportAsset(Fbx, ImportAssetOptions.ForceUpdate);
        EditorSceneManager.OpenScene(ScenePath);

        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("WINDOW no hut"); EditorApplication.Exit(1); return; }
        var mf = hut.GetComponentInChildren<MeshFilter>();
        if (!mf || !mf.sharedMesh) { Debug.LogError("WINDOW no mesh"); EditorApplication.Exit(1); return; }
        var mesh = mf.sharedMesh;

        var sb = new System.Text.StringBuilder("WINDOW\n");
        sb.AppendLine($"  mesh '{mesh.name}' verts={mesh.vertexCount} tris={mesh.triangles.Length / 3}");
        sb.AppendLine($"  bounds {mesh.bounds.min.ToString("F2")} .. {mesh.bounds.max.ToString("F2")}");

        // Walk the front wall and find the run with no vertices between sill and
        // head height. Two runs exist at chest height (door + window); the window
        // is the short one, and sitting high, so scan above the door head instead.
        var toLocal = hut.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        const float bin = 0.04f;
        int n = Mathf.CeilToInt(W / bin);
        var count = new int[n];
        foreach (var v in mesh.vertices)
        {
            var p = toLocal.MultiplyPoint3x4(v);
            if (p.z < D / 2f - T - 0.06f || p.z > D / 2f + 0.14f) continue;
            if (p.y < 1.15f || p.y > 1.62f) continue;          // above the sill, below the head
            count[Mathf.Clamp(Mathf.FloorToInt((p.x + W / 2f) / bin), 0, n - 1)]++;
        }
        // Every run with no vertices at this height is a hole. The doorway is the
        // wide one; the window is the narrow one, so pick by width, not by length.
        int bestStart = -1, best = 0, run = 0, start = 0;
        var runs = new System.Collections.Generic.List<Vector2Int>();
        for (int k = 0; k <= n; k++)
        {
            bool empty = k < n && count[k] == 0;
            if (empty) { if (run == 0) start = k; run++; }
            else
            {
                if (run > 0) runs.Add(new Vector2Int(start, run));
                if (run > best) { best = run; bestStart = start; }
                run = 0;
            }
        }
        foreach (var r in runs)
            sb.AppendLine($"  gap at x {(r.x * bin - W / 2f):F2} .. {(r.x + r.y) * bin - W / 2f:F2} ({(r.y * bin):F2} wide)");
        var pick = runs.Find(r => r.y * bin > 0.45f && r.y * bin < 0.90f);
        if (pick.y == 0) { sb.AppendLine("  NO WINDOW-SIZED GAP FOUND"); Debug.Log(sb.ToString()); EditorApplication.Exit(1); return; }
        bestStart = pick.x; best = pick.y;

        float a = bestStart * bin - W / 2f, b = (bestStart + best) * bin - W / 2f;
        sb.AppendLine($"  opening spans x {a:F3} .. {b:F3}  width {b - a:F3}  (target 0.62)");

        // vertical extent: probe columns inside the opening
        float yLo = 99f, yHi = -99f;
        // gap in height across the opening
        int ny = Mathf.CeilToInt(3.2f / bin);
        var hcount = new int[ny];
        foreach (var v in mesh.vertices)
        {
            var p = toLocal.MultiplyPoint3x4(v);
            if (p.z < D / 2f - T - 0.06f || p.z > D / 2f + 0.14f) continue;
            if (p.x < a || p.x > b) continue;
            int ix = Mathf.Clamp(Mathf.FloorToInt(p.y / bin), 0, ny - 1);
            hcount[ix]++;
        }
        int gs = -1, gbest = 0, gcur = 0, gstart = 0;
        for (int k = 0; k < ny; k++)
        {
            if (hcount[k] == 0) { if (gcur == 0) gstart = k; gcur++; if (gcur > gbest) { gbest = gcur; gs = gstart; } }
            else gcur = 0;
        }
        if (gs >= 0) { yLo = gs * bin; yHi = (gs + gbest) * bin; }
        sb.AppendLine($"  opening height {yLo:F2} .. {yHi:F2}  height {yHi - yLo:F2}  (target 0.70)");

        // centre in world space
        float cx = (a + b) * 0.5f, cy = (yLo + yHi) * 0.5f, cz = D / 2f - T * 0.5f;
        Vector3 centre = hut.transform.TransformPoint(new Vector3(cx, cy, cz));
        Vector3 inward = hut.transform.TransformDirection(new Vector3(0f, 0f, -1f));
        Vector3 outward = -inward;
        sb.AppendLine($"  centre world {centre.ToString("F2")}  inward {inward.ToString("F2")}");
        sb.AppendLine($"  hut world rot {hut.transform.eulerAngles.ToString("F1")} pos {hut.transform.position.ToString("F2")}");

        // can a player pass through it? the mesh has a hole, so this catches a
        // collision box that was meant to be the wall being rebuilt with a gap.
        float rad = 0.32f, half = 0.45f;
        var ca = centre + inward * 0.9f + Vector3.up * half;
        var cb = centre + inward * 0.9f - Vector3.up * half;
        bool pass = Physics.CapsuleCast(ca, cb, rad, -inward, out RaycastHit hit, 1.8f, ~0, QueryTriggerInteraction.Ignore);
        sb.AppendLine($"  sideways capsule through window blocked={pass}" + (pass ? $" by '{hit.collider.name}'" : "  <-- SHOULD BE BLOCKED"));

        Snap("w-inside", centre + inward * 2.0f + Vector3.up * 0.10f, centre);
        Snap("w-outside", centre + outward * 2.6f + Vector3.up * 0.55f, centre);
        Snap("w-oblique", centre + inward * 1.6f - hut.transform.TransformDirection(Vector3.right) * 1.1f + Vector3.up * 0.15f, centre);

        sb.AppendLine("  shots in outputs/Chapter1/window/");
        Debug.Log(sb.ToString());
        File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "../../reports/window.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Snap(string label, Vector3 pos, Vector3 look)
    {
        var cam = Camera.main;
        if (!cam) { Debug.Log("WINDOW no camera"); return; }
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos);
        cam.fieldOfView = 54f;
        var rt = RenderTexture.GetTemporary(RW, RH, 24);
        var prior = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(RW, RH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, RW, RH), 0, 0);
        tex.Apply();
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, label + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = prior;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);
    }
}
