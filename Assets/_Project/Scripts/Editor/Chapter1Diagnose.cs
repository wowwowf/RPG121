using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Read-only inspection of the north-bridge landmark: what sits around the Alder,
// which materials it uses, and how the path mesh meets the terrain.
[InitializeOnLoad]
public static class Chapter1Diagnose
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static readonly string Output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/Chapter1"));

    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene(ScenePath);
            var log = new System.Text.StringBuilder();
            var anchor = new Vector3(127.7f, 18.5f, 150f);
            log.AppendLine("== renderers within 16m of the alder ==");
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
            {
                float d = Vector3.Distance(r.bounds.center, anchor);
                if (d > 16f) continue;
                var m = r.sharedMaterial;
                log.AppendLine(string.Format("{0} | {1} | d={2:F1} | bounds={3} | shader={4}",
                    r.name, r.transform.root.name, d, r.bounds, m ? m.shader.name : "none"));
                if (m)
                {
                    log.AppendLine("   mat=" + m.name + " tex=" + (m.mainTexture ? m.mainTexture.name + " (" + m.mainTexture.width + ")" : "none")
                        + " bump=" + (m.GetTexture("_BumpMap") ? m.GetTexture("_BumpMap").name : "none")
                        + " color=" + m.color.ToString("F2") + " gloss=" + m.GetFloat("_Glossiness"));
                }
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) log.AppendLine("   mesh=" + mf.sharedMesh.name + " verts=" + mf.sharedMesh.vertexCount + " tris=" + mf.sharedMesh.triangles.Length / 3);
            }

            log.AppendLine();
            log.AppendLine("== candidate small trees / canopy pieces near the alder ==");
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>())
            {
                if (!t.name.ToLower().Contains("tree") && !t.name.ToLower().Contains("canopy") && !t.name.ToLower().Contains("pine") && !t.name.ToLower().Contains("willow")) continue;
                float d = Vector3.Distance(t.position, anchor);
                if (d > 30f) continue;
                log.AppendLine(string.Format("{0} | parent={1} | pos={2} | scale={3} | d={4:F1}", t.name, t.parent ? t.parent.name : "root", t.position, t.localScale, d));
            }

            log.AppendLine();
            log.AppendLine("== terrain ==");
            var terrain = Terrain.activeTerrain;
            log.AppendLine("size=" + terrain.terrainData.size + " pos=" + terrain.transform.position);
            for (int i = 0; i < terrain.terrainData.terrainLayers.Length && i < 6; i++)
            {
                var layer = terrain.terrainData.terrainLayers[i];
                log.AppendLine("layer " + i + " " + (layer.diffuseTexture ? layer.diffuseTexture.name : "none") + " tile=" + layer.tileSize + " normal=" + (layer.normalMapTexture ? layer.normalMapTexture.name : "none"));
            }
            log.AppendLine("alphamaps=" + terrain.terrainData.alphamapTextureCount + " res=" + terrain.terrainData.alphamapResolution);

            log.AppendLine();
            log.AppendLine("== path surface object ==");
            var floor = GameObject.Find("Rainwashed moss and leaf litter");
            if (floor)
            {
                var mf = floor.GetComponent<MeshFilter>(); var mr = floor.GetComponent<MeshRenderer>();
                log.AppendLine("verts=" + mf.sharedMesh.vertexCount + " bounds=" + mr.bounds);
                log.AppendLine("mat=" + mr.sharedMaterial.name + " shader=" + mr.sharedMaterial.shader.name);
                foreach (var p in new[] { "_Soil", "_Stone", "_Moss", "_Contact" })
                    log.AppendLine("  " + p + "=" + (mr.sharedMaterial.GetTexture(p) ? mr.sharedMaterial.GetTexture(p).name : "none"));
            }

            log.AppendLine();
            log.AppendLine("== lights ==");
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>())
                log.AppendLine(string.Format("{0} | {1} | {2} | int={3:F2} | pos={4} | shadow={5}", l.name, l.type, ColorUtility.ToHtmlStringRGB(l.color), l.intensity, l.transform.position, l.shadows));

            File.WriteAllText(Path.Combine(Output, "diagnose.txt"), log.ToString());
            Debug.Log("CHAPTER1 DIAGNOSE DONE");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
    }
}
