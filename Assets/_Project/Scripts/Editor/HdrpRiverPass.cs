using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class HdrpRiverPass
{
 const string Root="Assets/_Project/HDRP";
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var asset=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(Root+"/Pipeline.asset");var settings=asset.currentPlatformRenderPipelineSettings;settings.supportWater=true;asset.currentPlatformRenderPipelineSettings=settings;EditorUtility.SetDirty(asset);
   foreach(var n in new[]{"North","South"}){
     var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/"+n+".asset");
     if(!p.TryGet<WaterRendering>(out var wr)){wr=p.Add<WaterRendering>(true);wr.name="WaterRendering";AssetDatabase.AddObjectToAsset(wr,p);}
     wr.enable.Override(true);wr.ambientProbeDimmer.Override(.45f);EditorUtility.SetDirty(wr);EditorUtility.SetDirty(p);
   }
   foreach(var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)){
     var data=cam.GetComponent<HDAdditionalCameraData>();if(!data)continue;
     data.customRenderingSettings=true;
     data.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Water,true);
     data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Water]=true;
   }
   var creek=GameObject.Find("CreekWater_Full");var mr=creek.GetComponent<MeshRenderer>();
   Debug.Log("RIVER existing mesh bounds="+mr.bounds+" verts="+creek.GetComponent<MeshFilter>().sharedMesh.vertexCount);
   var water=creek.GetComponent<WaterSurface>();if(!water)water=creek.AddComponent<WaterSurface>();
   water.surfaceType=WaterSurfaceType.River;water.geometryType=WaterGeometryType.Custom;water.meshRenderers.Clear();water.meshRenderers.Add(mr);
   water.refractionColor=new Color(.21f,.32f,.24f);water.scatteringColor=new Color(.025f,.075f,.057f);water.absorptionDistance=3.5f;
   water.largeWindSpeed=5f;water.ripplesWindSpeed=6f;water.largeCurrentSpeedValue=1.3f;water.ripplesCurrentSpeedValue=1.3f;
   water.startSmoothness=.86f;water.endSmoothness=.72f;water.foam=false;
   mr.enabled=false;
   var terrain=Terrain.activeTerrain;var td=terrain.terrainData;
   Debug.Log("TERRAIN "+AssetDatabase.GetAssetPath(td)+" alphamap="+td.alphamapWidth+"x"+td.alphamapHeight+" size="+td.size);
   foreach(var layer in td.terrainLayers)Debug.Log("TERRAIN LAYER "+layer.name+" color="+AssetDatabase.GetAssetPath(layer.diffuseTexture)+" normal="+AssetDatabase.GetAssetPath(layer.normalMapTexture)+" tile="+layer.tileSize);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("RIVER pass complete");EditorApplication.Exit(0);
 }
}
