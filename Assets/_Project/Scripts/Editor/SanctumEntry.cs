using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPG.Core;
using RPG.Map;
using RPG.UI;

[InitializeOnLoad]
public static class SanctumEntry {
 const string Forest="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 const string Menu="Assets/_Project/Scenes/Screens/MainMenu.unity";
 static SanctumEntry(){EditorApplication.update+=Check;}
 public static void Prepare(){
  try{
   var scene=EditorSceneManager.OpenScene(Forest);
   var terrain=Terrain.activeTerrain;
   var player=GameObject.Find("TestPlayer");
   player.tag="Player";
   Vector3 spawn=new Vector3(128,0,177);
   spawn.y=terrain.SampleHeight(spawn)+terrain.transform.position.y+1.04f;
   player.transform.position=spawn;
   var marker=GameObject.Find("PlayerSpawn");if(marker)marker.transform.position=spawn;
   var loader=UnityEngine.Object.FindAnyObjectByType<PlayerSpawner>();
   if(!loader)loader=new GameObject("Restore forest checkpoint").AddComponent<PlayerSpawner>();
   loader.player=player.transform;
   if(!UnityEngine.Object.FindAnyObjectByType<GameManager>())new GameObject("Forest game session").AddComponent<GameManager>();
   var door=GameObject.Find("North trail to town");
   if(!door){door=new GameObject("North trail to town");door.AddComponent<BoxCollider>();door.AddComponent<ScenePortal>();}
   door.transform.position=new Vector3(128,terrain.SampleHeight(new Vector3(128,0,225))+2,225);
   var box=door.GetComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(8,6,2);
   var portal=door.GetComponent<ScenePortal>();portal.targetScene=SceneLoader.Town;portal.useDestinationSpawn=true;
   Camera.main.transform.SetPositionAndRotation(spawn+new Vector3(0,1.2f,-4.5f),Quaternion.Euler(3.5f,5,0));
   EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException(Forest);
   EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
 }
 public static void Test(){
  // Run only in the working copy. Give the end-to-end new-game test its own save directory.
  if(!Application.dataPath.Replace('\\','/').EndsWith("/work/BridgeStudy/Assets"))throw new Exception("A disposable QA project is required");
  PlayerSettings.productName="NorthGateEntryQA";EditorSceneManager.OpenScene(Menu);SessionState.SetInt("GateEntryTest",1);EditorApplication.EnterPlaymode();
 }
 static double start;
 static int earliest;
 static void Check(){
  int step=SessionState.GetInt("GateEntryTest",0);
  if(step==0||!EditorApplication.isPlaying)return;
  try{
   if(start==0)start=EditorApplication.timeSinceStartup;
   if(EditorApplication.timeSinceStartup-start>100)throw new TimeoutException("Entry test "+step);
   if(Time.frameCount<earliest||Time.frameCount<12)return;
   var name=SceneManager.GetActiveScene().name;
   if(step==1&&name==SceneLoader.MainMenu){
    if(!Application.persistentDataPath.Contains("NorthGateEntryQA"))throw new Exception("Shared save directory");
    UnityEngine.Object.FindAnyObjectByType<MainMenuUI>().newGameButton.onClick.Invoke();SessionState.SetInt("GateEntryTest",2);earliest=Time.frameCount+10;
   }else if(step==2&&name==SceneLoader.NorthGate){
    var p=GameObject.FindWithTag("Player");if(!GameManager.I||Mathf.Abs(p.transform.position.z-177)>1)throw new Exception("Entered forest without session or wrong spawn");
    Debug.Log("VERIFIED MENU -> FOREST "+p.transform.position);
    var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=new Vector3(128,Terrain.activeTerrain.SampleHeight(new Vector3(128,0,223.1f))+1.04f,223.1f);cc.enabled=true;
    cc.Move(Vector3.forward*1.4f);SessionState.SetInt("GateEntryTest",3);
   }else if(step==3&&name==SceneLoader.Town){
    if(GameManager.I.Save.sceneName!=SceneLoader.Town||GameManager.I.Save.hasPos)throw new Exception("Incorrect town entry");
    Debug.Log("VERIFIED FOREST -> TOWN");SessionState.SetInt("GateEntryTest",0);EditorApplication.Exit(0);
   }
  }catch(Exception e){Debug.LogException(e);SessionState.SetInt("GateEntryTest",0);EditorApplication.Exit(2);}
 }
}
