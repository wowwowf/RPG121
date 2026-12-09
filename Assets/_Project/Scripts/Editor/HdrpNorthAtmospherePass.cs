using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using System.IO;

public static class HdrpNorthAtmospherePass
{
    const string Root="Assets/_Project/HDRP";
    static T Add<T>(VolumeProfile p) where T:VolumeComponent
    {
        if(p.TryGet<T>(out var item))return item;
        item=p.Add<T>(true);
        item.name=typeof(T).Name;
        AssetDatabase.AddObjectToAsset(item,p);
        return item;
    }
    static void Profile(bool north)
    {
        var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+(north?"/North.asset":"/South.asset"));
        Add<VisualEnvironment>(p).skyType.Override((int)SkyType.Gradient);
        var sky=Add<GradientSky>(p);
        sky.top.Override(north?new Color(.025f,.055f,.105f):new Color(.24f,.42f,.65f));
        sky.middle.Override(north?new Color(.07f,.13f,.22f):new Color(.65f,.61f,.47f));
        sky.bottom.Override(north?new Color(.025f,.045f,.055f):new Color(.22f,.24f,.19f));
        sky.exposure.Override(north?3.5f:6f);
        var fog=Add<Fog>(p);fog.enabled.Override(true);fog.enableVolumetricFog.Override(true);
        fog.meanFreePath.Override(north?65f:180f);fog.baseHeight.Override(north?18f:0f);fog.maximumHeight.Override(north?50f:45f);fog.maxFogDistance.Override(350f);
        var exp=Add<Exposure>(p);exp.mode.Override(ExposureMode.Fixed);exp.fixedExposure.Override(north?1.25f:6f);
        Add<Tonemapping>(p).mode.Override(TonemappingMode.ACES);
        var bloom=Add<Bloom>(p);bloom.intensity.Override(.1f);
        foreach(var c in p.components)EditorUtility.SetDirty(c);
        EditorUtility.SetDirty(p);
    }
    static Texture2D Raw(string path)
    {
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(path));return t;
    }
    static void Foliage(string material,string basename,string resolution)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+material+".mat");
        string path="Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork/"+basename;
        if(!m||!File.Exists(path+"_alpha_"+resolution+".jpg")||!File.Exists(path+"_diff_"+resolution+".jpg"))return;
        var c=Raw(path+"_diff_"+resolution+".jpg");var a=Raw(path+"_alpha_"+resolution+".jpg");
        var pixels=c.GetPixels32();
        for(int y=0;y<c.height;y++)for(int x=0;x<c.width;x++){
            int i=y*c.width+x;var q=pixels[i];q.a=(byte)Mathf.RoundToInt(255*a.GetPixelBilinear((x+.5f)/c.width,(y+.5f)/c.height).r);pixels[i]=q;
        }
        c.SetPixels32(pixels);c.Apply();
        string output=Root+"/Textures/"+basename+" cutout.png";
        File.WriteAllBytes(output,c.EncodeToPNG());Object.DestroyImmediate(a);Object.DestroyImmediate(c);
        AssetDatabase.ImportAsset(output,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(output);imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.mipMapsPreserveCoverage=true;imp.alphaTestReferenceValue=.4f;imp.SaveAndReimport();
        m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(output));m.SetColor("_BaseColor",new Color(.65f,.75f,.60f,1));
        m.SetFloat("_AlphaCutoffEnable",1);m.SetFloat("_AlphaCutoff",.4f);m.SetFloat("_DoubleSidedEnable",1);m.SetFloat("_Smoothness",.24f);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
    }
    public static void Run()
    {
        Profile(false);Profile(true);
        Foliage("001_flower_heliophila","flower_heliophila","1k");
        Foliage("007_Scanned fern fronds","fern_02","2k");
        Foliage("009_moss_01","moss_01","1k");
        Foliage("013_grass_medium_02","grass_medium_02","1k");
        AssetDatabase.SaveAssets();Debug.Log("NORTH ATMOSPHERE PASS complete");EditorApplication.Exit(0);
    }
}
