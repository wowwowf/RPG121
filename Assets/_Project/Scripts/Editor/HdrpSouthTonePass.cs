using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
public static class HdrpSouthTonePass
{
 const string Root="Assets/_Project/HDRP";
 static float PathX(float z)=>128f+Mathf.Sin((z-100)*.065f)*3.2f;
 static Material GrassMat(string name,Color color){
   string path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
   m.SetColor("_BaseColor",color);m.SetFloat("_DoubleSidedEnable",1);m.SetFloat("_Smoothness",.18f);m.enableInstancing=true;HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
 }
 static void Grass(Terrain terrain){
   var holder=GameObject.Find("South native grass clusters");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("South native grass clusters");
   var mats=new[]{GrassMat("Meadow grass olive",new Color(.13f,.22f,.055f)),GrassMat("Meadow grass fresh",new Color(.19f,.30f,.08f)),GrassMat("Meadow grass dry",new Color(.24f,.27f,.10f))};
   var rng=new System.Random(843922);float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
   for(int tile=0;tile<15;tile++){
     var verts=new List<Vector3>();var tri=new[]{new List<int>(),new List<int>(),new List<int>()};
     for(int cluster=0;cluster<580;cluster++){
        float z=8+tile*6+R(0,6),x=PathX(z)+(cluster%2==0?-1:1)*R(2.8f+Mathf.PerlinNoise(z*.21f,cluster*.01f)*1.1f,18f);
        if(Mathf.PerlinNoise(x*.15f,z*.15f)<.25f)continue;
        float cy=HdrpSouthGroundPass.Surface(terrain,x,z);
        for(int k=0;k<7;k++){
          float bx=x+R(-.22f,.22f),bz=z+R(-.22f,.22f);float y=HdrpSouthGroundPass.Surface(terrain,bx,bz)-.02f;
          float h=R(.09f,.24f),width=R(.004f,.013f),ang=R(0,6.283f);var lateral=new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang))*width;
          var origin=new Vector3(bx,y,bz);var lean=new Vector3(-lateral.z,0,lateral.x)*R(1.8f,4f);
          int b=verts.Count;verts.Add(origin-lateral);verts.Add(origin+lateral);verts.Add(origin+Vector3.up*h*.58f+lean*.35f-lateral*.65f);verts.Add(origin+Vector3.up*h*.58f+lean*.35f+lateral*.65f);verts.Add(origin+Vector3.up*h+lean);
          var t=tri[k%3];t.AddRange(new[]{b,b+2,b+1,b+1,b+2,b+3,b+2,b+4,b+3});
        }
     }
     var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(verts);mesh.subMeshCount=3;for(int i=0;i<3;i++)mesh.SetTriangles(tri[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.name="South grass "+tile;
     string path=Root+"/South grass "+tile+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(previous){EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);mesh=previous;}else AssetDatabase.CreateAsset(mesh,path);
     var go=new GameObject("Meadow patch "+tile);go.transform.SetParent(holder.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=mats;r.shadowCastingMode=ShadowCastingMode.Off;
   }
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var terrain=Terrain.activeTerrain;var td=terrain.terrainData;
   var layers=td.terrainLayers;
   for(int i=0;i<6;i++){
     string path=Root+"/Forest layer "+i+".terrainlayer";var l=AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
     if(!l){l=Object.Instantiate(layers[i]);AssetDatabase.CreateAsset(l,path);}
     l.diffuseRemapMin=Vector4.zero;
     l.diffuseRemapMax=i==0?new Vector4(.52f,.58f,.41f,1):i==1?new Vector4(.62f,.59f,.49f,1):i==2?new Vector4(.50f,.58f,.43f,1):new Vector4(.68f,.66f,.58f,1);
     l.normalScale=.85f;l.smoothness=.10f;layers[i]=l;EditorUtility.SetDirty(l);
   }
   td.terrainLayers=layers;EditorUtility.SetDirty(td);
   var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/South.asset");p.TryGet<GradientSky>(out var sky);
   sky.exposure.Override(2.8f);sky.top.Override(new Color(.18f,.27f,.36f));sky.middle.Override(new Color(.43f,.38f,.28f));EditorUtility.SetDirty(sky);
   p.TryGet<Fog>(out var fog);fog.meanFreePath.Override(220f);EditorUtility.SetDirty(fog);EditorUtility.SetDirty(p);
   GameObject.Find("Directional Light").GetComponent<Light>().intensity=105f;
   foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Materials"})){
     var path=AssetDatabase.GUIDToAssetPath(g);if(!path.Contains("LeafAtlas"))continue;var m=AssetDatabase.LoadAssetAtPath<Material>(path);
     m.SetColor("_BaseColor",new Color(.50f,.65f,.40f,1));m.SetFloat("_Smoothness",.19f);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
   }
   Grass(terrain);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("SOUTH TONE pass complete");EditorApplication.Exit(0);
 }
}
