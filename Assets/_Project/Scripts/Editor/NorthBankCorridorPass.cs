using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class NorthBankCorridorPass
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Map = "Assets/_Project/Scenes/Maps/NorthGateSanctum/";
    static string Out => Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "outputs/NorthBankCorridor"));
    static GameObject[] All;
    static Terrain Terrain;
    static void Open()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        All = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToArray();
        Terrain = Terrain.activeTerrain;
        Directory.CreateDirectory(Out);
    }
    static string PathName(Transform t) => t.parent ? PathName(t.parent) + "/" + t.name : t.name;
    static float Ground(float x,float z) => Terrain.SampleHeight(new Vector3(x,0,z))+Terrain.transform.position.y;
    static void Snap(string name, Vector3 at, Vector3 target)
    {
        var cam = Camera.main;
        cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(target-at));
        var rt = RenderTexture.GetTemporary(1280,720,24);
        var prev = RenderTexture.active;
        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(Out,name+".png"),tex.EncodeToPNG());
        cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
    public static void Audit()
    {
        Open();
        foreach(var r in All.Select(x=>x.GetComponent<Renderer>()).Where(r=>r && r.enabled && r.gameObject.activeInHierarchy))
        {
            var b=r.bounds;
            if(b.max.x>122 && b.min.x<134 && b.max.z>142 && b.min.z<158 && b.max.y>18 && b.min.y<25)
                Debug.Log($"CORRIDOR {PathName(r.transform)} bounds={b.center:F1} size={b.size:F1} mat={r.sharedMaterial?.name}");
        }
        var player=All.FirstOrDefault(x=>x.name=="TestPlayer");
        Debug.Log($"CORRIDOR player={player.transform.position} terrain size={Terrain.terrainData.size} resolution={Terrain.terrainData.heightmapResolution}");
        for(int z=96;z<=208;z+=8) Debug.Log($"CORRIDOR ground z={z} x120={Ground(120,z):F1} x128={Ground(128,z):F1} x136={Ground(136,z):F1}");
        Snap("before-gate-south",new Vector3(128,Ground(128,148)+1.6f,148),new Vector3(128,19,130));
        Snap("before-gate-north",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        Snap("before-hut-rear",new Vector3(124,Ground(124,194)+1.6f,194),new Vector3(128,21,208));
        foreach(var n in new[]{"Weathered stone fragments","Root apron beneath the alder","Light through fork","Broken edge of canopy","Worn route through the ruin","Rainwashed moss and leaf litter","CreekWater_Full","Alder"})
        {
            var target = All.FirstOrDefault(x=>x.name==n && x.activeInHierarchy);
            if(!target) continue;
            var renderers=target.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
            foreach(var r in renderers) r.enabled=false;
            Snap("without-"+n,new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
            foreach(var r in renderers) r.enabled=true;
        }
        EditorApplication.Exit(0);
    }
    static readonly Vector2[] West = { new Vector2(116,81), new Vector2(120,103), new Vector2(124,112), new Vector2(124,136), new Vector2(119,144), new Vector2(119,172), new Vector2(116,185), new Vector2(116,202), new Vector2(121,211) };
    static readonly Vector2[] East = { new Vector2(141,81), new Vector2(136,103), new Vector2(132,112), new Vector2(132,136), new Vector2(137,144), new Vector2(137,172), new Vector2(137,185), new Vector2(136,202), new Vector2(133,211) };
    static float Edge(Vector2[] list,float z)
    {
        for(int i=1;i<list.Length;i++) if(z<=list[i].y) return Mathf.Lerp(list[i-1].x,list[i].x,Mathf.InverseLerp(list[i-1].y,list[i].y,z));
        return list[list.Length-1].x;
    }
    static void Wall(Transform root,Vector2 a,Vector2 b,int layer)
    {
        var from=new Vector3(a.x,0,a.y);var to=new Vector3(b.x,0,b.y);
        var go=new GameObject("Route boundary");go.layer=layer;go.transform.SetParent(root);
        go.transform.position=(from+to)*.5f+Vector3.up*25f;
        go.transform.rotation=Quaternion.LookRotation(to-from);
        var box=go.AddComponent<BoxCollider>();box.size=new Vector3(.55f,50f,Vector3.Distance(from,to)+.8f);
    }
    static void Hide(GameObject go)
    {
        if(!go || !go.activeInHierarchy) return;
        go.SetActive(false);Debug.Log("CORRIDOR HIDE "+PathName(go.transform));
    }
    public static void Apply()
    {
        Open();
        var scene=EditorSceneManager.GetActiveScene();
        var apron=All.FirstOrDefault(x=>x.name=="Root apron beneath the alder");
        Hide(apron);
        foreach(var o in All.Where(x=>x.name=="Rock returns beneath eroded ledges" || x.name=="coastal_cliff_02_0")) Hide(o);
        var alder=All.FirstOrDefault(x=>x.name=="Alder" && x.transform.parent && x.transform.parent.name=="North Gate - Tripo landmarks");
        var source=AssetDatabase.LoadAssetAtPath<Material>(Map+"Chapter1/Alder weathered bark.mat");
        var materialPath=Map+"Chapter1/Close range alder.mat";
        var bark=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!bark)
        {
            bark=new Material(Shader.Find("Chapter1/Close range bark"));
            AssetDatabase.CreateAsset(bark,materialPath);
        }
        bark.SetTexture("_MainTex",source.GetTexture("_MainTex"));
        bark.SetTexture("_Detail",source.GetTexture("_Detail"));
        bark.SetTexture("_DetailN",source.GetTexture("_DetailN"));
        bark.SetColor("_Color",new Color(.88f,.87f,.81f));bark.SetFloat("_WorldScale",1.35f);
        EditorUtility.SetDirty(bark);
        foreach(var r in alder.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial=bark;

        // Clear the hut's rear pocket and keep its vegetation at the edges.
        foreach(var o in All)
        {
            if(!o.activeInHierarchy) continue;
            var p=o.transform.position;
            if(p.z<190 || p.z>207 || p.x<119 || p.x>134) continue;
            string n=o.name;
            if(n.StartsWith("AncientForest_Oak") || n.StartsWith("AncientForest_ScotsPine") ||
               n.StartsWith("AncientForest_LadyFern") || n=="Fern bed" || n.StartsWith("rock_moss_set_01 placement") ||
               n.StartsWith("dead_tree_trunk_02") || n.StartsWith("tree_stump_02") ||
               n=="grass_medium_02_0" || n=="flower_heliophila_1" || n=="flower_heliophila_2")
                Hide(o);
        }

        // Sculpt low banks outside the walkable corridor. Site-specific terrain copy preserves existing scenes.
        var original=Terrain.terrainData;
        var terrainPath=Map+"Chapter1/Corridor terrain.asset";
        var data=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if(!data)
        {
            data=UnityEngine.Object.Instantiate(original);
            AssetDatabase.CreateAsset(data,terrainPath);
        }
        Terrain.terrainData=data;Terrain.GetComponent<TerrainCollider>().terrainData=data;
        int res=data.heightmapResolution;
        var heights=data.GetHeights(0,0,res,res);
        var origin=Terrain.transform.position;
        for(int y=0;y<res;y++)
        for(int x=0;x<res;x++)
        {
            float wx=origin.x+x/(float)(res-1)*data.size.x;
            float wz=origin.z+y/(float)(res-1)*data.size.z;
            float along=Mathf.SmoothStep(0,1,Mathf.InverseLerp(138,150,wz))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(207,222,wz)));
            float outside=Mathf.Max(Edge(West,wz)-wx,wx-Edge(East,wz));
            float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,5,outside))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,20,outside)));
            float noise=Mathf.PerlinNoise(wx*.13f,wz*.16f);
            heights[y,x]=Mathf.Clamp01(heights[y,x]+along*ridge*(3f+noise*2f)/data.size.y);
        }
        data.SetHeights(0,0,heights);EditorUtility.SetDirty(data);

        // A dedicated collision layer keeps the invisible limits out of the camera's collision checks.
        var tagManager=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers=tagManager.FindProperty("layers");
        int layer=LayerMask.NameToLayer("RouteBoundary");
        if(layer<0)
        {
            for(int i=8;i<32;i++) if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
            {layers.GetArrayElementAtIndex(i).stringValue="RouteBoundary";layer=i;break;}
            tagManager.ApplyModifiedProperties();
        }
        if(layer<0) throw new Exception("No free collision layer");
        var root=All.FirstOrDefault(x=>x.name=="Main route boundaries");
        if(root) root.SetActive(false);
        root=new GameObject("Main route boundaries");
        for(int i=1;i<West.Length;i++) {Wall(root.transform,West[i-1],West[i],layer);Wall(root.transform,East[i-1],East[i],layer);}
        Wall(root.transform,West[0],East[0],layer);
        Wall(root.transform,West[West.Length-1],East[East.Length-1],layer);
        Physics.SyncTransforms();

        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Snap("after-gate-north",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        Snap("after-gate-south",new Vector3(128,Ground(128,148)+1.6f,148),new Vector3(128,19,130));
        Snap("after-hut-rear",new Vector3(124,Ground(124,194)+1.6f,194),new Vector3(128,21,208));
        Debug.Log("CORRIDOR SAVED walls="+root.transform.childCount+" layer="+layer);
        EditorApplication.Exit(0);
    }
    public static void RearAudit()
    {
        Open();
        foreach(var r in All.Select(x=>x.GetComponent<Renderer>()).Where(r=>r && r.enabled && r.gameObject.activeInHierarchy))
        {
            var b=r.bounds;
            if(b.max.x>118 && b.min.x<135 && b.max.z>189 && b.min.z<208 &&
                b.max.y>19 && b.min.y<24 && (b.size.x>1 || b.size.z>1))
                Debug.Log($"REAR {PathName(r.transform)} bounds={b.center:F1} size={b.size:F1} mat={r.sharedMaterial?.name}");
        }
        EditorApplication.Exit(0);
    }
    public static void RefineRear()
    {
        Open();
        var scene=EditorSceneManager.GetActiveScene();
        foreach(var r in All.Select(o=>o.GetComponent<Renderer>()).Where(r=>r && r.enabled && r.gameObject.activeInHierarchy))
        {
            var p=r.bounds.center;
            if(p.z<190 || p.z>206 || p.x<120 || p.x>134.5f) continue;
            string n=r.name;
            bool central=p.x>122 && p.x<131;
            if(n=="Exposed rock at stream bank" && central && p.z<202)
            { Hide(r.gameObject); continue; }
            if(n.StartsWith("rock_moss_set_01") && central && p.z<203 && r.bounds.size.x>2)
            { Hide(r.gameObject); continue; }
            if(n.StartsWith("fern_02") && central)
            { Hide(r.gameObject); continue; }
            if(n.StartsWith("moss_01") && central && r.bounds.size.y>.65f) Hide(r.gameObject);
        }
        // Keep a few trees at the very rear, but clear the low central branch canopy.
        foreach(var o in All)
        {
            if(!o.activeInHierarchy || !(o.name.StartsWith("AncientForest_Oak") || o.name.StartsWith("AncientForest_ScotsPine"))) continue;
            var p=o.transform.position;
            if(p.z>194 && p.z<208 && p.x>122 && p.x<132) Hide(o);
        }
        var light = new GameObject("Quiet light beyond the stone hut").AddComponent<Light>();
        light.type=LightType.Spot; light.color=new Color(.64f,.76f,.89f);light.intensity=1.4f;light.range=18f;
        light.spotAngle=69f;light.innerSpotAngle=35f;light.shadows=LightShadows.Soft;
        light.transform.position=new Vector3(117,29,193);
        light.transform.LookAt(new Vector3(126,20.5f,198));
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Snap("refined-hut-rear",new Vector3(124,Ground(124,194)+1.6f,194),new Vector3(128,21,208));
        Snap("refined-rear-looking-hut",new Vector3(128,Ground(128,200)+1.6f,200),new Vector3(124.8f,22,186.9f));
        Snap("route-west-view",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(110,23,163));
        Snap("route-east-view",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(145,24,163));
        int layer=LayerMask.NameToLayer("RouteBoundary");
        int mask=1<<layer;
        foreach(float z in new[]{95,120,150,165,193,205})
        {
            var eye=new Vector3(128,Ground(128,z)+1.0f,z);
            foreach(var dir in new[]{Vector3.left,Vector3.right})
            {
                bool hit=Physics.CapsuleCast(eye+Vector3.up*.55f,eye-Vector3.up*.55f,.28f,dir,out var h,30f,mask,QueryTriggerInteraction.Ignore);
                Debug.Log($"BOUNDARY z={z} direction={dir} hit={hit} distance={(hit?h.distance:-1):F2}");
            }
        }
        Debug.Log("BOUNDARY collision matrix player default="+!Physics.GetIgnoreLayerCollision(0,layer));
        EditorApplication.Exit(0);
    }
    public static void ScreenEdges()
    {
        Open();
        var scene=EditorSceneManager.GetActiveScene();
        var root=new GameObject("North route natural screening");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Map+"rock_moss_set_01.mat");
        var random=new System.Random(1128);
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<7;i++)
            {
                float z=151+i*8.2f+(float)random.NextDouble()*2;
                float edge=Edge(side<0?West:East,z);
                float x=edge+side*(3.6f+(float)random.NextDouble()*2.8f);
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(Map+"Scans/rock_moss_set_01_"+(i%6)+".fbx");
                var anchor=new GameObject("Mossy boundary outcrop").transform;anchor.SetParent(root.transform);
                var rock=(GameObject)PrefabUtility.InstantiatePrefab(model,anchor);
                var renderer=rock.GetComponentInChildren<MeshRenderer>();
                var b=renderer.bounds;
                var bottom=b.center-Vector3.up*b.extents.y;
                rock.transform.position-=bottom;
                float width=5f+(float)random.NextDouble()*2.2f;
                float tall=2.5f+(float)random.NextDouble()*2.8f;
                anchor.localScale=new Vector3(width/b.size.x,tall/b.size.y,6f/b.size.z);
                anchor.SetPositionAndRotation(new Vector3(x,Ground(x,z)-.8f,z),Quaternion.Euler(0,(float)random.NextDouble()*360,0));
                renderer.sharedMaterial=material;
            }
        }
        // Blend the outer bank into moss and stone, avoiding an exposed strip of plain terrain.
        var data=Terrain.terrainData;
        int aw=data.alphamapWidth,ah=data.alphamapHeight;
        var a=data.GetAlphamaps(0,0,aw,ah);
        var origin=Terrain.transform.position;
        if(data.alphamapLayers>=6)
        {
            for(int y=0;y<ah;y++)
            for(int x=0;x<aw;x++)
            {
                float wx=origin.x+x/(float)(aw-1)*data.size.x;
                float wz=origin.z+y/(float)(ah-1)*data.size.z;
                float d=Mathf.Max(Edge(West,wz)-wx,wx-Edge(East,wz));
                float along=Mathf.SmoothStep(0,1,Mathf.InverseLerp(138,153,wz))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(207,226,wz)));
                float band=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2,4,d))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,29,d)));
                float t=along*band*.88f;
                if(t<.001f)continue;
                float noise=Mathf.PerlinNoise(wx*.29f,wz*.28f);
                for(int k=0;k<data.alphamapLayers;k++)a[y,x,k]*=1-t;
                a[y,x,2]+=t*(.38f+noise*.35f);
                a[y,x,5]+=t*(.62f-noise*.35f);
            }
            data.SetAlphamaps(0,0,a);EditorUtility.SetDirty(data);
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Snap("screen-west",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(110,23,163));
        Snap("screen-east",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(145,24,163));
        Snap("screen-main",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(128,22,185));
        EditorApplication.Exit(0);
    }
    static NorthBankCorridorPass() { EditorApplication.update += VerifyTick; }
    public static void VerifyPlay()
    {
        Open();SessionState.SetBool("NorthBankCorridorVerify",true);
        EditorApplication.EnterPlaymode();
    }
    static void VerifyTick()
    {
        if(!SessionState.GetBool("NorthBankCorridorVerify",false) || !EditorApplication.isPlaying || Time.frameCount<10) return;
        SessionState.SetBool("NorthBankCorridorVerify",false);
        try
        {
            var player=GameObject.Find("TestPlayer");var cc=player.GetComponent<CharacterController>();
            var move=player.GetComponent<RPG.Core.PlayerMove>();if(move) move.enabled=false;
            Terrain=Terrain.activeTerrain;Directory.CreateDirectory(Out);
            foreach(float x in new[]{126.4f,127.6f,128.6f})
            {
                cc.enabled=false;player.transform.position=new Vector3(x,Ground(x,139)+1.05f,139);cc.enabled=true;
                Physics.SyncTransforms();
                for(int i=0;i<240;i++) cc.Move(new Vector3(0,-.10f,.12f));
                Debug.Log($"CORRIDOR PLAY lane={x} final={player.transform.position:F2}");
            }
            cc.enabled=false;player.transform.position=new Vector3(128,Ground(128,149)+1.05f,149);cc.enabled=true;
            var at=player.transform.position;
            Snap("play-under-alder",at+new Vector3(0,1.6f,-3.5f),at+new Vector3(0,1.2f,6));
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
    }
    public static void FinishBark()
    {
        Open();
        var source=AssetDatabase.LoadAssetAtPath<Material>(Map+"Chapter1/Alder weathered bark.mat");
        var bark=AssetDatabase.LoadAssetAtPath<Material>(Map+"Chapter1/Close range alder.mat");
        bark.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));
        bark.SetColor("_Color",new Color(.94f,.88f,.77f));
        EditorUtility.SetDirty(bark);AssetDatabase.SaveAssets();
        Snap("final-gate-north",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        EditorApplication.Exit(0);
    }
    public static void SlopeAudit()
    {
        Open();
        foreach(var o in All.Where(o=>o.name=="Mossy boundary outcrop" && o.activeInHierarchy))
        {
            var r=o.GetComponentInChildren<Renderer>();var p=o.transform.position;
            Debug.Log($"SLOPE ROCK {p:F2} bounds={r.bounds.center:F2} size={r.bounds.size:F2} ground={Ground(p.x,p.z):F2}");
        }
        foreach(int z in new[]{146,154,162,170,178,186,194,202})
        {
            float eye=Ground(128,z)+1.7f;
            Snap("slope-W-"+z,new Vector3(128,eye,z),new Vector3(112,eye+3,z));
            Snap("slope-E-"+z,new Vector3(128,eye,z),new Vector3(144,eye+3,z));
        }
        EditorApplication.Exit(0);
    }
    static TerrainLayer UnifiedLayer(string name,Texture2D albedo,Texture2D normal,float size,float normalStrength,float smoothness)
    {
        var path=Map+"Chapter1/"+name+".terrainlayer";
        var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if(!layer)
        {
            layer=new TerrainLayer();
            AssetDatabase.CreateAsset(layer,path);
        }
        layer.diffuseTexture=albedo;layer.normalMapTexture=normal;
        layer.tileSize=Vector2.one*size;layer.normalScale=normalStrength;
        layer.smoothness=smoothness;layer.metallic=0;
        EditorUtility.SetDirty(layer);return layer;
    }
    public static void UnifySlope()
    {
        Open();var scene=EditorSceneManager.GetActiveScene();
        // The distinctive outcrop framed between the west cliffs in the reference.
        var rock=All.Where(o=>o.name=="Mossy boundary outcrop" && o.activeInHierarchy)
            .OrderBy(o=>Vector3.Distance(o.transform.position,new Vector3(114.27f,24.55f,176.58f))).FirstOrDefault();
        if(rock && Vector3.Distance(rock.transform.position,new Vector3(114.27f,24.55f,176.58f))<1f) Hide(rock);
        else Debug.LogWarning("SLOPE target rock not found");

        // Both of these older overlays were built against a previous height field.
        // The bank was sculpted after they were generated, so their rim cuts through it.
        foreach(var o in All.Where(o=>o.name=="Rainwashed moss and leaf litter" || o.name=="Worn route through the ruin"))
        {
            foreach(var r in o.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            Debug.Log($"SLOPE overlay hidden {PathName(o.transform)} colliders={o.GetComponentsInChildren<Collider>(true).Length}");
        }

        var current=Terrain.terrainData;
        var terrainPath=Map+"Chapter1/Unified north terrain.asset";
        var data=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if(!data)
        {
            data=UnityEngine.Object.Instantiate(current);
            AssetDatabase.CreateAsset(data,terrainPath);
        }
        var floor=AssetDatabase.LoadAssetAtPath<Material>(Map+"Damp forest floor.mat");
        var layers=data.terrainLayers.ToList();
        int oldCount=layers.Count;
        var soil=UnifiedLayer("North wet soil",floor.GetTexture("_Soil") as Texture2D,floor.GetTexture("_SoilN") as Texture2D,2.15f,.82f,.17f);
        var moss=UnifiedLayer("North forest moss",floor.GetTexture("_Moss") as Texture2D,layers[2].normalMapTexture,2.7f,.7f,.14f);
        var stone=UnifiedLayer("North exposed stone",floor.GetTexture("_Stone") as Texture2D,floor.GetTexture("_StoneN") as Texture2D,3.1f,.88f,.20f);
        foreach(var l in new[]{soil,moss,stone}) if(!layers.Contains(l))layers.Add(l);
        int soilIndex=layers.IndexOf(soil),mossIndex=layers.IndexOf(moss),stoneIndex=layers.IndexOf(stone);
        int aw=data.alphamapWidth,ah=data.alphamapHeight;
        var old=data.GetAlphamaps(0,0,aw,ah);
        data.terrainLayers=layers.ToArray();
        var a=new float[ah,aw,layers.Count];var origin=Terrain.transform.position;
        for(int y=0;y<ah;y++)
        for(int x=0;x<aw;x++)
        {
            float u=x/(float)(aw-1),v=y/(float)(ah-1);
            float wx=origin.x+u*data.size.x,wz=origin.z+v*data.size.z;
            float north=Mathf.SmoothStep(0,1,Mathf.InverseLerp(133,147,wz));
            float lateral=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(38,56,Mathf.Abs(wx-128)));
            float t=north*lateral;
            float slope=data.GetSteepness(u,v);
            float n=Mathf.PerlinNoise(wx*.22f,wz*.19f);
            float n2=Mathf.PerlinNoise(wx*.61f+31,wz*.54f+17);
            float away=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,5.2f,Mathf.Abs(wx-128+Mathf.Sin(wz*.13f))));
            float st=Mathf.Clamp01(.12f+.47f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(17,50,slope))+.19f*n2);
            float mo=(1-st)*(.12f+.46f*n*away);
            float dirt=1-st-mo;
            for(int k=0;k<oldCount;k++)a[y,x,k]=old[y,x,k]*(1-t);
            a[y,x,soilIndex]+=dirt*t;a[y,x,mossIndex]+=mo*t;a[y,x,stoneIndex]+=st*t;
        }
        data.SetAlphamaps(0,0,a);
        Terrain.terrainData=data;Terrain.GetComponent<TerrainCollider>().terrainData=data;
        EditorUtility.SetDirty(data);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        foreach(int z in new[]{162,170,178,194})
        {
            float eye=Ground(128,z)+1.7f;
            Snap("unified-W-"+z,new Vector3(128,eye,z),new Vector3(112,eye+3,z));
            Snap("unified-E-"+z,new Vector3(128,eye,z),new Vector3(144,eye+3,z));
        }
        Snap("unified-route",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(128,22,185));
        Snap("unified-gate",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        Debug.Log("SLOPE SAVED");
        EditorApplication.Exit(0);
    }
    static Texture2D TintedTerrainTexture(Texture2D source,string name,Vector3 tint)
    {
        var path=Map+"Chapter1/"+name+".png";
        var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var previous=RenderTexture.active;Graphics.Blit(source,rt);RenderTexture.active=rt;
        var tex=new Texture2D(source.width,source.height,TextureFormat.RGB24,false,false);
        tex.ReadPixels(new Rect(0,0,source.width,source.height),0,0);tex.Apply();
        var pixels=tex.GetPixels32();
        for(int i=0;i<pixels.Length;i++)
        {
            var p=pixels[i];
            pixels[i]=new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(p.r*tint.x),0,255),(byte)Mathf.Clamp(Mathf.RoundToInt(p.g*tint.y),0,255),(byte)Mathf.Clamp(Mathf.RoundToInt(p.b*tint.z),0,255),255);
        }
        tex.SetPixels32(pixels);tex.Apply();
        File.WriteAllBytes(path,tex.EncodeToPNG());
        RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture=true;importer.wrapMode=TextureWrapMode.Repeat;
        importer.maxTextureSize=Mathf.Max(source.width,source.height);importer.mipmapEnabled=true;
        importer.anisoLevel=8;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static void FinishGround()
    {
        Open();
        var floor=AssetDatabase.LoadAssetAtPath<Material>(Map+"Damp forest floor.mat");
        var soil=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Map+"Chapter1/North wet soil.terrainlayer");
        var moss=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Map+"Chapter1/North forest moss.terrainlayer");
        var rock=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Map+"Chapter1/North exposed stone.terrainlayer");
        soil.diffuseTexture=TintedTerrainTexture(floor.GetTexture("_Soil") as Texture2D,"North soil albedo",new Vector3(.69f,.72f,.75f));
        moss.diffuseTexture=TintedTerrainTexture(floor.GetTexture("_Moss") as Texture2D,"North moss albedo",new Vector3(.67f,.72f,.69f));
        rock.diffuseTexture=TintedTerrainTexture(floor.GetTexture("_Stone") as Texture2D,"North stone albedo",new Vector3(.61f,.68f,.72f));
        soil.normalScale=1.0f;soil.smoothness=.24f;soil.tileSize=Vector2.one*1.8f;
        moss.normalScale=.86f;moss.smoothness=.12f;
        rock.normalScale=1.12f;rock.smoothness=.19f;rock.tileSize=Vector2.one*2.5f;
        foreach(var l in new[]{soil,moss,rock})EditorUtility.SetDirty(l);
        AssetDatabase.SaveAssets();
        foreach(int z in new[]{162,170,178,194})
        {
            float eye=Ground(128,z)+1.7f;
            Snap("final-slope-W-"+z,new Vector3(128,eye,z),new Vector3(112,eye+3,z));
            Snap("final-slope-E-"+z,new Vector3(128,eye,z),new Vector3(144,eye+3,z));
        }
        Snap("final-unified-route",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(128,22,185));
        Snap("final-unified-gate",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        EditorApplication.Exit(0);
    }
    public static void CheckGround()
    {
        Open();
        float eye=Ground(128,178)+1.7f;
        Snap("accepted-slope-W-178",new Vector3(128,eye,178),new Vector3(112,eye+3,178));
        Snap("accepted-route",new Vector3(128,Ground(128,163)+1.6f,163),new Vector3(128,22,185));
        Snap("accepted-gate",new Vector3(128,Ground(128,145)+1.6f,145),new Vector3(128,21,160));
        EditorApplication.Exit(0);
    }
}
