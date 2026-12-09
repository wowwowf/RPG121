using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NorthBankSurvey
{
    const string Map = "Assets/_Project/Scenes/Maps/NorthGateSanctum/";
    const string Scene = Map + "NorthGate_Sanctum.unity";
    static Transform group;
    static Terrain terrain;

    static Vector3 Ground(float x, float z, float offset)
    {
        var point = new Vector3(x, 0, z);
        point.y = terrain.SampleHeight(point) + terrain.transform.position.y + offset;
        return point;
    }

    // Fit the scan using its evaluated world bounds, including the FBX import rotation.
    static void SetPiece(string model, string material, Vector3 baseCentre, Vector3 dimensions, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Map + model + ".fbx");
        var anchor = new GameObject(Path.GetFileName(model)).transform;
        anchor.SetParent(group);
        var modelObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, anchor);
        var renderer = modelObject.GetComponentInChildren<MeshRenderer>();
        var b = renderer.bounds;
        Vector3 bottom = b.center - Vector3.up * b.extents.y;
        modelObject.transform.position -= bottom;
        anchor.localScale = new Vector3(dimensions.x / b.size.x, dimensions.y / b.size.y, dimensions.z / b.size.z);
        anchor.SetPositionAndRotation(baseCentre, Quaternion.Euler(0, yaw, 0));
        if (model.StartsWith("Scans/") && !renderer.GetComponent<Collider>()) renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Map + material + ".mat");
    }

    static void Stone(int variant, float x, float z, float buried, Vector3 size, float yaw)
    {
        SetPiece("Scans/rock_moss_set_01_" + variant, "rock_moss_set_01", Ground(x,z,buried-.30f), size, yaw);
    }

    static void Skylight(string name, Vector3 from, Vector3 target, Color color, float power, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(group);
        go.transform.position = from;
        go.transform.LookAt(target);
        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.renderMode = LightRenderMode.ForcePixel;
        light.color = color;
        light.intensity = power;
        light.spotAngle = width;
        light.innerSpotAngle = width * .47f;
        light.range = Vector3.Distance(from,target) * 1.8f;
        light.shadows = LightShadows.Soft;
        light.shadowBias = .018f;
        light.shadowNormalBias = .18f;
    }

    static void Rills()
    {
        // Adjacent shallow pools follow the low ground. Break their edges into exposed soil.
        var vertices = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var indices = new System.Collections.Generic.List<int>();
        foreach (var basin in new [] {
            new Vector4(127.2f,178.5f,1.16f,2.4f),new Vector4(128.8f,183.1f,1.32f,2.75f),
            new Vector4(127.2f,188.4f,.98f,2.25f),new Vector4(128.1f,194.7f,1.53f,3.2f)})
        {
            int start=vertices.Count;
            const int across=12, along=40;
            for(int i=0;i<=along;i++)
            {
                float a=i/(float)along, z=basin.y+(a-.5f)*2*basin.w;
                float w=basin.z*Mathf.Sqrt(Mathf.Sin(a*Mathf.PI)*.999f+.001f);
                for(int j=0;j<=across;j++)
                {
                    float b=j/(float)across*2-1;
                    float x=basin.x+.26f*Mathf.Sin(a*4.7f+basin.y)+b*w*(.72f+.44f*Mathf.PerlinNoise(z*1.6f,b+5));
                    vertices.Add(new Vector3(x,Ground(basin.x,basin.y,.105f).y,z));
                    uv.Add(new Vector2(Mathf.Max(Mathf.Abs(b),Mathf.Pow(Mathf.Abs(2*a-1),4)),a));
                    int v=start+i*(across+1)+j;
                    if(j<across && i<along) indices.AddRange(new[]{v,v+across+1,v+1,v+1,v+across+1,v+across+2});
                }
            }
        }
        var mesh=new Mesh();
        mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        string path=Map+"Fieldwork/Spring runoff.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
        else{EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);}
        var go=new GameObject("Rain pools in worn track");go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh=saved;
        var r=go.AddComponent<MeshRenderer>(); r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Map+"Fieldwork/Creek bed reflections.mat");
    }

    static void RecordTable()
    {
        Vector3 site=Ground(125.15f,186.85f,-.10f);
        for (int i=-1;i<=1;i+=2)
            SetPiece("Scans/rock_moss_set_01_"+(i+2),"rock_moss_set_01",new Vector3(site.x+i*.46f,site.y-.45f,site.z),new Vector3(.90f,1.41f,1.02f),i*11);
        string dir=Map+"Fieldwork/";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Daymark stone.mat");
        if(!mat){mat=new Material(Shader.Find("NorthGate/Inscribed daylight register"));AssetDatabase.CreateAsset(mat,dir+"Daymark stone.mat");}
        mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Scenes/Maps/NorthGateFinal/rock_face_03_diff.jpg"));
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Scenes/Maps/NorthGateFinal/rock_face_03_nor_gl.jpg"));EditorUtility.SetDirty(mat);

        var corners=new [] {new Vector2(-.78f,-.39f),new Vector2(-.63f,-.49f),new Vector2(.66f,-.49f),
            new Vector2(.80f,-.32f),new Vector2(.76f,.39f),new Vector2(.65f,.50f),new Vector2(-.69f,.47f),new Vector2(-.80f,.29f)};
        var v=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var tri=new System.Collections.Generic.List<int>();
        for(int layer=0;layer<4;layer++)
        {
            float y=new[]{-.14f,-.11f,.105f,.13f}[layer], s=(layer==0||layer==3)?.964f:1f;
            for(int i=0;i<corners.Length;i++)
            {
                var c=corners[i]*s;v.Add(new Vector3(c.x,y,c.y)); uv.Add(c+Vector2.one*.5f);
                if(layer>0){int a=(layer-1)*8+i,b=(layer-1)*8+(i+1)%8;
                    tri.AddRange(new[]{a,a+8,b,b,a+8,b+8});}
            }
        }
        for(int i=1;i<7;i++)tri.AddRange(new[]{24,24+i+1,24+i,0,i,i+1});
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        string path=dir+"Chipped recording table.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
        var g=new GameObject("Daylight register - old stone table");g.transform.SetParent(group);g.transform.position=site+Vector3.up*.98f;
        g.transform.rotation=Quaternion.Euler(0,-21,0);g.AddComponent<MeshFilter>().sharedMesh=saved;
        g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<MeshCollider>().sharedMesh=saved;
        var target=g.transform.TransformPoint(new Vector3(-.09f,.132f,-.08f));
        Skylight("Last strip of morning light",target+new Vector3(-1.4f,2.2f,.2f),target,new Color(1,.90f,.72f),5.3f,32);
        var light=group.GetChild(group.childCount-1).GetComponent<Light>();
        var cookie=new Texture2D(128,128,TextureFormat.RGBA32,false,true);
        cookie.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){
            float u=Mathf.Abs((x-63.5f)/64f),w=Mathf.Abs((y-63.5f)/64f);
            float a=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.064f,u)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,.80f,w)));
            cookie.SetPixel(x,y,new Color(a,a,a,a));}
        cookie.Apply();path=dir+"Roof slit cookie.asset";
        var src=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!src){AssetDatabase.CreateAsset(cookie,path);src=cookie;}else{EditorUtility.CopySerialized(cookie,src);UnityEngine.Object.DestroyImmediate(cookie);EditorUtility.SetDirty(src);}
        light.cookie=src;
    }

    static Material Groundcover(string id)
    {
        string prefix=Map+"Fieldwork/"+id;
        var m=AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat");
        if(!m){m=new Material(Shader.Find("NorthGate/Scanned ruin assets"));AssetDatabase.CreateAsset(m,prefix+".mat");}
        foreach(var pair in new[]{("_MainTex","diff"),("_BumpMap","nor_gl"),("_Mask","arm")})
        {
            string path=prefix+"_"+pair.Item2+"_1k.jpg";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(pair.Item2=="nor_gl" && importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}
            if(pair.Item2=="arm" && importer.sRGBTexture){importer.sRGBTexture=false;importer.SaveAndReimport();}
            m.SetTexture(pair.Item1,AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        m.SetColor("_Tint",id.StartsWith("grass")?new Color(.70f,.85f,.68f):new Color(.91f,.96f,1));
        m.shader=Shader.Find("NorthGate/Scanned fronds");
        m.SetFloat("_PetalTint",id=="flower_heliophila"?1f:0f);m.SetTexture("_Mask",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_alpha_1k.jpg"));m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static void PlantBanks()
    {
        string flower="flower_heliophila",grass="grass_medium_02";
        Groundcover(flower);Groundcover(grass);Groundcover("moss_01");
        foreach(string name in new[]{"Indigo petals","Flower stems","Luminous pollen"}){
            var old=GameObject.Find(name);if(old)old.GetComponent<MeshRenderer>().enabled=false;
        }
        Physics.SyncTransforms();
        var mossRng=new System.Random(340);
        for(int bed=0;bed<34;bed++)
        {
            float z=172+bed*1.14f, x=128+(bed%2==0?-1:1)*(2.9f+(float)mossRng.NextDouble()*2.2f);
            for(int j=0;j<5;j++)
            {
                float xx=x+(float)mossRng.NextDouble()*1.4f-.7f,zz=z+(float)mossRng.NextDouble()*1.8f-.9f;
                if(!Physics.Raycast(Ground(xx,zz,3.4f),Vector3.down,out var hit,4f,~0,QueryTriggerInteraction.Ignore) || hit.normal.y<.48f) continue;
                float w=.31f+(float)mossRng.NextDouble()*.65f;
                SetPiece("Fieldwork/moss_01_"+(j%3),"Fieldwork/moss_01",hit.point+hit.normal*.024f,new Vector3(w,.07f+w*.08f,w*.83f),mossRng.Next(360));
                var tuft=group.GetChild(group.childCount-1);
                tuft.rotation=Quaternion.FromToRotation(Vector3.up,hit.normal)*tuft.rotation;
            }
        }
        var carpet=new System.Random(611);
        foreach(var patch in new[]{new Vector3(131.3f,181.5f,1.12f),new Vector3(130.3f,184.4f,1.43f),new Vector3(125.2f,191.5f,1.1f)})
        {
            for(int i=0;i<36;i++){
                float a=(float)carpet.NextDouble()*Mathf.PI*2;
                float r=Mathf.Sqrt((float)carpet.NextDouble())*patch.z;
                float x=patch.x+Mathf.Cos(a)*r,z=patch.y+Mathf.Sin(a)*r*1.55f;
                var start=Ground(x,z,1.3f);
                if(!Physics.Raycast(start,Vector3.down,out var hit,2f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.68f)continue;
                float width=.40f+.33f*(float)carpet.NextDouble();
                SetPiece("Fieldwork/flower_heliophila_"+i%3,"Fieldwork/flower_heliophila",hit.point-Vector3.up*.012f,
                    new Vector3(width,width*.72f,width*.92f),carpet.Next(360));
            }
        }
        var rng=new System.Random(201);
        for(int k=0;k<35;k++)
        {
            float z=170+k*1.05f,x=128+(k%3==0?-1:1)*(2.2f+(float)rng.NextDouble()*2.5f);
            for(int j=0;j<12;j++)
            {
                float xx=x+(float)rng.NextDouble()*2.1f-1.05f,zz=z+(float)rng.NextDouble()*2.7f-1.35f;
                bool blooms=(k%4!=2 && j%3!=0);
                string id=blooms?flower:grass;
                float w=blooms?.27f+(float)rng.NextDouble()*.42f:.40f+(float)rng.NextDouble()*.61f;
                SetPiece("Fieldwork/"+id+"_"+(j%3),"Fieldwork/"+id,Ground(xx,zz,.035f),new Vector3(w,w*(blooms?.91f:.65f),w*.92f),rng.Next(360));
            }
        }
    }

    static void RockReturns()
    {
        var verts=new List<Vector3>();
        var inds=new List<int>();
        var uv=new List<Vector2>();
        foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>())
        {
            if (!f.name.StartsWith("coastal_cliff_02") && !f.name.StartsWith("rock_moss_set_01"))continue;
            var m=f.sharedMesh;
            if(!m)continue;
            var r=f.GetComponent<Renderer>();
            if(!r || !r.enabled || r.bounds.center.z<160 || r.bounds.center.z>235)continue;
            var src=m.vertices;
            var points=new Dictionary<Vector3Int,int>();var canonical=new int[src.Length];
            for(int i=0;i<src.Length;i++){
                var key=Vector3Int.RoundToInt(src[i]*50000f);
                if(!points.TryGetValue(key,out int id)){id=i;points[key]=id;}
                canonical[i]=id;
            }
            var edges=new HashSet<(int,int)>();
            var tri=m.triangles;
            for(int i=0;i<tri.Length;i+=3)for(int j=0;j<3;j++){
                int a=canonical[tri[i+j]],b=canonical[tri[i+(j+1)%3]];
                if(a==b)continue;
                var e=(Mathf.Min(a,b),Mathf.Max(a,b));if(!edges.Add(e))edges.Remove(e);
            }
            foreach(var edge in edges)
            {
                Vector3 a=f.transform.TransformPoint(src[edge.Item1]),b=f.transform.TransformPoint(src[edge.Item2]);
                var centre=(a+b)*.5f;if(Mathf.Abs(centre.x-128)<2.4f)continue;
                Vector3 c=Ground(a.x,a.z,-.14f),d=Ground(b.x,b.z,-.14f);
                float relief=Mathf.Max(a.y-c.y,b.y-d.y);if(relief<.17f || relief>1.8f || Vector3.Distance(a,b)<.018f)continue;
                // Narrow rock returns disappear into the bank without closing the playable passage.
                int n=verts.Count;verts.AddRange(new[]{a,b,c,d});
                foreach(var pt in new[]{a,b,c,d})uv.Add(new Vector2(pt.x+pt.z,pt.y)*.53f);
                bool reverse=Vector3.Dot(Vector3.Cross(b-a,c-a),centre-r.bounds.center)<0;
                inds.AddRange(reverse?new[]{n,n+2,n+1,n+2,n+3,n+1}:new[]{n,n+1,n+2,n+2,n+1,n+3});
            }
        }
        if(inds.Count==0)return;
        var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(inds,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        string dir=Map+"Fieldwork/",path=dir+"Exposed rock foundations.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
        var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Rock face returns.mat");
        if(!mat){
            mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(dir+"Quarried and fractured masonry.mat"));
            AssetDatabase.CreateAsset(mat,dir+"Rock face returns.mat");}
        string rock="Assets/_Project/Scenes/Maps/NorthGateFinal/rock_face_03_";
        mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(rock+"diff.jpg"));
        mat.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(rock+"nor_gl.jpg"));
        mat.SetTexture("_ARM",AssetDatabase.LoadAssetAtPath<Texture2D>(rock+"arm.jpg"));
        mat.SetFloat("_Scale",2.9f);mat.SetColor("_Color",new Color(.51f,.57f,.55f));EditorUtility.SetDirty(mat);
        var go=new GameObject("Rock returns beneath eroded ledges");go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh=saved;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }

    static void RootFan()
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
        Vector3 foot=Ground(133,187,-.1f);
        void Branch(Vector3[] anchors,float radius,float endRadius,int seed)
        {
            int first=v.Count; const int sides=16;
            int segments=(anchors.Length-1)*10;
            Vector3 right=Vector3.right,last=foot+anchors[0];float distance=0;
            for(int j=0;j<=segments;j++)
            {
                float s=Mathf.Min(j/10f,anchors.Length-1.00001f);int k=(int)s;float t=s-k;
                Vector3 b=anchors[k],c=anchors[k+1],a=anchors[Mathf.Max(0,k-1)],d=anchors[Mathf.Min(k+2,anchors.Length-1)];
                Vector3 v2=2*a-5*b+4*c-d,v3=3*b-3*c+d-a;
                Vector3 p=foot+.5f*(2*b+(c-a)*t+v2*t*t+v3*t*t*t);
                var axis=(c-a+2*v2*t+3*v3*t*t).normalized;
                right=Vector3.ProjectOnPlane(right,axis).normalized;
                if(right.sqrMagnitude<.5f)right=Vector3.Cross(axis,Vector3.up).normalized;
                var up=Vector3.Cross(axis,right);
                distance+=Vector3.Distance(p,last);last=p;
                float along=j/(float)segments;
                for(int h=0;h<=sides;h++)
                {
                    float angle=2*Mathf.PI*h/sides;
                    float ridges=1+.12f*Mathf.Sin(5*angle+along*4+seed)+.055f*Mathf.Sin(9*angle+along*9);
                    var offset=right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                    float r=Mathf.Lerp(radius,endRadius,Mathf.Pow(along,.77f))*ridges;
                    v.Add(p+offset*r);uv.Add(new Vector2(h/(float)sides*Mathf.Max(.6f,radius*3),distance*.65f));
                    int n=first+j*(sides+1)+h;
                    if(j<segments && h<sides)idx.AddRange(new[]{n,n+1,n+sides+1,n+1,n+sides+2,n+sides+1});
                }
            }
        }
        Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        Branch(new[]{V(1,6.1f,1),V(.8f,4.8f,.2f),V(-.2f,3.65f,.1f),V(-1.7f,2.35f,-.4f),V(-1.9f,1.33f,-1.5f),V(-2.9f,.55f,-2.1f),V(-3.7f,-1.15f,-2.6f)},.29f,.06f,4);
        Branch(new[]{V(2.2f,8.8f,2),V(1.5f,6.4f,1),V(1.65f,4.3f,.25f),V(1.0f,3.2f,-.5f),V(1.5f,2.1f,-1.02f),V(2.3f,1.05f,-2.2f),V(2.55f,-.75f,-3.6f)},.48f,.09f,8);
        Branch(new[]{V(1.5f,5.8f,.6f),V(.55f,5.3f,.4f),V(-.34f,5.4f,.6f),V(-1.7f,6.4f,.8f),V(-2.8f,6.5f,.6f),V(-4.25f,7.25f,.9f),V(-5.4f,7.5f,1.4f)},.27f,.018f,1);
        Branch(new[]{V(-1.7f,6.4f,.8f),V(-2.0f,6.6f,.2f),V(-2.3f,7.65f,.1f),V(-3.05f,8.1f,-.25f)},.13f,.017f,5);
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        var path=Map+"Fieldwork/Alder root fan.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
        var go=new GameObject("Exposed buttresses of the northern alder");go.transform.SetParent(group);
        go.AddComponent<MeshFilter>().sharedMesh=saved;go.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Map+"Fieldwork/bark_willow.mat");
    }

    static void FilteredDaylight()
    {
        string path=Map+"Fieldwork/Filtered skylight.asset";
        const int size=192;
        var image=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
        image.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float u=x/(size-1f),v=y/(size-1f);
            float branches=Mathf.PerlinNoise(u*3.7f+2.3f,v*4.1f+5)*.50f
                         +Mathf.PerlinNoise(u*11.6f+.9f,v*10.2f)*.33f
                         +Mathf.PerlinNoise(u*26.5f,v*23.7f+.5f)*.17f;
            float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.5f,Vector2.Distance(new Vector2(u,v),Vector2.one*.5f)));
            float light=edge*(.13f+.87f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.62f,branches)));
            image.SetPixel(x,y,new Color(light,light,light,light));
        }
        image.Apply();
        var saved=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!saved){AssetDatabase.CreateAsset(image,path);saved=image;}else{EditorUtility.CopySerialized(image,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(image);}
        foreach(string name in new[]{"Raking light on the wet bank","Sky break across the exposed roots","Canopy reflection on meadow flowers"})
        {
            var l=GameObject.Find(name).GetComponent<Light>(); l.cookie=saved;l.intensity*=1.68f;
        }
    }

    static Material RootMaterial(string id)
    {
        string basePath=Map+"Fieldwork/"+id;
        var m=AssetDatabase.LoadAssetAtPath<Material>(basePath+".mat");
        if(!m){m=new Material(Shader.Find("NorthGate/Scanned ruin assets"));AssetDatabase.CreateAsset(m,basePath+".mat");}
        foreach(var p in new[]{("_MainTex","diff"),("_BumpMap","nor_gl"),("_Mask","arm")})
        {
            string tex=basePath+"_"+p.Item2+"_2k.jpg"; var imp=(TextureImporter)AssetImporter.GetAtPath(tex);
            if(p.Item2=="nor_gl" && imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}
            if(p.Item2=="arm" && imp.sRGBTexture){imp.sRGBTexture=false;imp.SaveAndReimport();}
            m.SetTexture(p.Item1,AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
        }
        m.SetColor("_Tint",new Color(.76f,.82f,.75f));m.SetFloat("_Wet",.23f);EditorUtility.SetDirty(m);return m;
    }
    // Use the local relief of each scan and let its perimeter sink beneath the sloping bank.
    static void FitRootToBank(string id, int variant, string material, Vector3 centre, Vector3 size, float yaw, int index)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Map+"Fieldwork/"+id+"_"+variant+".fbx");
        var sample=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var filter=sample.GetComponentInChildren<MeshFilter>();
        var source=filter.sharedMesh;
        var points=source.vertices;
        for(int i=0;i<points.Length;i++) points[i]=filter.transform.TransformPoint(points[i]);
        var bounds=new Bounds(points[0],Vector3.zero);
        foreach(var point in points)bounds.Encapsulate(point);
        var turn=Quaternion.Euler(0,yaw,0);
        for(int i=0;i<points.Length;i++){
            var delta=points[i]-bounds.center;
            float u=delta.x/bounds.size.x,v=delta.z/bounds.size.z;
            var offset=turn*new Vector3(u*size.x,0,v*size.z);
            float height=(points[i].y-bounds.min.y)/bounds.size.y;
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.49f,Mathf.Max(Mathf.Abs(u),Mathf.Abs(v))));
            float lift=(height-.38f)*size.y-edge*.32f;
            points[i]=Ground(centre.x+offset.x,centre.z+offset.z,lift);
        }
        var mesh=UnityEngine.Object.Instantiate(source);
        mesh.vertices=points;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        string path=Map+"Fieldwork/Embedded root "+index+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);}
        else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
        UnityEngine.Object.DestroyImmediate(sample);
        var obj=new GameObject("Roots following the bank");obj.transform.SetParent(group);
        obj.AddComponent<MeshFilter>().sharedMesh=saved;
        obj.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Map+"Fieldwork/"+material+".mat");
    }

    static void RootTangles()
    {
        RootMaterial("root_cluster_01");RootMaterial("pine_roots_a");RootMaterial("pine_roots_b");
        FitRootToBank("root_cluster_01",0,"root_cluster_01",Ground(131.7f,184.8f,0),new Vector3(4.8f,.9f,3.1f),-16,0);
        FitRootToBank("root_cluster_01",0,"root_cluster_01",Ground(123.24f,179.3f,0),new Vector3(3.8f,.78f,2.2f),82,1);
        var locations=new[]{new Vector4(125.7f,176.8f,2.8f,16),new Vector4(130.2f,178.8f,2.6f,-27),
            new Vector4(130.6f,183.8f,3.2f,32),new Vector4(124.8f,188.7f,2.9f,67),
            new Vector4(131.2f,191.3f,3.2f,106),new Vector4(124.8f,196.5f,3.4f,-61)};
        for(int i=0;i<locations.Length;i++){
            var p=locations[i];
            FitRootToBank("pine_roots",i%2,"pine_roots_"+(i%2==0?"a":"b"),Ground(p.x,p.y,0),new Vector3(p.z,.27f,p.z*.54f),p.w,i+2);
        }
    }
    static void ForestBeyondGate()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/AncientForest_ScotsPine.prefab");
        foreach(var point in new[]{new Vector4(122.4f,214f,9.1f,73),new Vector4(132.4f,221f,13.6f,154),
               new Vector4(125.1f,226f,11.4f,23),new Vector4(135.4f,231f,13f,271),new Vector4(117.7f,221.5f,12.7f,318)})
        {
            var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
            var renderers=tree.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)throw new InvalidOperationException("Pine has no renderers");
            var bounds=renderers[0].bounds;
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float factor=point.z/Mathf.Max(.1f,bounds.size.y);
            var pivot=tree.transform.position;
            var baseOffset=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-pivot;
            var turn=Quaternion.AngleAxis(point.w,Vector3.up);
            tree.transform.localScale*=factor;
            tree.transform.rotation=turn*tree.transform.rotation;
            tree.transform.position=Ground(point.x,point.y,-.13f)-turn*(baseOffset*factor);
        }
    }

    static void BakeBankContact()
    {
        const int width=144,depth=288,rays=12;
        var texture=new Texture2D(width,depth,TextureFormat.RGBA32,false,true);
        texture.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[width*depth];
        var dirs=new Vector3[rays];
        for(int i=0;i<rays;i++){
            float y=.18f+.73f*(i+.5f)/rays;
            float horiz=Mathf.Sqrt(1-y*y),angle=i*2.399963f;
            dirs[i]=new Vector3(Mathf.Cos(angle)*horiz,y,Mathf.Sin(angle)*horiz);
        }
        Physics.SyncTransforms();
        for(int j=0;j<depth;j++)for(int i=0;i<width;i++){
            float x=110+(i+.5f)*36/width,z=151+(j+.5f)*72/depth;
            var origin=Ground(x,z,.115f);
            float open=0;
            foreach(var d in dirs){
                if(!Physics.Raycast(origin,d,out var hit,3.6f,~0,QueryTriggerInteraction.Ignore)
                  || hit.collider.GetComponentInParent<CharacterController>()) open+=1;
                else open+=Mathf.SmoothStep(.08f,1,hit.distance/3.6f);
            }
            float value=open/rays;
            pixels[i+j*width]=new Color(value,value,value,1);
        }
        texture.SetPixels32(pixels);texture.Apply();
        string path=Map+"Fieldwork/Bank contact visibility.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(saved){EditorUtility.CopySerialized(texture,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(texture);}
        else{AssetDatabase.CreateAsset(texture,path);saved=texture;}
        var floor=GameObject.Find("Rainwashed moss and leaf litter").GetComponent<Renderer>().sharedMaterial;
        floor.SetTexture("_Contact",saved);EditorUtility.SetDirty(floor);
    }

    static void RecordingShelter()
    {
        const string dir=Map+"Fieldwork/";
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
        Vector3 site=Ground(125.15f,186.85f,-.10f);
        var rng=new System.Random(66);
        float Rand(float amount)=>((float)rng.NextDouble()-.5f)*amount;
        void Stone(Vector3 centre,Vector3 size,float tilt=0)
        {
            // Two broken corners per face catch the light even at grazing angles.
            float a=size.x*.5f,b=size.z*.5f,cut=Mathf.Min(a,b)*.16f;
            var outline=new[]{new Vector2(-a+cut,-b),new Vector2(a-cut,-b),new Vector2(a,-b+cut),
                new Vector2(a,b-cut),new Vector2(a-cut,b),new Vector2(-a+cut,b),new Vector2(-a,b-cut),new Vector2(-a,-b+cut)};
            int start=vertices.Count;
            var rotation=Quaternion.Euler(0,Rand(2),tilt);
            for(int level=0;level<4;level++)
            {
                float sign=level<2?-1:1;
                float h=sign*(size.y*.5f-((level==1||level==2)?.032f:0));
                for(int n=0;n<8;n++)
                {
                    Vector2 c=outline[n]*(level==0||level==3?.966f:1);
                    var v=centre+rotation*new Vector3(c.x+Rand(.015f),h+Rand(.023f),c.y+Rand(.015f));
                    vertices.Add(v);uv.Add(new Vector2(v.x+v.z,v.y));
                    int i=start+8*level+n,j=start+8*level+(n+1)%8;
                    if(level>0)triangles.AddRange(new[]{i-8,i,j-8,j-8,i,j});
                }
            }
            for(int n=1;n<7;n++)triangles.AddRange(new[]{start+24,start+24+n+1,start+24+n,start,start+n,start+n+1});
        }
        // The remaining L-shaped walls leave the whole eastern side open to the road.
        void Course(float start,float end,int row,bool west)
        {
            float p=start;
            for(int n=0;p<end-.008f;n++)
            {
                float step=Mathf.Min(end-p,(n==0 && row%2==1?.43f:.77f)+Rand(.18f));
                if(end-p-step<.23f)step=end-p;
                float m=p+step*.5f;
                Vector3 pos=west?new Vector3(-1.6f,row*.38f+.18f,m):new Vector3(m,row*.38f+.18f,1.54f);
                Vector3 size=west?new Vector3(.54f,.404f,step+.012f):new Vector3(step+.012f,.404f,.54f);
                Stone(site+pos,size);p+=step;
            }
        }
        for(int row=-5;row<8;row++)
        {
            bool window=row>=3 && row<=5;
            if(window){Course(-1.65f,-.85f,row,true);Course(.76f,1.53f,row,true);}
            else Course(-1.65f,1.53f,row,true);
            float end=row<3?1.27f:row<6?1.03f:.79f;
            if(row>=4&&row<6){Course(-1.43f,-.62f,row,false);Course(-.10f,end,row,false);}
            else Course(-1.43f,end,row,false);
        }
        for(int row=-4;row<0;row++)
            Stone(site+new Vector3(.86f,.18f+row*.38f,-1.25f),new Vector3(.55f,.41f,.58f));
        // Flagstones form a stable bench in the hillside and step down at the road.
        for(int ix=0;ix<4;ix++)for(int iz=0;iz<4;iz++){
            var q=site+new Vector3(-1.29f+ix*.63f,-.06f,-1.13f+iz*.68f);
            float y=Ground(q.x,q.z,0).y;
            float top=Mathf.Max(site.y+.08f,Mathf.Min(site.y+.12f,y+.035f))-.035f*Mathf.Max(0,ix-1);
            float baseY=Mathf.Min(y-.13f,top-.14f);
            q.y=(top+baseY)*.5f;
            Stone(q,new Vector3(.64f,top-baseY,.69f));
        }
        // A continuous lintel carries the load over the window.
        Stone(site+new Vector3(-1.60f,2.46f,-.04f),new Vector3(.60f,.23f,2.36f));
        for(int row=0;row<8;row++)
            Stone(site+new Vector3(.86f,.18f+row*.38f,-1.25f),new Vector3(.50f,.38f,.54f));
        Stone(site+new Vector3(-.38f,3.09f,-1.25f),new Vector3(3.05f,.30f,.56f));
        for(int i=0;i<4;i++)
        {
            float z=-1.25f+i*.79f;
            Stone(site+new Vector3(-.39f,3.30f+Rand(.035f),z),new Vector3(3.22f,.18f,.76f),-3.0f);
        }
        var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        string path=dir+"North bank recording shelter.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);}
        else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
        var obj=new GameObject("Remains of the letter house");obj.transform.SetParent(group);
        obj.AddComponent<MeshFilter>().sharedMesh=saved;obj.AddComponent<MeshCollider>().sharedMesh=saved;
        var materialPath=dir+"Recording shelter stone.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!mat){mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(dir+"Rock face returns.mat"));AssetDatabase.CreateAsset(mat,materialPath);}
        mat.SetColor("_Color",new Color(.74f,.77f,.75f));mat.SetFloat("_Scale",1.32f);EditorUtility.SetDirty(mat);
        obj.AddComponent<MeshRenderer>().sharedMaterial=mat;

        // The original gallery shares a level spring line while the ground slopes away
        // toward the road. Carry each exposed pier down to the bedrock.
        vertices.Clear();uv.Clear();triangles.Clear();
        float pierBase=Ground(137,191,-.61f).y;
        for(int n=0;n<4;n++)
        {
            float x=132.8f+n*2.85f,z=190.88f;
            float bottom=Ground(x,z,-.84f).y;
            int courses=Mathf.CeilToInt((pierBase-bottom)/.47f);
            for(int j=0;j<courses;j++){
                float top=pierBase-j*.47f;
                float widening=Mathf.Min(.55f,j*.12f);
                Stone(new Vector3(x,top-.22f,z),new Vector3(1.16f+widening,.51f,1.85f+widening));
            }
        }
        if(vertices.Count>0){
            var foundation=new Mesh();
            foundation.SetVertices(vertices);foundation.SetUVs(0,uv);foundation.SetTriangles(triangles,0);
            foundation.RecalculateNormals();foundation.RecalculateTangents();
            path=dir+"Gallery pier foundations.asset";var footings=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(footings){EditorUtility.CopySerialized(foundation,footings);EditorUtility.SetDirty(footings);UnityEngine.Object.DestroyImmediate(foundation);}
            else{AssetDatabase.CreateAsset(foundation,path);footings=foundation;}
            var support=new GameObject("Stepped gallery pier foundations");support.transform.SetParent(group);
            support.AddComponent<MeshFilter>().sharedMesh=footings;support.AddComponent<MeshRenderer>().sharedMaterial=mat;
            support.AddComponent<MeshCollider>().sharedMesh=footings;
        }
        var slit=GameObject.Find("Last strip of morning light");
        var table=GameObject.Find("Daylight register - old stone table").transform;
        var target=table.TransformPoint(new Vector3(-.09f,.132f,-.08f));
        // Place the emitter immediately under the narrow joint between the roof slabs.
        slit.transform.position=site+new Vector3(-.61f,3.11f,-.06f);
        slit.transform.LookAt(target);
    }

    public static void Build()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            terrain = Terrain.activeTerrain;
            var prior = GameObject.Find("North bank - eroded foundations");
            if (prior) UnityEngine.Object.DestroyImmediate(prior);
            group = new GameObject("North bank - eroded foundations").transform;

            // Expose the foundation as overlapping strata where the hillside meets the wall.
            Stone(4, 133.9f,184.0f,-.9f,new Vector3(4.7f,2.25f,2.5f),-17);
            Stone(2, 135.6f,181.1f,-.8f,new Vector3(3.8f,1.8f,2.8f),32);
            Stone(1, 133.1f,182.2f,-.47f,new Vector3(2.9f,1.02f,1.65f),-24);
            Stone(5, 130.9f,184.2f,-.4f,new Vector3(2.3f,.94f,1.95f),18);
            Stone(1, 124.8f,175.8f,-.45f,new Vector3(2.6f,1.08f,2.25f),49);
            Stone(3, 125.3f,180.2f,-.35f,new Vector3(2.3f,.91f,3.4f),23);
            Stone(0, 125.9f,198.1f,-.72f,new Vector3(3.1f,1.92f,2.8f),-41);
            SetPiece("Scans/tree_stump_02_0","tree_stump_02",Ground(123.7f,180.4f,-.30f),new Vector3(2.9f,2.45f,2.6f),-33);

            // Cover the horizon break behind the open arch with a second, offset rock face.
            SetPiece("Scans/coastal_cliff_02_0","coastal_cliff_02",Ground(116.7f,214,-2.6f),new Vector3(16,11,12),73);
            SetPiece("Scans/coastal_cliff_02_0","coastal_cliff_02",Ground(137.5f,218,-2.8f),new Vector3(15,13,10),-38);

            var rng = new System.Random(3386);
            for (int bed = 0; bed < 12; bed++)
            {
                float z = 172.5f + bed*2.4f;
                float x = bed%3==0 ? 124.0f : 132.7f;
                for (int j=0; j<7; j++)
                {
                    float xx=x+(float)rng.NextDouble()*3-1.5f;
                    float zz=z+(float)rng.NextDouble()*2-1;
                    float w=.50f+(float)rng.NextDouble()*1.15f;
                    SetPiece("Fieldwork/fern_02_"+((j+bed)%4),"Fieldwork/Scanned fern fronds",
                             Ground(xx,zz,-.045f),new Vector3(w,w*.56f,w*.95f),rng.Next(360));
                }
            }
            // The throat of the pass overlaps the sky opening; the buttresses sit on both banks.
            for (int side=-1;side<=1;side+=2)
            {
                for(int tier=0;tier<3;tier++)
                {
                    float x=126.9f+side*(5.4f-.34f*tier);
                    Stone((tier+3+(side+1)/2)%6,x,205.4f,.79f*tier-.52f,new Vector3(3.45f-.4f*tier,2.08f,3.15f-.3f*tier),side*(17+tier*19));
                }
            }
            ForestBeyondGate();
            RootTangles();
            RootFan();
            RockReturns();
            PlantBanks();
            RecordTable();
            RecordingShelter();
            Rills();
            var orbit=new SerializedObject(Camera.main.GetComponent<RPG.Core.CameraOrbit>());
            orbit.FindProperty("pitch").floatValue=-6.4f;
            orbit.FindProperty("pivotOffset").vector3Value = new Vector3(.40f,.73f,0);
            orbit.ApplyModifiedPropertiesWithoutUndo();
            Camera.main.fieldOfView=54;
            Skylight("Canopy reflection on meadow flowers",Ground(131,177,4.3f),Ground(131.15f,180,.3f),new Color(.52f,.79f,1),2.85f,51);
            Skylight("Cold opening above the passage",Ground(127,206,7.8f),Ground(128,211,2.3f),new Color(.35f,.65f,1),3.25f,61);
            Skylight("Light entering the distant passage",Ground(126,198,7),Ground(128,204,.1f),new Color(.38f,.68f,1f),5.8f,51);
            Skylight("Sky break across the exposed roots",Ground(128,183,10),Ground(134,187,4),new Color(.74f,.89f,.96f),4.4f,49);
            Skylight("Raking light on the wet bank",Ground(124,183,5.5f),Ground(130,181,.1f),new Color(.56f,.74f,.8f),2.25f,52);
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>())
                if(l.name=="Opening in canopy"){l.intensity=3.58f;l.color=new Color(.96f,.98f,.92f);}
                else if(l.name=="Light around crown")l.intensity=3.1f;
            Skylight("Sky reflected by damp limestone",Ground(130.8f,190.0f,9.4f),Ground(135.2f,193.1f,4.5f),
                new Color(.77f,.86f,.98f),3.7f,53);
            FilteredDaylight();
            BakeBankContact();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Scene);
            SanctumWorkshop.Inspect();
        }
        catch(Exception e){Debug.LogException(e); EditorApplication.Exit(2);}
    }
}
