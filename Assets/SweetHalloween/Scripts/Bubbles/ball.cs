using UnityEngine;
using System.Collections;
using System.Threading;
using InitScriptName;
public class ball : MonoBehaviour
{
    private int waxLayers;
    private BallColor coveredColor;
    private TextMesh waxMark;
    public bool IsStone { get; private set; }

    public void AddObstacle(BallColor color, bool stone)
    {
        gameObject.tag = "empty";
        IsStone = stone;
        ThemeArt.Protect(GetComponent<SpriteRenderer>());
        var sprite = GetComponent<SpriteRenderer>();
        sprite.color = stone ? new Color(0.53f, 0.59f, 0.69f) : new Color(0.87f, 0.69f, 0.54f);
        if (stone)
            return;
        coveredColor = color;
        waxLayers = 2;
        waxMark = new GameObject("Wax seal").AddComponent<TextMesh>();
        waxMark.transform.SetParent(transform, false);
        waxMark.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        waxMark.anchor = TextAnchor.MiddleCenter;
        waxMark.alignment = TextAlignment.Center;
        waxMark.characterSize = 0.13f;
        waxMark.fontSize = 40;
        waxMark.text = "II";
        waxMark.color = new Color(1f, 0.95f, 0.75f);
        var renderer = waxMark.GetComponent<MeshRenderer>();
        renderer.sortingLayerID = sprite.sortingLayerID;
        renderer.sortingOrder = sprite.sortingOrder + 1;
    }

    public int Cell { get; internal set; } = -1;

    internal void RemoveWax(int amount)
    {
        waxLayers = Mathf.Max(0, waxLayers - amount);
        var model = creatorBall.Instance.Board.Model;
        if (waxLayers == 0) creatorBall.Instance.Board.Stage.Break(model[Cell]);
        model.Remove(Cell);
        model.Place(Cell, waxLayers == 0 ? (int)coveredColor : 20 + (int)coveredColor);
        if (waxLayers == 0)
        {
            GetComponent<ColorBallScript>().SetColor(coveredColor);
            GetComponent<SpriteRenderer>().color = Color.white;
            Destroy(waxMark.gameObject);
        }
        else
            waxMark.text = "I";
    }

    private static void DamageAdjacentWax(ArrayList group)
    {
        var affected = new System.Collections.Generic.HashSet<ball>();
        foreach (GameObject popped in group)
        {
            foreach (var collider in Physics2D.OverlapCircleAll(popped.transform.position, 0.75f, 1 << 9))
            {
                var obstacle = collider.GetComponent<ball>();
                if (obstacle != null && obstacle.waxLayers > 0)
                    affected.Add(obstacle);
            }
        }
        foreach (var obstacle in affected)
            obstacle.RemoveWax(1);
    }

    public Sprite[] sprites;
    public Sprite[] boosts;
    public bool isTarget;

    //	 public OTSprite sprite;                    // This star's sprite class
    Vector2 speed =                     // Star movement speed / second
        new Vector2( 250, 250 );
    public Vector3 target;
    Vector2 worldPos;
    Vector3 forceVect;
    public bool setTarget;
    public float startTime;
    public GameObject mesh;
    Vector2[] meshArray;
    public bool findMesh;
    Vector3 dropTarget;
    float row;
    string str;
    public bool newBall;
    float mTouchOffsetX;
    float mTouchOffsetY;
    float xOffset;
    float yOffset;
    public Vector3 targetPosition;
    private bool destroyed;
    public bool NotSorting;

    public bool Destroyed
    {
        get { return destroyed; }
        set
        {
            if( value )
            {
                GetComponent<BoxCollider2D>().enabled = false;
                GetComponent<SpriteRenderer>().enabled = false;

            }
            if (value && Cell >= 0) creatorBall.Instance.Board.Unbind(this);
            destroyed = value;
        }
    }
    //	private OTSpriteBatch spriteBatch = null;  
    public int countNEarBalls;
    bool gameOver;
    bool isPaused;
    public AudioClip swish;
    public AudioClip pops;
    public AudioClip join;
    Vector3 meshPos;
    bool dropedDown;
    bool rayTarget;
    RaycastHit2D[] bugHits;
    RaycastHit2D[] bugHits2;
    RaycastHit2D[] bugHits3;
    public bool falling;
    Animation character;
    private bool fireBall;
    private static int fireworks;
    private int fireBallLimit = 10;
    private bool launched;
    private bool animStarted;

