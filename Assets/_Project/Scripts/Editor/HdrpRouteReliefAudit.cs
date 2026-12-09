using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class HdrpRouteReliefAudit{public static void Run(){EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");var t=Terrain.activeTerrain;var d=t.terrainData;Debug.Log($"RELIEF terrain {t.transform.position} size={d.size} hres={d.heightmapResolution} alpha={d.alphamapWidth}x{d.alphamapHeight}");foreach(float z in new[]{20f,35,50,65,80,95,112,120,128,136,142,150,158,166,174,182,190,198,206}){Debug.Log("RELIEF z="+z+" "+string.Join(" | ",new[]{112f,116,120,124,128,132,136,140,144}.Select(x=>x+":"+(t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y).ToString("F2"))));}EditorApplication.Exit(0);}}
