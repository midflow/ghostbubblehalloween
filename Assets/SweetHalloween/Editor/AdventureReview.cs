using System;
using System.Linq;
using System.Reflection;
using InitScriptName;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

internal static partial class CampaignSmokeCheck
{
    static readonly bool reviewEnabled=Environment.GetCommandLineArgs().Contains("-artReview");
    static readonly string[] reviews={"shop","shop_tickets","collection","collection_detail","collection_empty",
        "themes_loading","themes_error","shop_loading","shop_pending","shop_cancel","shop_error","shop_success"};
    static int step,attempts;
    static double nextReview;
    static string pendingCapture;
    static void InvokeView(VillageScreen view,string name,params object[] args)
    {
        typeof(VillageScreen).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,args);
    }
    static void CaptureReview(string id)
    {
        var camera=Camera.main;
        var viewport=camera.GetComponent("PortraitViewport");
        var old=camera.targetTexture;
        var target=RenderTexture.GetTemporary(800,1280,24);
        try
        {
            camera.targetTexture=target;
            viewport.GetType().GetMethod("ApplyLayout",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(viewport,new object[]{new Vector2Int(800,1280),new Rect(0,0,800,1280)});
            Canvas.ForceUpdateCanvases();
            CaptureLayout(camera,target,"art-"+id);
            Debug.Log($"ART_REVIEW {id} mode={ChallengeRun.Mode} shots={attempts} fuse={ChallengeRun.Tactics?.Fuse} failure={ChallengeRun.Failure}");
        }
        finally {camera.targetTexture=old;RenderTexture.ReleaseTemporary(target);}
    }

    static void ReviewTick(Scene scene)
    {
        Require(Application.isBatchMode && Application.dataPath.EndsWith("/Builds/G04/sdk/Assets"),"Disposable QA only");
        double now=EditorApplication.timeSinceStartup;
        if(now<nextReview) return;
        var view=Object.FindFirstObjectByType<VillageScreen>();
        if(!view || !Camera.main) return;
        if(pendingCapture!=null)
        {
            CaptureReview(pendingCapture);
            pendingCapture=null;
            step++;
            deadline=now+45;
            return;
        }
        int n=step-reviews.Length;
        if(n<0)
        {
            if(!GameObject.Find("Canvas/Village/Page") && step==0) return;
            pendingCapture=reviews[step];
            switch(step)
            {
                case 0: InvokeView(view,"OpenShop",true); break;
                case 1: InvokeView(view,"TicketExchange"); break;
                case 2: InvokeView(view,"Collection"); break;
                case 3: InvokeView(view,"Detail",1); break;
                case 4: InvokeView(view,"AlbumCards",0); break;
                case 5: case 6: InvokeView(view,"ThemeStatus",step==6); break;
                default:
                    string state=new[]{"connecting","deferred","cancelled","disconnected","confirmed"}[step-7];
                    InvokeView(view,"OrderPreview",state);
                    break;
            }
            nextReview=now+.46;
            return;
        }
        if(n==0 || n==6 || n==8)
        {
            Time.timeScale=1;
            if(n==8) ChallengeRun.Begin(ChallengeMode.Survival);
            else ChallengeRun.Begin(n==0?ChallengeMode.Rescue:ChallengeMode.Precision,n==0?4:5);
            SceneManager.LoadScene("game");
            attempts=0;
            step++;
            nextReview=now+1;
            return;
        }

        if(scene.name!="game" || !GamePlay.Instance) return;
        if(GamePlay.Instance.GameStatus==GameState.PreTutorial)
        {
            Object.FindFirstObjectByType<PreTutorial>().Stop();
            return;
        }
        if(n==5)
        {
            Require(ChallengeRun.CanContinue,"Flame continue unavailable");
            InvokeView(view,"ReliefOffer");
            pendingCapture="continue_flame";
            nextReview=now+.6;
            return;
        }
        if(ChallengeRun.Failure!=null)
        {
            if(n==9)
            {
                Require(attempts>1 && ChallengeRun.Failure=="line","Expected a playable board followed by overflow");
                Debug.Log($"ART_OVERFLOW live shots={attempts} rows={ChallengeRun.Pressure.rows}");
                Finish(0);
                return;
            }
            Require(n==4 && ChallengeRun.Failure=="fuse" || n==7 && ChallengeRun.Failure=="bank","Unexpected failure "+ChallengeRun.Failure);
            if(!Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)
                .Any(t=>n==4?t.text=="Flame out"||t.text=="Tắt lửa":t.text=="Wrong wall"||t.text=="Sai hướng dội")) return;
            pendingCapture=n==4?"defeat_flame":"defeat_bank";
            nextReview=now+.75;
            return;
        }
        var game=mainscript.Instance;
        if(!game || !game.boxCatapult || GamePlay.Instance.GameStatus!=GameState.Playing) return;
        var loaded=game.boxCatapult.GetComponent<Grid>().Busy;
        if(!loaded || (bool)typeof(mainscript).GetProperty("BoardBusy",BindingFlags.Instance|BindingFlags.NonPublic)
            .GetValue(game) || !loaded.GetComponent<ball>().newBall || Grid.waitForAnim ||
            mainscript.StopControl || game.Session.Phase!=ShotPhase.Ready) return;
        // Retain only the last playable board before a genuine pressure loss.
        if(n==9) CaptureReview("game_near_full");
        var tactics=ChallengeRun.Tactics;
        if(n==1 || n==2 && tactics.Fuse<tactics.MaxFuse && tactics.Fuse>2 || n==3 && tactics.Fuse<=2)
        {
            CaptureReview(n==1?"game_flame":n==2?"game_flame_safe":"game_flame_low");
            step++;
        }
        Require(++attempts<=24 && game.Session.Aim() && loaded.GetComponent<ball>().TryLaunch(
            game.boxCatapult.transform.position+new Vector3(0,9,0)),"Review shot rejected");
        nextReview=now+.55;
    }
}
