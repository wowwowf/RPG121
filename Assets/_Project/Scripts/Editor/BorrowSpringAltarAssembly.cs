using System;
using System.IO;
using System.Linq;
using RPG.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

public static class BorrowSpringAltarAssembly
{
    const string Scene = "Assets/_Project/Scenes/Maps/BorrowSpring/BorrowSpring.unity";
    const string Assets = "Assets/_Project/Art/Models/BorrowSpringAltar/";

    [MenuItem("Chapter1/Verify Borrow Spring Altar Visuals")]
    public static void Preview()
    {
        EditorSceneManager.OpenScene(Scene);
        var sequence = Object.FindAnyObjectByType<FirstLightSequence>();
        Capture(sequence, 0, "closed");
        Capture(sequence, 90, "third");
        sequence.view.SetPositionAndRotation(new Vector3(0,2.9f,0),Quaternion.Euler(90,0,0));
        Capture(sequence,0,"top");
        var stone=sequence.altar.Find("StoneBody runtime").gameObject;
        var cover=sequence.lever.Find("CopperLid runtime").gameObject;
        var a=BakeProbe(stone);var b=BakeProbe(cover);
        Physics.SyncTransforms();
        for(int j=12;j>=-12;j--)
        {
            string line="";
            for(int i=-12;i<=12;i++)
            {
                var p=new Vector3(i*.055f,0,j*.055f);
                float table=Top(a,p),lid=Top(b,p);
                line += lid>.90f ? "L" : table>.89f ? "R" : table>.63f ? "S" : table>.05f ? "o" : ".";
            }
            Debug.Log("GEOMETRY "+line);
        }
        Object.DestroyImmediate(a);Object.DestroyImmediate(b);
    }

    public static void Install()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var sequence = Object.FindAnyObjectByType<FirstLightSequence>();
        foreach (var parent in new[] { sequence.altar, sequence.lever, sequence.pin })
        foreach (var name in new[] { "StoneBody runtime", "CopperLid runtime", "LockPin runtime" })
        {
            var existing = parent.Find(name);
            if (existing) Object.DestroyImmediate(existing.gameObject);
        }
        var stone = Spawn("StoneBody", sequence.altar);
        var copper = Spawn("CopperLid", sequence.lever);
        var peg = Spawn("LockPin", sequence.pin);
        Fit(stone, new Vector3(1.4f,.94f,1.4f), new Vector3(0,0,0));
        Vector3 open = Vector3.right;
        FitLid(copper, -open);
        Fit(peg,new Vector3(.065f,.14f,.065f), new Vector3(0,-.09f,0));
        sequence.pin.position = new Vector3(-.377f,.941f,.416f);
        var pivot = sequence.altar.Find("Centre brass axle");
        if (!pivot)
        {
            var axle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            axle.name = "Centre brass axle";
            axle.transform.SetParent(sequence.altar,false);
            axle.transform.localPosition = new Vector3(0,.96f,0);
            axle.transform.localScale = new Vector3(.063f,.021f,.063f);
            axle.GetComponent<Renderer>().sharedMaterial = peg.GetComponentInChildren<Renderer>().sharedMaterial;
            Object.DestroyImmediate(axle.GetComponent<Collider>());
        }
        foreach (string name in new[] {"Stone pedestal", "1.4 m carved stone rim", "Aperture recess", "Fixed shutter"})
        {
            var placeholder = GameObject.Find(name);
            if(placeholder) placeholder.SetActive(false);
        }
        // Retain the prototype's trigger and collision arrangement with a simple invisible collision body.
        if (!sequence.altar.TryGetComponent(out BoxCollider collision))
            collision = sequence.altar.gameObject.AddComponent<BoxCollider>();
        collision.center = new Vector3(0,.45f,0);
        collision.size = new Vector3(.95f,.9f,.95f);
        foreach (var child in sequence.lever.GetComponentsInChildren<Renderer>())
            if (!child.transform.IsChildOf(copper.transform)) child.enabled=false;
        sequence.pin.GetComponent<Renderer>().enabled=false;
        for(int i=0;i<=6;i++)
        {
            var mark=GameObject.Find("Detent mark "+i);
            if(mark) mark.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(Scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"ALTAR INSTALLED open={open}, hinge={sequence.lever.position}, pin={sequence.pin.position}");
    }

    static GameObject Spawn(string name,Transform parent)
    {
        string dir = Assets + name + "/";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(dir+name+".fbx");
        if (!source) throw new IOException(dir);
        var root = new GameObject(name+" runtime");
        root.transform.SetParent(parent,false);
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
        mesh.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(-90,0,0));
        mesh.transform.localScale=Vector3.one;
        var material = CreateMaterial(dir,name);
        foreach(var r in mesh.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();
        return root;
    }

