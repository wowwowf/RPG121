using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class HdrpMigrationApply {
 const string Dir="Assets/_Project/HDRP";
 const string ScenePath="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static Texture Tex(Material m,params string[] names){foreach(var x in names)if(m.HasProperty(x)&&m.GetTexture(x))return m.GetTexture(x);return null;}
 static float F(Material m,string n,float fallback)=>m.HasProperty(n)?m.GetFloat(n):fallback;
 static Color C(Material m,params string[] names){foreach(var n in names)if(m.HasProperty(n))return m.GetColor(n);return Color.white;}
 static void SetTex(Material m,string key,Texture t){if(t&&m.HasProperty(key))m.SetTexture(key,t);}
 static Material Convert(Material m,int i){
   string path=Dir+"/Materials/"+i.ToString("D3")+"_"+m.name.Replace("/","_").Replace("\\","_")+".mat";
   var prev=AssetDatabase.LoadAssetAtPath<Material>(path); if(prev)return prev;
   string s=m.shader.name; bool plant=s.Contains("fronds")||m.name.Contains("LeafAtlas")||m.name.Contains("FrondAtlas");
   bool water=s.Contains("Creek"); bool flame=s=="Unlit/Color";
   var n=new Material(Shader.Find(flame?"HDRP/Unlit":"HDRP/Lit"));n.name=m.name;
   Color tint=C(m,"_Color","_Tint","_BaseColor");
   if(flame){n.SetColor("_UnlitColor",tint*2); }
   else{
      n.SetColor("_BaseColor",water?new Color(.11f,.21f,.20f,.65f):tint);
      SetTex(n,"_BaseColorMap",Tex(m,"_MainTex","_BaseMap","_BaseColorMap"));
      SetTex(n,"_NormalMap",Tex(m,"_BumpMap","_NormalMap","_Normal"));
      if(m.HasProperty("_MainTex")){
        n.SetTextureScale("_BaseColorMap",m.GetTextureScale("_MainTex"));n.SetTextureOffset("_BaseColorMap",m.GetTextureOffset("_MainTex"));
      }
      n.SetFloat("_Smoothness",water?.88f:Mathf.Clamp(F(m,"_Glossiness",F(m,"_Smoothness",.32f)),.13f,.8f));
      n.SetFloat("_Metallic",Mathf.Clamp01(F(m,"_Metallic",0)));
      if(plant||F(m,"_Mode",0)==1||m.IsKeywordEnabled("_ALPHATEST_ON")){
        n.SetFloat("_AlphaCutoffEnable",1); n.SetFloat("_AlphaCutoff",F(m,"_Cutoff",.45f)); n.SetFloat("_DoubleSidedEnable",1);
      }
      if(water||F(m,"_Mode",0)>=2){n.SetFloat("_SurfaceType",1);n.SetFloat("_BlendMode",0);n.SetFloat("_DoubleSidedEnable",1);}
   }
   HDMaterial.ValidateMaterial(n);AssetDatabase.CreateAsset(n,path);return n;
 }
 static Volume MakeVolume(bool north){
   var profile=ScriptableObject.CreateInstance<VolumeProfile>();
   AssetDatabase.CreateAsset(profile,Dir+(north?"/North.asset":"/South.asset"));
   var visual=profile.Add<VisualEnvironment>(true);visual.skyType.value=(int)SkyType.Gradient;
   var sky=profile.Add<GradientSky>(true);sky.top.value=north?new Color(.035f,.08f,.16f):new Color(.24f,.42f,.65f);sky.middle.value=north?new Color(.1f,.18f,.27f):new Color(.65f,.61f,.47f);sky.bottom.value=north?new Color(.04f,.06f,.08f):new Color(.22f,.24f,.19f);sky.exposure.value=north?0:3;
   var fog=profile.Add<Fog>(true);fog.enabled.value=true;fog.enableVolumetricFog.value=true;fog.meanFreePath.value=north?55:220;fog.baseHeight.value=0;fog.maximumHeight.value=42;fog.maxFogDistance.value=350;
   var exp=profile.Add<Exposure>(true);exp.mode.value=ExposureMode.Fixed;exp.fixedExposure.value=north?4:8;
   profile.Add<Tonemapping>(true).mode.value=TonemappingMode.ACES;
   profile.Add<Bloom>(true).intensity.value=.11f;
   var g=new GameObject(north?"HDRP North Atmosphere":"HDRP South Atmosphere");var v=g.AddComponent<Volume>();v.isGlobal=true;v.priority=north?10:0;v.weight=north?0:1;v.sharedProfile=profile;return v;
 }
 public static void Run(){
   Directory.CreateDirectory(Dir+"/Materials");AssetDatabase.Refresh();
   var asset=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(Dir+"/Pipeline.asset");
   if(!asset){asset=ScriptableObject.CreateInstance<HDRenderPipelineAsset>();AssetDatabase.CreateAsset(asset,Dir+"/Pipeline.asset");}
   PlayerSettings.colorSpace=ColorSpace.Linear; GraphicsSettings.defaultRenderPipeline=asset;QualitySettings.renderPipeline=asset;
   var scene=EditorSceneManager.OpenScene(ScenePath);
   var map=new Dictionary<Material,Material>(); int disabled=0;
   foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)){
     var mats=r.sharedMaterials;bool changed=false;
     for(int j=0;j<mats.Length;j++){
       var m=mats[j];if(!m||m.shader.name.StartsWith("HDRP/"))continue;
       if(m.shader.name.Contains("Light in mist")||m.shader.name.Contains("Light Shaft")||m.shader.name.Contains("Light volume")||m.shader.name.Contains("Shallow reflection")){r.enabled=false;disabled++ ;continue;}
       if(!map.TryGetValue(m,out var n)){n=Convert(m,map.Count);map.Add(m,n);}mats[j]=n;changed=true;
     }
     if(changed)r.sharedMaterials=mats;
   }
   foreach(var t in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include)){var tm=new Material(Shader.Find("HDRP/TerrainLit"));AssetDatabase.CreateAsset(tm,Dir+"/Terrain.mat");t.materialTemplate=tm;}
   foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)){
     if(!l.TryGetComponent<HDAdditionalLightData>(out var hd))hd=l.gameObject.AddComponent<HDAdditionalLightData>();
     float old=l.intensity; l.intensity=l.type==LightType.Directional?Mathf.Clamp(old*180,100,350):Mathf.Clamp(old*350,50,1800); 
   }
   foreach(var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)){if(!cam.TryGetComponent<HDAdditionalCameraData>(out var data))data=cam.gameObject.AddComponent<HDAdditionalCameraData>(); data.antialiasing=HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;}
   MakeVolume(false); var north=MakeVolume(true);
   foreach(var x in Object.FindObjectsByType<AncientForestNightSky>(FindObjectsInactive.Include))x.enabled=false;
   var transition=Object.FindAnyObjectByType<AncientForestLightingTransition>();if(transition){var driver=transition.gameObject.AddComponent<HdrpNorthTransition>();driver.north=north;}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
   Debug.Log("HDRP MIGRATION APPLIED materials="+map.Count+" old effect renderers hidden="+disabled);EditorApplication.Exit(0);
 }
}
