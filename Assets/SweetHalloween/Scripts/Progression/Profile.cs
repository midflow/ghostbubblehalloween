using System;
using System.Linq;

namespace GhostBubble
{
    // A delayed reward can change the preferred currency while an offer is visible.
    // Keep this snapshot outside the save schema and validate it before any mutation.
    public readonly struct AidQuote
    {
        readonly Profile wallet;
        readonly string owner;
        readonly int coins, tickets, price;

        public AidQuote(Profile profile, int cost)
        {
            wallet=profile;
            owner=profile.owner;
            coins=profile.coins;
            tickets=profile.tickets;
            price=cost;
        }

        public bool Matches(Profile current,int cost) =>
            current!=null && ReferenceEquals(wallet,current) && owner==current.owner &&
            current.pendingRelief==0 && coins==current.coins && tickets==current.tickets &&
            price==cost && cost>0 && (tickets>0 || coins>=cost);
    }

    [Serializable]
    public sealed class Economy
    {
        public int continueCoins=30;
        public int dailyCoins = 20, challengeCoins = 35, weeklyCoins = 80;
        public int clearCoins = 15, starCoins = 5, chapterCoins = 100, campaignCoins = 500;
        public int unlockTokens = 4, unlockCoins = 60, weeklyTarget = 5;
        public int magicCost = 10;
        public int chapterSize = 15, energyCap = 100;
    }

    [Serializable]
    public sealed class Checkpoint
    {
        public int level, shots, score, targets, seed, cursor, opening, primary, reserve;
        public int[] cells;
        public int targetMask, cupCount, cupSide;
        public float rotation, pivotY;
        public int sequence;
        public int[] stage;
        public int effects, combo, starVersion, layoutVersion;
        public int mode, stageId;
        public int lanterns, streak, carriedScore;
        public bool previousAid;
        public GameplayPressure pressure;
    }

    [Serializable]
    public sealed class Profile
    {
        public const int Capacity = 150;
        public ChapterProgress[] seasons;
        public ChapterProgress Tet
        {
            get
            {
                seasons ??= Array.Empty<ChapterProgress>();
                var item=Array.Find(seasons,s=>s.chapter==SeasonWorld.Spring);
                if(item!=null) return item;
                Array.Resize(ref seasons,seasons.Length+1);
                return seasons[seasons.Length-1]=new ChapterProgress(SeasonWorld.Spring,TetEvent.Count);
            }
        }
        public int schema = 2;
        public StoreEntry[] orders=Array.Empty<StoreEntry>();
        public bool reviewRefund;
        public int tickets, assistedRuns, modeWins, modeAttempts;
        public bool SpendRelief(Economy economy)
        {
            if (tickets>0) { tickets--; return true; }
            if (economy.continueCoins<=0 || coins<economy.continueCoins) return false;
            coins-=economy.continueCoins;
            return true;
        }
        // Pending until the restored turn is usable. Record the original cost,
        // independent of later price changes. A ticket uses -1.
        public int pendingRelief;
        public bool ReserveRelief(Economy economy)
        {
            if (pendingRelief!=0 || assistedRuns==int.MaxValue) return false;
            int cost=tickets>0 ? -1 : economy.continueCoins;
            if (!SpendRelief(economy)) return false;
            pendingRelief=cost;
            assistedRuns++;
            return true;
        }

        public bool RecoverRelief()
        {
            if (pendingRelief==0) return false;
            if (pendingRelief==-1) tickets=checked(tickets+1);
            else coins=checked(coins+pendingRelief);
            assistedRuns--;
            pendingRelief=0;
            return true;
        }

        public int cupMask;
        public string owner = "guest";
        public long revision, savedUtc, achievements, lifeDeadline;
        public int coins, tokens, energy, bestScore, gems, lives;
        // Fixed offsets prevent newly added modes from shifting saved IDs.
        public int[] modeScores = new int[115], modeStars = new int[115], modeOpen = new[] {1,1,1,1,1};
        public int endlessWave, endlessScore, survivalWave, survivalScore;
        public Checkpoint pressureSession, waveSession;
        public static int ModeKey(ChallengeMode mode) => (int)mode-(mode>=ChallengeMode.TimeAttack ? 2 : 1);

