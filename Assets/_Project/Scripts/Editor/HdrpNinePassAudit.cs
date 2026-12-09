using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpNinePassAudit{
 public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)){var b=r.bounds;if(b.center.z<132||b.center.z>216||b.size.magnitude<8)continue;var mf=r.GetComponent<MeshFilter>();Debug.Log($"NINE {r.name} parent={r.transform.parent?.name} bounds={b} mesh={mf?.sharedMesh?.name} tris={mf?.sharedMesh?.triangles.Length/3} mat={string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null"))}");}EditorApplication.Exit(0);}
}
