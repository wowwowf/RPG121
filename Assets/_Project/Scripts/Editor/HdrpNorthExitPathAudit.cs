using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
public static class HdrpNorthExitPathAudit
{
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
  Physics.SyncTransforms();var t=Terrain.activeTerrain;
  for(int z=174;z<=207;z++){
    string row="EXIT "+z+" ";
    for(float x=118;x<=137;x+=.5f){
      float y=t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;
      var hits=Physics.OverlapCapsule(new Vector3(x,y+.42f,z),new Vector3(x,y+1.62f,z),.30f,~0,QueryTriggerInteraction.Ignore);
      bool blocked=hits.Any(c=>!(c is TerrainCollider)&&c.name!="TestPlayer");
      row+=blocked?"#":".";
    }
    Debug.Log(row);
  }
  EditorApplication.Exit(0);
 }
}
