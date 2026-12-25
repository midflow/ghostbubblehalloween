using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using InitScriptName;
using System.IO;

[RequireComponent(typeof(AudioSource))]
public class mainscript : MonoBehaviour {
    public int currentLevel;

	public static mainscript Instance;
	GameObject ball;
    Vector2 speed =                     // Star movement speed / second
        new Vector2(250, 250);          
	GameObject PauseDialogLD;
	GameObject OverDialogLD;
	GameObject PauseDialogHD;
	GameObject OverDialogHD;
	GameObject UI_LD;
	GameObject UI_HD;
	GameObject PauseDialog;
	GameObject OverDialog;
	GameObject FadeLD;
	GameObject FadeHD;
	GameObject AppearLevel;
	Vector2 target;
	Vector2 worldPos;
	Vector2 startPos;
	float startTime;
	bool setTarget;
	float mTouchOffsetX;
	float mTouchOffsetY;
	float xOffset;
	float yOffset;
	public int bounceCounter = 0;
	GameObject[] fixedBalls;
	public Vector2[][] meshArray;
	int offset;
	public GameObject checkBall;
	public GameObject newBall;
	float waitTime = 0f;
    private static int score;

    public int SpareShots { get; private set; }
    internal Pot[] scorePots;
    internal float impactUntil;
    internal bool HoldFeed => ChallengeRun.Survival && Time.time < impactUntil;
    internal bool BoardBusy => HoldFeed || creatorBall.Moving;

    public static int Score
    {
        get { return mainscript.score; }
        set { mainscript.score = value; }
    }
	public static int stage = 1;
	const int STAGE_1 = 0;
	const int STAGE_2 = 300;
	const int STAGE_3 = 750;
	const int STAGE_4 = 1400;
	const int STAGE_5 = 2850;
	const int STAGE_6 = 4100;
	const int STAGE_7 = 5500;
	const int STAGE_8 = 6900;
	const int STAGE_9 = 8500;
	public int arraycounter = 0;
	public ArrayList controlArray = new ArrayList();
	bool destringAloneBall;
	public bool dropingDown;
	public float dropDownTime = 0f;
	public bool isPaused;
	public bool noSound;
	public bool gameOver;
	public bool arcadeMode;
	public float bottomBorder;
	public float topBorder;
	public float leftBorder;
	public float rightBorder;
	public float gameOverBorder;
	public float ArcadedropDownTime;
	public bool hd;
	public GameObject Fade;
	public int highScore;
	public AudioClip pops;
	public AudioClip click;
	public AudioClip levelBells;
	float appearLevelTime;
	public GameObject boxCatapult;
	public GameObject boxFirst;
	public GameObject boxSecond;
	public GameObject ElectricLiana;
	public GameObject BonusLiana;
	public GameObject BonusScore;
	public static bool ElectricBoost;
	bool BonusLianaCounter;
	bool gameOverShown;
	public static bool StopControl;
	public GameObject finger;

	public GameObject BoostChanging;

    public creatorBall creatorBall;

    public GameObject GameOverBorderObject;
    public GameObject TopBorder;
    public Transform Balls;
    public Hashtable animTable = new Hashtable();
    public static Vector3 lastBall;
    public GameObject FireEffect;
    public static int doubleScore=1;
    
    public int TotalTargets;

    public int countOfPreparedToDestroy;

    public int bugSounds;
    public int potSounds;

    public static Dictionary<int, BallColor> colorsDict = new Dictionary<int, BallColor>();

    private int _ComboCount;

    public void RestoreCombo(int count)
    {
        _ComboCount = count;
        doubleScore = count >= 6 ? 2 : 1;
        FireEffect.SetActive(count >= 6);
    }

    public int ComboCount
    {
        get { return _ComboCount; }
        set 
        { 
            _ComboCount = value;
            if( value > 0 )
            {
                SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.combo[Mathf.Clamp(value-1, 0 , 5)]);
                creatorBall.Instance.CreateBug( lastBall, value );
                if( value >= 6 )
                {
                    SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.combo[5]);
                    FireEffect.SetActive( true );
                    doubleScore = 2;
                }
            }
            else
            {
                DestroyBugs();
                FireEffect.SetActive( false );
                doubleScore = 1;
            }
        }
    }

    public GameObject popupScore;

    private int TargetCounter;

    public int TargetCounter1
    {
        get { return TargetCounter; }
        set {
            TargetCounter = value;
        }
    }

    public GameObject[] starsObject;
    public int stars = 0;

    public GameObject perfect;

    public GameObject[] boosts;
    public GameObject[] locksBoosts;

    public GameObject arrows;
    internal float BoardLayoutOffset { get; set; }
    internal float BottomLayoutOffset { get; set; }
    internal float MinimumAimY => -1.5f + BottomLayoutOffset;
    internal float BoardAnchorY => 530f / 640f * 6.7f + BoardLayoutOffset;
	public GameObject newBall2;

