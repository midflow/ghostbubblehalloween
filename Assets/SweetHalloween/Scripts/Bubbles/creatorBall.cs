using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class creatorBall : MonoBehaviour
{
    public static creatorBall Instance;
    public GameObject ball_hd;
    public GameObject ball_ld;
    public GameObject bug_hd;
    public GameObject bug_ld;
    public GameObject thePrefab;
    GameObject ball;
    GameObject bug;
    string[] ballsForCatapult = new string[11];
    string[] ballsForMatrix = new string[11];
    string[] bugs = new string[11];
    public static int columns = 11;
    public static int rows = 70;
    public static List<Vector2> grid = new List<Vector2>();
    int lastRow;
    float offsetStep = 0.33f;
    //private OTSpriteBatch spriteBatch = null;  
    GameObject Meshes;
    private readonly List<Transform> openingStars = new();
    [HideInInspector]
    public List<GameObject> squares = new List<GameObject>();
    int[] map;
    private int openingShotIndex;
    public int OpeningIndex => openingShotIndex;
    readonly Queue<BallColor> restoredShots = new();
    public BoardView Board { get; private set; }
    public bool Moving { get; private set; }
    internal void ShowFeed(int rowsAdded)
    {
        DrawLine.CancelAim();
        if (PlayerPrefs.GetInt("ReducedMotion",0)==0)
            StartCoroutine(SlideFeed(rowsAdded));
    }

    IEnumerator SlideFeed(int count)
    {
        // Logical attachment is already final. Keep the camera, aim rail and launcher fixed.
        Moving=true;
        var grid=Board;
        float duration=count==1 ? .36f : .55f;
        for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
        {
            if (grid!=Board) { Moving=false; yield break; }
            grid.ShowOffset(.58f*count*(1-Mathf.SmoothStep(0,1,elapsed/duration)),count);
            yield return null;
        }
        grid.ShowOffset(0,count);
        Physics2D.SyncTransforms();
        Moving=false;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        Debug.Log($"GB_FEED_LANDED rows={count}");
#endif
    }

    Vector3 boardOrigin;
    void Start() => Initialize(false);

    // Only called between shots on the same vertical challenge. Never pool
    // bubble scripts, physics bodies, or references to the previous model.
    internal void ClearAttempt(mainscript game)
    {
        foreach (var bubble in FindObjectsByType<ball>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if (bubble.gameObject.scene!=game.gameObject.scene) continue;
            bubble.gameObject.SetActive(false);
            Destroy(bubble.gameObject);
        }
        foreach (var star in openingStars) if (star) Destroy(star.gameObject);
        openingStars.Clear();
        restoredShots.Clear();
        openingShotIndex=0;
        Board.SetStagger(false);
        foreach (var cell in squares) cell.GetComponent<Grid>().Busy=null;
        game.Balls.parent.position=boardOrigin+Vector3.up*game.BoardLayoutOffset;
    }

    internal void Initialize(bool reuse)
    {
        Instance = this;
        ball = ball_hd;
        bug = bug_hd;
        thePrefab.transform.localScale = new Vector3( 0.67f, 0.58f, 1 );
        Meshes = GameObject.Find( "-Ball" );
        var checkpoint = GhostBubble.Progress.Enter(mainscript.Instance.currentLevel);
        int? seed = checkpoint?.seed;
        if (ModeTactics.Enabled(ChallengeRun.Mode, ChallengeRun.Wave))
            seed = ModeTactics.DrawSeed(ChallengeRun.Mode,ChallengeRun.Wave);
        else if (ChallengeRun.Mode is ChallengeMode.Precision or ChallengeMode.ClearAll) seed=1729;
        LevelData.BeginAttempt(seed, checkpoint?.cursor ?? 0, checkpoint!=null);
        LevelData.LoadDataFromXML(mainscript.Instance.currentLevel, checkpoint?.starVersion ?? LevelData.CurrentStarVersion,
            checkpoint?.layoutVersion ?? 0);

        if (!reuse)
        {
            var game=mainscript.Instance;
            boardOrigin=game.Balls.parent.position-Vector3.up*game.BoardLayoutOffset;
            createMesh();
        }
        Board = new BoardView(squares);
        //LevelData.LoadDataFromLocal(mainscript.Instance.currentLevel);
        var owner=mainscript.Instance;
        if (!ChallengeRun.Active && LevelData.LayoutVersion==1 && CampaignCup.Bit(owner.currentLevel)!=0)
            owner.Cup=new CampaignCup(owner.currentLevel,LevelData.mode==ModeGame.Rounded,
                checkpoint?.cupCount ?? 0, checkpoint?.cupSide ?? 0);
        if (checkpoint == null) LoadMap(LevelData.map);
        else Restore(checkpoint);
        ChallengeRun.InstallPressure(Board);
        if( LevelData.mode == ModeGame.Vertical || LevelData.mode == ModeGame.Animals )
        {
            var art = reuse ? null : VillageArt.Load("anchor_rail");
            // 06C supplies one continuous rail. Preserve the legacy triptych otherwise.
            bool singleRail=SeasonSkin.Find("rail")!=null;
            if(singleRail && !reuse)
                foreach(var marker in owner.TopBorder.GetComponentsInChildren<SpriteRenderer>())
                    marker.enabled=false;
            for (int group = singleRail ? 0:-1; art && group <= (singleRail ? 0:1); group++)
            {
                var rail = new GameObject("Anchor decoration").AddComponent<SpriteRenderer>();
                rail.sprite = art;
                rail.transform.position = (squares[0].transform.position + squares[10].transform.position)*.5f + Vector3.up*.39f + Vector3.right*(group*2.4f);
                rail.transform.localScale = Vector3.one*((singleRail?7.08f:2.36f)/art.bounds.size.x);
                rail.transform.SetParent(squares[0].transform,true);
                rail.sortingOrder = -1;
            }
            if (checkpoint == null) MoveLevelUp();
            else GamePlay.Instance.GameStatus = GameState.Playing;
        }
        else
        {
            var game = mainscript.Instance;
            Transform rail = game.TopBorder.transform;
            rail.SetParent(null);
            rail.position = new Vector3(rail.position.x, game.topBorder, rail.position.z);
            foreach (SpriteRenderer marker in rail.GetComponentsInChildren<SpriteRenderer>())
                marker.enabled = false;

            Transform pivot = game.Balls.parent;
            pivot.position += Vector3.up * 3f;
            float radius = 0f;
            foreach (SpriteRenderer tile in game.Balls.GetComponentsInChildren<SpriteRenderer>())
            {
                Bounds bounds = tile.bounds;
                // Preserve the original art footprint for framing, independent of transparent padding.
                if (tile.TryGetComponent<ColorBallScript>(out var color))
                {
                    foreach (var original in color.sprites)
                    {
                        if (!original || original.name != "ball_" + color.mainColor) continue;
                        bounds = new Bounds(tile.transform.TransformPoint(original.bounds.center),
                            Vector3.Scale(tile.transform.lossyScale, original.bounds.size));
                        break;
                    }
                }
                radius = Mathf.Max(radius, Vector2.Distance(pivot.position, bounds.center)
                    + Mathf.Max(bounds.extents.x, bounds.extents.y));
            }
            pivot.position += Vector3.up * (game.topBorder - 0.26f - radius - pivot.position.y);
            if (checkpoint != null)
            {
                pivot.position = new Vector3(pivot.position.x, checkpoint.pivotY + game.BoardLayoutOffset, pivot.position.z);
                pivot.rotation = Quaternion.Euler(0f, 0f, checkpoint.rotation);
            }
            Physics2D.SyncTransforms();
            pivot.gameObject.AddComponent<LockLevelRounded>();
            GamePlay.Instance.GameStatus = checkpoint == null ? GameState.PreTutorial : GameState.Playing;
        }
        mainscript.Instance.GetColorsInGame();
        if (!reuse) ShowBugs();
    }


    void Restore(GhostBubble.Checkpoint saved)
    {
        var game = mainscript.Instance;
        if (ChallengeRun.Survival && saved.pressure.shifted) Board.SetStagger(true);
        Board.Stage.Covers.Clear();
        foreach (int cell in Board.Stage.Portals.Keys.ToArray())
            if (CoverRules.Kind(saved.cells[cell]) != CoverKind.Portal)
                Board.Stage.Portals.Remove(cell);
        Board.Stage.Restore(saved.stage);
        for (int cell = 0; cell < saved.cells.Length; cell++)
        {
            int tile = saved.cells[cell];
            if (tile == 0) continue;
            bool stone = tile == BoardEngine.Stone;
            var color = stone ? BallColor.yellow : (BallColor)(tile % 10);
            var bubble = createBall(squares[cell].transform.position, color, false, cell / columns).GetComponent<ball>();
            bubble.isTarget = cell < columns && (saved.targetMask & (1 << cell)) != 0;
            if (stone || CoverRules.Kind(tile) == CoverKind.Wax) bubble.AddObstacle(color, stone);
            Board.RestoreTile(cell, bubble, tile);
        }
        if (LevelData.mode == ModeGame.Vertical)
        {
            Transform pivot = game.Balls.parent;
            pivot.position = new Vector3(pivot.position.x, saved.pivotY + game.BoardLayoutOffset, pivot.position.z);
            Physics2D.SyncTransforms();
        }
        game.TargetCounter1 = saved.targets;
        game.Session.RestoreSequence(saved.sequence);
        game.RestoreCombo(saved.combo);
        game.Specials.Restore(saved.effects);
        mainscript.Score = saved.score;
        LevelData.LimitAmount = saved.shots;
        openingShotIndex = saved.opening;
        restoredShots.Enqueue((BallColor)saved.primary);
        restoredShots.Enqueue((BallColor)saved.reserve);
    }

    public void LoadMap( int[] pMap )
    {
        map = pMap;

        for( int i = 0; i < rows; i++ )
        {
            for( int j = 0; j < columns; j++ )
            {
                int mapValue = map[i * columns + j];
                if( mapValue > 0 )
                {
                    bool wax = LevelData.IsWaxTile(mapValue);
                    bool stone = mapValue == LevelData.StoneTile;
                    BallColor color = wax ? (BallColor)(mapValue - 10) : stone ? BallColor.yellow : (BallColor)mapValue;
                    var bubble = createBall(GetSquare(i, j).transform.position, color, false, i);
                    if (wax || stone)
                        bubble.GetComponent<ball>().AddObstacle(color, stone);
                    Board.Bind(i * columns + j, bubble.GetComponent<ball>(),
                        wax || stone ? mapValue : (int)bubble.GetComponent<ColorBallScript>().mainColor);
                }
                else if( mapValue == 0 && LevelData.mode == ModeGame.Vertical && i == 0 )
                {
                    GameObject star = (GameObject)Instantiate(Resources.Load("Prefabs/TargetStar"),
                        GetSquare(i, j).transform.position, Quaternion.identity);
                    openingStars.Add(star.transform);
                    mainscript.Instance.TargetCounter1++;
                }
            }
        }
    }

    internal void MoveOpeningStars(float delta)
    {
        foreach (Transform star in openingStars)
        {
            if (star != null)
                star.position += Vector3.up * delta;
        }
    }

    private void MoveLevelUp()
    {
        StartCoroutine( MoveUpDownCor() );
    }

    // Preserve the settled positions of the original 30 Hz curve. Its first
    // speed increment preceded the t=0 sample. Rendering only interpolates
    // up to the precomputed endpoint, never deciding which step stops play.
    const float ScrollHz = 30f;
    static float ScrollFraction(float seconds) =>
        Mathf.Clamp01(seconds / (.5f + (seconds + 1f / ScrollHz) / 1.5f));

    public static float ScrollLimit(float railAboveStop, float displacement)
    {
        if (displacement >= 0f) return 1f;
        if (railAboveStop <= 0f) return 0f;
        if (railAboveStop >= -displacement) return 1f;
        // The curve reaches 1 at 1.5 seconds plus two reference ticks.
        for (int tick = 1; tick <= 47; tick++)
        {
            float fraction = ScrollFraction(tick / ScrollHz);
            if (railAboveStop + displacement * fraction <= 0f) return fraction;
        }
        return 1f;
    }

    IEnumerator MoveUpDownCor( bool inGameCheck = false )
    {
        Moving = true;
        yield return new WaitForSeconds( 0.1f );
        if( !inGameCheck )
            GamePlay.Instance.GameStatus = GameState.BlockedGame;

        List<float> table = new List<float>();
        var game = mainscript.Instance;
        float lineY = -1.3f + (inGameCheck ? game.BottomLayoutOffset : game.BoardLayoutOffset);
        Transform bubbles = GameObject.Find( "-Ball" ).transform;
        int i = 0;
        foreach( Transform item in bubbles )
        {
            if( !inGameCheck )
            {
                if( item.position.y < lineY )
                {
                    table.Add( item.position.y );
                }
            }
            else if( !item.GetComponent<ball>().Destroyed )
            {
                if( item.position.y > lineY && game.TopBorder.transform.position.y > 5f + game.BoardLayoutOffset )
                {
                    table.Add( item.position.y );
                }
                else if( item.position.y < lineY + 1f )
                {
                    table.Add( item.position.y );

                }
            }
            i++;
        }


        if( table.Count > 0 )
        {


            float targetY = 0;
            table.Sort();
            if( !inGameCheck ) targetY = lineY - table[0] + 2.5f;
            else targetY = lineY - table[0] + 1.5f;
            GameObject Meshes = GameObject.Find( "-Meshes" );
            Vector3 targetPos = Meshes.transform.position + Vector3.up * targetY;
            float startTime = Time.time;
            Vector3 startPos = Meshes.transform.position;
            float startLayoutOffset = game.BoardLayoutOffset;
            float limit = inGameCheck
                ? ScrollLimit(game.TopBorder.transform.position.y - (5.5f + startLayoutOffset), targetY)
                : 1f;
            float progress = 0f;
            while (progress < limit)
            {
                progress = Mathf.Min(limit, ScrollFraction(Time.time - startTime));
                Vector3 layoutDelta = Vector3.up * (game.BoardLayoutOffset - startLayoutOffset);
                Meshes.transform.position = Vector3.Lerp(startPos, targetPos, progress) + layoutDelta;
                yield return null;
            }
        }

        Moving = false;
        if( GamePlay.Instance.GameStatus == GameState.BlockedGame )
            GamePlay.Instance.GameStatus = GameState.PreTutorial;
        else if (!inGameCheck && GamePlay.Instance.GameStatus != GameState.Pause)
            GamePlay.Instance.GameStatus = GameState.Playing;


    }

    public void MoveLevelDown()
    {
        StartCoroutine( MoveUpDownCor( true ) );
    }

    private bool BubbleBelowLine()
    {
        throw new System.NotImplementedException();
    }

    void ShowBugs()
    {
        int effset = 1;
        for( int i = 0; i < 2; i++ )
        {
            effset *= -1;
            CreateBug( new Vector3( 10 * effset, -3, 0 ) );

        }

    }

    public void CreateBug( Vector3 pos, int value = 1 )
    {
        Transform spiders = GameObject.Find( "Spiders" ).transform;
        List<Bug> listFreePlaces = new List<Bug>();
        foreach( Transform item in spiders )
        {
            if( item.childCount > 0 ) listFreePlaces.Add( item.GetChild( 0 ).GetComponent<Bug>() );
        }

        if( listFreePlaces.Count < 6 )
            Instantiate( bug, pos, Quaternion.identity );
        else
        {
            listFreePlaces.Clear();
            foreach( Transform item in spiders )
            {
                if( item.childCount > 0 )
                {
                    if( item.GetChild( 0 ).GetComponent<Bug>().color == 0 ) listFreePlaces.Add( item.GetChild( 0 ).GetComponent<Bug>() );
                }
            }
            if( listFreePlaces.Count > 0 )
                listFreePlaces[Random.Range( 0, listFreePlaces.Count )].ChangeColor( 1 );
        }
    }

    public void createRow( int j )
    {
        float offset = 0;
        GameObject gm = GameObject.Find( "Creator" );
        for( int i = 0; i < columns; i++ )
        {
            if( j % 2 == 0 ) offset = 0; else offset = offsetStep;
            Vector3 v = new Vector3( transform.position.x + i * thePrefab.transform.localScale.x + offset, transform.position.y - j * thePrefab.transform.localScale.y, transform.position.z );
            createBall( v + Vector3.up * mainscript.Instance.BoardLayoutOffset );
        }
    }

    public GameObject createBall( Vector3 vec, BallColor color = BallColor.random, bool newball = false, int row = 1 )
    {
        if (newball && color == BallColor.random && restoredShots.Count > 0)
            color = restoredShots.Dequeue();
        if (newball && color == BallColor.random)
        {
            if (GamePlay.Instance.GameStatus == GameState.Playing)
                mainscript.Instance.GetColorsInGame();

            var palette = GamePlay.Instance.GameStatus == GameState.Playing && mainscript.colorsDict.Count > 0
                ? mainscript.colorsDict
                : LevelData.colorsDict;
            if (openingShotIndex < LevelData.OpeningShots.Count)
            {
                var openingColor = LevelData.OpeningShots[openingShotIndex++];
                if (palette.ContainsValue(openingColor))
                    color = openingColor;
            }
            if (color == BallColor.random)
                color = palette[LevelData.ShotColorIndex(palette.Count)];
        }
        else if (color == BallColor.random)
            color = LevelData.colorsDict[LevelData.BoardColorIndex(LevelData.colorsDict.Count)];

        GameObject b = Instantiate(ball, transform.position, transform.rotation);
        b.transform.position = new Vector3( vec.x, vec.y, ball.transform.position.z );
        // b.transform.Rotate( new Vector3( 0f, 180f, 0f ) );
        b.GetComponent<ColorBallScript>().SetColor( color );
        b.transform.parent = Meshes.transform;
        b.tag = "" + color;

        if( newball )
        {

            b.gameObject.layer = 17;
            b.transform.parent = Camera.main.transform;
            Rigidbody2D rig = b.AddComponent<Rigidbody2D>();
            // b.collider2D.isTrigger = false;
      //      rig.fixedAngle = true;
            b.GetComponent<CircleCollider2D>().enabled = false;
            rig.gravityScale = 0;
            if( GamePlay.Instance.GameStatus == GameState.Playing )
                b.GetComponent<Animation>().Play();
        }
        else
        {
            b.GetComponent<ball>().enabled = false;
            if( !ChallengeRun.Expanded && LevelData.mode == ModeGame.Vertical && row == 0 )
                b.GetComponent<ball>().isTarget = true;
            b.GetComponent<BoxCollider2D>().offset = Vector2.zero;
            b.GetComponent<BoxCollider2D>().size = new Vector2( 0.5f, 0.5f );
            //Destroy( b.rigidbody2D );
            //b.rigidbody2D.isKinematic = true;
            //Destroy( b.GetComponent < BoxCollider2D>() );
            //b.AddComponent<BoxCollider2D>();
            //b.GetComponent<BoxCollider2D>().enabled = false;
            //b.GetComponent<BoxCollider2D>().enabled = true;
        }
        return b.gameObject;
    }

    void CreateEmptyBall( Vector3 vec )
    {
        GameObject b2 = Instantiate( ball, transform.position, transform.rotation ) as GameObject;
        b2.transform.position = new Vector3( vec.x, vec.y, ball.transform.position.z );
        // b.transform.Rotate( new Vector3( 0f, 180f, 0f ) );
        b2.GetComponent<ColorBallScript>().SetColor( 11 );
        b2.transform.parent = Meshes.transform;
        b2.tag = "empty";
        b2.GetComponent<ball>().enabled = false;
        b2.gameObject.layer = 9;
        b2.GetComponent<Animation>().Play( "cat_idle" );
        b2.GetComponent<SpriteRenderer>().sortingOrder = 20;
        b2.GetComponent<BoxCollider2D>().offset = Vector2.zero;
        b2.GetComponent<BoxCollider2D>().size = new Vector2( 0.5f, 0.5f );

    }

 
    int setColorFrame( string sTag )
    {
        int frame = 0;
        //		if(Camera.main.GetComponent<mainscript>().hd){
        if( sTag == "Orange" ) frame = 7;
        else if( sTag == "Red" ) frame = 3;
        else if( sTag == "Yellow" ) frame = 1;
        else if( sTag == "Rainbow" ) frame = 4;
        else if( sTag == "Pearl" ) frame = 6;
        else if( sTag == "Blue" ) frame = 11;
        else if( sTag == "DarkBlue" ) frame = 8;
        else if( sTag == "Green" ) frame = 10;
        else if( sTag == "Pink" ) frame = 5;
        else if( sTag == "Violet" ) frame = 2;
        else if( sTag == "Brown" ) frame = 9;
        else if( sTag == "Gray" ) frame = 12;
        return frame;
    }

    int setColorFrameBug( string sTag )
    {
        int frame = 0;
        if( sTag == "Orange" ) frame = 5;
        else if( sTag == "Red" ) frame = 3;
        else if( sTag == "Yellow" ) frame = 1;
        else if( sTag == "Rainbow" ) frame = 4;
        else if( sTag == "Pearl" ) frame = 10;
        else if( sTag == "Blue" ) frame = 10;
        else if( sTag == "DarkBlue" ) frame = 8;
        else if( sTag == "Green" ) frame = 7;
        else if( sTag == "Pink" ) frame = 4;
        else if( sTag == "Violet" ) frame = 2;
        else if( sTag == "Brown" ) frame = 9;
        else if( sTag == "Gray" ) frame = 6;
        return frame;
    }

    public string getRandomColorTag()
    {
        int color = 0;
        string sTag = "";
        if( mainscript.stage < 6 )
            color = Random.Range( 0, 4 + mainscript.stage - 1 );
        else
            color = Random.Range( 0, 4 + 6 );

        if( color == 0 ) sTag = "Orange";
        else if( color == 1 ) sTag = "Red";
        else if( color == 2 ) sTag = "Yellow";
        else if( color == 3 ) sTag = "Rainbow";
        else if( color == 4 ) sTag = "Blue";
        else if( color == 5 ) sTag = "Green";
        else if( color == 6 ) sTag = "Pink";
        else if( color == 7 ) sTag = "Violet";
        else if( color == 8 ) sTag = "Brown";
        else if( color == 9 ) sTag = "Gray";
        return sTag;
    }

    public void createMesh()
    {

        GameObject Meshes = GameObject.Find( "-Meshes" );
        // Logical slots only need a Transform and Busy. The old prefab's
        // BoxCollider2D was disabled immediately for all 781 cells.
        squares.Capacity = (rows+1)*columns;
        Vector3 size=thePrefab.transform.localScale;
        for (int row=0;row<=rows;row++)
        {
            float offset=row%2==0 ? 0 : offsetStep;
            for (int col=0;col<columns;col++)
            {
                var cell=new GameObject("Cell "+squares.Count);
                cell.transform.SetParent(Meshes.transform,false);
                cell.transform.localPosition=transform.position+new Vector3(col*size.x+offset,-row*size.y,0);
                cell.transform.localScale=size;
                var slot=cell.AddComponent<Grid>();
                slot.offset=offset;
                slot.enabled=false;
                squares.Add(cell);
            }
            lastRow=row;
        }
    }

    public GameObject GetSquare( int row, int col )
    {
        return squares[row * columns + col];
    }


}
