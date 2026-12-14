using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Pot : MonoBehaviour {
    public int score;
    public GameObject splashPrefab;
    public Text label;
    public TMPro.TextMeshProUGUI Caption { get; set; }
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
        if( mainscript.Instance.potSounds < 4 )
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.pops );

        GameObject splash = (GameObject)Instantiate( splashPrefab, transform.position + Vector3.up * 0.9f + Vector3.left * 0.35f, Quaternion.identity );
        Destroy( splash, 2f );

        mainscript.Instance.PopupScore( score * mainscript.doubleScore, transform.position + Vector3.up );
    }

    IEnumerator SoundsCounter()
    {
        mainscript.Instance.potSounds++;
        yield return new WaitForSeconds( 0.2f );
        mainscript.Instance.potSounds--;
    }

	
	// Update is called once per frame
	void Update () {
        int value = score * mainscript.doubleScore;
        if (value == previous) return;
        previous = value;
        if (Caption) Caption.text = value.ToString();
        else label.text = value.ToString();
	}
}
