using System;
using System.Linq;
using RPG.Core;
using RPG.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChapterOneTravelSetup
{
    private const string Forest = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    private const string Town = "Assets/_Project/Scenes/Maps/Town.unity";
    private const string Arrival = "Road from the previous map";

    public static void Run()
    {
        var forest = EditorSceneManager.OpenScene(Forest);
        var spawner = FindSpawner();
        var terrain = Terrain.activeTerrain;
        Vector3 Ground(float z)
        {
            var p = new Vector3(128, 0, z);
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y + 1.04f;
            return p;
        }
        var legacy = GameObject.Find("North trail to town");
        if (legacy) legacy.SetActive(false);
        PlacePortal("South road to town", Ground(10), SceneLoader.Town);
        PlaceArrival(spawner, Ground(15), 0);
        Save(forest);

        var town = EditorSceneManager.OpenScene(Town);
        spawner = FindSpawner();
        Vector3 spawn = spawner.player.position;
        PlacePortal("Road to Ancient Forest", spawn + Vector3.right * 4, SceneLoader.NorthGate);
        PlaceArrival(spawner, spawn, 90);
        Save(town);
        EditorSceneManager.OpenScene(Forest);
    }

    private static PlayerSpawner FindSpawner()
    {
        var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerSpawner>();
        if (!spawner || !spawner.player) throw new InvalidOperationException("Expected configured PlayerSpawner");
        return spawner;
    }

    private static void PlacePortal(string name, Vector3 position, string destination)
    {
        var portalObject = GameObject.Find(name);
        if (!portalObject) portalObject = new GameObject(name);
        portalObject.transform.position = position;
        var portal = portalObject.GetComponent<ScenePortal>();
        if (!portal) portal = portalObject.AddComponent<ScenePortal>();
        var box = portal.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(8, 4, 1.5f);
        if (destination == SceneLoader.NorthGate)
            portal.transform.rotation = Quaternion.Euler(0, 90, 0);
        var body = portalObject.GetComponent<Rigidbody>();
        if (!body) body = portalObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        portal.targetScene = destination;
        portal.useDestinationSpawn = true;
        portal.destinationArrival = Arrival;
    }

    private static void PlaceArrival(PlayerSpawner spawner, Vector3 position, float yaw)
    {
        var marker = spawner.portalArrival ? spawner.portalArrival.gameObject : new GameObject(Arrival);
        marker.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        spawner.portalArrival = marker.transform;
    }

    private static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + scene.path);
    }
}

