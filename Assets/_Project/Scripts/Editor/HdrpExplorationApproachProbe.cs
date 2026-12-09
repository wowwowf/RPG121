using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using System;
[InitializeOnLoad] public static class HdrpExplorationApproachProbe{
 static GameObject player;static CharacterController cc;static int frames,stage;static bool north;static float vy;static HdrpExplorationApproachProbe(){EditorApplication.update+=Tick;}
 public static void North(){SessionState.SetBool("Exploration approach north",true);Run();} public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");SessionState.SetBool("Exploration approach probe",true);EditorApplication.EnterPlaymode();}
 static void Tick(){if(!SessionState.GetBool("Exploration approach probe",false)||!EditorApplication.isPlaying)return;try{
 if(!player){player=GameObject.Find("TestPlayer");cc=player.GetComponent<CharacterController>();player.GetComponent<RPG.Core.PlayerMove>().enabled=false;var t=Terrain.activeTerrain;north=SessionState.GetBool("Exploration approach north",false);var p=new Vector3(128,0,north?199:50);p.y=t.SampleHeight(p)+t.transform.position.y+1.02f;cc.enabled=false;player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();return;}
 var pos=player.transform.position;float goal=north?(stage==0?119f:stage==1?112:128):(stage==0?140f:stage==1?145:128);float sign=Mathf.Sign(goal-pos.x);float z=north?199:50+Mathf.Sin(Mathf.InverseLerp(128,140,pos.x)*Mathf.PI)*.55f;var v=new Vector3(sign*3f,0,Mathf.Clamp((z-pos.z)*4,-2,2));vy=cc.isGrounded?-2:Mathf.Max(-12,vy-22f/60);cc.Move((v+Vector3.up*vy)/60);frames++;
 if(stage==0&&(north?pos.x<=119.5f:pos.x>=139.6f)){Debug.Log("APPROACH reachable "+pos);stage=1;frames=0;}else if(stage==1&&frames>90){if(north?pos.x<115.5f:pos.x>141.1f)throw new Exception("Escaped boundary "+pos);Debug.Log("APPROACH closed boundary holds "+pos);stage=2;frames=0;}else if(stage==2&&(north?pos.x>=127.7f:pos.x<=128.3f)){Debug.Log("APPROACH return passed "+pos);Finish(0);}
 else if(frames>400){foreach(var c in Physics.OverlapSphere(pos,1.2f))Debug.Log("APPROACH nearby "+c.name+" "+c.bounds);throw new Exception("Stuck "+stage+" "+pos);}
 }catch(Exception e){Debug.LogException(e);Finish(2);}}
 static void Finish(int code){SessionState.SetBool("Exploration approach probe",false);SessionState.SetBool("Exploration approach north",false);EditorApplication.Exit(code);}
}

