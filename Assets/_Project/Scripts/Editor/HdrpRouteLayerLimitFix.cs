using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpRouteLayerLimitFix{
 static float Smooth(float lo,float hi,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var terrain=Terrain.activeTerrain;var td=terrain.terrainData;var layers=td.terrainLayers;if(layers.Length!=9)throw new System.Exception("Expected nine source layers");int w=td.alphamapWidth,h=td.alphamapHeight;var old=td.GetAlphamaps(0,0,w,h);double[] sum=new double[9];var a=new float[h,w,8];int paint=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++){for(int i=0;i<9;i++)sum[i]+=old[y,x,i];for(int i=0;i<4;i++)a[y,x,i]=old[y,x,i];a[y,x,1]+=old[y,x,4];a[y,x,4]=old[y,x,5];a[y,x,5]=old[y,x,6];a[y,x,6]=old[y,x,7];a[y,x,7]=old[y,x,8];float wx=terrain.transform.position.x+x/(float)(w-1)*td.size.x,z=terrain.transform.position.z+y/(float)(h-1)*td.size.z;float d=Mathf.Abs(wx-Mathf.Lerp(128,129,Smooth(181,190,z)));if(z<151||z>213||d<3.2f||d>16||wx<129&&z>176&&z<195)continue;float fade=Smooth(151,158,z)*(1-Smooth(205,213,z))*Smooth(3.2f,5.7f,d)*(1-Smooth(13,16,d));float n=Mathf.PerlinNoise(wx*.35f,z*.35f);float slope=td.GetSteepness(x/(float)(w-1),y/(float)(h-1));float stone=.16f+.73f*Smooth(13,35,slope);float moss=(1-stone)*(.24f+.22f*n);float blend=fade*Mathf.Lerp(.28f,.75f,Smooth(9,32,slope));for(int i=0;i<8;i++)a[y,x,i]*=1-blend;a[y,x,5]+=blend*(1-stone-moss);a[y,x,6]+=blend*moss;a[y,x,7]+=blend*stone;paint++;}
 Debug.Log("LAYER LIMIT prior weights="+string.Join(",",layers.Select((l,i)=>l.name+":"+(sum[i]/(w*h)).ToString("F3"))));td.terrainLayers=new[]{layers[0],layers[1],layers[2],layers[3],layers[5],layers[6],layers[7],layers[8]};td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);terrain.Flush();AssetDatabase.SaveAssets();Debug.Log("LAYER LIMIT repaired 9->8, north slope masks "+paint);EditorApplication.Exit(0);}
}

