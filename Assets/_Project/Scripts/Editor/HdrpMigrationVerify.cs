using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class HdrpMigrationVerify{
 static void Shot(string n,Vector3 pos,Vector3 target){
  var c=Camera.main;c.transform.position=pos;c.transform.rotation=Quaternion.LookRotation(target-pos);c.fieldOfView=54;
  var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();
  var request=new RenderPipeline.StandardRequest{destination=rt};
  if(RenderPipeline.SupportsRenderRequest(c,request)){for(int warmup=0;warmup<8;warmup++)RenderPipeline.SubmitRenderRequest(c,request);}else{c.targetTexture=rt;c.Render();c.targetTexture=null;}
  RenderTexture.active=rt;var tx=new Texture2D(1280,720,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,1280,720),0,0);tx.Apply();Directory.CreateDirectory("verification");File.WriteAllBytes("verification/"+n+".png",tx.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(tx);Object.DestroyImmediate(rt);
 }
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
  var north=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();north.weight=1;
  var rs=Object.FindObjectsByType<Renderer>().Where(r=>r.enabled);
  Debug.Log("HDRP VERIFY pipeline="+GraphicsSettings.currentRenderPipeline+" incompatible active materials="+rs.SelectMany(r=>r.sharedMaterials).Where(m=>m&&!m.shader.name.StartsWith("HDRP/")).Distinct().Count());
  var p=GameObject.Find("PlayerSpawn").transform.position;var c=Camera.main;
  var orbit=c.GetComponent<RPG.Core.CameraOrbit>();float dist=4.5f,pitch=18f,pivotUp=.6f,yaw=c.transform.eulerAngles.y;
  if(orbit){var so=new SerializedObject(orbit);dist=so.FindProperty("distance").floatValue;pitch=so.FindProperty("pitch").floatValue;pivotUp=so.FindProperty("pivotOffset").vector3Value.y;}
  var rot=Quaternion.Euler(pitch,yaw,0);var pivot=p+Vector3.up*pivotUp;
  Shot("north-spawn",pivot+rot*Vector3.back*dist,pivot);
  var door=GameObject.Find("Chapter1 door mark");
  if(door){var d=door.transform.position;var hut=GameObject.Find("Chapter1 StoneHut");if(hut){var pos=hut.transform.TransformPoint(new Vector3(1.4f,1.8f,6.8f));var target=hut.transform.TransformPoint(new Vector3(.5f,1.7f,1.8f));Shot("hut",pos,target); Shot("hut-interior",hut.transform.TransformPoint(new Vector3(1.35f,1.65f,1.75f)),hut.transform.TransformPoint(new Vector3(0f,1.4f,-.8f))); }}
  Debug.Log("HDRP VERIFY shots done");EditorApplication.Exit(0);
 }
}
