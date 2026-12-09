using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpNorthReflectancePass
{
    public static void Run()
    {
        foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/_Project/HDRP/Materials"})){
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m.shader.name!="HDRP/Lit")continue;
            bool hut=path.Contains("Chapter1 rubble")||path.Contains("North review limestone")||path.Contains("Hut roof")||path.Contains("Hut floor")||path.Contains("Recording shelter stone");
            bool ground=path.Contains("Sanctum surface")||path.Contains("Forest path")||path.Contains("Wet root apron");
            if(!hut&&!ground)continue;
            m.SetFloat("_MaterialID",1);
            m.SetColor("_SpecularColor",new Color(hut?.018f:.035f,hut?.018f:.035f,hut?.018f:.035f,1));
            m.SetFloat("_EnableGeometricSpecularAA",1);
            m.SetFloat("_Smoothness",hut?.08f:.17f);
            m.SetFloat("_SmoothnessRemapMax",hut?.10f:.28f);
            if(hut){m.SetFloat("_NormalScale",.5f);m.SetFloat("_SmoothnessRemapMin",0f);m.SetColor("_BaseColor",m.GetColor("_BaseColor")*.8f); }
            HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();Debug.Log("Reflectance pass complete");EditorApplication.Exit(0);
    }
}
