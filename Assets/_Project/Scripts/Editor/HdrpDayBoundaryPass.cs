using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class HdrpDayBoundaryPass
{
 const string Root="Assets/_Project/HDRP";
 const string ScenePath="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static void Profile(bool north){
   var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+(north?"/North.asset":"/South.asset"));
   p.TryGet<Exposure>(out var exp);exp.fixedExposure.Override(2f);
   p.TryGet<GradientSky>(out var sky);sky.top.Override(north?new Color(.025f,.053f,.10f):new Color(.20f,.31f,.44f));
   sky.middle.Override(north?new Color(.045f,.09f,.15f):new Color(.54f,.46f,.32f));
   sky.bottom.Override(north?new Color(.025f,.04f,.05f):new Color(.13f,.14f,.12f));sky.exposure.Override(north?3.2f:4.2f);
   p.TryGet<Fog>(out var fog);fog.meanFreePath.Override(north?47f:120f);
   foreach(var c in p.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(p);
 }
 static Texture2D Cookie(float centerZ,float size,float bridgeHalf, Quaternion rot){
   const int res=512;var t=new Texture2D(res,res,TextureFormat.RGBA32,false,true);
   var pixels=new Color32[res*res];
   Vector3 up=rot*Vector3.up,right=rot*Vector3.right;
   for(int y=0;y<res;y++)for(int x=0;x<res;x++){
      float u=(x/(float)(res-1)-.5f)*size,v=(y/(float)(res-1)-.5f)*size;
      // Project the light plane onto the average terrain height.
      float z=centerZ+right.z*u+up.z*v;
      float gradual=Mathf.SmoothStep(0,1,Mathf.InverseLerp(centerZ-70,centerZ+65,z));
      float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(centerZ-2.5f,centerZ+2.5f,z));
      float fade=Mathf.Lerp(1f,.57f,gradual)*Mathf.Lerp(1f,.065f,edge);
      Color tint=Color.Lerp(new Color(1,.83f,.61f),new Color(.55f,.74f,1),edge)*fade;
      pixels[y*res+x]=new Color32((byte)(Mathf.Clamp01(tint.r)*255),(byte)(Mathf.Clamp01(tint.g)*255),(byte)(Mathf.Clamp01(tint.b)*255),255);
   }
   t.SetPixels32(pixels);t.Apply();string path=Root+"/Day boundary sunlight cookie.png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.sRGBTexture=false;imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
   return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene(ScenePath);
   var bridge=GameObject.Find("Bridge");var rs=bridge.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   Debug.Log("BOUNDARY bridge "+b);
   var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.transform.position=new Vector3(b.center.x,b.center.y,b.center.z);
   sun.transform.rotation=Quaternion.Euler(82,0,0);sun.color=Color.white;sun.intensity=205;sun.shadows=LightShadows.Soft;
   sun.cookie=Cookie(b.center.z,350,b.extents.z,sun.transform.rotation);sun.cookieSize2D=new Vector2(350,350);
   foreach(var x in Object.FindObjectsByType<AncientForestLightingTransition>(FindObjectsInactive.Include))x.enabled=false;
   foreach(var x in Object.FindObjectsByType<HdrpNorthTransition>(FindObjectsInactive.Include)){x.startZ=b.min.z-15;x.endZ=b.max.z+28;}
      Profile(false);Profile(true);
   var fogObject=GameObject.Find("North bank spatial mist");
   if(!fogObject)fogObject=new GameObject("North bank spatial mist");
   fogObject.transform.position=new Vector3(b.center.x,b.center.y+12,b.center.z+62);
   var localFog=fogObject.GetComponent<LocalVolumetricFog>();if(!localFog)localFog=fogObject.AddComponent<LocalVolumetricFog>();
   var fp=localFog.parameters;fp.size=new Vector3(180,50,122);fp.albedo=new Color(.19f,.29f,.42f);fp.meanFreePath=75;fp.positiveFade=new Vector3(.15f,.25f,.15f);fp.negativeFade=new Vector3(.15f,.2f,.12f);localFog.parameters=fp;
   var north=GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>();north.weight=1;
   var hutLight=GameObject.Find("Hut cool reflected daylight");if(hutLight)hutLight.GetComponent<Light>().intensity=190;
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("BOUNDARY saved");EditorApplication.Exit(0);
 }
}
