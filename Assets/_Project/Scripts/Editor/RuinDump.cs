using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RuinDump
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sb = new StringBuilder();
        string[] names =
        {
            "Roofless watch and broken arch", "Daylight register - old stone table", "Watch gate masonry",
            "Carved grey limestone", "Limestone memorial footing", "Rain polished flagstones",
            "Blasted West abutment", "Blasted East abutment", "East ruined curtain",
            "North gate - the astronomer's vigil", "Northern watch - broken gateway",
            "Alder", "Alder embedded in the chapel", "Weathered stone fragments"
        };
        foreach (var n in names)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name != n || !go.scene.IsValid()) continue;
                var rs = go.GetComponentsInChildren<Renderer>();
                bool has = rs.Length > 0;
                var b = new Bounds();
                if (has)
                {
                    b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                }
                sb.AppendLine(string.Format("{0}|active={1}|children={2}|renderers={3}|center={4}|size={5}|minY={6:F2}|rot={7}",
                    go.name, go.activeInHierarchy, go.transform.childCount, rs.Length,
                    has ? b.center.ToString("F2") : "n/a", has ? b.size.ToString("F2") : "n/a",
                    has ? b.min.y : 0f, go.transform.eulerAngles.ToString("F0")));
                if (has)
                    sb.AppendLine("   mats: " + string.Join(", ", System.Array.ConvertAll(rs[0].sharedMaterials, m => m ? m.name : "null")));
                foreach (Transform c in go.transform)
                    sb.AppendLine("   child: " + c.name);
            }
        }
        var t = Terrain.activeTerrain;
        sb.AppendLine("TERRAIN height at (128,192)=" + t.SampleHeight(new Vector3(128, 0, 192)) + " tpos=" + t.transform.position);
        sb.AppendLine("CAMERA " + Camera.main.transform.position.ToString("F2") + " fwd=" + Camera.main.transform.forward.ToString("F2"));
        File.WriteAllText("../../outputs/Chapter1/ruin-bounds.txt", sb.ToString());
        Debug.Log("RUINDUMP done");
        EditorApplication.Exit(0);
    }
}
