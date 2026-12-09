using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Linq;
public static class HdrpRouteShadowCachePass{
 public static void Run(){var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");int casters=0,lights=0;foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)){if(!r.enabled||r.shadowCastingMode==ShadowCastingMode.Off||r.GetComponentInParent<LODGroup>()||r.GetComponentInParent<Animator>()||r.GetComponentInParent<Rigidbody>())continue;string n=r.name.ToLowerInvariant();if(n.Contains("flame")||n.Contains("pollen")||n.Contains("water")||n.Contains("grass")||n.Contains("foliage")||n.Contains("fern")||n.Contains("player"))continue;if(r.bounds.center.z<130||r.bounds.center.z>220)continue;r.staticShadowCaster=true;EditorUtility.SetDirty(r);casters++;}
 foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)){if(l.type!=LightType.Spot||l.shadows==LightShadows.None||l.transform.position.z<135||l.transform.position.z>220||l.GetComponentInParent<Animator>()||l.GetComponentInParent<Rigidbody>())continue;string n=l.name.ToLowerInvariant();if(!n.Contains("reflected")&&!n.Contains("bounce")&&!n.Contains("fill"))continue;if(n.Contains("lantern")||n.Contains("flame"))continue;var hd=l.GetComponent<HDAdditionalLightData>();if(!hd)continue;hd.shadowUpdateMode=ShadowUpdateMode.OnEnable;hd.alwaysDrawDynamicShadows=true;EditorUtility.SetDirty(hd);Debug.Log("ROUTE SHADOW CACHE "+l.name);lights++;}
 var pipe=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>("Assets/_Project/HDRP/Pipeline.asset");var s=pipe.currentPlatformRenderPipelineSettings;var sh=s.hdShadowInitParams;sh.cachedPunctualLightShadowAtlas=4096;s.hdShadowInitParams=sh;pipe.currentPlatformRenderPipelineSettings=s;EditorUtility.SetDirty(pipe);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log($"ROUTE CACHE {lights} fixed lights and {casters} static mesh casters, dynamic shadows preserved");EditorApplication.Exit(0);}
}
