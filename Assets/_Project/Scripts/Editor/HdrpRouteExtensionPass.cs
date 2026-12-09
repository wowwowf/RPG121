using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class HdrpRouteExtensionPass{
 static void Wall(Transform parent,Vector2 a,Vector2 b,int layer){
   var go=new GameObject("South route boundary");go.layer=layer;go.transform.SetParent(parent,false);
   var from=new Vector3(a.x,25,a.y);var to=new Vector3(b.x,25,b.y);go.transform.position=(from+to)*.5f;go.transform.rotation=Quaternion.LookRotation(to-from);
   go.AddComponent<BoxCollider>().size=new Vector3(.55f,50f,Vector3.Distance(from,to)+.75f);
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var root=GameObject.Find("Main route boundaries");int layer=LayerMask.NameToLayer("RouteBoundary");
   foreach(var c in root.GetComponentsInChildren<BoxCollider>(true)){
      if(Mathf.Abs(c.bounds.center.z-81)<.25f&&c.bounds.size.x>20){
         c.gameObject.SetActive(false);Debug.Log("ROUTE released old north-only entrance cap");
      }
   }
   var cap=GameObject.Find("Air wall - south exit (invisible)");if(cap){var pos=cap.transform.position;pos.z=7f;cap.transform.position=pos;} var holder=GameObject.Find("South route limits");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("South route limits");holder.transform.SetParent(root.transform,false);
   Wall(holder.transform,new Vector2(116,81),new Vector2(114,52),layer);Wall(holder.transform,new Vector2(114,52),new Vector2(112,8),layer);
   Wall(holder.transform,new Vector2(141,81),new Vector2(143,52),layer);Wall(holder.transform,new Vector2(143,52),new Vector2(144,8),layer);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("ROUTE extension saved");EditorApplication.Exit(0);
 }
}
