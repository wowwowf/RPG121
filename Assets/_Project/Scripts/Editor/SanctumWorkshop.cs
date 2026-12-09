using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using U=UnityEngine.Object;

[InitializeOnLoad]
public static class SanctumWorkshop {
 const string Maps="Assets/_Project/Scenes/Maps/";
 const string Old=Maps+"NorthGateFinal/";
 const string Dir=Maps+"NorthGateSanctum/";
 const string Source=Old+"NorthGate_ForestRuin.unity";
 const string ScenePath=Dir+"NorthGate_Sanctum.unity";
 static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/Sanctum"));
 static readonly Dictionary<Material,List<CombineInstance>> batches=new Dictionary<Material,List<CombineInstance>>();
 static Transform root;
 static Mesh brick,rock,sphere;
 static Material pale,bronze,limestone,slate,wet,petal,lightPetal,stem;
 static System.Random random;
 static float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
 static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
 static float Height(float x,float z)=>Terrain.activeTerrain.SampleHeight(V(x,0,z))+Terrain.activeTerrain.transform.position.y;
 static Vector3 Floor(float x,float z,float lift=0)=>V(x,Height(x,z)+lift,z);
 static T Load<T>(string p) where T:U=>AssetDatabase.LoadAssetAtPath<T>(p);
 static T Save<T>(T asset,string name)where T:U {
  var path=Dir+name;var existing=Load<T>(path);
  if(!existing){AssetDatabase.CreateAsset(asset,path);return asset;}
  EditorUtility.CopySerialized(asset,existing);U.DestroyImmediate(asset);EditorUtility.SetDirty(existing);return existing;
 }
 static Color Colour(string h){ColorUtility.TryParseHtmlString("#"+h,out var c);return c;}
 static Material Surface(string label,string hex,float wetness,float pattern,float size,float metal=0,string glow="000000"){
  var m=new Material(Shader.Find("NorthGate/Sanctum surface"));
  m.SetTexture("_MainTex",Load<Texture2D>(Old+"rock_face_03_diff.jpg"));
  m.SetTexture("_BumpMap",Load<Texture2D>(Old+"rock_face_03_nor_gl.jpg"));
  m.SetColor("_Color",Colour(hex));m.SetFloat("_Wet",wetness);m.SetFloat("_Scale",size);
  m.SetFloat("_Detail",pattern);m.SetFloat("_Metallic",metal);m.SetColor("_Glow",Colour(glow));
  return Save(m,label+".mat");
 }
 static void Add(Mesh mesh,Material m,Vector3 p,Vector3 scale,Quaternion q){
  if(!batches.ContainsKey(m))batches[m]=new List<CombineInstance>();
  batches[m].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,q,scale)});
 }
 static void Stone(Vector3 p,Vector3 s,Material m,float yaw=0,float tilt=0)=>Add(brick,m,p,s,Quaternion.Euler(0,yaw,tilt));
 static void Rod(Vector3 a,Vector3 b,float width,float depth,Material m){
  Add(width<.09f?Resources.GetBuiltinResource<Mesh>("Cube.fbx"):brick,m,(a+b)/2,V(width,(b-a).magnitude,depth),Quaternion.FromToRotation(Vector3.up,b-a));
 }
 static void Ring(Vector3 c,float rx,float ry,float thick,Material m,int steps,float lo=0,float hi=360){
  Vector3 last=Vector3.zero;
  for(int j=0;j<=steps;j++){float a=Mathf.Lerp(lo,hi,j/(float)steps)*Mathf.Deg2Rad;
   var p=c+V(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry,0);
   if(j>0)Rod(last,p,thick,thick*1.55f,m);last=p;
  }
 }
 static void Architecture(){
  // A separate stone screen stands forward of the old watch. Open lancets share a sill and spring line.
  Vector3 foot=Floor(137,191,-.6f);
  for(int i=0;i<4;i++){
   float x=132.8f+2.85f*i;var pier=V(x,foot.y,191);
   Stone(pier+V(0,3.3f,0),V(.72f,7,1.6f),limestone);
   Stone(pier+V(0,.65f,-.12f),V(1.12f,1.4f,1.8f),slate);
   foreach(float y in new[]{1.4f,5.95f,6.34f})Stone(pier+V(0,y,-.19f),V(1.1f,.22f,1.82f),limestone);
   for(int j=-1;j<=1;j++)Stone(pier+V(j*.19f,3.8f,-.85f),V(.18f,4.85f,.32f),limestone);
   if(i==3)continue;
   var c=pier+V(1.425f,6.35f,-.12f);
   Ring(c,1.43f,2.15f,.4f,limestone,15,0,180);
   Ring(c+V(0,0,-.44f),1.31f,1.96f,.12f,bronze,13,0,180);
   Ring(c+V(0,.72f,-.27f),.51f,.51f,.07f,bronze,26);
   Stone(pier+V(1.425f,1.57f,-.12f),V(2.9f,.3f,1.64f),limestone);
   for(int j=0;j<2;j++)Rod(c+V((j==0?-.53f:.53f),-4.55f,-.26f),c+V((j==0?-.53f:.53f),.35f,-.26f),.07f,.08f,bronze);
  }
  // A layered natural ceiling leaves a gap for the key light above the effigy.
  for(int i=0;i<9;i++){
   float z=174+i*5.3f;
   Add(rock,slate,Floor(115+R(-1,1),z,13+R(0,2)),V(R(7,9),R(2.4f,4.3f),R(4.2f,6)),Quaternion.Euler(R(-12,16),R(-18,18),R(-23,-8)));
   if(i>=4)Add(rock,slate,Floor(137,z,17+R(-1,2)),V(R(8,12),R(2.5f,4),R(5,8)),Quaternion.Euler(-6,i*9,17));
  }
  Add(rock,slate,Floor(127,216,14.6f),V(14,4.4f,8),Quaternion.Euler(-8,-13,11));
  // Build the approach out of larger tilted beds and chipped, thin flagstones.
  for(int i=0;i<160;i++){
   float z=R(163,212),x=128+R(1.25f,10)*(i%2==0?1:-1);
   float size=R(.22f,1.17f);
   var normal=Terrain.activeTerrain.terrainData.GetInterpolatedNormal(x/Terrain.activeTerrain.terrainData.size.x,z/Terrain.activeTerrain.terrainData.size.z);
   Add(rock,i%4==0?wet:slate,Floor(x,z,.008f),V(size,R(.035f,.15f),size*R(.45f,.88f)),Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,R(0,360),0));
  }
 }
 static void Aim(Animator a,HumanBodyBones from,HumanBodyBones to,Vector3 dir){
  var joint=a.GetBoneTransform(from);var end=a.GetBoneTransform(to);
  if(joint&&end)joint.rotation=Quaternion.FromToRotation(end.position-joint.position,dir)*joint.rotation;
 }
 static void Effigy(){
  var model=Load<GameObject>("Assets/_Project/Art/Models/Protagonist-Unity-v01/tripo_convert_dcd1b414-745b-4c1c-a52f-73589f8bbc55.fbx");
  var figure=U.Instantiate(model);figure.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
  var a=figure.GetComponentInChildren<Animator>();if(a==null||!a.isHuman)throw new InvalidDataException("No humanoid available for the seated carving");
  a.runtimeAnimatorController=null;a.Rebind();a.Update(0);
  var f=a.transform.forward;var r=a.transform.right;var u=Vector3.up;
  Aim(a,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,f*.95f-r*.37f-u*.15f);
  Aim(a,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,f*.43f-u);
  Aim(a,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,f*.88f+r*.48f-u*.48f);
  Aim(a,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,f*.91f-u*.42f);
  Aim(a,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,-r*.36f-u*.72f+f*.35f);
  Aim(a,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,f*.6f+r*.43f-u*.28f);
  Aim(a,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,r*.39f-u*.75f+f*.34f);
  Aim(a,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,f*.8f-r*.24f-u*.38f);
  var head=a.GetBoneTransform(HumanBodyBones.Head);head.rotation=Quaternion.AngleAxis(14,r)*head.rotation;
  var meshes=new List<CombineInstance>();var temporary=new List<Mesh>();
  foreach(var skin in figure.GetComponentsInChildren<SkinnedMeshRenderer>()){
   var baked=new Mesh();skin.BakeMesh(baked);temporary.Add(baked);
   for(int j=0;j<baked.subMeshCount;j++)meshes.Add(new CombineInstance{mesh=baked,subMeshIndex=j,transform=skin.localToWorldMatrix});
  }
  var single=new Mesh{indexFormat=IndexFormat.UInt32};single.CombineMeshes(meshes.ToArray());single.RecalculateBounds();
  var yaw=Quaternion.Euler(0,204,0);float scale=3.55f/single.bounds.size.y;
  var pos=Floor(132.6f,185.8f,.40f);var centre=single.bounds.center;centre.y=single.bounds.min.y;
  var pivot=pos-yaw*(centre*scale);
  var headPos=pivot+yaw*(head.position*scale);
  Add(single,pale,pivot,Vector3.one*scale,yaw);
  foreach(var mesh in temporary)U.DestroyImmediate(mesh);U.DestroyImmediate(figure);
  // A broken astronomical dial identifies the memorial at a distance.
  var dial=headPos+V(0,.30f,.63f);
  Ring(dial,1.15f,1.15f,.085f,bronze,50,-85,225);
  Ring(dial+V(0,0,.08f),.93f,.93f,.05f,bronze,44,-110,244);
  for(int i=0;i<11;i++){float theta=(i*23+6)*Mathf.Deg2Rad;var d=V(Mathf.Cos(theta),Mathf.Sin(theta),0);Rod(dial+d*.92f,dial+d*1.14f,.035f,.065f,bronze);}
  Stone(pos+V(0,-2.24f,.12f),V(3.0f,4.8f,2.9f),slate,12);
  for(int k=0;k<22;k++){
   float t=R(0,6.28f),x=pos.x+Mathf.Cos(t)*R(1.15f,2.05f),z=pos.z+Mathf.Sin(t)*R(1.1f,2.1f);
   Add(rock,slate,Floor(x,z,.16f),V(R(.4f,.97f),R(.24f,.65f),R(.4f,.86f)),Quaternion.Euler(0,R(0,250),R(-12,12)));
  }
  Stone(pos+V(0,.65f,.65f),V(1.65f,1.6f,1.3f),slate,8);
 }
 static void Flowers(){
  var flower=new Mesh();flower.vertices=new[]{V(0,0,0),V(-.28f,.48f,0),V(-.1f,.83f,.18f),V(.18f,.75f,.24f),V(.26f,.40f,.12f)};
  flower.triangles=new[]{0,1,2,0,2,3,0,3,4,2,1,0,3,2,0,4,3,0};flower.RecalculateNormals();
  for(int bed=0;bed<27;bed++){
   float cx=R(122,136),cz=R(168,205);if(Mathf.Abs(cx-128)<1.95f)cx+=3.4f;
   for(int j=0;j<18;j++){
    float x=cx+R(-1.15f,1.15f),z=cz+R(-.75f,.75f),h=R(.055f,.19f);var p=Floor(x,z,.045f);
    var tip=p+V(R(-.045f,.045f),h,R(-.045f,.045f));Rod(p,tip,.006f,.006f,stem);
    for(int k=0;k<4;k++)Add(flower,petal,tip,V(.08f,.07f,.085f),Quaternion.Euler(-42,k*90+bed,0));
    if(j%3==0)Add(sphere,lightPetal,tip,V(.014f,.011f,.014f),Quaternion.identity);
   }
  }
 }
 static void Spotlight(string label,Vector3 from,Vector3 at,string colour,float power,float cone,float range){
  var g=new GameObject(label);g.transform.SetParent(root);g.transform.position=from;g.transform.LookAt(at);
  var l=g.AddComponent<Light>();l.type=LightType.Spot;l.color=Colour(colour);l.intensity=power;l.range=range;l.spotAngle=cone;l.innerSpotAngle=cone*.53f;l.renderMode=LightRenderMode.ForcePixel;
  l.shadows=LightShadows.Soft;l.shadowBias=.025f;l.shadowNormalBias=.17f;
 }
 static void DampFloor(){
  const int nx=80,nz=210;var vertices=new List<Vector3>();var colours=new List<Color>();var uv=new List<Vector2>();var triangles=new List<int>();
  for(int j=0;j<=nz;j++)for(int k=0;k<=nx;k++){
   float x=111+k*.42f,z=138+j*.42f;var p=Floor(x,z,.063f);vertices.Add(p);uv.Add(new Vector2(x,z));
   float edge=Mathf.Clamp01(Mathf.Min(Mathf.Min(k,nx-k),Mathf.Min(j,nz-j))/7f);
   float slope=Terrain.activeTerrain.terrainData.GetSteepness(x/Terrain.activeTerrain.terrainData.size.x,z/Terrain.activeTerrain.terrainData.size.z);
   colours.Add(new Color(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,24,slope)),0,0,edge));
   if(j<nz&&k<nx){int h=j*(nx+1)+k;triangles.AddRange(new[]{h,h+nx+1,h+1,h+1,h+nx+1,h+nx+2});}
  }
  var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colours);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
  var mat=new Material(Shader.Find("NorthGate/Forest floor after rain"));
  mat.SetTexture("_Soil",Load<Texture2D>(Old+"forest_ground_04_diff.jpg"));mat.SetTexture("_SoilN",Load<Texture2D>(Old+"forest_ground_04_nor_gl.jpg"));
  mat.SetTexture("_Stone",Load<Texture2D>(Old+"rock_face_03_diff.jpg"));mat.SetTexture("_StoneN",Load<Texture2D>(Old+"rock_face_03_nor_gl.jpg"));
  mat.SetTexture("_Moss",Load<Texture2D>(Maps+"NorthGateUnderstory/Moss hummocks.jpg"));
  var go=new GameObject("Rainwashed moss and leaf litter");go.transform.SetParent(root);go.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"North path surface.asset");go.AddComponent<MeshRenderer>().sharedMaterial=Save(mat,"Damp forest floor.mat");
  go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
 }
 static void Undergrowth(){
  var verts=new List<Vector3>();var faces=new List<int>();
  for(int k=0;k<11;k++){
   float yaw=R(0,6.28f),h=R(.16f,.38f);Vector3 d=V(Mathf.Cos(yaw),0,Mathf.Sin(yaw)),w=Vector3.Cross(d,Vector3.up)*R(.012f,.024f);
   var mid=d*h*.28f+Vector3.up*h*.7f;var tip=d*h*.88f+Vector3.up*h;
   int n=verts.Count;verts.Add(-w*.15f);verts.Add(w*.15f);verts.Add(mid-w);verts.Add(mid+w);verts.Add(tip);
   int[] indices={0,2,1,1,2,3,2,4,3,0,1,2,1,3,2,2,3,4};foreach(int i in indices)faces.Add(n+i);
  }
  var tuft=new Mesh();tuft.SetVertices(verts);tuft.SetTriangles(faces,0);tuft.SetNormals(verts.Select(v=>(v+Vector3.up*.38f).normalized).ToList());
  var leaves=Surface("Shade sedges","3F5342",.12f,.55f,1);
  for(int i=0;i<420;i++){
   float x=R(118,141),z=R(155,214);if(Mathf.Abs(x-128)<1.65f||Mathf.PerlinNoise(x*.24f,z*.23f)<.46f)continue;
   for(int j=0;j<10;j++){float xx=x+R(-.86f,.86f),zz=z+R(-.95f,.95f),sz=R(.45f,1.12f);Add(tuft,leaves,Floor(xx,zz,.05f),V(sz,sz*R(.65f,1.15f),sz),Quaternion.Euler(0,R(0,360),0));}
  }
  var fern=Load<GameObject>("Assets/_Project/Prefabs/AncientForest_LadyFern.prefab");
  for(int i=0;i<36;i++){
   float x=128+(i%2==0?-1:1)*R(2.8f,7),z=R(162,205);var go=(GameObject)PrefabUtility.InstantiatePrefab(fern,root);
   var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;
   go.transform.position=Floor(x,z,.055f);go.transform.rotation=Quaternion.Euler(0,R(0,360),0);
   var bounds=rs[0].bounds;foreach(var item in rs)bounds.Encapsulate(item.bounds);
   go.transform.localScale*=R(.9f,1.65f)/Mathf.Max(.01f,Mathf.Max(bounds.size.z,bounds.size.x));
   foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
  }
 }
 static void Passage(){
  var wall=GameObject.Find("Roofless watch and broken arch");
  var original=wall.GetComponent<MeshFilter>().sharedMesh;var verts=original.vertices;var old=original.triangles;var indices=new List<int>();
  for(int i=0;i<old.Length;i+=3)if(verts[old[i]].z<200){indices.Add(old[i]);indices.Add(old[i+1]);indices.Add(old[i+2]);}
  var facade=U.Instantiate(original);facade.triangles=indices.ToArray();facade.RecalculateBounds();
  facade=Save(facade,"Roofless chapel facade.asset");wall.GetComponent<MeshFilter>().sharedMesh=facade;wall.GetComponent<MeshCollider>().sharedMesh=facade;
  var c=Floor(126.9f,205,2.85f);
  for(int side=-1;side<=1;side+=2){
   float x=c.x+side*4;for(int i=0;i<10;i++)Stone(V(x,c.y-4.3f+i*.47f,205),V(1.2f,.5f,2.35f),slate);
  }
  for(int j=0;j<21;j++){
   float a=(j+.5f)*Mathf.PI/21f;var p=c+V(Mathf.Cos(a)*4,Mathf.Sin(a)*4.1f,0);
   Stone(p,V(.67f,.97f,2.32f),slate,0,a*Mathf.Rad2Deg-90);
  }
  Ring(c+V(0,0,-1.14f),3.74f,3.84f,.16f,limestone,35,0,180);
  for(int i=0;i<4;i++){
   float z=220+i*4;Add(rock,slate,Floor(119+i*.5f,z,4),V(7,7+i*.7f,4),Quaternion.Euler(-14,i*24,15));
   Add(rock,slate,Floor(141-i*.75f,z+3,4),V(6.2f,7.5f,4),Quaternion.Euler(11,i*36,-17));
  }
 }
 static Material ScanMaterial(string id,bool roughOnly,string tint,float wetness){
  string path=Dir+"Scans/"+id;
  var normal=(TextureImporter)AssetImporter.GetAtPath(path+"_nor_gl_2k.jpg");
  if(normal.textureType!=TextureImporterType.NormalMap){normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();}
  string mask=path+(roughOnly?"_rough_2k.jpg":"_arm_2k.jpg");var packed=(TextureImporter)AssetImporter.GetAtPath(mask);
  if(packed.sRGBTexture){packed.sRGBTexture=false;packed.SaveAndReimport();}
  var m=new Material(Shader.Find("NorthGate/Scanned ruin assets"));m.SetTexture("_MainTex",Load<Texture2D>(path+"_diff_2k.jpg"));
  m.SetTexture("_Mask",Load<Texture2D>(mask));m.SetTexture("_BumpMap",Load<Texture2D>(path+"_nor_gl_2k.jpg"));m.SetColor("_Tint",Colour(tint));m.SetFloat("_Wet",wetness);m.SetFloat("_RoughOnly",roughOnly?1:0);
  return Save(m,id+".mat");
 }
 static void Scan(string id,int index,Material m,Vector3 basePoint,float width,Quaternion orientation,Vector3 stretch,bool collider){
  var prefab=Load<GameObject>(Dir+"Scans/"+id+"_"+index+".fbx");
  var anchor=new GameObject(id+" placement").transform;anchor.SetParent(root);
  var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,anchor);
  var r=obj.GetComponentInChildren<MeshRenderer>();r.sharedMaterial=m;var bounds=r.bounds;var baseCentre=bounds.center-new Vector3(0,bounds.extents.y,0);
  float s=width/Mathf.Max(bounds.size.x,bounds.size.z);anchor.localScale=stretch*s;anchor.rotation=orientation;
  anchor.position=basePoint-orientation*Vector3.Scale(baseCentre,stretch)*s;
  if(width>3)Debug.Log("SCAN EXTENT "+id+" "+r.bounds);
  if(collider)r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;
 }
 static void ScannedLandscape(){
  const string cliff="coastal_cliff_02",moss="rock_moss_set_01",stump="tree_stump_02";
  var cm=ScanMaterial(cliff,false,"AFB8B9",.23f);var mm=ScanMaterial(moss,true,"C4CBC0",.17f);var sm=ScanMaterial(stump,false,"B0ADA0",.19f);
  Scan(cliff,0,cm,Floor(119.7f,178,-1.2f),34,Quaternion.Euler(-4,88,2),V(1,1.52f,1.03f),true);
  Scan(cliff,0,cm,Floor(140,201,-2),30,Quaternion.Euler(-6,-72,-3),V(1,1.39f,1.2f),true);
  Scan(cliff,0,cm,Floor(125,228,-1.7f),19,Quaternion.Euler(-9,-38,4),V(1,1.48f,1.18f),false);
  Scan(cliff,0,cm,Floor(133.9f,193,-2.15f),14.4f,Quaternion.Euler(2,-63,1),V(1,.94f,1),true);
  Scan(cliff,0,cm,Floor(122,196,7.7f),23.4f,Quaternion.Euler(-61,76,5),V(1,1.16f,1.28f),true);
  Scan(stump,0,sm,Floor(136.9f,190.2f,-1.85f),5.8f,Quaternion.Euler(1,-36,-8),V(1,1.1f,1),true);
  Scan(stump,0,sm,Floor(121.5f,172.5f,-.72f),4.9f,Quaternion.Euler(-5,88,7),V(1,1.2f,1),true);
  for(int i=0;i<69;i++){
   float z=R(162,218),x=128+(i%2==0?-1:1)*R(2.6f,8.4f);float width=R(.45f,2);
   var terrain=Terrain.activeTerrain.terrainData;var slope=terrain.GetInterpolatedNormal(x/terrain.size.x,z/terrain.size.z);
   Scan(moss,i%6,mm,Floor(x,z,-width*.26f),width,Quaternion.FromToRotation(Vector3.up,slope)*Quaternion.Euler(R(-5,5),R(0,360),R(-5,5)),V(1,R(.76f,1.0f),1),width>1.2f);
  }
  Scan(moss,4,mm,Floor(132.4f,184.75f,-.38f),3.9f,Quaternion.Euler(0,41,0),V(1,.87f,1),true);
  var source=Load<Mesh>(Maps+"NorthGateModels/Alder/GroundedModel.asset");var cut=U.Instantiate(source);var vertices=cut.vertices;var triangles=cut.triangles;
  var trunk=new List<int>();float limit=source.bounds.min.y+source.bounds.size.y*.63f;
  for(int i=0;i<triangles.Length;i+=3){if(vertices[triangles[i]].y<limit&&vertices[triangles[i+1]].y<limit&&vertices[triangles[i+2]].y<limit){trunk.Add(triangles[i]);trunk.Add(triangles[i+1]);trunk.Add(triangles[i+2]);}}
  cut.triangles=trunk.ToArray();var relief=new GameObject("Alder embedded in the chapel");relief.transform.SetParent(root);
  relief.transform.position=Floor(136.5f,191.2f,.1f);relief.transform.rotation=Quaternion.Euler(-9,17,-19);relief.transform.localScale=V(12.3f,22,10.2f);
  relief.AddComponent<MeshFilter>().sharedMesh=Save(cut,"Chapel root relief.asset");
  var bark=new Material(Load<Material>(Maps+"NorthGateModels/Alder/Alder.mat"));bark.color=Colour("869894");bark.SetFloat("_Glossiness",.32f);
  relief.AddComponent<MeshRenderer>().sharedMaterial=Save(bark,"Damp ancient bark.mat");
 }
 static void Shafts(){
  var mat=new Material(Load<Material>(Maps+"NorthGateLight/SilverCanopy Rays.mat"));mat.SetFloat("_Density",.037f);mat.SetColor("_Tint",Colour("476D89"));mat=Save(mat,"Cold air through vault.mat");
  foreach(var p in new[]{V(130.8f,185,7.8f),V(124.9f,204,4.2f)}){
   var g=GameObject.CreatePrimitive(PrimitiveType.Cube);U.DestroyImmediate(g.GetComponent<Collider>());g.name="Daylight through broken ceiling";g.transform.SetParent(root);g.transform.position=Floor(p.x,p.y,p.z);
   g.transform.rotation=Quaternion.Euler(-16,0,-16);g.transform.localScale=V(4.7f,17,4.3f);var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.sharedMaterial=mat;
  }
 }
 static void Gallery(){
  // The gallery recedes along the right bank; the broken end exposes the windows' depth.
  var origin=Floor(137.2f,179,-1.3f);float yaw=77;
  var q=Quaternion.Euler(0,yaw,0);
  Action<float,float,float,float,float,float,Material> slab=(x,y,z,w,h,d,m)=>Add(brick,m,origin+q*V(x,y,z),V(w,h,d),q);
  for(int bay=0;bay<5;bay++){
   float x=-bay*3.25f;
   for(int row=0;row<11;row++){
    float bottom=-2.3f+row*1.02f;
    if(bay==0&&row>7 || bay==1&&row==10)continue;
    if(row==4||row==5||row==8||row==9){
     slab(x-1.11f,bottom,0,1.02f,1.03f,1.22f,limestone);
     slab(x+1.11f,bottom,0,1.02f,1.03f,1.22f,limestone);
     slab(x,bottom,.49f,1.16f,1.04f,.16f,slate);
     slab(x,bottom,-.12f,.10f,1.04f,.12f,bronze);
    }else{
     slab(x-.82f,bottom,0,1.63f,1.03f,1.29f,limestone);
     slab(x+.81f,bottom+.018f,0,1.62f,1.03f,1.30f,limestone);
    }
   }
   foreach(float y in new[]{.58f,3.82f,4.12f,7.75f}){
    if(bay==0&&y>6)continue;
    slab(x,y,-.13f,3.27f,.17f,1.62f,limestone);
    slab(x,y-.17f,-.07f,3.27f,.1f,1.44f,bronze);
   }
   slab(x-1.51f,1.65f,-.61f,.24f,6.1f,.33f,limestone);
  }
 }
 static void Pools(){
  var mat=new Material(Shader.Find("NorthGate/Sanctum seep"));mat=Save(mat,"Shallow groundwater.mat");
  var vertices=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  foreach(var params4 in new[]{new Vector4(127.1f,173.7f,.78f,2.12f),new Vector4(128.8f,181.3f,.73f,1.65f),new Vector4(126.87f,190.4f,.93f,2.31f),new Vector4(127.7f,202,.81f,2.65f)}){
   int start=vertices.Count;const int count=48,rings=4;
   for(int j=0;j<=rings;j++)for(int k=0;k<=count;k++){
    float t=k*2*Mathf.PI/count;
    float radius=(j+.007f)/(rings+.007f)*(.83f+.13f*Mathf.Sin(3*t+.8f)+.09f*Mathf.Cos(5*t-.4f)+.06f*Mathf.Cos(9*t));
    float x=params4.x+Mathf.Cos(t)*params4.z*radius,z=params4.y+Mathf.Sin(t)*params4.w*radius;
    vertices.Add(Floor(x,z,.082f));uv.Add(new Vector2((float)j/rings,0));
    if(k<count&&j<rings){int v=start+j*(count+1)+k;tri.AddRange(new[]{v,v+1,v+count+1,v+1,v+count+2,v+count+1});}
   }
  }
  var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
  var g=new GameObject("Shallow water in worn depressions");g.transform.SetParent(root);g.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"Seep basins.asset");
  var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
 }
 static void Bake(){
  foreach(var pair in batches){
   var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray());mesh.RecalculateBounds();
   var element=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(pair.Key));
   var g=new GameObject(element);g.transform.SetParent(root);g.AddComponent<MeshFilter>().sharedMesh=Save(mesh,element+".asset");
   g.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
   if(pair.Key==limestone||pair.Key==pale||pair.Key==slate){g.AddComponent<MeshCollider>().sharedMesh=g.GetComponent<MeshFilter>().sharedMesh;}
  }
 }
 public static void Run(){
  try {
   Directory.CreateDirectory(Output);var scene=EditorSceneManager.OpenScene(Source);random=new System.Random(7631);batches.Clear();root=new GameObject("North gate - the astronomer's vigil").transform;
   brick=Load<Mesh>(Old+"Worn masonry block.asset");rock=Load<Mesh>(Old+"Stratified outcrop.asset");sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
   pale=Surface("Veined alabaster","D2D0B9",.33f,.45f,1.45f);
   bronze=Surface("Oxidised bronze","777D64",.56f,.58f,2,.56f);
   limestone=Surface("Carved grey limestone","918B79",.32f,.67f,.7f);
   slate=Load<Material>(Old+"Wet schist.mat");wet=Surface("Rain polished flagstones","394849",.92f,.85f,.88f);
   petal=Surface("Indigo petals","6759A5",.22f,.1f,2,0,"14183C");
   lightPetal=Surface("Luminous pollen","8DC8BC",.2f,0,1,0,"70CCBF");
   stem=Surface("Flower stems","36584B",.31f,.45f,2);
   Architecture();Gallery();Passage();DampFloor();Pools();Effigy();Flowers();Undergrowth();Bake();ScannedLandscape();Shafts();
   Spotlight("Sun break on the memorial",Floor(130,179,13),Floor(132.6f,186,2),"D7E4EB",2.45f,50,30);
   Spotlight("Blue light in north passage",Floor(125,199,8),Floor(128,207,1),"649EC5",2.24f,64,28);
   Spotlight("Grazing light on carvings",Floor(142,182,11),Floor(137,191,5),"9CB8CC",1.34f,70,28);
   Spotlight("Reflected skylight",Floor(124,179,5),Floor(132.6f,186,2),"7D9FB2",.90f,85,23);
   var finish=Camera.main.GetComponent<NorthGateForestFinish>();finish.finish=Save(new Material(Shader.Find("Hidden/NorthGate/Sanctum finish")),"Sanctum atmosphere.mat");
   var cameraSettings=new SerializedObject(Camera.main.GetComponent<RPG.Core.CameraOrbit>());
   cameraSettings.FindProperty("pitch").floatValue=3.5f;
   cameraSettings.FindProperty("pivotOffset").vector3Value=V(0,.94f,0);
   cameraSettings.ApplyModifiedPropertiesWithoutUndo();
   AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new IOException(ScenePath);
   File.WriteAllLines(Path.Combine(Output,"install-files.txt"),AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p.StartsWith(Dir)).ToArray());
   Compare(false);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
 }
 public static void Before()=>Compare(true);
 public static void After()=>Compare(false);
 public static void Inspect(){
  File.WriteAllLines(Path.Combine(Output,"dependencies.txt"),AssetDatabase.GetDependencies(ScenePath,true).Where(s=>s.StartsWith("Assets/")).Select(s=>AssetDatabase.AssetPathToGUID(s)+"\t"+s));
  After();
 }
 static void Compare(bool before){
  EditorSceneManager.OpenScene(before?Source:ScenePath);SessionState.SetString("SanctumQA",before?"Before":"After");EditorApplication.EnterPlaymode();
 }
 static SanctumWorkshop(){EditorApplication.update+=Check;}
 static int stage,next;
 static void Check(){
  string label=SessionState.GetString("SanctumQA","");if(label==""||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(30,next))return;
  try{
   var p=GameObject.Find("TestPlayer");var cc=p.GetComponent<CharacterController>();var cam=Camera.main;
   if(stage==0){cc.enabled=false;p.transform.position=Floor(128,151,1.05f);cc.enabled=true;}
   if(stage==1||stage==2||stage==3){
    if(stage==2){
     foreach(var sample in new[]{new Vector2(.68f,.62f),new Vector2(.70f,.38f),new Vector2(.79f,.65f),new Vector2(.62f,.67f)}){
      var ray=cam.ViewportPointToRay(sample);float nearest=9999;string labelHit="";
      foreach(var renderer in U.FindObjectsByType<MeshRenderer>()){
       if(!renderer.enabled||renderer.sharedMaterial&&renderer.sharedMaterial.renderQueue>=2950||!renderer.bounds.IntersectRay(ray,out float near)||near>nearest)continue;var mf=renderer.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
       var c=renderer.GetComponent<MeshCollider>();bool added=!c;
       if(added){c=renderer.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;}
       if(c.Raycast(ray,out var hit,nearest)){nearest=hit.distance;labelHit=renderer.name+" at "+hit.point+" bounds "+renderer.bounds+" parent "+renderer.transform.parent?.name;}
       if(added)U.DestroyImmediate(c);
      }
      Debug.Log("FIELD PROBE "+sample+" "+labelHit);
     }
     var native=RenderTexture.GetTemporary(1920,1080,24);var active=RenderTexture.active;var prior=cam.targetTexture;cam.targetTexture=native;cam.Render();RenderTexture.active=native;
     var frame=new Texture2D(1920,1080,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,1920,1080),0,0);frame.Apply();
     File.WriteAllBytes(Path.Combine(Output,label+"-Gameplay.png"),frame.EncodeToPNG());cam.targetTexture=prior;RenderTexture.active=active;RenderTexture.ReleaseTemporary(native);U.Destroy(frame);
    }
    if(stage==3){
     var table=GameObject.Find("Daylight register - old stone table");
     if(table){
      var oldPos=cam.transform.position;var oldRot=cam.transform.rotation;
      var center=table.transform.position;
      cam.transform.position=center+V(1.52f,.82f,-.53f);cam.transform.LookAt(center+V(0,.10f,0));
      var rt=RenderTexture.GetTemporary(1920,1080,24);var oldActive=RenderTexture.active;var oldTarget=cam.targetTexture;
      cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
      var pic=new Texture2D(1920,1080,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1920,1080),0,0);pic.Apply();
      File.WriteAllBytes(Path.Combine(Output,"Daymark-Detail.png"),pic.EncodeToPNG());
      U.Destroy(pic);cam.targetTexture=oldTarget;RenderTexture.active=oldActive;RenderTexture.ReleaseTemporary(rt);
      cam.transform.SetPositionAndRotation(oldPos,oldRot);
     }
    }
    var z=p.transform.position.z;var lens=p.transform.position+V(.66f,1.28f,-3.9f);
    cam.transform.position=lens;cam.transform.rotation=Quaternion.Euler(-3.5f,stage==2?7:2,0);
    if(stage==3){
     var testPoints=new[]{new Vector2(.77f,.74f),new Vector2(.78f,.65f),new Vector2(.62f,.87f),new Vector2(.44f,.58f),new Vector2(.22f,.73f),new Vector2(.57f,.64f)};
     foreach(var pt in testPoints){
      var ray=cam.ViewportPointToRay(pt);float nearest=150;string found="";
      foreach(var mr in U.FindObjectsByType<MeshRenderer>()){
       if(!mr.enabled||!mr.sharedMaterial||mr.sharedMaterial.renderQueue>=2950||!mr.bounds.IntersectRay(ray,out float near)||near>=nearest)continue;
       var mf=mr.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
       var mc=mr.GetComponent<MeshCollider>();bool temporary=!mc;
       if(temporary){mc=mr.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;}
       if(mc.Raycast(ray,out var hit, nearest)){nearest=hit.distance;found=mr.name+" ["+mr.transform.parent?.name+"] "+hit.point;}
       if(temporary)U.DestroyImmediate(mc);
      }Debug.Log("BANK PROFILE "+pt+" "+found);
     }
    }
    var target=RenderTexture.GetTemporary(1920,1080,24);var prev=RenderTexture.active;cam.targetTexture=target;cam.Render();RenderTexture.active=target;
    var img=new Texture2D(1920,1080,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1920,1080),0,0);img.Apply();
    File.WriteAllBytes(Path.Combine(Output,label+"-"+stage+".png"),img.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(target);U.Destroy(img);
    Debug.Log("SANCTUM PHOTO "+label+" "+stage+" player "+p.transform.position);
   }
   if(stage==4){if(p.transform.position.z<212)throw new Exception("Path blocked at "+p.transform.position);
    Debug.Log("SANCTUM TRAVERSAL PASSED "+p.transform.position);
    for(int j=0;j<322;j++)cc.Move(V(0,-.1f,-.145f));
    if(Mathf.Abs(p.transform.position.z-172)>1.6f)throw new Exception("Return path blocked at "+p.transform.position);
    Debug.Log("SANCTUM RETURN PASSED "+p.transform.position);SessionState.SetString("SanctumQA","");EditorApplication.Exit(0);return;}
   int count=stage==0?142:stage==1?50:stage==2?55:220;
   Physics.SyncTransforms();for(int j=0;j<count;j++)cc.Move(V(0,-.1f,.145f));
   stage++;next=Time.frameCount+25;
  }catch(Exception e){Debug.LogException(e);SessionState.SetString("SanctumQA","");EditorApplication.Exit(2);}
 }
}
