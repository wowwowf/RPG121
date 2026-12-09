using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class NorthGateVistaStudy
{
    const string Maps="Assets/_Project/Scenes/Maps/";
    const string Dir=Maps+"NorthGateVista";
    const string Source=Maps+"NorthGateUnderstory/NorthGate_RootPath.unity";
    const string ScenePath=Dir+"/NorthGate_BrokenWatch.unity";
    static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/GateVista"));
    static Terrain terrain;
    static float Floor(float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
    static T Save<T>(T item,string name) where T:Object {
        string path=Dir+"/"+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old){EditorUtility.CopySerialized(item,old);Object.DestroyImmediate(item);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(item,path);return item;
    }
    static void Wall(string side,Vector3 pos,Vector3 scale,float yaw,Transform parent){
        var go=new GameObject(side+" ruined curtain");go.transform.SetParent(parent);
        go.transform.position=pos;go.transform.localScale=scale;go.transform.rotation=Quaternion.Euler(0,yaw,0);
        var raw=AssetDatabase.LoadAssetAtPath<Mesh>(Maps+"NorthGateModels/"+side+"/mesh.asset");
        var mesh=Object.Instantiate(raw);mesh.name=side+" rear wall";var v=mesh.vertices;
        for(int i=0;i<v.Length;i++){var w=go.transform.TransformPoint(v[i]);float influence=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.17f,v[i].y));w.y+=influence*(Floor(w.x,w.z)-pos.y-.28f);v[i]=go.transform.InverseTransformPoint(w);}
        mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=Save(mesh,side+" curtain "+Mathf.RoundToInt(pos.x)+".asset");
        go.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Maps+"NorthGateModels/"+side+"/"+side+".mat");
        var collider=go.AddComponent<BoxCollider>();collider.center=raw.bounds.center;collider.size=raw.bounds.size;
    }
    static void Build(){
        var parent=new GameObject("Northern watch - broken gateway").transform;
        float baseY=Floor(128,205)-.3f;
        Wall("West",new Vector3(119.5f,Floor(119.5f,205),205),new Vector3(8,10,10),-9,parent);
        Wall("East",new Vector3(136,Floor(136,206),206),new Vector3(6,7,10),15,parent);
        var combines=new List<CombineInstance>();var rng=new System.Random(55197);
        Action<Vector3,Vector3> block=(position,size)=>{
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position=position;cube.transform.localScale=size;cube.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*4-2,0);
            combines.Add(new CombineInstance{mesh=cube.GetComponent<MeshFilter>().sharedMesh,transform=cube.transform.localToWorldMatrix});
            Object.DestroyImmediate(cube);
        };
        for(int row=0;row<23;row++){
            float y=baseY+row*.52f;
            for(int side=0;side<2;side++){
                int top=side==0?23:15;if(row>=top)continue;
                float cx=side==0?123.8f:132.4f;
                for(int col=0;col<3;col++){
                    if(row>top-3 && rng.NextDouble()<.35)continue;
                    float x=cx+(col-1)*.76f+(row%2==0?.14f:-.14f);
                    block(new Vector3(x,y+.25f,205),new Vector3(.73f,.49f,1.7f+(float)rng.NextDouble()*.2f));
                }
            }
        }
        // The broken lintel leaves a readable gap between the two piers.
        for(int i=0;i<4;i++)block(new Vector3(124.8f+i*.7f,baseY+7.3f-i*.13f,205),new Vector3(.85f,.65f,1.85f));
        for(int i=0;i<3;i++)block(new Vector3(131.5f-i*.64f,baseY+6.8f-i*.2f,205),new Vector3(.78f,.58f,1.75f));
        var mesh=new Mesh{name="Broken watch masonry"};mesh.CombineMeshes(combines.ToArray(),true,true);mesh.RecalculateBounds();
        var vertices=mesh.vertices;var uvs=mesh.uv;var normals=mesh.normals;
        for(int i=0;i<vertices.Length;i++){
            var v=vertices[i];
            float n=Mathf.PerlinNoise(v.x*1.91f,v.y*2.73f+v.z*.81f)-.5f;
            vertices[i]+=new Vector3(n*.11f,Mathf.Sin(v.x*13+v.y*8)*.035f,n*.08f);
            var normal=normals[i];
            uvs[i]=(Mathf.Abs(normal.x)>.5f?new Vector2(v.z,v.y):Mathf.Abs(normal.y)>.5f?new Vector2(v.x,v.z):new Vector2(v.x,v.y))*.65f;
        }
        mesh.vertices=vertices;mesh.uv=uvs;mesh.RecalculateNormals();
        var masonry=new GameObject("Watch gate masonry");masonry.transform.SetParent(parent);
        masonry.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"Watch masonry.asset");
        var mat=new Material(Shader.Find("Standard"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Maps+"NorthGateUnderstory/Worn stone trail.jpg");
        mat.color=new Color(.55f,.59f,.59f);mat.SetFloat("_Glossiness",.08f);
        masonry.AddComponent<MeshRenderer>().sharedMaterial=Save(mat,"Watch stone.mat");
        masonry.AddComponent<MeshCollider>().sharedMesh=masonry.GetComponent<MeshFilter>().sharedMesh;
        // Broken parapet pieces settle below the approach to keep the opening clear.
        Wall("East",new Vector3(121,Floor(121,201),201),new Vector3(6,5,6),-28,parent);
        var light=new GameObject("Watch moon fill");light.transform.SetParent(parent);
        light.transform.position=new Vector3(123,baseY+17,197);
        light.transform.LookAt(new Vector3(127,baseY+4,205));
        var spot=light.AddComponent<Light>();spot.type=LightType.Spot;spot.color=new Color(.57f,.7f,.8f);spot.intensity=1.4f;spot.range=40;spot.spotAngle=48;spot.shadows=LightShadows.None;
    }
    public static void Run(){
        try{
            Directory.CreateDirectory(Output);
            if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder(Maps.TrimEnd('/'),"NorthGateVista");
            var scene=EditorSceneManager.OpenScene(Source);terrain=Terrain.activeTerrain;
            var trees=Object.FindObjectsByType<Transform>().Where(t=>t.name=="AncientForest_ScotsPine" && t.position.z>190 && t.position.z<201 && Mathf.Abs(t.position.x-128)<9).ToArray();
            foreach(var tr in trees){
                var old=tr.position;float x=old.x<128?107:149;float z=old.z+5;
                tr.position=new Vector3(x,Floor(x,z)+old.y-Floor(old.x,old.z),z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
                Debug.Log("MOVED TREE "+old+" -> "+tr.position);
            }
            Build();AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new IOException(ScenePath);
            EditorSceneManager.OpenScene(ScenePath);SessionState.SetBool("VistaCheck",true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
    }
    static NorthGateVistaStudy(){EditorApplication.update+=Tick;}
    static int stage,nextFrame;
    static void Tick()
    {
        if(!SessionState.GetBool("VistaCheck",false)||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(12,nextFrame))return;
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
                if(stage==5){Debug.Log("TRAVERSAL "+p.transform.position); if(p.transform.position.z<218 || Mathf.Abs(p.transform.position.x-128)>1.2f)throw new Exception("Gate traversal failed");SessionState.SetBool("VistaCheck",false);EditorApplication.Exit(0);return;}
                Physics.SyncTransforms();int steps=stage==1?196:stage==2?295:stage==3?195:130;for(int i=0;i<steps;i++)cc.Move(new Vector3(0,-.10f,.15f));
            }
            stage++;nextFrame=Time.frameCount+12;
        }catch(Exception e){Debug.LogException(e);SessionState.SetBool("VistaCheck",false);EditorApplication.Exit(2);}
    }
}






