using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
public static class HdrpForestBatchPass
{
 const string Root="Assets/_Project/HDRP";
 static long Triangles(IEnumerable<MeshFilter> filters)=>filters.Where(f=>f.sharedMesh).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(long)f.sharedMesh.GetIndexCount(i)/3));
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var old=GameObject.Find("Forest combined static understory");if(old)Object.DestroyImmediate(old);
   var combined=new GameObject("Forest combined static understory");
   string[] names={"South trail natural understory","Creek natural banks","Forest route framing clusters"};
   var batches=new Dictionary<(Material,int,int),List<CombineInstance>>();
   int originalCount=0;long triangles=0;
   foreach(var name in names){
     var holder=GameObject.Find(name);if(!holder)continue;
     var filters=holder.GetComponentsInChildren<MeshFilter>();triangles+=Triangles(filters);
     foreach(var f in filters){
       var r=f.GetComponent<MeshRenderer>();if(!r||!r.enabled||!f.sharedMesh)continue;originalCount++;
       int x=Mathf.FloorToInt(r.bounds.center.x/12),z=Mathf.FloorToInt(r.bounds.center.z/12);
       for(int i=0;i<f.sharedMesh.subMeshCount&&i<r.sharedMaterials.Length;i++){
         var mat=r.sharedMaterials[i];if(!mat)continue;
         var key=(mat,x,z);if(!batches.TryGetValue(key,out var list)){list=new List<CombineInstance>();batches.Add(key,list);}
         list.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=i,transform=f.transform.localToWorldMatrix});
       }
     }
     holder.SetActive(false);
   }
   int number=0;
   foreach(var item in batches){
     var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.CombineMeshes(item.Value.ToArray(),true,true,false);mesh.name="Forest foliage batch";
     string path=Root+"/Forest batch "+number+".asset";var prev=AssetDatabase.LoadAssetAtPath<Mesh>(path);
     if(prev){EditorUtility.CopySerialized(mesh,prev);Object.DestroyImmediate(mesh);mesh=prev;}else AssetDatabase.CreateAsset(mesh,path);
     var o=new GameObject("Forest patch "+item.Key.Item2+"-"+item.Key.Item3);o.transform.SetParent(combined.transform,false);
     o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=item.Key.Item1;r.shadowCastingMode=ShadowCastingMode.On;
     number++;
   }
   Debug.Log("FOREST BATCH rawRenderers="+originalCount+" combinedRenderers="+number+" triangles="+triangles);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
