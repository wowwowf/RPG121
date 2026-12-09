using UnityEngine;
using UnityEditor;
using System.IO;
public static class HdrpTextureChannelRepair
{
 const string Root="Assets/_Project/HDRP";
 const string Field="Assets/_Project/Scenes/Maps/NorthGateSanctum/Fieldwork";
 static Texture2D Read(string path){
   var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);t.LoadImage(File.ReadAllBytes(path));return t;
 }
 static void Write(string path,int width,int height,Color32[] pixels,bool alpha){
   var tex=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
   tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
   AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
   var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.sRGBTexture=alpha;
   ti.alphaIsTransparency=alpha;ti.mipMapsPreserveCoverage=alpha;ti.alphaTestReferenceValue=.4f;ti.SaveAndReimport();
 }
 static void Cutout(string name,string res){
   string path=Field+"/"+name;var a=Read(path+"_alpha_"+res+".jpg");var d=Read(path+"_diff_"+res+".jpg");var p=d.GetPixels32();
   for(int y=0;y<d.height;y++)for(int x=0;x<d.width;x++){int i=y*d.width+x;var q=p[i];q.a=(byte)Mathf.RoundToInt(a.GetPixelBilinear((x+.5f)/d.width,(y+.5f)/d.height).r*255);p[i]=q;}
   Write(Root+"/Textures/"+name+" cutout.png",d.width,d.height,p,true);Object.DestroyImmediate(a);Object.DestroyImmediate(d);
   Debug.Log("CHANNEL cutout repaired "+name);
 }
 static void Mask(string source,string dest,bool roughOnly,float smoothScale,bool metal){
   if(!File.Exists(source)||!File.Exists(dest))return;
   var t=Read(source);var p=t.GetPixels32();
   for(int i=0;i<p.Length;i++){var q=p[i];p[i]=new Color32(metal?q.b:(byte)0,roughOnly?(byte)255:q.r,255,(byte)Mathf.Clamp(Mathf.RoundToInt((255-(roughOnly?q.r:q.g))*smoothScale),0,255));}
   Write(dest,t.width,t.height,p,false);Object.DestroyImmediate(t);Debug.Log("CHANNEL mask repaired "+dest);
 }
 public static void Run(){
   Cutout("grass_medium_02","1k");Cutout("fern_02","2k");Cutout("moss_01","1k");Cutout("flower_heliophila","1k");
   Mask("Assets/_Project/Scenes/Maps/NorthGateFinal/rock_face_03_arm.jpg",Root+"/Textures/Weathered stone mask.png",false,1,false);
   Mask(Field+"/bark_willow_arm_2k.jpg",Root+"/Textures/Alder bark mask.png",false,.7f,false);
   string hut="Assets/_Project/Art/Models/Chapter1/TripoHut";
   foreach(var dir in new[]{hut,hut+"/LowTextures"})Mask(dir+"/roughness.jpg",dir+"/HDRP_Mask.png",true,1,false);
   string tree="Assets/_Project/Art/Models/AncientForest/PolyHavenWoodlandTree";
   Mask(tree+"/textures/tree_small_02_arm_2k.jpg",tree+"/Woodland bark mask.png",false,1,true);
   Mask(tree+"/textures/tree_small_02_branch_arm_2k.jpg",tree+"/Woodland branches mask.png",false,1,true);
   Mask(tree+"/textures/tree_small_02_leaves_arm_2k.jpg",tree+"/Woodland foliage mask.png",false,1,true);
   string floor="Assets/_Project/Art/Textures/ForestFloorScanned";
   Mask(floor+"/forest_leaves_02_arm.jpg",floor+"/HDRP forest floor mask.png",false,1,true);
   AssetDatabase.SaveAssets();Debug.Log("CHANNEL REPAIR complete");EditorApplication.Exit(0);
 }
}
