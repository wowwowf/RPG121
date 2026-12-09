using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class NorthGateFinalStudy
{
 const string Maps="Assets/_Project/Scenes/Maps/";
 const string Dir=Maps+"NorthGateFinal";
 const string Source=Maps+"NorthGateVista/NorthGate_BrokenWatch.unity";
 const string ScenePath=Dir+"/NorthGate_ForestRuin.unity";
 static readonly string Output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","outputs/GateFinal"));
 static Terrain terrain;static Transform root;static Material rock,stone,bark;static Mesh boulder,block;static System.Random rng;
 static float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
 static float Floor(float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
 static T Save<T>(T item,string name)where T:Object{
  string path=Dir+"/"+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(old){EditorUtility.CopySerialized(item,old);Object.DestroyImmediate(item);EditorUtility.SetDirty(old);return old;}
  AssetDatabase.CreateAsset(item,path);return item;
 }
 static Texture2D Tex(string s)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"/"+s+".jpg");
 static GameObject Add(string name,Mesh mesh,Material mat,Vector3 pos,Vector3 scale,Quaternion rot,bool solid){
  var go=new GameObject(name);go.transform.SetParent(root);go.transform.SetPositionAndRotation(pos,rot);go.transform.localScale=scale;
  go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
  if(solid)go.AddComponent<MeshCollider>().sharedMesh=mesh;return go;
 }
 static void Materials(){
  AssetDatabase.Refresh();
  foreach(var path in Directory.GetFiles(Dir,"*.jpg")){
   var imp=(TextureImporter)AssetImporter.GetAtPath(path.Replace(Path.DirectorySeparatorChar,'/'));
   imp.maxTextureSize=2048;imp.anisoLevel=8;
   if(path.Contains("nor_gl"))imp.textureType=TextureImporterType.NormalMap;
   if(path.Contains("_arm")||path.Contains("displacement"))imp.sRGBTexture=false;
   imp.SaveAndReimport();
  }
  rock=new Material(Shader.Find("NorthGate/Scanned cliff"));
  rock.SetTexture("_MainTex",Tex("rock_face_03_diff"));rock.SetTexture("_NormalMap",Tex("rock_face_03_nor_gl"));rock.SetTexture("_ARM",Tex("rock_face_03_arm"));
  rock.SetTexture("_Moss",AssetDatabase.LoadAssetAtPath<Texture2D>(Maps+"NorthGateUnderstory/Moss hummocks.jpg"));
  rock.SetColor("_Color",new Color(.64f,.72f,.73f));rock.SetFloat("_Scale",3.1f);rock=Save(rock,"Wet schist.mat");
  stone=new Material(rock);stone.SetColor("_Color",new Color(.64f,.7f,.71f));stone.SetFloat("_Scale",1.9f);stone=Save(stone,"Old dressed stone.mat");
  bark=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Models/AncientForest/ScotsPine/M_nature-tree-conifer-kit_tree-scots-pine-Bark-CPS.mat"));bark.color=new Color(.46f,.52f,.48f);bark.SetFloat("_Glossiness",.16f);bark.SetFloat("_BumpScale",.45f);bark=Save(bark,"Dark roots.mat");
 }
 static void Ground(){
  var d=Save(Object.Instantiate(terrain.terrainData),"North forest terrain.asset");terrain.terrainData=d;terrain.GetComponent<TerrainCollider>().terrainData=d;
  int n=d.heightmapResolution;var height=d.GetHeights(0,0,n,n);
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   float x=i*d.size.x/(n-1),z=j*d.size.z/(n-1);
   float area=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,42,Mathf.Abs(x-128))))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(145,173,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(218,237,z)));
   float corridor=1-Mathf.Exp(-Mathf.Pow((x-128)/4.2f,4));
   height[j,i]+=(Mathf.PerlinNoise(x*.14f,z*.12f)-.48f)*1.8f*area*corridor/d.size.y;
  }
  d.SetHeights(0,0,height);
  Debug.Log("LAYERS "+string.Join(" | ",d.terrainLayers.Select(a=>a.name+"="+a.diffuseTexture.name)));
  var layers=d.terrainLayers.Select((a,index)=>Save(Object.Instantiate(a),"Forest layer "+index+".terrainlayer")).ToList();
  for(int k=0;k<layers.Count;k++){
   layers[k].normalMapTexture=k==layers.Count-3?AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/lush-lawn-grass-pbr-2k/lush-lawn-grass_2k_normalgl.jpg"):Tex("forest_ground_04_nor_gl");
   layers[k].normalScale=.32f;layers[k].smoothness=.14f;EditorUtility.SetDirty(layers[k]);
  }
  var scree=new TerrainLayer{diffuseTexture=Tex("rock_face_03_diff"),normalMapTexture=Tex("rock_face_03_nor_gl"),normalScale=.85f,tileSize=new Vector2(4,4),smoothness=.2f};
  layers.Add(Save(scree,"Rock scree.terrainlayer"));int extra=layers.Count-1;
  int w=d.alphamapWidth,h=d.alphamapHeight;var old=d.GetAlphamaps(0,0,w,h);d.terrainLayers=layers.ToArray();var alpha=new float[h,w,layers.Count];
  for(int j=0;j<h;j++)for(int i=0;i<w;i++){
   float x=i*d.size.x/(w-1),z=j*d.size.z/(h-1);
   float zone=Mathf.SmoothStep(0,1,Mathf.InverseLerp(144,168,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(222,237,z)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,39,Mathf.Abs(x-128))));
   float dist=Mathf.Abs(x-128-Mathf.Sin((z-168)*.07f)*.85f)+(Mathf.PerlinNoise(x*.4f,z*.4f)-.5f)*.8f;
   float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.3f,2.9f,dist));
   float grass=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.73f,Mathf.PerlinNoise(x*.13f,z*.16f)))*(1-path);
   float debris=Mathf.Clamp01((d.GetSteepness(x/d.size.x,z/d.size.z)-23)/30)*.65f;
   for(int k=0;k<extra;k++)alpha[j,i,k]=old[j,i,k]*(1-zone);
   alpha[j,i,extra-3]+=zone*grass*(1-debris);alpha[j,i,extra-2]+=zone*(1-grass-path)*(1-debris);alpha[j,i,extra-1]+=zone*path*(1-debris);alpha[j,i,extra]=zone*debris;
  }
  d.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(d);terrain.Flush();
 }
 static Mesh RockMesh(){
  const int rings=26,slices=40;var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  for(int y=0;y<=rings;y++)for(int x=0;x<=slices;x++){
   float lat=Mathf.PI*y/rings,lon=2*Mathf.PI*x/slices;var normal=new Vector3(Mathf.Sin(lat)*Mathf.Cos(lon),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(lon));
   float size=.78f+Mathf.PerlinNoise(normal.x*2.7f+17,normal.z*2.7f+normal.y*2.6f+32)*.34f+Mathf.PerlinNoise(normal.x*10+normal.z*7+13,normal.y*10+41)*.065f+Mathf.Sin(normal.y*18+normal.x*3)*.035f;
   v.Add(normal*size);uv.Add(new Vector2((float)x/slices,(float)y/rings));
   if(y<rings&&x<slices){int a=y*(slices+1)+x,b=a+slices+1;tri.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);tri.Reverse();mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return Save(mesh,"Stratified outcrop.asset");
 }
 static Mesh BlockMesh(){
  var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  for(int face=0;face<6;face++){
   Vector3 n=face==0?Vector3.right:face==1?Vector3.left:face==2?Vector3.up:face==3?Vector3.down:face==4?Vector3.forward:Vector3.back;
   Vector3 u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up,w=Vector3.Cross(n,u);int start=v.Count;const int steps=4;
   for(int a=0;a<=steps;a++)for(int b=0;b<=steps;b++){
    Vector3 p=n*.5f+u*((float)a/steps-.5f)+w*((float)b/steps-.5f),q=new Vector3(Mathf.Clamp(p.x,-.43f,.43f),Mathf.Clamp(p.y,-.43f,.43f),Mathf.Clamp(p.z,-.43f,.43f));
    v.Add(q+(p-q).normalized*.07f);uv.Add(new Vector2((float)a/steps,(float)b/steps));
    if(a<steps&&b<steps){int i=start+a*(steps+1)+b;tri.AddRange(new[]{i,i+1,i+steps+1,i+1,i+steps+2,i+steps+1});}
   }
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);tri.Reverse();mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return Save(mesh,"Worn masonry block.asset");
 }
 static void Batch(string name,List<CombineInstance> items,Material mat,bool solid){
  var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(items.ToArray());mesh.RecalculateBounds();Add(name,Save(mesh,name+".asset"),mat,Vector3.zero,Vector3.one,Quaternion.identity,solid);
 }
 static void Cliffs(){
  boulder=RockMesh();block=BlockMesh();
  Vector3[] points={new Vector3(112,145,7),new Vector3(143,148,8),new Vector3(112,167,10),new Vector3(145,170,9),new Vector3(112,184,12),new Vector3(145,188,12),new Vector3(110,206,10),new Vector3(146,217,11)};
  foreach(var p in points)Add("Schist escarpment",boulder,rock,new Vector3(p.x,Floor(p.x,p.y)+p.z*.24f,p.y),new Vector3(p.z*.72f,p.z,p.z*.48f),Quaternion.Euler(R(-9,9),R(0,360),R(-12,12)),true);
  var fragments=new List<CombineInstance>();
  for(int i=0;i<115;i++){
   float z=R(138,220),x=128+R(5.2f,16)*(i%2==0?1:-1),size=R(.25f,1.6f);
   fragments.Add(new CombineInstance{mesh=block,transform=Matrix4x4.TRS(new Vector3(x,Floor(x,z)-.1f,z),Quaternion.Euler(R(-14,14),R(0,360),R(-18,18)),new Vector3(size,R(.08f,.26f),size*R(.55f,1.3f)))});
  }
  Batch("Slabs at the forest floor",fragments,stone,false);
 }
 static Mesh Tube(Vector3[] points,float radius,string label){
  const int sides=10;var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();float length=0;
  for(int i=0;i<points.Length;i++){
   if(i>0)length+=Vector3.Distance(points[i],points[i-1]);
   Vector3 dir=(i==points.Length-1?points[i]-points[i-1]:points[i+1]-points[i]).normalized,axis=Vector3.Cross(dir,Vector3.forward).normalized;if(axis.sqrMagnitude<.1f)axis=Vector3.right;
   Vector3 other=Vector3.Cross(dir,axis);float radiusHere=radius*Mathf.Lerp(1,.2f,(float)i/(points.Length-1));
   for(int a=0;a<=sides;a++){float angle=a*6.283185f/sides;v.Add(points[i]+(axis*Mathf.Cos(angle)+other*Mathf.Sin(angle))*radiusHere);uv.Add(new Vector2((float)a/sides,length/2));
    if(i<points.Length-1&&a<sides){int k=i*(sides+1)+a;tri.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}}
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);tri.Reverse();mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return Save(mesh,label+".asset");
 }
 static void Ruin(){
  GameObject.Find("Northern watch - broken gateway").SetActive(false);var pieces=new List<CombineInstance>();
  Action<Vector3,Vector3,float> place=(p,s,yaw)=>pieces.Add(new CombineInstance{mesh=block,transform=Matrix4x4.TRS(p,Quaternion.Euler(R(-2,2),yaw,R(-2,2)),s)});
  float y=Floor(128,205)-.35f;
  for(int row=0;row<20;row++)for(int side=0;side<2;side++){
   int max=side==0?20:14;if(row>=max)continue;
   for(int col=0;col<3;col++){
    if(row>max-3&&R(0,1)<.34f)continue;
    place(new Vector3((side==0?123.6f:132.2f)+(col-1)*.83f+(row%2)*.23f,y+.27f+row*.56f,205+R(-.08f,.08f)),new Vector3(R(.79f,.9f),.54f,R(1.8f,2.1f)),0);
   }
  }
  for(int side=0;side<2;side++)for(int k=0;k<5;k++){
   float a=(18+k*11)*Mathf.Deg2Rad,cx=side==0?123.9f+(1-Mathf.Cos(a))*3.4f:132-(1-Mathf.Cos(a))*3.4f;
   place(new Vector3(cx,y+4.2f+Mathf.Sin(a)*3.4f,205),new Vector3(.88f,.88f,2.1f),side==0?-(18+k*11):(18+k*11));
  }
  float bx=140,bz=194,baseY=Floor(bx,bz)-.8f;
  for(int floor=0;floor<3;floor++)for(int row=0;row<7;row++)for(int col=0;col<12;col++){
   bool window=row>=2&&row<=5&&(col==2||col==3||col==7||col==8);
   if(window||(floor==2&&col>8&&row>3))continue;
   place(new Vector3(bx+(col-6)*.82f,baseY+floor*3.85f+row*.55f,bz),new Vector3(.84f,.57f,1.15f),0);
  }
  for(int floor=0;floor<3;floor++)for(int col=0;col<6;col++)place(new Vector3(bx+(col-3)*1.65f,baseY+floor*3.85f-.2f,bz-.15f),new Vector3(1.64f,.32f,1.15f),0);
  Batch("Roofless watch and broken arch",pieces,stone,true);
  for(int j=0;j<3;j++){
   var points=new Vector3[18];
   for(int k=0;k<points.Length;k++){float t=(float)k/(points.Length-1);float px=Mathf.Lerp(131+j*2.8f,136+j*1.9f,t)+Mathf.Sin(t*8+j)*(.6f+t*.9f);float pz=Mathf.Lerp(187+j,193,t)-Mathf.Sin(t*4)*.7f;points[k]=new Vector3(px,Mathf.Lerp(Floor(131+j*2.8f,187+j)-.2f,baseY+14,t),pz);}
   Add("Roots on ruined facade "+j,Tube(points,.5f+j*.07f,"Facade root "+j),bark,Vector3.zero,Vector3.one,Quaternion.identity,false);
   for(int fork=0;fork<2;fork++){
    var branch=new Vector3[12];Vector3 start=points[7+fork*4];
    for(int k=0;k<branch.Length;k++){
     float t=(float)k/(branch.Length-1);
     branch[k]=start+new Vector3(Mathf.Sin(t*2.3f)*(j%2==0?1:-1)*(2.6f+fork),t*(3.8f+fork),Mathf.Sin(t*3.14f)*.4f+t*.3f);
    }
    Add("Forked roots "+j+" "+fork,Tube(branch,.24f,"Root branch "+j+" "+fork),bark,Vector3.zero,Vector3.one,Quaternion.identity,false);
   }
  }
 }
 static Light Spot(string name,Vector3 p,Vector3 aim,float intensity,float angle,float range){
  var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=p;go.transform.LookAt(aim);
  var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=C("B9DDE4");light.intensity=intensity;light.spotAngle=angle;light.range=range;light.renderMode=LightRenderMode.ForcePixel;return light;
 }
 static void Plants(){
  var fern=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/AncientForest_LadyFern.prefab");
  for(int i=0;i<90;i++){
   float z=R(139,218),x=128+R(3.5f,14)*(i%2==0?1:-1);var obj=(GameObject)PrefabUtility.InstantiatePrefab(fern,root);
   obj.name="Fern bed";obj.transform.position=new Vector3(x,Floor(x,z)-.035f,z);obj.transform.rotation=Quaternion.Euler(0,R(0,360),0);
   var render=obj.GetComponentsInChildren<Renderer>();var bounds=render[0].bounds;foreach(var a in render)bounds.Encapsulate(a.bounds);
   obj.transform.localScale*=R(.55f,1.3f)/Mathf.Max(bounds.size.x,bounds.size.z);foreach(var c in obj.GetComponentsInChildren<Collider>())c.enabled=false;
  }
 }
 static void PathSurface(){
  var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var tri=new List<int>();
  const int rows=175,cols=10;
  for(int j=0;j<=rows;j++){
   float z=139+j*.5f,center=128+Mathf.Sin((z-168)*.07f)*.85f;
   float width=2.3f+Mathf.PerlinNoise(z*.15f,14)*.9f;
   for(int i=0;i<=cols;i++){
    float t=(float)i/cols,x=center+(t*2-1)*width;
    v.Add(new Vector3(x,Floor(x,z)+.035f,z));uv.Add(new Vector2(x,z)/3.2f);
    float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.24f,Mathf.Min(t,1-t)));
    float end=Mathf.SmoothStep(0,1,Mathf.InverseLerp(139,144,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(220,227,z)));
    colors.Add(new Color(1,1,1,edge*end*.95f));
    if(i<cols&&j<rows){int k=j*(cols+1)+i;tri.AddRange(new[]{k,k+cols+1,k+1,k+1,k+cols+1,k+cols+2});}
   }
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
  var mat=new Material(Shader.Find("NorthGate/Forest path"));mat.mainTexture=Tex("forest_ground_04_diff");mat.SetTexture("_BumpMap",Tex("forest_ground_04_nor_gl"));mat.color=new Color(.61f,.68f,.7f);
  var go=Add("Worn route through the ruin",Save(mesh,"Forest path.asset"),Save(mat,"Forest path.mat"),Vector3.zero,Vector3.one,Quaternion.identity,false);
  go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
  var replacements=new Dictionary<Material,Material>();
  foreach(var renderer in Object.FindObjectsByType<Renderer>()){
   var materials=renderer.sharedMaterials;
   for(int m=0;m<materials.Length;m++){
    var original=materials[m];if(!original||!AssetDatabase.GetAssetPath(original).Contains("/LadyFern/"))continue;
    if(!replacements.TryGetValue(original,out var replacement)){
     replacement=new Material(original);replacement.color=new Color(.48f,.59f,.51f);
     replacement=Save(replacement,"Fern "+replacements.Count+".mat");replacements.Add(original,replacement);
    }
    materials[m]=replacement;
   }
   renderer.sharedMaterials=materials;
  }
  for(int i=0;i<4;i++){
   float x=i%2==0?113:146,z=222+i*5,size=17+i*1.6f;
   Add("Distant canyon",boulder,rock,new Vector3(x,Floor(x,z)+size*.35f,z),new Vector3(size*.6f,size,size*.5f),Quaternion.Euler(-4,i*51,8),true);
  }
 }
 static void Lighting(){
  RenderSettings.fogColor=C("385565");RenderSettings.fogDensity=.0048f;
  RenderSettings.ambientSkyColor=C("7C99AC");RenderSettings.ambientEquatorColor=C("3A525C");RenderSettings.ambientGroundColor=C("222C2A");
  var sky=Save(new Material(RenderSettings.skybox),"Forest dusk sky.mat");sky.SetColor("_Horizon",C("4F6974"));sky.SetColor("_SkyTint",C("213748"));RenderSettings.skybox=sky;
  var tr=new SerializedObject(GameObject.Find("TestPlayer").GetComponent<AncientForestLightingTransition>());
  tr.FindProperty("northFog").colorValue=C("385565");tr.FindProperty("northFogDensity").floatValue=.0055f;tr.FindProperty("northSunMultiplier").floatValue=.82f;tr.ApplyModifiedPropertiesWithoutUndo();
  var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.intensity=.38f;sun.shadowStrength=.83f;sun.shadowBias=.025f;sun.shadowNormalBias=.25f;
  var cookie=AssetDatabase.LoadAssetAtPath<Texture2D>(Maps+"NorthGateLight/CanopyBreak.png");
  Spot("Canopy light on schist",new Vector3(124,51,174),new Vector3(115,22,175),3.6f,42,50).cookie=cookie;
  Spot("Cold light on roofless watch",new Vector3(128,53,187),new Vector3(139,30,194),4.4f,46,48).cookie=cookie;
  Spot("Arch remains light",new Vector3(121,45,191),new Vector3(126,26,205),1.9f,42,43);
    var reflection=new GameObject("North forest reflections");reflection.transform.SetParent(root);reflection.transform.position=new Vector3(128,25,178);
  var probe=reflection.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
  probe.resolution=128;probe.size=new Vector3(64,45,110);probe.center=new Vector3(0,8,0);probe.boxProjection=true;probe.intensity=.65f;
  var cam=Camera.main;cam.allowHDR=true;cam.allowMSAA=true;
  cam.gameObject.AddComponent<NorthGateForestFinish>().finish=Save(new Material(Shader.Find("Hidden/NorthGate/ForestFinish")),"Forest camera finish.mat");
 }
 public static void Run(){
  try{
   Directory.CreateDirectory(Output);var scene=EditorSceneManager.OpenScene(Source);terrain=Terrain.activeTerrain;rng=new System.Random(8197);
   root=new GameObject("North forest - completed environment").transform;
   Materials();Ground();Cliffs();Ruin();Plants();PathSurface();Lighting();
   AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new IOException(ScenePath);
   EditorSceneManager.OpenScene(ScenePath);SessionState.SetBool("FinalCheck",true);EditorApplication.EnterPlaymode();
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
 }
 public static void Manifest(){
  File.WriteAllLines(Path.Combine(Output,"install-files.txt"),AssetDatabase.GetDependencies(ScenePath,true).Where(p=>p.StartsWith(Dir+"/")).Distinct().OrderBy(p=>p));
  Debug.Log("INSTALL MANIFEST WRITTEN");EditorApplication.Exit(0);
 }
 public static void Baseline(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(Source);
  SessionState.SetBool("FinalBaseline",true);SessionState.SetBool("FinalCheck",true);EditorApplication.EnterPlaymode();
 }
 public static void Verify(){
  Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(ScenePath);
  SessionState.SetBool("FinalBaseline",false);SessionState.SetBool("FinalCheck",true);EditorApplication.EnterPlaymode();
 }
 static NorthGateFinalStudy(){EditorApplication.update+=Tick;}
 static int stage,nextFrame;static bool traversal;
 static void Tick(){
  if(!SessionState.GetBool("FinalCheck",false)||!EditorApplication.isPlaying||Time.frameCount<Mathf.Max(24,nextFrame))return;
  try{
   var p=GameObject.Find("TestPlayer");var cc=p.GetComponent<CharacterController>();var cam=Camera.main;
   string label=SessionState.GetBool("FinalBaseline",false)?"Before":"After";
   if(stage==0){cc.enabled=false;p.transform.position=new Vector3(128,Terrain.activeTerrain.SampleHeight(new Vector3(128,0,98))+1.01f,98);cc.enabled=true;}
   else{
    cam.transform.SetPositionAndRotation(p.transform.position+(stage==1?new Vector3(1,1.6f,-4.8f):new Vector3(1,1.55f,-4.7f)),stage==1?Quaternion.Euler(-2,-2,0):Quaternion.Euler(-5,-4,0));
    if(stage==6){cam.transform.position=p.transform.position+new Vector3(-1,1.55f,4.7f);cam.transform.LookAt(new Vector3(128,26,150));}
    if(stage==7){cam.transform.position=new Vector3(130,Terrain.activeTerrain.SampleHeight(new Vector3(130,0,184))+2.2f,184);cam.transform.LookAt(new Vector3(140,35,194));}
    var rt=RenderTexture.GetTemporary(1920,1080,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
    if(stage<=3){
     var times=new List<double>();
     for(int k=0;k<7;k++){var watch=System.Diagnostics.Stopwatch.StartNew();cam.Render();watch.Stop();if(k>1)times.Add(watch.Elapsed.TotalMilliseconds);}
     times.Sort();string perf=label+" viewpoint "+stage+" render submission median "+times[times.Count/2].ToString("F2")+" ms; triangles "+UnityStats.triangles+"; draw calls "+UnityStats.drawCalls;
     Debug.Log(perf);File.AppendAllText(Path.Combine(Output,label+"-render-check.txt"),perf+Environment.NewLine);
    }
    var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();
    File.WriteAllBytes(Path.Combine(Output,label+"-"+stage+".png"),tex.EncodeToPNG());
    cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
    if(stage==5){traversal=p.transform.position.z>218&&Mathf.Abs(p.transform.position.x-128)<1.2f;Debug.Log("FORWARD TRAVERSAL "+p.transform.position);if(!traversal)throw new Exception("Gate traversal failed");}
    if(stage==7){Debug.Log("RETURN TRAVERSAL "+p.transform.position);if(!traversal||p.transform.position.z>171||p.transform.position.z<164)throw new Exception("Return traversal failed");SessionState.SetBool("FinalCheck",false);SessionState.SetBool("FinalBaseline",false);EditorApplication.Exit(0);return;}
    Physics.SyncTransforms();
    int steps=stage==1?196:stage==2?295:stage==3?195:stage==4?130:stage==5?345:0;
    for(int i=0;i<steps;i++)cc.Move(new Vector3(0,-.10f,stage==5?-.15f:.15f));
   }
   stage++;nextFrame=Time.frameCount+24;
  }catch(Exception e){Debug.LogException(e);SessionState.SetBool("FinalCheck",false);EditorApplication.Exit(2);}
 }
}