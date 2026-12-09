using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class HdrpForestTerrainAudit{
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
  var t=Terrain.activeTerrain;var td=t.terrainData;Debug.Log("TERRAIN mat="+t.materialTemplate.shader.name+" data="+AssetDatabase.GetAssetPath(td)+" basemap="+t.basemapDistance+" drawInstanced="+t.drawInstanced);
  for(int i=0;i<td.terrainLayers.Length;i++){var l=td.terrainLayers[i];Debug.Log("TERRAIN layer "+i+" "+AssetDatabase.GetAssetPath(l)+" "+AssetDatabase.GetAssetPath(l.diffuseTexture));}
  foreach(var x in new[]{120,125,128,135,145}){var a=td.GetAlphamaps((int)(x*2),90,1,1);string s="ALPHA x="+x;for(int i=0;i<a.GetLength(2);i++)s+=" "+a[0,0,i].ToString("F2");Debug.Log(s);}
  EditorApplication.Exit(0);
 }
}
