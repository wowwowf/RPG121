using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine.Rendering;
using System.IO;
public static class HdrpNorthExplorationEntrance{
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 public static void Run(){
 var s=EditorSceneManager.OpenScene(Scene);var t=Terrain.activeTerrain;var old=t.terrainData;const string path="Assets/_Project/HDRP/Exploration approaches terrain v2.asset";
 if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(old),path))throw new System.Exception("Copy error");var d=AssetDatabase.LoadAssetAtPath<TerrainData>(path);t.terrainData=d;t.GetComponent<TerrainCollider>().terrainData=d;
 int w=d.alphamapWidth,h=d.alphamapHeight,n=0;var a=d.GetAlphamaps(0,0,w,h);
 for(int j=0;j<h;j++)for(int i=0;i<w;i++){float x=t.transform.position.x+i/(float)(w-1)*d.size.x,z=t.transform.position.z+j/(float)(h-1)*d.size.z;if(x<116||x>129||z<195||z>203)continue;
 float dist=Mathf.Abs(z-199f)+(Mathf.PerlinNoise(x*.48f,z*.55f)-.5f)*.55f;float k=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,2.5f,dist)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(129,125,x))*.85f;if(k<.01f)continue;
 for(int l=0;l<d.alphamapLayers;l++)a[j,i,l]*=1-k;a[j,i,5]+=k*.62f;a[j,i,6]+=k*.14f;a[j,i,7]+=k*.24f;n++;}
 d.SetAlphamaps(0,0,a);t.Flush();EditorUtility.SetDirty(d);
 var root=GameObject.Find("Main route boundaries");var marker=new GameObject("Exploration access N01 - closed until destination ready");marker.transform.SetParent(root.transform);marker.transform.position=new Vector3(118,t.SampleHeight(new Vector3(118,0,199))+t.transform.position.y,199);
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();Debug.Log($"NORTH EXPLORATION {n} terrain texels, existing cliffs and collision retained, marker {marker.transform.position}");EditorApplication.Exit(0);
 }
 static void Shot(Camera c,Volume v,Terrain t,string name,float x,float z,float tx,float tz,float weight){
 Vector3 Point(float ax,float az,float offset)=>new Vector3(ax,t.SampleHeight(new Vector3(ax,0,az))+t.transform.position.y+offset,az);
 v.weight=weight;c.transform.position=Point(x,z,2.2f);c.transform.rotation=Quaternion.LookRotation(Point(tx,tz,1.25f)-c.transform.position);c.fieldOfView=58;
 var rt=new RenderTexture(1280,720,24);rt.Create();var req=new RenderPipeline.StandardRequest{destination=rt};for(int j=0;j<10;j++)RenderPipeline.SubmitRenderRequest(c,req);
 RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("verification/"+name+".png",image.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(image);
 }
 public static void Capture(){EditorSceneManager.OpenScene(Scene);var c=Camera.main;var v=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();var t=Terrain.activeTerrain;Shot(c,v,t,"exploration-south-view",128,48,139,50,0);Shot(c,v,t,"exploration-north-view",129,199,118,199,1);EditorApplication.Exit(0);}
}
