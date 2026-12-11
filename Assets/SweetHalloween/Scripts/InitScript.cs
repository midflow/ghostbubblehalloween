using UnityEngine;

using System.Collections.Generic;
using System.Collections;
using System;
using UnityEngine.UI;
using Assets.Plugins.SmartLevelsMap.Scripts;
using Soomla.Store;
using UnityEngine.EventSystems;
public enum BoostType
{
    FiveBallsBoost = 0,
    ColorBallBoost,
    FireBallBoost
}
public enum Target
{
    Top = 0,
    Cherry
}

namespace InitScriptName
{


    public class InitScript : MonoBehaviour
    {
        public static InitScript Instance;
        private int _levelNumber = 1;
        private int _starsCount = 1;
        private bool _isShow;
        public static int openLevel;

        public static bool boostJelly;
        public static bool boostMix;
        public static bool boostChoco;

        public static bool sound = false;
        public static bool music = false;

        public static int waitedPurchaseGems;

        public static List<string> selectedFriends;
        public static bool Lauched;
        public static int scoresForLeadboardSharing;
        public static int lastPlace;
        public static int savelastPlace;
        public static bool beaten;
        public static List<string> Beatedfriends;
        int messCount;
        public static bool loggedIn;
        //	public GameObject LoginButton;
        //	public GameObject InviteButton;
        public GameObject EMAIL;
        public GameObject MessagesBox;


        public static bool FirstTime;
        public static int Lifes;
        public static int CapOfLife = 5;
        public static int Gems;

        public static DateTime today;
        public static DateTime DateOfRestLife;
        public static string timeForReps;

        public static bool openNext;
        public static bool openAgain;

        public int FiveBallsBoost;
        public int ColorBallBoost;
        public int FireBallBoost;
        public bool BoostActivated;

        Hashtable mapFriends = new Hashtable();

        public Target[] targets;
        public Target currentTarget;

        public void Awake()
        {
            Instance = this;
            if( Application.loadedLevelName == "map" )
            {
                if( GameObject.Find( "Canvas" ).transform.Find( "MenuPlay" ).gameObject.activeSelf ) GameObject.Find( "Canvas" ).transform.Find( "MenuPlay" ).gameObject.SetActive( false );

            }
            Gems = PlayerPrefs.GetInt( "Gems" );
            Lifes =  PlayerPrefs.GetInt( "Lifes" );

            if( PlayerPrefs.GetInt( "Lauched" ) == 0 )
            {    //First lauching
                FirstTime = true;
                Lifes = CapOfLife;
                Gems = 5;
                PlayerPrefs.SetInt( "Gems", Gems );
                PlayerPrefs.SetInt( "Lifes", Lifes );
                PlayerPrefs.SetInt( "Lauched", 1 );
                PlayerPrefs.SetInt( "Music", 1 );
                PlayerPrefs.SetInt( "Sound", 1 );
                PlayerPrefs.Save();
            }

            GameObject.Find( "Music" ).GetComponent<AudioSource>().volume = PlayerPrefs.GetInt( "Music" );
            SoundBase.Instance.GetComponent<AudioSource>().volume = PlayerPrefs.GetInt( "Sound" );

            InitializeLives();
            ReloadBoosts();

            boostPurchased = false;

#if !GHOST_BUBBLE_CAMPAIGN_QA
            if (Application.isEditor && Application.isBatchMode)
                return;

            if (GameObject.Find("CoreEvents") == null)
            {
                GameObject core = Instantiate(Resources.Load("Soomla/CoreEvents")) as GameObject;
                core.name = "CoreEvents";
                Instantiate(Resources.Load("Soomla/StoreEvents"));
            }
            //StoreEvents.OnSoomlaStoreInitialized += onSoomlaStoreInitialized;
            //StoreEvents.OnCurrencyBalanceChanged += onCurrencyBalanceChanged;
            StoreEvents.OnSoomlaStoreInitialized += onSoomlaStoreInitialized;
            StoreEvents.OnMarketPurchase += onMarketPurchase;
            if (!SoomlaStore.Initialized)
            {
                try
                {
                    SoomlaStore.Initialize(new SoomlaIntegration());
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Soomla initialization failed: " + exception.Message);
                }
            }
#endif

        }

        void onSoomlaStoreInitialized()
        {
            //soomla

        }

        void Start()
        {
            if( Application.platform == RuntimePlatform.WindowsEditor )
            {
                Application.targetFrameRate = 60;
                //	PlayerPrefs.DeleteAll();

                //			RestScores();
            }

        }


        public static bool boostPurchased;


        void Update()
        {

        }

        //soomla
        public void onMarketPurchase(PurchasableVirtualItem pvi, string payload, Dictionary<string, string> extra) 
        {		
            PurchaseSucceded();
        }

        public void AddGems( int count )
        {
            Gems += count;
            PlayerPrefs.SetInt( "Gems", Gems );
            PlayerPrefs.Save();
        }

        public void SpendGems( int count )
        {
            SoundBase.Instance.GetComponent<AudioSource>().PlayOneShot( SoundBase.Instance.coins );
            Gems -= count;
            PlayerPrefs.SetInt( "Gems", Gems );
            PlayerPrefs.Save();
        }

        private const int LifeInterval = 900;
        private const string LifeDeadlineKey = "NextLifeUtc";
        private long lifeDeadline;

