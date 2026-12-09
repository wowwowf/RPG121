using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
public static class HdrpAlderReliefPass{
 const string Root="Assets/_Project/HDRP/";
 const string Scene="Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
 static long Edge(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
 static float Noise(Vector3 p){float grain=Mathf.PerlinNoise(p.x*5.5f+p.z*2.3f+Mathf.Sin(p.y*1.5f)*.7f,p.y*.95f+p.z*.2f);float fine=Mathf.PerlinNoise(p.x*13f-p.z*7f,p.y*3.8f);return (grain-.5f)*.052f+(fine-.5f)*.018f;}
 public static void Run(){
 var scene=EditorSceneManager.OpenScene(Scene);var mf=Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Single(x=>x.name=="Alder");var r=mf.GetComponent<MeshRenderer>();
 var src=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Alder separated surfaces.asset");if(src==null||src.subMeshCount!=2)throw new Exception("Expected separated tree");
 var verts=src.vertices.ToList();var normals=src.normals.ToList();var uvs=src.uv.ToList();var tangents=src.tangents.ToList();bool hasTan=tangents.Count==verts.Count;var b=src.GetTriangles(0);var leaf=src.GetTriangles(1);var leafEdge=new HashSet<long>();for(int i=0;i<leaf.Length;i+=3){leafEdge.Add(Edge(leaf[i],leaf[i+1]));leafEdge.Add(Edge(leaf[i+1],leaf[i+2]));leafEdge.Add(Edge(leaf[i+2],leaf[i]));}
 var edgeUse=new Dictionary<long,int>();void Count(int a,int c){long key=Edge(a,c);edgeUse.TryGetValue(key,out int n);edgeUse[key]=n+1;}for(int i=0;i<b.Length;i+=3){Count(b[i],b[i+1]);Count(b[i+1],b[i+2]);Count(b[i+2],b[i]);} var mids=new Dictionary<long,int>();var bark=new List<int>(b.Length*4);
 // Edge midpoints are shared, original outline stays untouched; only add millimetre relief away from material seams.
 int Mid(int i,int j){long key=Edge(i,j);if(mids.TryGetValue(key,out int found))return found;var p=(verts[i]+verts[j])*.5f;var n=(normals[i]+normals[j]).normalized;var world=mf.transform.TransformPoint(p);var wn=mf.transform.TransformDirection(n);float d=leafEdge.Contains(key)||edgeUse[key]!=2?0:Noise(world);float length=Vector3.Distance(mf.transform.TransformPoint(verts[i]),mf.transform.TransformPoint(verts[j]));d=Mathf.Clamp(d,-length*.08f,length*.08f);p+=mf.transform.InverseTransformVector(wn*d);int k=verts.Count;verts.Add(p);normals.Add(n);uvs.Add((uvs[i]+uvs[j])*.5f);if(hasTan)tangents.Add((tangents[i]+tangents[j])*.5f);mids[key]=k;return k;}
 for(int i=0;i<b.Length;i+=3){int a=b[i],c=b[i+1],d=b[i+2],ac=Mid(a,c),cd=Mid(c,d),da=Mid(d,a);bark.AddRange(new[]{a,ac,da,ac,c,cd,da,cd,d,ac,cd,da});}
 var accumulated=new Vector3[verts.Count];for(int i=0;i<bark.Count;i+=3){int a=bark[i],c=bark[i+1],d=bark[i+2];var face=Vector3.Cross(verts[c]-verts[a],verts[d]-verts[a]);accumulated[a]+=face;accumulated[c]+=face;accumulated[d]+=face;}for(int i=src.vertexCount;i<verts.Count;i++)if(accumulated[i].sqrMagnitude>1e-12f)normals[i]=Vector3.Slerp(normals[i],accumulated[i].normalized,.35f).normalized;var mesh=new Mesh{name="Alder bark micro relief & foliage",indexFormat=IndexFormat.UInt32};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uvs);if(hasTan)mesh.SetTangents(tangents);mesh.subMeshCount=2;mesh.SetTriangles(bark,0);mesh.SetTriangles(leaf,1);mesh.RecalculateBounds();
 // Keep original baked normals to avoid creases at source UV seams; actual relief is small and supplemented by scan normals.
 var path=Root+"Alder close relief.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
 var old=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/058_Close range alder.mat");var mp=Root+"Materials/Alder close relief scan.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);if(!mat){mat=new Material(old);AssetDatabase.CreateAsset(mat,mp);}else mat.CopyPropertiesFromMaterial(old);
 mat.SetFloat("_TexWorldScale",.72f);mat.SetFloat("_NormalScale",1.65f);mat.SetFloat("_SmoothnessRemapMax",.36f);mat.SetColor("_BaseColor",new Color(.92f,.86f,.77f));HDMaterial.ValidateMaterial(mat);EditorUtility.SetDirty(mat);
 mf.sharedMesh=mesh;r.sharedMaterials=new[]{mat,AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Alder foliage original atlas.mat")};
 foreach(string name in new[]{"Ancient alder cool opening fill","Alder inner root bounce","Alder side reflected light -1","Alder side reflected light 1"}){var go=GameObject.Find(name);if(go){var hd=go.GetComponent<HDAdditionalLightData>();if(hd){hd.volumetricDimmer=0;hd.affectSpecular=false;}}}
 var fill=GameObject.Find("Alder raking reflected sky");if(!fill)fill=new GameObject("Alder raking reflected sky");fill.transform.position=new Vector3(119,24,139);fill.transform.rotation=Quaternion.LookRotation(new Vector3(128,25,149)-fill.transform.position);var l=fill.GetComponent<Light>();if(!l)l=fill.AddComponent<Light>();var ext=fill.GetComponent<HDAdditionalLightData>();if(!ext)ext=fill.AddComponent<HDAdditionalLightData>();l.type=LightType.Spot;l.intensity=1150;l.range=23;l.spotAngle=78;l.innerSpotAngle=44;l.color=new Color(.72f,.83f,.90f);l.shadows=LightShadows.Soft;ext.volumetricDimmer=0;
 EditorUtility.SetDirty(mf);EditorUtility.SetDirty(r);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log($"ALDER RELIEF {b.Length/3}->{bark.Count/3} bark triangles; foliage {leaf.Length/3}; mesh {mesh.vertexCount}");EditorApplication.Exit(0);
 }
}



