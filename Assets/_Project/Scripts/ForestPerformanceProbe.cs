using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public sealed class ForestPerformanceProbe : MonoBehaviour
{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void StartProbe(){
    var args = System.Environment.GetCommandLineArgs();
    if(!args.Contains("-forestBenchmark") && !args.Contains("-forestRouteBenchmark"))return;
    new GameObject("Forest benchmark (temporary)").AddComponent<ForestPerformanceProbe>();
 }
 IEnumerator Start(){
    QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
    var cam=Camera.main;var player=GameObject.Find("TestPlayer");var terrain=Terrain.activeTerrain;
    bool upscaled = System.Environment.GetCommandLineArgs().Contains("-forestStp92");
    if (upscaled) ConfigureUpscalingTrial(cam);
    var orbit = cam.GetComponent<RPG.Core.CameraOrbit>();
    bool gameCamera = System.Environment.GetCommandLineArgs().Contains("-forestGameCamera");
    if (orbit) orbit.enabled = gameCamera;
    var move=player.GetComponent<RPG.Core.PlayerMove>();if(move)move.enabled=false;
    var cc=player.GetComponent<CharacterController>();if(cc)cc.enabled=false;
    if (System.Environment.GetCommandLineArgs().Contains("-forestRouteBenchmark"))
    {
      yield return MeasureRoute(cam, player, terrain, cc, gameCamera ? orbit : null);
      yield break;
    }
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
      var hd = HDCamera.GetOrCreate(cam);
      if (System.Environment.GetCommandLineArgs().Contains("-forestCapture"))
        ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, $"../forest-view-{i}-{(upscaled ? "stp92" : "native")}.png"));
      report.Add($"Internal size {names[i]}: {hd.actualWidth}x{hd.actualHeight}");
      var ms=new List<float>();float start=Time.realtimeSinceStartup;
      while(Time.realtimeSinceStartup-start<5f){yield return null;ms.Add(Time.unscaledDeltaTime*1000f);}
      ms.Sort();float average=ms.Average();float p95=ms[Mathf.Clamp(Mathf.FloorToInt(ms.Count*.95f),0,ms.Count-1)];
      report.Add(names[i]+": "+(1000/average).ToString("F1")+" FPS average, p95 "+p95.ToString("F1")+" ms, frames="+ms.Count);
    }
    string dest=Path.Combine(Application.dataPath,"../forest-benchmark.txt");File.WriteAllLines(dest,report);
    Debug.Log(string.Join("\n",report));Application.Quit(0);
 }
 static void ConfigureUpscalingTrial(Camera camera)
 {
    var template = GraphicsSettings.currentRenderPipeline as HDRenderPipelineAsset;
    if (!template)
       throw new System.InvalidOperationException("The forest upscaling trial requires HDRP.");
    var trial = Instantiate(template);
    trial.name = "Forest 92 percent STP trial";
    var settings = trial.currentPlatformRenderPipelineSettings;
    var dynamicResolution = settings.dynamicResolutionSettings;
    dynamicResolution.enabled = true;
    dynamicResolution.forceResolution = true;
    dynamicResolution.forcedPercentage = 92;
    dynamicResolution.minPercentage = 92;
    dynamicResolution.maxPercentage = 92;
    dynamicResolution.useMipBias = true;
    dynamicResolution.dynResType = DynamicResolutionType.Software;
    dynamicResolution.advancedUpscalerNames = new List<string> { "STP" };
    settings.dynamicResolutionSettings = dynamicResolution;
    trial.currentPlatformRenderPipelineSettings = settings;
    QualitySettings.renderPipeline = trial;
    camera.allowDynamicResolution = true;
    camera.GetComponent<HDAdditionalCameraData>().allowDynamicResolution = true;
 }
 IEnumerator MeasureRoute(Camera camera, GameObject player, Terrain terrain, CharacterController controller, RPG.Core.CameraOrbit orbit)
 {
    const float start = 25;
    const float end = 204;
    var startPoint = new Vector3(128, 0, start);
    startPoint.y = terrain.SampleHeight(startPoint) + terrain.transform.position.y + 1.02f;
    player.transform.SetPositionAndRotation(startPoint, Quaternion.identity);
    controller.enabled = true;
    Physics.SyncTransforms();

    var groups = new[] { "South", "Bridge", "Alder", "Hut", "Exit" };
    var frames = groups.Select(_ => new List<float>()).ToArray();
    var routeBins = new Dictionary<(bool southbound, int z), List<float>>();
    var started = Time.realtimeSinceStartup;
    float speed = 4.2f;
    float verticalSpeed = 0;
    bool returning = false;
    bool completed = false;
    float northTurnStarted = -1f;

    void PlaceCamera(float direction)
    {
      float phase = (Time.realtimeSinceStartup - started) * .65f;
      if (orbit)
      {
        orbit.SetScriptedOrbit((direction < 0 ? 180f : 0f) + Mathf.Sin(phase) * 27, 14);
        return;
      }
      Vector3 focus = player.transform.position + Vector3.up * 1.25f;
      Vector3 offset = Quaternion.Euler(0, Mathf.Sin(phase) * 27, 0) *
          new Vector3(.42f, 1.45f, -3.1f * direction);
      camera.transform.SetPositionAndRotation(focus + offset,
          Quaternion.LookRotation(focus + Vector3.forward * direction * 3f - (focus + offset)));
    }

    PlaceCamera(1f);
    yield return new WaitForSecondsRealtime(3f);
    started = Time.realtimeSinceStartup;

    while (Time.realtimeSinceStartup - started < 110f)
    {
      yield return null;
      float z = player.transform.position.z;
      float delta = Time.unscaledDeltaTime;
      int section = z < 102 ? 0 : z < 139 ? 1 : z < 163 ? 2 : z < 185 ? 3 : 4;
      float milliseconds = delta * 1000f;
      frames[section].Add(milliseconds);
      var bin = (returning, Mathf.FloorToInt(z / 4) * 4);
      if (!routeBins.TryGetValue(bin, out var binFrames))
        routeBins.Add(bin, binFrames = new List<float>(72));
      binFrames.Add(milliseconds);
      if (z >= end && !returning)
      {
        if (orbit)
        {
          if (northTurnStarted < 0)
            northTurnStarted = Time.realtimeSinceStartup;
          float turn = Mathf.Clamp01((Time.realtimeSinceStartup - northTurnStarted) / 1.5f);
          float phase = (Time.realtimeSinceStartup - started) * .65f;
          orbit.SetScriptedOrbit(Mathf.SmoothStep(0, 180f, turn) + Mathf.Sin(phase) * 27f, 14f);
          if (turn < 1)
            continue;
        }
        returning = true;
      }
      if (returning && z <= start)
      {
        completed = true;
        break;
      }
      float direction = returning ? -1f : 1f;
      var path = new Vector3((z < 181 ? 128f : 129f) - player.transform.position.x, 0, direction * 3).normalized;
      float step = Mathf.Min(.05f, delta);
      verticalSpeed = controller.isGrounded ? -2f : Mathf.Max(-12f, verticalSpeed - 22f * step);
      controller.Move((path * speed + Vector3.up * verticalSpeed) * step);
      player.transform.rotation = Quaternion.LookRotation(path);
      PlaceCamera(direction);
    }

    var report = new List<string>
    {
      $"GPU={SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType}",
      $"Route completed={completed}; elapsed={Time.realtimeSinceStartup - started:F1}s; final z={player.transform.position.z:F2}",
      $"Internal size {HDCamera.GetOrCreate(camera).actualWidth}x{HDCamera.GetOrCreate(camera).actualHeight}",
      $"Camera: {(orbit ? "gameplay orbit with collision" : "legacy scripted camera")}"
    };
    for (int index = 0; index < groups.Length; index++)
    {
      var samples = frames[index];
      samples.Sort();
      if (samples.Count == 0)
      {
        report.Add(groups[index] + ": no samples");
        continue;
      }
      float p95 = samples[Mathf.CeilToInt(samples.Count * .95f) - 1];
      float p99 = samples[Mathf.CeilToInt(samples.Count * .99f) - 1];
      report.Add($"{groups[index]}: {1000f / samples.Average():F1} FPS average; p95={p95:F2} ms p99={p99:F2} ms; {samples.Count} frames");
    }
    var hotspots = routeBins.Where(item => item.Value.Count >= 12).Select(item =>
    {
      item.Value.Sort();
      return (item.Key, p95: item.Value[Mathf.CeilToInt(item.Value.Count * .95f) - 1]);
    }).OrderByDescending(item => item.p95).Take(10);
    foreach (var hotspot in hotspots)
      report.Add($"Hotspot {(hotspot.Key.southbound ? "southbound" : "northbound")} z={hotspot.Key.z}–{hotspot.Key.z + 4} p95={hotspot.p95:F2} ms");
    File.WriteAllLines(Path.Combine(Application.dataPath, "../forest-route-benchmark.txt"), report);
    Debug.Log(string.Join("\n", report));
    Application.Quit(completed ? 0 : 2);
 }
}