    static Material CreateMaterial(string dir,string name)
    {
        var path=dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(Shader.Find("HDRP/Lit")) {name=name};
        Texture2D Import(string id, bool linear, bool normal=false)
        {
            string asset=dir+id;
            var importer=(TextureImporter)AssetImporter.GetAtPath(asset);
            importer.sRGBTexture=!linear;
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.maxTextureSize=name=="LockPin"?1024:2048;
            importer.anisoLevel=8;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
        }
        m.SetTexture("_BaseColorMap",Import("basecolor.jpg",false));
        m.SetTexture("_NormalMap",Import("normal.jpg",true,true));
        m.SetFloat("_NormalScale",1);
        string mask=dir+"metal-ao-detail-smooth.png";
        var metallic=new Texture2D(2,2,TextureFormat.RGB24,false,true);
        var roughness=new Texture2D(2,2,TextureFormat.RGB24,false,true);
        metallic.LoadImage(File.ReadAllBytes(dir+"metallic.jpg"));
        roughness.LoadImage(File.ReadAllBytes(dir+"roughness.jpg"));
        int side=name=="LockPin"?512:1024;
        var packed=new Texture2D(side,side,TextureFormat.RGBA32,false,true);
        var colors=new Color32[side*side];
        for(int y=0;y<side;y++) for(int x=0;x<side;x++)
        {
            float u=(x+.5f)/side,v=(y+.5f)/side;
            byte metal=name=="StoneBody"?(byte)0:(byte)Mathf.RoundToInt(metallic.GetPixelBilinear(u,v).r*255);
            byte smooth=(byte)Mathf.RoundToInt((1-roughness.GetPixelBilinear(u,v).r)*255);
            colors[y*side+x]=new Color32(metal,255,255,smooth);
        }
        packed.SetPixels32(colors);packed.Apply();File.WriteAllBytes(mask,packed.EncodeToPNG());
        Object.DestroyImmediate(metallic);Object.DestroyImmediate(roughness);Object.DestroyImmediate(packed);
        AssetDatabase.ImportAsset(mask,ImportAssetOptions.ForceSynchronousImport);
        m.SetTexture("_MaskMap",Import("metal-ao-detail-smooth.png",true));
        m.SetColor("_BaseColor",Color.white);
        m.SetFloat("_Smoothness",.45f);
        HDMaterial.ValidateMaterial(m);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Bounds BoundsOf(GameObject root)
    {
        var renderers=root.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static void Fit(GameObject obj,Vector3 desired,Vector3 floor)
    {
        var b=BoundsOf(obj);
        obj.transform.localScale=new Vector3(desired.x/b.size.x,desired.y/b.size.y,desired.z/b.size.z);
        b=BoundsOf(obj);
        var at=obj.transform.parent.TransformPoint(floor);
        obj.transform.position+=at-new Vector3(b.center.x,b.min.y,b.center.z);
    }

    static MeshCollider BakeProbe(GameObject obj)
    {
        var filter=obj.GetComponentInChildren<MeshFilter>();
        return filter.gameObject.AddComponent<MeshCollider>();
    }

    static float Top(MeshCollider collider,Vector3 at)
    {
        return collider.Raycast(new Ray(at+Vector3.up*2,Vector3.down),out var hit,4) ? hit.point.y : -1;
    }

    static void FitLid(GameObject obj,Vector3 fixedSide)
    {
        var b=BoundsOf(obj);
        // Align the diameter with local X. Sample the width at each end to locate its straight edge.
        if(b.size.z>b.size.x)obj.transform.rotation=Quaternion.Euler(0,90,0);
        b=BoundsOf(obj);
        var mesh=obj.GetComponentInChildren<MeshFilter>();
        var verts=mesh.sharedMesh.vertices.Select(p=>mesh.transform.TransformPoint(p)).ToArray();
        float low=b.min.z,high=b.max.z,band=b.size.z*.085f;
        float span(Func<Vector3,bool> select)
        {
            var edge=verts.Where(select).ToArray();
            return edge.Length==0?0:edge.Max(p=>p.x)-edge.Min(p=>p.x);
        }
        if(span(p=>p.z>high-band)>span(p=>p.z<low+band))
            obj.transform.rotation=Quaternion.Euler(0,180,0)*obj.transform.rotation;
        b=BoundsOf(obj);
        float width=.886f/b.size.x;
        float depth=.443f/b.size.z;
        Vector3 oldScale=obj.transform.localScale;
        bool rotated=Mathf.Abs(Vector3.Dot(obj.transform.right,Vector3.right))<.5f;
        obj.transform.localScale=new Vector3(oldScale.x*(rotated?depth:width),oldScale.y*(.104f/b.size.y),oldScale.z*(rotated?width:depth));
        b=BoundsOf(obj);
        var pivot=obj.transform.parent;
        obj.transform.position+=pivot.position-new Vector3(b.center.x,b.min.y,b.min.z)+Vector3.up*.007f;
        // +Z is the free semicircle extending from the straight edge.
        float yaw=Vector3.SignedAngle(Vector3.forward,-fixedSide,Vector3.up);
        obj.transform.RotateAround(pivot.position,Vector3.up,yaw);
        Debug.Log($"ALTAR LID initial opening direction {-fixedSide}, yaw {yaw:F1}, bounds {BoundsOf(obj)}");
    }

    static void Capture(FirstLightSequence a,float angle,string key)
    {
        var c=a.gameplayCamera;
        c.transform.SetPositionAndRotation(a.view.position,a.view.rotation);
        a.aperture.intensity=angle>0?220:0;
        a.channel.intensity=angle>0?170:0;
        a.wall.intensity=angle>0?670:0;
        a.lever.localRotation=Quaternion.Euler(0,angle,0);
        var rt=new RenderTexture(1280,720,24);
        var request=new RenderPipeline.StandardRequest{destination=rt};
        for(int i=0;i<12;i++)RenderPipeline.SubmitRenderRequest(c,request);
        RenderTexture.active=rt;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
        File.WriteAllBytes($"verification/altar-final-{key}.jpg",image.EncodeToJPG(92));
        RenderTexture.active=null;
        Object.DestroyImmediate(image);Object.DestroyImmediate(rt);
    }
}






