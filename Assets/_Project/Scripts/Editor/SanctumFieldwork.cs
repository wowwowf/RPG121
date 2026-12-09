using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using U=UnityEngine.Object;

// Author the fieldwork pass on the prepared editable scene in the study project.
public static class SanctumFieldwork {
 const string Map="Assets/_Project/Scenes/Maps/NorthGateSanctum/";
 const string Dir=Map+"Fieldwork/";
 const string Scene=Map+"NorthGate_Sanctum.unity";
 static Transform parent;
 static System.Random rng;
 static Terrain land;
 static float R(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
 static Vector3 Ground(float x,float z,float lift=0)=>new Vector3(x,land.SampleHeight(new Vector3(x,0,z))+land.transform.position.y+lift,z);
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var colour);return colour;}
 static T Asset<T>(string p) where T:U=>AssetDatabase.LoadAssetAtPath<T>(p);
 static Material Mat(string name,string shader){
  var mat=Asset<Material>(Dir+name+".mat");
  if(!mat){mat=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(mat,Dir+name+".mat");}
  else mat.shader=Shader.Find(shader);
  EditorUtility.SetDirty(mat);return mat;
 }
 static Texture2D Tex(string id,string map){
  string p=Dir+id+"_"+map+"_2k.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(p);
  bool normal=map=="nor_gl",srgb=map=="diff";
  if(!importer)throw new FileNotFoundException(p);
  if(importer.anisoLevel!=8||importer.sRGBTexture!=srgb||normal&&importer.textureType!=TextureImporterType.NormalMap){
   if(normal)importer.textureType=TextureImporterType.NormalMap;
   importer.sRGBTexture=srgb;importer.anisoLevel=8;importer.SaveAndReimport();
  }
  return Asset<Texture2D>(p);
 }
 static Material Pbr(string id,string tint,float wet){
  var m=Mat(id,"NorthGate/Scanned ruin assets");m.SetTexture("_MainTex",Tex(id,"diff"));m.SetTexture("_BumpMap",Tex(id,"nor_gl"));m.SetTexture("_Mask",Tex(id,"arm"));m.SetColor("_Tint",C(tint));m.SetFloat("_Wet",wet);return m;
 }
 static GameObject Place(string folder,string id,int variant,Material m,Vector3 bottom,float size,Quaternion rotation,bool useHeight,bool collides){
  var pre=Asset<GameObject>(folder+id+"_"+variant+".fbx");
  var anchor=new GameObject(id);anchor.transform.SetParent(parent);var obj=(GameObject)PrefabUtility.InstantiatePrefab(pre,anchor.transform);
  var r=obj.GetComponentInChildren<MeshRenderer>();var bound=r.bounds;var centre=bound.center-Vector3.up*bound.extents.y;
  float scale=size/(useHeight?bound.size.y:Mathf.Max(bound.size.x,bound.size.z));anchor.transform.localScale=Vector3.one*scale;anchor.transform.SetPositionAndRotation(bottom-rotation*(centre*scale),rotation);
  r.sharedMaterial=m;if(collides)r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
  return anchor;
 }
 static void LightAt(string name,Vector3 location,Vector3 target,string tint,float intensity,float angle,float reach,bool shadows){
  var g=new GameObject(name);g.transform.SetParent(parent);g.transform.position=location;g.transform.LookAt(target);var l=g.AddComponent<Light>();
  l.type=LightType.Spot;l.color=C(tint);l.intensity=intensity;l.range=reach;l.spotAngle=angle;l.innerSpotAngle=angle*.62f;l.renderMode=LightRenderMode.ForcePixel;
  if(shadows){l.shadows=LightShadows.Soft;l.shadowBias=.018f;l.shadowNormalBias=.14f;}
 }
 static void Surface(){
  var masonry=Mat("Quarried and fractured masonry","NorthGate/Weathered gallery masonry");
  masonry.SetTexture("_MainTex",Tex("castle_brick_broken_06","diff"));masonry.SetTexture("_NormalMap",Tex("castle_brick_broken_06","nor_gl"));masonry.SetTexture("_ARM",Tex("castle_brick_broken_06","arm"));
  masonry.SetTexture("_Moss",Asset<Texture2D>("Assets/_Project/Scenes/Maps/NorthGateUnderstory/Moss hummocks.jpg"));
  masonry.SetFloat("_Scale",2.65f);masonry.SetColor("_Color",C("B7BEBE"));
  GameObject.Find("Carved grey limestone").GetComponent<MeshRenderer>().sharedMaterial=masonry;
  var ground=GameObject.Find("Rainwashed moss and leaf litter").GetComponent<MeshRenderer>();
  var floor=Mat("Soaked leaf litter","NorthGate/Forest floor after rain");floor.CopyPropertiesFromMaterial(ground.sharedMaterial);floor.SetTexture("_Soil",Tex("leaves_forest_ground","diff"));floor.SetTexture("_SoilN",Tex("leaves_forest_ground","nor_gl"));ground.sharedMaterial=floor;
  // Where the slope rises above the route, embed fractured scanned rock at its actual incline.
  var stone=Asset<Material>(Map+"rock_moss_set_01.mat");
  for(int i=0;i<28;i++){float z=R(169,204),side=i%3==0?-1:1,x=128+side*R(4.1f,8.2f),size=R(.4f,1.35f);
   var n=land.terrainData.GetInterpolatedNormal(x/land.terrainData.size.x,z/land.terrainData.size.z);
   Place(Map+"Scans/","rock_moss_set_01",i%6,stone,Ground(x,z,-size*.25f),size,Quaternion.FromToRotation(Vector3.up,n)*Quaternion.Euler(0,R(0,360),0),false,false);}
 }
 static void Relics(){
  var existing=GameObject.Find("Veined alabaster");existing.SetActive(false);
  // The photographed statue has its own base. Seat it into the old stone plinth.
  var marble=Mat("Rained limestone","NorthGate/Weathered carving");marble.SetTexture("_MainTex",Tex("gothic_statue","diff"));marble.SetTexture("_Mask",Tex("gothic_statue","arm"));marble.SetTexture("_BumpMap",Tex("gothic_statue","nor_gl"));
  var item=Place(Dir,"gothic_statue",0,marble,Ground(132.5f,185.3f,.49f),3.96f,Quaternion.Euler(0,-14,0),true,true);
  var door=Place(Dir,"large_castle_door",0,Pbr("large_castle_door","D0D3C9",.16f),Ground(134.15f,191.0f,-.52f),4.7f,Quaternion.Euler(0,75,0),true,true);
  foreach(var r in U.FindObjectsByType<MeshRenderer>()){
   var centre=r.bounds.center;
   if(r.name.StartsWith("rock_moss_set_01")&&centre.x>130&&centre.x<134.5f&&centre.z>182&&centre.z<186.3f&&r.bounds.size.y>1f)r.transform.parent.gameObject.SetActive(false);
  }
  foreach(var l in U.FindObjectsByType<Light>()){
   if(l.name=="Sun break on the memorial"||l.name=="Grazing light on carvings"||l.name=="Reflected skylight")l.enabled=false;
  }
  LightAt("Opening in canopy",Ground(128,180,10),item.GetComponentInChildren<Renderer>().bounds.center,"E1E8D8",3.5f,44,22,true);
  LightAt("Light around crown",Ground(138,191,11),Ground(132.65f,185.7f,2.5f),"ABCFE3",2.15f,51,22,true);
  LightAt("Window bounce",Ground(129,187,4.2f),door.GetComponentInChildren<Renderer>().bounds.center,"BACBD5",1.16f,66,17,false);
 }
 static void Understory(){
  var fs=Mat("Scanned fern fronds","NorthGate/Scanned fronds");fs.SetTexture("_MainTex",Tex("fern_02","diff"));fs.SetTexture("_Mask",Tex("fern_02","alpha"));fs.SetTexture("_BumpMap",Tex("fern_02","nor_gl"));fs.SetColor("_Tint",C("91ACA1"));
  foreach(var rend in U.FindObjectsByType<MeshRenderer>()){
   if(rend.name=="Shade sedges")rend.enabled=false;
   if(rend.bounds.center.z<158||rend.bounds.center.z>213)continue;
   if(rend.sharedMaterials.Any(m=>m&&AssetDatabase.GetAssetPath(m).IndexOf("Fern",StringComparison.OrdinalIgnoreCase)>=0))rend.enabled=false;
  }
  for(int bed=0;bed<44;bed++){
   float z=R(158,212),x=128+(bed%3==0?-1:1)*R(2.8f,9);int count=3+bed%5;
   for(int j=0;j<count;j++){float xx=x+R(-1.05f,1.05f),zz=z+R(-1.35f,1.35f);
    float size=R(.66f,1.6f);Place(Dir,"fern_02",(bed+j)%4,fs,Ground(xx,zz,.05f),size,Quaternion.Euler(R(-7,7),R(0,360),R(-8,8)),false,false);}
  }
 }
 static void GroundedRuin(){
  // Cut the unsupported overhead pieces out of this scene's combined mesh. Keep its arch, piers and flagstones.
  var bed=GameObject.Find("Wet schist");var filter=bed.GetComponent<MeshFilter>();var old=filter.sharedMesh;var v=old.vertices;var idx=old.triangles;
  var keep=new List<int>(idx.Length);
  for(int i=0;i<idx.Length;i+=3){var centre=(v[idx[i]]+v[idx[i+1]]+v[idx[i+2]])/3;
   if(centre.y>Ground(centre.x,centre.z).y+8.1f)continue;
   if(centre.x>130.1f&&centre.x<135.2f&&centre.z>182.9f&&centre.z<188.55f)continue;
   keep.Add(idx[i]);keep.Add(idx[i+1]);keep.Add(idx[i+2]);
  }
  var mesh=U.Instantiate(old);mesh.triangles=keep.ToArray();mesh.RecalculateBounds();string p=Dir+"Supported cliff beds.asset";var saved=Asset<Mesh>(p);
  if(saved){EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);U.DestroyImmediate(mesh);}else{AssetDatabase.CreateAsset(mesh,p);saved=mesh;}
  filter.sharedMesh=saved;bed.GetComponent<MeshCollider>().sharedMesh=saved;
  foreach(var t in U.FindObjectsByType<Transform>()){
   if(t.name.StartsWith("Roots on ruined facade")||t.name.StartsWith("Forked roots"))t.gameObject.SetActive(false);
   if(t.name=="coastal_cliff_02 placement"&&t.position.y>Ground(t.position.x,t.position.z).y+5)t.gameObject.SetActive(false);
  }
  var loose=GameObject.Find("Slabs at the forest floor");if(loose)loose.SetActive(false);
  for(int side=0;side<2;side++){
   string id=side==0?"West":"East";string pref="Assets/_Project/Scenes/Maps/NorthGateModels/"+id+"/";
   var go=new GameObject("Blasted "+id+" abutment");go.transform.SetParent(parent);
   go.transform.position=side==0?Ground(120.3f,206.5f,.16f):Ground(135.5f,208.0f,.12f);
   go.transform.localScale=new Vector3(side==0?7.5f:8.3f,8.2f,8.3f);go.transform.rotation=Quaternion.Euler(0,side==0?-20:26,side==0?-5:5);
   var m=Asset<Mesh>(pref+"GroundedModel.asset");go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=Asset<Material>(pref+id+".mat");
   go.AddComponent<MeshCollider>().sharedMesh=Asset<Mesh>(pref+"GroundedCollision.asset");
  }
 }
 static void Bedding(){
  var rockMat=Pbr("coast_land_rocks_02","A4B1B5",.26f);
  var logMat=Pbr("dead_tree_trunk_02","A8AEA2",.19f);
  var source=Asset<GameObject>(Dir+"coast_land_rocks_02_0.fbx");
  var instance=U.Instantiate(source);var mf=instance.GetComponentInChildren<MeshFilter>();var raw=mf.sharedMesh;
  var src=raw.vertices.Select(p=>mf.transform.TransformPoint(p)).ToArray();var box=instance.GetComponentInChildren<Renderer>().bounds;
  var uv=raw.uv;var indices=raw.triangles;U.DestroyImmediate(instance);
  var strips=new[]{new Vector4(123.7f,176.3f,13,82),new Vector4(132.4f,178.4f,9.4f,105),new Vector4(133.5f,189.1f,15.0f,75),new Vector4(121.7f,196.2f,13,68),new Vector4(132.8f,208.4f,11,94),new Vector4(121.4f,212,11.2f,114)};
  for(int k=0;k<strips.Length;k++){
   var strip=strips[k];var rot=Quaternion.Euler(0,strip.w,0);float scale=strip.z/Mathf.Max(box.size.x,box.size.z);var vertices=new Vector3[src.Length];
   for(int i=0;i<src.Length;i++){
    var d=src[i]-box.center;var planar=rot*(new Vector3(d.x,0,d.z)*scale);
    float x=strip.x+planar.x,z=strip.y+planar.z;
    float local=(src[i].y-box.min.y)*scale;
    float contact=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.95f,2.75f,Mathf.Abs(x-128)));
    vertices[i]=Ground(x,z,Mathf.Lerp(-.15f,local*.64f-.22f,contact));
   }
   var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
   string path=Dir+"Rock bank "+k+".asset";var old=Asset<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);U.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(old);}else{AssetDatabase.CreateAsset(mesh,path);}
   var obj=new GameObject("Exposed rock at stream bank");obj.transform.SetParent(parent);obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=rockMat;
   obj.AddComponent<MeshCollider>().sharedMesh=mesh;
  }
  Place(Dir,"dead_tree_trunk_02",0,logMat,Ground(134.7f,189.2f,-.29f),8.9f,Quaternion.Euler(11,-62,22),false,true);
  Place(Dir,"dead_tree_trunk_02",0,logMat,Ground(122.3f,180.8f,-.22f),5.8f,Quaternion.Euler(-5,78,-7),false,true);
  var marsh=Mat("Creek bed reflections","NorthGate/Runoff reflection");
  var seep=GameObject.Find("Shallow water in worn depressions");seep.GetComponent<MeshRenderer>().sharedMaterial=marsh;
 }
 static Mesh StoreMesh(string name,Mesh mesh){
  string p=Dir+name+".asset";var existing=Asset<Mesh>(p);if(!existing){AssetDatabase.CreateAsset(mesh,p);return mesh;}
  EditorUtility.CopySerialized(mesh,existing);EditorUtility.SetDirty(existing);U.DestroyImmediate(mesh);return existing;
 }
 static void MemorialBase(){
  var basePoint=Ground(132.5f,185.3f,.49f);
  var points=new List<Vector3>();var triangles=new List<int>();
  float[] heights={-3.0f,-.22f,-.16f,-.085f,-.025f,0};float[] radii={1.54f,1.54f,1.65f,1.65f,1.56f,1.50f};
  const int n=12;
  for(int h=0;h<heights.Length;h++)for(int k=0;k<n;k++){
   float a=k*2*Mathf.PI/n+.15f,rad=radii[h]*(.98f+.026f*Mathf.Sin(k*5.7f));
   points.Add(basePoint+new Vector3(Mathf.Cos(a)*rad,heights[h],Mathf.Sin(a)*rad*.87f));
   if(h>0){int low=(h-1)*n+k,adj=(h-1)*n+(k+1)%n;triangles.AddRange(new[]{low,low+n,adj,adj,low+n,adj+n});}
  }
  int top=points.Count;points.Add(basePoint);for(int k=0;k<n;k++)triangles.AddRange(new[]{top,(heights.Length-1)*n+(k+1)%n,(heights.Length-1)*n+k});
  var mesh=new Mesh();mesh.SetVertices(points);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  var g=new GameObject("Limestone memorial footing");g.transform.SetParent(parent);
  g.AddComponent<MeshFilter>().sharedMesh=StoreMesh("Memorial footing",mesh);g.AddComponent<MeshRenderer>().sharedMaterial=Asset<Material>("Assets/_Project/Scenes/Maps/NorthGateFinal/Old dressed stone.mat");
  g.AddComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh;
 }
 static void Roots(){
  var bark=Pbr("bark_willow","ACBDB1",.25f);var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
  Vector3 foot=Ground(133.1f,187.7f,-.67f);
  Action<Vector3[],float,float> root=(knots,rad,seed)=>{
   const int steps=72,around=18;int first=v.Count;Vector3 prev=foot+knots[0],axis=Vector3.right;float length=0;
   for(int j=0;j<=steps;j++){
    float t=j/(float)steps,parameter=Mathf.Min(t*(knots.Length-1),knots.Length-1.0001f);int k=(int)parameter;float u=parameter-k;
    Vector3 a=knots[Mathf.Max(0,k-1)],b=knots[k],c=knots[k+1],d=knots[Mathf.Min(knots.Length-1,k+2)];
    Vector3 loc=foot+.5f*(2*b+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u);
    Vector3 tangent=(.5f*((-a+c)+2*(2*a-5*b+4*c-d)*u+3*(-a+3*b-3*c+d)*u*u)).normalized;
    axis=Vector3.ProjectOnPlane(axis,tangent).normalized;if(axis.sqrMagnitude<.5f)axis=Vector3.Cross(Vector3.forward,tangent).normalized;
    Vector3 cross=Vector3.Cross(tangent,axis);length+=Vector3.Distance(prev,loc);prev=loc;
    for(int i=0;i<=around;i++){float angle=i*2*Mathf.PI/around;float r=rad*Mathf.Lerp(1.25f,.09f,Mathf.Pow(t,.82f))*(1+.14f*Mathf.Sin(angle*5+seed+t*5)+.065f*Mathf.Cos(angle*9-t*3));
     v.Add(loc+(axis*Mathf.Cos(angle)+cross*Mathf.Sin(angle))*r);uv.Add(new Vector2(i/(float)around*Mathf.Max(.6f,rad*3),length*.56f));
     if(j<steps&&i<around){int h=first+j*(around+1)+i;tris.AddRange(new[]{h,h+1,h+around+1,h+1,h+around+2,h+around+1});}
    }
   }
  };
  Vector3[] trunk={new Vector3(2.9f,-.65f,-1.2f),new Vector3(1.12f,1.6f,.2f),new Vector3(1.7f,4.15f,-.1f),new Vector3(.2f,6,.1f),new Vector3(.6f,8.3f,.5f),new Vector3(2.7f,10.3f,1.9f),new Vector3(3.4f,12.7f,2.2f)};
  root(trunk,.72f,.55f);
  root(new[]{new Vector3(-2.9f,-.4f,-1.3f),new Vector3(-1.6f,.95f,-.4f),new Vector3(.6f,2.15f,.1f),new Vector3(1.9f,3.6f,.45f),new Vector3(1.2f,5.15f,.65f),new Vector3(-1.12f,7.1f,.9f),new Vector3(-.82f,9.15f,1.1f),new Vector3(-2.3f,11.1f,2.6f)},.57f,2.1f);
  root(new[]{trunk[2],new Vector3(3.4f,5.5f,1.0f),new Vector3(5.3f,6.24f,1.7f),new Vector3(6.5f,8.2f,2.6f),new Vector3(8.3f,8.88f,3.3f)},.33f,4);
  root(new[]{trunk[3],new Vector3(-.5f,7.8f,-.3f),new Vector3(-2.2f,8.65f,0),new Vector3(-3.4f,10.42f,1.4f),new Vector3(-3.6f,12.1f,2.4f)},.34f,6);
  root(new[]{trunk[4],new Vector3(1.5f,9.1f,-1),new Vector3(1.95f,11.2f,-.7f),new Vector3(1.1f,13.4f,1),new Vector3(2.2f,15.35f,3)},.25f,3);
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
  var obj=new GameObject("Willow growing through the gallery");obj.transform.SetParent(parent);obj.AddComponent<MeshFilter>().sharedMesh=StoreMesh("Twisted willow roots",mesh);obj.AddComponent<MeshRenderer>().sharedMaterial=bark;
 }
 static void AtmosphereGrid(){
  var volume=Camera.main.gameObject.AddComponent<ForestLightVolume>();volume.corner=new Vector3(113,17,159);volume.extent=new Vector3(32,30,61);
  volume.shader=Shader.Find("Hidden/NorthGate/Light through forest canopy");
  const int nx=48,ny=38,nz=83;var field=new Texture3D(nx,ny,nz,TextureFormat.RGBA32,false);
  field.wrapMode=TextureWrapMode.Clamp;field.filterMode=FilterMode.Trilinear;var colours=new Color32[nx*ny*nz];
  Physics.SyncTransforms();var lightDir=new Vector3(-.46f,1,.26f).normalized;
  for(int k=0;k<nz;k++)for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
   var pt=volume.corner+Vector3.Scale(volume.extent,new Vector3((i+.5f)/nx,(j+.5f)/ny,(k+.5f)/nz));
   float ht=pt.y-21.5f;float x=pt.x+.46f*ht,z=pt.z-.26f*ht;
   float hero=Mathf.Exp(-((x-132)*(x-132)/5.1f+(z-186)*(z-186)/10.8f));
   float gate=Mathf.Exp(-((x-126)*(x-126)/12+(z-205)*(z-205)/20));
   float narrow=Mathf.Exp(-((x-130)*(x-130)/1.0f+(z-180)*(z-180)/8));
   float edge=Mathf.Clamp01(Mathf.Min(Mathf.Min(i,nx-1-i)/3f,Mathf.Min(k,nz-1-k)/5f));
   float occlusion=Physics.Raycast(pt,lightDir,32,~0,QueryTriggerInteraction.Ignore) ? .19f : 1f;
   float canopy=.65f+.35f*Mathf.PerlinNoise(x*.32f,z*.42f);
   var c=(new Color(.83f,.88f,.70f)*hero+new Color(.13f,.52f,.83f)*gate+new Color(.40f,.68f,.74f)*narrow)*canopy*occlusion;
   c.a=edge*Mathf.Clamp01(.12f+.69f*hero+.73f*gate+.30f*narrow);colours[i+nx*(j+ny*k)]=c;
  }
  field.SetPixels32(colours);field.Apply(false,false);var path=Dir+"Baked canopy scattering.asset";var old=Asset<Texture3D>(path);
  if(old){EditorUtility.CopySerialized(field,old);EditorUtility.SetDirty(old);U.DestroyImmediate(field);volume.scattering=old;}
  else{AssetDatabase.CreateAsset(field,path);volume.scattering=field;}
 }
 static void Atmosphere(){
  string path=Dir+"Forest cave.hdr";var sky=Mat("Forest cave skylight","Skybox/Panoramic");sky.SetTexture("_MainTex",Asset<Texture2D>(path));sky.SetColor("_Tint",C("7C909E"));sky.SetFloat("_Exposure",.78f);sky.SetFloat("_Rotation",134);
  RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("91AAC0");RenderSettings.ambientEquatorColor=C("64756F");RenderSettings.ambientGroundColor=C("3B4640");
  RenderSettings.reflectionIntensity=1.04f;
  var probe=U.FindAnyObjectByType<ReflectionProbe>();if(probe){probe.resolution=256;probe.intensity=.94f;}
  var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=.64f;sun.shadowStrength=.88f;sun.shadowBias=.022f;
  Camera.main.GetComponent<NorthGateForestFinish>().finish=Mat("Canopy photographic response","Hidden/NorthGate/Canopy lens");
  var cam=Camera.main;cam.fieldOfView=53;cam.transform.rotation=Quaternion.Euler(1,10,0);
  var orbit=new SerializedObject(cam.GetComponent<RPG.Core.CameraOrbit>());orbit.FindProperty("pitch").floatValue=1.0f;orbit.FindProperty("distance").floatValue=4.3f;orbit.ApplyModifiedPropertiesWithoutUndo();
 }
 public static void Run(){
  try{
   var project=Path.GetDirectoryName(Application.dataPath);
   if(!project.Replace('\\','/').EndsWith("/work/BridgeStudy"))throw new InvalidOperationException("Work copy required");
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   File.Copy(Path.Combine(project,"../entry-baseline.unity"),Path.Combine(project,Scene),true);AssetDatabase.ImportAsset(Scene,ImportAssetOptions.ForceUpdate);
   var scene=EditorSceneManager.OpenScene(Scene);land=Terrain.activeTerrain;rng=new System.Random(1311);parent=new GameObject("Fieldwork - northern gallery").transform;
   GroundedRuin();Surface();Bedding();MemorialBase();Roots();Relics();Understory();Atmosphere();AtmosphereGrid();EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
   if(!EditorSceneManager.SaveScene(scene))throw new IOException(Scene);EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
 }
}
