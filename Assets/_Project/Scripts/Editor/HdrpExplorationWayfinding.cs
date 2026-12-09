using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using System.Linq;using UnityEngine.Rendering.HighDefinition;
public static class HdrpExplorationWayfinding {
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 public static void Run(){
 var s=EditorSceneManager.OpenScene(Scene);var t=Terrain.activeTerrain;float H(float x,float z)=>t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;
 var root=new GameObject("Exploration access temporary natural closures");
 var source=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).FirstOrDefault(r=>r.name=="rock_moss_set_01_0"&&r.GetComponent<MeshFilter>()&&r.sharedMaterial&&r.bounds.size.x>=.5f);
 if(!source)throw new System.Exception("Scanned rock missing");
 // Retain solid boundary and make closed route readable instead of exposing an unexplained wall.
 for(int i=0;i<3;i++){
  float x=141.9f+(i%2)*.55f,z=48.8f+i*1.35f;var g=new GameObject("South access - natural rock closure "+i);g.transform.SetParent(root.transform);
  var f=g.AddComponent<MeshFilter>();f.sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterials=source.sharedMaterials;g.transform.rotation=Quaternion.Euler(0,43+i*73,0)*source.transform.rotation;g.transform.localScale=source.transform.lossyScale;
  var b=r.bounds;float k=(i==1?2.05f:1.6f)/Mathf.Max(b.size.x,b.size.z);g.transform.localScale*=k;b=r.bounds;g.transform.position+=new Vector3(x-b.center.x,H(x,z)-.19f-b.min.y,z-b.center.z);var c=g.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;
 }
 var pine=Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude).FirstOrDefault(o=>o.name=="AncientForest_ScotsPine"&&Vector3.Distance(o.transform.position,new Vector3(116.1f,21.4f,200.55f))<.6f);
 if(pine){var p=pine.transform.position;p.x=113.1f;p.z=201.8f;p.y=H(p.x,p.z)-.32f;pine.transform.position=p;Debug.Log("NORTH ACCESS pine moved off sightline "+p);}
 // Use existing lantern geometry and actual wick rather than an anonymous fill light.
 var lamp=GameObject.Find("North route lantern 2");if(lamp){
  var model=lamp.transform.Find("Wooden lantern");if(model){var b=BoundsOf(model.gameObject);float x=122.7f,z=197.45f;float y=H(x,z);var delta=new Vector3(x,y+.03f,z)-new Vector3(b.center.x,b.min.y,b.center.z);
   lamp.transform.position+=delta;Debug.Log("NORTH ACCESS relocated existing wayfinding lantern "+new Vector3(x,y,z));}}
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
