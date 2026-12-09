using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
using System.Linq;
public static class TripoHutFinish
{
 const string Root="Assets/_Project/Art/Models/Chapter1/TripoHut";
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   foreach(var name in new[]{"Hut HDRP LOD0","Hut HDRP LOD2"}){
     var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+name+".mat");
     m.SetFloat("_SmoothnessRemapMax",.28f);m.SetFloat("_NormalScale",.48f);m.SetFloat("_EnableGeometricSpecularAA",1);
     m.SetColor("_BaseColor",new Color(.76f,.77f,.74f));HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
   }
   var light=GameObject.Find("Hut cool reflected daylight");if(light)light.GetComponent<Light>().intensity=430;
   var hut=GameObject.Find("Chapter1 StoneHut");
   var near=hut.transform.Find("Tripo hut candidate");
   if(near&&!hut.transform.Find("Tripo hut distance LOD")){
     var far=new GameObject("Tripo hut distance LOD");far.transform.SetParent(hut.transform,false);
     var imported=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Hut_LOD2.fbx"),far.transform);
     var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Hut HDRP LOD2.mat");
     foreach(var r in imported.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();
     var meshes=far.GetComponentsInChildren<MeshFilter>();
     Bounds b=new Bounds();bool first=true;
     foreach(var f in meshes){var mb=f.sharedMesh.bounds;for(int i=0;i<8;i++){
        var v=mb.center+Vector3.Scale(mb.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
        var q=hut.transform.InverseTransformPoint(f.transform.TransformPoint(v));if(first){b=new Bounds(q,Vector3.zero);first=false;}else b.Encapsulate(q);
     }}
     far.transform.localScale=new Vector3(7.3f/b.size.x,4.85f/b.size.y,5.9f/b.size.z);
     far.transform.localPosition=-Vector3.Scale(new Vector3(b.center.x,b.min.y,b.center.z),far.transform.localScale);
     var lod=hut.GetComponent<LODGroup>();if(!lod)lod=hut.AddComponent<LODGroup>();
     lod.SetLODs(new[]{new LOD(.18f,near.GetComponentsInChildren<Renderer>()),new LOD(.008f,far.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
     Debug.Log("HUT LOD installed near="+near.GetComponentsInChildren<Renderer>().Length+" far="+far.GetComponentsInChildren<Renderer>().Length);
   }
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