        public static int Slot(ChallengeMode mode,int stage)
        {
            if (mode is not (ChallengeMode.Rescue or ChallengeMode.Precision or ChallengeMode.Boss or ChallengeMode.TimeAttack or ChallengeMode.ClearAll) ||
                stage < 1 || stage > ChallengeRules.Count(mode)) throw new ArgumentOutOfRangeException(nameof(stage));
            if (mode==ChallengeMode.TimeAttack) return 75+stage-1;
            if (mode==ChallengeMode.ClearAll) return 95+stage-1;
            return ((int)mode-1)*30+stage-1;
        }

        public void MigrateModes(Func<string,int> legacy)
        {
            for (int i=0;i<3;i++)
            {
                var mode = (ChallengeMode)(i+1);
                modeOpen[i] = Math.Clamp(Math.Max(modeOpen[i],legacy("Practice.v1."+mode)),1,ChallengeRules.Count(mode));
            }
        }

        public void MergeRecords(Profile other)
        {
            cupMask |= other.cupMask;
            for (int i=0;i<115;i++)
            {
                modeScores[i] = Math.Max(modeScores[i],other.modeScores[i]);
                modeStars[i] = Math.Max(modeStars[i],other.modeStars[i]);
            }
            for (int i=0;i<5;i++) modeOpen[i] = Math.Max(modeOpen[i],other.modeOpen[i]);
            survivalWave = Math.Max(survivalWave,other.survivalWave);
            survivalScore = Math.Max(survivalScore,other.survivalScore);
            endlessWave = Math.Max(endlessWave,other.endlessWave);
            endlessScore = Math.Max(endlessScore,other.endlessScore);
        }

        public void FinishMode(ChallengeMode mode,int stage,int points,int rating,Economy economy)
        {
            if (points<0 || stage<1 || rating<0 || rating>3) throw new ArgumentOutOfRangeException();
            if (mode==ChallengeMode.Survival)
            {
                survivalWave = Math.Max(survivalWave,stage);
                survivalScore = Math.Max(survivalScore,points);
                return;
            }
            if (mode==ChallengeMode.Endless)
            {
                endlessWave = Math.Max(endlessWave,stage);
                endlessScore = Math.Max(endlessScore,points);
                return;
            }
            int index = Slot(mode,stage);
            int key = ModeKey(mode);
            if (stage>modeOpen[key]) throw new InvalidOperationException("Locked stage");
            modeScores[index] = Math.Max(modeScores[index],points);
            if (rating==0) return;
            if (modeStars[index]==0) coins = checked(coins+economy.clearCoins);
            modeStars[index] = Math.Max(modeStars[index],rating);
            modeOpen[key] = Math.Max(modeOpen[key],Math.Min(stage+1,ChallengeRules.Count(mode)));
        }

        public int albumMask = 1, chapters;
        public bool campaignReward;
        public int dailyLevel, dailyLevelDay = -1;
        public int claimDay = -1, challengeDay = -1, activityDay = -1, week = -1;
        public int dailyWins, weeklyWins, challengeWins, weeklyRewards;
        public bool[] cleared = new bool[Capacity], weekClears = new bool[Capacity];
        public int[] stars = new int[Capacity], scores = new int[Capacity];
        public int[] records = new int[6], boosts = new int[3];
        public int music = 1, sound = 1, haptic = 1, reduced;
        public int language;
        public Checkpoint session;
        public int Stars => stars.Sum();
        public int Completed => cleared.Count(done => done);
        public int AchievementCount => Enumerable.Range(0, 36).Count(i => (achievements & (1L << i)) != 0);

