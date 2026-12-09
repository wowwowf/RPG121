using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BridgeFirstPass
{
    const string Source = "Assets/_Project/Scenes/Maps/AncientForest/AncientForest.unity";
    const string Dir = "Assets/_Project/Scenes/Maps/AncientForest_NorthGate";
    const string SceneFile = Dir + "/AncientForest_BridgeStudy.unity";
    static Terrain terrain;
    static Transform root;
    static Material bark, stone;
    static int meshCount;
    static readonly System.Random rng = new System.Random(241);
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/BridgeFirstPass"));
    static BridgeFirstPass() { EditorApplication.update += Tick; }
    static float Ground(float x,float z) => terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
    static float Bell(float n) => Mathf.Exp(-n*n);
    static float Rise(float x,float z)
    {
        float axis = 125 + 2*Mathf.Sin((z-145)/12);
        float d = x-axis;
        float channel = Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,12,Mathf.Abs(d)));
        float banks = 8*Bell((d+17)/10)*Bell((z-157)/19) + 12*Bell((d-20)/12)*Bell((z-164)/24);
        float far = 16*Bell((d+28)/19)*Bell((z-205)/17) + 19*Bell((d-32)/22)*Bell((z-225)/23);
        float horizon = 15*Bell((x-116)/22)*Bell((z-242)/12) + 8*Bell((x-147)/17)*Bell((z-232)/11); return horizon + channel*(banks+far)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(138,149,z));
    }
    static Material MakeMaterial(string name, Color color)
    {
        var m = new Material(Shader.Find("Standard")) {name=name,color=color};
        m.SetFloat("_Glossiness",0.19f);
        AssetDatabase.CreateAsset(m,Dir+"/"+name+".mat");
        return m;
    }
    static Vector4 P(float x,float y,float z,float r) => new Vector4(x,y,z,r);
    // A tapering, fluted loft from root flare to branch tip, in landmark coordinates.
    static void Limb(string name, params Vector4[] rings)
    {
        const int sides=14;
        var verts=new List<Vector3>(); var tris=new List<int>();
        for(int i=0;i<rings.Length;i++)
        {
            Vector3 axis=((Vector3)rings[Mathf.Min(i+1,rings.Length-1)]-(Vector3)rings[Mathf.Max(i-1,0)]).normalized;
            var right=Vector3.Cross(axis,Vector3.forward).normalized;
            var front=Vector3.Cross(right,axis);
            for(int j=0;j<sides;j++)
            {
                float a=j*2*Mathf.PI/sides;
                float r=rings[i].w*(1+.11f*Mathf.Sin(5*a+.22f*i)+.06f*Mathf.Sin(3*a-i*.17f));
                verts.Add((Vector3)rings[i]+r*(right*Mathf.Cos(a)+front*Mathf.Sin(a)*.85f));
                if(i==0) continue;
                int l=(i-1)*sides+j, n=(i-1)*sides+(j+1)%sides;
                tris.AddRange(new[]{l,l+sides,n,n,l+sides,n+sides});
            }
        }
        for(int j=1;j<sides-1;j++){int top=verts.Count-sides; tris.AddRange(new[]{0,j,j+1,top,top+j+1,top+j});}
        var mesh=new Mesh{name=name}; mesh.SetVertices(verts); mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(meshCount++==0) AssetDatabase.CreateAsset(mesh,Dir+"/TreeForms.asset"); else AssetDatabase.AddObjectToAsset(mesh,Dir+"/TreeForms.asset");
        var obj=new GameObject(name);obj.transform.SetParent(root,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=bark;
        obj.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    static void Build()
    {
        var scene=EditorSceneManager.OpenScene(Source);
        AssetDatabase.CreateFolder("Assets/_Project/Scenes/Maps","AncientForest_NorthGate");
        terrain=Terrain.activeTerrain;
        var data=UnityEngine.Object.Instantiate(terrain.terrainData);
        AssetDatabase.CreateAsset(data,Dir+"/Banks.asset");
        int res=data.heightmapResolution;
        var h=data.GetHeights(0,0,res,res);
        for(int z=0;z<res;z++) for(int x=0;x<res;x++)
            h[z,x]=Mathf.Clamp01(h[z,x]+Rise(x*data.size.x/(res-1),z*data.size.z/(res-1))/data.size.y);
        data.SetHeights(0,0,h);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
        foreach(var tree in UnityEngine.Object.FindObjectsByType<Transform>()){
            if(!PrefabUtility.IsAnyPrefabInstanceRoot(tree.gameObject) || PrefabUtility.GetOutermostPrefabInstanceRoot(tree.gameObject)!=tree.gameObject) continue;
            var p=tree.position;
            if(p.z>139 && p.z<184 && Mathf.Abs(p.x-125)<12 && tree.parent!=null && tree.parent.name.Contains("Trees")) tree.gameObject.SetActive(false);
            else if(p.z>138 && Rise(p.x,p.z)>.04f) tree.position+=Vector3.up*Rise(p.x,p.z);
        }
        root=new GameObject("North Gate - Alder and old sluice").transform;
        root.position=new Vector3(125,Ground(125,150),150);
        bark=MakeMaterial("Alder - weathered heartwood",new Color(.39f,.32f,.24f));
        stone=MakeMaterial("Sluice - blue slate",new Color(.32f,.36f,.37f));
        Limb("Hollow bole west",P(-7,-2,1,3.3f),P(-6,3,0,2.7f),P(-5,7,0,2),P(-2,11,1,2.3f),P(1,14,2,2.4f),P(3,19,3,1.5f),P(5,23,4,.7f),P(7,26,4,.08f));
        Limb("Hollow bole east",P(8,-2,1,3.6f),P(7,3,1,2.7f),P(6,7,1.4f,2),P(4,10,1,2.4f),P(1,14,2,2.5f),P(-3,18,3,1.4f),P(-7,21,5,.65f),P(-11,22,6,.09f));
        for(int s=-1;s<=1;s+=2){
            Limb("Crown sweep "+s,P(s*5,8,1,1.6f),P(s*8,12,0,1.45f),P(s*13,15,-2,.84f),P(s*18,16,-3,.42f),P(s*20,18,-4,.09f));
            Limb("Crown fork "+s,P(s*11,14,-1,.8f),P(s*12,18,-.5f,.6f),P(s*15,21,1,.08f));
            for(int i=0;i<5;i++){
                float dx=s*(9+i*1.9f), dz=-7+i*3.4f;
                float tip=Ground(125+dx,150+dz)-root.position.y;
                Limb("Buttress "+s+" "+i,P(s*6,4+i*.23f,1,1.1f),P(s*7.5f,1.4f,dz*.28f,1.05f),P(dx*.87f,tip+.55f,dz*.72f,.65f),P(dx,tip-.25f,dz,.13f));
            }
            for(int row=0;row<4;row++) for(int i=0;i<5-row;i++){
                float x=s*(4.8f+i*2.15f+row*.20f),z=-1.8f+i*.35f; float foundation=Ground(125+s*(4.8f+i*2.15f),150+z)-root.position.y;
                var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.name="Weathered sluice course "+row;b.transform.SetParent(root,false);
                b.transform.localScale=new Vector3(2.26f,row==0?3.1f:1.06f,2.4f);
                b.transform.localPosition=new Vector3(x,foundation+.43f+row*1.02f-(row==0?1.02f:0f),z);
                b.transform.localRotation=Quaternion.Euler(0,s*(7+i*2),(float)rng.NextDouble()*4-2);
                b.GetComponent<Renderer>().sharedMaterial=stone;
            }
        }
                var oak=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/AncientForest_Oak.prefab");
        foreach(var tip in new[]{new Vector3(-15,14,-2),new Vector3(13,14,-2),new Vector3(-6,18,4),new Vector3(4,21,4),new Vector3(-11,16,2)}){
            var crown=(GameObject)PrefabUtility.InstantiatePrefab(oak,root);
            crown.transform.localPosition=tip;
            crown.transform.localRotation=Quaternion.Euler(0,(float)rng.NextDouble()*350,tip.x<0?18:-22);
            crown.transform.localScale*=1.22f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(crown.transform);
        }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.46f,.54f,.63f);
        RenderSettings.ambientEquatorColor=new Color(.29f,.35f,.38f);
        RenderSettings.ambientGroundColor=new Color(.20f,.21f,.19f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.48f,.58f,.65f);RenderSettings.fogDensity=.008f;
        var sun=GameObject.Find("Directional Light").GetComponent<Light>();
        sun.shadowStrength=.70f;
        // Stage the review start on the approach. Normal game and camera controllers stay active.
        var player=GameObject.Find("TestPlayer");player.transform.position=new Vector3(128,Ground(128,96)+1.1f,96);
        var spawn=GameObject.Find("PlayerSpawn");if(spawn)spawn.transform.position=player.transform.position;
        Camera.main.transform.rotation=Quaternion.identity;
        EditorSceneManager.SaveScene(scene,SceneFile,true);AssetDatabase.SaveAssets();
    }
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        if(!File.Exists(SceneFile) && !Baseline) Build();
        EditorSceneManager.OpenScene(Baseline?Source:SceneFile);
        SessionState.SetBool("BridgeCapture",true);
        EditorApplication.EnterPlaymode();
    }
    static bool Baseline => Array.IndexOf(Environment.GetCommandLineArgs(),"-baseline")>=0; static int frames; static bool staged;
    static void Tick()
    {
        if(!SessionState.GetBool("BridgeCapture",false)||!EditorApplication.isPlaying||Time.frameCount<7||++frames<5)return;
        try{
            var camera=Camera.main;
            var player=GameObject.Find("TestPlayer");
            var cc=player.GetComponent<CharacterController>();
            if(!staged){
                cc.enabled=false;
                player.transform.position=new Vector3(128,Terrain.activeTerrain.SampleHeight(new Vector3(128,0,98))+1.01f,98);
                cc.enabled=true;
                staged=true; frames=-12; return;
            }
            SessionState.SetBool("BridgeCapture",false);
            var pos=player.transform.position;
            camera.transform.SetPositionAndRotation(pos+new Vector3(1.0f,1.6f,-4.8f),Quaternion.Euler(-2,-2,0));
            Capture(camera,Baseline?"01-Before.png":"02-After.png");
            if(!Baseline){
                // Check the playable centre line all the way through the arch with the real capsule.
                Physics.SyncTransforms();
                for(int i=0;i<400;i++){ cc.Move(new Vector3(0,-.10f,.15f)); if(i==195){ var mid=player.transform.position; Debug.Log("Bridge deck test "+mid); camera.transform.SetPositionAndRotation(mid+new Vector3(1,1.55f,-4.7f),Quaternion.Euler(-5,-4,0)); Capture(camera,"03-FromBridge.png"); }}
                Debug.Log("Bridge traversal ended at "+player.transform.position);
                if(player.transform.position.z<155) throw new Exception("Bridge traversal stopped short");
                

            }
            EditorApplication.Exit(0);
        }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
    }
    static float GroundAt(float x,float z) => Terrain.activeTerrain.SampleHeight(new Vector3(x,0,z)); static void Capture(Camera cam,string file)
    {
        var rt=new RenderTexture(1440,810,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1440,810,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1440,810),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Output,file),tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;rt.Release();
    }
}



