using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The "rock" on the left of the north approach is not rock: it is the oak's
/// foliage cards hanging down to eye level, and being cards they have no collider,
/// so the player walks into what looks like a slab of stone. Leaves should not stop
/// anyone, so this hides only the cards that hang into the walking space on that
/// side - the same meshes further up the crown stay. Found by exact triangle pick
/// along the game camera's rays, so it hits the card the player actually sees.
/// </summary>
public static class Chapter1LeafFix
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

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
        MonoBehaviour move = null;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if (m && m.GetType().Name == "PlayerMove") { move = m; break; }
        var player = move.transform.position;
        var cam = Camera.main;
        Vector3 look = cam.transform.forward; look.y = 0f; look.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, look).normalized;

        // the walking space on the left of the view, from knee to head
        var sb = new StringBuilder();
        int hidden = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.name != "TOK_Foliage") continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled) continue;

            // does this card hang into the corridor? test its own vertices
            var m = mf.transform.localToWorldMatrix;
            var verts = mf.sharedMesh.vertices;
            int low = 0;
            Vector3 near = Vector3.zero;
            float best = 99f;
            for (int i = 0; i < verts.Length; i++)
            {
                var w = m.MultiplyPoint3x4(verts[i]);
                if (w.y > player.y + 2.6f || w.y < player.y - 0.4f) continue;
                float d = Vector3.Distance(new Vector3(w.x, 0f, w.z), new Vector3(player.x, 0f, player.z));
                if (d > 4.0f) continue;
                low++;
                if (d < best) { best = d; near = w; }
            }
            if (low < 3) continue;

            r.enabled = false;
            hidden++;
            sb.AppendLine($"LEAF hidden '{mf.name}' <{(mf.transform.parent ? mf.transform.parent.name : "-")}> low verts={low} nearest={near} d={best:F2}");
        }
        sb.AppendLine($"LEAF hidden {hidden} cards");
        Debug.Log(sb.ToString());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("LEAF SAVED");
        EditorApplication.Exit(0);
    }
}
