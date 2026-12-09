using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpRouteReliefGrounding{
 const string R="Assets/_Project/HDRP/";
 public static void Run(){var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var now=t.terrainData;var before=AssetDatabase.LoadAssetAtPath<TerrainData>(R+"Forest terrain visual pass.asset");if(now==before)throw new System.Exception("Relief not active");
 float Delta(Vector3 p){float u=(p.x-t.transform.position.x)/now.size.x,v=(p.z-t.transform.position.z)/now.size.z;return now.GetInterpolatedHeight(u,v)-before.GetInterpolatedHeight(u,v);}
 if(!AssetDatabase.IsValidFolder(R+"RouteReliefMeshes"))AssetDatabase.CreateFolder(R.TrimEnd('/'),"RouteReliefMeshes");int meshes=0,verts=0,trees=0;
 foreach(var groupName in new[]{"Forest combined static understory","South scanned grass beds"}){var group=GameObject.Find(groupName);if(!group)continue;foreach(var mf in group.GetComponentsInChildren<MeshFilter>(true)){var source=mf.sharedMesh;if(!source||AssetDatabase.GetAssetPath(source).Contains("RouteReliefMeshes"))continue;var vs=source.vertices;int touched=0;for(int i=0;i<vs.Length;i++){var p=mf.transform.TransformPoint(vs[i]);float d=Delta(p);if(Mathf.Abs(d)<.008f)continue;p.y+=d;vs[i]=mf.transform.InverseTransformPoint(p);touched++;}if(touched==0)continue;var mesh=Object.Instantiate(source);mesh.name=source.name+" terrain conform";mesh.vertices=vs;mesh.RecalculateBounds();var path=R+"RouteReliefMeshes/"+source.name+" conform.asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);mf.sharedMesh=mesh;EditorUtility.SetDirty(mf);meshes++;verts+=touched;}}
 foreach(var groupName in new[]{"Scanned woodland accents","North route high detail woodland","AncientForest_MixedTrees","Chapter1 Seclusion"}){var group=GameObject.Find(groupName);if(!group)continue;foreach(Transform child in group.transform){if(groupName=="Chapter1 Seclusion"&&!child.name.StartsWith("AncientForest_"))continue;float d=Delta(child.position);if(Mathf.Abs(d)<.03f)continue;child.position+=Vector3.up*d;EditorUtility.SetDirty(child);trees++;}}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log($"RELIEF GROUNDING {meshes} mesh tiles, {verts} affected vertices, {trees} tree anchors");EditorApplication.Exit(0);}
}
