using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpHutSurfacePass
{
    const string Root="Assets/_Project/HDRP";
    static Material Variant(Material original,string name,Color tint,float rough)
    {
        string path=Root+"/Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(original);AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",tint);m.SetFloat("_SmoothnessRemapMax",rough);m.SetFloat("_NormalScale",.65f);
        HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
    }
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        var hut=GameObject.Find("Chapter1 StoneHut");
        int updated=0;
        foreach(var mf in hut.GetComponentsInChildren<MeshFilter>(true)){
            var r=mf.GetComponent<MeshRenderer>();
            if(!r||!r.enabled||!mf.sharedMesh)continue;
            var original=mf.sharedMesh;var uv=new List<Vector2>();original.GetUVs(1,uv);
            if(uv.Count!=original.vertexCount||original.vertexCount<1000)continue;
            var verts=original.vertices; var tris=original.triangles;
            var groups=new List<int>[] {new(),new(),new(),new()};
            for(int i=0;i<tris.Length;i+=3){
                int a=tris[i],b=tris[i+1],c=tris[i+2];float tone=(uv[a].y+uv[b].y+uv[c].y)/3f;
                var pos=mf.transform.TransformPoint((verts[a]+verts[b]+verts[c])/3f);
                float y=hut.transform.InverseTransformPoint(pos).y;
                int band=tone<.5f?0:y>3.42f?3:tone<.9f?1:2;
                groups[band].Add(a);groups[band].Add(b);groups[band].Add(c);
            }
            if(groups[0].Count==0)continue;
            var source=r.sharedMaterial;
            var dark=Variant(source,"Hut recessed stone",new Color(.28f,.29f,.27f),.06f);
            var mid=Variant(source,"Hut weathered stone dark",new Color(.39f,.40f,.37f),.13f);
            var light=Variant(source,"Hut weathered stone pale",new Color(.46f,.45f,.42f),.13f);
            var roof=Variant(source,"Hut roof stone finish",new Color(.31f,.34f,.34f),.16f);
            var mesh=Object.Instantiate(original);mesh.name="Hut tonal surface";
            mesh.subMeshCount=4;for(int i=0;i<4;i++)mesh.SetTriangles(groups[i],i,false);
            string meshPath=Root+"/Hut tonal surface.asset";
            var prev=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(prev){EditorUtility.CopySerialized(mesh,prev);Object.DestroyImmediate(mesh);mesh=prev;}else AssetDatabase.CreateAsset(mesh,meshPath);
            mf.sharedMesh=mesh;r.sharedMaterials=new[]{dark,mid,light,roof};
            Debug.Log("HUT surface mesh="+original.name+" triangle groups="+string.Join(",",System.Array.ConvertAll(groups,g=>g.Count/3)));updated++;
        }
        if(updated>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();}
        Debug.Log("HUT TONAL PASS updated="+updated);EditorApplication.Exit(updated>0?0:2);
    }
}
