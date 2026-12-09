using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Chapter1TerrainProbe
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        var t = Terrain.activeTerrain;
        var mt = t.materialTemplate;
        Debug.Log("CHAPTER1 TERRAIN material=" + (mt ? mt.name + " shader=" + mt.shader.name : "null")
            + " drawInstanced=" + t.drawInstanced + " heightmapRes=" + t.terrainData.heightmapResolution
            + " basemap=" + t.basemapDistance + " detail=" + t.detailObjectDistance);
        foreach (var l in t.terrainData.terrainLayers)
            Debug.Log("CHAPTER1 TL " + l.name + " tex=" + (l.diffuseTexture ? l.diffuseTexture.name : "none") + " remapMax=" + l.diffuseRemapMax);
        EditorApplication.Exit(0);
    }
}
