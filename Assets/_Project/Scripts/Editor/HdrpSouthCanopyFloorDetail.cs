using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;using System.IO;
public static class HdrpSouthCanopyFloorDetail {
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static float S(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
 public static void Run(){
 var scene=EditorSceneManager.OpenScene(Scene);var t=Terrain.activeTerrain;var old=t.terrainData;
 const string dest="Assets/_Project/HDRP/South canopy leaf litter terrain.asset";
 if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(old),dest))throw new System.Exception("Backup terrain copy failed");
 var d=AssetDatabase.LoadAssetAtPath<TerrainData>(dest);var a=d.GetAlphamaps(0,0,d.alphamapWidth,d.alphamapHeight);int n=0;
 for(int j=0;j<d.alphamapHeight;j++)for(int i=0;i<d.alphamapWidth;i++){
 float x=t.transform.position.x+i/(float)(d.alphamapWidth-1)*d.size.x,z=t.transform.position.z+j/(float)(d.alphamapHeight-1)*d.size.z;
 if(z<18||z>90||x<103||x>151)continue;float road=128+Mathf.Sin((z-100)*.065f)*3.2f,dist=Mathf.Abs(x-road);
 // Protect existing main trail and the newly cleared S01 access.
 if(dist<3.3f||(x>127&&x<142&&Mathf.Abs(z-50.5f)<3.5f))continue;
 float exposure=S(3.3f,5.5f,dist)*(1-S(17,24,dist))*S(18,26,z)*(1-S(83,90,z));
 float broad=Mathf.PerlinNoise(x*.13f+63,z*.16f+11),fine=Mathf.PerlinNoise(x*.57f+4,z*.48f+27);
 float patch=S(.38f,.74f,broad*.78f+fine*.22f);
 float k=exposure*patch*.64f;if(k<.025f)continue;
 // Existing scanned leaf-litter, moss and soil layers; retain a grass component.
 for(int l=0;l<d.alphamapLayers;l++)a[j,i,l]*=1-k;
 a[j,i,3]+=k*.57f;a[j,i,2]+=k*.13f;a[j,i,1]+=k*.12f;a[j,i,0]+=k*.18f;n++;
 }
 d.SetAlphamaps(0,0,a);t.terrainData=d;t.GetComponent<TerrainCollider>().terrainData=d;t.Flush();EditorUtility.SetDirty(d);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 Debug.Log($"SOUTH CANOPY FLOOR {n} blended texels; main trail, S01, terrain height and colliders unchanged");
 EditorApplication.Exit(0);
 }
 public static void Capture(){EditorSceneManager.OpenScene(Scene);var t=Terrain.activeTerrain;var c=Camera.main;GameObject.Find("HDRP North Atmosphere").GetComponent<Volume>().weight=0;
 Vector3 P(float x,float z,float y)=>new Vector3(x,t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y+y,z);
 foreach(int z in new[]{45,75}){c.transform.position=P(z==45?129:125,z,1.8f);c.transform.rotation=Quaternion.LookRotation(P(z==45?127:128,z==45?60:94,z==45?1.2f:1.1f)-c.transform.position);c.fieldOfView=58;var rt=new RenderTexture(1280,720,24);rt.Create();var req=new RenderPipeline.StandardRequest{destination=rt};for(int k=0;k<10;k++)RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var img=new Texture2D(1280,720,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1280,720),0,0);img.Apply();File.WriteAllBytes("verification/south-canopy-floor-"+z+".png",img.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(img);}
 EditorApplication.Exit(0);}
}
