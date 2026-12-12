using System;
using System.IO;
using System.Linq;
using RPG.Core;
using RPG.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BorrowSpringSetup
{
    const string Forest = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Folder = "Assets/_Project/Scenes/Maps/BorrowSpring";
    const string Path = Folder + "/BorrowSpring.unity";

    public static void Run()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path)) throw new InvalidOperationException("Prologue already exists");
        AssetDatabase.CreateFolder("Assets/_Project/Scenes/Maps", "BorrowSpring");
        var source = EditorSceneManager.OpenScene(Forest);
        var original = GameObject.FindWithTag("Player");
        var originalCamera = Camera.main;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var player = Object.Instantiate(original, new Vector3(1, 1.04f, -3.0f), Quaternion.identity);
        player.name = "Geal (prologue prototype)";
        foreach (var component in player.GetComponents<MonoBehaviour>())
        {
            if (component && !(component is PlayerMove) && !(component is ProtagonistMoveAnimation))
                Object.DestroyImmediate(component);
        }
        var camera = Object.Instantiate(originalCamera.gameObject, new Vector3(1, 2.4f, -4.5f), Quaternion.identity).GetComponent<Camera>();
        camera.name = "Main Camera";
        Reference(camera.GetComponent<CameraOrbit>(), "target", player.transform);
        Reference(player.GetComponent<PlayerMove>(), "cameraTransform", camera.transform);
        var spawner = new GameObject("Restore prologue checkpoint").AddComponent<PlayerSpawner>();
        spawner.player = player.transform;
        new GameObject("Prologue session").AddComponent<GameManager>();

        var stone = Mat("Dry old stone", new Color(.23f,.24f,.23f), .17f);
        var timber = Mat("Granary oak", new Color(.26f,.14f,.069f), .22f);
        var copper = Mat("Aged copper", new Color(.64f,.31f,.13f), .35f, .65f);
        var dark = Mat("Dark opening", new Color(.032f,.026f,.02f), .16f);
        var soil = Mat("Yard earth", new Color(.19f,.12f,.066f), .18f);
        var grass = Mat("Wheat sprouts", new Color(.34f,.49f,.16f), .12f);
        var glow = Mat("Conductive stone", new Color(.14f,.11f,.08f), .28f);
        var setup = new GameObject("Borrow Spring sequence").AddComponent<FirstLightSequence>();
        setup.player = player.transform;
        setup.gameplayCamera = camera;
        setup.altar = Node("Light altar", Vector3.zero);
        setup.detent = MakeDetent();

        Box("Floor", new Vector3(0,-.15f,0), new Vector3(8,.3f,10), stone);
        Box("West wall", new Vector3(-4.15f,1.65f,0), new Vector3(.3f,3.3f,10.3f), stone);
        Box("East wall", new Vector3(4.15f,1.65f,0), new Vector3(.3f,3.3f,10.3f), stone);
        Box("North conducting wall", new Vector3(0,1.65f,5.15f), new Vector3(8.6f,3.3f,.3f), stone);
        Box("South wall left", new Vector3(-2.55f,1.65f,-5.15f), new Vector3(3.5f,3.3f,.3f), stone);
        Box("South wall right", new Vector3(2.55f,1.65f,-5.15f), new Vector3(3.5f,3.3f,.3f), stone);
        Box("Door lintel", new Vector3(0,2.9f,-5.15f), new Vector3(1.65f,.8f,.3f), stone);
        Box("Stone roof west", new Vector3(-2.25f,3.34f,0), new Vector3(4.05f,.25f,10.5f), stone);
        Box("Stone roof east", new Vector3(2.25f,3.34f,0), new Vector3(4.05f,.25f,10.5f), stone);
        Box("Roof over entrance", new Vector3(0,3.34f,-2.8f), new Vector3(.5f,.25f,4.9f), stone);
        setup.door = Node("Door hinge", new Vector3(-.8f,1.25f,-5.15f));
        var door = Box("Old oak door", new Vector3(0,1.25f,-5.15f), new Vector3(1.6f,2.5f,.16f), timber);
        door.transform.SetParent(setup.door, true);
        setup.exit = Node("Door interaction", new Vector3(0, .85f,-4.8f));

        var baseCollider = Cylinder("Stone pedestal", new Vector3(0,.425f,0), .92f,.85f,stone);
        Ring(stone);
        Cylinder("Aperture recess", new Vector3(0,.853f,0), .745f,.025f,dark);
        Half("Fixed shutter", .895f, 180, dark);
        setup.lever = Node("Rotating copper shutter pivot", new Vector3(0,.926f,0));
        Half("Copper shutter", 0, 0, copper).SetParent(setup.lever, false);
        for (int i=0;i<=6;i++)
        {
            float a = (i * 30f + 90f) * Mathf.Deg2Rad;
            var mark = Box("Detent mark " + i, new Vector3(Mathf.Cos(a)*.595f,.956f,-Mathf.Sin(a)*.595f),new Vector3(.09f,.012f,.027f),copper,false);
            mark.transform.rotation = Quaternion.Euler(0, i*30f+90,0);
        }
        var handle = Box("18 cm copper handle", new Vector3(.28f,.993f,.08f), new Vector3(.18f,.065f,.067f), copper,false);
        handle.transform.SetParent(setup.lever, true);
        setup.pin = Cylinder("Locking pin", new Vector3(.59f,.967f,-.34f),.055f,.13f,copper,false).transform;
        setup.view = Node("Altar inspection camera", new Vector3(1.3f,1.83f,-1.52f));
        setup.view.rotation = Quaternion.LookRotation(new Vector3(0,.89f,.05f)-setup.view.position);

        setup.records = Node("Agreement interaction",new Vector3(-2.45f,.92f,-2.03f));
        Box("Ledger desk",new Vector3(-2.72f,.51f,-2.13f),new Vector3(1.4f,1.02f,.72f),timber);
        Box("Open letter",new Vector3(-2.84f,1.035f,-2.14f),new Vector3(.31f,.02f,.23f),copper,false);
        setup.wheat = Node("Sprouted seed dish",new Vector3(-2.25f,1.05f,-2.12f));
        Cylinder("Clay dish",setup.wheat.position,.24f,.035f,soil,false);
        for (int i=0;i<7;i++) Box("Wheat shoot",setup.wheat.position + new Vector3((i-3)*.025f,.045f,0), new Vector3(.007f,.073f,.007f),grass,false);
        Person("Master",new Vector3(-2.07f,0,-1.16f),timber,stone,1.7f);
        Lamp(new Vector3(-3.14f,1.14f,-2.15f), new Color(1,.62f,.32f),125,5.5f);
        setup.aperture = Lamp(new Vector3(0,1.02f,0), new Color(1,.66f,.24f),0,4f);
        setup.channel = Lamp(new Vector3(0,.7f,2.5f), new Color(1,.66f,.25f),0,5f);
        setup.wall = Lamp(new Vector3(0,2.5f,3.8f), new Color(1,.69f,.31f),0,7f);
        setup.sun = new GameObject("Borrowed sunlight").AddComponent<Light>();
        setup.sun.type = LightType.Directional;
        setup.sun.color = new Color(1,.78f,.53f);
        setup.sun.transform.rotation = Quaternion.Euler(42,14,0);
        setup.sun.shadows = LightShadows.Soft;
        setup.sun.intensity = 0;
        setup.illuminatedStone = glow;
        var strips = new System.Collections.Generic.List<Renderer>();
        for(int i=0;i<5;i++) strips.Add(Box("Conductive floor section "+i,new Vector3(0,.013f,1.12f+i*.85f),new Vector3(.09f,.025f,.84f),glow,false).GetComponent<Renderer>());
        for(int i=0;i<6;i++) strips.Add(Box("Conductive wall carving "+i,new Vector3(0,.23f+i*.41f,4.985f),new Vector3(.095f+i*.053f,.39f,.024f),glow,false).GetComponent<Renderer>());
        setup.channelSurfaces = strips.ToArray();

        Box("Granary yard", new Vector3(0,-.19f,-13),new Vector3(24,.38f,17),soil);
        Box("Granary main body",new Vector3(7,2.15f,-14),new Vector3(5,4.3f,7),timber);
        Box("Granary foundation",new Vector3(7,.24f,-14),new Vector3(5.25f,.48f,7.3f),stone);
        Box("Yard left boundary",new Vector3(-11.8f,1,-13),new Vector3(.4f,2,17),stone);
        Box("Yard right boundary",new Vector3(11.8f,1,-13),new Vector3(.4f,2,17),stone);
        Box("Yard far boundary",new Vector3(0,1,-21.4f),new Vector3(24,2,.4f),stone);
        Box("Yard north left boundary",new Vector3(-8,1,-5),new Vector3(8,2,.35f),stone);
        Box("Yard north right boundary",new Vector3(8,1,-5),new Vector3(8,2,.35f),stone);
        setup.courtyardWitnesses = new GameObject("Courtyard witnesses");
        Person("Aislin",new Vector3(-1.7f,0,-9),copper,timber,1.08f).SetParent(setup.courtyardWitnesses.transform,true);
        Person("Granary worker",new Vector3(2.9f,0,-11.5f),timber,stone,1.69f).SetParent(setup.courtyardWitnesses.transform,true);
        for(int x=0;x<4;x++) for(int z=0;z<7;z++)
        {
            var patch = Box("Yard wheat",new Vector3(-7.3f+x*.44f,.22f,-10.5f-z*.43f),new Vector3(.135f,.44f,.135f),grass,false);
            patch.transform.Rotate(0,(x*17+z*31)%90,8);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, Path)) throw new IOException("Could not save BorrowSpring");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Path,true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("BORROW SPRING scene created");
    }

    static void Reference(Component owner,string name,Object value)
    {
        var data=new SerializedObject(owner);
        data.FindProperty(name).objectReferenceValue=value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material Mat(string name,Color color,float smooth,float metal=0)
    {
        var m=new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Smoothness",smooth);
        m.SetFloat("_Metallic",metal);
        if(name=="Conductive stone") m.SetColor("_EmissiveColor",new Color(.001f,.001f,.001f));
        HDMaterial.ValidateMaterial(m);
        AssetDatabase.CreateAsset(m,$"{Folder}/{name}.mat");
        return m;
    }

    static Transform Node(string name,Vector3 pos) { var g=new GameObject(name);g.transform.position=pos;return g.transform; }
    static GameObject Primitive(string name,PrimitiveType kind,Vector3 pos,Vector3 size,Material mat,bool solid)
    {
        var g=GameObject.CreatePrimitive(kind);
        g.name=name; g.transform.position=pos;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Box(string n,Vector3 p,Vector3 s,Material m,bool solid=true)=>Primitive(n,PrimitiveType.Cube,p,s,m,solid);
    static GameObject Cylinder(string n,Vector3 p,float d,float h,Material m,bool solid=true)=>Primitive(n,PrimitiveType.Cylinder,p,new Vector3(d,h*.5f,d),m,solid);

    static void Ring(Material mat) => Disc("1.4 m carved stone rim",.87f,0,360,.375f,.7f,.14f,mat);
    static Transform Half(string name,float y,int start,Material mat)=>Disc(name,y,start,180,.0f,.374f,.026f,mat);

    static Transform Disc(string name,float y,int start,int arc,float inner,float outer,float depth,Material mat)
    {
        const int slices = 60;
        var vertices=new System.Collections.Generic.List<Vector3>();
        var triangles=new System.Collections.Generic.List<int>();
        for(int i=0;i<=slices;i++)
        {
            float a=(start+arc*i/(float)slices)*Mathf.Deg2Rad;
            Vector3 d=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
            vertices.Add(d*inner);vertices.Add(d*outer);vertices.Add(d*inner-Vector3.up*depth);vertices.Add(d*outer-Vector3.up*depth);
        }
        void Quad(int a,int b,int c,int d) { triangles.AddRange(new[]{a,b,c,a,c,d}); }
        for(int i=0;i<slices;i++)
        {
            int o=i*4;
            Quad(o,o+1,o+5,o+4);
            Quad(o+1,o+3,o+7,o+5);
            Quad(o+2,o,o+4,o+6);
            Quad(o+3,o+2,o+6,o+7);
        }
        Quad(0,2,3,1); int end=slices*4;Quad(end,end+1,end+3,end+2);
        var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,$"{Folder}/{name}.asset");
        var node=Node(name,new Vector3(0,y,0));
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return node;
    }

    static Transform Person(string name,Vector3 spot,Material outfit,Material head,float height)
    {
        var root=Node(name,spot);
        Primitive("Coat",PrimitiveType.Capsule,spot+Vector3.up*height*.43f,new Vector3(.42f,height*.44f,.32f),outfit,false).transform.SetParent(root,true);
        Primitive("Head",PrimitiveType.Sphere,spot+Vector3.up*height*.91f,new Vector3(.23f,.26f,.22f),head,false).transform.SetParent(root,true);
        return root;
    }

    static Light Lamp(Vector3 pos,Color color,float intensity,float range)
    {
        var l=Node("Practical light",pos).gameObject.AddComponent<Light>();
        l.type=LightType.Point;l.intensity=intensity;l.color=color;l.range=range;
        return l;
    }

    static AudioClip MakeDetent()
    {
        string path=Folder+"/Copper detent.wav";
        const int rate=22050, count=2700;
        using(var writer=new BinaryWriter(File.Create(path)))
        {
            void Id(string value)=>writer.Write(System.Text.Encoding.ASCII.GetBytes(value));
            Id("RIFF");writer.Write(36+count*2);Id("WAVE");Id("fmt ");writer.Write(16);
            writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
            Id("data");writer.Write(count*2);
            var random=new System.Random(43);
            for(int i=0;i<count;i++)
            {
                double t=i/(double)rate;
                double sound=(.54*Math.Sin(2*Math.PI*224*t)+.20*Math.Sin(2*Math.PI*970*t)+.20*(random.NextDouble()*2-1))*Math.Exp(-t*47);
                writer.Write((short)(sound*22000));
            }
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}