        public bool Valid(string account) =>
            (seasons==null || (seasons.All(x=>x!=null && x.Valid() &&
                (x.chapter!=SeasonWorld.Spring || x.stars.Length==TetEvent.Count)) &&
                seasons.Select(x=>x.chapter).Distinct().Count()==seasons.Length)) &&
            modeScores?.Length == 115 && modeStars?.Length == 115 && modeOpen?.Length == 5 &&
            modeOpen[3] is >=1 and <=20 && modeOpen[4] is >=1 and <=20 && survivalWave>=0 && survivalScore>=0 &&
            modeOpen[0] is >=1 and <=30 && modeOpen[1] is >=1 and <=30 && modeOpen[2] is >=1 and <=15 &&
            endlessWave>=0 && endlessScore>=0 && Array.TrueForAll(modeScores,v=>v>=0) &&
            Array.TrueForAll(modeStars,v=>v is >=0 and <=3) &&
            owner == account && !string.IsNullOrEmpty(owner) && schema == 2 && revision >= 0 &&
            pendingRelief>=-1 && (pendingRelief==0 || assistedRuns>0) &&
            tickets>=0 && assistedRuns>=0 && modeWins>=0 && modeAttempts>=modeWins &&
            (orders==null || (orders.All(e=>e!=null && !string.IsNullOrEmpty(e.key) &&
                StoreLedger.Known(e.sku) && e.videoCoins>=0 && e.bonusDay>=0 &&
                (e.videoCoins==0 ? e.bonusDay==0 : e.sku==StoreLedger.Ticket && e.state==PaymentState.Granted) &&
                e.state is PaymentState.Deferred or PaymentState.Granted or PaymentState.Confirmed or
                    PaymentState.Cancelled or PaymentState.Failed or PaymentState.Refunded) &&
                orders.Select(e=>e.key).Distinct().Count()==orders.Length)) &&
            coins >= 0 && tokens >= 0 && energy >= 0 && lives >= 0 && gems >= 0 &&
            cleared?.Length == Capacity && stars?.Length == Capacity && scores?.Length == Capacity &&
            weekClears?.Length == Capacity && records?.Length == 6 && boosts?.Length == 3 &&
            Array.TrueForAll(stars, n => n >= 0 && n <= 3) && Array.TrueForAll(scores, n => n >= 0) &&
            Array.TrueForAll(boosts, n => n >= 0) && Array.TrueForAll(records, n => n >= 0) &&
            (albumMask & 1) == 1 && (albumMask & ~63) == 0;

        // Import maxima only. Expiring or spendable resources are synchronized separately.
        public void Import(Func<string, int> read)
        {
            for (int i = 0; i < Capacity; i++)
            {
                string prefix = $"Level.{i + 1:000}.";
                int rating = Math.Clamp(read(prefix + "StarsCount"), 0, 3);
                cleared[i] |= rating > 0 || read(prefix + "Completed") == 1;
                stars[i] = Math.Max(stars[i], rating);
                scores[i] = Math.Max(scores[i], read("Score" + (i + 1)));
                bestScore = Math.Max(bestScore, scores[i]);
            }
            RefreshAchievements();
        }

        // Day = Unix day in UTC. Challenges only target the contiguous unlocked prefix.
        public int Challenge(int day, int count)
        {
            if (day == dailyLevelDay && dailyLevel >= 1 && dailyLevel <= count) return dailyLevel;
            int available = 1;
            while (available < count && cleared[available - 1]) available++;
            int choice = 1 + new Random(day).Next(available);
            if (day > dailyLevelDay) { dailyLevelDay = day; dailyLevel = choice; }
            return choice;
        }

        public bool Claim(int day, Economy config)
        {
            if (day <= claimDay) return false;
            coins = checked(coins + config.dailyCoins);
            claimDay = day;
            return true;
        }

        // Provisional QA abilities reuse the six tested casts. Never spend on a full pouch.
        public static SpecialKind Spell(int ghost) => ghost switch
        {
            0 => SpecialKind.Ghost,
            1 => SpecialKind.Rainbow,
            2 => SpecialKind.Pumpkin,
            3 => SpecialKind.Inferno,
            4 => SpecialKind.Rocket,
            5 => SpecialKind.Thunder,
            _ => SpecialKind.None
        };

        public bool PrepareSpell(int ghost, Economy config, SpecialInventory pouch)
        {
            if ((uint)ghost >= 6 || (albumMask & (1 << ghost)) == 0 ||
                config.magicCost <= 0 || energy < config.magicCost || !pouch.Grant(Spell(ghost))) return false;
            energy -= config.magicCost;
            return true;
        }

        public bool Unlock(int ghost, Economy config)
        {
            if (ghost <= 0 || ghost >= 6 || (albumMask & (1 << ghost)) != 0 ||
                tokens < config.unlockTokens || coins < config.unlockCoins) return false;
            tokens -= config.unlockTokens;
            coins -= config.unlockCoins;
            albumMask |= 1 << ghost;
            RefreshAchievements();
            return true;
        }

