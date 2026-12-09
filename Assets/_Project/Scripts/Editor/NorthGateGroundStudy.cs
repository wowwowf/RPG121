using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class NorthGateGroundStudy
{
    const string Maps="Assets/_Project/Scenes/Maps/";
    const string Dir=Maps+"NorthGateUnderstory";
    const string ScenePath=Dir+"/NorthGate_RootPath.unity";
    const string Textures="Assets/_Project/Art/Textures/";
    static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/GateGround"));
    static Terrain ground;

    static T Store<T>(T obj,string file) where T:Object
    {
        string path=Dir+"/"+file;
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!existing){AssetDatabase.CreateAsset(obj,path);return obj;}
        EditorUtility.CopySerialized(obj,existing);
        Object.DestroyImmediate(obj);
        EditorUtility.SetDirty(existing);
        return existing;
    }
    static TerrainLayer Layer(string name,string photo,float tile,Vector3 tone,float contrast)
    {
        var tex=new Texture2D(2,2,TextureFormat.RGB24,false);
        tex.LoadImage(File.ReadAllBytes(Textures+photo));
        var pix=tex.GetPixels32();
        double mean=pix.Average(p=>(p.r*.30+p.g*.59+p.b*.11));
        for(int i=0;i<pix.Length;i++){
            var p=pix[i];
            float lum=(float)((p.r*.30+p.g*.59+p.b*.11-mean)*contrast);
            pix[i]=new Color32(Channel(tone.x+lum+.15f*(p.r-p.g)),Channel(tone.y+lum),Channel(tone.z+lum+.15f*(p.b-p.g)),255);
        }
        tex.SetPixels32(pix);tex.Apply();
        string file=Dir+"/"+name+".jpg";File.WriteAllBytes(file,tex.EncodeToJPG(92));Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(file);
        var layer=new TerrainLayer{diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(file),tileSize=new Vector2(tile,tile),smoothness=.04f};
        return Store(layer,name+".terrainlayer");
    }
    static byte Channel(float v)=> (byte)Mathf.Clamp(Mathf.RoundToInt(v),0,255);
    static float Smooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
    static float Noise(float x,float z,float scale)=>Mathf.PerlinNoise(52.7f+x*scale,19.3f+z*scale);
    static float PathX(float z)=>128f+.65f*Mathf.Sin((z-141)*.19f);
    static void Paint()
    {
        var original=ground.terrainData;
        string path=Dir+"/NorthBank.asset";
        if(!AssetDatabase.LoadAssetAtPath<TerrainData>(path) && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),path))throw new IOException(path);
        var d=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        ground.terrainData=d;ground.GetComponent<TerrainCollider>().terrainData=d;
        var layers=original.terrainLayers.ToList();
        int baseCount=layers.Count;
        layers.Add(Layer("Moss hummocks","lush-lawn-grass-pbr-2k/lush-lawn-grass_2k_color.jpg",3.8f,new Vector3(78,83,52),1.35f));
        layers.Add(Layer("Root loam","ForestGround/textures/forest_ground_04_diff_2k.jpg",4.6f,new Vector3(78,66,53),1.05f));
        layers.Add(Layer("Worn stone trail","ForestGround/textures/forest_ground_04_diff_2k.jpg",3.1f,new Vector3(106,103,88),1.4f));
        d.terrainLayers=layers.ToArray();int w=d.alphamapWidth,h=d.alphamapHeight;
        var before=original.GetAlphamaps(0,0,w,h);var after=new float[h,w,layers.Count];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float x=ground.transform.position.x+d.size.x*i/(w-1),z=ground.transform.position.z+d.size.z*j/(h-1);
            float n=Noise(x,z,.14f),broad=Noise(x,z,.074f);
            float dx=(x-128)/33,dz=(z-150)/26;
            float cover=1-Smooth(.72f,1.07f,Mathf.Sqrt(dx*dx+dz*dz)+(broad-.5f)*.23f);
            float lateral=Mathf.Abs(x-PathX(z));
            float trail=(1-Smooth(1.12f,2.45f,lateral+(n-.5f)*1.25f))*Smooth(131,137,z)*(1-Smooth(160,175,z));
            float roots=Mathf.Exp(-Mathf.Pow((z-148)/6.0f,2))*Mathf.Exp(-Mathf.Pow((lateral-8)/8.5f,2));
            float moss=Smooth(.26f,.72f,.65f*broad+.35f*n+Mathf.Min(lateral,10)*.007f-.21f*roots)*(1-trail);
            for(int k=0;k<baseCount;k++)after[j,i,k]=before[j,i,k]*(1-cover);
            after[j,i,baseCount]=cover*moss;after[j,i,baseCount+1]=cover*(1-trail-moss);after[j,i,baseCount+2]=cover*trail;
        }
        d.SetAlphamaps(0,0,after);EditorUtility.SetDirty(d);ground.Flush();
    }
    static float Floor(float x,float z)=>ground.SampleHeight(new Vector3(x,0,z))+ground.transform.position.y;
    static void Dressing(Transform parent)
    {
        var chips=new StoneBed();
        var fern=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/AncientForest_LadyFern.prefab");
        var rng=new System.Random(12719);
        Func<float,float,float> range=(a,b)=>a+(float)rng.NextDouble()*(b-a);
        Vector2[] beds={new Vector2(121.7f,141.2f),new Vector2(117.5f,143),new Vector2(122.8f,147),new Vector2(135.2f,141.6f),new Vector2(138,144.7f),new Vector2(132.8f,149),new Vector2(123,157),new Vector2(136,158),new Vector2(113.5f,147),new Vector2(143,150),new Vector2(124.5f,138.9f),new Vector2(132.3f,138.5f)};
        foreach(var bed in beds){
            for(int i=0;i<8;i++){
                float x=bed.x+range(-2.1f,2.1f),z=bed.y+range(-1.4f,1.4f);
                if(Mathf.Abs(x-PathX(z))<2.1f)continue;
                bool rock=i<3;
                if(rock){chips.Add(x,z,i==0?range(.65f,1.45f):range(.22f,.72f),rng);continue;}
                var go=(GameObject)PrefabUtility.InstantiatePrefab(fern,parent);
                var t=go.transform;t.position=new Vector3(x,Floor(x,z),z);t.rotation=Quaternion.Euler(0,range(0,360),0);
                var render=go.GetComponentsInChildren<Renderer>().Where(a=>a.enabled).ToArray();
                Bounds bounds=render[0].bounds;
                foreach(var r in render)bounds.Encapsulate(r.bounds);
                float width=i==0?range(1.3f,2.1f):rock?range(.45f,1.2f):range(.5f,1.4f);
                t.localScale*=width/Mathf.Max(bounds.size.x,bounds.size.z);
                bounds=render[0].bounds;foreach(var r in render)bounds.Encapsulate(r.bounds);
                t.position+=Vector3.up*(Floor(x,z)-bounds.min.y-(rock?.36f*bounds.size.y:.025f));
                foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
            }
        }
        chips.Finish(parent);
    }
    sealed class StoneBed
    {
        readonly List<Vector3> verts=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        public void Add(float x,float z,float size,System.Random rng)
        {
            int sides=rng.Next(5,8),start=verts.Count;
            float theta=(float)rng.NextDouble()*6.28f,ratio=.42f+.34f*(float)rng.NextDouble();
            float rise=.06f+size*.13f;
            for(int ring=0;ring<2;ring++)for(int n=0;n<sides;n++){
                float a=n*6.28318f/sides,tx=Mathf.Cos(a)*size*.56f,tz=Mathf.Sin(a)*size*ratio*.56f;
                float k=ring==0?1.1f:.85f;
                float xx=x+(Mathf.Cos(theta)*tx-Mathf.Sin(theta)*tz)*k,zz=z+(Mathf.Sin(theta)*tx+Mathf.Cos(theta)*tz)*k;
                verts.Add(new Vector3(xx,Floor(xx,zz)+(ring==0?-.14f:rise*(.45f+.5f*(float)rng.NextDouble())),zz));
                uv.Add(new Vector2(xx,zz)*.92f);
            }
            for(int i=0;i<sides;i++){
                int a=start+i,b=start+(i+1)%sides;
                triangles.AddRange(new[]{a,a+sides,b,a+sides,b+sides,b});
                if(i>0&&i<sides-1)triangles.AddRange(new[]{start+sides,start+sides+i+1,start+sides+i});
            }
        }
        public void Finish(Transform parent){
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var mat=new Material(Shader.Find("Standard"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"/Worn stone trail.jpg");mat.color=new Color(.78f,.83f,.83f);mat.SetFloat("_Glossiness",.1f);
            var obj=new GameObject("Weathered stone fragments");obj.transform.SetParent(parent);
            obj.AddComponent<MeshFilter>().sharedMesh=Store(mesh,"Masonry fragments.asset");
            obj.AddComponent<MeshRenderer>().sharedMaterial=Store(mat,"Weathered stone.mat");
        }
    }
    public static void Run(){
        try{
            Directory.CreateDirectory(Output);
            if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder(Maps.TrimEnd('/'),"NorthGateUnderstory");
            var scene=EditorSceneManager.OpenScene(Maps+"NorthGateModels/NorthGate_Tripo.unity");
            ground=Terrain.activeTerrain;Paint();
            var pine=scene.GetRootGameObjects().Single(o=>o.name.Contains("tree-scots-pine") && Mathf.Abs(o.transform.position.x-119.9511f)<1 && Mathf.Abs(o.transform.position.z-146.4555f)<1);
            var old=pine.transform.position;
            pine.transform.position=new Vector3(93,Floor(93,160)+old.y-Floor(old.x,old.z),160);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pine.transform);
            Debug.Log("PINE "+old+" to "+pine.transform.position);
            Dressing(new GameObject("North bank - root beds and wall scree").transform);
            AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new IOException(ScenePath);
            EditorSceneManager.OpenScene(ScenePath);SessionState.SetBool("GroundNorthGateCheck",true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
    }
    static NorthGateGroundStudy(){EditorApplication.update+=Tick;}
    static int stage,nextFrame;
    static void Tick()
    {
        if(!SessionState.GetBool("GroundNorthGateCheck",false)||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(12,nextFrame))return;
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
                if(stage==3){Debug.Log("TRAVERSAL "+p.transform.position); if(p.transform.position.z<160 || Mathf.Abs(p.transform.position.x-128)>1.2f)throw new Exception("Gate traversal failed");SessionState.SetBool("GroundNorthGateCheck",false);EditorApplication.Exit(0);return;}
                Physics.SyncTransforms();int steps=stage==1?196:295;for(int i=0;i<steps;i++)cc.Move(new Vector3(0,-.10f,.15f));
            }
            stage++;nextFrame=Time.frameCount+12;
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool("GroundNorthGateCheck",false);EditorApplication.Exit(2);}
    }
}






