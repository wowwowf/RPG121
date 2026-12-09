using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
using System.IO;
public static class HdrpForestColorPass
{
 const string Root="Assets/_Project/HDRP";
 static Texture2D ColorMap(string src,string name,bool grass){
   var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(src));var a=t.GetPixels32();
   for(int i=0;i<a.Length;i++){
      var q=a[i];float lum=.25f*q.r+.65f*q.g+.1f*q.b;
      float detail=Mathf.Clamp((lum-100)*.80f+100,0,255);
      float r=grass?detail*.50f:detail*.68f,g=grass?detail*.70f:detail*.57f,b=grass?detail*.32f:detail*.43f;
      a[i]=new Color32((byte)Mathf.Clamp(r,0,255),(byte)Mathf.Clamp(g,0,255),(byte)Mathf.Clamp(b,0,255),255);
   }
   t.SetPixels32(a);t.Apply();string path=Root+"/Textures/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
   AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var terrain=Terrain.activeTerrain;
   var grass=ColorMap("Assets/_Project/Art/Textures/ForestGround/textures/grass_ground_diff_2k.jpg","South woodland grass color",true);
   var soil=ColorMap("Assets/_Project/Art/Textures/ForestGround/textures/forest_ground_04_diff_2k.jpg","South worn earth color",false);
   var leaves=ColorMap("Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork/leaves_forest_ground_diff_2k.jpg","South fallen leaf color",false);
   var layers=terrain.terrainData.terrainLayers;
   layers[0].diffuseTexture=grass;layers[1].diffuseTexture=soil;layers[3].diffuseTexture=leaves;
   for(int i=0;i<6;i++){layers[i].diffuseRemapMax=Vector4.one;EditorUtility.SetDirty(layers[i]);}
   var light=GameObject.Find("Ancient alder cool opening fill");if(!light)light=new GameObject("Ancient alder cool opening fill");
   light.transform.position=new Vector3(126,20,139);light.transform.rotation=Quaternion.LookRotation(new Vector3(128,18,147)-light.transform.position);
   var l=light.GetComponent<Light>();if(!l)l=light.AddComponent<Light>();if(!light.GetComponent<HDAdditionalLightData>())light.AddComponent<HDAdditionalLightData>();
   l.type=LightType.Spot;l.intensity=600;l.range=18;l.spotAngle=82;l.innerSpotAngle=45;l.color=new Color(.54f,.72f,.89f);l.shadows=LightShadows.Soft;
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("FOREST COLOR pass complete");EditorApplication.Exit(0);
 }
}