    // Use this for initialization
    void Start()
    {
        character = GameObject.Find( "Character" ).gameObject.GetComponent<Animation>();
        meshPos = new Vector3( -1000, -1000, -10 );
        //  sprite = GetComponent<OTSprite>();
        //sprite.passive = true;
        //	sprite.onCollision = OnCollision;
        dropTarget = transform.position;
        //		spriteBatch = GameObject.Find("SpriteBatch").GetComponent<OTSpriteBatch>();    
        // Add the custom tile action controller to this tile
        //      sprite.AddController(new MyActions(this));  

        gameOver = Camera.main.GetComponent<mainscript>().gameOver;
        isPaused = Camera.main.GetComponent<mainscript>().isPaused;
        dropedDown = Camera.main.GetComponent<mainscript>().dropingDown;
    }

    IEnumerator AllowLaunchBall()
    {
        yield return new WaitForSeconds( 2 );
        mainscript.StopControl = false;

    }

    public void PushBallAFterWin()
    {
		GetComponent<BoxCollider2D>().offset = Vector2.zero;
        GetComponent<BoxCollider2D>().size = new Vector2( 0.5f, 0.5f );

        setTarget = true;
        startTime = Time.time;
        target = Vector3.zero;
        Invoke( "StartFall", 0.4f );
    }

    // Update is called once per frame
    void Update()
    {
        if( Input.GetMouseButtonUp( 0 ) )
        {
            if (!launched && !setTarget && mainscript.Instance.newBall2 == null && newBall
                && !mainscript.Instance.gameOver && GamePlay.Instance.GameStatus == GameState.Playing
                && DrawLine.CanReleaseShot())
            {
                TryLaunch(Camera.main.ScreenToWorldPoint(Input.mousePosition));
            }
        }

        if( setTarget && launched && !specialContact.HasValue )
            triggerEnter();
    }

    public bool TryLaunch(Vector2 aim)
    {
        Vector2 direction = aim - (Vector2)transform.position;
        if (!newBall || launched || setTarget || aim.y <= mainscript.Instance.MinimumAimY ||
            direction.y <= 0 || !mainscript.Instance.BeginShot(this, aim)) return false;
        DrawLine.CancelAim();
        launched = setTarget = true;
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.swish[0]);
        GetComponent<CircleCollider2D>().enabled = !fireBall;
        target = aim;
        startTime = Time.time;
        dropTarget = transform.position;
        InitScript.Instance.BoostActivated = false;
        var body = GetComponent<Rigidbody2D>();
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.linearVelocity = direction.normalized * 15f;
        incoming = body.linearVelocity;
        return true;
    }

    Vector2 incoming;
    int? specialContact;

    // Flush after all callbacks of the first contacting step, before another simulation
    // or the session deadline check, whichever comes first.
    internal void FlushSpecialContact()
    {
        if (!specialContact.HasValue) return;
        int cell = specialContact.Value;
        specialContact = null;
        StopBall(cell);
    }

    void ContactBoard(int cell)
    {
        if (!mainscript.Instance.Specials.Active)
        {
#if UNITY_EDITOR
            // A normal shot ends at the rail. A side contact in the terminal
            // step cannot redirect a later step, regardless of callback order.
            if (cell == -1) mainscript.Instance.ReplayWallContacts = banksBeforeStep;
#endif
            StopBall(cell);
            return;
        }
        specialContact = SpecialEngine.Contact(specialContact ?? -1, cell);
        mainscript.Instance.PendingImpact = this;
    }
    int exitPortal = -1;
    System.Collections.Generic.HashSet<int> traversed;

