using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static class HdrpExplorationAccessAudit {
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 public static void Run(){
  EditorSceneManager.OpenScene(Scene); Physics.SyncTransforms();
  var t=Terrain.activeTerrain; var lines=new List<string>();
  int layer=LayerMask.NameToLayer("RouteBoundary");
  foreach(var c in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude).Where(c=>c.gameObject.layer==layer&&c.bounds.center.z>120))lines.Add($"WALL {c.name}|{c.transform.parent?.name}|{c.bounds.center}|{c.bounds.size}|{c.transform.eulerAngles}");
  foreach(int z in Enumerable.Range(50,15).Concat(Enumerable.Range(197,10))){
   foreach(int x in Enumerable.Range(118,24)){
    var p=new Vector3(x,0,z);p.y=t.SampleHeight(p)+t.transform.position.y;
    var hits=Physics.OverlapCapsule(p+Vector3.up*.4f,p+Vector3.up*1.5f,.36f,~0,QueryTriggerInteraction.Ignore).Where(c=>!(c is TerrainCollider)).ToArray();
    lines.Add($"POINT {x},{z} y={p.y:F2} slope={t.terrainData.GetSteepness((x-t.transform.position.x)/t.terrainData.size.x,(z-t.transform.position.z)/t.terrainData.size.z):F1} obstacles={string.Join(",",hits.Select(c=>c.name).Distinct())}");
   }
  }
  foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)){var b=r.bounds;if(b.Intersects(new Bounds(new Vector3(136,15,50),new Vector3(16,7,4)))||b.Intersects(new Bounds(new Vector3(123,21,200),new Vector3(12,5,5)))){var f=r.GetComponent<MeshFilter>();lines.Add($"RENDER {r.name}|{r.transform.parent?.name}|{b.center}|{b.size}|{(f&&f.sharedMesh?AssetDatabase.GetAssetPath(f.sharedMesh):"")}");}} foreach(var g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude).Where(g=>g.name=="AncientForest_ScotsPine"&&Vector3.Distance(g.transform.position,new Vector3(116,20,200))<15)){var rs=g.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);lines.Add($"TREE {g.transform.position}|bounds {b}|ground {t.SampleHeight(g.transform.position)+t.transform.position.y}|parent {g.transform.parent?.name}");} File.WriteAllLines("verification/exploration-access-audit.txt",lines); Debug.Log("ACCESS AUDIT "+lines.Count); EditorApplication.Exit(0);
 }
}