        private void InitializeLives()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Lifes = Mathf.Clamp(Lifes, 0, CapOfLife);
            if (Lifes < CapOfLife && (!long.TryParse(PlayerPrefs.GetString(LifeDeadlineKey), out lifeDeadline) || lifeDeadline <= 0))
            {
                long start = now;
                string saved = PlayerPrefs.GetString("DateOfExit");
                if ((DateTime.TryParse(saved, out var date)
                    || DateTime.TryParse(saved, System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeLocal, out date)) && date.Year >= 2000)
                    start = Math.Min(now, new DateTimeOffset(date).ToUnixTimeSeconds());
                int remaining = Mathf.CeilToInt(PlayerPrefs.GetFloat("RestLifeTimer", LifeInterval));
                lifeDeadline = start + (remaining > 0 && remaining <= LifeInterval ? remaining : LifeInterval);
            }
            RefreshLives(now);
            SaveLives();
        }

        private void RefreshLives(long now)
        {
            if (Lifes >= CapOfLife || lifeDeadline <= 0 || now < lifeDeadline)
                return;
            int count = (int)Math.Min(CapOfLife - Lifes, 1 + (now - lifeDeadline) / LifeInterval);
            Lifes += count;
            lifeDeadline += count * LifeInterval;
            SaveLives();
        }

        private void SaveLives()
        {
            if (Lifes >= CapOfLife)
                lifeDeadline = 0;
            PlayerPrefs.SetInt("Lifes", Lifes);
            PlayerPrefs.SetString(LifeDeadlineKey, lifeDeadline.ToString());
            PlayerPrefs.Save();
        }

        public int SecondsUntilNextLife()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            RefreshLives(now);
            return Lifes == CapOfLife ? 0 : (int)Math.Max(1, Math.Min(LifeInterval, lifeDeadline - now));
        }

        public void RestoreLifes()
        {
            Lifes = CapOfLife;
            SaveLives();
        }

        public void AddLife(int count)
        {
            RefreshLives(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Lifes = Mathf.Clamp(Lifes + count, 0, CapOfLife);
            SaveLives();
        }

        public int GetLife()
        {
            RefreshLives(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return Lifes;
        }

        public bool TrySpendLife()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            RefreshLives(now);
            if (Lifes <= 0)
                return false;
            if (Lifes == CapOfLife || lifeDeadline <= 0)
                lifeDeadline = now + LifeInterval;
            Lifes--;
            SaveLives();
            return true;
        }

        public void PurchaseSucceded()
        {
            AddGems( waitedPurchaseGems );
            waitedPurchaseGems = 0;
        }
        public bool TryBuyAndUseBoost(BoostType boostType, int price)
        {
            if (price <= 0 || Gems < price || !ApplyBoost(boostType))
                return false;

            SpendGems(price);
            return true;
        }

        private bool ApplyBoost(BoostType boostType)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (LevelData.TestWithoutBoosts)
                return false;
#endif
            if (boostType == BoostType.FiveBallsBoost)
            {
                LevelData.LimitAmount += 5;
                return true;
            }

            var shot = mainscript.Instance.boxCatapult.GetComponent<Grid>().Busy;
            if (BoostActivated || shot == null || mainscript.Instance.newBall2 != null)
                return false;

            shot.GetComponent<ball>().SetBoost(boostType);
            BoostActivated = true;
            return true;
        }

        public void SpendBoost( BoostType boostType )
        {
            string key = boostType.ToString();
            int count = PlayerPrefs.GetInt(key);
            if (count <= 0 || !ApplyBoost(boostType))
                return;
            PlayerPrefs.SetInt(key, count - 1);
            PlayerPrefs.Save();
            ReloadBoosts();
        }

        public void ReloadBoosts()
        {
            FiveBallsBoost = ReadBoostCount(BoostType.FiveBallsBoost);
            ColorBallBoost = ReadBoostCount(BoostType.ColorBallBoost);
            FireBallBoost = ReadBoostCount(BoostType.FireBallBoost);

        }


        private static int ReadBoostCount(BoostType boostType)
        {
            string key = boostType.ToString();
            int count = PlayerPrefs.GetInt(key);
            if (count >= 0)
                return count;
            PlayerPrefs.SetInt(key, 0);
            PlayerPrefs.Save();
            return 0;
        }

        #region selectlevel
        public int LoadLevelStarsCount( int level )
        {
            return level > 10 ? 0 : ( level % 3 + 1 );
        }

        public void SaveLevelStarsCount( int level, int starsCount )
        {
            Debug.Log( string.Format( "Stars count {0} of level {1} saved.", starsCount, level ) );
        }

        public void ClearLevelProgress( int level )
        {

        }



        void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveLives();
            else
                GetLife();
        }

        public void OnLevelClicked( object sender, LevelReachedEventArgs args )
        {
            if (EventSystem.current.IsPointerOverGameObject(-1)) return;
            if( !GameObject.Find( "Canvas" ).transform.Find( "MenuPlay" ).gameObject.activeSelf )
            {
                PlayerPrefs.SetInt( "OpenLevel", args.Number );
                PlayerPrefs.Save();
                openLevel = args.Number;
                currentTarget = LevelData.ReadMode(args.Number) == ModeGame.Rounded ? Target.Cherry : Target.Top;
                GameObject.Find( "Canvas" ).transform.Find( "MenuPlay" ).gameObject.SetActive( true );
            }
        }

        void OnEnable()
        {
            LevelsMap.LevelSelected += OnLevelClicked;
        }

        void OnDisable()
        {
            LevelsMap.LevelSelected -= OnLevelClicked;
            StoreEvents.OnSoomlaStoreInitialized -= onSoomlaStoreInitialized;
            StoreEvents.OnMarketPurchase -= onMarketPurchase;
        }

        #endregion


    }

}
