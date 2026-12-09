using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;

public static class TripoHutInspect
{
    const string Root="Assets/_Project/Art/Models/Chapter1/TripoHut";
    const string ScenePath="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static void Shot(Camera c,string label,Vector3 pos,Vector3 target){
        c.transform.position=pos;c.transform.rotation=Quaternion.LookRotation(target-pos);c.fieldOfView=43;
        var rt=new RenderTexture(1100,800,24);rt.Create();var req=new RenderPipeline.StandardRequest{destination=rt};
        for(int i=0;i<8;i++)RenderPipeline.SubmitRenderRequest(c,req);
        RenderTexture.active=rt;var tx=new Texture2D(1100,800,TextureFormat.RGB24,false);tx.ReadPixels(new Rect(0,0,1100,800),0,0);tx.Apply();
        File.WriteAllBytes("verification/"+label+".png",tx.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(tx);Object.DestroyImmediate(rt);
    }
    static Texture2D Mask(string dir){
        string path=dir+"/roughness.jpg";var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);t.LoadImage(File.ReadAllBytes(path));var p=t.GetPixels32();
        for(int i=0;i<p.Length;i++)p[i]=new Color32(0,255,255,(byte)(255-p[i].r));t.SetPixels32(p);t.Apply();
        string outp=dir+"/HDRP_Mask.png";File.WriteAllBytes(outp,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(outp,ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(outp);imp.sRGBTexture=false;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(outp);
    }
    public static Material MaterialFor(string dir,string name){
        var normal=(TextureImporter)AssetImporter.GetAtPath(dir+"/normal.jpg");if(normal.textureType!=TextureImporterType.NormalMap){normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();}
        var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+name+".mat");
        if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,Root+"/"+name+".mat");}
        m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/basecolor.jpg"));m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"/normal.jpg"));m.SetTexture("_MaskMap",Mask(dir));
        m.SetColor("_BaseColor",new Color(.85f,.85f,.82f));m.SetFloat("_Metallic",0);m.SetFloat("_MetallicRemapMax",0);m.SetFloat("_SmoothnessRemapMax",.65f);m.SetFloat("_NormalScale",.85f);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
    }
    public static void Run(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Hut_LOD0.fbx");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(model);var m=MaterialFor(Root,"Hut HDRP LOD0");
        var low=MaterialFor(Root+"/LowTextures","Hut HDRP LOD2");
        var rs=go.GetComponentsInChildren<Renderer>();foreach(var r in rs)r.sharedMaterials=Enumerable.Repeat(m,r.sharedMaterials.Length).ToArray();
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);Debug.Log("TRIPO bounds "+b+" model scale "+go.transform.localScale);
        go.transform.position-=b.center;go.transform.localScale*=7.3f/b.size.x;
        rs=go.GetComponentsInChildren<Renderer>();b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        var light=new GameObject("Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=300;light.transform.rotation=Quaternion.Euler(40,-35,0);light.gameObject.AddComponent<HDAdditionalLightData>();
        var fill=new GameObject("Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=120;fill.transform.rotation=Quaternion.Euler(30,145,0);fill.gameObject.AddComponent<HDAdditionalLightData>();
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.gameObject.AddComponent<HDAdditionalCameraData>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.3f,.3f,.3f);
        foreach(var i in new[]{0,1,2,3}){var dir=Quaternion.Euler(0,i*90,0)*new Vector3(0,0,1);Shot(cam,"tripo-hut-side-"+i,b.center+dir*12+Vector3.up*3,b.center);}
        AssetDatabase.SaveAssets();Debug.Log("TRIPO audit complete");EditorApplication.Exit(0);
    }
}
