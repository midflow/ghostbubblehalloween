using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class PreTutorial : MonoBehaviour {
    public Sprite[] pictures;
    Image image;
    private Text tip;

    private static string TipFor(int level)
    {
        switch (level)
        {
            case 1: return "Aim and release. Connect three bubbles of the same color.";
            case 2: return "Hit the side of the cluster to spin it and free the ghost.";
            case 3: return "Bounce a shot off the wall to reach behind the front row.";
            case 4: return "Pop the only connection to make the whole cluster fall.";
            case 5: return "Tap the spare bubble to swap it with your current shot.";
            case 56: return "Pop a group next to a wax seal twice to reveal its bubble.";
            case 70: return "Cut the last connection holding a stone bubble to make it fall.";
            default: return string.Empty;
        }
    }
	// Use this for initialization
	void OnEnable () {
        image = transform.GetChild(0).GetComponent<Image>();
        int mode = (int)LevelData.mode;
        if (mode < pictures.Length && pictures[mode] != null)
        {
            image.sprite = pictures[mode];
            image.preserveAspect = true;
        }
        string message = mainscript.Instance != null ? TipFor(mainscript.Instance.currentLevel) : string.Empty;
        if (message.Length > 0)
        {
            if (tip == null)
            {
                tip = new GameObject("Level hint", typeof(RectTransform)).AddComponent<Text>();
                tip.transform.SetParent(transform, false);
                tip.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tip.fontSize = 30;
                tip.alignment = TextAnchor.MiddleCenter;
                tip.color = new Color(1f, 0.94f, 0.80f);
                tip.raycastTarget = false;
                var outline = tip.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.14f, 0.06f, 0.20f, 1f);
                var rect = tip.rectTransform;
                rect.anchorMin = new Vector2(0.12f, 0.21f);
                rect.anchorMax = new Vector2(0.88f, 0.35f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            tip.text = message;
        }
        else if (tip != null)
            tip.text = string.Empty;
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.swish[0] );

	}
	
	// Update is called once per frame
	public void  Stop() {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.swish[1] );

        GamePlay.Instance.GameStatus = GameState.Playing;
        gameObject.SetActive( false );
	}
}
