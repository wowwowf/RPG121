using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static class HdrpAlderSurfacePass {
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 const string Src="Assets/_Project/Scenes/Maps/NorthGateModels/Alder/";
 const string Mats="Assets/_Project/HDRP/Materials/";
 public static void Run(){
  var scene=EditorSceneManager.OpenScene(Scene);
  var mf=Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Single(x=>x.name=="Alder");
  var renderer=mf.GetComponent<MeshRenderer>(); var old=mf.sharedMesh;
  var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/Alder foot sunk into the bank.asset");
  var uv=source.uv; var verts=source.vertices; var tris=source.triangles;
  if(uv.Length!=verts.Length)throw new System.Exception("Missing UVs");
  var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false,true);atlas.LoadImage(File.ReadAllBytes(Src+"basecolor.jpg"));
  var bark=new List<int>();var leaf=new List<int>(); var stone=new List<int>();
  var bounds=renderer.bounds; var baseY=bounds.min.y;
  for(int i=0;i<tris.Length;i+=3){
    var a=tris[i];var b=tris[i+1];var c=tris[i+2];
    var pos=mf.transform.TransformPoint((verts[a]+verts[b]+verts[c])/3f);var q=(uv[a]+uv[b]+uv[c])/3f;
    var col=atlas.GetPixelBilinear(Mathf.Repeat(q.x,1),Mathf.Repeat(q.y,1));
    var green=col.g>col.r*1.005f && col.g>col.b*1.12f;
    var pale=col.b>col.r*.79f&&col.g>col.r*.91f&&col.r>.28f&&col.g>.28f;
    var list=green&&pos.y>baseY+10f?leaf:bark;
    list.Add(a);list.Add(b);list.Add(c);
  }
  Debug.Log($"ALDER SPLIT bark={bark.Count/3} foliage={leaf.Count/3} stone={stone.Count/3} total={tris.Length/3} minY={baseY}");
  if(leaf.Count<3000||bark.Count<3000)throw new System.Exception("Unsafe classification");
  var mesh=Object.Instantiate(source);mesh.name="Alder - bark foliage and arch";mesh.subMeshCount=2;mesh.SetTriangles(bark,0,false);mesh.SetTriangles(leaf,1,false);mesh.bounds=source.bounds;
  var meshPath="Assets/_Project/HDRP/Alder separated surfaces.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(existing==null)AssetDatabase.CreateAsset(mesh,meshPath);else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}
  Material Make(string name,Color tint,float smooth,float normal){var path=Mats+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);} m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Src+"basecolor.jpg"));m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Src+"normal.jpg"));m.SetColor("_BaseColor",tint);m.SetFloat("_UVBase",0);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",smooth);m.SetFloat("_NormalScale",normal);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;}
  var foliage=Make("Alder foliage original atlas",new Color(.75f,.86f,.72f),.26f,.8f);var arch=Make("Alder arch original atlas",new Color(.84f,.87f,.85f),.22f,1f);
  var trunk=AssetDatabase.LoadAssetAtPath<Material>(Mats+"058_Close range alder.mat");
  var terrain=Terrain.activeTerrain; float y=terrain.SampleHeight(new Vector3(128,0,146))+terrain.transform.position.y; foreach(var n in new[]{-1,1}){var name="Alder side reflected light "+n;var go=GameObject.Find(name);if(!go)go=new GameObject(name);go.transform.position=new Vector3(128-n*.65f,y+2.8f,146);go.transform.rotation=Quaternion.LookRotation(new Vector3(128+n*4f,y+2.1f,148)-go.transform.position);var l=go.GetComponent<Light>();if(!l)l=go.AddComponent<Light>();if(!go.GetComponent<HDAdditionalLightData>())go.AddComponent<HDAdditionalLightData>();l.type=LightType.Spot;l.range=10;l.spotAngle=88;l.innerSpotAngle=45;l.color=new Color(.62f,.77f,.87f);l.intensity=480;l.shadows=LightShadows.Soft;go.GetComponent<HDAdditionalLightData>().volumetricDimmer=0;} mf.sharedMesh=mesh;renderer.sharedMaterials=new[]{trunk,foliage}; EditorUtility.SetDirty(mf);EditorUtility.SetDirty(renderer);EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Object.DestroyImmediate(atlas);EditorApplication.Exit(0);
 }
}


