using UnityEngine;
using System.Collections;

public class bouncer : MonoBehaviour
{
    Vector3 tempPosition;
    Vector3 targetPrepare;
    bool isPaused;
    public bool startBounce;
    float startTime;
    public float offset;
    public ArrayList nearBalls = new ArrayList();
    //	private OTSpriteBatch spriteBatch = null;  
    GameObject Meshes;
    public int countNEarBalls;
    float gameOverBorder;

    // Use this for initialization
    void Start()
    {
        isPaused = Camera.main.GetComponent<mainscript>().isPaused;
        gameOverBorder = Camera.main.GetComponent<mainscript>().gameOverBorder;
        targetPrepare = transform.position;
    }

    // Update is called once per frame
    void Update()
    {
    }

    IEnumerator bonceCoroutine()
    {

        while (Vector3.Distance(transform.position, targetPrepare) > 1 && !isPaused && !GetComponent<ball>().setTarget)
        {
            //transform.position  += targetPrepare * Time.deltaTime;
            transform.position = Vector3.Lerp(tempPosition, targetPrepare, (Time.time - startTime) * 2f);
            //	transform.position  = targetPrepare ;
            yield return new WaitForSeconds(1f / 30f);
        }

    }

    IEnumerator bonceToCatapultCoroutine()
    {

        /*	while (Vector3.Distance(transform.position, targetPrepare)>1 && !isPaused && !GetComponent<ball>().setTarget ){
                //transform.position  += targetPrepare * Time.deltaTime;
                transform.position = Vector3.Lerp(tempPosition, targetPrepare,  (Time.time - startTime)*2);
                //	transform.position  = targetPrepare ;
                yield return new WaitForSeconds(1f/5f);
            }
            if(!isPaused)*/
        Invoke("delayedBonceToCatapultCoroutine", 0.5f);
        yield return new WaitForSeconds(1f / 5f);
    }

    void delayedBonceToCatapultCoroutine()
    {
        transform.position = targetPrepare;
        GetComponent<ball>().newBall = true;

    }

    void newBall()
    {
        GetComponent<ball>().newBall = true;
        Grid.waitForAnim = false;
    }

    public void bounceToCatapult(Vector3 vector3)
    {
        vector3 = new Vector3(vector3.x, vector3.y, gameObject.transform.position.z);
        tempPosition = transform.position;
        targetPrepare = vector3;
        startBounce = true;
        startTime = Time.time;
        iTween.MoveTo(gameObject, iTween.Hash("position", vector3, "time", 0.3, "easetype", iTween.EaseType.linear, "onComplete", "newBall"));
        //		StartCoroutine(bonceToCatapultCoroutine());
        //transform.position = vector3;
        Grid.waitForAnim = false;

    }

    public void bounceTo(Vector3 vector3)
    {
        vector3 = new Vector3(vector3.x, vector3.y, gameObject.transform.position.z);
        tempPosition = transform.position;
        targetPrepare = vector3;
        startBounce = true;
        startTime = Time.time;
        if( GamePlay.Instance.GameStatus == GameState.Playing )
            iTween.MoveTo(gameObject, iTween.Hash("position", vector3, "time", 0.3, "easetype", iTween.EaseType.linear));
        else if( GamePlay.Instance.GameStatus == GameState.Win )
            iTween.MoveTo(gameObject, iTween.Hash("position", vector3, "time", 0.00001, "easetype", iTween.EaseType.linear));
        //StartCoroutine(bonceCoroutine());
        //transform.position = vector3;
    }

    public void dropDown()
    {
        Vector3 v;

        //		GameObject[] meshes = GameObject.FindGameObjectsWithTag("Mesh");
        //		foreach(GameObject obj in meshes) {
        int layerMask = 1 << LayerMask.NameToLayer("Mesh");
        Collider2D[] fixedBalls = Physics2D.OverlapCircleAll(transform.position, 0.5f, layerMask);
        foreach (Collider2D obj in fixedBalls)
        {
            float distTemp = Vector3.Distance(new Vector3(transform.position.x - offset, transform.position.y, transform.position.z), obj.transform.position);
            if (distTemp <= 0.9f && obj.transform.position.y + 0.1f < transform.position.y)
            {
                if (obj.GetComponent<Grid>().offset > 0)
                {
                    v = new Vector3(transform.position.x + obj.GetComponent<Grid>().offset, obj.transform.position.y, transform.position.z);
                }
                else
                {
                    v = new Vector3(obj.transform.position.x, obj.transform.position.y, transform.position.z);
                }
                bounceTo(v);
                //	transform.position = v;
                return;
            }
        }

    }
}
