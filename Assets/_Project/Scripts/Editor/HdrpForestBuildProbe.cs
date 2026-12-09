using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
public static class HdrpForestBuildProbe{
 public static void Run(){
    Directory.CreateDirectory("verification/ForestBuild");
    var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity"},locationPathName="verification/ForestBuild/ForestBenchmark.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
    Debug.Log("FOREST BUILD "+r.summary.result+" errors="+r.summary.totalErrors+" size="+r.summary.totalSize);
    EditorApplication.Exit(r.summary.result==BuildResult.Succeeded?0:2);
 }
}
