using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpAlderAudit{
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
  foreach(var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Where(x=>x.name=="Alder")){
     Debug.Log("ALDER object "+go.name+" parent="+go.transform.parent?.name+" active="+go.activeInHierarchy);
     foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true)){
       var r=mf.GetComponent<MeshRenderer>();Debug.Log("ALDER mesh "+mf.name+" path="+AssetDatabase.GetAssetPath(mf.sharedMesh)+" verts="+mf.sharedMesh.vertexCount+" triangles="+mf.sharedMesh.triangles.Length/3+" mat="+string.Join(",",r.sharedMaterials.Select(m=>m.name))+" bounds="+r.bounds);
     }
  }EditorApplication.Exit(0);
 }
}