        public void Record(int level, int score, int rating, int mode, int day, int count, Economy config, bool award)
        {
            if (level < 1 || level > count || count > Capacity || score < 0 || rating < 0 || rating > 3 ||
                (uint)mode >= records.Length || day < 0) throw new ArgumentOutOfRangeException();
            int i = level - 1;
            bool daily = level == Challenge(day, count);
            checked
            {
                if (!cleared[i])
                {
                    coins += config.clearCoins;
                    tokens++;
                    energy = Math.Min(config.energyCap, energy + 5);
                }
                coins += Math.Max(0, rating - stars[i]) * config.starCoins;
                cleared[i] = true;
                stars[i] = Math.Max(stars[i], rating);
                scores[i] = Math.Max(scores[i], score);
                records[mode] = Math.Max(records[mode], score);
                bestScore = Math.Max(bestScore, score);
                session = null;
                if (award && day >= activityDay)
                {
                    if (day > activityDay) { dailyWins = 0; activityDay = day; }
                    int thisWeek = (day + 3) / 7; // Monday 00:00 UTC
                    if (thisWeek > week)
                    {
                        week = thisWeek;
                        Array.Clear(weekClears, 0, Capacity);
                        weeklyWins = 0;
                    }
                    if (daily && day > challengeDay)
                    {
                        challengeDay = day;
                        challengeWins++;
                        coins += config.challengeCoins;
                    }
                    if (week == thisWeek && !weekClears[i])
                    {
                        weekClears[i] = true;
                        weeklyWins++;
                        if (weeklyWins == config.weeklyTarget)
                        {
                            weeklyRewards++;
                            coins += config.weeklyCoins;
                        }
                    }
                    dailyWins++;
                }
                int chapter = i / config.chapterSize;
                if ((chapters & (1 << chapter)) == 0 && (chapter + 1) * config.chapterSize <= count &&
                    cleared.Skip(chapter * config.chapterSize).Take(config.chapterSize).All(done => done))
                {
                    chapters |= 1 << chapter;
                    coins += config.chapterCoins;
                }
                if (!campaignReward && cleared.Take(count).All(done => done))
                {
                    campaignReward = true;
                    coins += config.campaignCoins;
                }
            }
            RefreshAchievements();
        }

        void Milestones(int offset, int value, params int[] thresholds)
        {
            for (int i = 0; i < thresholds.Length; i++)
                if (value >= thresholds[i]) achievements |= 1L << (offset + i);
        }

        int Maximum(ChallengeMode mode) => Enumerable.Range(1,ChallengeRules.Count(mode))
                .Max(stage=>modeScores[Slot(mode,stage)]);

        public int[] OtherRecords() => new[]{endlessScore,Maximum(ChallengeMode.TimeAttack),
            Maximum(ChallengeMode.ClearAll),endlessWave,survivalWave};

        public int[] PersonalRecords()
        {
            return new[]{bestScore,records[(int)ModeGame.Rounded],Maximum(ChallengeMode.Rescue),
                Maximum(ChallengeMode.Boss),survivalScore,Maximum(ChallengeMode.Precision)};
        }

        static readonly int[][] Thresholds={
            new[]{1, 5, 10, 25, 50, 99},
            new[]{3, 15, 30, 75, 150, 250},
            new[]{500, 2000, 5000, 10000, 15000, 25000},
            new[]{1, 3, 10, 20, 40, 80},
            new[]{1, 3, 7, 14, 30, 60},
            new[]{2, 3, 4, 5, 6},
        };
        public static int Milestone(int group,int slot) => Thresholds[group][slot];

        public void RefreshAchievements()
        {
            Milestones(0, Completed, Thresholds[0]);
            Milestones(6, Stars, Thresholds[1]);
            Milestones(12, bestScore, Thresholds[2]);
            Milestones(18, stars.Count(n => n == 3), Thresholds[3]);
            Milestones(24, challengeWins, Thresholds[4]);
            Milestones(30, Enumerable.Range(0, 6).Count(i => (albumMask & (1 << i)) != 0), Thresholds[5]);
            if (weeklyRewards > 0) achievements |= 1L << 35;
        }
    }
}
