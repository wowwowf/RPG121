using System;
using System.IO;
using System.Linq;
using RPG.Core;
using RPG.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class DuskrootCreekEntrance
{
    const string Path = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Key = "DuskrootApproach";
    static int frame;
    static bool returning;
    static Vector3 start, goal;
    static CharacterController actor;
    static DuskrootCreekEntrance() => EditorApplication.update += Tick;

    public static void Place()
    {
        var scene = EditorSceneManager.OpenScene(Path);
        var terrain = Terrain.activeTerrain;
        Vector3 Ground(float x,float z,float lift=0) =>
            new Vector3(x,terrain.transform.position.y+terrain.SampleHeight(new Vector3(x,0,z))+lift,z);
        var marker = new GameObject("Duskroot Hollow - creek entrance");
        marker.transform.position = Ground(132.05f,90,.83f);
        var entrance = marker.AddComponent<ExplorationEntrance>();
        entrance.destinationScene = "DuskrootHollow";
        entrance.destinationArrival = "FromAncientForest";

        var spawn = new GameObject("FromDuskrootHollow");
        spawn.transform.SetPositionAndRotation(Ground(130.15f,90,1.04f),Quaternion.Euler(0,270,0));
        var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerSpawner>();
        spawner.additionalArrivals = (spawner.additionalArrivals ?? Array.Empty<Transform>()).Append(spawn.transform).ToArray();

        var old = terrain.terrainData;
        const string terrainPath = "Assets/_Project/HDRP/Duskroot creek approach terrain.asset";
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(old),terrainPath))
            throw new IOException("Could not copy forest terrain");
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        int width=data.alphamapWidth,height=data.alphamapHeight;
        var weights=data.GetAlphamaps(0,0,width,height);
        int count=0;
        for(int row=0;row<height;row++) for(int col=0;col<width;col++)
        {
            float x=terrain.transform.position.x+data.size.x*col/(width-1);
            float z=terrain.transform.position.z+data.size.z*row/(height-1);
            if(x<128||x>134.2f||Mathf.Abs(z-90)>1.85f)continue;
            float noise=Mathf.PerlinNoise(x*.6f,z*.52f)-.5f;
            float fade=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1.75f,Mathf.Abs(z-90)+noise*.3f)))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(128,130,x))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(132.3f,134.2f,x)))*.81f;
            if(fade<.02f)continue;
            for(int i=0;i<data.alphamapLayers;i++)weights[row,col,i]*=1-fade;
            weights[row,col,1]+=fade*.67f;weights[row,col,3]+=fade*.18f;weights[row,col,4]+=fade*.15f;
            count++;
        }
        data.SetAlphamaps(0,0,weights);
        terrain.terrainData=data;
        terrain.GetComponent<TerrainCollider>().terrainData=data;
        terrain.Flush();
        EditorUtility.SetDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"DUSKROOT installed {count} texels; bridge and river boundaries retained");
    }

    public static void RefineReach()
    {
        var scene=EditorSceneManager.OpenScene(Path);
        var terrain=Terrain.activeTerrain;
        var marker=UnityEngine.Object.FindAnyObjectByType<ExplorationEntrance>();
        var position=new Vector3(132.05f,0,90);
        position.y=terrain.SampleHeight(position)+terrain.transform.position.y+.83f;
        marker.transform.position=position;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Check()
    {
        EditorSceneManager.OpenScene(Path);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
        try
        {
            if(!actor)
            {
                actor=GameObject.FindGameObjectWithTag("Player").GetComponent<CharacterController>();
                var t=Terrain.activeTerrain;
                start=new Vector3(128,0,90);
                start.y=t.SampleHeight(start)+t.transform.position.y+1.04f;
                goal=UnityEngine.Object.FindAnyObjectByType<ExplorationEntrance>().transform.position;
                actor.enabled=false; actor.transform.position=start;actor.enabled=true;
                SimClock.Manual=true;PlayerInputOverride.Active=true;PlayerInputOverride.UseWorldDirection=true;
            }
            var destination=returning?start:goal;
            var offset=Vector3.ProjectOnPlane(destination-actor.transform.position,Vector3.up);
            PlayerInputOverride.WorldDirection=offset.normalized;
            if((returning ? offset : destination-actor.transform.position).sqrMagnitude < (returning ? .55f*.55f : 1.65f*1.65f))
            {
                if(returning){Finish(0,"PASS, player reached creek entrance and returned to route");return;}
                returning=true;
            }
            if(++frame>1000)throw new TimeoutException("Blocked at "+actor.transform.position);
        }
        catch(Exception ex){Debug.LogException(ex);Finish(2,"FAIL");}
    }
    static void Finish(int code,string result)
    {
        PlayerInputOverride.Active=false;SimClock.Manual=false;
        SessionState.SetBool(Key,false);
        Debug.Log("DUSKROOT "+result);
        EditorApplication.Exit(code);
    }
}


