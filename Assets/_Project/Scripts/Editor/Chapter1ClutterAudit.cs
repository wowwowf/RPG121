using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Read-only inventory of everything that renders in the sanctum scene.
///
/// The user keeps spotting stray dark rectangles and an odd radial thing in the water;
/// hunting them one screenshot at a time does not scale, so this dumps every renderer
/// with its mesh, material, shader, size, height above ground and whether it is under
/// the creek surface. Grouped, the culprits show up as a class ("9 opaque quads of the
/// same bark texture") instead of nine separate surprises.
///
/// Also writes the new walking/running speeds into the scene instance, because the
/// serialized values are what actually run - a code default change does nothing here.
///
/// Run: -executeMethod Chapter1ClutterAudit.Run
/// Writes: outputs/Chapter1/clutter/{audit.txt,objects.tsv}
/// </summary>
public static class Chapter1ClutterAudit
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Out = "../../../outputs/Chapter1/clutter/";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sb = new StringBuilder();
        var tsv = new StringBuilder("name\tpath\tmesh\tverts\ttris\tmaterial\tshader\tsx\tsy\tsz\ty\twater\n");

        var all = new List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            if (r && r.gameObject.scene.IsValid()) all.Add(r);
        sb.AppendLine($"renders total {all.Count}");

        float waterY = float.NegativeInfinity;
        foreach (var r in all)
            if (r.name.Contains("CreekWater")) waterY = Mathf.Max(waterY, r.bounds.max.y - 0.02f);
        sb.AppendLine($"creek surface y ~ {waterY:F2}");
        sb.AppendLine();

        sb.AppendLine("=== by mesh+material: count | size | flattest | verts | collider ===");
        foreach (var g in all.GroupBy(Key).OrderByDescending(x => x.Count()))
        {
            var r0 = g.First();
            var b = r0.bounds;
            var mesh = MeshOf(r0);
            sb.AppendLine($"{g.Count(),5}  {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}  flat={Flat(r0):F3}  v={(mesh ? mesh.vertexCount : -1),5}  coll={HasCollider(r0).PadRight(11)}  {Key(r0)}");
        }
        sb.AppendLine();

        // A card is a quad: four vertices, two triangles. Vegetation is made of them on
        // purpose; anything else that is a card and opaque is a stray billboard.
        sb.AppendLine("=== flat opaque cards (min dimension < 0.06, shader not transparent) ===");
        foreach (var r in all.Where(IsFlatOpaqueCard))
        {
            var b = r.bounds;
            sb.AppendLine($"card {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} at {b.center:F1} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} shader={ShaderName(r)} {ObjPath(r)}");
        }
        sb.AppendLine();

        sb.AppendLine("=== under or near the creek surface (vegetation planted in water) ===");
        if (!float.IsNegativeInfinity(waterY))
        {
            foreach (var r in all)
            {
                if (!r.enabled) continue;
                var b = r.bounds;
                if (b.min.y > waterY + 0.10f || b.max.y < waterY - 0.60f) continue;
                if (r.bounds.size.y > 3f) continue;
                sb.AppendLine($"wet y=({b.min.y:F2}..{b.max.y:F2}) size={b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} at {b.center:F1} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} {ObjPath(r)}");
            }
        }
        sb.AppendLine();

        sb.AppendLine("=== big (max dimension > 5 m) ===");
        foreach (var r in all)
        {
            var b = r.bounds;
            float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (max <= 5f) continue;
            sb.AppendLine($"big {max:F1} {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} at {b.center:F1} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} {ObjPath(r)}");
        }

        // Full table, for cross-checking a screenshot against a world position.
        foreach (var r in all)
        {
            var b = r.bounds;
            var mesh = MeshOf(r);
            float water = float.IsNegativeInfinity(waterY) ? 0f : b.min.y - waterY;
            tsv.AppendLine($"{r.name}\t{ObjPath(r)}\t{(mesh ? mesh.name : "-")}\t{(mesh ? mesh.vertexCount : -1)}\t{(mesh ? mesh.triangles.Length / 3 : -1)}\t{(r.sharedMaterial ? r.sharedMaterial.name : "-")}\t{ShaderName(r)}\t{b.size.x:F2}\t{b.size.y:F2}\t{b.size.z:F2}\t{b.center.y:F2}\t{water:F2}");
        }

        // Movement: the scene holds the numbers that run.
        float walk = 2.35f, run = 5.60f;
        int touched = 0;
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (!m || m.GetType().Name != "PlayerMove") continue;
            var so = new SerializedObject(m);
            so.FindProperty("walkSpeed").floatValue = walk;
            so.FindProperty("runSpeed").floatValue = run;
            so.ApplyModifiedPropertiesWithoutUndo();
            touched++;
            sb.AppendLine($"SPEED set on '{m.name}' under '{m.transform.parent?.name}'");
        }
        sb.AppendLine($"SPEED applied to {touched} PlayerMove component(s): walk {walk}, run {run}");

        // Faster feet need a higher ceiling on playback rate, otherwise the cadence
        // compensation saturates and the slide gets worse instead of better.
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (!m || m.GetType().Name != "ProtagonistMoveAnimation") continue;
            var so = new SerializedObject(m);
            var p = so.FindProperty("maxPlayback");
            if (p == null) { sb.AppendLine("GAIT no maxPlayback property"); continue; }
            sb.AppendLine($"GAIT maxPlayback {p.floatValue} -> 2.60");
            p.floatValue = 2.60f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, Out));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "audit.txt"), sb.ToString());
        File.WriteAllText(Path.Combine(dir, "objects.tsv"), tsv.ToString());

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log($"CLUTTER audit written: {all.Count} renderers, groups {all.GroupBy(Key).Count()}, speed on {touched}");
        EditorApplication.Exit(0);
    }

    static Mesh MeshOf(Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf) return mf.sharedMesh;
        var smr = r as SkinnedMeshRenderer;
        return smr ? smr.sharedMesh : null;
    }

    static float Flat(Renderer r)
    {
        var b = r.bounds;
        return Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
    }

    static string ShaderName(Renderer r)
    {
        var m = r.sharedMaterial;
        return m && m.shader ? m.shader.name : "-";
    }

    static bool IsFlatOpaqueCard(Renderer r)
    {
        if (!r.enabled || Flat(r) >= 0.06f) return false;
        var mesh = MeshOf(r);
        if (!mesh || mesh.vertexCount > 4) return false;
        var m = r.sharedMaterial;
        if (!m) return true;
        string s = m.shader ? m.shader.name : "";
        if (s.Contains("RubbleRock") || s.Contains("Foliage") || s.Contains("Shaft") || s.Contains("Water")) return false;
        if (m.renderQueue >= 3000) return false;
        return true;
    }

    static string Key(Renderer r)
    {
        var mesh = MeshOf(r);
        var mat = r.sharedMaterial;
        return $"{(mesh ? mesh.name : "-")}|{(mat ? mat.name : "-")}";
    }

    static string HasCollider(Renderer r)
    {
        var c = r.GetComponentInParent<Collider>();
        return c ? c.GetType().Name : "-";
    }

    static string ObjPath(Renderer r)
    {
        if (!r) return "-";
        var parts = new List<string>();
        var t = r.transform;
        while (t != null && parts.Count < 7) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
