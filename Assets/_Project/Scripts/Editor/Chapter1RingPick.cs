using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Exact screen pick from the two acceptance cameras, to name the ring-shaped object
/// over the doorway and the standing figure off the south-east corner. Both read as
/// built props, neither has a collider, so they are found by triangle intersection
/// (Moller-Trumbore) rather than by physics. Read-only.
/// </summary>
public static class Chapter1RingPick
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const int RW = 1280, RH = 720;

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static bool Hit(Vector3 o, Vector3 d, float maxT, Vector3 a, Vector3 b, Vector3 c, out float t)
    {
        t = 0f;
        Vector3 e1 = b - a, e2 = c - a;
        Vector3 p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (Mathf.Abs(det) < 1e-8f) return false;
        float inv = 1f / det;
        Vector3 tt = o - a;
        float u = Vector3.Dot(tt, p) * inv;
        if (u < 0f || u > 1f) return false;
        Vector3 q = Vector3.Cross(tt, e1);
        float v = Vector3.Dot(d, q) * inv;
        if (v < 0f || u + v > 1f) return false;
        t = Vector3.Dot(e2, q) * inv;
        return t > 0.01f && t < maxT;
    }

    static List<MeshFilter> meshes;

    static void Shoot(StringBuilder sb, Camera cam, string label, Vector2[] pts)
    {
        sb.AppendLine($"--- {label}");
        foreach (var pt in pts)
        {
            var ray = cam.ScreenPointToRay(new Vector3(pt.x * RW, pt.y * RH));
            var hits = new List<(float t, string path, int tris)>();
            foreach (var mf in meshes)
            {
                var mesh = mf.sharedMesh;
                var m = mf.transform.worldToLocalMatrix;
                var o = m.MultiplyPoint3x4(ray.origin);
                var d = m.MultiplyVector(ray.direction);
                var verts = mesh.vertices;
                var tris = mesh.triangles;
                float best = 9999f;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                    if (Hit(o, d, best, verts[tris[i]], verts[tris[i + 1]], verts[tris[i + 2]], out float tt))
                        best = tt;
                if (best >= 9999f) continue;
                hits.Add((best, Path(mf.transform), tris.Length / 3));
            }
            hits.Sort((a, b) => a.t.CompareTo(b.t));
            sb.AppendLine($"  screen=({pt.x:F2},{pt.y:F2}) hits={hits.Count}");
            for (int i = 0; i < hits.Count && i < 4; i++)
                sb.AppendLine($"    #{i} t={hits[i].t:F2} {hits[i].path} tris={hits[i].tris}");
        }
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var hutGo = GameObject.Find("Chapter1 StoneHut");
        if (!hutGo) { Debug.LogError("RING no hut"); EditorApplication.Exit(1); return; }
        var hut = hutGo.transform;

        var cam = Camera.main;
        cam.fieldOfView = 54f;

        meshes = new List<MeshFilter>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) continue;
            if (mf.sharedMesh.vertexCount > 40000) continue;
            meshes.Add(mf);
        }

        var mark = GameObject.Find("Chapter1 door mark");
        Vector3 door = mark ? mark.transform.position : hut.TransformPoint(new Vector3(-0.90f, 0f, 2.35f));
        Vector3 out3 = door - hut.position; out3.y = 0f; out3.Normalize();

        var sb = new StringBuilder();
        sb.AppendLine($"RING meshes={meshes.Count} door={V(door)} out={V(out3)}");

        // camera A: just outside the door, the frame that shows the ring
        cam.transform.position = door + out3 * 4.6f + Vector3.up * 1.60f;
        cam.transform.rotation = Quaternion.LookRotation(door + Vector3.up * 1.15f - cam.transform.position);
        Shoot(sb, cam, "A over-door ring", new[]
        {
            new Vector2(0.78f, 0.90f), new Vector2(0.80f, 0.86f),
            new Vector2(0.74f, 0.93f), new Vector2(0.86f, 0.92f),
            new Vector2(0.93f, 0.78f),
        });

        // camera B: three-quarter view, the frame that shows the figure at bottom-left
        cam.transform.position = hut.TransformPoint(new Vector3(-8.60f, 2.85f, 9.20f));
        cam.transform.rotation = Quaternion.LookRotation(hut.TransformPoint(new Vector3(0f, 1.20f, 0f)) - cam.transform.position);
        Shoot(sb, cam, "B south-east figure", new[]
        {
            new Vector2(0.05f, 0.17f), new Vector2(0.07f, 0.10f),
            new Vector2(0.03f, 0.13f), new Vector2(0.90f, 0.72f),
        });

        Debug.Log(sb.ToString());
        Debug.Log("RING done");
        EditorApplication.Exit(0);
    }
}
