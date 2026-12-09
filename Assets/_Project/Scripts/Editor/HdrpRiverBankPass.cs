using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine.Rendering;
public static class HdrpRiverBankPass
{
 const string Root="Assets/_Project/HDRP";
 const string Field="Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork";
 static Vector3[] points;
 static Vector3 Bank(float x,bool north){
   int n=points.Length/2;float i=Mathf.InverseLerp(points[0].x,points[points.Length-2].x,x)*(n-1);int k=Mathf.Min(Mathf.FloorToInt(i),n-2);
   return Vector3.Lerp(points[k*2+(north?1:0)],points[(k+1)*2+(north?1:0)],i-k);
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var creek=GameObject.Find("CreekWater_Full");var mf=creek.GetComponent<MeshFilter>();points=mf.sharedMesh.vertices.Select(v=>mf.transform.TransformPoint(v)).ToArray();
   var terrain=Terrain.activeTerrain;var td=terrain.terrainData;int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
     float xx=x/(float)(w-1)*td.size.x,z=y/(float)(h-1)*td.size.z;
     var south=Bank(xx,false);var north=Bank(xx,true);if(z<south.z-7||z>north.z+7)continue;
     float height=HdrpSouthGroundPass.Surface(terrain,xx,z),delta=height-south.y;
     float blend=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,2.5f,Mathf.Abs(delta))))*.75f;
     if(Mathf.Abs(xx-128)<2.6f)blend*=.1f;
     if(blend<.01f)continue;
     float rock=Mathf.PerlinNoise(xx*.24f,z*.24f)*.5f;
     for(int j=0;j<a.GetLength(2);j++)a[y,x,j]*=1-blend;
     a[y,x,3]+=(1-rock)*blend*.6f;a[y,x,5]+=rock*blend;a[y,x,1]+=(1-rock)*blend*.4f;
   }
   td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);
   var holder=GameObject.Find("Creek natural banks");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("Creek natural banks");
   var rng=new System.Random(44521);float R(float a0,float b0)=>Mathf.Lerp(a0,b0,(float)rng.NextDouble());
   for(int i=0;i<260;i++){
     bool north=i%2==0;float x=R(92,164);if(Mathf.Abs(x-128)<4.2f)continue;
     var edge=Bank(x,north);float z=edge.z;float level=edge.y;
     // locate shore intersection by checking actual terrain height towards channel
     float best=999f,shoreZ=z;
     for(float step=-18;step<=9;step+=.4f){float q=z+step*(north?1:-1);float d=Mathf.Abs(HdrpSouthGroundPass.Surface(terrain,x,q)-level);if(d<best){best=d;shoreZ=q;}}
     float off=R(0,6)*(north?1:-1);z=shoreZ+off;
     if(HdrpSouthGroundPass.Surface(terrain,x,z)<level-.15f)continue;
     string file,mat;float height;
     if(i%3==0){file="Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_"+(i%6)+".fbx";mat="002_NorthGate_Scanned ruin assets";height=R(.2f,.85f);}
     else if(i%5==0){file=Field+"/fern_02_"+(i%4)+".fbx";mat="007_Scanned fern fronds";height=R(.3f,.65f);}
     else {file=Field+"/grass_medium_02_"+(i%3)+".fbx";mat="013_grass_medium_02";height=R(.22f,.51f);}
     HdrpSouthGroundPass.Place(holder.transform,terrain,file,mat,x,z,height,R(0,360));
   }
   Debug.Log("BANK props="+holder.transform.childCount);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}

