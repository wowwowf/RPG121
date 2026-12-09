using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class HdrpHutLightingPass
{
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        var hut=GameObject.Find("Chapter1 StoneHut");
        var go=GameObject.Find("Hut cool reflected daylight");
        if(!go)go=new GameObject("Hut cool reflected daylight");
        go.transform.position=hut.transform.TransformPoint(new Vector3(-4f,5.5f,5.7f));
        go.transform.rotation=Quaternion.LookRotation(hut.transform.TransformPoint(new Vector3(0,1.7f,2.8f))-go.transform.position);
        var l=go.GetComponent<Light>();if(!l)l=go.AddComponent<Light>();
        if(!go.GetComponent<HDAdditionalLightData>())go.AddComponent<HDAdditionalLightData>();
        l.type=LightType.Spot;l.color=new Color(.69f,.83f,1f);l.intensity=1400;l.range=15;l.spotAngle=72;l.innerSpotAngle=36;l.shadows=LightShadows.Soft;
        var fill=GameObject.Find("North arrival reflected light");
        if(!fill)fill=new GameObject("North arrival reflected light");
        fill.transform.position=hut.transform.TransformPoint(new Vector3(3.7f,3.6f,8f));
        fill.transform.rotation=Quaternion.LookRotation(hut.transform.TransformPoint(new Vector3(1f,.7f,5.7f))-fill.transform.position);
        var fl=fill.GetComponent<Light>();if(!fl)fl=fill.AddComponent<Light>();
        if(!fill.GetComponent<HDAdditionalLightData>())fill.AddComponent<HDAdditionalLightData>();
        fl.type=LightType.Spot;fl.color=new Color(.55f,.75f,.84f);fl.intensity=650;fl.range=12;fl.spotAngle=95;fl.innerSpotAngle=55;fl.shadows=LightShadows.Soft;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("HUT LIGHT PASS complete");EditorApplication.Exit(0);
    }
}
