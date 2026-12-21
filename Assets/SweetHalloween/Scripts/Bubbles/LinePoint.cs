using UnityEngine;
using System.Collections;

public class LinePoint : MonoBehaviour {
    float speed = 5;
    public Vector2 startPoint;
    public Vector2 nextPoint;
	// Use this for initialization
	void Start () {
        transform.position = DrawLine.waypoints[0];
	}
	
	// Update is called once per frame
	void Update () {
        if (startPoint == nextPoint) GetComponent<SpriteRenderer>().enabled = false;

        transform.position = Vector3.MoveTowards(transform.position, nextPoint, speed * Time.deltaTime);
        if ((Vector2)transform.position == nextPoint)
        {
                transform.position = startPoint;
            
        }
	}
}
