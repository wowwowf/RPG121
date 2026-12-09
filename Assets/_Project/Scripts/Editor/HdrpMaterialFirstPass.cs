using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using System.Linq;
public static class HdrpMaterialFirstPass{
 static void Tri(Material m,float scale){m.SetFloat("_UVBase",5);m.SetFloat("_TexWorldScale",scale);m.SetTextureScale("_BaseColorMap",Vector2.one);m.SetFloat("_InvTilingScale",1);HDMaterial.ValidateMaterial(m);}
 public static void Run(){
  var root="Assets/_Project/HDRP/Materials";
  foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{root})){
    var path=AssetDatabase.GUIDToAssetPath(g);var m=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(!m.shader.name.Equals("HDRP/Lit"))continue;
    if(path.Contains("Scanned cliff")){Tri(m,.38f);m.SetFloat("_Smoothness",.24f);}
    else if(path.Contains("Sanctum surface")){Tri(m,.8f);m.SetFloat("_Smoothness",.34f);}
    else if(path.Contains("Forest path")||path.Contains("RootFlare")||path.Contains("Wet root apron")){Tri(m,.9f);m.SetFloat("_Smoothness",.26f);}
    else if(path.Contains("Close range alder")){
      var old=AssetDatabase.FindAssets("Close range alder t:Material").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(s=>!s.Contains("/HDRP/"));
      if(old!=null){var src=AssetDatabase.LoadAssetAtPath<Material>(old);var detail=src.GetTexture("_Detail");var normal=src.GetTexture("_DetailN");if(detail)m.SetTexture("_BaseColorMap",detail);if(normal)m.SetTexture("_NormalMap",normal);}
      Tri(m,1.4f);m.SetFloat("_NormalScale",.85f);m.SetFloat("_Smoothness",.24f);
    } else if(path.Contains("rubble")||path.Contains("review limestone")){m.SetFloat("_Smoothness",.15f);m.SetFloat("_NormalScale",.7f);}
    HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
  }
  AssetDatabase.SaveAssets();Debug.Log("HDRP MATERIAL FIRST PASS complete");EditorApplication.Exit(0);
 }
}
