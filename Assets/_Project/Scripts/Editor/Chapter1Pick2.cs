using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Exact screen pick for meshes that have no collider. Physics raycasts are blind
/// to exactly the geometry being investigated, so this tests triangles directly
/// (Moller-Trumbore) for every mesh near the camera and reports the nearest hits
/// back to front, with their collider state. Bounds-only picking kept landing on
/// the road surface, whose box wraps the whole corridor.
/// </summary>
public static class Chapter1Pick2
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

    static bool Hit(Vector3 o, Vector3 d, float maxT,
                    Vector3 a, Vector3 b, Vector3 c, out float t)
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

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        if (!cam) { Debug.LogError("PICK2 no camera"); EditorApplication.Exit(1); return; }

        var meshes = new List<MeshFilter>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) continue;
            if (mf.sharedMesh.vertexCount > 40000) continue;
            meshes.Add(mf);
        }

        Vector2[] pts =
        {
            new Vector2(0.23f, 0.47f), new Vector2(0.19f, 0.56f),
            new Vector2(0.28f, 0.38f), new Vector2(0.14f, 0.62f),
            new Vector2(0.32f, 0.50f)
        };

        var sb = new StringBuilder();
        sb.AppendLine($"PICK2 meshes={meshes.Count} cam={V(cam.transform.position)}");
        foreach (var pt in pts)
        {
            var ray = cam.ScreenPointToRay(new Vector3(pt.x * 1920f, pt.y * 1080f));
            var hits = new List<(float t, string name, string parent, int tris, int col)>();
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
                var cols = mf.GetComponentsInChildren<Collider>(true);
                int live = 0;
                foreach (var c in cols) if (c.enabled) live++;
                hits.Add((best, mf.name, mf.transform.parent ? mf.transform.parent.name : "-",
                          tris.Length / 3, live));
            }
            hits.Sort((a, b) => a.t.CompareTo(b.t));
            sb.AppendLine($"PICK2 screen {pt} hits={hits.Count}");
            for (int i = 0; i < hits.Count && i < 5; i++)
                sb.AppendLine($"  #{i} t={hits[i].t:F2} {hits[i].name} <{hits[i].parent}> " +
                              $"tris={hits[i].tris} col={hits[i].col}");
        }
        Debug.Log(sb.ToString());
        Debug.Log("PICK2 done");
        EditorApplication.Exit(0);
    }
}
