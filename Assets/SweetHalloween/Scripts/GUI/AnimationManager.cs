using UnityEngine;
using System.Collections;
using System;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using InitScriptName;
using System.Collections.Generic;
using Soomla.Store;
using Assets.Plugins.SmartLevelsMap.Scripts;



public class AnimationManager : MonoBehaviour
{
    private const int RescuePrice = 12;
    private const int RescueShots = 12;
    public bool PlayOnEnable = true;
    bool WaitForPickupFriends;
    private Text campaignSummary;
    private bool openingLevelList;

    bool WaitForAksFriends;
    System.Collections.Generic.Dictionary<string, string> parameters;

    void OnEnable()
    {
        if (name == "MenuPreGameOver")
            ShowRescueOffer();

        if( PlayOnEnable )
        {
            if( SoundBase.Instance != null )
                SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.swish[0] );

            //if( !GetComponent<SequencePlayer>().sequenceArray[0].isPlaying )
            //    GetComponent<SequencePlayer>().Play();
            if( name == "Fire" )
            {


            }
        }
        if( name == "MenuPlay" )
        {
            for( int i = 1; i <= 3; i++ )
            {
                transform.Find( "Image" ).Find( "Star" + i ).gameObject.SetActive( false );
            }
            int stars = PlayerPrefs.GetInt( string.Format( "Level.{0:000}.StarsCount", PlayerPrefs.GetInt( "OpenLevel" ) ), 0 );
            if( stars > 0 )
            {
                for( int i = 1; i <= stars; i++ )
                {
                    transform.Find( "Image" ).Find( "Star" + i ).gameObject.SetActive( true );
                }

            }
            else
            {
                for( int i = 1; i <= 3; i++ )
                {
                    transform.Find( "Image" ).Find( "Star" + i ).gameObject.SetActive( false );
                }

            }

        }
    }
    void OnDisable()
    {
        //if( PlayOnEnable )
        //{
        //    if( !GetComponent<SequencePlayer>().sequenceArray[0].isPlaying )
        //        GetComponent<SequencePlayer>().sequenceArray[0].Play
        //}
    }

    public void OnFinished()
    {
        if( name == "MenuComplete" )
        {
            if (mainscript.Instance.currentLevel == LevelData.CampaignLength)
                ShowCampaignSummary();
            StartCoroutine( MenuComplete() );
            StartCoroutine( MenuCompleteScoring() );
        }
        if( name == "MenuPlay" )
        {
            InitScript.Instance.currentTarget = LevelData.ReadMode(PlayerPrefs.GetInt("OpenLevel", 1)) == ModeGame.Rounded ? Target.Cherry : Target.Top;

        }

    }



    private void ShowCampaignSummary()
    {
        if (campaignSummary == null)
        {
            campaignSummary = new GameObject("Campaign summary", typeof(RectTransform)).AddComponent<Text>();
            campaignSummary.transform.SetParent(transform, false);
            campaignSummary.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            campaignSummary.fontSize = 33;
            campaignSummary.alignment = TextAnchor.MiddleCenter;
            campaignSummary.color = new Color(1f, 0.85f, 0.52f);
            campaignSummary.raycastTarget = false;
            var rect = campaignSummary.rectTransform;
            rect.anchorMin = new Vector2(0.12f, 0.68f);
            rect.anchorMax = new Vector2(0.88f, 0.84f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        int completed = 0;
        int stars = 0;
        var progress = new PlayerPrefsMapProgressManager();
        for (int level = 1; level <= LevelData.CampaignLength; level++)
        {
            if (PlayerPrefsMapProgressManager.IsCompleted(level))
                completed++;
            stars += Mathf.Clamp(progress.LoadLevelStarsCount(level), 0, 3);
        }

        campaignSummary.text = $"Campaign complete!\n{completed}/{LevelData.CampaignLength} levels   ·   {stars}/{LevelData.CampaignLength * 3} stars";
    }

    private void ShowRescueOffer()
    {
        var description = transform.Find("Image/TargetDescription").GetComponent<Text>();
        description.fontSize = 72;
        description.text = $"+{RescueShots} shots for {RescuePrice} gems";
        transform.Find("Image/Buy5Balls/Text").GetComponent<Text>().text = RescuePrice.ToString();
    }

    IEnumerator MenuComplete()
    {
        for( int i = 1; i <= mainscript.Instance.stars; i++ )
        {
            //  SoundBase.Instance.audio.PlayOneShot( SoundBase.Instance.scoringStar );
            transform.Find( "Image" ).Find( "Star" + i ).gameObject.SetActive( true );
            yield return new WaitForSeconds( 0.5f );
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.hit );
        }
    }
    IEnumerator MenuCompleteScoring()
    {
        Text scores = transform.Find( "Image" ).Find( "Scores" ).GetComponent<Text>();
        for( int i = 0; i <= mainscript.Score; i += 500 )
        {
            scores.text = "" + i;
            // SoundBase.Instance.audio.PlayOneShot( SoundBase.Instance.scoring );
            yield return new WaitForSeconds( 0.00001f );
        }
        scores.text = "" + mainscript.Score;
    }


    public void PlaySoundButton()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );

    }

    public IEnumerator Close()
    {
        yield return new WaitForSeconds( 0.5f );
    }

    public void CloseMenu()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( gameObject.name == "MenuPreGameOver" )
        {
            ShowGameOver();
        }
        if( gameObject.name == "MenuComplete" )
        {
             Application.LoadLevel( "map" );
        }
        if( gameObject.name == "MenuGameOver" )
        {
            Application.LoadLevel( "map" );
        }

        if( Application.loadedLevelName == "game" )
        {
            if( GamePlay.Instance.GameStatus == GameState.Pause )
            {
                GamePlay.Instance.GameStatus = GameState.WaitAfterClose;

            }
        }
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.swish[1] );

        gameObject.SetActive( false );
    }

    public void Play()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( gameObject.name == "MenuPreGameOver" )
        {
            if (!gameObject.activeInHierarchy || GamePlay.Instance.GameStatus != GameState.GameOver)
                return;
            if (InitScript.Gems >= RescuePrice)
            {
                InitScript.Instance.SpendGems(RescuePrice);
                LevelData.LimitAmount += RescueShots;
                GamePlay.Instance.GameStatus = GameState.WaitAfterClose;
                gameObject.SetActive( false );

            }
            else
            {
                BuyGems();
            }
        }
        else if (gameObject.name == "MenuGameOver" || gameObject.name == "MenuPlay")
        {
            if (!gameObject.activeInHierarchy)
                return;
            if (InitScript.Instance.TrySpendLife())
            {
                gameObject.SetActive(false);
                UnityEngine.SceneManagement.SceneManager.LoadScene("game");
            }
            else if (gameObject.name == "MenuPlay")
                BuyLifeShop();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("map");
        }
        else if( gameObject.name == "PlayMain" )
        {
            Application.LoadLevel( "map" );
        }
    }

    public void PlayTutorial()
    {
//        SoundBase.Instance.audio.PlayOneShot( SoundBase.Instance.click );
        GamePlay.Instance.GameStatus = GameState.Playing;
    //    mainscript.Instance.dropDownTime = Time.time + 0.5f;
//        CloseMenu();
    }

    public void Next()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        CloseMenu();
    }
    public void BuyGems()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        var shop = GameObject.Find("Canvas").transform.Find("GemsShop");
        shop.gameObject.SetActive(true);
