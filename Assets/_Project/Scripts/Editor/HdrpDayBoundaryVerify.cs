using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
public static class HdrpDayBoundaryVerify
{
 static void Shot(Camera c,Volume v,string name,Vector3 pos,Vector3 look,float weight){
   v.weight=weight;c.transform.position=pos;c.transform.rotation=Quaternion.LookRotation(look-pos);c.fieldOfView=58;
   var rt=new RenderTexture(1280,720,24);rt.Create();var req=new RenderPipeline.StandardRequest{destination=rt};for(int i=0;i<10;i++)RenderPipeline.SubmitRenderRequest(c,req);
   RenderTexture.active=rt;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes("verification/"+name+".png",t.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(t);
 }
 public static void Run(){
   EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var c=Camera.main;var v=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
      var terrain=Terrain.activeTerrain;
   Vector3 Ground(float x,float z,float offset)=>new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y+offset,z);
   Shot(c,v,"alder-approach",new Vector3(128,18.8f,137),new Vector3(128,26,150),.85f); Shot(c,v,"alder-under-arch",Ground(128,146,1.8f),Ground(128,154,2.5f),1); Shot(c,v,"south-trail-45",Ground(129,45,1.8f),Ground(127,60,1.2f),0);
   Shot(c,v,"south-trail-75",Ground(125,75,1.8f),Ground(128,94,1.1f),0);
   Shot(c,v,"north-gate-close",Ground(128,144,1.8f),Ground(128,159,1.7f),.9f);
   Shot(c,v,"boundary-bridge-side",new Vector3(146,24,120),new Vector3(128,15,120),.5f);
   Shot(c,v,"boundary-south-approach",new Vector3(128,18,96),new Vector3(128,15,128),.1f);
   Shot(c,v,"boundary-north-on-bridge",new Vector3(128,17.2f,125),new Vector3(128,17,154),.65f);
   Shot(c,v,"boundary-north-hut",new Vector3(128,23,172),new Vector3(125,22,185),1);
   Shot(c,v,"north-exit-194",Ground(129,194,1.8f),Ground(129,207,2f),1); Shot(c,v,"north-exit-look-back",Ground(129,201,1.8f),Ground(125,186,2f),1); Debug.Log("BOUNDARY screen verification done");EditorApplication.Exit(0);
 }
}


