using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class HdrpNineArchitecturePass{
 const string R="Assets/_Project/HDRP/";const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static Material Clone(Material src,string name){var path=R+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(src);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(src);return m;}
 public static void Run(){var scene=EditorSceneManager.OpenScene(Scene);var rock=AssetDatabase.LoadAssetAtPath<Material>(R+"Materials/Cliff natural schist HDRP.mat");var stone=Clone(rock,"Gallery limestone natural surface");stone.SetColor("_BaseColor",new Color(.89f,.88f,.80f));stone.SetFloat("_TexWorldScale",1.3f);stone.SetFloat("_NormalScale",.94f);stone.SetFloat("_SmoothnessRemapMax",.26f);stone.SetFloat("_DetailNormalScale",.18f);HDMaterial.ValidateMaterial(stone);EditorUtility.SetDirty(stone);
 int count=0;foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)){if(!r.enabled)continue;if(r.name=="Carved grey limestone"){r.sharedMaterial=stone;EditorUtility.SetDirty(r);count++;}else if(r.name=="East"||r.name=="West"||r.name=="Blasted East abutment"||r.name=="Blasted West abutment"){var orig=r.sharedMaterial;var m=Clone(orig,orig.name+" limestone surface");m.SetColor("_BaseColor",new Color(.82f,.83f,.8f));m.SetFloat("_Smoothness",.23f);m.SetFloat("_Metallic",0);m.SetFloat("_NormalScale",1.13f);m.SetFloat("_EnableGeometricSpecularAA",1);m.SetFloat("_SpecularAAScreenSpaceVariance",.15f);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);r.sharedMaterial=m;EditorUtility.SetDirty(r);count++;}}
 // The recording shelter remains the small, human-scale landmark. Preserve high and low LOD texture alignment.
 var hut=GameObject.Find("Chapter1 StoneHut");if(hut)foreach(var r in hut.GetComponentsInChildren<MeshRenderer>(true)){var a=r.sharedMaterials;for(int i=0;i<a.Length;i++){var src=a[i];if(!src||!src.name.StartsWith("Hut HDRP"))continue;var m=Clone(src,src.name+" natural finish");m.SetColor("_BaseColor",new Color(.83f,.85f,.81f));m.SetFloat("_NormalScale",1.15f);m.SetFloat("_SmoothnessRemapMax",.24f);m.SetFloat("_Smoothness",.23f);m.SetFloat("_Metallic",0);m.SetFloat("_EnableGeometricSpecularAA",1);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);a[i]=m;count++;}r.sharedMaterials=a;EditorUtility.SetDirty(r);}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("NINE PASS 3 architectural updates="+count);EditorApplication.Exit(0);}
}