#if GHOST_BUBBLE_CAMPAIGN_QA
        foreach (var button in shop.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            if (button.name.StartsWith("Pack", StringComparison.Ordinal))
                button.interactable = false;
        }
#endif
    }

    public void Buy( GameObject pack )
    {
#if !GHOST_BUBBLE_CAMPAIGN_QA
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!SoomlaStore.Initialized)
        {
            Debug.LogWarning("Purchases are unavailable because Soomla did not initialize.");
            return;
        }
#endif
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.coins );
        if( pack.name == "Pack1" )
        {
            InitScript.waitedPurchaseGems = int.Parse( pack.transform.Find( "Count" ).GetComponent<Text>().text.Replace( "x ", "" ) );
#if UNITY_WEBPLAYER
                InitScript.Instance.PurchaseSucceded();
                CloseMenu();
                return;
#endif
            //	INAPP.Instance.purchaseProduct("pack1");
            //	INAPP.Instance.purchaseProduct("android.test.refunded");
      //      print( StoreInventory.GetItemBalance( SoomlaIntegration.PACK1.ItemId ) );
            StoreInventory.BuyItem( SoomlaIntegration.PACK1.ItemId );
        }

        if( pack.name == "Pack2" )
        {
            InitScript.waitedPurchaseGems = int.Parse( pack.transform.Find( "Count" ).GetComponent<Text>().text.Replace( "x ", "" ) );
#if UNITY_WEBPLAYER
            InitScript.Instance.PurchaseSucceded();
            CloseMenu();
            return;
#endif
            //INAPP.Instance.purchaseProduct( "pack2" );
            //	INAPP.Instance.purchaseProduct("android.test.refunded");
            StoreInventory.BuyItem( StoreInfo.CurrencyPacks[1].ItemId );
        }
        if( pack.name == "Pack3" )
        {
            InitScript.waitedPurchaseGems = int.Parse( pack.transform.Find( "Count" ).GetComponent<Text>().text.Replace( "x ", "" ) );
#if UNITY_WEBPLAYER
            InitScript.Instance.PurchaseSucceded();
            CloseMenu();
            return;
#endif
            //INAPP.Instance.purchaseProduct( "pack3" );
            //	INAPP.Instance.purchaseProduct("android.test.refunded");
            StoreInventory.BuyItem( StoreInfo.CurrencyPacks[2].ItemId );
        }
        if( pack.name == "Pack4" )
        {
            InitScript.waitedPurchaseGems = int.Parse( pack.transform.Find( "Count" ).GetComponent<Text>().text.Replace( "x ", "" ) );
#if UNITY_WEBPLAYER
            InitScript.Instance.PurchaseSucceded();
            CloseMenu();
            return;
#endif
            //INAPP.Instance.purchaseProduct( "pack4" );
            //	INAPP.Instance.purchaseProduct("android.test.refunded");
            StoreInventory.BuyItem( StoreInfo.CurrencyPacks[3].ItemId );
        }
        CloseMenu();
