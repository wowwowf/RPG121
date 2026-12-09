using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.HighDefinition;
public static class HdrpForestFramingPass
{
 const string Root="Assets/_Project/HDRP";
 const string Field="Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork";
 static void Fill(string name,Vector3 position,Vector3 target,float intensity,float range,float angle,Color color){
   var g=GameObject.Find(name);if(!g)g=new GameObject(name);g.transform.position=position;g.transform.rotation=Quaternion.LookRotation(target-position);
   var l=g.GetComponent<Light>();if(!l)l=g.AddComponent<Light>();if(!g.GetComponent<HDAdditionalLightData>())g.AddComponent<HDAdditionalLightData>();
   l.type=LightType.Spot;l.intensity=intensity;l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.55f;l.color=color;l.shadows=LightShadows.Soft;
 }
 public static void Run(){
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
   var terrain=Terrain.activeTerrain;
   var holder=GameObject.Find("Forest route framing clusters");if(holder)Object.DestroyImmediate(holder);holder=new GameObject("Forest route framing clusters");
   var rng=new System.Random(70184);float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
   for(int i=0;i<155;i++){
     bool north=i>=95;float z=north?R(139,176):R(12,95);float x=128+(i%2==0?-1:1)*R(north?4.5f:5.3f,north?11f:18f);
     if(north&&z>141&&z<151)continue;
     if(north&&z>165&&x<125)continue;
     var terrainHeight=HdrpSouthGroundPass.Surface(terrain,x,z);
     var ray=new Ray(new Vector3(x,terrainHeight+3,z),Vector3.down);
     if(Physics.Raycast(ray,out var hit,5)&&!(hit.collider is TerrainCollider))continue;
     string model,mat;float size;
     if(i%6==0){model=Field+"/dead_tree_trunk_02_0.fbx";mat="016_dead_tree_trunk_02";size=R(.45f,.75f);}
     else if(i%4==0){model="Assets/_Project/Scenes/Maps/NorthGateSanctum/Scans/rock_moss_set_01_"+(i%6)+".fbx";mat="002_NorthGate_Scanned ruin assets";size=R(.55f,1.25f);}
     else {model=Field+"/fern_02_"+(i%4)+".fbx";mat="007_Scanned fern fronds";size=R(.5f,.88f);}
     HdrpSouthGroundPass.Place(holder.transform,terrain,model,mat,x,z,size,R(0,360));
   }
   // Gentle path-side bounce inside the dark arch; direct sunlight remains north of the divide.
   float y=HdrpSouthGroundPass.Surface(terrain,128,146);
   Fill("Alder inner root bounce",new Vector3(128,y+3.4f,151),new Vector3(128,y+1.2f,143),420,13,105,new Color(.48f,.66f,.82f));
   float y2=HdrpSouthGroundPass.Surface(terrain,128,160);
   Fill("North trail exit bounce",new Vector3(130,y2+4,163),new Vector3(128,y2+.3f,153),280,17,85,new Color(.56f,.73f,.87f));
   var matA=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/058_Close range alder.mat");
   if(matA){matA.SetFloat("_NormalScale",1);matA.SetFloat("_SmoothnessRemapMax",.28f);matA.SetColor("_BaseColor",new Color(.86f,.81f,.70f));HDMaterial.ValidateMaterial(matA);EditorUtility.SetDirty(matA);}
   Debug.Log("FOREST FRAMING props="+holder.transform.childCount);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
}
