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
 public static void RefineVisibleEntrances()
 {
     var scene = EditorSceneManager.OpenScene(Scene);
     var terrain = Terrain.activeTerrain;
     const string groupName = "Exploration approach embedded edge stones";
     if (GameObject.Find(groupName))
         throw new System.InvalidOperationException("Entrance edge details already exist.");
     var root = new GameObject(groupName);
     var placements = new[]
     {
         (133.1f, 53.8f, .27f), (134.9f, 53.5f, .36f), (137.0f, 54.4f, .23f),
         (135.1f, 46.6f, .22f), (137.6f, 46.9f, .38f),
         (122.3f, 202.9f, .32f), (120.8f, 202.7f, .49f), (119.4f, 203.4f, .30f)
     };
     Physics.SyncTransforms();
     for (int index = 0; index < placements.Length; index++)
     {
         var (x, z, height) = placements[index];
         float y = HdrpSouthGroundPass.Surface(terrain, x, z);
         if (Physics.CheckSphere(new Vector3(x, y + .38f, z), .22f, ~0, QueryTriggerInteraction.Ignore))
             continue;
         string model = $"Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_{index % 6}.fbx";
         HdrpSouthGroundPass.Place(root.transform, terrain, model, "002_NorthGate_Scanned ruin assets",
             x, z, height, 37f + index * 53f);
     }
     if (root.transform.childCount == 0)
         throw new System.InvalidOperationException("No valid placements.");
     foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
         renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
     EditorSceneManager.MarkSceneDirty(scene);
     if (!EditorSceneManager.SaveScene(scene))
         throw new System.IO.IOException("Failed to save entrance details.");
 }
}
