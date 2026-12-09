using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Stopwatch=System.Diagnostics.Stopwatch;
public static class HdrpRenderCostProbe {
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var c=Camera.main;var v=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();var terrain=Terrain.activeTerrain;
  Vector3 Ground(float x,float z,float off)=>new Vector3(x,terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y+off,z);
  var positions=new[]{Ground(129,45,1.8f),new Vector3(128,17.2f,125),new Vector3(128,18.8f,137),Ground(128,146,1.8f),new Vector3(128,23,172),Ground(129,194,1.8f)};
  var targets=new[]{Ground(127,60,1.2f),new Vector3(128,17,154),new Vector3(128,26,150),Ground(128,154,2.5f),new Vector3(125,22,185),Ground(129,207,2f)};
  var weights=new[]{0f,.65f,.85f,1f,1f,1f};var names=new[]{"South trail","Bridge","Alder approach","Alder arch","Stone hut","North exit"};
  var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();var req=new RenderPipeline.StandardRequest{destination=rt};var report=new List<string>{"Synchronous offscreen rendering + GPU readback, NOT game FPS. GPU="+SystemInfo.graphicsDeviceName+" VRAM MB="+SystemInfo.graphicsMemorySize+" 1920x1080"};
  void Render(){RenderPipeline.SubmitRenderRequest(c,req);var read=AsyncGPUReadback.Request(rt,0);read.WaitForCompletion();if(read.hasError)throw new System.Exception("GPU readback failed");}
  for(int k=0;k<names.Length;k++){v.weight=weights[k];c.transform.position=positions[k];c.transform.rotation=Quaternion.LookRotation(targets[k]-positions[k]);c.fieldOfView=58;for(int i=0;i<10;i++)Render();var times=new List<double>();for(int i=0;i<24;i++){var watch=Stopwatch.StartNew();Render();watch.Stop();times.Add(watch.Elapsed.TotalMilliseconds);}times.Sort();var row=names[k]+" median="+times[times.Count/2].ToString("F1")+" ms, P95="+times[22].ToString("F1")+" ms; mean="+times.Average().ToString("F1")+" ms";report.Add(row);Debug.Log("RENDER COST "+row);}
  File.WriteAllLines("verification/forest-render-cost-1080p.txt",report);rt.Release();Object.DestroyImmediate(rt);EditorApplication.Exit(0);
 }
}
