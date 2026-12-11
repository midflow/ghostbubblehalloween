using InitScriptName;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class LIFESAddCounter : MonoBehaviour
{
    private Text label;

    private void Awake()
    {
        label = GetComponent<Text>();
    }

    private void Update()
    {
        if (InitScript.Instance == null)
            return;

        int seconds = InitScript.Instance.SecondsUntilNextLife();
        string value = seconds == 0 ? "FULL" : $"{seconds / 60:00}:{seconds % 60:00}";
        if (label.text != value)
            label.text = value;
        InitScript.timeForReps = value;
    }
}
