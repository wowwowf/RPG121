using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Names the rock the player is looking at. Raycasts only find colliders, and the
/// whole question here is which drawn mesh has none, so this walks mesh vertices
/// instead: three sample spheres in front-left of the player, and the meshes whose
/// geometry actually passes through them. For each, it prints the colliders that
/// exist, so it is clear whether the piece is entirely intangible or only partly
/// covered.
/// </summary>
public static class Chapter1RockProbe
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
    static string B(Bounds b) => $"{V(b.min)}..{V(b.max)}";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);

        MonoBehaviour move = null;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            if (m && m.GetType().Name == "PlayerMove") { move = m; break; }
        if (!move) { Debug.LogError("ROCK no player"); EditorApplication.Exit(1); return; }

        var player = move.transform;
        var cam = Camera.main;
        Vector3 look = cam ? cam.transform.forward : player.forward;
        look.y = 0f; look.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, look).normalized;

        // three points up the left side of the view, at knee, chest and head
        var spots = new List<Vector3>
        {
            player.position + look * 2.0f - right * 1.7f + Vector3.up * 0.9f,
            player.position + look * 3.0f - right * 2.2f + Vector3.up * 1.7f,
            player.position + look * 3.8f - right * 2.6f + Vector3.up * 2.5f
        };
        var sb = new StringBuilder();
        sb.AppendLine($"ROCK player={V(player.position)} look={V(look)} right={V(right)}");
        foreach (var s in spots) sb.AppendLine($"  spot {V(s)}  solid={Physics.CheckSphere(s, 0.55f, ~0, QueryTriggerInteraction.Ignore)}");

        // which drawn meshes pass through those points
        var score = new Dictionary<Renderer, int>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r || !r.enabled || !r.gameObject.scene.IsValid()) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            var verts = mesh.vertices;
            if (verts.Length > 300000) continue;
            var m = mf.transform.localToWorldMatrix;
            int n = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                var w = m.MultiplyPoint3x4(verts[i]);
                foreach (var s in spots) if ((w - s).sqrMagnitude < 1.0f) { n++; break; }
            }
            if (n > 0) score[r] = n;
        }

        var list = new List<KeyValuePair<Renderer, int>>(score);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));
        sb.AppendLine($"ROCK meshes through those points ({list.Count}):");
        foreach (var kv in list)
        {
            var r = kv.Key;
            var mf = r.GetComponent<MeshFilter>();
            var cols = r.GetComponentsInChildren<Collider>(true);
            var cd = new List<string>();
            foreach (var c in cols)
                cd.Add($"{c.GetType().Name}{(c.enabled ? "" : "(off)")} {B(c.bounds)}");
            sb.AppendLine($"  {r.name} <{(r.transform.parent ? r.transform.parent.name : "-")}> " +
                          $"verts={mf.sharedMesh.vertexCount} tris={mf.sharedMesh.triangles.Length / 3} " +
                          $"bounds={B(r.bounds)} hits={kv.Value}");
            sb.AppendLine($"      colliders: {(cd.Count == 0 ? "NONE" : string.Join(" | ", cd))}");
        }

        // and the whole hierarchy of the big limestone, so the fix can target a name
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            if (!go.scene.IsValid()) continue;
            if (!go.name.Contains("limestone") && !go.name.Contains("Carved")) continue;
            sb.AppendLine($"ROCK node '{go.name}' active={go.activeInHierarchy} pos={V(go.transform.position)}");
            foreach (var c in go.GetComponents<Collider>())
                sb.AppendLine($"    self {c.GetType().Name} enabled={c.enabled} {B(c.bounds)}");
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                sb.AppendLine($"    child {c.name} {c.GetType().Name} enabled={c.enabled} {B(c.bounds)}");
        }

        Debug.Log(sb.ToString());
        Debug.Log("ROCK done");
        EditorApplication.Exit(0);
    }
}
