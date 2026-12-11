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

    // Use this for initialization
    void Start()
    {
        Instance = this;
        ball = ball_hd;
        bug = bug_hd;
        thePrefab.transform.localScale = new Vector3( 0.67f, 0.58f, 1 );
        Meshes = GameObject.Find( "-Ball" );
        LevelData.BeginAttempt();
        LevelData.LoadDataFromXML( mainscript.Instance.currentLevel );

        createMesh();
        //LevelData.LoadDataFromLocal(mainscript.Instance.currentLevel);
        LoadMap( LevelData.map );
        if( LevelData.mode == ModeGame.Vertical || LevelData.mode == ModeGame.Animals )
            MoveLevelUp();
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
                radius = Mathf.Max(radius, Vector2.Distance(pivot.position, bounds.center)
                    + Mathf.Max(bounds.extents.x, bounds.extents.y));
            }
            pivot.position += Vector3.up * (game.topBorder - 0.26f - radius - pivot.position.y);
            Physics2D.SyncTransforms();
            pivot.gameObject.AddComponent<LockLevelRounded>();
            GamePlay.Instance.GameStatus = GameState.PreTutorial;
        }
        Camera.main.GetComponent<mainscript>().connectNearBallsGlobal();
        StartCoroutine( getBallsForMesh() );
        ShowBugs();
    }


    public void LoadMap( int[] pMap )
    {
        map = pMap;
        int key = -1;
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
                }
                else if( mapValue == 0 && LevelData.mode == ModeGame.Vertical && i == 0 )
                {
                    GameObject star = (GameObject)Instantiate(Resources.Load("Prefabs/TargetStar"),
                        GetSquare(i, j).transform.position, Quaternion.identity);
                    openingStars.Add(star.transform);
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

    IEnumerator MoveUpDownCor( bool inGameCheck = false )
    {
        yield return new WaitForSeconds( 0.1f );
        if( !inGameCheck )
            GamePlay.Instance.GameStatus = GameState.BlockedGame;
        bool up = false;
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
                    up = true;
                }
            }
            i++;
        }


        if( table.Count > 0 )
        {
            if( up ) AddMesh();

            float targetY = 0;
            table.Sort();
            if( !inGameCheck ) targetY = lineY - table[0] + 2.5f;
            else targetY = lineY - table[0] + 1.5f;
            GameObject Meshes = GameObject.Find( "-Meshes" );
            Vector3 targetPos = Meshes.transform.position + Vector3.up * targetY;
            float startTime = Time.time;
            Vector3 startPos = Meshes.transform.position;
            float startLayoutOffset = game.BoardLayoutOffset;
            float speed = 0.5f;
            float distCovered = 0;
            while( distCovered < 1 )
            {
           //                     print( table.Count );
                speed += Time.deltaTime / 1.5f;
                distCovered = ( Time.time - startTime ) / speed;
                Vector3 layoutDelta = Vector3.up * (game.BoardLayoutOffset - startLayoutOffset);
                Meshes.transform.position = Vector3.Lerp(startPos, targetPos, distCovered) + layoutDelta;
                yield return null;
                if( startPos.y > targetPos.y )
                {
                    if( game.TopBorder.transform.position.y <= 5.5f + game.BoardLayoutOffset && inGameCheck ) break;
                }
            }
        }

        //        Debug.Log("lift finished");
        if( GamePlay.Instance.GameStatus == GameState.BlockedGame )
            GamePlay.Instance.GameStatus = GameState.PreTutorial;
        else if( GamePlay.Instance.GameStatus != GameState.GameOver && GamePlay.Instance.GameStatus != GameState.Win )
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

    // Update is called once per frame
    void Update()
    {

    }

    IEnumerator getBallsForMesh()
    {
        GameObject[] meshes = GameObject.FindGameObjectsWithTag( "Mesh" );
        foreach( GameObject obj1 in meshes )
        {
            Collider2D[] fixedBalls = Physics2D.OverlapCircleAll( obj1.transform.position, 0.2f, 1 << 9 );  //balls
            foreach( Collider2D obj in fixedBalls )
            {
                obj1.GetComponent<Grid>().Busy = obj.gameObject;
                //	obj.GetComponent<bouncer>().offset = obj1.GetComponent<Grid>().offset;
            }
        }
        yield return new WaitForSeconds( 0.5f );
    }

    public void EnableGridColliders()
    {
        foreach( GameObject item in squares )
        {
            item.GetComponent<BoxCollider2D>().enabled = true;
        }
    }
    public void OffGridColliders()
    {
        foreach( GameObject item in squares )
        {
            item.GetComponent<BoxCollider2D>().enabled = false;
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

        GameObject[] fixedBalls = GameObject.FindObjectsOfType( typeof( GameObject ) ) as GameObject[];
        b.name = b.name + fixedBalls.Length.ToString();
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
            if( LevelData.mode == ModeGame.Vertical && row == 0 )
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
        float offset = 0;

        for( int j = 0; j < rows + 1; j++ )
        {
            for( int i = 0; i < columns; i++ )
            {
                if( j % 2 == 0 ) offset = 0; else offset = offsetStep;
                GameObject b = Instantiate( thePrefab, transform.position, transform.rotation ) as GameObject;
                Vector3 v = new Vector3( transform.position.x + i * b.transform.localScale.x + offset, transform.position.y - j * b.transform.localScale.y, transform.position.z );
                b.transform.parent = Meshes.transform;
                b.transform.localPosition = v;
                GameObject[] fixedBalls = GameObject.FindGameObjectsWithTag( "Mesh" );
                b.name = b.name + fixedBalls.Length.ToString();
                b.GetComponent<Grid>().offset = offset;
                squares.Add( b );
                lastRow = j;
            }
        }
        creatorBall.Instance.OffGridColliders();

    }

    public void AddMesh()
    {
        GameObject Meshes = GameObject.Find( "-Meshes" );
        float offset = 0;
        int j = lastRow + 1;
        for( int i = 0; i < columns; i++ )
        {
            if( j % 2 == 0 ) offset = 0; else offset = offsetStep;
            GameObject b = Instantiate( thePrefab, transform.position, transform.rotation ) as GameObject;
            Vector3 v = new Vector3( transform.position.x + i * b.transform.localScale.x + offset, transform.position.y - j * b.transform.localScale.y, transform.position.z );
            b.transform.parent = Meshes.transform;
            b.transform.position = v + Vector3.up * mainscript.Instance.BoardLayoutOffset;
            GameObject[] fixedBalls = GameObject.FindGameObjectsWithTag( "Mesh" );
            b.name = b.name + fixedBalls.Length.ToString();
            b.GetComponent<Grid>().offset = offset;
            squares.Add( b );
        }
        lastRow = j;

    }

    public GameObject GetSquare( int row, int col )
    {
        return squares[row * columns + col];
    }


}
