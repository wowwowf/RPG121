using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpNorthExitFinish
{
 static Light Add(string name,Vector3 pos,Vector3 aim,float intensity,float angle,float range,Color color){
   var o=GameObject.Find(name);if(!o)o=new GameObject(name);o.transform.position=pos;o.transform.rotation=Quaternion.LookRotation(aim-pos);
   var l=o.GetComponent<Light>();if(!l)l=o.AddComponent<Light>();if(!o.GetComponent<HDAdditionalLightData>())o.AddComponent<HDAdditionalLightData>();
   l.type=LightType.Spot;l.color=color;l.intensity=intensity;l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.45f;l.shadows=LightShadows.Soft;return l;
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var td=t.terrainData;
   var a=td.GetAlphamaps(0,0,td.alphamapWidth,td.alphamapHeight);
   for(int y=0;y<td.alphamapHeight;y++)for(int x=0;x<td.alphamapWidth;x++){
     float xx=x/(float)(td.alphamapWidth-1)*td.size.x,z=y/(float)(td.alphamapHeight-1)*td.size.z;
     if(z<173||z>213)continue;float center=z<182?128:129;
     float mask=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,2f+Mathf.PerlinNoise(z*.35f,xx*.4f)*.5f,Mathf.Abs(xx-center))))*.60f;
     mask*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(173,180,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(207,213,z)));
     for(int i=0;i<a.GetLength(2);i++)a[y,x,i]*=1-mask;
     a[y,x,6]+=mask*.66f;a[y,x,8]+=mask*.34f;
   }
   td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);
   float ground=HdrpSouthGroundPass.Surface(t,129,198);
   Add("North exit reflected moonless sky",new Vector3(124,ground+5,197),new Vector3(129,ground+.3f,204),260,82,18,new Color(.47f,.65f,.80f));
   float side=HdrpSouthGroundPass.Surface(t,129,188);
   Add("Stone hut side reflected ambient",new Vector3(130.5f,side+4.4f,188),new Vector3(129,side+.7f,194),155,96,11,new Color(.42f,.57f,.69f));
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("NORTH EXIT finish complete");EditorApplication.Exit(0);
 }
}
