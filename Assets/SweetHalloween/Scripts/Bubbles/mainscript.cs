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
	float duration = 1.0f;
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
	int revertButterFly = 1;
    private static int score;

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
 	int stageTemp;
	public GameObject newBall2;

//	public int[][] meshMatrix = new int[15][17];
	// Use this for initialization
	
	void Awake(){
        if( InitScript.Instance == null ) gameObject.AddComponent<InitScript>();


        currentLevel = PlayerPrefs.GetInt( "OpenLevel", 1 );
        Grid.waitForAnim = false;
		stage = 1;
		mainscript.StopControl = false;
        animTable.Clear();
//		arcadeMode = InitScript.Arcade;
		if(Application.platform == RuntimePlatform.WindowsEditor){
			//SwitchLianaBoost();
			//arcadeMode = true;
		}
        GameObject.Find( "Music" ).GetComponent<AudioSource>().volume = PlayerPrefs.GetInt( "Music" );
        SoundBase.Instance.GetComponent<AudioSource>().volume = PlayerPrefs.GetInt( "Sound" );

        creatorBall = GameObject.Find("Creator").GetComponent<creatorBall>();

        arrows.SetActive(false);

		StartCoroutine( CheckColors());

	}

	IEnumerator CheckColors ()
	{
		while(true){
		GetColorsInGame();
		yield return new WaitForEndOfFrame();
		SetColorsForNewBall();
		}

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


    public void PopupScore(int value, Vector3 pos)
    {
        Score += value;
        Transform parent = GameObject.Find( "CanvasScore" ).transform;
        GameObject poptxt = Instantiate( popupScore, pos, Quaternion.identity ) as GameObject;
        poptxt.transform.GetComponentInChildren<Text>().text = "" + value;
        poptxt.transform.SetParent( parent );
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
        stageTemp = 1;
        RandomizeWaitTime();
        score = 0;
        noSound = PlayerPrefs.GetInt("Sound", PlayerPrefs.GetInt("noSound") == 1 ? 0 : 1) == 0;
        //		if(PlayerPrefs.GetInt("arcade")==1){ arcadeMode = true; 		highScore = PlayerPrefs.GetInt("scoreArcade");}
        //		if(PlayerPrefs.GetInt("arcade")==0){ arcadeMode = false;		highScore = PlayerPrefs.GetInt("score");}

        GamePlay.Instance.GameStatus = GameState.BlockedGame;
        //		GameObject.Find("GUIHighscore").GetComponent<GUIText>().text = "High Score: " + highScore+"";
    }
	
	// Update is called once per frame
	void Update () {
		if(noSound)
			GetComponent<AudioSource>().volume = 0;
		if(!noSound)
			GetComponent<AudioSource>().volume = 0.5f;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
            //			GameObject.Find("PauseButton").GetComponent<clickButton>().OnMouseDown();
        }

        if (Input.GetKeyDown(KeyCode.A))
        {
           // creatorBall.AddMesh();

        }
		if(gameOver && !gameOverShown){
			gameOverShown = true;

		//	return;
		}

        if( GamePlay.Instance.GameStatus == GameState.Win )
        {

         //   return;
        }



        if( checkBall != null &&( GamePlay.Instance.GameStatus == GameState.Playing || GamePlay.Instance.GameStatus == GameState.WaitForTarget2 ))
        {
			checkBall.GetComponent<ball>().checkNearestColor();
			Destroy(checkBall.GetComponent<Rigidbody>());
            LevelData.LimitAmount--;
			checkBall = null;
			//connectNearBallsGlobal();
			int missCount = 1;
			if(stage >= 3) missCount = 2;
			if(stage >= 9) missCount = 1;
			//Invoke("destroyAloneBall", 0.5f);
            StartCoroutine( destroyAloneBall() );

			if(!arcadeMode){
		        if (bounceCounter >= missCount)
		        {
		            bounceCounter = 0;
					dropDownTime = Time.time + 0.5f;
					//Invoke("dropUp", 0.1f);
		        }
		        else
		        {
		            if (!destringAloneBall && !dropingDown)
		            {
		                //connectNearBallsGlobal();
		                destringAloneBall = true;
						//StartCoroutine(destroyAloneBall());
					//	dropingDown = true;
		
		            }
		        }
			}
//			if(stage > 0){
//				revertButterFly *=-1;
//				Invoke("startButterfly",Random.Range(1,3));
//			}

	//		createBall();
		}

        if( arcadeMode && Time.time > ArcadedropDownTime && GamePlay.Instance.GameStatus == GameState.Playing )
        {
		            bounceCounter = 0;
					ArcadedropDownTime = Time.time + 10f;
					dropDownTime = Time.time + 0.2f;
					dropDown();
		}


		
	 	if (Time.time > dropDownTime && dropDownTime != 0f)
	    {
		//	dropingDown = false;
			CheckLosing();
			dropDownTime = 0;
			StartCoroutine(getBallsForMesh());
	    }

        if( LevelData.mode == ModeGame.Vertical && TargetCounter >= 6 && GamePlay.Instance.GameStatus == GameState.Playing )
        {
            GamePlay.Instance.GameStatus = GameState.Win;
        }
        else if( LevelData.mode == ModeGame.Rounded && TargetCounter >= 1 && GamePlay.Instance.GameStatus == GameState.WaitForTarget2 )
            GamePlay.Instance.GameStatus = GameState.Win;

        else if( LevelData.LimitAmount <= 0 && GamePlay.Instance.GameStatus == GameState.Playing && newBall == null )
        {
            GamePlay.Instance.GameStatus = GameState.GameOver;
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

	public void CheckLosing(){
		fixedBalls = GameObject.FindObjectsOfType(typeof(GameObject)) as GameObject[];
		foreach(GameObject obj in fixedBalls) {
			if(obj.layer == 9){
                //if(transform.position.y <= gameOverBorder  ){
                //    if(!mainscript.ElectricBoost)
                //        Camera.main.GetComponent<mainscript>().gameOver = true;
                //    else
                //    {
                //        mainscript.Instance.BurnRows(3);
                //    }
                //}
			}
		}
	}

	IEnumerator startBonusLiana(){
		while(true){
			yield return new WaitForSeconds(Random.Range(30,120));
			Instantiate(BonusLiana);
		}
	}

	IEnumerator startBonusScore(){
		while(true){
			yield return new WaitForSeconds(Random.Range(5,20));
			Instantiate(BonusScore);
		}
	}
	
	IEnumerator startButterfly(){
		while(true){
			yield return new WaitForSeconds(Random.Range(5,10));
			GameObject gm = GameObject.Find ("Creator");
			revertButterFly *=-1;
			gm.GetComponent<creatorButterFly>().createButterFly(revertButterFly);
		}

	}
	
	IEnumerator getBallsForMesh(){
		GameObject[] meshes = GameObject.FindGameObjectsWithTag("Mesh");
		foreach(GameObject obj1 in meshes) {    											
			Collider2D[] fixedBalls = Physics2D.OverlapCircleAll(obj1.transform.position, 0.1f, 1<<9);  //balls
			foreach(Collider2D obj in fixedBalls) {
				obj1.GetComponent<Grid>().Busy = obj.gameObject;
				obj.GetComponent<bouncer>().offset = obj1.GetComponent<Grid>().offset;
			}
		}
		yield return new WaitForSeconds(0.2f);
	}

	
	public GameObject createFirstBall(Vector3 vector3){
		GameObject gm = GameObject.Find ("Creator");
		return gm.GetComponent<creatorBall>().createBall(vector3, BallColor.random, true);
	}
	
	public void connectNearBallsGlobal(){
		///connect near balls
		fixedBalls = GameObject.FindObjectsOfType(typeof(GameObject)) as GameObject[];
		foreach(GameObject obj in fixedBalls) {
            if( obj.layer == 9 )
            {
                obj.GetComponent<ball>().connectNearBalls();
            }
		}
	
	}

    public void dropUp()
    {
        if (!dropingDown)
        {
            creatorBall.AddMesh();
            dropingDown = true;
            GameObject Meshes = GameObject.Find("-Meshes");
            iTween.MoveAdd(Meshes, iTween.Hash("y", 0.5f, "time", 0.3, "easetype", iTween.EaseType.linear, "onComplete", "OnMoveFinished"));

        }
  
    }

    void OnMoveFinished()
    {
        dropingDown = false;
    }

	public void dropDown(){

		dropingDown = true;
		fixedBalls = GameObject.FindObjectsOfType(typeof(GameObject)) as GameObject[];
		foreach(GameObject obj in fixedBalls) {
			if(obj.layer == 9)
				obj.GetComponent<bouncer>().dropDown();
		}
		GameObject gm = GameObject.Find ("Creator");
		gm.GetComponent<creatorBall>().createRow(0);
	//	Invoke("destroyAloneBall", 1f);
	//	destroyAloneBall();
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
	
	public IEnumerator destroyAloneBall(){
        mainscript.Instance.newBall2 = null;

        //if( GamePlay.Instance.GameStatus == GameState.Playing )
        //    mainscript.Instance.newBall = null;
        yield return new WaitForSeconds( Mathf.Clamp( (float)countOfPreparedToDestroy / 50, 0.6f, (float)countOfPreparedToDestroy / 50 ) );
 //       yield return new WaitForSeconds( 0.6f );
		int i;
	//	while(true){
			connectNearBallsGlobal();
			i=0;
            int willDestroy = 0;
			destringAloneBall = true;
			Camera.main.GetComponent<mainscript>().arraycounter = 0;
			GameObject[] fixedBalls = GameObject.FindObjectsOfType(typeof(GameObject)) as GameObject[];			// detect alone balls
			Camera.main.GetComponent<mainscript>().controlArray.Clear();
			foreach(GameObject obj in fixedBalls) {
				if(obj!=null){
					if(obj.layer == 9){

						if(!findInArray(Camera.main.GetComponent<mainscript>().controlArray, obj.gameObject) ){
							if(obj.GetComponent<ball>().nearBalls.Count<7 && obj.GetComponent<ball>().nearBalls.Count>0){
												i++;
							//	if(i>5){ i = 0; yield return new WaitForSeconds(0.5f); yield return new WaitForSeconds(0.5f);}
						//		if(dropingDown) yield return new WaitForSeconds(1f);
                                                yield return new WaitForEndOfFrame();
								ArrayList b = new ArrayList();
								obj.GetComponent<ball>().checkNearestBall(b);
								if(b.Count >0 ){
                                    willDestroy++;
									destroy (b);
								}
							}
						}
					}	
				}
			}
			destringAloneBall = false;
		StartCoroutine(getBallsForMesh());
		dropingDown = false;
        //if( willDestroy > 0)
        //    yield return new WaitForSeconds( 0.5f );

        if(LevelData.mode == ModeGame.Vertical)
            creatorBall.Instance.MoveLevelDown();
        else if( LevelData.mode == ModeGame.Animals )
            creatorBall.Instance.MoveLevelDown();
        else if( LevelData.mode == ModeGame.Rounded )
        {
            CheckBallsBorderCross();
        }

        yield return new WaitForSeconds( 0.0f );
        GetColorsInGame();
        mainscript.Instance.newBall = null;
        SetColorsForNewBall();

		//	Debug.Log(i);
	//		yield return new WaitForSeconds(2f);
	//	}
	}

    public void SetColorsForNewBall()
    {

        GameObject ball = null;
        if( boxCatapult.GetComponent<Grid>().Busy != null && colorsDict .Count>0)
        {
            ball = boxCatapult.GetComponent<Grid>().Busy;
            BallColor color = ball.GetComponent<ColorBallScript>().mainColor;
            if( !colorsDict.ContainsValue( color ) )
            {
                ball.GetComponent<ColorBallScript>().SetColor(colorsDict[LevelData.ShotColorIndex(colorsDict.Count)]);
            }
        }
    }

    public void GetColorsInGame()
    {
        int i = 0;
        colorsDict.Clear();
        foreach( Transform item in Balls )
        {
            if( item.tag == "centerball" || item.tag == "empty" || item.tag == "Ball" ) continue;
            BallColor col = (BallColor)System.Enum.Parse( typeof( BallColor ), item.tag );
            if (!colorsDict.ContainsValue(col) && col < BallColor.random)
            {
                colorsDict.Add(i, col );
                i++;
            }
        }
//        print( colorsDict.Count );
        
        //if( !colorsDict.ContainsValue( (BallColor)System.Enum.Parse( typeof( BallColor ), boxCatapult.GetComponent<Grid>().Busy.tag ) ) )
        //{
        //    boxCatapult.GetComponent<Grid>().Busy.GetComponent<ColorBallScript>().SetColor((BallColor) colorsDict[ Random.Range( 0, colorsDict.Count)]);
        //}
        //if( !colorsDict.ContainsValue( (BallColor)System.Enum.Parse( typeof( BallColor ), boxSecond.GetComponent<Grid>().Busy.tag ) ) )
        //{
        //    boxSecond.GetComponent<Grid>().Busy.GetComponent<ColorBallScript>().SetColor( (BallColor)colorsDict[Random.Range( 0, colorsDict.Count )] );
        //}
    }

    public void CheckFreeChicken()
    {
        if( LevelData.mode != ModeGame.Rounded ) return;
        if(GamePlay.Instance.GameStatus == GameState.Playing)
            StartCoroutine( CheckFreeChickenCor() );
    }

    IEnumerator CheckFreeChickenCor()
    {
        //  yield return new WaitForSeconds( Mathf.Clamp( (float)countOfPreparedToDestroy / 100, 1.5f, (float)countOfPreparedToDestroy / 100 ) );
        GamePlay.Instance.GameStatus = GameState.WaitForTarget2;
        yield return new WaitForSeconds( 1.5f );
        bool finishGame = false;
        if( LevelData.mode == ModeGame.Rounded )
        {
            finishGame = true;

            GameObject balls = GameObject.Find( "-Ball" );
//            print( "check free centerball " +  balls.transform.childCount);
            foreach( Transform item in balls.transform )
            {
                if (item.TryGetComponent<ball>(out var bubble) && !bubble.IsStone
                    && item.tag != "Ball" && item.tag != "centerball")
                {
                    finishGame = false;
                }
            }
        }
        if( !finishGame )
        {
            GetColorsInGame();

            GamePlay.Instance.GameStatus = GameState.Playing;
        }

        else if( finishGame )
        {
            GamePlay.Instance.GameStatus = GameState.WaitForTarget2;

            GameObject centerball = GameObject.FindGameObjectWithTag( "centerball" );
            centerball.GetComponent<SpriteRenderer>().sortingLayerName = "UI layer";
            Vector3 targetPos = new Vector3( 2.3f, 6, 0 );
            mainscript.Instance.TargetCounter++;
            AnimationCurve curveX = new AnimationCurve( new Keyframe( 0, centerball.transform.position.x ), new Keyframe( 0.5f, targetPos.x ) );
            AnimationCurve curveY = new AnimationCurve( new Keyframe( 0, centerball.transform.position.y ), new Keyframe( 0.5f, targetPos.y ) );
            curveY.AddKey( 0.2f, centerball.transform.position.y - 1 );
            float startTime = Time.time;
            Vector3 startPos = centerball.transform.position;
            float speed = 0.2f;
            float distCovered = 0;
            while( distCovered < 0.6f )
            {
                distCovered = ( Time.time - startTime );
                centerball.transform.position = new Vector3( curveX.Evaluate( distCovered ), curveY.Evaluate( distCovered ), 0 );
                centerball.transform.Rotate( Vector3.back * 10 );
                yield return new WaitForEndOfFrame();
            }
            Destroy( centerball );

            //if(centerball.GetComponent<SmoothMove>() == null)
            //    centerball.AddComponent<SmoothMove>();
        }
    }


    void CheckBallsBorderCross()
    {
        foreach( Transform item in Balls )
        {
            item.GetComponent<ball>().CheckBallCrossedBorder();
        }
    }

 

	public bool findInArray(ArrayList b, GameObject destObj){
		foreach(GameObject obj in b) {
			
			if(obj == destObj) return true;
		}
		return false;
	}
	
	public void destroy( GameObject obj){
		if(obj.name.IndexOf("ball")==0) obj.layer = 0;
		Camera.main.GetComponent<mainscript>().bounceCounter = 0;
	//	obj.GetComponent<OTSprite>().collidable = false;
	//	Destroy(obj);
		obj.GetComponent<ball>().Destroyed = true;
		obj.GetComponent<ball>().growUp();
		Camera.main.GetComponent<mainscript>().explode(obj.gameObject);
	//	Score.Instance.addScore( 3);

	}
	
	void playPop(){
	//	if(!Camera.main.GetComponent<mainscript>().noSound) SoundBase.Instance.audio.PlayOneShot(SoundBase.Instance.Pops);
			//AudioSource.PlayClipAtPoint(pops, transform.position);
	}
	
	public void destroy( ArrayList b){
		Camera.main.GetComponent<mainscript>().bounceCounter = 0;
		int scoreCounter = 0;
		int rate = 0;
		int soundPool=0;

		foreach(GameObject obj in b) {
//			obj.GetComponent<OTSprite>().collidable = false;
			if(obj.name.IndexOf("ball")==0) obj.layer = 0;
			if(!obj.GetComponent<ball>().Destroyed){
                //if(soundPool<5)
                //    obj.GetComponent<ball>().growUpPlaySound();
                //else
                //    obj.GetComponent<ball>().growUp();
		//		soundPool++;
				if(scoreCounter > 3){
					rate +=3;
					scoreCounter += rate;
				}
				scoreCounter ++;
                    obj.GetComponent<ball>().StartFall();
			//	Destroy(obj);
			//	obj.GetComponent<ball>().destroyed = true;
			//	Camera.main.GetComponent<mainscript>().explode(obj.gameObject);
			}
		}
        CheckFreeChicken();
	//	Score.Instance.addScore( scoreCounter);

	}

    public void ChangeBoost()
    {
        DrawLine.CancelAim();
        if (Grid.waitForAnim || StopControl || GamePlay.Instance.GameStatus != GameState.Playing)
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

                destroy( item.gameObject );
            }
        }
            CheckFreeChicken();
    }
}
	

