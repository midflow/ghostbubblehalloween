using UnityEngine;
using System.Collections;

public enum BallColor
{
    blue   = 1,
    green,
    red,
    violet,
    yellow,
    random,
    centerball
}

public class ColorBallScript : MonoBehaviour {
	public Sprite[] sprites;
    public BallColor mainColor;
	// Use this for initialization
	void Start () {
        
	}

    public void SetColor(BallColor color)
    {
        mainColor = color;
        var art = VillageArt.Bubble(color);
        if (art != null)
        {
            GetComponent<SpriteRenderer>().sprite = art;
            gameObject.tag = color.ToString();
            return;
        }
        foreach (Sprite item in sprites)
        {
            if( item.name == "ball_" + color )
            {
                GetComponent<SpriteRenderer>().sprite = item;
                SetSettings( color );
                gameObject.tag = "" + color;
            }
         }
	}

    private void SetSettings( BallColor color )
    {
        if( color == BallColor.centerball )
        {
            if( LevelData.mode == ModeGame.Rounded )
            {

            }
        }
    }

    public void SetColor( int color )
    {
        mainColor = (BallColor)color;
        GetComponent<SpriteRenderer>().sprite = sprites[color];
    }

    public void ChangeRandomColor()
    {
        mainscript.Instance.GetColorsInGame();
        if (mainscript.colorsDict.Count > 0)
            SetColor(mainscript.colorsDict[LevelData.ShotColorIndex(mainscript.colorsDict.Count)]);
        GetComponent<Animation>().Stop();
    }

	// Update is called once per frame
	void Update () {
        if (transform.position.y <= -16 && transform.parent == null) {  Destroy(gameObject); }
	}
}
