// Isolated QA host only. No menu navigation, rewards or persistent settings.
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public sealed class MemoryControl : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Open()
    {
        var host = new GameObject("MemoryControl");
        DontDestroyOnLoad(host);
        host.AddComponent<MemoryControl>();
    }

    static void Sample(string stage)
    {
        var g = mainscript.Instance;
        string state = stage == "menu" ? "" :
            $" level={g.currentLevel} seq={g.Session.Sequence} phase={g.Session.Phase} hash={g.creatorBall.Board.Model.Fingerprint():X8}";
        Debug.Log($"GB_MEM stage={stage} dev={Debug.isDebugBuild} render={Screen.width}x{Screen.height} api={SystemInfo.graphicsDeviceType} texture={Texture.currentTextureMemory}{state}");
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(7);
        Sample("menu");
        yield return new WaitForSecondsRealtime(5);
        ChallengeRun.Begin(ChallengeMode.Rescue,1);
        SceneManager.LoadScene("game");
        yield return new WaitForSecondsRealtime(9);
        Sample("board");
        yield return new WaitForSecondsRealtime(5);
        var g = mainscript.Instance;
        foreach (float x in new[] {-.1273195f, .68f, -.67f})
        {
            var loaded = g.boxCatapult.GetComponent<Grid>().Busy;
            if (!loaded || !g.Session.Aim() || !loaded.GetComponent<ball>().TryLaunch(new Vector2(x,4.01056242f)))
            {
                Debug.LogError("GB_MEM rejected");
                yield break;
            }
            yield return new WaitForSecondsRealtime(5);
            Sample("shot");
        }
        for (int i=0;i<6;i++)
        {
            yield return new WaitForSecondsRealtime(5);
            Sample("settled");
        }
    }
}
