using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
using System.IO;
using System.Linq;

public static class HdrpSouthGroundPass
{
 const string Root="Assets/_Project/HDRP";
 const string ScenePath="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 const string Field="Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork";
 static float PathX(float z)=>128f+Mathf.Sin((z-100)*.065f)*3.2f;
 static void Paint(Terrain terrain){
   var old=terrain.terrainData;var path=Root+"/Forest terrain visual pass.asset";
   var td=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
   if(!td){td=Object.Instantiate(old);AssetDatabase.CreateAsset(td,path);}
   terrain.terrainData=td;var tc=terrain.GetComponent<TerrainCollider>();if(tc)tc.terrainData=td;
   int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
     float worldX=terrain.transform.position.x+x/(float)(w-1)*td.size.x;
     float z=terrain.transform.position.z+y/(float)(h-1)*td.size.z;if(z>100)continue;
     float slope=td.GetSteepness(x/(float)(w-1),y/(float)(h-1));
     float n=Mathf.PerlinNoise(worldX*.19f,z*.19f),n2=Mathf.PerlinNoise(worldX*.05f+17,z*.05f);
     float distance=Mathf.Abs(worldX-PathX(z));
     float road=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,3.3f+n*.6f,distance));
     float rock=Mathf.Clamp01((slope-19)/24f)*.7f;
     float soil=(1-road)*(1-rock)*Mathf.Clamp01(.20f+n*.48f);
     float moss=(1-road)*(1-rock-soil)*Mathf.Clamp01((n2-.28f)*1.2f);
     float grass=Mathf.Max(0,1-road-rock-soil-moss);
     float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(93,100,z));
     var target=new float[]{grass,road*.85f+soil*.4f,moss,soil*.6f,road*.15f,rock,0,0,0};
     for(int k=0;k<a.GetLength(2);k++)a[y,x,k]=Mathf.Lerp(a[y,x,k],target[k],blend);
   }
   td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);
 }
 public static float Surface(Terrain terrain,float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
 public static void Place(Transform holder,Terrain terrain,string model,string material,float x,float z,float height,float yaw){
   var source=AssetDatabase.LoadAssetAtPath<GameObject>(model);if(!source)return;
   var wrapper=new GameObject(Path.GetFileNameWithoutExtension(model));wrapper.transform.SetParent(holder,false);
   var go=(GameObject)PrefabUtility.InstantiatePrefab(source,wrapper.transform);
   var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0){Object.DestroyImmediate(wrapper);return;}
   var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+material+".mat");
   foreach(var r in rs){if(mat)r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();}
   Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   wrapper.transform.localScale=Vector3.one*(height/Mathf.Max(.03f,b.size.y));
   b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   wrapper.transform.position+=new Vector3(x-b.center.x,Surface(terrain,x,z)-b.min.y-.035f,z-b.center.z);
   wrapper.transform.RotateAround(new Vector3(x,Surface(terrain,x,z),z),Vector3.up,yaw);
   foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
 }
 static void Props(Terrain terrain){
   var holder=GameObject.Find("South trail natural understory");
   if(holder)Object.DestroyImmediate(holder);
   holder=new GameObject("South trail natural understory");
   var rng=new System.Random(20261208);
   float Next(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
   for(int i=0;i<240;i++){
     float z=Next(10,97),side=i%2==0?-1:1,dist=Next(3.3f,10f);
     float x=PathX(z)+side*dist;float yaw=Next(0,360);
     if(i%7==0){
        var rock="Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_"+(i%6)+".fbx";
        Place(holder.transform,terrain,rock,"002_NorthGate_Scanned ruin assets",x,z,Next(.25f,.75f),yaw);
     }else if(i%4==0){
        Place(holder.transform,terrain,Field+"/fern_02_"+(i%4)+".fbx","007_Scanned fern fronds",x,z,Next(.32f,.62f),yaw);
     }else{
        Place(holder.transform,terrain,Field+"/grass_medium_02_"+(i%3)+".fbx","013_grass_medium_02",x,z,Next(.18f,.38f),yaw);
     }
   }
 }
 static void Bridge(){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/030_AncientForest_BridgeWood.mat");
   m.SetColor("_BaseColor",new Color(.56f,.48f,.37f));m.SetFloat("_Smoothness",.24f);m.SetFloat("_NormalScale",.7f);
   const string source="Assets/_Project/Art/Textures/old_wood_floor_diff_2k.jpg";
   string n=Root+"/Textures/Bridge wood grain normal.jpg";if(!File.Exists(n)){File.Copy(source,n);AssetDatabase.ImportAsset(n,ImportAssetOptions.ForceSynchronousImport);}
   var imp=(TextureImporter)AssetImporter.GetAtPath(n);imp.textureType=TextureImporterType.NormalMap;imp.convertToNormalmap=true;imp.heightmapScale=.17f;imp.SaveAndReimport();m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(n));HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene(ScenePath);var terrain=Terrain.activeTerrain;
   Paint(terrain);Props(terrain);Bridge();
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("SOUTH GROUND pass complete");EditorApplication.Exit(0);
 }
}
