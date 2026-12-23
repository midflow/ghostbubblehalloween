using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Pot : MonoBehaviour {
    public int score;
    public GameObject splashPrefab;
    public Text label;
    public TMPro.TextMeshProUGUI Caption { get; set; }
    public TMPro.TextMeshProUGUI Bonus { get; set; }
    public CupDepth Depth {get;set;}
    internal int Generation {get;private set;}
    internal void CancelFeedback()
    {
        Generation++;
        sum=0;
        until=0;
        if(Bonus) Bonus.text="";
        if(Depth) Depth.ResetDrops();
    }
    float until;
    int sum;
    internal void Catch(int points)
    {
#if GB_QA05
        if(CupProbe.Seeded) Debug.Log($"GB06_CATCH {System.Array.IndexOf(mainscript.Instance.scorePots,this)} {points}");
#endif
        if (!Bonus) return;
        bool burst=Time.time<until;
        sum=burst ? sum+points : points;
        until=Time.time+.82f;
        Bonus.text="+"+sum;
        if(Depth) Depth.Pulse();
        if (!burst) PlaySplash(Depth ? Depth.MouthWorld : transform.position);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"GB_CATCH cup={score} points={points} burst={sum}");
#endif
    }
    int previous = int.MinValue;
	// Use this for initialization
	void Start () {
	
	}

    void OnCollisionEnter2D(Collision2D col)
    {
        if (col.gameObject.TryGetComponent<ball>(out var bubble) && bubble.SplashDestroy())
        {
            col.gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            col.gameObject.GetComponent<Collider2D>().enabled = false;
            PlaySplash(col.contacts[0].point);
        }
    }

    void PlaySplash(Vector2 pos)
    {
        StartCoroutine( SoundsCounter() );
        if( InitScriptName.InitScript.sound && mainscript.Instance.potSounds < 4 )
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.pops );

        GameObject splash = (GameObject)Instantiate( splashPrefab, (Depth ? pos : transform.position) + Vector3.up * 0.9f + Vector3.left * 0.35f, Quaternion.identity );
        Destroy( splash, 2f );

        // Lane credit was settled before the falling animation.
    }

    IEnumerator SoundsCounter()
    {
        mainscript.Instance.potSounds++;
        yield return new WaitForSeconds( 0.2f );
        mainscript.Instance.potSounds--;
    }

	
	// Update is called once per frame
	void Update () {
        if (Bonus && sum>0)
        {
            float left=Mathf.Clamp01((until-Time.time)/.82f);
            bool reduced=PlayerPrefs.GetInt("ReducedMotion",0)!=0;
            Bonus.alpha=Mathf.Min(1,left*4);
            Bonus.rectTransform.anchoredPosition=Vector2.up*(reduced ? 90 : 78+24*(1-left));
            Bonus.rectTransform.localScale=Vector3.one*(reduced ? 1 : 1+.28f*Mathf.Sin(Mathf.PI*left));
            if (left<=0) { Bonus.text=""; sum=0; }
        }
        int value = score * mainscript.doubleScore;
        if (value == previous) return;
        previous = value;
        if (Caption) Caption.text = value.ToString();
        else label.text = value.ToString();
	}
}