#endif

    }
    public void BuyLifeShop()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( InitScript.Lifes < InitScript.CapOfLife )
            GameObject.Find( "Canvas" ).transform.Find( "LiveShop" ).gameObject.SetActive( true );

    }
    public void BuyLife( GameObject button )
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( InitScript.Gems >= int.Parse( button.transform.Find( "Price" ).GetComponent<Text>().text ) )
        {
            InitScript.Instance.SpendGems( int.Parse( button.transform.Find( "Price" ).GetComponent<Text>().text ) );
            InitScript.Instance.RestoreLifes();
            CloseMenu();
        }
        else
        {
            GameObject.Find( "Canvas" ).transform.Find( "GemsShop" ).gameObject.SetActive( true );
        }

    }



    void ShowGameOver()
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.gameOver );

        GameObject.Find( "Canvas" ).transform.Find( "MenuGameOver" ).gameObject.SetActive( true );
        gameObject.SetActive( false );

    }

    #region Settings
    public void ShowSettings(GameObject menuSettings)
    {
        if (menuSettings == null)
            menuSettings = FindCanvasPanel("MenuSettings");
        if (menuSettings == null)
            return;

        if (SoundBase.Instance != null)
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot(SoundBase.Instance.click);
        DrawLine.CancelAim();
        menuSettings.SetActive(!menuSettings.activeSelf);
    }

    public void SoundOff(GameObject off)
    {
        InitScript.sound = ToggleAudio("Sound", off, SoundBase.Instance != null
            ? SoundBase.Instance.GetComponent<AudioSource>() : null);
        if (mainscript.Instance != null)
            mainscript.Instance.noSound = !InitScript.sound;
    }

    public void MusicOff(GameObject off)
    {
        AudioSource musicSource = null;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (source.name == "Music" && source.gameObject.scene == gameObject.scene)
            {
                musicSource = source;
                break;
            }
        }
        if (musicSource == null)
            musicSource = GameObject.Find("Music")?.GetComponent<AudioSource>();
        InitScript.music = ToggleAudio("Music", off, musicSource);
    }

    private bool ToggleAudio(string preference, GameObject off, AudioSource source)
    {
        bool enabled = PlayerPrefs.GetInt(preference, 1) == 0;
        if (source != null)
            source.volume = enabled ? 1f : 0f;
        if (off == null)
            off = transform.Find(preference + "Off/Off")?.gameObject;
        if (off != null)
            off.SetActive(!enabled);
        PlayerPrefs.SetInt(preference, enabled ? 1 : 0);
        PlayerPrefs.Save();
        return enabled;
    }

    private static GameObject FindCanvasPanel(string panel)
    {
        return GameObject.Find("Canvas")?.transform.Find(panel)?.gameObject;
    }

    public void Info()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "game")
        {
            if (GamePlay.Instance != null && GamePlay.Instance.GameStatus == GameState.Playing)
            {
                DrawLine.CancelAim();
                GamePlay.Instance.GameStatus = GameState.PreTutorial;
            }
            return;
        }

        var tutorial = FindCanvasPanel("Tutorial");
        if (tutorial != null)
        {
            tutorial.SetActive(true);
            return;
        }

        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
            return;
        var panel = canvas.transform.Find("How to play");
        if (panel != null)
        {
            panel.gameObject.SetActive(true);
            return;
        }

        var overlay = new GameObject("How to play", typeof(RectTransform), typeof(Image), typeof(UnityEngine.UI.Button));
        overlay.transform.SetParent(canvas.transform, false);
        var rect = (RectTransform)overlay.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0.12f, 0.04f, 0.18f, 0.96f);
        overlay.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => overlay.SetActive(false));

        var label = new GameObject("Instructions", typeof(RectTransform)).AddComponent<Text>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = new Vector2(0.12f, 0.23f);
        label.rectTransform.anchorMax = new Vector2(0.88f, 0.77f);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 34;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 20;
        label.resizeTextMaxSize = 34;
        label.color = new Color(1f, 0.93f, 0.75f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = "HOW TO PLAY\n\nAim and release to match three bubbles. Tap SWAP to use the spare bubble. On the map, pinch to zoom.\n\nTap to close";
    }

    public void OpenLevelList()
    {
        if (openingLevelList)
            return;

        DrawLine.CancelAim();
        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == "map")
        {
            gameObject.SetActive(false);
            return;
        }

        openingLevelList = true;
        if (currentScene == "game" && InitScript.Instance != null
            && (GamePlay.Instance == null || GamePlay.Instance.GameStatus != GameState.Win))
            InitScript.Instance.AddLife(1);
        gameObject.SetActive(false);
        SceneManager.LoadSceneAsync("map", LoadSceneMode.Single);
    }



    #endregion

    #region BOOSTS

    public void FiveBallsBoost()
    {
        if( GamePlay.Instance.GameStatus != GameState.Playing ) return;
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( InitScript.Instance.FiveBallsBoost > 0 )
        {
            if( GamePlay.Instance.GameStatus == GameState.Playing )
                InitScript.Instance.SpendBoost( BoostType.FiveBallsBoost );
        }
        else
        {
            OpenBoostShop( BoostType.FiveBallsBoost );
        }
    }
    public void ColorBallBoost()
    {
        if( GamePlay.Instance.GameStatus != GameState.Playing ) return;
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( InitScript.Instance.ColorBallBoost > 0 )
        {
            if( GamePlay.Instance.GameStatus == GameState.Playing )
                InitScript.Instance.SpendBoost( BoostType.ColorBallBoost );
        }
        else
        {
            OpenBoostShop( BoostType.ColorBallBoost );
        }

    }
    public void FireBallBoost()
    {
        if( GamePlay.Instance.GameStatus != GameState.Playing ) return;
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if( InitScript.Instance.FireBallBoost > 0 )
        {
            if( GamePlay.Instance.GameStatus == GameState.Playing )
                InitScript.Instance.SpendBoost( BoostType.FireBallBoost );
        }
        else
        {
            OpenBoostShop( BoostType.FireBallBoost );
        }

    }

    public void OpenBoostShop( BoostType boosType )
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        GameObject.Find( "Canvas" ).transform.Find( "BoostShop" ).gameObject.GetComponent<BoostShop>().SetBoost( boosType );
    }

    public void BuyBoost( BoostType boostType, int price )
    {
        SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.click );
        if (!gameObject.activeInHierarchy)
            return;
        if (InitScript.Gems < price)
            BuyGems();
        else if (InitScript.Instance.TryBuyAndUseBoost(boostType, price))
            CloseMenu();
    }

    #endregion


}