//	public int[][] meshMatrix = new int[15][17];
	// Use this for initialization
	
	void Awake(){
        if( InitScript.Instance == null ) gameObject.AddComponent<InitScript>();


        currentLevel = ChallengeRun.Active ? ChallengeRun.Level : PlayerPrefs.GetInt( "OpenLevel", 1 );
        score = 0;
        Instance = this;
        InitScript.Instance.BoostActivated = false;
        doubleScore = 1;
        Grid.waitForAnim = false;
		stage = 1;
		mainscript.StopControl = false;
        animTable.Clear();
//		arcadeMode = InitScript.Arcade;
		if(Application.platform == RuntimePlatform.WindowsEditor){
			//SwitchLianaBoost();
			//arcadeMode = true;
		}
        VillageScreen.ApplyAudio();

        creatorBall = GameObject.Find("Creator").GetComponent<creatorBall>();

        arrows.SetActive(false);

    }

    public GameSession Session { get; private set; } = new();
    public SpecialInventory Specials { get; private set; } = new();

    internal void ResetAttempt()
    {
        StopAllCoroutines();
        Session=new GameSession();
        Specials=new SpecialInventory();
        Score=stars=TargetCounter=SpareShots=FirstWall=ImpactAxis=0;
        BankShot=StopControl=Grid.waitForAnim=false;
        stage=1;
        RestoreCombo(0);
        PendingImpact=null;
        impactUntil=0;
        newBall=newBall2=checkBall=null;
        boxCatapult.GetComponent<Grid>().Busy=null;
        boxSecond.GetComponent<Grid>().Busy=null;
        animTable.Clear();
        arrows.SetActive(false);
        creatorBall.ClearAttempt(this);
    }

    internal bool BankShot;
    public int FirstWall { get; internal set; }
#if UNITY_EDITOR || GB_QA05
    public int ReplayWallContacts { get; internal set; }
