using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
[InitializeOnLoad]
public static class HdrpFullRouteProbe {
 static GameObject player;static CharacterController cc;static int frames;static float vy;static float best;static int stuck;static bool bridgeReported,gateReported;
 static HdrpFullRouteProbe(){EditorApplication.update+=Tick;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");SessionState.SetBool("HDRP full route",true);EditorApplication.EnterPlaymode();}
 static void Tick(){
  if(!SessionState.GetBool("HDRP full route",false)||!EditorApplication.isPlaying)return;
  try{
   if(!player){
     player=GameObject.Find("TestPlayer");cc=player.GetComponent<CharacterController>();var move=player.GetComponent<RPG.Core.PlayerMove>();if(move)move.enabled=false;
     var t=Terrain.activeTerrain;var start=new Vector3(128,t.SampleHeight(new Vector3(128,0,25))+t.transform.position.y+1.02f,25);
     cc.enabled=false;player.transform.position=start;player.transform.rotation=Quaternion.identity;cc.enabled=true;Physics.SyncTransforms();best=start.z;return;
   }
   float z=player.transform.position.z;float x=z<181?128f:129f;
   var dir=new Vector3(x-player.transform.position.x,0,3);dir=dir.normalized;
   const float dt=1f/60f;vy=cc.isGrounded?-2f:Mathf.Max(-12f,vy-22f*dt);cc.Move((dir*4.2f+Vector3.up*vy)*dt);
   frames++;float now=player.transform.position.z;if(now>best+.05f){best=now;stuck=0;}else stuck++;
   var vol=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
   if(!bridgeReported&&now>=120){bridgeReported=true;Debug.Log("FULL ROUTE bridge position="+player.transform.position+" northWeight="+vol.weight);}
   if(!gateReported&&now>=150){gateReported=true;Debug.Log("FULL ROUTE gate position="+player.transform.position+" northWeight="+vol.weight);}
   if(frames%300==0)Debug.Log("FULL ROUTE progress="+player.transform.position+" weight="+vol.weight);
   if(now>=204){Debug.Log("FULL ROUTE SUCCESS position="+player.transform.position);Finish(0);}
   else if(stuck>200||frames>4500){Debug.Log("FULL ROUTE BLOCKED position="+player.transform.position+" best="+best);foreach(var c in Physics.OverlapSphere(player.transform.position,2f))Debug.Log("FULL ROUTE nearby "+c.name+" "+c.bounds);Finish(2);}
  }catch(Exception e){Debug.LogException(e);Finish(3);}
 }
 static void Finish(int code){SessionState.SetBool("HDRP full route",false);EditorApplication.Exit(code);}
}
