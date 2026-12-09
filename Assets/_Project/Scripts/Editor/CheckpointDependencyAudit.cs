using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class CheckpointDependencyAudit
{
    public static void Run()
    {
        var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        var extra=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}).Concat(AssetDatabase.FindAssets("t:Scene",new[]{"Assets/_Project/Scenes/ArtTests","Assets/_Project/Scenes/Maps/AncientForest"})).Select(AssetDatabase.GUIDToAssetPath).Concat(AssetDatabase.GetAllAssetPaths().Where(p=>p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p))); var deps=AssetDatabase.GetDependencies(scenes.Concat(extra).Distinct().ToArray(),true).Where(p=>p.StartsWith("Assets/")).Distinct().OrderBy(p=>p).ToArray();
        var outPath=Path.Combine(Application.dataPath,"../../GiteeReady-dependencies.txt");
        File.WriteAllLines(outPath,deps);
        Debug.Log($"CHECKPOINT enabled scenes={scenes.Length} dependency assets={deps.Length}");
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        int missing=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        Debug.Log($"CHECKPOINT scene={scene.path} missing scripts={missing} player={GameObject.Find("TestPlayer")!=null} terrain={Terrain.activeTerrain!=null}");
        EditorApplication.Exit(missing==0?0:2);
    }
}


