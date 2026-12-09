using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpAlderFootpathPass{
 public static void Run(){var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var td=t.terrainData;var layers=td.terrainLayers;Debug.Log("ALDER FOOTPATH layers="+string.Join(",",layers.Select((l,i)=>i+":"+l.name)));
 int stone=System.Array.FindIndex(layers,x=>x.name=="North exposed stone"),moss=System.Array.FindIndex(layers,x=>x.name=="North forest moss"),soil=System.Array.FindIndex(layers,x=>x.name=="North wet soil");if(stone<0||moss<0||soil<0)throw new System.Exception("Missing terrain layers");
 int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);int count=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++){
 float z=t.transform.position.z+y/(float)(h-1)*td.size.z;if(z<136||z>174)continue;float xx=t.transform.position.x+x/(float)(w-1)*td.size.x;float center=128f+.18f*Mathf.Sin((z-145)*.23f);float noise=Mathf.PerlinNoise(xx*.7f,z*.7f),side=Mathf.Abs(xx-center);float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,3.0f+(noise-.5f)*.8f,side));float taper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(136,140,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(165,174,z)));float k=edge*taper*.85f;if(k<.01f)continue;float rock=Mathf.Lerp(.38f,.70f,noise);float mossWeight=Mathf.Lerp(.05f,.21f,Mathf.InverseLerp(.7f,2.7f,side));for(int i=0;i<layers.Length;i++)a[y,x,i]*=1-k;a[y,x,stone]+=k*rock;a[y,x,moss]+=k*mossWeight;a[y,x,soil]+=k*(1-rock-mossWeight);count++;}
 td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);AssetDatabase.SaveAssets();Debug.Log("ALDER FOOTPATH pixels="+count);EditorApplication.Exit(0);}
}
