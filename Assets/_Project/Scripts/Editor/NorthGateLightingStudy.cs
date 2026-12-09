using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class NorthGateLightingStudy
{
    const string Baseline="Assets/_Project/Scenes/Maps/AncientForest_NorthGate/AncientForest_BridgeStudy.unity";
    const string Dir="Assets/_Project/Scenes/Maps/NorthGateLight";
    static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/BridgeLight"));
    static bool Warm => Array.IndexOf(Environment.GetCommandLineArgs(),"-warmGate")>=0;
    static string Label => Warm?"LateSun":"SilverCanopy";
    static Transform rig;
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color value);return value;}
    static Material Mat(string name,string shader)
    {
        string path=Dir+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}
        EditorUtility.SetDirty(m);return m;
    }
    static Light Spot(string name,Vector3 source,Vector3 target,float width,float range,float intensity,Color color)
    {
        var go=new GameObject(name);go.transform.SetParent(rig);go.transform.position=source;
        go.transform.rotation=Quaternion.LookRotation(target-source);
        var l=go.AddComponent<Light>();l.type=LightType.Spot;l.spotAngle=width;l.innerSpotAngle=width*.46f;
        l.range=range;l.intensity=intensity;l.color=color;l.renderMode=LightRenderMode.ForcePixel;
        return l;
    }
        static Texture2D CanopyCookie()
    {
        const int side=192;
        const string path=Dir+"/CanopyBreak.png";
        if(!File.Exists(path)){
            var tex=new Texture2D(side,side,TextureFormat.RGBA32,false,true);
            for(int y=0;y<side;y++)for(int x=0;x<side;x++){
                var u=(x+.5f)/side;var v=(y+.5f)/side;
                float edge=Mathf.Clamp01((.5f-Vector2.Distance(new Vector2(u,v),Vector2.one*.5f))*12);
                float coarse=Mathf.PerlinNoise(4+u*4.5f,1+v*5.7f);
                float fine=Mathf.PerlinNoise(u*14.2f,v*16.8f);
                float a=edge*Mathf.Lerp(.18f,.96f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.72f,.70f*coarse+.30f*fine)));
                tex.SetPixel(x,y,new Color(1,1,1,a));
            }
            tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType=TextureImporterType.Cookie;imp.textureShape=TextureImporterShape.Texture2D;imp.alphaSource=TextureImporterAlphaSource.FromInput;imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void Shaft(string name,Vector3 top,Vector3 bottom,float width,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());go.name=name;go.transform.SetParent(rig);
        go.transform.position=(top+bottom)/2;go.transform.rotation=Quaternion.FromToRotation(Vector3.up,top-bottom);
        go.transform.localScale=new Vector3(width,(top-bottom).magnitude,width*.7f);
        var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=material;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
    }
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        var scene=EditorSceneManager.OpenScene(Baseline);
        rig=new GameObject("North Gate - "+Label+" lighting").transform;
        var gate=GameObject.Find("North Gate - Alder and old sluice").transform.position;
        var key=Warm?C("FFD4A4"):C("CDE7F7");
        var sky=Mat(Label+" Sky","NorthGate/Cloud break sky");sky.SetColor("_SkyTint",Warm?C("727D8A"):C("253C50"));sky.SetColor("_Horizon",Warm?C("ADA397"):C("6A8392"));
        sky.SetColor("_Break",Warm?C("FFDFBB"):C("B6CED4"));sky.SetFloat("_Exposure",1);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Warm?C("909BA5"):C("839CB0");RenderSettings.ambientEquatorColor=Warm?C("5E6668"):C("425966");RenderSettings.ambientGroundColor=C("272C31");
        RenderSettings.fogColor=Warm?C("9B948C"):C("637D89");RenderSettings.fogDensity=Warm?.006f:.0068f;
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.color=Warm?C("FFD6A0"):C("A6C2D6");sun.intensity=Warm?.87f:.39f;
        sun.transform.rotation=Quaternion.Euler(Warm?23:38,Warm?-102:-115,0);sun.shadowStrength=Warm?.72f:.64f;sun.shadows=LightShadows.Soft;
        var player=GameObject.Find("TestPlayer");
        var tr=new SerializedObject(player.GetComponent<AncientForestLightingTransition>());
        tr.FindProperty("northSun").colorValue=Warm?C("FFE3C9"):C("C1D6E8");tr.FindProperty("northSunMultiplier").floatValue=.75f;
        tr.FindProperty("northFog").colorValue=Warm?C("9A9690"):C("698895");tr.FindProperty("northFogDensity").floatValue=.009f;tr.ApplyModifiedPropertiesWithoutUndo();
        var night=new SerializedObject(player.GetComponent<AncientForestNightSky>());
        night.FindProperty("nightTint").colorValue=Warm?C("737D8C"):C("30495A");night.FindProperty("nightExposure").floatValue=.83f;night.ApplyModifiedPropertiesWithoutUndo();
        var glow=Mat(Label+" Rays","NorthGate/Light in mist");glow.SetColor("_Tint",Warm?C("CE9968"):C("7398AA"));glow.SetFloat("_Density",Warm?.044f:.049f);
        var opening=gate+new Vector3(13,23,-5);
        Spot("Canopy break - silver bark",opening,gate+new Vector3(-4,5,0),48,43,Warm?4.4f:5.6f,key).cookie=CanopyCookie();
        Spot("Far opening - skylight",gate+new Vector3(8,17,13),gate+new Vector3(-1,0,12),72,33,1.65f,key).cookie=CanopyCookie();
                Spot("Distant valley through arch",gate+new Vector3(12,29,37),gate+new Vector3(-2,0,48),80,63,1.5f,key);
        Shaft("Light through fork",opening,gate+new Vector3(-5,.5f,1),7,glow);
        Shaft("Broken edge of canopy",opening+new Vector3(3,0,1),gate+new Vector3(-1.5f,0,2),2.2f,glow);
        Spot("Sky bounce on southern approach",new Vector3(121,23,94),new Vector3(128,16,105),90,29,1.65f,C("BED2DC"));
        Spot("Reflected skylight on bridge",new Vector3(119,22,121),new Vector3(129,16,127),85,25,1.05f,C("A5C5DA"));
        var lamp=GameObject.Find("NorthBridgeLantern_Test").GetComponent<Light>();
        lamp.color=C("FFAE55");lamp.intensity=1.15f;lamp.range=8.5f;lamp.renderMode=LightRenderMode.ForcePixel;
        var lastBoards=new Vector3(128,15.2f,137.5f);
        Spot("Lantern spill across boards",lamp.transform.position,lastBoards,85,10,.82f,C("FFBA73"));
                var lens=GameObject.CreatePrimitive(PrimitiveType.Sphere);lens.name="Lantern wick";
        UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());
        lens.transform.SetParent(rig);
        var fixture=GameObject.Find("wooden_lantern_01_1k");
        var centre=lamp.transform.position;
        if(fixture){
            var renderers=fixture.GetComponentsInChildren<Renderer>();
            if(renderers.Length>0){
                var bounds=renderers[0].bounds;
                foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                centre=bounds.center-new Vector3(0,0,bounds.extents.z*.93f);
            }
        }
        lens.transform.position=centre;lens.transform.localScale=new Vector3(.065f,.11f,.045f);
        var wick=Mat("Amber flame","Unlit/Color");wick.color=C("FFDF9F");
        lens.GetComponent<Renderer>().sharedMaterial=wick;lens.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Camera.main.gameObject.AddComponent<NorthGateCameraDepth>();
        var scenePath=Dir+"/NorthGate_"+Label+".unity";
        if(!EditorSceneManager.SaveScene(scene,scenePath,true))throw new IOException(scenePath);
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(scenePath);
        SessionState.SetBool("CaptureNorthGate",true);EditorApplication.EnterPlaymode();
    }
    static NorthGateLightingStudy(){EditorApplication.update+=Tick;}
    static int stage,nextFrame;
    static void Tick()
    {
        if(!SessionState.GetBool("CaptureNorthGate",false)||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(12,nextFrame))return;
        try{
            var p=GameObject.Find("TestPlayer");var cc=p.GetComponent<CharacterController>();
            var cam=Camera.main;
            if(stage==0){
                cc.enabled=false;p.transform.position=new Vector3(128,Terrain.activeTerrain.SampleHeight(new Vector3(128,0,98))+1.01f,98);cc.enabled=true;
            }else{
                cam.transform.SetPositionAndRotation(p.transform.position+(stage==1?new Vector3(1,1.6f,-4.8f):new Vector3(1,1.55f,-4.7f)),stage==1?Quaternion.Euler(-2,-2,0):Quaternion.Euler(-5,-4,0));
                var rt=RenderTexture.GetTemporary(1440,810,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(Output,Label+"-"+stage+".png"),tex.EncodeToPNG());
                cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);
                if(stage==3){if(p.transform.position.z<155)throw new Exception("Gate traversal failed");SessionState.SetBool("CaptureNorthGate",false);EditorApplication.Exit(0);return;}
                Physics.SyncTransforms();int steps=stage==1?196:204;for(int i=0;i<steps;i++)cc.Move(new Vector3(0,-.10f,.15f));
            }
            stage++;nextFrame=Time.frameCount+12;
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool("CaptureNorthGate",false);EditorApplication.Exit(2);}
    }
}