#endif
    internal int ImpactAxis;
    internal ball PendingImpact;

    public void ToggleSpecial(int slot)
    {
        if (Session.Phase != ShotPhase.Ready || BoardBusy || Grid.waitForAnim || StopControl ||
            GamePlay.Instance.GameStatus != GameState.Playing || InitScript.Instance.BoostActivated) return;
        Specials.Toggle(slot);
    }

    float shotDeadline;
    int shotColor;
    public CampaignCup Cup { get; internal set; }
    int launchSide;
    Vector2 shotAim;
    int attachment;
    public int LastAttachment => attachment;
    uint before;

    public bool BeginShot(ball bubble, Vector2 aim)
    {
        if (ChallengeRun.Pressure?.Expired==true || GamePlay.Instance.GameStatus != GameState.Playing || Grid.waitForAnim || StopControl ||
            BoardBusy || boxCatapult.GetComponent<Grid>().Busy != bubble.gameObject ||
            !Session.Launch((int)LevelData.LimitAmount)) return false;
        FirstWall = 0;
        BankShot = false;
#if UNITY_EDITOR || GB_QA05
        ReplayWallContacts = 0;
#endif
        creatorBall.Board.BeginTurn();
        Specials.Begin(Session.Sequence, bubble.CompareTag("Ball"));
        shotDeadline = Time.time + 8f;
        newBall = newBall2 = bubble.gameObject;
        boxCatapult.GetComponent<Grid>().Busy = null;
        shotColor = (int)bubble.GetComponent<ColorBallScript>().mainColor;
        shotAim = aim;
        launchSide = System.Math.Sign(aim.x-bubble.transform.position.x);
        attachment = -1;
        before = creatorBall.Board.Model.Fingerprint();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (ChallengeRun.Survival)
        {
            var spare=boxSecond.GetComponent<Grid>().Busy;
            Debug.Log($"GB_AMMO seq={Session.Sequence} current={shotColor} next={(spare ? (int)spare.GetComponent<ColorBallScript>().mainColor : 0)} cursor={LevelData.ShotDraws}");
        }
        if (ChallengeRun.Active)
            Debug.Log($"GB_PRESSURE mode={ChallengeRun.Mode} seq={Session.Sequence} tick={ChallengeRun.Pressure.tick} rows={ChallengeRun.Pressure.rows} remaining={ChallengeRun.Remaining} seed={LevelData.AttemptSeed}");
#endif
        return true;
    }

    public void Impact(ball bubble, int cell)
    {
        if (newBall != bubble.gameObject || !Session.Attach()) return;
        attachment = cell;
        checkBall = bubble.gameObject;
    }

    void ResolveShot()
    {
        var board = creatorBall.Board;
        LevelData.LimitAmount--;
        Session.Resolve(() =>
        {
            if (Specials.Active)
            {
                Specials.Resolve(Session.Sequence, attachment >= 0, 0, 0, 0, false);
                if (attachment >= 0) board.Activate(attachment, ImpactAxis, Specials.LastFirst, Specials.LastSecond);
            }
            else if (checkBall != null && attachment >= 0)
                board.Match(checkBall.GetComponent<ball>());
        }, board.Fall, () =>
        {
            if (Specials.Pending)
                Specials.Resolve(Session.Sequence, attachment >= 0, board.Matched, board.Fallen, ComboCount, BankShot);
            bool released = LevelData.mode == ModeGame.Rounded && board.Model.GhostFree();
            bool done = LevelData.mode == ModeGame.Rounded ? released : TargetCounter >= 6;
            int earnedStars = LevelData.Rating(Score);
            bool complete = board.Stage.Evaluate(Session.Sequence, Score, earnedStars, done, released,
                Specials.LastEarned != SpecialKind.None, Specials.LastSecond != SpecialKind.None);
            return ChallengeRun.Objective(board.Stage.Goals.Count == 0 ? done : complete,board);
        }, (int)LevelData.LimitAmount);
        // Keep the pressure clock running. Only the actual insertion waits for impact and catches.
        if (ChallengeRun.Survival)
            impactUntil=Time.time+(board.Fallen>0 ? .89f : .36f);
        ChallengeRun.Boundary(this,true);
        Cup?.Shot(Session.Sequence,launchSide,FirstWall,
            Specials.LastSecond!=SpecialKind.None ? 2 : Specials.LastFirst!=SpecialKind.None ? 1 : 0);
#if GB_QA05
        if(CupProbe.Seeded && ChallengeRun.SeasonStage>0)
            Debug.Log($"G09_TOUCH {ChallengeRun.SeasonStage} {Session.Sequence} {before:X8} {ReplayWallContacts} {shotColor} {Specials.Save()}");
        if(CupProbe.Seeded) Debug.Log($"GB06_SHOT {Session.Sequence} {attachment} {board.Model.Fingerprint():X8} {Score} {Session.Phase} {GhostBubble.Progress.Current.coins}");
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Cup!=null && Session.Phase==ShotPhase.Win)
            Debug.Log($"GB_CUP level={currentLevel} count={Cup.Count} target={Cup.Target} earned={Cup.Earned}");
#endif
        // Settle once before either save or the victory animation consumes the reserve.
        if (Session.Phase == ShotPhase.Win && !ChallengeRun.Active)
        {
            SpareShots = (int)LevelData.LimitAmount;
            Score = checked(Score + GameSession.SpareScore(SpareShots));
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"SCORE_STEP level={currentLevel} turn={Session.Sequence} total={Score}");
#endif
        if (Specials.LastEarned != SpecialKind.None || Specials.LastFirst != SpecialKind.None)
            SpecialDisplay.Feedback(Specials);
        if (ChallengeRun.Mode == ChallengeMode.Boss && Session.Phase == ShotPhase.Ready)
            board.BossResponse(Session.Sequence);
        newBall = newBall2 = checkBall = null;
        GetColorsInGame();
#if UNITY_EDITOR || (DEVELOPMENT_BUILD || GB_RELEASE_PROBE)
        Debug.Log(System.FormattableString.Invariant($"SHOT level={currentLevel} seed={LevelData.AttemptSeed} seq={Session.Sequence} color={shotColor} aim={shotAim.x:R},{shotAim.y:R} cell={attachment} before={before:X8} after={board.Model.Fingerprint():X8} left={LevelData.LimitAmount} result={Session.Phase} cast={Specials.LastFirst}+{Specials.LastSecond} earned={Specials.LastEarned}"));
