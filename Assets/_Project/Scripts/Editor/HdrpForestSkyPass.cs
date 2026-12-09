using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
public static class HdrpForestSkyPass
{
 public static void Run(){
   foreach(var name in new[]{"South","North"}){
     bool north=name=="North";var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/HDRP/"+name+".asset");
     p.TryGet<VisualEnvironment>(out var v);v.cloudType.Override((int)CloudType.CloudLayer);
     if(!p.TryGet<CloudLayer>(out var c)){c=p.Add<CloudLayer>(true);c.name="CloudLayer";AssetDatabase.AddObjectToAsset(c,p);}
     c.opacity.Override(north?.36f:.62f);EditorUtility.SetDirty(c);EditorUtility.SetDirty(v);
     p.TryGet<GradientSky>(out var s);
     s.top.Override(north?new Color(.022f,.044f,.085f):new Color(.12f,.27f,.45f));
     s.middle.Override(north?new Color(.045f,.09f,.15f):new Color(.30f,.36f,.40f));
     EditorUtility.SetDirty(s);EditorUtility.SetDirty(p);
   }
   AssetDatabase.SaveAssets();Debug.Log("FOREST SKY configured");EditorApplication.Exit(0);
 }
}
