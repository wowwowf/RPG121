using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
using System.IO;
using System.Linq;
public static class HdrpScannedForestPass
{
 const string Tree="Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree";
 const string Floor="Assets/_Project/Art/Textures/ForestFloorScanned";
 static Texture2D Normal(string path){
   var ti=(TextureImporter)AssetImporter.GetAtPath(path);if(ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
   return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 static Texture2D Mask(string path,string dest){
   var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);if(existing)return existing;
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,false,true);tex.LoadImage(File.ReadAllBytes(path));var a=tex.GetPixels32();
   for(int i=0;i<a.Length;i++){var q=a[i];a[i]=new Color32(q.b,q.r,255,(byte)(255-q.g));}
   tex.SetPixels32(a);tex.Apply();File.WriteAllBytes(dest,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
   var imp=(TextureImporter)AssetImporter.GetAtPath(dest);imp.sRGBTexture=false;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
 }
 static Material MaterialFor(string stem, string label,bool leaves){
   string dir=Tree+"/textures/tree_small_02"+stem;string path=Tree+"/"+label+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
   m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"_diff_2k.jpg"));m.SetTexture("_NormalMap",Normal(dir+"_nor_gl_2k.jpg"));m.SetTexture("_MaskMap",Mask(dir+"_arm_2k.jpg",Tree+"/"+label+" mask.png"));
   m.SetColor("_BaseColor",leaves?new Color(.67f,.75f,.61f):new Color(.80f,.75f,.66f));m.SetFloat("_SmoothnessRemapMax",.40f);m.SetFloat("_NormalScale",.75f);
   if(leaves)m.SetFloat("_DoubleSidedEnable",1);m.enableInstancing=true;HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
 }
 static GameObject TreeModel(Transform parent,string name,Material trunk,Material branch,Material leaves){
   var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tree+"/"+name+".fbx"),parent);
   foreach(var r in go.GetComponentsInChildren<Renderer>()){
     var materials=r.sharedMaterials;for(int j=0;j<materials.Length;j++){
       string n=materials[j]?materials[j].name.ToLowerInvariant():"";materials[j]=n.Contains("leaves")?leaves:n.Contains("branch")?branch:trunk;
     }r.sharedMaterials=materials;
   }return go;
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var t=Terrain.activeTerrain;var d=t.terrainData;var layers=d.terrainLayers;
   var l=layers[3];l.diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Floor+"/forest_leaves_02_diff.jpg");l.normalMapTexture=Normal(Floor+"/forest_leaves_02_nor_gl.jpg");l.maskMapTexture=Mask(Floor+"/forest_leaves_02_arm.jpg",Floor+"/HDRP forest floor mask.png");l.tileSize=new Vector2(3.1f,3.1f);l.normalScale=1.2f;l.smoothness=.13f;EditorUtility.SetDirty(l);
   var trunk=MaterialFor("","Woodland bark",false);var branch=MaterialFor("_branch","Woodland branches",false);var leaves=MaterialFor("_leaves","Woodland foliage",true);
   var holder=GameObject.Find("Scanned woodland accents");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("Scanned woodland accents");
   var rng=new System.Random(23902);float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
   int placed=0;
   for(int i=0;i<16;i++){
     float z=14+i*5f+R(-1.5f,1.5f);float x=128+(i%2==0?-1:1)*R(8.5f,14.0f);float y=HdrpSouthGroundPass.Surface(t,x,z);
     if(Physics.OverlapSphere(new Vector3(x,y+1f,z),1f).Any(c=>!(c is TerrainCollider)))continue;
     var go=new GameObject("Woodland accent "+i);go.transform.SetParent(holder.transform,false);go.transform.position=new Vector3(x,y-.08f,z);go.transform.rotation=Quaternion.Euler(0,R(0,360),0);go.transform.localScale=Vector3.one*R(.95f,1.45f);
     var near=TreeModel(go.transform,"WoodlandTree_LOD0",trunk,branch,leaves);var far=TreeModel(go.transform,"WoodlandTree_LOD1",trunk,branch,leaves);
     var group=go.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.12f,near.GetComponentsInChildren<Renderer>()),new LOD(.015f,far.GetComponentsInChildren<Renderer>())});group.RecalculateBounds();
     var cap=go.AddComponent<CapsuleCollider>();cap.center=Vector3.up*1.5f;cap.radius=.22f;cap.height=3f;
     placed++;
   }
   Debug.Log("SCANNED FOREST placed="+placed);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
