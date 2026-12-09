using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NorthBankReviewPass
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Map = "Assets/_Project/Scenes/Maps/NorthGateSanctum/";
    static GameObject[] objects;
    static GameObject Find(string name) => objects.FirstOrDefault(o => o.name == name);
    static void Active(string name, bool active)
    {
        foreach (var o in objects.Where(o => o.name == name))
        {
            o.SetActive(active);
            Debug.Log($"NORTH REVIEW active {o.name}={active}");
        }
    }

    static void Light(string name, float power, float range = 0)
    {
        var go = Find(name);
        if (!go) return;
        var light = go.GetComponent<Light>();
        if (!light) return;
        light.intensity = power;
        if (range > 0) light.range = range;
    }

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        objects = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToArray();

        // Restore the tested landmark and keep both rejected rock meshes out of the map.
        Active("North Gate - Tripo landmarks", true);
        Active("Rock returns beneath eroded ledges", false);
        Active("coastal_cliff_02_0", false);
        Active("Buttresses of the alder", false);
        Active("Hanging strands under the alder", false);

        var landmark = Find("North Gate - Tripo landmarks");
        if (landmark)
        {
            foreach (var r in landmark.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                Debug.Log($"NORTH REVIEW landmark renderer {r.name} bounds {r.bounds}");
            }
        }

        // Keep the cool north bank, with the warmer light localized south of the bridge.
        Light("Directional Light", .60f);
        var sun = Find("Directional Light");
        if (sun) sun.GetComponent<Light>().color = new Color(.65f,.76f,.84f);
        Light("Warm light on the southern bank", 1.15f, 52f);
        Light("South fill - valley daylight", .32f, 35f);
        Light("Reflected skylight on bridge", 1.05f, 25f);
        Light("Sky bounce on southern approach", 1.65f, 29f);
        Light("Lantern spill across boards", .82f, 10f);
        Light("Canopy break - silver bark", 5.0f, 43f);
        Light("Light around crown", 3.1f);
        Light("Sky break across the exposed roots", 5.2f);
        Light("Cold opening above the passage", 3.25f);
        Light("Raking light on the wet bank", 3.0f);
        Light("Light entering the distant passage", 5.2f);
        Light("Canopy light on schist", 3.6f);
        Light("Opening in canopy", 3.58f);
        Light("Cold rim behind the alder", 0.8f);
        Light("Trunk key from the south west", 1.1f);
        Light("Daylight through the roof crack", 4.4f);
        Light("Chapter1 hut bounce", .65f);
        Light("Chapter1 hut sky bounce", .85f);

        // A four-metre clear lane along the tested route, with side vegetation retained.
        foreach (var go in objects)
        {
            if (!go.activeInHierarchy || !(go.name.StartsWith("AncientForest_Oak") || go.name.StartsWith("AncientForest_ScotsPine"))) continue;
            var pos = go.transform.position;
            if (pos.z < 139f || pos.z > 183f || Mathf.Abs(pos.x - 128f) > 4f) continue;
            go.SetActive(false);
            Debug.Log($"NORTH REVIEW clear tree {go.name} at {pos}");
        }

        // Temper the artificial stone-joint contrast; the model already has physical masonry.
        var hut = Find("Chapter1 StoneHut");
        if (hut)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(Map + "Chapter1/Chapter1 rubble.mat");
            if (source)
            {
                var path = Map + "Chapter1/North review limestone.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(source);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = source.shader; mat.CopyPropertiesFromMaterial(source); mat.SetFloat("_AO", .40f);
                mat.SetFloat("_Tone", .68f); mat.SetFloat("_BumpScale", .7f);
                mat.SetFloat("_Wet", .08f);
                mat.SetColor("_Color", new Color(.88f,.86f,.81f));
                EditorUtility.SetDirty(mat);
                foreach (var r in hut.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mat;
            }
        }

        // A restrained, directional key gives the landmark visible bark and an arch silhouette.
        var key = Find("North review - alder key") ?? new GameObject("North review - alder key");
        key.transform.position = new Vector3(111f,36f,123f);
        key.transform.LookAt(new Vector3(128f,30f,151f));
        var k = key.GetComponent<Light>(); if (!k) k = key.AddComponent<Light>();
        k.type = LightType.Spot; k.color = new Color(.72f,.83f,.93f);
        k.intensity = 4.2f; k.range = 61f; k.spotAngle = 57f;
        k.innerSpotAngle = 30f; k.shadows = LightShadows.Soft;
        k.renderMode = LightRenderMode.ForcePixel;

        // Paint a broad feathered transition around the north route, including beneath the mesh rim.
        var terrain = Terrain.activeTerrain;
        var terrainPath = Map + "Chapter1/North review terrain.asset";
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if (!data)
        {
            data = UnityEngine.Object.Instantiate(terrain.terrainData);
            AssetDatabase.CreateAsset(data, terrainPath);
        }
        terrain.terrainData = data;
        terrain.GetComponent<TerrainCollider>().terrainData = data;
        int width = data.alphamapWidth, height = data.alphamapHeight;
        var alpha = data.GetAlphamaps(0,0,width,height);
        var origin = terrain.transform.position;
        if (data.alphamapLayers >= 6)
        {
            for (int y=0;y<height;y++)
            for (int x=0;x<width;x++)
            {
                float wx=origin.x+x/(float)(width-1)*data.size.x;
                float wz=origin.z+y/(float)(height-1)*data.size.z;
                float noise=Mathf.PerlinNoise(wx*.12f,wz*.12f);
                float side=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,24,Mathf.Abs(wx-128f)+3f*(noise-.5f)));
                float along=Mathf.SmoothStep(0,1,Mathf.InverseLerp(132,145,wz))*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(190,205,wz)));
                float amount=side*along*.8f;
                if(amount<.001f) continue;
                float moss=.32f+noise*.35f, rock=.16f+(1f-noise)*.20f;
                for(int i=0;i<data.alphamapLayers;i++) alpha[y,x,i]*=1f-amount;
                alpha[y,x,1]+=amount*(1f-moss-rock);
                alpha[y,x,2]+=amount*moss;
                alpha[y,x,5]+=amount*rock;
            }
            data.SetAlphamaps(0,0,alpha);
            EditorUtility.SetDirty(data);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("NORTH REVIEW SAVED");
        EditorApplication.Exit(0);
    }
}



