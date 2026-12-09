using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class TripoHutIntegrate
{
    const string Root="Assets/_Project/Art/Models/Chapter1/TripoHut";
    const string ScenePath="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    static Bounds LocalBounds(GameObject go,Transform frame)
    {
        var fs=go.GetComponentsInChildren<MeshFilter>();var b=new Bounds();bool first=true;
        foreach(var f in fs){
            var mb=f.sharedMesh.bounds;
            for(int i=0;i<8;i++){
                Vector3 v=mb.center+Vector3.Scale(mb.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var local=frame.InverseTransformPoint(f.transform.TransformPoint(v));if(first){b=new Bounds(local,Vector3.zero);first=false;}else b.Encapsulate(local);
            }
        }
        return b;
    }
    static GameObject Model(Transform parent,string file,string mat)
    {
        var go=new GameObject(file);go.transform.SetParent(parent,false); var imported=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+file+".fbx"),go.transform);
        var meshMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+mat+".mat");
        foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(meshMat,r.sharedMaterials.Length).ToArray();
        go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;
        var b=LocalBounds(go,parent);
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(7.3f/b.size.x,4.85f/b.size.y,5.9f/b.size.z));
        b=LocalBounds(go,parent);go.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z);
        return go;
    }
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var hut=GameObject.Find("Chapter1 StoneHut");
        var old=hut.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
        var model=Model(hut.transform,"Hut_LOD0","Hut HDRP LOD0");model.name="Tripo hut candidate";
        var mf=model.GetComponentInChildren<MeshFilter>();
        var c=mf.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;Physics.SyncTransforms();
        int openings=0;
        for(float x=.65f;x<=2.25f;x+=.2f){
            var ray=new Ray(hut.transform.TransformPoint(new Vector3(x,1.1f,5)),hut.transform.TransformDirection(Vector3.back));
            float distance=c.Raycast(ray,out var hit,20)?hit.distance:20;
            Debug.Log("HUT door x="+x.ToString("F2")+" depth="+distance.ToString("F2"));
            if(distance>5)openings++;
        }
        Object.DestroyImmediate(c);
        Debug.Log("HUT clear opening samples="+openings);
        if(openings<3){EditorApplication.Exit(3);return;}
        foreach(var r in old)r.enabled=false;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("HUT INTEGRATED");EditorApplication.Exit(0);
    }
}
