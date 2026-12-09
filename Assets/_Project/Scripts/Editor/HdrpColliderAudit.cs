using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpColliderAudit{
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
  Physics.SyncTransforms();var hut=GameObject.Find("Chapter1 StoneHut");var p=hut.transform.TransformPoint(new Vector3(1.4f,0,5.6f));
  for(float z=5.6f;z>=1;z-=.4f){var v=hut.transform.TransformPoint(new Vector3(1.4f,0,z));var hits=Physics.RaycastAll(v+Vector3.up*10,Vector3.down,20).OrderBy(h=>h.distance);Debug.Log("COLLIDER z="+z+" "+string.Join(", ",hits.Select(h=>h.collider.name+" y="+h.point.y.ToString("F2"))));}
  Debug.Log("COLLIDER count "+Object.FindObjectsByType<Collider>().Count(x=>x.enabled));EditorApplication.Exit(0);
 }
}
