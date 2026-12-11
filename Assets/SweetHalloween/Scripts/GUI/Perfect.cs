using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Perfect : MonoBehaviour {
    public Sprite[] images;
	// Use this for initialization
	void OnEnable () {
        if (images == null || images.Length == 0)
            return;
        var image = GetComponent<Image>();
        image.sprite = images[Random.Range(0, images.Length)];
        image.preserveAspect = true;
        StartCoroutine(PerfectAction());
	}

    IEnumerator PerfectAction()
    {
        yield return new WaitForSeconds( 2 );
        gameObject.SetActive( false );
    }
	// Update is called once per frame
	void Update () {
	
	}
}