#endif
        if (ChallengeRun.Active && Session.Phase is ShotPhase.Win or ShotPhase.Lose)
        {
            ChallengeRun.Resolve(Session.Phase == ShotPhase.Win);
            return;
        }
        if (Session.Phase == ShotPhase.Win)
        {
            if (LevelData.mode == ModeGame.Rounded && board.Model.GhostFree()) StartCoroutine(CheckFreeChickenCor());
            GamePlay.Instance.GameStatus = GameState.Win;
        }
        else if (Session.Phase == ShotPhase.Lose) GamePlay.Instance.GameStatus = GameState.GameOver;
        else if (LevelData.mode == ModeGame.Vertical && !ChallengeRun.Descending) creatorBall.MoveLevelDown();
    }

    private void DestroyBugs()
    {
        Transform spiders = GameObject.Find( "Spiders" ).transform;
        List<Bug> listFreePlaces = new List<Bug>();
        for( int i = 0; i < 2; i++ )
        {
            listFreePlaces.Clear();
            foreach( Transform item in spiders )
            {
                if( item.childCount > 0 ) listFreePlaces.Add( item.GetChild(0).GetComponent<Bug>() );
            }
            if( listFreePlaces .Count > 0)
                listFreePlaces[Random.Range( 0, listFreePlaces.Count )].MoveOut();
            
        }

    }


    Transform scoreCanvas;

    public void PopupScore(int value, Vector3 pos)
    {
        if (Session.Phase is ShotPhase.Win or ShotPhase.Lose) return;
        Score = checked(Score + value);
        if (scoreCanvas == null) scoreCanvas = GameObject.Find("CanvasScore").transform;
        GameObject poptxt = Instantiate( popupScore, pos, Quaternion.identity ) as GameObject;
        poptxt.transform.GetComponentInChildren<Text>().text = "" + value;
        poptxt.transform.SetParent(scoreCanvas);
        poptxt.transform.localScale = Vector3.one;
        Destroy( poptxt, 1 );
    }

	public void SwitchLianaBoost(){
		if(!ElectricBoost){
			ElectricBoost = true;
			ElectricLiana.SetActive(true);
		}
		else{
			ElectricBoost = false;
			ElectricLiana.SetActive(false);
		}
	}

    void Start()
    {
        Instance = this;

        //	AdmobAd.Instance().LoadInterstitialAd(true);
        //		audio.PlayClipAtPoint(ambient, new Vector3(5, 1, 2));
        //audio.loop = true;
        //		if(DisplayMetricsAndroid.WidthPixels>700){
        //			hd = true;
        //		}
        RandomizeWaitTime();
        noSound = PlayerPrefs.GetInt("Sound", PlayerPrefs.GetInt("noSound") == 1 ? 0 : 1) == 0;
        //		if(PlayerPrefs.GetInt("arcade")==1){ arcadeMode = true; 		highScore = PlayerPrefs.GetInt("scoreArcade");}
        //		if(PlayerPrefs.GetInt("arcade")==0){ arcadeMode = false;		highScore = PlayerPrefs.GetInt("score");}

        //		GameObject.Find("GUIHighscore").GetComponent<GUIText>().text = "High Score: " + highScore+"";
    }
	
	// Update is called once per frame
	void Update () {
		if(noSound)
			GetComponent<AudioSource>().volume = 0;
		if(!noSound)
			GetComponent<AudioSource>().volume = 0.5f;
        if (GamePlay.Instance.GameStatus == GameState.Playing)
        {
            if (ChallengeRun.Pressure!=null && !creatorBall.Moving && !ChallengeRun.Finished)
            {
                ChallengeRun.Pressure.Advance(Time.deltaTime);
                ChallengeRun.Boundary(this,false);
                if (ChallengeRun.Finished) return;
            }
            if (PendingImpact != null) PendingImpact.FlushSpecialContact();
            PendingImpact = null;
            if (Session.Phase == ShotPhase.Lose && LevelData.LimitAmount > 0) Session.Rescue();
            if (Session.Phase == ShotPhase.Shooting && (newBall == null || Time.time >= shotDeadline))
            {
                if (newBall != null) Destroy(newBall);
                Session.Attach();
                Debug.LogWarning("Recovered missing or stalled shot");
            }
            if (Session.Phase == ShotPhase.Attach) ResolveShot();
        }

        ProgressBarScript.Instance.UpdateDisplay( (float)score * 100f / ( (float)LevelData.star1 / ( ( LevelData.star1 * 100f / LevelData.star3 ) ) * 100f ) / 100f );

        if( score >= LevelData.star1 && stars <= 0 )
        {
            stars = 1;
        }
        if( score >= LevelData.star2 && stars <= 1 )
        {
            stars = 2;
        }
        if( score >= LevelData.star3 && stars <= 2 )
        {
            stars = 3;
        }

        if( score >= LevelData.star1 )
        {
            starsObject[0].SetActive( true );
        }
        if( score >= LevelData.star2 )
        {
            starsObject[1].SetActive( true );
        }
        if( score >= LevelData.star3 )
        {
            starsObject[2].SetActive( true );
        }
        
	}

    public GameObject createFirstBall(Vector3 position)
    {
        return creatorBall.createBall(position, BallColor.random, true);
    }

	public void explode(GameObject gameObject){
		//gameObject.GetComponent<Detonator>().Explode();
	}
	
	void RandomizeWaitTime()
	{
	    const float minimumWaitTime = 5f;
	    const float maximumWaitTime = 10f;
	    waitTime = Time.time + Random.Range(minimumWaitTime, maximumWaitTime);
	}
	
    public void GetColorsInGame()
    {
        colorsDict.Clear();
        if (creatorBall.Board == null) return;
        var board = creatorBall.Board.Model;
        for (int i = 0; i < board.Count; i++)
        {
            // A key must remain obtainable even when its last visible copy is matched.
            int color = CoverRules.Kind(board[i]) == CoverKind.Lock ? board[i] % 10 : board[i];
            if (color >= 1 && color <= 5 && !colorsDict.ContainsValue((BallColor)color))
                colorsDict.Add(colorsDict.Count, (BallColor)color);
        }
    }

    IEnumerator CheckFreeChickenCor()
    {
            GameObject centerball = GameObject.FindGameObjectWithTag( "centerball" );
            centerball.GetComponent<SpriteRenderer>().sortingLayerName = "UI layer";
            Vector3 targetPos = new Vector3( 2.3f, 6, 0 );
            mainscript.Instance.TargetCounter++;
            AnimationCurve curveX = new AnimationCurve( new Keyframe( 0, centerball.transform.position.x ), new Keyframe( 0.5f, targetPos.x ) );
            AnimationCurve curveY = new AnimationCurve( new Keyframe( 0, centerball.transform.position.y ), new Keyframe( 0.5f, targetPos.y ) );
            curveY.AddKey( 0.2f, centerball.transform.position.y - 1 );
            float startTime = Time.time;
            Vector3 startPos = centerball.transform.position;

            float distCovered = 0;
            while( distCovered < 0.6f )
            {
                distCovered = ( Time.time - startTime );
                centerball.transform.position = new Vector3( curveX.Evaluate( distCovered ), curveY.Evaluate( distCovered ), 0 );
                centerball.transform.Rotate( Vector3.back * 10 );
                yield return new WaitForEndOfFrame();
            }
            Destroy(centerball);
    }

    public void ChangeBoost()
    {
        DrawLine.CancelAim();
        if (Grid.waitForAnim || StopControl || BoardBusy || Session.Phase != ShotPhase.Ready || GamePlay.Instance.GameStatus != GameState.Playing)
            return;

        var launcher = boxCatapult.GetComponent<Grid>();
        var reserve = boxSecond.GetComponent<Grid>();
        var current = launcher.Busy;
        var spare = reserve.Busy;
        if (current == null || spare == null || ReferenceEquals(current, spare))
            return;
        var readyShot = current.GetComponent<ball>();
        if (!readyShot.newBall || readyShot.setTarget || newBall2 != null)
            return;

        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.swish[0]);
        Grid.waitForAnim = true;
        readyShot.newBall = false;
        reserve.Busy = current;
        launcher.Busy = spare;
        var launcherPosition = new Vector3(launcher.transform.position.x, launcher.transform.position.y, spare.transform.position.z);
        var reservePosition = new Vector3(reserve.transform.position.x, reserve.transform.position.y, current.transform.position.z);
        iTween.MoveTo(spare, iTween.Hash("position", launcherPosition, "time", 0.3f, "easetype", iTween.EaseType.linear, "onComplete", "newBall"));
        iTween.MoveTo(current, iTween.Hash("position", reservePosition, "time", 0.3f, "easetype", iTween.EaseType.linear));
    }


    public void destroyAllballs()
    {
        foreach( Transform item in Balls )
        {
            if( item.tag != "centerball" )
            {

                item.GetComponent<ball>().Pop();
            }
        }

    }
}
	

