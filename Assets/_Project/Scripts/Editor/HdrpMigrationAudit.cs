using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class HdrpMigrationAudit
{
    const string Map = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene(Map);
        var renderers=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
        var mats=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().OrderBy(m=>m.shader.name).ThenBy(m=>m.name).ToArray();
        var lines=new List<string>();
        foreach(var mat in mats)
        {
            var props=new List<string>();
            foreach(var n in mat.GetTexturePropertyNames())
            {
                var t=mat.GetTexture(n);
                if(t)props.Add(n+"="+AssetDatabase.GetAssetPath(t));
            }
            lines.Add($"{mat.shader.name} | {mat.name} | {AssetDatabase.GetAssetPath(mat)} | {string.Join(" ; ",props)}");
        }
        File.WriteAllLines(Path.Combine(Application.dataPath,"../hdrp-material-audit.txt"),lines);
        Debug.Log($"HDRP AUDIT active renderers={renderers.Length} materials={mats.Length} shader groups={mats.Select(m=>m.shader.name).Distinct().Count()}");
        foreach(var group in mats.GroupBy(m=>m.shader.name))Debug.Log($"HDRP MATERIAL {group.Key}: {group.Count()}");
        Debug.Log("HDRP PACKAGE shader exists="+(Shader.Find("HDRP/Lit")!=null));
        EditorApplication.Exit(0);
    }
}
