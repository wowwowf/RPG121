using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class HdrpRouteGateBankPass{
 static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var td=t.terrainData;if(td.terrainLayers.Length!=8)throw new System.Exception("Expected consolidated terrain");int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);int count=0;
 for(int j=0;j<h;j++)for(int i=0;i<w;i++){float x=i/(float)(w-1)*td.size.x+t.transform.position.x,z=j/(float)(h-1)*td.size.z+t.transform.position.z;float d=Mathf.Abs(x-128);if(z<131||z>153||d<3.1f||d>20)continue;float edge=Smooth(3.1f,5.7f,d)*(1-Smooth(15,20,d))*Smooth(131,137,z)*(1-Smooth(146,153,z));if(edge<.01f)continue;float slope=td.GetSteepness(i/(float)(w-1),j/(float)(h-1));float n=Mathf.PerlinNoise(x*.23f,z*.23f);float rock=.20f+.53f*Smooth(12,34,slope)+.08f*n;float moss=(1-rock)*(.25f+.24f*n);float blend=edge*.84f;for(int k=0;k<8;k++)a[j,i,k]*=1-blend;a[j,i,5]+=blend*(1-rock-moss);a[j,i,6]+=blend*moss;a[j,i,7]+=blend*rock;count++;}td.SetAlphamaps(0,0,a);t.Flush();EditorUtility.SetDirty(td);AssetDatabase.SaveAssets();Debug.Log("ROUTE GATE BANK rock/soil slope masks="+count);EditorApplication.Exit(0);}
}
