using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.IO;
using System.Reflection;
using System.Xml;

public enum ModeGame
{
    Vertical=0,
    Rounded,
    Animals,
}
public class LevelData
{
    public static LevelData Instance;

    public static int[] map = new int[11 * 70];

    //List of mission in this map
    public static List<Mission> requestMissions = new List<Mission>();
    public static ModeGame mode = ModeGame.Vertical;
    private static float limitAmount = 40;

    public static float LimitAmount
    {
        get { return LevelData.limitAmount; }
        set 
        { 
            LevelData.limitAmount = value;
            if( value < 0 ) LevelData.limitAmount = 0;
        }
    }
    private static bool startReadData;
    public static Dictionary<int, BallColor> colorsDict = new Dictionary<int, BallColor>();
    static int key;
    public static int colors;
    public static int star1;
    public static int star2;
    public static int star3;
    static int campaignLength;
    public static int CampaignLength => campaignLength != 0 ? campaignLength :
        (campaignLength = Resources.Load<TextAsset>("Levels/150") ? 150 : 99);
    public const int StoneTile = 20;
    public static IReadOnlyList<BallColor> OpeningShots { get; private set; } = Array.Empty<BallColor>();
    private static System.Random boardRandom;
    private static System.Random shotRandom;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static int? TestSeed { get; private set; }
    public static bool TestWithoutBoosts { get; private set; }
#endif

    public static int AttemptSeed { get; private set; }

    public static int ShotDraws { get; private set; }

    public static void BeginAttempt() => BeginAttempt(null, 0);

    public static void BeginAttempt(int? restoredSeed, int cursor, bool checkpoint=false)
    {
        AttemptSeed = restoredSeed ?? Environment.TickCount;
#if GB_QA05
        if(CupProbe.Seeded && !checkpoint && (!ChallengeRun.Active || ChallengeRun.SeasonStage>0))
            AttemptSeed=CupProbe.Seed;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var arguments = Environment.GetCommandLineArgs();
        TestSeed = null;
        TestWithoutBoosts = Array.IndexOf(arguments, "-campaignNoBoosts") >= 0;
        int option = Array.IndexOf(arguments, "-campaignSeed");
        if (option >= 0 && option + 1 < arguments.Length && int.TryParse(arguments[option + 1], out int seed))
        {
            if (!checkpoint) AttemptSeed = seed;
            TestSeed = seed;
        }
#endif
#if GB_RELEASE_PROBE
        if (!checkpoint && Array.IndexOf(Environment.GetCommandLineArgs(), "-qaMemory") >= 0)
            AttemptSeed = 1729;
#endif
        boardRandom = new System.Random(AttemptSeed);
        shotRandom = new System.Random(AttemptSeed ^ 0x5EED);
        ShotDraws = 0;
        // Each bounded Next(count) consumes one sample, regardless of palette size.
        while (ShotDraws < cursor) ShotColorIndex(1);
    }

    public static int BoardColorIndex(int count) => boardRandom?.Next(count) ?? UnityEngine.Random.Range(0, count);

    public static int ShotColorIndex(int count)
    {
        ShotDraws++;
        return shotRandom?.Next(count) ?? UnityEngine.Random.Range(0, count);
    }

    public static bool IsWaxTile(int tile) => tile >= 11 && tile <= 15;

