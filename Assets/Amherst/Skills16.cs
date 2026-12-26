using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// Eight skills that grow with use (0..100), slow down toward 100, and fade
// stamina/strength slightly after three idle game days.
// Starts itself, waits for Homecoming.Game, honours Valley.Off("skills") (-noskills).
// Open/close page: 0 (free key). Save: PlayerPrefs "amherst.skills.v1". Probe: -skills16Probe.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly int[] skills16KoIds = new int[16];
        int skills16KoHead;
        int skills16OffDownMask;

        internal bool Skills16Alive => ready && data != null && town != null;
        internal bool Skills16Walking => walking;
        internal bool Skills16Aboard => aboard14;
        internal bool Skills16PhoneUp => up14;
        internal bool Skills16PhoneOver => Over14();
        internal bool Skills16Mask(Key key) => Mask14(key) || Coop16Mask(key);
        internal bool Skills16Tap(Key key) => Tap(key);
        internal bool Skills16Typing => typing;
        internal bool Skills16Inspecting => inspecting;
        internal int Skills16Page { get => page; set => page = value; }
        internal bool Skills16Clean { get => cleanFrame; set => cleanFrame = value; }
        internal Vector2 Skills16Player => player;
        internal float Skills16Speed => speed;
        internal float Skills16RunWeight => runWeight;
        internal float Skills16MoveSpeed => move10Live ? m10Speed : pace * FootSpeed(runWeight > .5f);
        internal int Skills16Traveler => traveler;
        internal bool Skills16TriumphRiding => TriumphRiding;
        internal float Skills16TriumphSpeed => TriumphSpeed;
        internal int Skills16Impacts => crash8Impacts;
        internal float Skills16LastDv => crash8LastDv;
        internal int Skills16PhotosMask => photos;
        internal string Skills16Toast => toast;
        internal float Skills16ToastUntil => toastUntil;
        internal int Skills16RoadCount => data != null && data.roads != null ? data.roads.Length : 0;

        internal int Skills16StreetId
        {
            get
            {
                if (data == null || data.roads == null) return -1;
                if (street.distance > street.width + 4f || float.IsInfinity(street.distance)) return -1;
                return (uint)street.id < (uint)data.roads.Length ? street.id : -1;
            }
        }

        internal bool Skills16InWater
        {
            get
            {
                if (data == null || data.lakes == null) return false;
                var cell = WorldData.Cell(player);
                return data.lakes.Nearby(cell) && data.lakes.Distance(player) > 0f;
            }
        }

        internal bool Skills16SubtitlesUp =>
            missions13SaidLeft > 0f ||
            missions13Offer >= 0 ||
            (missions13 != null && missions13.Question != null) ||
            sayTime14 < sayLong14 ||
            (shoreSide != 0 && walking && !inspecting) ||
            street13Outcome != 0;

        bool Skills16SeenKo(int id)
        {
            if (id == 0) return true;
            for (int i = 0; i < skills16KoIds.Length; i++)
                if (skills16KoIds[i] == id) return true;
            skills16KoIds[skills16KoHead] = id;
            skills16KoHead = (skills16KoHead + 1) % skills16KoIds.Length;
            return false;
        }

        internal void Skills16ResetFightWatch()
        {
            Array.Clear(skills16KoIds, 0, skills16KoIds.Length);
            skills16KoHead = 0;
            skills16OffDownMask = 0;
        }

        internal bool Skills16LastPayIsMarket =>
            street13TickText != null &&
            (street13TickText.EndsWith("  shares", StringComparison.Ordinal) ||
             street13TickText.EndsWith("  dividend", StringComparison.Ordinal));

        internal int Skills16PollFightsWon()
        {
            if (!street13On) return 0;
            bool onFoot = walking && !TriumphRiding && !aboard14 && !Coop16Riding;
            int won = 0;
            for (int i = 0; i < street13People.Length; i++)
            {
                var p = street13People[i];
                if (p.mode == 2 && !Skills16SeenKo(p.id) && onFoot) won++;
            }
            if (!Rag10On)
            {
                for (int i = 0; i < street13Counted.Length; i++)
                {
                    int id = street13Counted[i];
                    if (id != 0 && !Skills16SeenKo(id) && onFoot) won++;
                }
            }
            int mask = 0;
            for (int i = 0; i < street13Officers.Length && i < 30; i++)
            {
                var o = street13Officers[i];
                if (o != null && o.on && o.rag != null) mask |= 1 << i;
            }
            int newlyDown = mask & ~skills16OffDownMask;
            if (newlyDown != 0 && onFoot && (street13Swing >= 0f || street13SinceSwing < 1.5f))
            {
                for (int i = 0; i < 30; i++)
                    if ((newlyDown & (1 << i)) != 0) won++;
            }
            skills16OffDownMask = mask;
            return won;
        }

        internal bool Skills16ProbeRunOverCheck(out int whileDriving, out int afterExit, out int onFootWin)
        {
            bool savedOn = street13On;
            bool savedWalk = walking;
            bool savedAboard = aboard14;
            var savedPerson = street13People[0];
            var savedKo = new int[skills16KoIds.Length];
            Array.Copy(skills16KoIds, savedKo, savedKo.Length);
            int savedHead = skills16KoHead;
            int savedOff = skills16OffDownMask;
            try
            {
                street13On = true;
                aboard14 = false;
                Skills16ResetFightWatch();

                walking = false;
                street13People[0] = new Street13Person { id = 99001, mode = 2 };
                whileDriving = Skills16PollFightsWon();

                walking = true;
                afterExit = Skills16PollFightsWon();

                street13People[0] = new Street13Person { id = 99002, mode = 2 };
                onFootWin = Skills16PollFightsWon();
                return whileDriving == 0 && afterExit == 0 && onFootWin == 1;
            }
            finally
            {
                street13On = savedOn;
                walking = savedWalk;
                aboard14 = savedAboard;
                street13People[0] = savedPerson;
                Array.Copy(savedKo, skills16KoIds, savedKo.Length);
                skills16KoHead = savedHead;
                skills16OffDownMask = savedOff;
            }
        }
    }

    public sealed partial class Side15Host
    {
        internal static Side15Host Skills16Live => side15Live;
        internal int Skills16StuntPays => side15StuntPays;
        internal int Skills16JumpsFound => side15JumpsFound;
        internal int Skills16RaceWins => side15RaceWins;
        internal bool Skills16StatsOpen => side15Stats;
    }

    public sealed partial class Shops15Host
    {
        internal static Shops15Host Skills16Live => shops15Live;
        internal bool Skills16LookOpen => shops15Open && shops15Kind == Shops15Places.Look;
        internal int Skills16LookState(int who)
        {
            who = Mathf.Clamp(who, 0, 2);
            return shops15Hair[who] |
                   (shops15Coat[who] << 5) |
                   (shops15Leg[who] << 10) |
                   (shops15Band[who] << 15) |
                   (shops15Pin[who] << 20);
        }
    }

    [DefaultExecutionOrder(95)]
    public sealed partial class Skills16 : MonoBehaviour
    {
        public const int Skills16Count = 8;
        public const int Skills16Driving = 0;
        public const int Skills16Riding = 1;
        public const int Skills16Stamina = 2;
        public const int Skills16Strength = 3;
        public const int Skills16Style = 4;
        public const int Skills16Trade = 5;
        public const int Skills16Photo = 6;
        public const int Skills16Town = 7;

        const string Skills16SaveKey = "amherst.skills.v1";
        internal const Key Skills16PageKey = Key.Digit0;
        const float Skills16NoticeDuration = 4.2f;
        const float Skills16NoticeCooldown = 30f;
        const float Skills16FadeWaitDays = 3f;
        const float Skills16FadePerDay = 1.5f;
        const float Skills16SaveInterval = 12f;
        const double Skills16DaySeconds = 48.0 * 60.0; // matches DayCycle.HoursPerSecond = 24 / (48 * 60)

        static Skills16 skills16Live;
        static readonly float[] skills16Val = new float[Skills16Count];
        static bool skills16Active;

        // Static read-only gameplay effect properties. Every property is 1 at skill 0 ("no change").
        public static float SprintBoost => skills16Active ? 1f + 0.15f * (skills16Val[Skills16Stamina] * 0.01f) : 1f;
        public static float PunchBoost => skills16Active ? 1f + 0.35f * (skills16Val[Skills16Strength] * 0.01f) : 1f;
        public static float MarketFee => skills16Active ? 1f - 0.50f * (skills16Val[Skills16Trade] * 0.01f) : 1f;
        public static float FareBonus => skills16Active ? 1f + 0.25f * (skills16Val[Skills16Town] * 0.01f) : 1f;
        public static float RepairDiscount => skills16Active ? 1f - 0.25f * (skills16Val[Skills16Riding] * 0.01f) : 1f;
        public static float PhotoPay => skills16Active ? 1f + 0.30f * (skills16Val[Skills16Photo] * 0.01f) : 1f;
        public static float ShopDiscount => skills16Active ? 1f - 0.15f * (skills16Val[Skills16Style] * 0.01f) : 1f;
        public static float SteerHelp => skills16Active ? 1f + 0.20f * (skills16Val[Skills16Driving] * 0.01f) : 1f;

        static readonly string[] Skills16Names =
        {
            "Driving", "Riding", "Stamina", "Strength",
            "Style", "Trade", "Photography", "Town Knowledge"
        };

        // Six tiers per skill: 0-19, 20-39, 40-59, 60-79, 80-99, 100.
        static readonly string[,] Skills16Titles =
        {
            { "Mailbox Magnet", "Kerb Whisperer", "Rotary Survivor", "Apex Accountant", "Silk-Glove Wheelman", "Grand Chancellor of Asphalt" },
            { "Training-Wheel Tourist", "Wobbly Pedaller", "Two-Wheel Commuter", "Lean-Angle Poet", "Gravel-Proof Ghost", "Baron of the Saddle" },
            { "Winded by Stairs", "Bus-Chasing Amateur", "Steady Jogger", "Pond-to-Pond Strider", "Tireless Courier", "Perpetual Motion Citizen" },
            { "Stuck-Jar Victim", "Heavy-Groceries Carrier", "Alley Scuffler", "Iron-Knuckle Regular", "Bouncer's Worst Shift", "Unmovable Town Pillar" },
            { "Laundry-Day Mystery", "Matching-Socks Pioneer", "Fresh-Trim Regular", "Sidewalk Head-Turner", "Best-Dressed on the Common", "Living Fashion Almanac" },
            { "Coin-Toss Speculator", "Lunch-Money Broker", "Steady Ledger Hand", "Sharp-Eyed Deal Maker", "Valley Tape Wizard", "Oracle of the Green Ticker" },
            { "Thumb-Over-Lens Tourist", "Crooked-Horizon Snapper", "Postcard Enthusiast", "Golden-Hour Hunter", "Town-Hall Archivist", "Laureate of the Shutter" },
            { "Lost on Main Street", "Corner-Store Regular", "Shortcut Smuggler", "Back-Road Navigator", "Human Street Directory", "Keeper of Every Alley" }
        };

        static readonly string[] Skills16HowTo =
        {
            "Rack up clean kilometres or land a stunt.",
            "Log more distance on two wheels.",
            "Sprint along the sidewalks or swim the pond.",
            "Stand your ground and win street scuffles.",
            "Try fresh haircuts and outfits at the shops.",
            "Sell shares on the exchange at a profit.",
            "Press P for postcards around town landmarks.",
            "Explore new streets you have never driven."
        };

        Homecoming skills16Game;
        bool skills16Ready, skills16Fault, skills16Probe, skills16Probed, skills16Logged;
        bool skills16Open, skills16HeldClean, skills16HaveMap;
        bool skills16SideInit, skills16ShopsInit, skills16MarketInit, skills16PhotoInit;
        Vector2 skills16PhotoAt = new Vector2(99999, 99999);

        readonly byte[] skills16PeakTier = new byte[Skills16Count];
        readonly double[] skills16LastUsed = new double[2];   // 0 stamina, 1 strength
        readonly double[] skills16LastFade = new double[2];

        double skills16DayClock;
        int skills16DayIndex;
        float skills16SaveClock;

        // Movement & counter deltas
        Vector2 skills16LastMap;
        float skills16CleanStreakM;
        int skills16SeenImpacts;
        int skills16SeenStunts, skills16SeenJumps, skills16SeenRaces;
        int skills16SeenLookTraveler = -1, skills16SeenLookState;
        int skills16SeenPhotosMask;
        float skills16SeenToastUntil = -99f;
        int skills16SeenMarketSerial = -1, skills16SeenMarketTick = -1, skills16SeenMarketDay = -1;
        uint skills16SeenMarketSeed;
        string skills16SeenMarketFill;
        int skills16PrevCash;
        float skills16PrevCostBasis;

        // Compact road bit set for Town Knowledge
        uint[] skills16RoadBits;
        int skills16RoadCount, skills16RoadsDriven;

        // Best values of the day
        float skills16DayBestCleanKm, skills16DayTopMph, skills16DayRideKm, skills16DayFootM;
        float skills16DayBestTrade;
        int skills16DayNewStreets, skills16DayPhotos, skills16DayFights;

        // Level-up notice queue (at most 1 per 30 s, never over subtitles)
        readonly int[] skills16QueueSkill = new int[16];
        readonly int[] skills16QueueTier = new int[16];
        int skills16QueueHead, skills16QueueCount;
        float skills16NoticeLeft, skills16NoticeCool;
        string skills16NoticeText = "";

        // Gentle procedural chime (respects Valley.Muted)
        AudioSource skills16Voice;
        AudioClip skills16Chime;

        // Probe overrides
        bool skills16ProbeSubs;
        bool skills16ProbingFault;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Skills16ResetStatics()
        {
            skills16Live = null;
            skills16Active = false;
            Array.Clear(skills16Val, 0, skills16Val.Length);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Skills16Boot()
        {
            if (skills16Live != null) return;
            bool probe = Valley.Has("-skills16Probe");
            if (!probe && Valley.Off("skills")) return;
            var go = new GameObject("Skills");
            DontDestroyOnLoad(go);
            skills16Live = go.AddComponent<Skills16>();
            skills16Live.skills16Probe = probe;
        }

        // Optional hook for future bicycle systems to report distance ridden in metres.
        internal static void Skills16RecordBicycle(float metres)
        {
            if (skills16Live == null || !skills16Live.skills16Ready || metres <= 0f || metres > 80f) return;
            skills16Live.Skills16AddRideMetres(metres);
        }

        void Awake()
        {
            Skills16InitUi();
            Skills16ResetData();
        }

        void Update()
        {
            if (skills16Fault) return;
            try { Skills16Tick(); }
            catch (Exception e) { Skills16Fail(e); }
        }

        void LateUpdate()
        {
            if (skills16Fault || !skills16Ready || skills16Game == null) return;
            try
            {
                if (skills16Open && skills16Game.Skills16Page != 0)
                {
                    if (skills16Game.Skills16Page == 3) skills16Game.Skills16Page = 0;
                    Skills16ClosePage();
                }
            }
            catch (Exception e) { Skills16Fail(e); }
        }

        void OnGUI()
        {
            if (skills16Fault || !skills16Ready || skills16Game == null || Valley.Headless || Event.current == null) return;
            try { Skills16DrawGui(); }
            catch (Exception e) { Skills16Fail(e); }
        }

        bool Skills16CanSave(bool ignoreTesting = false) =>
            !skills16Fault && skills16Ready && (ignoreTesting || !Valley.Testing);

        void OnApplicationQuit()
        {
            if (Skills16CanSave()) Skills16SaveNow();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && Skills16CanSave()) Skills16SaveNow();
        }

        void OnDestroy()
        {
            if (Skills16CanSave()) Skills16SaveNow();
            Skills16ClosePage();
            Skills16DisposeAudio();
            skills16Ready = false;
            skills16Active = false;
            if (!skills16Fault) Array.Clear(skills16Val, 0, skills16Val.Length);
            if (skills16Live == this) skills16Live = null;
        }

        void Skills16Fail(Exception e)
        {
            if (skills16Fault) return;
            skills16Fault = true;
            skills16Ready = false;
            skills16Active = false;
            Skills16ClosePage();
            if (!skills16ProbingFault)
            {
                Valley.Disable("skills", e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                if (skills16Probe)
                {
                    Debug.Log("PROBE FAIL skills16 exception 1 0");
                    Application.Quit();
                }
            }
        }

        void Skills16Tick()
        {
            var game = Homecoming.Game;
            if (game == null || !game.Skills16Alive)
            {
                if (skills16Ready || skills16Active)
                {
                    if (Skills16CanSave()) Skills16SaveNow();
                    Skills16ResetLocal();
                    Skills16ResetData();
                    skills16Ready = false;
                    skills16Active = false;
                }
                skills16Game = null;
                return;
            }
            if (skills16Game != game)
            {
                if (skills16Ready && Skills16CanSave()) Skills16SaveNow();
                skills16Game = game;
                skills16Ready = false;
                skills16Active = false;
            }
            if (!skills16Ready)
            {
                Skills16Start(game);
                return;
            }
            if (skills16Probe && !skills16Probed)
            {
                skills16Probed = true;
                Skills16RunProbe(game);
                return;
            }
            if (Valley.Off("skills")) return;

            Skills16HandlePageKey(game);
            if (skills16Open) return;

            float dt = Valley.Paused ? 0f : Valley.Dt;
            Skills16AdvanceClock(dt);
            Skills16TickDecay();
            Skills16WatchShops(game);
            Skills16WatchPhotos(game);
            Skills16WatchMarket(game);
            if (dt > 0f && !game.Skills16Clean && Valley.Page == 0)
            {
                Skills16WatchMove(game);
                Skills16WatchSide();
                Skills16WatchFights(game);
            }
            Skills16TickNotice(game, dt);

            if (Skills16CanSave())
            {
                skills16SaveClock += Valley.RealDt;
                if (skills16SaveClock >= Skills16SaveInterval)
                {
                    skills16SaveClock = 0f;
                    Skills16SaveNow();
                }
            }
        }

        void Skills16Start(Homecoming game)
        {
            if (!skills16Probe && Valley.Off("skills")) return;
            Skills16EnsureRoadBits(game.Skills16RoadCount);
            Skills16ResetLocal();
            Skills16ResetData();
            if (!Valley.Testing) Skills16Load();
            Skills16MakeAudio();
            skills16Active = true;
            skills16Ready = true;
            skills16UiDirty = true;
            if (!skills16Logged)
            {
                skills16Logged = true;
                Debug.Log("AMHERST skills ready: " + Skills16Count + " skills, " + skills16RoadCount + " roads tracked");
            }
        }

        void Skills16ResetLocal()
        {
            Skills16ClosePage();
            skills16HaveMap = false;
            skills16CleanStreakM = 0f;
            skills16SaveClock = 0f;
            skills16SideInit = false;
            skills16ShopsInit = false;
            skills16MarketInit = false;
            skills16PhotoInit = false;
            skills16SeenImpacts = skills16Game != null ? skills16Game.Skills16Impacts : 0;
            if (skills16Game != null) skills16Game.Skills16ResetFightWatch();
        }

        void Skills16ResetData()
        {
            Array.Clear(skills16Val, 0, skills16Val.Length);
            Array.Clear(skills16PeakTier, 0, skills16PeakTier.Length);
            skills16DayClock = 0.0;
            skills16DayIndex = 0;
            skills16LastUsed[0] = skills16LastUsed[1] = 0.0;
            skills16LastFade[0] = skills16LastFade[1] = 0.0;
            skills16RoadsDriven = 0;
            if (skills16RoadBits != null) Array.Clear(skills16RoadBits, 0, skills16RoadBits.Length);
            Skills16ResetDaily();
            skills16QueueHead = skills16QueueCount = 0;
            skills16NoticeLeft = 0f;
            skills16NoticeCool = 0f;
            skills16NoticeText = "";
            skills16UiDirty = true;
        }

        void Skills16ResetDaily()
        {
            skills16DayBestCleanKm = 0f;
            skills16DayTopMph = 0f;
            skills16DayRideKm = 0f;
            skills16DayFootM = 0f;
            skills16DayBestTrade = 0f;
            skills16DayNewStreets = 0;
            skills16DayPhotos = 0;
            skills16DayFights = 0;
            skills16UiDirty = true;
        }

        void Skills16EnsureRoadBits(int roadCount)
        {
            int count = Mathf.Max(64, roadCount);
            int words = (count + 31) >> 5;
            if (skills16RoadBits == null || skills16RoadBits.Length != words)
                skills16RoadBits = new uint[words];
            skills16RoadCount = count;
        }

        // ------------------------------------------------------------ clock & fade
        void Skills16AdvanceClock(float dt)
        {
            if (dt <= 0f) return;
            skills16DayClock += dt / Skills16DaySeconds;
            int day = (int)Math.Floor(skills16DayClock);
            if (day > skills16DayIndex)
            {
                skills16DayIndex = day;
                Skills16ResetDaily();
            }
        }

        void Skills16TickDecay()
        {
            Skills16FadeOne(Skills16Stamina, 0);
            Skills16FadeOne(Skills16Strength, 1);
        }

        void Skills16FadeOne(int skill, int slot)
        {
            if (skills16Val[skill] <= 0f)
            {
                skills16LastUsed[slot] = skills16DayClock;
                skills16LastFade[slot] = skills16DayClock;
                return;
            }
            double startFade = skills16LastUsed[slot] + Skills16FadeWaitDays;
            if (skills16DayClock <= startFade) return;
            double from = skills16LastFade[slot] > startFade ? skills16LastFade[slot] : startFade;
            double elapsed = skills16DayClock - from;
            if (elapsed <= 1e-6) return;
            float before = skills16Val[skill];
            skills16Val[skill] = Mathf.Max(0f, before - (float)(elapsed * Skills16FadePerDay));
            skills16LastFade[slot] = skills16DayClock;
            if ((int)skills16Val[skill] != (int)before) skills16UiDirty = true;
        }

        // ------------------------------------------------------------ growth curve
        // Growth slows cleanly toward 100: factor 1.0 at 0, 0.40 at 50, ~0.21 at 90.
        void Skills16AddRaw(int skill, float rawPoints)
        {
            if ((uint)skill >= Skills16Count || rawPoints <= 0f) return;
            if (skill == Skills16Stamina)
            {
                skills16LastUsed[0] = skills16DayClock;
                skills16LastFade[0] = skills16DayClock;
            }
            else if (skill == Skills16Strength)
            {
                skills16LastUsed[1] = skills16DayClock;
                skills16LastFade[1] = skills16DayClock;
            }

            float v = skills16Val[skill];
            if (v >= 100f) return;
            float left = rawPoints;
            while (left > 0f && v < 100f)
            {
                float step = left > 1f ? 1f : left;
                left -= step;
                float rem = 1f - v * 0.01f;
                float factor = 0.20f + 0.80f * rem * rem;
                v = Mathf.Min(100f, v + step * factor);
            }
            int oldInt = (int)skills16Val[skill];
            skills16Val[skill] = v;
            int newInt = (int)v;
            if (newInt != oldInt) skills16UiDirty = true;

            byte tier = Skills16TierOf(v);
            if (tier > skills16PeakTier[skill])
            {
                for (byte t = (byte)(skills16PeakTier[skill] + 1); t <= tier; t++)
                    Skills16EnqueueNotice(skill, t);
                skills16PeakTier[skill] = tier;
            }
        }

        static byte Skills16TierOf(float value)
        {
            if (value >= 100f) return 5;
            return (byte)Mathf.Clamp((int)(value / 20f), 0, 4);
        }

        static string Skills16TitleOf(int skill, float value)
        {
            return Skills16Titles[skill, Skills16TierOf(value)];
        }

        // ------------------------------------------------------------ watchers
        void Skills16WatchMove(Homecoming game)
        {
            var map = game.Skills16Player;
            if (!skills16HaveMap)
            {
                skills16LastMap = map;
                skills16HaveMap = true;
                skills16SeenImpacts = game.Skills16Impacts;
                return;
            }
            float moved = Vector2.Distance(map, skills16LastMap);
            skills16LastMap = map;

            // Ignore teleports / map jumps.
            if (moved > 80f)
            {
                skills16CleanStreakM = 0f;
                skills16SeenImpacts = game.Skills16Impacts;
                return;
            }

            bool riding = game.Skills16TriumphRiding;
            bool walking = game.Skills16Walking && !riding;
            bool aboard = game.Skills16Aboard;

            // Crashes break the current clean-driving streak.
            int impacts = game.Skills16Impacts;
            if (impacts != skills16SeenImpacts)
            {
                skills16SeenImpacts = impacts;
                if (!walking && !aboard && game.Skills16LastDv > 3.5f)
                    skills16CleanStreakM = 0f;
            }

            if (moved < 0.005f || aboard) return;

            if (riding)
            {
                float mph = Mathf.Abs(game.Skills16TriumphSpeed) * 2.23694f;
                if (mph > skills16DayTopMph) { skills16DayTopMph = mph; skills16UiDirty = true; }
                Skills16AddRideMetres(moved);
                Skills16TouchRoad(game.Skills16StreetId);
            }
            else if (!walking)
            {
                float mph = Mathf.Abs(game.Skills16Speed) * 2.23694f;
                if (mph > skills16DayTopMph) { skills16DayTopMph = mph; skills16UiDirty = true; }
                if (Mathf.Abs(game.Skills16Speed) > 1.2f)
                {
                    skills16CleanStreakM += moved;
                    float km = skills16CleanStreakM * 0.001f;
                    if (km > skills16DayBestCleanKm) { skills16DayBestCleanKm = km; skills16UiDirty = true; }
                    // 2.5 raw points per clean km.
                    Skills16AddRaw(Skills16Driving, moved * 0.0025f);
                    Skills16TouchRoad(game.Skills16StreetId);
                }
            }
            else
            {
                bool inWater = game.Skills16InWater || Valley.OnSurface == Valley.Ground.Water;
                float moveSpeed = game.Skills16MoveSpeed;
                bool sprinting = game.Skills16RunWeight > 0.5f || moveSpeed > 3.2f;
                if (inWater && moveSpeed > 0.25f)
                {
                    skills16DayFootM += moved;
                    skills16UiDirty = true;
                    Skills16AddRaw(Skills16Stamina, moved * 0.14f);
                }
                else if (sprinting && moveSpeed > 2.4f)
                {
                    skills16DayFootM += moved;
                    skills16UiDirty = true;
                    Skills16AddRaw(Skills16Stamina, moved * 0.08f);
                }
            }
        }

        void Skills16AddRideMetres(float metres)
        {
            if (metres <= 0f) return;
            skills16DayRideKm += metres * 0.001f;
            skills16UiDirty = true;
            // 6 raw points per km ridden.
            Skills16AddRaw(Skills16Riding, metres * 0.006f);
        }

        bool Skills16TouchRoad(int roadId)
        {
            if (skills16RoadBits == null || (uint)roadId >= (uint)skills16RoadCount) return false;
            int word = roadId >> 5;
            uint bit = 1u << (roadId & 31);
            if ((skills16RoadBits[word] & bit) != 0u) return false;
            skills16RoadBits[word] |= bit;
            skills16RoadsDriven++;
            skills16DayNewStreets++;
            skills16UiDirty = true;
            Skills16AddRaw(Skills16Town, 1.5f);
            return true;
        }

        void Skills16WatchSide()
        {
            var side = Side15Host.Skills16Live;
            if (side == null) return;
            int stunts = side.Skills16StuntPays;
            int jumps = side.Skills16JumpsFound;
            int races = side.Skills16RaceWins;
            if (!skills16SideInit)
            {
                skills16SeenStunts = stunts;
                skills16SeenJumps = jumps;
                skills16SeenRaces = races;
                skills16SideInit = true;
                return;
            }
            if (stunts > skills16SeenStunts) Skills16AddRaw(Skills16Driving, (stunts - skills16SeenStunts) * 3f);
            if (jumps > skills16SeenJumps) Skills16AddRaw(Skills16Driving, (jumps - skills16SeenJumps) * 5f);
            if (races > skills16SeenRaces) Skills16AddRaw(Skills16Driving, (races - skills16SeenRaces) * 6f);
            skills16SeenStunts = stunts;
            skills16SeenJumps = jumps;
            skills16SeenRaces = races;
        }

        void Skills16WatchFights(Homecoming game)
        {
            int won = game.Skills16PollFightsWon();
            if (won <= 0) return;
            skills16DayFights += won;
            skills16UiDirty = true;
            Skills16AddRaw(Skills16Strength, won * 5.5f);
        }

        void Skills16WatchShops(Homecoming game)
        {
            var shops = Shops15Host.Skills16Live;
            if (shops == null) return;
            int who = game.Skills16Traveler;
            int state = shops.Skills16LookState(who);
            if (!skills16ShopsInit || who != skills16SeenLookTraveler)
            {
                skills16SeenLookTraveler = who;
                skills16SeenLookState = state;
                skills16ShopsInit = true;
                return;
            }
            if (state != skills16SeenLookState)
            {
                if (shops.Skills16LookOpen)
                    Skills16AddRaw(Skills16Style, 6.5f);
                skills16SeenLookState = state;
            }
        }

        static float Skills16MarketCostBasis(Market15Host m)
        {
            float total = 0f;
            for (int i = 0; i < Market15Host.Market15Count; i++)
                if (m.market15Shares[i] > 0)
                    total += m.market15Shares[i] * m.market15Avg[i];
            return total;
        }

        void Skills16WatchMarket(Homecoming game)
        {
            var m = Market15Host.Live;
            if (m == null || !m.market15Ready || game == null) return;
            int cash = game.StreetCash;
            float costBasis = Skills16MarketCostBasis(m);
            if (!skills16MarketInit || m.market15Seed != skills16SeenMarketSeed || m.market15Tick < skills16SeenMarketTick)
            {
                skills16PrevCash = cash;
                skills16PrevCostBasis = costBasis;
                skills16SeenMarketSerial = m.market15Serial;
                skills16SeenMarketTick = m.market15Tick;
                skills16SeenMarketDay = m.market15DayId;
                skills16SeenMarketSeed = m.market15Seed;
                skills16SeenMarketFill = m.market15FillNote;
                skills16MarketInit = true;
                return;
            }

            int dSerial = m.market15Serial - skills16SeenMarketSerial;
            if (dSerial == 0)
            {
                skills16PrevCash = cash;
                skills16PrevCostBasis = costBasis;
                return;
            }

            int dTick = m.market15Tick - skills16SeenMarketTick;
            int dDay = m.market15DayId - skills16SeenMarketDay;
            bool fillChanged = !string.Equals(m.market15FillNote, skills16SeenMarketFill, StringComparison.Ordinal);
            bool basisChanged = Mathf.Abs(costBasis - skills16PrevCostBasis) > 0.01f;
            bool tradeOrDiv = basisChanged || fillChanged || ((dSerial > dTick || dDay > 0) && game.Skills16LastPayIsMarket);
            if (tradeOrDiv)
            {
                float realized = (cash - skills16PrevCash) + (costBasis - skills16PrevCostBasis);
                if (realized >= 0.5f) Skills16RecordTradeProfit(realized);
            }

            skills16PrevCash = cash;
            skills16PrevCostBasis = costBasis;
            skills16SeenMarketSerial = m.market15Serial;
            skills16SeenMarketTick = m.market15Tick;
            skills16SeenMarketDay = m.market15DayId;
            skills16SeenMarketSeed = m.market15Seed;
            skills16SeenMarketFill = m.market15FillNote;
        }

        void Skills16RecordTradeProfit(float profitDollars)
        {
            if (profitDollars <= 0f) return;
            if (profitDollars > skills16DayBestTrade)
            {
                skills16DayBestTrade = profitDollars;
                skills16UiDirty = true;
            }
            // 1 raw point per $10 profit, capped per single trade.
            Skills16AddRaw(Skills16Trade, Mathf.Min(25f, profitDollars * 0.10f));
        }

        void Skills16WatchPhotos(Homecoming game)
        {
            int mask = game.Skills16PhotosMask;
            float until = game.Skills16ToastUntil;
            if (!skills16PhotoInit)
            {
                skills16SeenPhotosMask = mask;
                skills16SeenToastUntil = until;
                skills16PhotoInit = true;
                return;
            }
            bool newLandmark = mask != skills16SeenPhotosMask && Skills16PopCount(mask) > Skills16PopCount(skills16SeenPhotosMask);
            bool newPostcard = until > skills16SeenToastUntil + 0.05f &&
                               game.Skills16Toast != null &&
                               game.Skills16Toast.StartsWith("Postcard saved", StringComparison.Ordinal);
            if (newPostcard || newLandmark)
            {
                skills16DayPhotos++;
                skills16UiDirty = true;
                // The same view again teaches nothing.
                var here = game.Skills16Player;
                if (newLandmark || (here - skills16PhotoAt).sqrMagnitude > 60f * 60f)
                {
                    skills16PhotoAt = here;
                    Skills16AddRaw(Skills16Photo, newLandmark ? 10.5f : 4.5f);
                }
            }
            skills16SeenPhotosMask = mask;
            skills16SeenToastUntil = until;
        }

        static int Skills16PopCount(int mask)
        {
            int n = 0;
            uint u = (uint)mask;
            while (u != 0u) { n += (int)(u & 1u); u >>= 1; }
            return n;
        }

        // ------------------------------------------------------------ level-up notice
        void Skills16EnqueueNotice(int skill, int tier)
        {
            if (skills16QueueCount >= skills16QueueSkill.Length) return;
            int idx = (skills16QueueHead + skills16QueueCount) % skills16QueueSkill.Length;
            skills16QueueSkill[idx] = skill;
            skills16QueueTier[idx] = tier;
            skills16QueueCount++;
        }

        bool Skills16NoticeBlocked(Homecoming game)
        {
            if (skills16ProbeSubs) return true;
            if (game == null) return true;
            return game.Skills16SubtitlesUp || game.Skills16Aboard || Valley.Page != 0 || skills16Open || game.Skills16Clean;
        }

        void Skills16TickNotice(Homecoming game, float dt)
        {
            if (skills16NoticeCool > 0f) skills16NoticeCool = Mathf.Max(0f, skills16NoticeCool - dt);
            bool blocked = Skills16NoticeBlocked(game);
            if (skills16NoticeLeft > 0f)
            {
                if (!blocked) skills16NoticeLeft = Mathf.Max(0f, skills16NoticeLeft - dt);
                return;
            }
            if (skills16QueueCount <= 0 || skills16NoticeCool > 0f || blocked) return;

            int skill = skills16QueueSkill[skills16QueueHead];
            int tier = skills16QueueTier[skills16QueueHead];
            skills16QueueHead = (skills16QueueHead + 1) % skills16QueueSkill.Length;
            skills16QueueCount--;

            int level = Mathf.Clamp(tier * 20, 20, 100);
            skills16NoticeText = Skills16Names[skill].ToUpperInvariant() + "  " + level + "   ·   " + Skills16Titles[skill, Mathf.Clamp(tier, 0, 5)];
            skills16NoticeLeft = Skills16NoticeDuration;
            skills16NoticeCool = Skills16NoticeCooldown;
            Skills16PlayChime();
        }

        // ------------------------------------------------------------ page input
        void Skills16HandlePageKey(Homecoming game)
        {
            if (Valley.Testing && !skills16Probe) return;
            if (skills16Open)
            {
                if (game.Skills16Page == 3 || game.Skills16Tap(Key.Escape))
                {
                    if (game.Skills16Page == 3) game.Skills16Page = 0;
                    Skills16ClosePage();
                }
                else if (game.Skills16Page != 0 || game.Skills16Tap(Skills16PageKey))
                {
                    Skills16ClosePage();
                }
                return;
            }
            if (Valley.Paused || Valley.Page != 0 || game.Skills16Clean || game.Skills16Typing || game.Skills16Inspecting) return;
            if (game.Skills16PhoneUp || game.Skills16PhoneOver || game.Skills16Mask(Skills16PageKey)) return;
            var side = Side15Host.Skills16Live;
            if (side != null && side.Skills16StatsOpen) return;
            if (game.Skills16Tap(Skills16PageKey)) Skills16OpenPage();
        }

        internal void Skills16OpenPage()
        {
            if (skills16Open || skills16Game == null) return;
            skills16Open = true;
            skills16HeldClean = skills16Game.Skills16Clean;
            skills16Game.Skills16Clean = true;
            skills16UiDirty = true;
        }

        internal void Skills16ClosePage()
        {
            if (!skills16Open) return;
            skills16Open = false;
            if (skills16Game != null) skills16Game.Skills16Clean = skills16HeldClean;
            if (Skills16CanSave()) Skills16SaveNow();
        }

        // ------------------------------------------------------------ audio
        void Skills16MakeAudio()
        {
            if (Valley.Headless || skills16Probe || skills16Voice != null) return;
            const int rate = 22050;
            int n = Mathf.RoundToInt(0.24f * rate);
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float u = i / (float)(n - 1);
                float env = Mathf.Sin(Mathf.PI * u) * (1f - 0.35f * u);
                float freq = u < 0.45f ? 587.33f : 880f;
                samples[i] = Mathf.Sin(t * freq * Mathf.PI * 2f) * env * 0.25f;
            }
            skills16Chime = AudioClip.Create("skills16 level", n, 1, rate, false);
            skills16Chime.SetData(samples, 0);
            skills16Voice = gameObject.AddComponent<AudioSource>();
            skills16Voice.playOnAwake = false;
            skills16Voice.loop = false;
            skills16Voice.spatialBlend = 0f;
        }

        void Skills16PlayChime()
        {
            if (skills16Voice == null || skills16Chime == null || Valley.Muted || Valley.Headless || skills16Probe) return;
            skills16Voice.PlayOneShot(skills16Chime, 0.55f);
        }

        void Skills16DisposeAudio()
        {
            if (skills16Chime != null) { Destroy(skills16Chime); skills16Chime = null; }
            if (skills16Voice != null) { Destroy(skills16Voice); skills16Voice = null; }
        }

        // ------------------------------------------------------------ save / load
        string Skills16Serialize()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(1536);
            sb.Append("1|")
              .Append(skills16DayClock.ToString("R", inv)).Append('|')
              .Append(skills16DayIndex).Append('|');
            for (int i = 0; i < Skills16Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(skills16Val[i].ToString("0.###", inv));
            }
            sb.Append('|');
            for (int i = 0; i < Skills16Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(skills16PeakTier[i]);
            }
            sb.Append('|')
              .Append(skills16LastUsed[0].ToString("R", inv)).Append(',')
              .Append(skills16LastUsed[1].ToString("R", inv)).Append(',')
              .Append(skills16LastFade[0].ToString("R", inv)).Append(',')
              .Append(skills16LastFade[1].ToString("R", inv)).Append('|')
              .Append(skills16RoadsDriven).Append('|');
            if (skills16RoadBits != null && skills16RoadBits.Length > 0)
            {
                var raw = new byte[skills16RoadBits.Length * 4];
                Buffer.BlockCopy(skills16RoadBits, 0, raw, 0, raw.Length);
                sb.Append(Convert.ToBase64String(raw));
            }
            sb.Append('|')
              .Append(skills16DayBestCleanKm.ToString("0.###", inv)).Append(',')
              .Append(skills16DayTopMph.ToString("0.##", inv)).Append(',')
              .Append(skills16DayRideKm.ToString("0.###", inv)).Append(',')
              .Append(skills16DayFootM.ToString("0.#", inv)).Append(',')
              .Append(skills16DayBestTrade.ToString("0.##", inv)).Append(',')
              .Append(skills16DayNewStreets).Append(',')
              .Append(skills16DayPhotos).Append(',')
              .Append(skills16DayFights);
            return sb.ToString();
        }

        bool Skills16Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            var p = text.Split('|');
            if (p.Length < 8 || p[0] != "1") return false;
            var inv = CultureInfo.InvariantCulture;
            double.TryParse(p[1], NumberStyles.Float, inv, out skills16DayClock);
            int.TryParse(p[2], NumberStyles.Integer, inv, out skills16DayIndex);
            var vals = p[3].Split(',');
            for (int i = 0; i < Skills16Count && i < vals.Length; i++)
            {
                float.TryParse(vals[i], NumberStyles.Float, inv, out float v);
                skills16Val[i] = Mathf.Clamp(v, 0f, 100f);
            }
            var tiers = p[4].Split(',');
            for (int i = 0; i < Skills16Count && i < tiers.Length; i++)
            {
                byte.TryParse(tiers[i], NumberStyles.Integer, inv, out byte t);
                skills16PeakTier[i] = (byte)Mathf.Clamp(t, Skills16TierOf(skills16Val[i]), 5);
            }
            var dec = p[5].Split(',');
            if (dec.Length >= 4)
            {
                double.TryParse(dec[0], NumberStyles.Float, inv, out skills16LastUsed[0]);
                double.TryParse(dec[1], NumberStyles.Float, inv, out skills16LastUsed[1]);
                double.TryParse(dec[2], NumberStyles.Float, inv, out skills16LastFade[0]);
                double.TryParse(dec[3], NumberStyles.Float, inv, out skills16LastFade[1]);
            }
            if (skills16RoadBits != null)
            {
                Array.Clear(skills16RoadBits, 0, skills16RoadBits.Length);
                if (!string.IsNullOrEmpty(p[7]))
                {
                    var raw = Convert.FromBase64String(p[7]);
                    int copy = Mathf.Min(raw.Length, skills16RoadBits.Length * 4);
                    Buffer.BlockCopy(raw, 0, skills16RoadBits, 0, copy);
                }
                skills16RoadsDriven = Skills16CountRoadBits();
            }
            if (p.Length > 8)
            {
                var d = p[8].Split(',');
                if (d.Length >= 8)
                {
                    float.TryParse(d[0], NumberStyles.Float, inv, out skills16DayBestCleanKm);
                    float.TryParse(d[1], NumberStyles.Float, inv, out skills16DayTopMph);
                    float.TryParse(d[2], NumberStyles.Float, inv, out skills16DayRideKm);
                    float.TryParse(d[3], NumberStyles.Float, inv, out skills16DayFootM);
                    float.TryParse(d[4], NumberStyles.Float, inv, out skills16DayBestTrade);
                    int.TryParse(d[5], NumberStyles.Integer, inv, out skills16DayNewStreets);
                    int.TryParse(d[6], NumberStyles.Integer, inv, out skills16DayPhotos);
                    int.TryParse(d[7], NumberStyles.Integer, inv, out skills16DayFights);
                }
            }
            skills16UiDirty = true;
            return true;
        }

        int Skills16CountRoadBits()
        {
            if (skills16RoadBits == null) return 0;
            int total = 0;
            for (int i = 0; i < skills16RoadBits.Length; i++)
            {
                uint x = skills16RoadBits[i];
                while (x != 0u) { x &= x - 1u; total++; }
            }
            return total;
        }

        void Skills16SaveNow()
        {
            if (!Skills16CanSave()) return;
            try
            {
                PlayerPrefs.SetString(Skills16SaveKey, Skills16Serialize());
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning("AMHERST skills save skipped: " + e.Message);
            }
        }

        void Skills16Load()
        {
            if (!PlayerPrefs.HasKey(Skills16SaveKey)) return;
            try { Skills16Deserialize(PlayerPrefs.GetString(Skills16SaveKey, "")); }
            catch (Exception e) { Debug.LogWarning("AMHERST skills save unreadable: " + e.Message); }
        }

        // ------------------------------------------------------------ self-test probe (-skills16Probe)
        void Skills16RunProbe(Homecoming game)
        {
            int fails = 0;
            void Check(bool ok, string what, string nums)
            {
                if (ok) Debug.Log("PROBE PASS " + what);
                else { fails++; Debug.Log("PROBE FAIL " + what + " " + nums); }
            }

            // 1. Baseline: every effect property is strictly 1 at skill 0.
            Skills16ResetData();
            bool baseOk = Mathf.Abs(SprintBoost - 1f) < 1e-5f &&
                          Mathf.Abs(PunchBoost - 1f) < 1e-5f &&
                          Mathf.Abs(MarketFee - 1f) < 1e-5f &&
                          Mathf.Abs(FareBonus - 1f) < 1e-5f &&
                          Mathf.Abs(RepairDiscount - 1f) < 1e-5f &&
                          Mathf.Abs(PhotoPay - 1f) < 1e-5f &&
                          Mathf.Abs(ShopDiscount - 1f) < 1e-5f &&
                          Mathf.Abs(SteerHelp - 1f) < 1e-5f;
            Check(baseOk, "effects at zero equal 1",
                SprintBoost.ToString("F3", CultureInfo.InvariantCulture) + " " + SteerHelp.ToString("F3", CultureInfo.InvariantCulture));

            // 2. Growth slows down toward 100.
            Skills16AddRaw(Skills16Driving, 10f);
            float gainLow = skills16Val[Skills16Driving];
            skills16Val[Skills16Driving] = 80f;
            Skills16AddRaw(Skills16Driving, 10f);
            float gainHigh = skills16Val[Skills16Driving] - 80f;
            Check(gainLow > 5f && gainHigh > 0.5f && gainHigh < gainLow * 0.45f, "growth slows toward 100",
                gainLow.ToString("F2", CultureInfo.InvariantCulture) + " " + gainHigh.ToString("F2", CultureInfo.InvariantCulture));

            // 3. All 8 skills grow and move their effects in the right direction.
            Skills16ResetData();
            Skills16AddRaw(Skills16Driving, 18f);
            Skills16AddRideMetres(2000f);
            Skills16AddRaw(Skills16Stamina, 24f);
            Skills16AddRaw(Skills16Strength, 24f);
            Skills16AddRaw(Skills16Style, 24f);
            Skills16RecordTradeProfit(200f);
            Skills16AddRaw(Skills16Photo, 24f);
            bool r1 = Skills16TouchRoad(1);
            bool r2 = Skills16TouchRoad(2);
            bool r1Dup = Skills16TouchRoad(1);
            bool allMoved = SteerHelp > 1.01f && RepairDiscount < 0.99f && SprintBoost > 1.01f &&
                            PunchBoost > 1.01f && ShopDiscount < 0.99f && MarketFee < 0.99f &&
                            PhotoPay > 1.01f && FareBonus > 1.001f;
            Check(allMoved && r1 && r2 && !r1Dup && skills16RoadsDriven == 2, "eight skills and road bitset",
                skills16RoadsDriven + " " + FareBonus.ToString("F3", CultureInfo.InvariantCulture));

            // 4. Stamina & strength fade after 3 idle game days; other skills stay put.
            Skills16ResetData();
            skills16DayClock = 1.0;
            skills16Val[Skills16Stamina] = 40f;
            skills16Val[Skills16Strength] = 40f;
            skills16Val[Skills16Driving] = 40f;
            skills16LastUsed[0] = skills16LastFade[0] = 1.0;
            skills16LastUsed[1] = skills16LastFade[1] = 1.0;
            skills16DayClock = 3.5;
            Skills16TickDecay();
            bool noEarlyFade = Mathf.Abs(skills16Val[Skills16Stamina] - 40f) < 1e-4f &&
                               Mathf.Abs(skills16Val[Skills16Strength] - 40f) < 1e-4f;
            skills16DayClock = 5.5;
            Skills16TickDecay();
            bool fadedAfter3 = skills16Val[Skills16Stamina] < 39f && skills16Val[Skills16Strength] < 39f &&
                               Mathf.Abs(skills16Val[Skills16Driving] - 40f) < 1e-4f;
            Check(noEarlyFade && fadedAfter3, "three day fade stamina and strength",
                skills16Val[Skills16Stamina].ToString("F2", CultureInfo.InvariantCulture) + " " + skills16Val[Skills16Driving].ToString("F2", CultureInfo.InvariantCulture));

            // 5. Subtitle suppression and 30-second notice cooldown.
            Skills16ResetData();
            skills16ProbeSubs = true;
            Skills16AddRaw(Skills16Driving, 28f);   // crosses 20
            Skills16AddRaw(Skills16Stamina, 28f);   // crosses 20
            Skills16TickNotice(game, 0.5f);
            bool heldForSubs = skills16NoticeLeft <= 0f && skills16QueueCount >= 2;
            skills16ProbeSubs = false;
            Skills16TickNotice(game, 0.1f);
            bool firstShown = skills16NoticeLeft > 0f && skills16NoticeText.IndexOf("Kerb Whisperer", StringComparison.Ordinal) >= 0;
            // Let first banner finish, still inside 30s cooldown: second must wait.
            Skills16TickNotice(game, 5f);
            Skills16TickNotice(game, 10f);
            bool throttled = skills16NoticeLeft <= 0f && skills16QueueCount >= 1;
            // After remaining cooldown passes: second appears.
            Skills16TickNotice(game, 20f);
            bool secondShown = skills16NoticeLeft > 0f && skills16NoticeText.IndexOf("Bus-Chasing Amateur", StringComparison.Ordinal) >= 0;
            Check(heldForSubs && firstShown && throttled && secondShown, "notice subtitle guard and 30s rate limit",
                (heldForSubs ? 1 : 0) + " " + (firstShown ? 1 : 0) + " " + (throttled ? 1 : 0) + " " + (secondShown ? 1 : 0));

            // 6. Page content and open/close cleanFrame hygiene.
            bool cleanBefore = game.Skills16Clean;
            Skills16OpenPage();
            Skills16RefreshPageText();
            bool pageOk = skills16Open && game.Skills16Clean &&
                          !string.IsNullOrEmpty(skills16RowTitle[0]) &&
                          !string.IsNullOrEmpty(skills16GoalTitle) &&
                          !string.IsNullOrEmpty(skills16BestLines[0]);
            Skills16ClosePage();
            bool closedClean = !skills16Open && game.Skills16Clean == cleanBefore;
            Check(pageOk && closedClean, "skills page open close and layout strings",
                (pageOk ? 1 : 0) + " " + (closedClean ? 1 : 0));

            // 7. Round-trip save serialization and no PlayerPrefs write in testing.
            Skills16TouchRoad(7);
            Skills16TouchRoad(42);
            string packed = Skills16Serialize();
            float expectDrive = skills16Val[Skills16Driving];
            Skills16ResetData();
            bool loaded = Skills16Deserialize(packed);
            bool roundTrip = loaded && Mathf.Abs(skills16Val[Skills16Driving] - expectDrive) < 0.01f &&
                             skills16RoadsDriven == 2 && !Skills16TouchRoad(42);
            Check(roundTrip, "save round trip and road bitset",
                skills16RoadsDriven + " " + skills16Val[Skills16Driving].ToString("F1", CultureInfo.InvariantCulture));

            if (Valley.Testing)
            {
                string prev = PlayerPrefs.HasKey(Skills16SaveKey) ? PlayerPrefs.GetString(Skills16SaveKey) : null;
                Skills16SaveNow();
                string after = PlayerPrefs.HasKey(Skills16SaveKey) ? PlayerPrefs.GetString(Skills16SaveKey) : null;
                Check(prev == after, "no save while testing", (prev == null ? 0 : 1) + " " + (after == null ? 0 : 1));
            }
            else Check(true, "save allowed outside testing", "0 0");

            // 8. Page key is free (not Key.L which controls car headlights).
            Check(Skills16PageKey != Key.L && Skills16PageKey == Key.Digit0,
                "page key is free key Digit0", Skills16PageKey + " 0");

            // 9. Running people over in a car never counts as a fight won.
            bool runOverOk = game.Skills16ProbeRunOverCheck(out int driveWins, out int exitWins, out int footWins);
            Check(runOverOk, "car run-over ignored for fights won",
                driveWins + " " + exitWins + " " + footWins);

            // 10. Fault never clears loaded progress and blocks all further saves.
            Skills16ResetData();
            skills16Val[Skills16Driving] = 37f;
            skills16Ready = true;
            skills16Active = true;
            skills16Fault = false;
            skills16ProbingFault = true;
            Skills16Fail(new InvalidOperationException("probe fault"));
            skills16ProbingFault = false;
            bool faultBlocksSave = skills16Fault && !skills16Ready && !skills16Active && !Skills16CanSave(true);
            bool faultKeepsLoaded = Mathf.Abs(skills16Val[Skills16Driving] - 37f) < 1e-4f && Mathf.Abs(SteerHelp - 1f) < 1e-5f;
            Check(faultBlocksSave && faultKeepsLoaded, "fault preserves loaded skills and blocks save",
                (faultBlocksSave ? 1 : 0) + " " + skills16Val[Skills16Driving].ToString("F1", CultureInfo.InvariantCulture));
            skills16Fault = false;
            skills16Ready = true;
            skills16Active = true;

            // 11. Static values do not leak across reset or new game.
            skills16Val[Skills16Driving] = 64f;
            skills16Active = true;
            Skills16Start(game);
            bool newGameClean = Mathf.Abs(skills16Val[Skills16Driving]) < 1e-5f && Mathf.Abs(SteerHelp - 1f) < 1e-5f;
            skills16Val[Skills16Style] = 50f;
            Skills16ResetStatics();
            bool staticsClean = Mathf.Abs(skills16Val[Skills16Style]) < 1e-5f && !skills16Active && skills16Live == null;
            skills16Live = this;
            skills16Active = true;
            skills16Ready = true;
            Check(newGameClean && staticsClean, "no static leak across reset or new game",
                (newGameClean ? 1 : 0) + " " + (staticsClean ? 1 : 0));

            // 12. Skipping the clock forward does not count as idle days; played time does.
            Skills16ResetData();
            skills16DayClock = 1.0;
            skills16Val[Skills16Stamina] = 40f;
            skills16Val[Skills16Strength] = 40f;
            skills16LastUsed[0] = skills16LastFade[0] = 1.0;
            skills16LastUsed[1] = skills16LastFade[1] = 1.0;
            for (int s = 0; s < 10; s++)
            {
                Skills16AdvanceClock(0f);
                Skills16TickDecay();
            }
            bool skipNoFade = Math.Abs(skills16DayClock - 1.0) < 1e-6 &&
                              Mathf.Abs(skills16Val[Skills16Stamina] - 40f) < 1e-4f &&
                              Mathf.Abs(skills16Val[Skills16Strength] - 40f) < 1e-4f;
            Skills16AdvanceClock((float)(4.0 * Skills16DaySeconds));
            Skills16TickDecay();
            bool playedFade = skills16DayClock >= 4.99 &&
                              skills16Val[Skills16Stamina] < 39f &&
                              skills16Val[Skills16Strength] < 39f;
            Check(skipNoFade && playedFade, "clock skip does not count as idle days",
                skills16DayClock.ToString("F2", CultureInfo.InvariantCulture) + " " + skills16Val[Skills16Stamina].ToString("F2", CultureInfo.InvariantCulture));

            // 13. Buying and selling at a profit between two observations earns trade skill.
            Skills16ResetData();
            var mkt = Market15Host.Live;
            if (mkt != null && mkt.market15Ready)
            {
                int needCash = 5000 - game.StreetCash;
                if (needCash > 0) game.StreetPay(needCash, "probe");
                skills16MarketInit = false;
                Skills16WatchMarket(game);
                float oldPx = mkt.market15Price[0];
                bool bought = mkt.Market15Buy(game, 0, 5, out _);
                mkt.market15Price[0] = oldPx * 1.5f;
                bool sold = mkt.Market15Sell(game, 0, 5, out _);
                mkt.market15Price[0] = oldPx;
                Skills16WatchMarket(game);
                bool tradeOk = bought && sold && skills16Val[Skills16Trade] > 0.5f && skills16DayBestTrade > 10f;
                Check(tradeOk, "round-trip buy and sell profit between polls",
                    skills16Val[Skills16Trade].ToString("F2", CultureInfo.InvariantCulture) + " " + skills16DayBestTrade.ToString("F1", CultureInfo.InvariantCulture));
            }
            else Check(false, "round-trip buy and sell profit between polls", "0 0");

            Check(fails == 0, "skills16", fails + " 0");
            Application.Quit();
        }
    }
}
