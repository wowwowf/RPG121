using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class TripoHutGrid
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
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/"+file+".fbx"),parent);
        var meshMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+mat+".mat");
        foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(meshMat,r.sharedMaterials.Length).ToArray();
        go.transform.localPosition=Vector3.zero;Debug.Log("HUT original rotation "+go.transform.localRotation.eulerAngles);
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
        for(float y=.3f;y<=2.4f;y+=.4f){
            string line="Y="+y.ToString("F1");
            for(float x=-3f;x<=3.01f;x+=.3f){
                var ray=new Ray(hut.transform.TransformPoint(new Vector3(x,y,5)),hut.transform.TransformDirection(Vector3.back));
                line+=" "+(c.Raycast(ray,out var h,20)?(5-h.distance):99).ToString("F1");
            }
            Debug.Log("HUT GRID "+line);
        }
        Debug.Log("HUT mesh bounds "+LocalBounds(model,hut.transform));
        EditorApplication.Exit(0);
    }
}