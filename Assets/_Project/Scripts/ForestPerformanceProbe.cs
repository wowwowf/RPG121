using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public sealed class ForestPerformanceProbe : MonoBehaviour
{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void StartProbe(){
    if(!System.Environment.GetCommandLineArgs().Contains("-forestBenchmark"))return;
    new GameObject("Forest benchmark (temporary)").AddComponent<ForestPerformanceProbe>();
 }
 IEnumerator Start(){
    QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
    var cam=Camera.main;var player=GameObject.Find("TestPlayer");var terrain=Terrain.activeTerrain;
    var orbit=cam.GetComponent<RPG.Core.CameraOrbit>();if(orbit)orbit.enabled=false;
    var move=player.GetComponent<RPG.Core.PlayerMove>();if(move)move.enabled=false;
    var cc=player.GetComponent<CharacterController>();if(cc)cc.enabled=false;
    var vol=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();
    var transition=player.GetComponent<HdrpNorthTransition>();if(transition)transition.enabled=false;
    var report=new List<string>{"GPU="+SystemInfo.graphicsDeviceName+" VRAM="+SystemInfo.graphicsMemorySize+" resolution="+Screen.width+"x"+Screen.height+" API="+SystemInfo.graphicsDeviceType};
    Vector3 Ground(float x,float z,float offset)=>new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y+offset,z);
    var positions=new[]{Ground(128,45,1.8f),new Vector3(128,17.5f,112),Ground(128,144,1.8f),Ground(128,172,1.8f),Ground(129,194,1.8f)};
    var targets=new[]{Ground(128,64,1.4f),new Vector3(128,16,145),Ground(128,159,1.5f),Ground(125,185,1.7f),Ground(129,207,1.5f)};
    string[] names={"South road","Bridge","Alder gate","Hut","North exit"};
    float[] weights={0f,.25f,.8f,1f,1f};
    for(int i=0;i<positions.Length;i++){
      player.transform.position=positions[i]-Vector3.up*.7f;cam.transform.position=positions[i];cam.transform.rotation=Quaternion.LookRotation(targets[i]-positions[i]);vol.weight=weights[i];
      yield return new WaitForSecondsRealtime(3f);
      var ms=new List<float>();float start=Time.realtimeSinceStartup;
      while(Time.realtimeSinceStartup-start<5f){yield return null;ms.Add(Time.unscaledDeltaTime*1000f);}
      ms.Sort();float average=ms.Average();float p95=ms[Mathf.Clamp(Mathf.FloorToInt(ms.Count*.95f),0,ms.Count-1)];
      report.Add(names[i]+": "+(1000/average).ToString("F1")+" FPS average, p95 "+p95.ToString("F1")+" ms, frames="+ms.Count);
    }
    string dest=Path.Combine(Application.dataPath,"../forest-benchmark.txt");File.WriteAllLines(dest,report);
    Debug.Log(string.Join("\n",report));Application.Quit(0);
 }
}