    public static ModeGame ReadMode(int level)
    {
        var asset = Resources.Load<TextAsset>($"Levels/{level}");
        if (asset == null)
            throw new InvalidOperationException($"Missing level {level}");

        var document = new XmlDocument();
        document.LoadXml(asset.text);
        var property = document.SelectSingleNode("/map/properties/property[@name='GM']/@value");
        return (ModeGame)int.Parse(property.Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void LoadChallenge(string cells)
    {
        mode = ModeGame.Vertical;
        // Legacy score bar requires positive thresholds. Mode medals use ChallengeRun.Resolve.
        star1 = 500;
        star2 = 7000;
        star3 = 15000;
        OpeningShots = ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.Wave==1
            ? new BallColor[] { BallColor.blue, BallColor.red } : Array.Empty<BallColor>();
        colorsDict.Clear();
        Array.Clear(map,0,map.Length);
        if (cells.Length>map.Length || cells.Length%11!=0) throw new FormatException("Invalid board height");
        for (int i=0;i<cells.Length;i++)
        {
            if (cells[i]=='.') continue;
            int color = cells[i]-'0';
            if (color<1 || color>5) throw new FormatException("Invalid challenge tile");
            map[i]=color;
            if (!colorsDict.ContainsValue((BallColor)color)) colorsDict.Add(colorsDict.Count,(BallColor)color);
        }
        colors = colorsDict.Count;
    }

    public static int Rating(int score) =>
        score >= star3 ? 3 : score >= star2 ? 2 : score >= star1 ? 1 : 0;

    // Version zero belongs to attempts saved before calibration.
    public const int CurrentStarVersion = 1;
    public static int StarVersion { get; private set; }
    static int[,] campaignStars;
    static int[,] ReadStars()
    {
        var rows = Resources.Load<TextAsset>("CampaignStars").text.Split(
            new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        if (rows.Length != 99) throw new FormatException("Expected 99 campaign ratings");
        var values = new int[100,3];
        for (int id = 1; id <= 99; id++)
        {
            var fields = rows[id-1].Split(' ');
            if (fields.Length != 4 || int.Parse(fields[0]) != id)
                throw new FormatException($"Campaign rating id {id}");
            int previous = 0;
            for (int n = 0; n < 3; n++)
            {
                int value = int.Parse(fields[n+1]);
                if (value <= previous || value > int.MaxValue / 100)
                    throw new FormatException($"Invalid campaign rating {id}");
                values[id,n] = previous = value;
            }
        }
        return values;
    }

    public const int CurrentLayoutVersion = 1;
    public static int LayoutVersion { get; private set; }

    public static void LoadDataFromXML(int currentLevel, int starVersion = CurrentStarVersion, int layoutVersion = 0)
    {
        requestMissions.Clear();
        LayoutVersion = ChallengeRun.Active ? 0 : layoutVersion;
        if (ChallengeRun.Active)
        {
            LoadChallenge(ChallengeRun.Cells);
            return;
        }
       // TextAsset textAsset = (TextAsset)Resources.Load(  "4.txt", typeof( TextAsset ) ) ;
        TextAsset textReader = Resources.Load( "Levels/" + currentLevel ) as TextAsset;
      //  TextReader textReader = new StreamReader(Application.dataPath + "/Resources/Levels/" + currentLevel + ".tmx");
        //TextReader textReader = new StreamReader( textAsset );
        //TextReader textReader = new TextReader( textAsset );
        ProcessGameDataFromXML( textReader );
        StarVersion = starVersion;
        if (currentLevel >= 1 && currentLevel <= 99 && starVersion == CurrentStarVersion)
        {
            campaignStars ??= ReadStars();
            if (campaignStars[currentLevel,0] != star1)
                throw new FormatException($"Changed first star {currentLevel}");
            star2 = campaignStars[currentLevel,1];
            star3 = campaignStars[currentLevel,2];
        }
        // Preserve the original XML and its palette. Only empty cells may be bridged.
        foreach (string line in Resources.Load<TextAsset>("LegacyLinks").text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Trim().Split(' ');
            if (int.Parse(fields[0]) != currentLevel) continue;
            for (int n = 2; n < fields.Length; n++)
            {
                int cell = int.Parse(fields[n]);
                if (cell < 11 || cell >= map.Length || map[cell] != 0)
                    throw new FormatException($"Invalid legacy link {currentLevel}/{cell}");
                map[cell] = (int)BallColor.random;
            }
        }
        if (layoutVersion == CurrentLayoutVersion && VillagePuzzles.Includes(currentLevel))
        {
            if (mode != ModeGame.Vertical) throw new FormatException("Village puzzles require a ceiling");
            colors = VillagePuzzles.Apply(Resources.Load<TextAsset>("VillagePuzzles").text, currentLevel,
                map, out star2, out star3);
            colorsDict.Clear();
            foreach (int value in map)
                if (value != 0 && !colorsDict.ContainsValue((BallColor)value))
                    colorsDict.Add(colorsDict.Count, (BallColor)value);
        }

    }

    public static void LoadDataFromLocal(int currentLevel)
    {
        requestMissions.Clear();
        //Read data from text file
        TextAsset mapText = Resources.Load("Levels/" + currentLevel) as TextAsset;
        ProcessGameDataFromString(mapText.text);
    }
    public static void LoadDataFromURL(int currentLevel)
    {
        //Read data from your server, if you want
    }
    static void ProcessGameDataFromString(string mapText)
    {
        //Structure of text file like this:
        //1st: Line start with "GM". This is game mode line (0-Move Limit, 1-Time Limit)
        //2nd: Line start with "LMT" is limit amount of play time (time of move or seconds depend on game mode)
        //Ex: LMT 20  mean player can move 20 times or 20 seconds, depend on game mode
        //3rd: Line start with "MNS" is missions line. This is amount ofScore/Block/Ring/... 
        //Ex: MNS 10000/24/0' mean user need get 1000 points, 24 block, and not need to get rings.
        //4th:Map lines: This is an array of square types.
        //First thing is split text to get all in arrays of text
        string[] lines = mapText.Split(new string[] { "\n" }, StringSplitOptions.RemoveEmptyEntries);

        int mapLine = 0;
        foreach (string line in lines)
        {
            //check if line is game mode line
            if (line.StartsWith("GM="))
            {
                //Replace GM to get mode number, 
                string modeString = line.Replace("GM=", string.Empty).Trim();
                //then parse it to interger
                int modeNum = int.Parse(modeString);
                //Assign game mode
                mode = (ModeGame)modeNum;
            }
            else if (line.StartsWith("LMT="))
            {
                //Replace LTM to get limit number, 
                string amountString = line.Replace("LMT=", string.Empty).Trim();
                //then parse it to interger and assign to limitAmount
                limitAmount = int.Parse(amountString);
            }
            //check third line to get missions
            else if (line.StartsWith("MNS"))
            {
                //Replace 'MNS' to get mission numbers
                string missionString = line.Replace("MNS", string.Empty).Trim();
                //Split again to get mission numbers
                string[] missionNumbers = missionString.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < missionNumbers.Length; i++)
                {
                    //Set scores of mission and mission type
                    int amount = int.Parse(missionNumbers[i].Trim());
                    MissionType type = (MissionType)i;
                    if (amount > 0)
                        requestMissions.Add(new Mission(amount, type));
                }
            }
            else if (line.StartsWith("data="))
            {
                startReadData = true;
            }
            else if (startReadData)//Maps
            {
                //Split lines again to get map numbers
                string[] squareTypes = line.Replace("\r", string.Empty).Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < squareTypes.Length; i++)
                {
                    int value = int.Parse(squareTypes[i].Trim());
                    //if (!colorsDict.ContainsValue((BallColor)mapValue) && mapValue != 9)
                    //    colorsDict.Add(key++, (BallColor)mapValue);

                    map[mapLine * creatorBall.columns + i] = value;
                }
                mapLine++;
            }
        }
    }

    static void ProcessGameDataFromXML( TextAsset xmlString )
    {
        XmlDocument doc = new XmlDocument();
        doc.LoadXml( xmlString.text );
        OpeningShots = Array.Empty<BallColor>();
        XmlNodeList elemList = doc.GetElementsByTagName("property");
        foreach (XmlElement element in elemList)
        {
            if (element.GetAttribute("name") == "GM") mode = (ModeGame)int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "LMT") limitAmount = int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "COLORS") colors = int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "STAR1") star1 = int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "STAR2") star2 = int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "STAR3") star3 = int.Parse(element.GetAttribute("value"));
            if (element.GetAttribute("name") == "OPENING_SHOTS")
                OpeningShots = Array.ConvertAll(element.GetAttribute("value").Split(','), ParseShotColor);
            //    Debug.Log(element.GetAttribute("value"));
        }

        elemList = doc.GetElementsByTagName("tile");
        colorsDict.Clear();
        key = 0;

        for (int i = 0; i < creatorBall.rows; i++)
        {
            for (int j = 0; j < creatorBall.columns; j++)
            {
                XmlElement element = (XmlElement)elemList[i * creatorBall.columns + j];
                int value = int.Parse(element.GetAttribute("gid"));

                int paletteColor = IsWaxTile(value) ? value - 10 : value;
                if (!colorsDict.ContainsValue((BallColor)paletteColor) && paletteColor > 0 && paletteColor < (int)BallColor.random)
                {
                        colorsDict.Add(key, (BallColor)paletteColor);
                        key++;

                }

                map[i * creatorBall.columns + j] = value;
            }

        }


        //random colors
        if (colorsDict.Count == 0) 
        {
            //add constant colors 
            colorsDict.Add(0, BallColor.yellow);
            colorsDict.Add(1, BallColor.red);

            //add random colors
            List<BallColor> randomList = new List<BallColor>();
            randomList.Add(BallColor.blue);
            randomList.Add(BallColor.green);
  //          if( mode != ModeGame.Rounded ) 
                randomList.Add(BallColor.violet);
            for (int i = 0; i < colors-2; i++)
            {
                int choice = BoardColorIndex(randomList.Count);
                BallColor randCol = randomList[choice];
                randomList.RemoveAt(choice);
                colorsDict.Add(2 + i, randCol);
                
            }

        }
        //foreach (XmlElement element in elemList)
        //{
        //    Debug.Log(element.GetAttribute("gid"));
        //}

    }

    private static BallColor ParseShotColor(string value)
    {
        if (!int.TryParse(value, out int color) || color < (int)BallColor.blue || color >= (int)BallColor.random)
            throw new FormatException($"Invalid opening shot color '{value}'.");
        return (BallColor)color;
    }

    public static int GetScoreTarget(int currentLevel)
    {
        LoadDataFromLocal(currentLevel);
        return GetMission(MissionType.Stars).amount;
    }

    public static Mission GetMission(MissionType type)
    {
        return requestMissions.Find(obj => obj.type == type);
    }
}