#if UNITY_EDITOR
    int banksBeforeStep;
#endif
    void FixedUpdate()
    {
        FlushSpecialContact();
#if UNITY_EDITOR
        if (launched && setTarget) banksBeforeStep = mainscript.Instance.ReplayWallContacts;
#endif
        if (!setTarget || !launched) return;
        var body = GetComponent<Rigidbody2D>();
        if (body.linearVelocity.sqrMagnitude > 0)
            body.linearVelocity = body.linearVelocity.normalized * 15f;
        incoming = body.linearVelocity;
    }

    public void SetBoost( BoostType boostType )
    {
        tag = "Ball";
        GetComponent<SpriteRenderer>().sprite = boosts[(int)boostType - 1];
        if( boostType == BoostType.ColorBallBoost )
        {
            GameObject rainbow = Instantiate( Resources.Load( "Particles/Rainbow" ) ) as GameObject;
            rainbow.transform.parent = gameObject.transform;
            rainbow.transform.localPosition = Vector3.zero + Vector3.back * 10;
        }
        if( boostType == BoostType.FireBallBoost )
        {
            GameObject Fireball = Instantiate( Resources.Load( "Particles/Fireball" ) ) as GameObject;
            Fireball.transform.parent = gameObject.transform;
            Fireball.transform.localPosition = Vector3.zero + Vector3.back * 10;

            GetComponent<SpriteRenderer>().sortingOrder = 10;
            GetComponent<CircleCollider2D>().enabled = false; 
            fireBall = true;
            fireHits = new();
        }
    }

    public bool findInArray( ArrayList b, GameObject destObj )
    {
        foreach( GameObject obj in b )
        {

            if( obj == destObj ) return true;
        }
        return false;
    }

    internal void Pop()
    {
        if (Destroyed || falling) return;
        gameObject.layer = 0;
        Destroyed = true;
        growUp();
    }

    Pot destinationPot;
    int settledPoints;
    internal void DropTo(Pot pot,int points)
    {
        destinationPot=pot;
        settledPoints=points;
        StartFall();
    }

    public void StartFall()
    {
        if (falling || Destroyed) return;
        if (Cell >= 0) creatorBall.Instance.Board.Unbind(this);
        enabled = false;
        if( LevelData.mode == ModeGame.Vertical && isTarget )
        {
            Instantiate( Resources.Load( "Prefabs/TargetStar" ), gameObject.transform.position, Quaternion.identity );
        }
        else if( LevelData.mode == ModeGame.Animals && isTarget )
        {
            StartCoroutine( FlyToTarget() );
        }
        setTarget = false;
        transform.SetParent( null );
        if (destinationPot || ChallengeRun.Survival)
        {
            // A just-attached rigidbody may already be queued for destruction.
            // Detached pieces are visual only and cannot wedge between live cells.
            falling=true;
            GetComponent<CircleCollider2D>().enabled=false;
            GetComponent<BoxCollider2D>().enabled=false;
            if (TryGetComponent<Rigidbody2D>(out var body)) body.simulated=false;
            StartCoroutine(LoosePiece());
            return;
        }
        gameObject.layer = 13;
        gameObject.tag = "Ball";
        if( gameObject.GetComponent<Rigidbody2D>() == null ) gameObject.AddComponent<Rigidbody2D>();
        gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Dynamic;
        gameObject.GetComponent<Rigidbody2D>().gravityScale = 1;
        gameObject.GetComponent<Rigidbody2D>().constraints &= ~RigidbodyConstraints2D.FreezeRotation;
        gameObject.GetComponent<Rigidbody2D>().linearVelocity = gameObject.GetComponent<Rigidbody2D>().linearVelocity + new Vector2( Random.Range( -2, 2 ), 0 );
        gameObject.GetComponent<CircleCollider2D>().enabled = true;
        gameObject.GetComponent<CircleCollider2D>().isTrigger = false;
        gameObject.GetComponent<CircleCollider2D>().radius = 0.3f;
        GetComponent<ball>().falling = true;

    }

    IEnumerator LoosePiece()
    {
        var start=transform.position;
        float duration=destinationPot ? Mathf.Clamp(.3f+(start.y-destinationPot.transform.position.y)*.046f,.36f,.81f) : 1.35f;
        var depth=destinationPot ? destinationPot.Depth : null;
        int generation=destinationPot ? destinationPot.Generation : 0;
        var source=depth ? GetComponent<SpriteRenderer>() : null;
        UnityEngine.UI.Image ghost=null;
        for (float t=0;t<duration;t+=Time.deltaTime)
        {
            if (destinationPot)
            {
                float p=t/duration;
                Vector3 end=destinationPot.transform.position+Vector3.up*.32f;
                if(generation!=destinationPot.Generation) { Destroy(gameObject); yield break; }
                var path=new Vector3(Mathf.SmoothStep(start.x,end.x,p),Mathf.Lerp(start.y,end.y,p*p),start.z);
                if(depth)
                {
                    path=depth.Path(path,p);
                    if(!ghost && p>=.66f) ghost=depth.Rent(source);
                    if(ghost) depth.Project(ghost,path);
                }
                transform.position=path;
            }
            else transform.position=start+Vector3.down*(12f*t*t);
            yield return null;
        }
        if(destinationPot && generation==destinationPot.Generation)
        {
            if(ghost && depth) depth.Return(ghost);
            destinationPot.Catch(settledPoints);
        }
        Destroy(gameObject);
    }

    IEnumerator FlyToTarget()
    {
        Vector3 targetPos = new Vector3( 2.3f, 6, 0 );
        if(mainscript.Instance.TargetCounter1 < mainscript.Instance.TotalTargets)
            mainscript.Instance.TargetCounter1++;

        AnimationCurve curveX = new AnimationCurve( new Keyframe( 0, transform.position.x ), new Keyframe( 0.5f, targetPos.x ) );
        AnimationCurve curveY = new AnimationCurve( new Keyframe( 0, transform.position.y ), new Keyframe( 0.5f, targetPos.y ) );
        curveY.AddKey( 0.2f, transform.position.y - 1 );
        float startTime = Time.time;
        Vector3 startPos = transform.position;
        float distCovered = 0;
        while( distCovered < 0.6f )
        {
            distCovered = ( Time.time - startTime );
            transform.position = new Vector3( curveX.Evaluate( distCovered ), curveY.Evaluate( distCovered ), 0 );
            transform.Rotate( Vector3.back * 10 );
            yield return new WaitForEndOfFrame();
        }
        Destroy( gameObject );

    }

    void Attach(int hit)
    {
        var board = creatorBall.Instance.Board;
        int cell = board.Nearest(transform.position, hit);
#if UNITY_EDITOR
        if (Application.isBatchMode)
            Debug.Log($"TRACE_CONTACT hit={hit} impact={transform.position:F4} cell={cell}");
#endif
        if (cell < 0)
        {
            FinishMiss();
            return;
        }

        var square = creatorBall.Instance.squares[cell];
        var body = GetComponent<Rigidbody2D>();
        body.simulated = false;
        Destroy(body);
        transform.SetParent(mainscript.Instance.Balls);
        transform.position = square.transform.position;
        gameObject.layer = 9;
        newBall = false;
        GetComponent<CircleCollider2D>().enabled = false;
        board.Bind(cell, this, (int)GetComponent<ColorBallScript>().mainColor);
        mainscript.Instance.Impact(this, cell);
        enabled = false;
        if (LevelData.mode == ModeGame.Rounded)
            LockLevelRounded.Instance.Rotate(target, transform.position);
        var animations = mainscript.Instance.animTable;
        animations.Clear();
        // Legacy recoil writes the collider transform back over a later feed.
        // Survival keeps the collision root fixed to its bound cell.
        if (!ChallengeRun.Survival) PlayHitAnim(transform.position, animations);
    }

    void FinishMiss()
    {
        setTarget = false;
        mainscript.Instance.Impact(this, -1);
        Destroy(gameObject);
    }

    public void PlayHitAnim( Vector3 newBallPos, Hashtable animTable )
    {

        int layerMask = 1 << LayerMask.NameToLayer( "Ball" );
        Collider2D[] fixedBalls = Physics2D.OverlapCircleAll( transform.position, 0.5f, layerMask );
        float force = 0.15f;
        foreach( Collider2D obj in fixedBalls )
        {
            if( !animTable.ContainsKey( obj.gameObject ) && obj.gameObject != gameObject && animTable.Count < 50 )
                obj.GetComponent<ball>().PlayHitAnimCorStart( newBallPos, force, animTable );
        }
        if( fixedBalls.Length > 0 && !animTable.ContainsKey( gameObject ) )
            PlayHitAnimCorStart( fixedBalls[0].gameObject.transform.position, 0, animTable );
    }

    public void PlayHitAnimCorStart( Vector3 newBallPos, float force, Hashtable animTable )
    {
        if( !animStarted )
        {
            StartCoroutine( PlayHitAnimCor( newBallPos, force, animTable ) );
            PlayHitAnim( newBallPos, animTable );
        }
    }

    public IEnumerator PlayHitAnimCor( Vector3 newBallPos, float force, Hashtable animTable )
    {
        animStarted = true;
        animTable.Add( gameObject, gameObject );
        if (CompareTag("centerball")) { animStarted = false; yield break; }
        yield return new WaitForFixedUpdate();
        float dist = Vector3.Distance( transform.position, newBallPos );
        if (dist < 0.001f) { animStarted = false; yield break; }
        force = 1 / dist + force;
        newBallPos = transform.position - newBallPos;
        if( transform.parent == null )
        {
            animStarted = false;
            yield break;
        }
        newBallPos = Quaternion.AngleAxis( transform.parent.parent.rotation.eulerAngles.z, Vector3.back ) * newBallPos;
        newBallPos = newBallPos.normalized;
        newBallPos = transform.localPosition + ( newBallPos * force / 10 );

        float startTime = Time.time;
        Vector3 startPos = transform.localPosition;
        float speed = force * 5;
        float distCovered = 0;
        while( distCovered < 1 && !float.IsNaN( newBallPos.x ) )
        {
            distCovered = ( Time.time - startTime ) * speed;
            if( this == null ) yield break;
            //   if( destroyed ) yield break;
            if( falling )
            {
     //           transform.localPosition = startPos;
                yield break;
            }
            transform.localPosition = Vector3.Lerp( startPos, newBallPos, distCovered );
            yield return new WaitForEndOfFrame();
        }
        Vector3 lastPos = transform.localPosition;
        startTime = Time.time;
        distCovered = 0;
        while( distCovered < 1 && !float.IsNaN( newBallPos.x ) )
        {
            distCovered = ( Time.time - startTime ) * speed;
            if( this == null ) yield break;
            if( falling )
            {
          //      transform.localPosition = startPos;
                yield break;
            }
            transform.localPosition = Vector3.Lerp( lastPos, startPos, distCovered );
            yield return new WaitForEndOfFrame();
        }
        transform.localPosition = startPos;
        animStarted = false;
    }
    void OnCollisionEnter2D( Collision2D coll )
    {
        if (launched && setTarget && coll.collider.gameObject.layer == LayerMask.NameToLayer("Border"))
        {
            mainscript.Instance.BankShot = true;
            if (mainscript.Instance.FirstWall==0 && DrawLine.Reflects(coll.collider))
                mainscript.Instance.FirstWall = transform.position.x < 0 ? -1 : 1;
#if UNITY_EDITOR || GB_QA05
            if (DrawLine.Reflects(coll.collider))
            {
                mainscript.Instance.ReplayWallContacts++;
#if UNITY_EDITOR
                AdventureFx.At("shooting_trail",transform.position);
#endif
            }
#endif
        }
        OnTriggerEnter2D( coll.collider );
    }

    void OnTriggerEnter2D( Collider2D other )
    {
        if (!setTarget || !launched) return;
        if (other.TryGetComponent<ball>(out var hit) && hit.Cell >= 0)
        {
            var board = creatorBall.Instance.Board;
            if (hit.Cell == exitPortal) return;
            if (!fireBall && !mainscript.Instance.Specials.Active &&
                board.Stage.Portals.TryGetValue(hit.Cell, out int exit))
            {
                traversed ??= new();
                if (traversed.Add(hit.Cell))
                {
                    exitPortal = exit;
                    var body = GetComponent<Rigidbody2D>();
                    body.position = (Vector2)creatorBall.Instance.squares[exit].transform.position + incoming.normalized * 0.65f;
                    body.linearVelocity = incoming;
                    return;
                }
            }
            if (fireBall)
            {
                if (!fireHits.Add(hit.Cell)) return;
                if (hit.waxLayers > 0) { hit.RemoveWax(2); return; }
                if (hit.CompareTag("centerball")) return;
                DestroySingle(hit.gameObject);
                if (--fireBallLimit <= 0) FinishMiss();
                return;
            }
            if (ChallengeRun.Mode==ChallengeMode.Endless) board.TreatContact=hit.Cell;
            ContactBoard(hit.Cell);
        }
        else if (other.gameObject == mainscript.Instance.TopBorder && LevelData.mode == ModeGame.Vertical)
            ContactBoard(-1);
    }

    System.Collections.Generic.HashSet<int> fireHits;

    void StopBall(int hit)
    {
        mainscript.lastBall = transform.position;
        setTarget = false;
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        var box = GetComponent<BoxCollider2D>();
        box.offset = Vector2.zero;
        box.size = new Vector2(0.5f, 0.5f);
        if (mainscript.Instance.Specials.Active)
        {
            var game = mainscript.Instance;
            Vector2 local = game.Balls.InverseTransformDirection(incoming);
            int axis = Mathf.RoundToInt(-Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg / 60f);
            game.ImpactAxis = (axis + 6) % 6;
            game.Impact(this, hit);
            Destroy(gameObject);
        }
        else if (fireBall) FinishMiss();
        else if (GetComponent<SpriteRenderer>().sprite == boosts[0])
        {
            mainscript.Instance.Impact(this, -1);
            DestroyAround();
        }
        else Attach(hit);
    }

    void DestroyAround()
    {
        ArrayList b = new ArrayList();
        b.Add( gameObject );
        int layerMask = 1 << LayerMask.NameToLayer( "Ball" );
        Collider2D[] meshes = Physics2D.OverlapCircleAll( transform.position, 1f, layerMask );
        foreach( Collider2D obj1 in meshes )
        {
            GameObject obj = obj1.gameObject;
            if( !findInArray( b, obj ) && obj.tag != "centerball" && !obj.tag.Contains( "animal" ) && !obj.tag.Contains( "empty" ) )
            {
                b.Add( obj );
            }
        }
        if( b.Count >= 0 )
        {
            mainscript.Instance.ComboCount++;
            DamageAdjacentWax(b);
            foreach (GameObject item in b) item.GetComponent<ball>().Pop();
            mainscript.Instance.PopupScore(GameSession.PopScore(b.Count), transform.position);
        }

    }

    void triggerEnter()
    {
        var game = mainscript.Instance;
        var body = GetComponent<Rigidbody2D>();
        Vector2 velocity = body.linearVelocity;
        if (transform.position.y <= game.bottomBorder && velocity.y < 0)
        {
            FinishMiss();
            return;
        }
        if (fireBall && ((transform.position.x <= game.leftBorder && velocity.x < 0) ||
                         (transform.position.x >= game.rightBorder && velocity.x > 0)))
            velocity.x = -velocity.x;
        if (transform.position.y >= game.topBorder && velocity.y > 0 && LevelData.mode == ModeGame.Rounded)
            velocity.y = -velocity.y;
        body.linearVelocity = velocity;
    }

    void DestroySingle(GameObject obj)
    {
        var bubble = obj.GetComponent<ball>();
        if (bubble.Destroyed || bubble.falling) return;
        bubble.Pop();
        mainscript.Instance.PopupScore(10, transform.position);
    }

    bool splashed;
    public bool SplashDestroy()
    {
        if (splashed) return false;
        splashed = true;
        if (setTarget && launched) FinishMiss();
        else Destroy(gameObject);
        return true;
    }

    public void destroy()
    {
        growUpPlaySound();
        destroy( gameObject );
    }

    public void destroy( GameObject obj )
    {
        if( obj.name.IndexOf( "ball" ) == 0 ) obj.layer = 0;

        Camera.main.GetComponent<mainscript>().bounceCounter = 0;
        //	collider.enabled = false;
        obj.GetComponent<ball>().Destroyed = true;
        //	Destroy(obj);
        //obj.GetComponent<ball>().growUpPlaySound();
        obj.GetComponent<ball>().growUp();
        //	Invoke("playPop",1/(float)Random.Range(2,10));
        Camera.main.GetComponent<mainscript>().explode( obj.gameObject );
        //     if (name.IndexOf("bug") < 0)
        //       Score.Instance.addScore(3);

    }

    public void growUp()
    {
        StartCoroutine( explode() );
    }

    public void growUpPlaySound()
    {
        Invoke( "growUpDelayed", 1 / (float)Random.Range( 2, 10 ) );
    }

    public void growUpDelayed()
    {
        StartCoroutine( explode() );
    }

    void playPop()
    {
    }


    IEnumerator explode()
    {

        float startTime = Time.time;
        float endTime = Time.time + 0.1f;
        Vector3 tempPosition = transform.localScale;
        Vector3 targetPrepare = transform.localScale * 1.2f;

        GetComponent<CircleCollider2D>().enabled = false;
        GetComponent<BoxCollider2D>().enabled = false;


        while( !isPaused && endTime > Time.time )
        {
            //transform.position  += targetPrepare * Time.deltaTime;
            transform.localScale = Vector3.Lerp( tempPosition, targetPrepare, ( Time.time - startTime ) * 10 );
            //	transform.position  = targetPrepare ;
            yield return new WaitForEndOfFrame();
        }
        //      yield return new WaitForSeconds(0.01f );
        if(AdventureArt.Available) AdventureFx.At("bubble_pop",transform.position);
        else
        {
        GameObject prefab = Resources.Load( "Particles/BubbleExplosion" ) as GameObject;

        GameObject explosion = (GameObject)Instantiate( prefab, gameObject.transform.position + Vector3.back * 20f, Quaternion.identity );
        if( mesh != null )
            explosion.transform.parent = mesh.transform;
        }
        //   if( !isPaused )
        if (!ChallengeRun.Survival) CheckNearCloud();

        if( LevelData.mode == ModeGame.Vertical && isTarget )
        {
            Instantiate( Resources.Load( "Prefabs/TargetStar" ), gameObject.transform.position, Quaternion.identity );
        }
        else if( LevelData.mode == ModeGame.Animals && isTarget )
        {
           // Instantiate( Resources.Load( "Prefabs/TargetStar" ), gameObject.transform.position, Quaternion.identity );
        }
        // Do not leave a popped sprite over a newly inserted roof for a second.
        if (ChallengeRun.Survival) Destroy(gameObject);
        else Destroy( gameObject, 1 );

    }
    void CheckNearCloud()
    {
        int layerMask = 1 << LayerMask.NameToLayer( "Ball" );
        Collider2D[] meshes = Physics2D.OverlapCircleAll( transform.position, 1f, layerMask );
        foreach( Collider2D obj1 in meshes )
        {
            if( obj1.gameObject.tag == "cloud" )
            {
                GameObject obj = obj1.gameObject;
                float distTemp = Vector3.Distance( transform.position, obj.transform.position );
                if( distTemp <= 1f )
                {
                    obj.GetComponent<ColorBallScript>().ChangeRandomColor();
                }
            }
        }

    }

    public void ShowFirework()
    {
        fireworks++;
        if( fireworks <= 2 )
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.hit );

    }




}
