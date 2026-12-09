using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using Stopwatch=System.Diagnostics.Stopwatch;
public static class HdrpNineCostIsolation{
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var c=Camera.main;var hd=c.GetComponent<HDAdditionalCameraData>();var fs=hd.renderingPathCustomFrameSettings;var sun=GameObject.Find("Directional Light").GetComponent<HDAdditionalLightData>();var north=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();north.weight=1;c.transform.position=new Vector3(128,23,172);c.transform.rotation=Quaternion.LookRotation(new Vector3(125,22,185)-c.transform.position);c.fieldOfView=58;var rt=new RenderTexture(1920,1080,24);rt.Create();var rq=new RenderPipeline.StandardRequest{destination=rt};
 void Render(){RenderPipeline.SubmitRenderRequest(c,rq);var a=AsyncGPUReadback.Request(rt,0);a.WaitForCompletion();}
 void Time(string name){for(int i=0;i<8;i++)Render();var list=new List<double>();for(int i=0;i<12;i++){var w=Stopwatch.StartNew();Render();list.Add(w.Elapsed.TotalMilliseconds);}list.Sort();Debug.Log("COST ISOLATION "+name+" median="+list[6]);}
 void Flag(FrameSettingsField field,bool b){var settings=hd.renderingPathCustomFrameSettings;settings.SetEnabled(field,b);hd.renderingPathCustomFrameSettings=settings;}
 Time("all-high");sun.shadowResolution.@override=2048;Time("shadow 2048");Flag(FrameSettingsField.SSR,false);Flag(FrameSettingsField.TransparentSSR,false);Time("without SSR");Flag(FrameSettingsField.ContactShadows,false);Time("without contacts");Flag(FrameSettingsField.SSAO,false);Time("without AO");hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;Time("without TAA");EditorApplication.Exit(0);}
}
