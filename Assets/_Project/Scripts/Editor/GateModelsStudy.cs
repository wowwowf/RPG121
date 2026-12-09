using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class GateModelsStudy
{
    const string Dir="Assets/_Project/Scenes/Maps/NorthGateModels";
    const string ScenePath=Dir+"/NorthGate_Tripo.unity";
    static string Raw(string name,string file)=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../GateImports",name,file));
    static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/GateModels"));
    static Mesh BuildMesh(string n,bool collision)
    {
        string file=collision?"collision":"mesh";
        string path=Dir+"/"+n+"/"+file+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved)return saved;
        using(var r=new BinaryReader(File.OpenRead(Raw(n,file+".bin")))){
            int nv=r.ReadInt32(),ni=r.ReadInt32();var v=new Vector3[nv];
            for(int i=0;i<nv;i++)v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            var m=new Mesh{name=n+" "+file,indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.vertices=v;
            if(!collision){var uv=new Vector2[nv];for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());m.uv=uv;}
            var tri=new int[ni];for(int i=0;i<ni;i++)tri[i]=r.ReadInt32();m.triangles=tri;
            if(!collision){m.RecalculateNormals();m.RecalculateTangents();}m.RecalculateBounds();AssetDatabase.CreateAsset(m,path);return m;
        }
    }
    static Texture2D LoadRaw(string path){var t=new Texture2D(2,2,TextureFormat.RGB24,false,true);ImageConversion.LoadImage(t,File.ReadAllBytes(path));return t;}
    static Material Surface(string n)
    {
        string d=Dir+"/"+n+"/";var existing=AssetDatabase.LoadAssetAtPath<Material>(d+n+".mat");if(existing)return existing;
        var rough=LoadRaw(Raw(n,"roughness.jpg"));var met=LoadRaw(Raw(n,"metallic.jpg"));
        var values=met.GetPixels32();var rv=rough.GetPixels32();
        for(int i=0;i<values.Length;i++)values[i]=new Color32(values[i].r,0,0,(byte)(255-rv[i].r));
        var pack=new Texture2D(met.width,met.height,TextureFormat.RGBA32,false,true);pack.SetPixels32(values);pack.Apply();
        File.WriteAllBytes(d+"Surface.png",pack.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pack);UnityEngine.Object.DestroyImmediate(rough);UnityEngine.Object.DestroyImmediate(met);
        AssetDatabase.ImportAsset(d+"Surface.png");
        foreach(var tex in new[]{"basecolor.jpg","normal.jpg","Surface.png"}){
            var imp=(TextureImporter)AssetImporter.GetAtPath(d+tex);imp.maxTextureSize=4096;
            if(tex=="normal.jpg")imp.textureType=TextureImporterType.NormalMap;
            if(tex=="Surface.png"){imp.sRGBTexture=false;imp.alphaSource=TextureImporterAlphaSource.FromInput;}imp.SaveAndReimport();
        }
        var m=new Material(Shader.Find("Standard"));m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture>(d+"basecolor.jpg");m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture>(d+"normal.jpg"));m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture>(d+"Surface.png"));m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICGLOSSMAP");m.SetFloat("_GlossMapScale",.82f);AssetDatabase.CreateAsset(m,d+n+".mat");return m;
    }
    static GameObject Add(string name,Vector3 scale,float x,float z,float bury,float yaw,Transform parent)
    {
        var go=new GameObject(name);go.transform.SetParent(parent);
        go.transform.position=new Vector3(x,Terrain.activeTerrain.SampleHeight(new Vector3(x,0,z))-bury,z);
        go.transform.localScale=scale;go.transform.rotation=Quaternion.Euler(0,yaw,0);
        go.AddComponent<MeshFilter>().sharedMesh=Fit(name,false,go.transform);var material=Surface(name); if(name!="Alder"){material.color=new Color(.88f,.78f,.64f);material.SetFloat("_BumpScale",.72f);EditorUtility.SetDirty(material);}go.AddComponent<MeshRenderer>().sharedMaterial=material;
        go.AddComponent<MeshCollider>().sharedMesh=Fit(name,true,go.transform);return go;
    }
    static Mesh Fit(string name,bool collision,Transform tr)
    {
        var source=BuildMesh(name,collision);
        var mesh=UnityEngine.Object.Instantiate(source);var v=mesh.vertices;
        float centre=Terrain.activeTerrain.SampleHeight(tr.position);
        for(int i=0;i<v.Length;i++){
            var w=tr.TransformPoint(v[i]);float ground=Terrain.activeTerrain.SampleHeight(w);
            float weight=name=="Alder"?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.25f,v[i].y)):1;
            float outward=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.23f,Mathf.Abs(v[i].x)));
            float settle=name=="Alder"?(.48f+1.55f*outward):0;
            w.y+=weight*(ground-centre-settle);v[i]=tr.InverseTransformPoint(w);
        }
        mesh.vertices=v;mesh.RecalculateBounds();if(!collision){mesh.RecalculateNormals();mesh.RecalculateTangents();}
        string path=Dir+"/"+name+"/"+(collision?"GroundedCollision":"GroundedModel")+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);return saved;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateLight/NorthGate_SilverCanopy.unity");
        GameObject.Find("North Gate - Alder and old sluice").SetActive(false);
        var g=new GameObject("North Gate - Tripo landmarks").transform;
        Add("Alder",new Vector3(43,36,27),127.7f,150,.65f,0,g);
        Add("West",new Vector3(8,7.4f,7.4f),121.4f,143.7f,.43f,-18,g);
        Add("East",new Vector3(7.2f,6f,7.2f),134.1f,142.9f,.37f,23,g);
        if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new IOException(ScenePath);
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("GateModelsCheck",true);EditorApplication.EnterPlaymode();
    }
    static GateModelsStudy(){EditorApplication.update+=Tick;}
    static int stage,nextFrame;
    static void Tick()
    {
        if(!SessionState.GetBool("GateModelsCheck",false)||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(12,nextFrame))return;
        try{
            var p=GameObject.Find("TestPlayer");var cc=p.GetComponent<CharacterController>();
            var cam=Camera.main;
            if(stage==0){
                cc.enabled=false;p.transform.position=new Vector3(128,Terrain.activeTerrain.SampleHeight(new Vector3(128,0,98))+1.01f,98);cc.enabled=true;
            }else{
                cam.transform.SetPositionAndRotation(p.transform.position+(stage==1?new Vector3(1,1.6f,-4.8f):new Vector3(1,1.55f,-4.7f)),stage==1?Quaternion.Euler(-2,-2,0):Quaternion.Euler(-5,-4,0));
                var rt=RenderTexture.GetTemporary(1440,810,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(Output,"NorthGate-"+stage+".png"),tex.EncodeToPNG());
                cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);
                if(stage==3){Debug.Log("TRAVERSAL "+p.transform.position); if(p.transform.position.z<160 || Mathf.Abs(p.transform.position.x-128)>1.2f)throw new Exception("Gate traversal failed");SessionState.SetBool("GateModelsCheck",false);EditorApplication.Exit(0);return;}
                Physics.SyncTransforms();int steps=stage==1?196:295;for(int i=0;i<steps;i++)cc.Move(new Vector3(0,-.10f,.15f));
            }
            stage++;nextFrame=Time.frameCount+12;
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool("GateModelsCheck",false);EditorApplication.Exit(2);}
    }
}






