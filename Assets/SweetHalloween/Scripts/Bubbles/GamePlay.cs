using UnityEngine;
using System.Collections;
using InitScriptName;
using Assets.Plugins.SmartLevelsMap.Scripts;


public enum GameState
{
    Playing,
    Highscore,
    GameOver,
    Pause,
    Win,
    WaitForPopup,
    WaitAfterClose,
    BlockedGame,
    Tutorial,
    PreTutorial,
    WaitForTarget2
}


public class GamePlay : MonoBehaviour {
    public static GamePlay Instance;
    private GameState gameStatus = GameState.BlockedGame;
    bool winStarted;
    public GameState GameStatus
    {
        get { return GamePlay.Instance.gameStatus; }
        set 
        {
            if( GamePlay.Instance.gameStatus != value )
            {
                if( value == GameState.Win )
                {
                    if( !winStarted )
                        StartCoroutine( WinAction ());
                }
                else if( value == GameState.GameOver )
                {
                    StartCoroutine( LoseAction() );
                }
                else if( value == GameState.Tutorial && gameStatus != GameState.Playing )
                {
                    value = GameState.Playing;
                    gameStatus = value;
                  //  ShowTutorial();
                }
                else if( value == GameState.PreTutorial )
                {
                    ShowPreTutorial();
                }

            }
            if( value == GameState.WaitAfterClose )
                StartCoroutine( WaitAfterClose() );

            if( value == GameState.Tutorial )
            {
                if( gameStatus != GameState.Playing )
                    GamePlay.Instance.gameStatus = value;

            }
          
                    GamePlay.Instance.gameStatus = value;

        }
    }

	// Use this for initialization
    void Awake() {
        Instance = this;
	}

    void LateUpdate()
    {
        if (gameStatus == GameState.Playing) GhostBubble.Progress.Capture();
    }

