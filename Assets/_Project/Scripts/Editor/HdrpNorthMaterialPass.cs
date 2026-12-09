using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static class HdrpNorthMaterialPass
{
    const string Root = "Assets/_Project/HDRP";
    const string Rock = "Assets/_Project/Scenes/Maps/NorthGateFinal/rock_face_03";
    const string Bark = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork/bark_willow";
    static Texture2D Load(string path, bool linear)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
        t.LoadImage(File.ReadAllBytes(path));
        return t;
    }
    static Texture2D Save(Texture2D t, string name, bool linear)
    {
        string path = Root + "/Textures/" + name + ".png";
        File.WriteAllBytes(path,t.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = !linear;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        Object.DestroyImmediate(t);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D Mask(string path, string name, float smoothScale)
    {
        var src=Load(path,true);
        var pixels=src.GetPixels32();
        for(int i=0;i<pixels.Length;i++){
            var q=pixels[i];
            pixels[i]=new Color32(0,q.r,255,(byte)Mathf.Clamp(Mathf.RoundToInt((255-q.g)*smoothScale),0,255));
        }
        src.SetPixels32(pixels);src.Apply();
        return Save(src,name,true);
    }
    static Texture2D NeutralStone()
    {
        var src=Load(Rock+"_diff.jpg",false);
        var pixels=src.GetPixels32();
        for(int i=0;i<pixels.Length;i++){
            var q=pixels[i];float lum=.24f*q.r+.67f*q.g+.09f*q.b;
            pixels[i]=new Color32((byte)Mathf.Clamp(lum*.97f+q.r*.03f,0,255),(byte)Mathf.Clamp(lum*.99f+q.g*.01f,0,255),(byte)Mathf.Clamp(lum*1.01f,0,255),255);
        }
        src.SetPixels32(pixels);src.Apply();
        return Save(src,"Weathered limestone color",false);
    }
    static void Configure(Material m,Texture color,Texture normal,Texture mask,float repeat,Color tint,float normalScale,float smoothMax)
    {
        m.SetTexture("_BaseColorMap",color);m.SetTexture("_NormalMap",normal);m.SetTexture("_MaskMap",mask);
        m.SetFloat("_UVBase",5);m.SetFloat("_TexWorldScale",repeat);m.SetTextureScale("_BaseColorMap",Vector2.one);m.SetFloat("_InvTilingScale",1);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",0);m.SetFloat("_MetallicRemapMin",0);m.SetFloat("_MetallicRemapMax",0);
        m.SetFloat("_SmoothnessRemapMin",.02f);m.SetFloat("_SmoothnessRemapMax",smoothMax);
        m.SetFloat("_AORemapMin",.2f);m.SetFloat("_AORemapMax",1);m.SetFloat("_NormalScale",normalScale);
        HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
    }
    public static void Run()
    {
        Directory.CreateDirectory(Root+"/Textures");AssetDatabase.Refresh();
        var stone=NeutralStone();
        var rockNormal=AssetDatabase.LoadAssetAtPath<Texture2D>(Rock+"_nor_gl.jpg");
        var rockMask=Mask(Rock+"_arm.jpg","Weathered stone mask",1);
        var barkColor=AssetDatabase.LoadAssetAtPath<Texture2D>(Bark+"_diff_2k.jpg");
        var barkNormal=AssetDatabase.LoadAssetAtPath<Texture2D>(Bark+"_nor_gl_2k.jpg");
        var barkMask=Mask(Bark+"_arm_2k.jpg","Alder bark mask",.7f);
        int count=0;
        foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Materials"})){
            var path=AssetDatabase.GUIDToAssetPath(g);var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(path.Contains("Chapter1 rubble")||path.Contains("North review limestone")||path.Contains("Recording shelter stone")){
                Configure(m,stone,rockNormal,rockMask,1.5f,new Color(.75f,.74f,.68f),.75f,.48f);count++;
            }else if(path.Contains("Scanned cliff")||path.Contains("Rock face returns")){
                Configure(m,stone,rockNormal,rockMask,.48f,new Color(.53f,.58f,.57f),.9f,.48f);count++;
            }else if(path.Contains("Close range alder")||path.Contains("Weathered bark")||path.Contains("RootFlare")||path.Contains("weathered heartwood")||path.Contains("Hanging roots")){
                Configure(m,barkColor,barkNormal,barkMask,1.6f,new Color(.67f,.65f,.57f),.9f,.39f);count++;
            }
        }
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        var hut=GameObject.Find("Chapter1 StoneHut");
        if(hut){
            foreach(var r in hut.GetComponentsInChildren<Renderer>(true)){
                var n=r.name.ToLowerInvariant();if(!n.Contains("roof")&&!n.Contains("floor")&&!n.Contains("threshold"))continue;
                bool roof=n.Contains("roof");string path=Root+"/Materials/"+(roof?"Hut roof slate.mat":"Hut floor limestone.mat");
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(mat,path);}
                Configure(mat,stone,rockNormal,rockMask,roof?1.1f:1.7f,roof?new Color(.39f,.45f,.46f):new Color(.60f,.60f,.54f),.85f,roof?.54f:.43f);
                r.sharedMaterial=mat;count++;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets(); Debug.Log("NORTH MATERIAL PASS: "+count+" material or renderer updates");EditorApplication.Exit(0);
    }
}
