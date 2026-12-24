#if GB_QA05
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// QA-only instrumentation. Never compiled into Play builds.
public sealed class CupProbe : MonoBehaviour
{
    [Serializable] class Lane
    {
        public int id,score;
        public Vector2 pot,catchPoint,mouth;
        public Vector3 world;
        public float[] visual,label,collider;
        public string sprite,shape;
    }
    [Serializable] class Frame
    {
        public string theme,language;
        public int width,height,seed;
        public float[] safeArea,swap,boosters,shooter;
        public Vector2 current,next;
        public float pixelsPerWorldUnit,top,danger,leftWall,rightWall;
        public Vector2[] cells=new Vector2[22];
        public Lane[] cups=new Lane[5];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Attach()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(Application.identifier!="com.midflow.ghostbubble.qa") return;
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
        using(var intent=activity.Call<AndroidJavaObject>("getIntent"))
        {
            if(!SystemInfo.deviceModel.ToLowerInvariant().Contains("sdk")) return;
            PairProbe.Pair=intent.Call<int>("getIntExtra","qaPair",0);
            Seed=intent.Call<int>("getIntExtra","qaSeed",1729);
            Stage=intent.Call<int>("getIntExtra","qaStage",0);

            Fixture=intent.Call<bool>("getBooleanExtra","cupFixture",false);
            Seeded=Fixture || intent.Call<bool>("getBooleanExtra","artReplay",false);
            if (!Seeded) return;
            if (Stage != 7) PairProbe.Pair=0;
        }
#endif
        SceneManager.sceneLoaded+=(scene,mode)=>{
            if(scene.name=="game" && Application.identifier=="com.midflow.ghostbubble.qa")
                new GameObject("Cup measurement").AddComponent<CupProbe>();
        };
    }
    Camera cam;
    Vector2 Point(Vector3 p)
    {
        Vector3 v=cam.WorldToScreenPoint(p);
        return new Vector2(v.x,Screen.height-v.y);
    }
    float[] World(Bounds bounds)
    {
        var a=Point(bounds.min); var b=Point(bounds.max);
        return new[]{a.x,b.y,b.x-a.x,a.y-b.y};
    }
    float[] Ui(RectTransform t)
    {
        if(!t) return null;
        var corners=new Vector3[4];
        t.GetWorldCorners(corners);
        var canvas=t.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera ?? cam;
        var a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
        var b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return new[]{a.x,Screen.height-b.y,b.x-a.x,b.y-a.y};
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(2);
        yield return new WaitForEndOfFrame();
        cam=Camera.main;
        var g=mainscript.Instance;
        var safe=Screen.safeArea;
        var t=GameObject.Find("Canvas").transform;
        var f=new Frame {
            theme=SeasonSkin.Active?.Data.id ?? AdventureArt.Current,language=PlayerPrefs.GetInt("Language")==1?"vi":"en",
            width=Screen.width,height=Screen.height,seed=LevelData.AttemptSeed,
            safeArea=new[]{safe.x,Screen.height-safe.yMax,safe.width,safe.height},
            swap=Ui(t.Find("Swap reserve bubble") as RectTransform),
            boosters=Ui(t.Find("Village/Page/Pouch") as RectTransform),
            shooter=World(g.boxCatapult.transform.Find("Pumpkin launcher").GetComponent<SpriteRenderer>().bounds),
            current=Point(g.boxCatapult.transform.position),next=Point(g.boxSecond.transform.position),
            pixelsPerWorldUnit=Screen.height/(2*cam.orthographicSize),
            leftWall=Point(GameObject.Find("LeftBorder").GetComponent<Collider2D>().bounds.max).x,
            rightWall=Point(GameObject.Find("RightBorder").GetComponent<Collider2D>().bounds.min).x,
            top=Point(g.TopBorder.transform.position).y,danger=Point(Vector3.up*g.creatorBall.Board.DangerY).y
        };
        for(int i=0;i<22;i++) f.cells[i]=Point(g.creatorBall.squares[i].transform.position);
        for(int i=0;i<5;i++)
        {
            var pot=g.scorePots[i];
            var pos=pot.transform.position;
            var col=pot.GetComponent<Collider2D>();
            var img=pot.label.transform.Find(pot.Depth ? "Depth/cup.front":"cup.front").GetComponent<Image>();
            f.cups[i]=new Lane {id=i,score=pot.score,world=pos,pot=Point(pos),
                mouth=pot.Depth ? Point(pot.Depth.MouthWorld) : Point(pos),catchPoint=Point(pot.Depth ? pot.Depth.CatchWorld : pos+Vector3.up*.32f),visual=Ui(img.rectTransform),label=Ui(pot.Caption.rectTransform),
                collider=col ? World(col.bounds) : null,shape=col ? col.GetType().Name : "none",sprite=img.sprite.name};
        }
        File.WriteAllText(Path.Combine(Application.persistentDataPath,"anchors.json"),JsonUtility.ToJson(f,true));
        Debug.Log($"GB06_BOARD {f.theme} {f.seed} {g.creatorBall.Board.Model.Fingerprint():X8}");
        if(PairProbe.Pair != 0) { yield return PairProbe.Check(g); yield break; }
        if(!Fixture) yield break;
        yield return new WaitForSecondsRealtime(2);
        int before=mainscript.Score;
        for(int round=0;round<2;round++)
        {
            Time.timeScale=round==0?1:.25f;
            for(int i=0;i<11;i++)
            {
                int lane=GameSession.CupLane(i);
                var obj=Instantiate(g.creatorBall.ball_hd,g.creatorBall.squares[i+22].transform.position,Quaternion.identity);
                obj.GetComponent<ColorBallScript>().SetColor((BallColor)(i%5+1));
                obj.GetComponent<ball>().DropTo(g.scorePots[lane],GameSession.DropScore(i,0));
            }
            yield return new WaitForSeconds(1.5f);
            Time.timeScale=1;
            foreach(var pot in g.scorePots)
                if(pot.Depth && pot.Depth.ActiveDrops!=0) Debug.LogError("D1 stale drop");
            Debug.Log($"GB06_FIXTURE speed={round} scoreBefore={before} scoreAfter={mainscript.Score}");
        }
    }
    public static int Seed=1729,Stage; public static bool Fixture,Seeded;
}
#endif