    void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (ChallengeRun.Active || LevelData.TestSeed.HasValue || LevelData.TestWithoutBoosts)
            return;
#endif
        if(Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.OSXEditor)
        {
            if( Input.GetKey( KeyCode.W ) ) GamePlay.Instance.GameStatus = GameState.Win;
            if( Input.GetKey( KeyCode.L ) ) { LevelData.LimitAmount = 0; GamePlay.Instance.GameStatus = GameState.GameOver; }
            if( Input.GetKey( KeyCode.D ) ) mainscript.Instance.destroyAllballs() ;
            if( Input.GetKey( KeyCode.M ) ) LevelData.LimitAmount = 1;

        }
    }
	
	// Update is called once per frame
	IEnumerator WinAction () 
    {
        winStarted = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        RecordPlaytestResult("win");
#endif
        SaveBestResult(true);
        PlayerPrefsMapProgressManager.MarkCompleted(mainscript.Instance.currentLevel);
        InitScript.Instance.AddLife( 1 );
        GameObject levelCleared = GameObject.Find("Canvas").transform.Find("LevelCleared").gameObject;
        levelCleared.SetActive(true);
        levelCleared.GetComponent<Animation>().Play();
  //       yield return new WaitForSeconds( 1f );
        if( GameObject.Find( "Music" ) != null)
            GameObject.Find( "Music" ).SetActive( false );
        //    GameObject.Find( "CanvasPots" ).transform.Find( "Black" ).gameObject.SetActive( true );
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.winSound );
         yield return new WaitForSeconds( 1f );
         if( LevelData.mode == ModeGame.Vertical )
         {
           //  SoundBase.Instance.audio.PlayOneShot( SoundBase.Instance.swish[0] );
           //  GameObject.Find( "Canvas" ).transform.Find( "PreComplete" ).gameObject.SetActive( true );
            yield return new WaitForSeconds( 1f );
            GameObject.Find( "CanvasPots" ).transform.Find( "Black" ).gameObject.SetActive( false );
            //     SoundBase.Instance.audio.PlayOneShot( SoundBase.Instance.swish[0] );
          //  yield return new WaitForSeconds( 1.5f );
            yield return new WaitForSeconds( 0.5f );
         }

        foreach( GameObject item in GameObject.FindGameObjectsWithTag("Ball") )
        {
            item.GetComponent<ball>().StartFall();
                                   
        }
       // StartCoroutine( PushRestBalls() );
        Transform b = GameObject.Find( "-Ball" ).transform;
        ball[] balls = GameObject.Find( "-Ball" ).GetComponentsInChildren<ball>();
        foreach( ball item in balls )
        {
            item.StartFall();
        }

        float bonusDeadline = Time.time + 10f;
        while (LevelData.LimitAmount > 0 && Time.time < bonusDeadline)
        {
            if( mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy != null )
            {
                LevelData.LimitAmount--;
                ball ball = mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy.GetComponent<ball>();
                mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy = null;
                ball.transform.parent = mainscript.Instance.Balls;
                ball.tag = "Ball";
                ball.PushBallAFterWin();

            }
            yield return new WaitForEndOfFrame();
        }
        foreach( ball item in balls )
        {
            if(item != null)
                item.StartFall();
        }
        yield return new WaitForSeconds( 2f );
        float fallDeadline = Time.time + 6f;
        while (Time.time < fallDeadline && GameObject.FindGameObjectsWithTag("Ball").Length > 0)
        {
            yield return new WaitForSeconds( 0.1f );
        }
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.aplauds );
        // The score and rewards were committed once at the beginning of WinAction.
        PlayerPrefs.Save();
        GameObject.Find( "Canvas" ).transform.Find( "LevelCleared" ).gameObject.SetActive( false );
        GameObject.Find( "Canvas" ).transform.Find( "MenuComplete" ).gameObject.SetActive( true );

    }

    private static void SaveBestResult(bool award = false)
    {
        int level = mainscript.Instance.currentLevel;
        int score = mainscript.Score;
        int stars = score >= LevelData.star3 ? 3 : score >= LevelData.star2 ? 2 : score >= LevelData.star1 ? 1 : 0;
        GhostBubble.Progress.Victory(level, score, stars, award);
        var progress = new PlayerPrefsMapProgressManager();
        if (stars > progress.LoadLevelStarsCount(level))
            progress.SaveLevelStarsCount(level, stars);

        string scoreKey = "Score" + level;
        if (score > PlayerPrefs.GetInt(scoreKey))
            PlayerPrefs.SetInt(scoreKey, score);
    }

    //IEnumerator PushRestBalls()
    //{

    //    while( LevelData.limitAmount  > 0)
    //    {
    //        if( mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy != null )
    //        {
    //            LevelData.limitAmount--;
    //            ball b = mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy.GetComponent<ball>();
    //            mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy = null;
    //            b.transform.parent = mainscript.Instance.Balls;
    //            b.tag = "Ball";
    //            b.PushBallAFterWin();

    //        }
    //        yield return new WaitForEndOfFrame();
    //    }

    //}

    void ShowTutorial()
    {
        //GameObject.Find( "Canvas" ).transform.Find( "Tutorial" ).gameObject.SetActive( true );
        

    }
    void ShowPreTutorial()
    {
        GameObject.Find( "Canvas" ).transform.Find( "PreTutorial" ).gameObject.SetActive( true );

    }

    IEnumerator LoseAction()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        RecordPlaytestResult("loss");
#endif
        GhostBubble.Progress.ClearSession();
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.OutOfMoves );
        GameObject.Find( "Canvas" ).transform.Find( "OutOfMoves" ).gameObject.SetActive( true );
        yield return new WaitForSeconds( 1.5f );
        GameObject.Find( "Canvas" ).transform.Find( "OutOfMoves" ).gameObject.SetActive( false );
        if (LevelData.LimitAmount <= 0)
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameObject.Find("Canvas").transform.Find(LevelData.TestWithoutBoosts ? "MenuGameOver" : "MenuPreGameOver").gameObject.SetActive(true);
#else
            GameObject.Find( "Canvas" ).transform.Find( "MenuPreGameOver" ).gameObject.SetActive( true );
#endif
        yield return new WaitForSeconds( 0.1f );

    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static void RecordPlaytestResult(string result)
    {
        if (LevelData.TestSeed.HasValue || LevelData.TestWithoutBoosts)
        {
            string seed = LevelData.TestSeed.HasValue ? LevelData.TestSeed.Value.ToString() : "random";
            Debug.Log($"Campaign playtest level={mainscript.Instance.currentLevel} mode={LevelData.mode} seed={seed} result={result} shotsRemaining={LevelData.LimitAmount}");
        }
    }
#endif

    IEnumerator WaitAfterClose()
    {
        yield return new WaitForSeconds( 1 );
        GameStatus = GameState.Playing;
    }
}
