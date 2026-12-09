using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
public static class HdrpExplorationEntrancePass {
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 const string Root="Assets/_Project/HDRP/";
 static float SouthZ(float x)=>50f+Mathf.Sin(Mathf.InverseLerp(128,140,x)*Mathf.PI)*.55f;
 static bool South(float x,float z,float half)=>x>=130&&x<=140.5f&&Mathf.Abs(z-SouthZ(x))<half;
 public static void Run(){
  var scene=EditorSceneManager.OpenScene(Scene);var terrain=Terrain.activeTerrain;var old=terrain.terrainData;
  const string asset=Root+"Exploration approach terrain.asset";
  if(AssetDatabase.LoadAssetAtPath<TerrainData>(asset))throw new System.Exception("Approach terrain already exists; do not rerun blindly");
  if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(old),asset))throw new System.Exception("Terrain copy failed");
  var data=AssetDatabase.LoadAssetAtPath<TerrainData>(asset);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
  int w=data.alphamapWidth,h=data.alphamapHeight;var a=data.GetAlphamaps(0,0,w,h);int painted=0;
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){float x=terrain.transform.position.x+i/(float)(w-1)*data.size.x,z=terrain.transform.position.z+j/(float)(h-1)*data.size.z;
   if(x<127||x>141||z<46||z>55)continue;float edge=Mathf.Abs(z-SouthZ(x))+(Mathf.PerlinNoise(x*.63f,z*.72f)-.5f)*.45f;
   float k=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,2.5f,edge)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(127,131,x))*.94f;if(k<.01f)continue;
   for(int l=0;l<data.alphamapLayers;l++)a[j,i,l]*=1-k;a[j,i,1]+=k*.76f;a[j,i,3]+=k*.17f;a[j,i,4]+=k*.07f;painted++;
  }data.SetAlphamaps(0,0,a);terrain.Flush();EditorUtility.SetDirty(data);
  int trimmed=0,removed=0;
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)){
   string parent=r.transform.parent?.name??"";if(parent!="Forest combined static understory"&&parent!="South scanned grass beds"&&parent!="South primary trail - natural scanned groundcover")continue;
   if(!r.bounds.Intersects(new Bounds(new Vector3(135,15,50.5f),new Vector3(12,8,5))))continue;
   var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh||!f.sharedMesh.isReadable)continue;
   var source=f.sharedMesh; var vertices=source.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=r.transform.TransformPoint(vertices[i]);var lists=new List<int[]>();int deleted=0;
   for(int sub=0;sub<source.subMeshCount;sub++){var tris=source.GetTriangles(sub);var keep=new List<int>();for(int k=0;k<tris.Length;k+=3){var p=(vertices[tris[k]]+vertices[tris[k+1]]+vertices[tris[k+2]])/3f;if(South(p.x,p.z,1.65f)){deleted++;continue;}keep.Add(tris[k]);keep.Add(tris[k+1]);keep.Add(tris[k+2]);}lists.Add(keep.ToArray());}
   if(deleted==0)continue;var mesh=Object.Instantiate(source);mesh.name=source.name+" - exploration trail clearance";for(int sub=0;sub<lists.Count;sub++)mesh.SetTriangles(lists[sub],sub,false);mesh.RecalculateBounds();string dest=AssetDatabase.GenerateUniqueAssetPath(Root+"RouteReliefMeshes/Exploration approach foliage.asset");AssetDatabase.CreateAsset(mesh,dest);f.sharedMesh=mesh;foreach(var c in r.GetComponents<MeshCollider>())if(c.sharedMesh==source)c.sharedMesh=mesh;trimmed++;
  }
  foreach(var c in Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Exclude)){if(!c.name.StartsWith("Vegetation physics cell")&&!c.name.StartsWith("Groundcover low vegetation physics"))continue;var center=c.transform.TransformPoint(c.center);if(South(center.x,center.z,1.5f)){c.enabled=false;removed++;}}
  var root=GameObject.Find("South straight roadside boundaries");var oldMarker=GameObject.Find("Reserved exploration access - not open until destination exists");if(oldMarker)oldMarker.SetActive(false);
  var marker=new GameObject("Exploration access S01 - closed until destination ready");marker.transform.SetParent(root.transform);float y=terrain.SampleHeight(new Vector3(140,0,50))+terrain.transform.position.y;marker.transform.position=new Vector3(140,y,50);
  // Existing continuous boundary deliberately remains solid until a destination is integrated.
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Debug.Log($"SOUTH EXPLORATION painted {painted} terrain texels; trimmed {trimmed} foliage batches; disabled {removed} matching capsule proxies; marker {marker.transform.position}; existing wall preserved.");
  EditorApplication.Exit(0);
 }
}
