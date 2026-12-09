using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpTrackedRoadPass
{
 const string Root="Assets/_Project/HDRP";
 static float Center(float z)=>128f+Mathf.Sin((z-100)*.065f)*3.2f;
 static float Gaussian(float x,float s)=>Mathf.Exp(-x*x/(2*s*s));
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var terrain=Terrain.activeTerrain;var td=terrain.terrainData;int n=td.heightmapResolution;
   var orig=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/Unified north terrain.asset");
   var heights=td.GetHeights(0,0,n,n);
   var baseHeight=orig.GetHeights(0,0,n,n);
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     float xx=x/(float)(n-1)*td.size.x,z=y/(float)(n-1)*td.size.z;if(z<5||z>91)continue;float d=xx-Center(z);
     float mask=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,15,Mathf.Abs(d))))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,12,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(83,91,z)));
     float wave=(Mathf.PerlinNoise(xx*.39f,z*.39f)-.5f)*.14f+(Mathf.PerlinNoise(xx*1.2f,z*1.2f)-.5f)*.055f;
     float rut=-.06f*(Gaussian(d-.93f,.34f)+Gaussian(d+.93f,.34f));
     float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,4f,Mathf.Abs(d)));
     heights[y,x]=baseHeight[y,x]+mask*(wave*Mathf.Lerp(.45f,1,edge)+rut)/td.size.y;
   }
   td.SetHeights(0,0,heights);
   int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
     float xx=x/(float)(w-1)*td.size.x,z=y/(float)(h-1)*td.size.z;if(z<5||z>90)continue;float d=xx-Center(z);
     float rut=Mathf.Clamp01(Gaussian(d-.93f,.35f)+Gaussian(d+.93f,.35f))*.48f;
     float strip=Gaussian(d,.34f)*.18f;
     float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,12,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(83,90,z)));
     float blend=(rut+strip)*mask;for(int i=0;i<a.GetLength(2);i++)a[y,x,i]*=1-blend;
     a[y,x,3]+=rut*mask;a[y,x,0]+=strip*mask;
   }
   td.SetAlphamaps(0,0,a);terrain.Flush();EditorUtility.SetDirty(td);
   var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=68f;
   var p=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/South.asset");p.TryGet<GradientSky>(out var sky);sky.exposure.Override(2.1f);EditorUtility.SetDirty(sky);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("TRACKED ROAD complete");EditorApplication.Exit(0);
 }
}
