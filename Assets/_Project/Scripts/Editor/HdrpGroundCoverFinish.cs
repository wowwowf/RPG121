using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Collections.Generic;
public static class HdrpGroundCoverFinish
{
 const string Root="Assets/_Project/HDRP";
 static float Center(float z)=>128f+Mathf.Sin((z-100)*.065f)*3.2f;
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;
   var old=GameObject.Find("South native grass clusters");if(old)old.SetActive(false);
   var holder=GameObject.Find("South scanned grass beds");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("South scanned grass beds");
   var source=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/013_grass_medium_02.mat");
   string path=Root+"/Materials/Forest fine grass cards.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!m){m=new Material(source);AssetDatabase.CreateAsset(m,path);}
   m.SetColor("_BaseColor",new Color(.54f,.72f,.39f,1));m.SetFloat("_AlphaCutoff",.3f);m.SetFloat("_NormalScale",.20f);m.SetFloat("_Smoothness",.18f);m.SetFloat("_DoubleSidedEnable",1);m.SetFloat("_DoubleSidedNormalMode",2);m.enableInstancing=true;HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
   var rng=new System.Random(23851);float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
   float[] starts={0,.14f,.31f,.65f,.89f};float[] ends={.14f,.31f,.43f,.82f,1f};
   for(int tile=0;tile<15;tile++){
     var verts=new List<Vector3>();var norms=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
     for(int clump=0;clump<1000;clump++){
       float z=8+tile*6+R(0,6);float side=clump%2==0?-1:1;
       float dist=R(2.7f+Mathf.PerlinNoise(z*.26f,side+2)*.9f,17f);float x=Center(z)+side*dist;
       if(Mathf.PerlinNoise(x*.43f,z*.43f)<.24f)continue;
       for(int blade=0;blade<7;blade++){
         float bx=x+R(-.20f,.20f),bz=z+R(-.20f,.20f);float y=HdrpSouthGroundPass.Surface(t,bx,bz)-.025f;
         float h=R(.16f,.38f),w=R(.065f,.12f),angle=R(0,6.283f);
         var lat=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*w*.5f;var lean=new Vector3(-lat.z,0,lat.x)*R(.8f,2f);
         var p=new Vector3(bx,y,bz);int a=verts.Count;var mid=p+Vector3.up*h*.5f+lean*.25f;var top=p+Vector3.up*h+lean;
         verts.AddRange(new[]{p-lat,p+lat,mid-lat,mid+lat,top-lat*.65f,top+lat*.65f});
         int atlas=rng.Next(starts.Length);float u0=starts[atlas],u1=ends[atlas];
         uv.AddRange(new[]{new Vector2(u0,0),new Vector2(u1,0),new Vector2(u0,.5f),new Vector2(u1,.5f),new Vector2(u0,1),new Vector2(u1,1)});
         for(int j=0;j<6;j++)norms.Add(Vector3.up);
         tri.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3,a+2,a+4,a+3,a+3,a+4,a+5});
       }
     }
     var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(verts);mesh.SetNormals(norms);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.name="Grass card tile "+tile;
     string asset=Root+"/Scanned grass bed "+tile+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,asset);
     var go=new GameObject("Fine grass patch "+tile);go.transform.SetParent(holder.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;
   }
   Debug.Log("GRASS finish 15 tiles");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
