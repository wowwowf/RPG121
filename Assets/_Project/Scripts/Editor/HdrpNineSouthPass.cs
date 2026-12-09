using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpNineSouthPass{
 static float Center(float z)=>128f+Mathf.Sin((z-100)*.065f)*3.2f;
 public static void Run(){var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var td=t.terrainData;var layers=td.terrainLayers;int w=td.alphamapWidth,h=td.alphamapHeight;var a=td.GetAlphamaps(0,0,w,h);int changed=0;
 for(int j=0;j<h;j++)for(int i=0;i<w;i++){float x=t.transform.position.x+i/(float)(w-1)*td.size.x,z=t.transform.position.z+j/(float)(h-1)*td.size.z;if(z<6||z>102)continue;float d=Mathf.Abs(x-Center(z));if(d>24)continue;float n=Mathf.PerlinNoise(x*.17f,z*.17f),n2=Mathf.PerlinNoise(x*.58f,z*.58f);float road=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.45f,3.1f+n*.75f,d));float fade=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(17,24,d)))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,12,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(94,102,z)));float blend=fade*.64f;float leaf=road*(.26f+.2f*n2)+(1-road)*(.23f+.29f*n);float soil=road*(.68f-.14f*n2)+(1-road)*(.13f+.2f*n2);float grass=Mathf.Max(0,1-leaf-soil);for(int k=0;k<layers.Length;k++)a[j,i,k]*=1-blend;a[j,i,0]+=blend*grass;a[j,i,1]+=blend*soil;a[j,i,3]+=blend*leaf;changed++;}
 td.SetAlphamaps(0,0,a);EditorUtility.SetDirty(td);foreach(int i in new[]{0,1,3}){var l=layers[i];l.diffuseRemapMax=i==0?new Vector4(.74f,.78f,.69f,1):i==1?new Vector4(.72f,.69f,.64f,1):new Vector4(.77f,.75f,.69f,1);l.normalScale=i==3?1.15f:1.05f;EditorUtility.SetDirty(l);}
 var grassMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/HDRP/Materials/Forest fine grass cards.mat");if(grassMat){grassMat.SetColor("_BaseColor",new Color(.38f,.56f,.27f));grassMat.SetFloat("_Smoothness",.18f);grassMat.SetFloat("_NormalScale",.46f);grassMat.SetFloat("_EnableGeometricSpecularAA",1);HDMaterial.ValidateMaterial(grassMat);EditorUtility.SetDirty(grassMat);}
 var sun=GameObject.Find("Directional Light").GetComponent<Light>();Debug.Log("NINE south old sun="+sun.intensity);sun.intensity*=.82f;EditorUtility.SetDirty(sun);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("NINE PASS 6 south ground pixels="+changed);EditorApplication.Exit(0);}
}
