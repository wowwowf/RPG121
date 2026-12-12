using System;
using System.IO;
using System.Linq;
using RPG.Core;
using RPG.Map;
using RPG.Save;
using RPG.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class BorrowSpringCheck
{
    const string Key = "BorrowSpringCheck";
    static int deadline, stepFrame;
    static BorrowSpringCheck() => EditorApplication.update += Tick;

    public static void Run()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HUANZHOU_QA_SAVE_PATH")))
            throw new InvalidOperationException("QA save path is required");
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Screens/MainMenu.unity");
        SessionState.SetInt(Key,1);
        EditorApplication.EnterPlaymode();
    }

    static void Advance(int step)
    {
        stepFrame = Time.frameCount;
        SessionState.SetInt(Key,step);
    }

    static void Tick()
    {
        int step=SessionState.GetInt(Key,0);
        if (!EditorApplication.isPlaying || step==0) return;
        try
        {
            if (++deadline>15000) throw new TimeoutException("Prologue check at step "+step);
            if (Time.frameCount-stepFrame<12) return;
            if (step==1)
            {
                Object.FindAnyObjectByType<MainMenuUI>().newGameButton.onClick.Invoke();
                Advance(2);
                return;
            }
            if (step==2 && SceneManager.GetActiveScene().name==SceneLoader.BorrowSpring)
            {
                var sequence=Object.FindAnyObjectByType<FirstLightSequence>();
                sequence.ReadAgreement();
                sequence.EnterInspection();
                sequence.ReleasePin();
                for(int i=0;i<4;i++)sequence.Turn(1);
                if(sequence.Confirm())throw new InvalidOperationException("Fourth detent accepted");
                sequence.Turn(-1);
                Advance(3);
            }
            else if(step==3)
            {
                var sequence=Object.FindAnyObjectByType<FirstLightSequence>();
                if(Quaternion.Angle(sequence.lever.localRotation,Quaternion.Euler(0,90,0))>0.45f)return;
                if(!sequence.Confirm() || !GameManager.I.HasFlag(FirstLightSequence.Locked))
                    throw new InvalidOperationException("Third detent did not lock");
                sequence.OpenDoor();
                var actor=sequence.player.GetComponent<CharacterController>();
                actor.enabled=false;
                actor.transform.position=new Vector3(0,1.04f,-4.3f);
                actor.enabled=true;
                SimClock.Manual=true;
                PlayerInputOverride.Active=true;
                PlayerInputOverride.UseWorldDirection=true;
                PlayerInputOverride.WorldDirection=Vector3.back;
                Advance(7);
            }
            else if(step==7)
            {
                if(!GameManager.I.HasFlag(FirstLightSequence.Witnessed))return;
                SimClock.Manual=false;
                PlayerInputOverride.Active=false;
                if(!SaveSystem.Load().flags.Contains(FirstLightSequence.Witnessed))
                    throw new InvalidOperationException("Reveal did not persist");
                SceneLoader.Go(SceneLoader.MainMenu);
                Advance(4);
            }
            else if(step==4 && SceneManager.GetActiveScene().name==SceneLoader.MainMenu)
            {
                Object.FindAnyObjectByType<MainMenuUI>().continueButton.onClick.Invoke();
                Advance(5);
            }
            else if(step==5 && SceneManager.GetActiveScene().name==SceneLoader.BorrowSpring)
            {
                var sequence=Object.FindAnyObjectByType<FirstLightSequence>();
                if(!GameManager.I.HasFlag(FirstLightSequence.Witnessed) ||
                    Quaternion.Angle(sequence.lever.localRotation,Quaternion.Euler(0,90,0))>.45f)
                    throw new InvalidOperationException("Restored altar or progress incorrect");
                GameManager.I.Travel(SceneLoader.NorthGate,null);
                Advance(6);
            }
            else if(step==6 && SceneManager.GetActiveScene().name==SceneLoader.NorthGate &&
                    !GameManager.I.InTransit)
            {
                if(!GameManager.I.HasFlag(FirstLightSequence.Witnessed) ||
                   Mathf.Abs(GameObject.FindWithTag("Player").transform.position.z-32)>2)
                    throw new InvalidOperationException("First chapter spawn or progress missing");
                Finish(0,"PASS menu, fourth rejected, third locked, saved courtyard, reload and chapter-one arrival");
            }
        }
        catch(Exception e) { Debug.LogException(e); Finish(2,"FAIL"); }
    }

    static void Finish(int code,string message)
    {
        SessionState.SetInt(Key,0);
        Debug.Log("BORROW SPRING "+message);
        EditorApplication.Exit(code);
    }

    public static void Preview()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/BorrowSpring/BorrowSpring.unity");
        var a=Object.FindAnyObjectByType<FirstLightSequence>();
        var c=a.gameplayCamera;
        c.transform.SetPositionAndRotation(a.view.position,a.view.rotation);
        a.aperture.intensity=220;
        a.channel.intensity=170;
        a.wall.intensity=670;
        a.lever.localRotation=Quaternion.Euler(0,90,0);
        Capture(c,"borrow-spring-altar");
        a.sun.intensity=14000;
        c.transform.SetPositionAndRotation(new Vector3(0,1.8f,-6.2f),Quaternion.Euler(3,180,0));
        Capture(c,"borrow-spring-yard");
    }

    static void Capture(Camera camera,string name)
    {
        var rt=new RenderTexture(1280,720,24);
        var req=new RenderPipeline.StandardRequest{ destination=rt };
        for(int i=0;i<10;i++)RenderPipeline.SubmitRenderRequest(camera,req);
        RenderTexture.active=rt;
        var shot=new Texture2D(1280,720,TextureFormat.RGB24,false);
        shot.ReadPixels(new Rect(0,0,1280,720),0,0);shot.Apply();
        File.WriteAllBytes("verification/"+name+".jpg",shot.EncodeToJPG(90));
        RenderTexture.active=null;
        Object.DestroyImmediate(shot);Object.DestroyImmediate(rt);
    }

    public static void InspectCreek()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity");
        var t=Terrain.activeTerrain;
        Physics.SyncTransforms();
        for (int z=86;z<=99;z+=2)
        {
            string line="";
            for (int x=117;x<=139;x+=2)
            {
                var p=new Vector3(x,0,z);p.y=t.SampleHeight(p)+t.transform.position.y;
                bool blocked=Physics.OverlapCapsule(p+Vector3.up*.45f,p+Vector3.up*1.36f,.32f,~0,QueryTriggerInteraction.Ignore).Any(c=>!(c is TerrainCollider));
                line += $" {x}:{p.y:F1}{(blocked?"#":"")}";
            }
            Debug.Log("CREEK GRID "+z+line);
        }
    }
}


