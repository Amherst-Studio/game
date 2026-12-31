using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Amherst.Activities;
using static Amherst.WorldData;

// Ambient street chatter for Amherst pedestrians. Reads Assets/StreamingAssets/Activities/talk.json
// once off the main thread, picks a contextual line for a nearby visible pedestrian, shows a
// dark rounded speech bubble above their head on the 1280x720 virtual canvas, and gently turns
// their head toward the player via CastRig.head when a pooled rig is active.
// Self-test: -talk16Probe (with -amherstTest -detail).
namespace Amherst
{
    internal enum Talk16Category
    {
        Calm = 0,
        Hurry = 1,
        Rain = 2,
        Night = 3,
        Bumped = 4,
        CarNear = 5,
        Wanted = 6,
        Student = 7,
        Farmer = 8
    }

    internal struct Talk16FolkInfo
    {
        public int slot, id;
        public Vector2 map, vel;
        public Vector3 head;
        public float speed, pace, bump, flinch;
        public bool jogger, sitting;
    }

    public sealed partial class Homecoming
    {
        internal bool Talk16Alive => ready && data != null && town != null;
        internal bool Talk16Clean => cleanFrame;
        internal bool Talk16Inspecting => inspecting;
        internal bool Talk16Typing => typing;
        internal bool Talk16PhoneUp => up14 || lift14 > 0.01f;
        internal bool Talk16Aboard => aboard14;
        internal bool Talk16PhoneSpeaking => sayTime14 < sayLong14;
        internal bool Talk16BannerUp => banner14 != null && bannerTime14 <= 6.2f;
        internal bool Talk16ToastUp => Time.unscaledTime < toastUntil;
        internal bool Talk16MissionRunning => missions13 != null && missions13.State == Activities.State.Running;
        internal bool Talk16MissionBlocking =>
            missions13SaidLeft > 0f
            || missions13Offer >= 0
            || missions13DoneUp
            || (missions13 != null && (missions13.Question != null || missions13.State == Activities.State.Stopped));
        internal bool Talk16OutcomeActive => street13Outcome != 0;
        internal float Talk16Speed => speed;
        internal float Talk16Pace => pace;
        internal Vector2 Talk16Player => player;
        internal int Talk16FolkCount => folkReady && folks != null ? folks.Length : 0;

        internal bool Talk16ReadFolk(int slot, out Talk16FolkInfo info)
        {
            info = default;
            if (!folkReady || folks == null || slot < 0 || slot >= folks.Length) return false;
            var f = folks[slot];
            if (!f.alive || f.rag != null || f.life21 != 0) return false;
            Vector3 head;
            if (f.near >= 0 && folkPool != null && f.near < folkPool.Length && folkPool[f.near] != null && folkPool[f.near].head != null)
                head = folkPool[f.near].head.position + Vector3.up * 0.34f;
            else
                head = data.World(f.map, f.lift + (f.state == FolkState.Sitting ? 1.46f : 1.88f) * f.scale);
            info = new Talk16FolkInfo
            {
                slot = slot,
                id = f.id,
                map = f.map,
                vel = f.vel,
                head = head,
                speed = f.speed,
                pace = f.pace,
                bump = f.bump,
                flinch = f.flinch,
                jogger = f.jogger,
                sitting = f.state == FolkState.Sitting
            };
            return true;
        }

        internal bool Talk16ReadHead(int slot, int folkId, out Vector3 head, out Vector2 map)
        {
            head = default;
            map = default;
            if (!folkReady || folks == null || slot < 0 || slot >= folks.Length) return false;
            var f = folks[slot];
            if (!f.alive || f.id != folkId || f.rag != null) return false;
            map = f.map;
            if (f.near >= 0 && folkPool != null && f.near < folkPool.Length && folkPool[f.near] != null && folkPool[f.near].head != null)
                head = folkPool[f.near].head.position + Vector3.up * 0.34f;
            else
                head = data.World(f.map, f.lift + (f.state == FolkState.Sitting ? 1.46f : 1.88f) * f.scale);
            return true;
        }

        // Gently turns the speaker's head toward the player using the existing CastRig.head bone.
        // Compensates for the glance Folk9Near / FolkPose already applies within 5 m on foot.
        internal bool Talk16TurnHead(int slot, int folkId, float blend)
        {
            if (blend <= 0.01f || !folkReady || folks == null || folkPool == null || slot < 0 || slot >= folks.Length) return false;
            var f = folks[slot];
            if (!f.alive || f.id != folkId || f.near < 0 || f.near >= folkPool.Length || f.rag != null) return false;
            if (f.life21 != 0) return false;
            if (f.state == FolkState.Waiting || f.act == Doing.Phone) return false;
            var rig = folkPool[f.near];
            if (rig == null || rig.head == null) return false;
            Vector2 toPlayer = player - f.map;
            if (toPlayer.sqrMagnitude < 0.01f) return false;
            float toDeg = Angle(f.heading, Heading(toPlayer)) * Mathf.Rad2Deg;
            float wantDeg = Mathf.Clamp(toDeg, -55f, 55f) * blend;
            float alreadyDeg = 0f;
            if (walking && toPlayer.sqrMagnitude < 25f && f.state != FolkState.Sitting)
            {
                if (Mathf.Abs(toDeg) < 70f) alreadyDeg = toDeg * 0.7f;

            }
            if (Life21On) alreadyDeg = f.life21Yaw;
            float extra = wantDeg - alreadyDeg;
            if (Mathf.Abs(extra) > 0.5f)
                rig.head.rotation = Quaternion.AngleAxis(extra, Vector3.up) * rig.head.rotation;
            return true;
        }
    }

    [DefaultExecutionOrder(85)]
    public sealed partial class Talk16Host : MonoBehaviour
    {
        internal const int Talk16Categories = 9;
        internal const int Talk16MaxLineChars = 46;
        const int Talk16RepeatGap = 40;
        const float Talk16PersonCooldown = 60f;
        const float Talk16ScanPeriod = 0.2f; // 5 times per second
        const float Talk16MaxDriveSpeed = 20f;
        const float Talk16CarNearSpeed = 8f;
        const float Talk16CarNearDist = 3f;
        const float Talk16NearRange = 9f;
        const float Talk16WantedRange = 14f;
        const float Talk16InterruptAfter = 2f;
        const float Talk16OrdinaryMin = 14f;
        const float Talk16OrdinaryMax = 30f;
        const float Talk16WantedMin = 7f;
        const float Talk16WantedMax = 13f;
        const int Talk16MemoryCap = 128;

        internal static readonly string[] Talk16CategoryNames =
        {
            "calm", "hurry", "rain", "night", "bumped", "carnear", "wanted", "student", "farmer"
        };

        static readonly Vector2 Talk16SouthFarmCenter = new Vector2(900f, 5200f);
        static readonly Vector2 Talk16HampshireCenter = new Vector2(-1262f, 7128f);

        internal static Talk16Host Instance { get; private set; }

        sealed class Talk16Line
        {
            public string raw;
            public string wrapped;
            public float duration;
        }

        sealed class Talk16Pack
        {
            public string fault;
            public Talk16Line[][] lines;
        }

        Homecoming talk16Game;
        Task<Talk16Pack> talk16Load;
        Talk16Line[][] talk16Lines;
        int[,] talk16LastLine;
        readonly int[] talk16CatCount = new int[Talk16Categories];
        readonly int[] talk16MemId = new int[Talk16MemoryCap];
        readonly float[] talk16MemTime = new float[Talk16MemoryCap];
        int talk16MemCursor;

        bool talk16ProbeMode;
        bool talk16Loaded;
        bool talk16Failed;
        bool talk16Ready;
        bool talk16Logged;
        string talk16Fault;

        uint talk16Rng;
        float talk16ScanTimer;
        float talk16OrdinaryWait;
        float talk16WantedWait;
        int talk16PrevStars;
        Vector2 talk16PrevScanPos;
        bool talk16HasScanPos;
        Vector2 talk16LastWatchMap = new Vector2(1e9f, 1e9f);

        // Single active speech bubble (never two at once).
        bool talk16Active;
        int talk16SpeakerSlot = -1;
        int talk16SpeakerId;
        Talk16Category talk16ActiveCat;
        bool talk16ActiveUrgent;
        string talk16ActiveRaw = "";
        string talk16ActiveWrapped = "";
        float talk16Elapsed;
        float talk16Duration;
        float talk16Alpha;
        Vector3 talk16HeadWorld;
        int talk16BubbleSerial;
        int talk16TotalSpoken;
        int talk16HeadTurnFrame = -1;

        // Cached picture and sizes (zero per-frame allocations).
        Texture2D talk16TailTex;
        int talk16MeasureSerial = -1;
        int talk16MeasureSize = -1;
        float talk16MeasuredW;
        float talk16MeasuredH;
        readonly Rect[] talk16KeepOut = new Rect[8];

        // Diagnostic snapshot read by Talk16Probe.
        internal bool LoadFinished => talk16Loaded || talk16Failed;
        internal bool Failed => talk16Failed;
        internal bool Ready => talk16Ready;
        internal string FaultReason => talk16Fault;
        internal bool Active => talk16Active;
        internal int ActiveSpeakerCount => talk16Active ? 1 : 0;
        internal int ActiveSpeakerId => talk16Active ? talk16SpeakerId : -1;
        internal Talk16Category ActiveCategory => talk16ActiveCat;
        internal float ActiveElapsed => talk16Elapsed;
        internal float ActiveAlpha => talk16Alpha;
        internal Vector3 ActiveHeadWorld => talk16HeadWorld;
        internal int TotalSpoken => talk16TotalSpoken;
        internal int LastDrawnFrame { get; private set; } = -1;
        internal Rect LastDrawnRect { get; private set; }
        internal float LastCanvasW { get; private set; } = 1280f;
        internal float LastCanvasH { get; private set; } = 720f;
        internal bool LastOverlappedHud { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Talk16Boot()
        {
            if (Instance != null) return;
            bool probe = Valley.Probe("-talk16Probe");
            var go = new GameObject("Talk16");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<Talk16Host>();
            Instance.talk16ProbeMode = probe;
        }

        void Awake()
        {
            talk16Rng = Valley.Testing ? 16001u : (uint)Environment.TickCount ^ 0x5A1716u;
            if (talk16Rng == 0u) talk16Rng = 16001u;
            Hud.Paint += Talk16Paint;
            if (!Valley.Headless) talk16TailTex = Talk16MakeTail();
            string path = Path.Combine(Application.streamingAssetsPath, "Activities", "talk.json");
            talk16Load = Task.Run(() => Talk16Read(path));
        }

        void OnDestroy()
        {
            Hud.Paint -= Talk16Paint;
            if (talk16TailTex != null)
            {
                Destroy(talk16TailTex);
                talk16TailTex = null;
            }
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            TalkUpdate22();
            if (talk16Failed) return;
            try
            {
                if (!talk16Loaded)
                {
                    if (!Talk16PollLoad()) return;
                }
                var game = Homecoming.Game;
                if (game == null || !game.Talk16Alive)
                {
                    if (talk16Ready) Talk16ResetLocal(true);
                    talk16Game = null;
                    return;
                }
                if (talk16Game != game)
                {
                    talk16Game = game;
                    talk16Ready = false;
                }
                if (!talk16Ready)
                {
                    Talk16Start();
                    return;
                }
                if (!talk16ProbeMode && Valley.Failed("talk")) return;
                Talk16Tick(game);
            }
            catch (Exception e)
            {
                Talk16Fail(e.GetType().Name + ": " + e.Message, e);
            }
        }

        void LateUpdate()
        {
            if (talk16Failed || !talk16Ready || talk16Game == null || !talk16Active) return;
            if (!talk16ProbeMode && Valley.Failed("talk")) return;
            if (Talk16TooFast(talk16Game) || Talk16Suppressed(talk16Game)) return;
            if (talk16SpeakerSlot < 0) return;       // Talk23: its head stands still
            try
            {
                if (!talk16Game.Talk16ReadHead(talk16SpeakerSlot, talk16SpeakerId, out Vector3 head, out _))
                {
                    Talk16ClearBubble();
                    return;
                }
                talk16HeadWorld = head;
                if (!Valley.Headless && Valley.Frame != talk16HeadTurnFrame)
                {
                    talk16HeadTurnFrame = Valley.Frame;
                    talk16Game.Talk16TurnHead(talk16SpeakerSlot, talk16SpeakerId, talk16Alpha);
                }
            }
            catch (Exception e)
            {
                Talk16Fail(e.GetType().Name + ": " + e.Message, e);
            }
        }

        void Talk16Paint()
        {
            if (TalkGui22()) return;
            if (talk16Failed || !talk16Ready || !talk16Active || talk16Game == null) return;
            if (!talk16ProbeMode && Valley.Failed("talk")) return;
            if (talk16Alpha <= 0.005f || Talk16TooFast(talk16Game) || Talk16Suppressed(talk16Game)) return;
            try
            {
                Talk16DrawBubble(talk16Game,talk16HeadWorld,talk16ActiveWrapped,talk16Alpha);
            }
            catch (Exception e)
            {
                Talk16Fail(e.GetType().Name + ": " + e.Message, e);
            }
        }

        // ------------------------------------------------------------ loading
        bool Talk16PollLoad()
        {
            if (talk16Load == null || !talk16Load.IsCompleted) return false;
            if (talk16Load.IsFaulted)
            {
                var ex = talk16Load.Exception != null ? talk16Load.Exception.GetBaseException() : null;
                Talk16Fail(ex != null ? ex.Message : "load fault", null);
                return false;
            }
            var pack = talk16Load.Result;
            talk16Load = null;
            if (pack == null || pack.fault != null || pack.lines == null)
            {
                Talk16Fail(pack != null && pack.fault != null ? pack.fault : "empty talk data", null);
                return false;
            }
            talk16Lines = pack.lines;
            int maxLen = 0;
            for (int c = 0; c < Talk16Categories; c++)
                if (talk16Lines[c].Length > maxLen) maxLen = talk16Lines[c].Length;
            talk16LastLine = new int[Talk16Categories, maxLen];
            Talk16ResetHistory();
            talk16Loaded = true;
            return true;
        }

        void Talk16Start()
        {
            Talk16ResetLocal(true);
            talk16Ready = true;
            if (!talk16Logged)
            {
                talk16Logged = true;
                int total = 0;
                for (int c = 0; c < Talk16Categories; c++) total += talk16Lines[c].Length;
                Debug.Log("AMHERST talk ready: " + Talk16Categories + " categories, " + total + " lines");
            }
        }

        void Talk16Fail(string reason, Exception ex)
        {
            if (talk16Failed) return;
            talk16Failed = true;
            talk16Fault = reason ?? "unknown";
            Talk16ClearBubble();
            Valley.Disable("talk", talk16Fault);
            if (ex != null) Debug.LogException(ex);
        }

        static Talk16Pack Talk16Read(string path)
        {
            var pack = new Talk16Pack();
            try
            {
                if (!File.Exists(path))
                {
                    pack.fault = "missing talk.json";
                    return pack;
                }
                string raw = File.ReadAllText(path, Encoding.UTF8);
                var root = Json.Read(raw, "talk.json");
                if (root == null || root.Map == null)
                {
                    pack.fault = "talk.json root is not an object";
                    return pack;
                }
                var all = new Talk16Line[Talk16Categories][];
                for (int c = 0; c < Talk16Categories; c++)
                {
                    string key = Talk16CategoryNames[c];
                    if (!root.Map.TryGetValue(key, out var arr) || arr == null || arr.List == null || arr.List.Count == 0)
                    {
                        pack.fault = "talk.json missing or empty category \"" + key + "\"";
                        return pack;
                    }
                    int count = arr.List.Count;
                    var list = new Talk16Line[count];
                    for (int i = 0; i < count; i++)
                    {
                        var item = arr.List[i];
                        if (item == null || string.IsNullOrEmpty(item.Text))
                        {
                            pack.fault = "talk.json invalid line at " + key + "[" + i + "]";
                            return pack;
                        }
                        string text = item.Text.Trim();
                        if (text.Length == 0)
                        {
                            pack.fault = "talk.json blank line at " + key + "[" + i + "]";
                            return pack;
                        }
                        list[i] = new Talk16Line
                        {
                            raw = text,
                            wrapped = Talk16Wrap(text, Talk16MaxLineChars),
                            duration = Talk16DurationFor(text.Length)
                        };
                    }
                    all[c] = list;
                }
                pack.lines = all;
            }
            catch (BookError be)
            {
                pack.fault = be.Message;
            }
            catch (Exception e)
            {
                pack.fault = e.GetType().Name + ": " + e.Message;
            }
            return pack;
        }

        static float Talk16DurationFor(int length)
        {
            return Mathf.Clamp(2.5f + (length - 25) * (2.0f / 55f), 2.5f, 4.5f);
        }

        // Wraps at spaces to at most maxCols characters per line, preferring balanced 2-line breaks
        // and never splitting a word.
        internal static string Talk16Wrap(string text, int maxCols)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxCols) return text ?? "";
            int n = text.Length;
            int bestSplit = -1;
            int bestDiff = int.MaxValue;
            int limit = Mathf.Min(maxCols, n - 1);
            for (int i = 1; i <= limit; i++)
            {
                if (text[i] != ' ') continue;
                int rightLen = n - i - 1;
                if (rightLen <= 0 || rightLen > maxCols) continue;
                int diff = Mathf.Abs(i - rightLen);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestSplit = i;
                }
            }
            if (bestSplit > 0)
                return text.Substring(0, bestSplit) + "\n" + text.Substring(bestSplit + 1);

            // Greedy word wrap fallback for lines longer than 2 * maxCols; never cuts a word.
            var sb = new StringBuilder(n + 4);
            int pos = 0, lineLen = 0;
            while (pos < n)
            {
                while (pos < n && text[pos] == ' ') pos++;
                if (pos >= n) break;
                int start = pos;
                while (pos < n && text[pos] != ' ') pos++;
                int wlen = pos - start;
                if (lineLen == 0)
                {
                    sb.Append(text, start, wlen);
                    lineLen = wlen;
                }
                else if (lineLen + 1 + wlen <= maxCols)
                {
                    sb.Append(' ');
                    sb.Append(text, start, wlen);
                    lineLen += 1 + wlen;
                }
                else
                {
                    sb.Append('\n');
                    sb.Append(text, start, wlen);
                    lineLen = wlen;
                }
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------ state & timers
        internal int LineCount(int cat)
        {
            if (talk16Lines == null || cat < 0 || cat >= Talk16Categories || talk16Lines[cat] == null) return 0;
            return talk16Lines[cat].Length;
        }

        internal void ResetHistory()
        {
            Talk16ResetHistory();
        }

        void Talk16ResetHistory()
        {
            if (talk16LastLine == null) return;
            int cols = talk16LastLine.GetLength(1);
            for (int c = 0; c < Talk16Categories; c++)
            {
                talk16CatCount[c] = 0;
                for (int i = 0; i < cols; i++) talk16LastLine[c, i] = -1000;
            }
        }

        internal void ResetState()
        {
            Talk16ResetLocal(true);
        }

        // Used only by Talk16Probe while paused to verify pause genuinely blocks an eligible speaker.
        internal void PrimeOrdinaryForPauseTest()
        {
            talk16OrdinaryWait = 0f;
            talk16ScanTimer = 0f;
        }

        void Talk16ResetLocal(bool clearMemory)
        {
            Talk16ClearBubble();
            talk16ScanTimer = 0f;
            talk16OrdinaryWait = Talk16NextRange(Talk16OrdinaryMin, Talk16OrdinaryMax);
            talk16WantedWait = 0f;
            talk16HasScanPos = false;
            talk16LastWatchMap = new Vector2(1e9f, 1e9f);
            talk16PrevStars = talk16Game != null ? talk16Game.StreetStars : 0;
            if (clearMemory)
            {
                Array.Clear(talk16MemId, 0, talk16MemId.Length);
                Array.Clear(talk16MemTime, 0, talk16MemTime.Length);
                talk16MemCursor = 0;
            }
        }

        void Talk16ClearBubble()
        {
            if (talk16Active) talk16Game?.Face127Stop(talk16ActiveRaw);
            talk16Active = false;
            talk16SpeakerSlot = -1;
            talk16SpeakerId = 0;
            talk16ActiveUrgent = false;
            talk16ActiveRaw = "";
            talk16ActiveWrapped = "";
            talk16Elapsed = 0f;
            talk16Duration = 0f;
            talk16Alpha = 0f;
        }

        static bool Talk16TooFast(Homecoming game)
        {
            if (Valley.OnFoot) return false;
            return Mathf.Abs(game.Talk16Speed) > Talk16MaxDriveSpeed || Valley.Speed > Talk16MaxDriveSpeed;
        }

        static bool Talk16Suppressed(Homecoming game)
        {
            if (Valley.Paused || Valley.Page != 0) return true;
            if (game.Talk16Clean || game.Talk16Inspecting || game.Talk16Typing) return true;
            if (game.Talk16PhoneUp || game.Talk16PhoneSpeaking || game.Talk16Aboard) return true;
            if (game.QuestOn84 || game.Talk16MissionBlocking || game.Talk16OutcomeActive) return true;
            return false;
        }

        // ------------------------------------------------------------ simulation
        void Talk16Tick(Homecoming game)
        {
            // Nothing at all while driving faster than 20 m/s.
            if (Talk16TooFast(game))
            {
                if (talk16Active) Talk16ClearBubble();
                talk16HasScanPos = false;
                return;
            }

            // Detect teleports and reset local state & per-person memory.
            Vector2 playerMap = game.Talk16Player;
            if (talk16LastWatchMap.x < 1e8f && (playerMap - talk16LastWatchMap).sqrMagnitude > 60f * 60f)
                Talk16ResetLocal(true);
            talk16LastWatchMap = playerMap;

            if (Talk16Suppressed(game))
            {
                talk16HasScanPos = false;
                return;
            }

            float dt = Valley.Dt;
            if (dt <= 0f) return;

            if (game.Burnout20TakeCheer()) Talk16Cheer(game);

            int stars = game.StreetStars;
            if (stars > 0 && talk16PrevStars == 0) talk16WantedWait = 0f;
            talk16PrevStars = stars;

            if (talk16OrdinaryWait > 0f) talk16OrdinaryWait -= dt;
            if (talk16WantedWait > 0f) talk16WantedWait -= dt;

            // Advance active bubble.
            if (talk16Active)
            {
                talk16Elapsed += dt;
                if (talk16Elapsed >= talk16Duration || game.Heat21Dialling(talk16SpeakerId) || talk16SpeakerSlot >= 0 && !game.Talk16ReadHead(talk16SpeakerSlot, talk16SpeakerId, out talk16HeadWorld, out _))
                {
                    Talk16ClearBubble();
                }
                else
                {
                    float fi = Mathf.Clamp01(talk16Elapsed / 0.22f);
                    float fo = Mathf.Clamp01((talk16Duration - talk16Elapsed) / 0.35f);
                    talk16Alpha = fi * fi * (3f - 2f * fi) * fo * fo * (3f - 2f * fo);
                }
            }

            // Talk22 owns ambient choices. Explicit Life21 lines still advance.
            if (owner22!=null) return;
            // Check nearby pedestrians 5 times per second.
            talk16ScanTimer -= dt;
            if (talk16ScanTimer > 0f) return;
            talk16ScanTimer = Talk16ScanPeriod;

            Talk16Scan(game, playerMap, stars);
        }

        // A long burnout: whoever stands nearest has a word about it (the lines for a car too close).
        void Talk16Cheer(Homecoming game)
        {
            Talk16FolkInfo near = default; float best = 25f * 25f;
            for (int i = 0; i < game.Talk16FolkCount; i++)
                if (game.Talk16ReadFolk(i, out var info) && (info.map - game.Talk16Player).sqrMagnitude < best)
                { best = (info.map - game.Talk16Player).sqrMagnitude; near = info; }
            if (best < 25f * 25f) Talk16Speak(near, Talk16Category.CarNear, true, Valley.Time);
        }

        void Talk16Scan(Homecoming game, Vector2 playerMap, int stars)
        {
            var cam = Valley.Cam != null ? Valley.Cam : game.GameCamera;
            if (cam == null)
            {
                talk16PrevScanPos = playerMap;
                talk16HasScanPos = true;
                return;
            }

            Vector2 prevPos = talk16HasScanPos ? talk16PrevScanPos : playerMap;
            Vector2 seg = playerMap - prevPos;
            talk16PrevScanPos = playerMap;
            talk16HasScanPos = true;

            int count = game.Talk16FolkCount;
            if (count <= 0) return;

            bool onFoot = Valley.OnFoot && !game.Talk16Aboard;
            // Ignore warp/teleport jumps when computing segment sweep so repositions never fake bumps.
            float maxSeg = onFoot ? 3.2f : 6.0f;
            if (seg.sqrMagnitude > maxSeg * maxSeg)
            {
                prevPos = playerMap;
                seg = Vector2.zero;
            }
            float driveSpeed = onFoot ? 0f : Mathf.Max(Mathf.Abs(game.Talk16Speed), Valley.Speed);
            bool carNearEligible = !onFoot && !game.Talk16Aboard && driveSpeed > Talk16CarNearSpeed && driveSpeed <= Talk16MaxDriveSpeed;
            bool canInterrupt = !talk16Active || talk16Elapsed >= Talk16InterruptAfter;
            bool canOrdinary = !talk16Active && onFoot && talk16OrdinaryWait <= 0f;
            bool canWanted = stars > 0 && talk16WantedWait <= 0f && (!talk16Active || (!talk16ActiveUrgent && talk16Elapsed >= Talk16InterruptAfter));

            // If we cannot trigger anything right now, skip the scan.
            if (!canInterrupt && !canOrdinary && !canWanted) return;

            float now = Valley.Time;
            float maxSearchSq = (stars > 0 ? Talk16WantedRange : Talk16NearRange) + 2f;
            maxSearchSq *= maxSearchSq;

            Talk16FolkInfo bumpCand = default; float bumpBest = float.MaxValue; bool hasBump = false;
            Talk16FolkInfo carCand = default; float carBest = float.MaxValue; bool hasCar = false;
            Talk16FolkInfo wantCand = default; float wantBest = float.MaxValue; bool hasWant = false;
            Talk16FolkInfo ordCand = default; float ordBest = float.MaxValue; bool hasOrd = false;

            for (int i = 0; i < count; i++)
            {
                if (!game.Talk16ReadFolk(i, out var info)) continue;
                Vector2 relNow = info.map - playerMap;
                float dNowSq = relNow.sqrMagnitude;
                if (dNowSq > maxSearchSq) continue;
                if (talk16Active && info.id == talk16SpeakerId) continue;
                if (!Talk16CanPersonSpeak(info.id, now)) continue;
                if (!Talk16CanSee(cam, info.head)) continue;

                float dSegSq = Talk16SegDistSq(prevPos, playerMap, info.map);

                // 1. Bumped by the player (urgent, at once).
                if (canInterrupt)
                {
                    bool bumped = false;
                    if (info.bump > 0f && dNowSq < 4.5f * 4.5f) bumped = true;
                    else if (info.flinch > 0.15f && dNowSq < 2.6f * 2.6f) bumped = true;
                    else if (onFoot && dSegSq < 0.85f * 0.85f)
                    {
                        Vector2 fromPrev = info.map - prevPos;
                        float approach = fromPrev.sqrMagnitude > 1e-4f ? Vector2.Dot(seg, fromPrev.normalized) : 0f;
                        if (approach > 0.05f || (dNowSq < 0.78f * 0.78f && (game.Talk16Pace > 0.15f || Valley.Speed > 0.2f)))
                            bumped = true;
                    }
                    if (bumped && dNowSq < bumpBest)
                    {
                        bumpBest = dNowSq;
                        bumpCand = info;
                        hasBump = true;
                    }
                }

                // 2. Car passes faster than 8 m/s within 3 m (urgent).
                if (canInterrupt && carNearEligible && !hasBump && dSegSq <= Talk16CarNearDist * Talk16CarNearDist && dNowSq <= Talk16NearRange * Talk16NearRange)
                {
                    if (dSegSq < carBest)
                    {
                        carBest = dSegSq;
                        carCand = info;
                        hasCar = true;
                    }
                }

                // 3. Player has stars and is within 14 m.
                if (canWanted && !hasBump && !hasCar && dNowSq <= Talk16WantedRange * Talk16WantedRange)
                {
                    if (dNowSq < wantBest)
                    {
                        wantBest = dNowSq;
                        wantCand = info;
                        hasWant = true;
                    }
                }

                // 4. Ordinary remark within 9 m when walking or standing.
                if (canOrdinary && !hasBump && !hasCar && !hasWant && dNowSq <= Talk16NearRange * Talk16NearRange)
                {
                    if (dNowSq < ordBest)
                    {
                        ordBest = dNowSq;
                        ordCand = info;
                        hasOrd = true;
                    }
                }
            }

            if (hasBump)
            {
                Talk16Speak(bumpCand, Talk16Category.Bumped, true, now);
            }
            else if (hasCar)
            {
                Talk16Speak(carCand, Talk16Category.CarNear, true, now);
            }
            else if (hasWant)
            {
                Talk16Speak(wantCand, Talk16Category.Wanted, true, now);
                talk16WantedWait = Talk16NextRange(Talk16WantedMin, Talk16WantedMax);
            }
            else if (hasOrd)
            {
                Talk16Category cat = Talk16ChooseOrdinaryCategory(game, ordCand);
                Talk16Speak(ordCand, cat, false, now);
                talk16OrdinaryWait = Talk16NextRange(Talk16OrdinaryMin, Talk16OrdinaryMax);
            }
        }

        static Talk16Category Talk16ChooseOrdinaryCategory(Homecoming game, in Talk16FolkInfo info)
        {
            if (Valley.Weather == 2 || Valley.Rain > 0.25f) return Talk16Category.Rain;
            if (Valley.Night > 0.5f || Valley.Hour >= 20f || Valley.Hour < 6f) return Talk16Category.Night;

            var district = game.DistrictOf(info.map);
            if (district == Valley.District.Campus
                || district == Valley.District.College
                || (info.map - Talk16HampshireCenter).sqrMagnitude < 450f * 450f)
                return Talk16Category.Student;

            if (info.map.x < -1750f
                || (info.map - Talk16SouthFarmCenter).sqrMagnitude < 900f * 900f
                || district == Valley.District.Rural)
                return Talk16Category.Farmer;

            if (info.jogger || (info.pace > 0.6f && (info.speed > 1.50f || info.vel.sqrMagnitude > 1.45f * 1.45f)))
                return Talk16Category.Hurry;

            return Talk16Category.Calm;
        }

        internal bool Life21Speak(int slot, int id, string line,float seconds76=0)
        {
            var game = talk16Game;
            if (game == null || talk16Active || string.IsNullOrEmpty(line) || Talk16TooFast(game)
                || Talk16Suppressed(game) || !game.Talk16ReadHead(slot, id, out var head, out var map)
                || (map - game.Talk16Player).sqrMagnitude > 16 * 16) return false;
            talk16Active = true;
            talk16SpeakerSlot = slot;
            talk16SpeakerId = id;
            talk16ActiveCat = Talk16Category.Calm;
            talk16ActiveUrgent = false;
            talk16ActiveRaw = line;
            talk16ActiveWrapped = Talk16Wrap(line, Talk16MaxLineChars);
            talk16Elapsed = talk16Alpha = 0f;
            talk16Duration = seconds76>0?seconds76:Talk16DurationFor(line.Length);
            game.Face127Say(~id,null,head,line,null,duration:talk16Duration);
            talk16HeadWorld = head;
            talk16BubbleSerial++;
            talk16TotalSpoken++;
            return true;
        }

        void Talk16Speak(in Talk16FolkInfo info, Talk16Category cat, bool urgent, float now)
        {
            Talk16Line line = Talk16PickLine((int)cat);
            if (line == null) return;
            talk16Active = true;
            talk16SpeakerSlot = info.slot;
            talk16SpeakerId = info.id;
            talk16ActiveCat = cat;
            talk16ActiveUrgent = urgent;
            talk16ActiveRaw = line.raw;
            talk16ActiveWrapped = line.wrapped;
            talk16Elapsed = 0f;
            talk16Duration = line.duration;
            talk16Game.Face127Say(~info.id,null,info.head,line.raw,
                cat==Talk16Category.Bumped?"annoyed":urgent?"afraid":null,duration:line.duration);
            talk16Alpha = 0f;
            talk16HeadWorld = info.head;
            talk16BubbleSerial++;
            talk16TotalSpoken++;
            Talk16RememberPerson(info.id, now);
        }

        // A line of someone who is not of the town crowd (the circuit's drivers), above a head that stands still.
        internal bool Talk23(Vector3 head, string text,int voice76)
        {
            if (talk16Failed || !talk16Ready || talk16Game == null || Talk16TooFast(talk16Game) || Talk16Suppressed(talk16Game)) return false;
            talk16Active = true;
            talk16SpeakerSlot = talk16SpeakerId = -1;
            talk16ActiveCat = Talk16Category.Calm;
            talk16ActiveUrgent = false;
            talk16ActiveRaw = text;
            talk16ActiveWrapped = Talk16Wrap(text, Talk16MaxLineChars);
            talk16Elapsed = talk16Alpha = 0f;
            talk16Duration = Homecoming.Named76(voice76,text,4.5f,head);
            talk16HeadWorld = head;
            talk16BubbleSerial++;
            talk16TotalSpoken++;
            return true;
        }

        // Picks a line in category 'cat' guaranteed not to repeat before Talk16RepeatGap (40) others were said.
        internal string PickLineForProbe(int cat)
        {
            var line = Talk16PickLine(cat);
            return line != null ? line.raw : null;
        }

        Talk16Line Talk16PickLine(int cat)
        {
            if (talk16Lines == null || cat < 0 || cat >= Talk16Categories) return null;
            var list = talk16Lines[cat];
            int n = list.Length;
            if (n == 0) return null;
            int minGap = n > Talk16RepeatGap + 1 ? Talk16RepeatGap + 1 : n;
            int count = talk16CatCount[cat];
            int pick = -1, seen = 0;
            for (int i = 0; i < n; i++)
            {
                if (count - talk16LastLine[cat, i] < minGap) continue;
                seen++;
                if (Talk16NextInt(seen) == 0) pick = i;
            }
            if (pick < 0) pick = 0;
            talk16LastLine[cat, pick] = count;
            talk16CatCount[cat] = count + 1;
            return list[pick];
        }

        internal bool CanPersonSpeak(int folkId)
        {
            return Talk16CanPersonSpeak(folkId, Valley.Time);
        }

        bool Talk16CanPersonSpeak(int folkId, float now)
        {
            if (folkId <= 0) return false;
            for (int i = 0; i < Talk16MemoryCap; i++)
            {
                if (talk16MemId[i] == folkId && now - talk16MemTime[i] < Talk16PersonCooldown)
                    return false;
            }
            return true;
        }

        void Talk16RememberPerson(int folkId, float now)
        {
            for (int i = 0; i < Talk16MemoryCap; i++)
            {
                if (talk16MemId[i] == folkId)
                {
                    talk16MemTime[i] = now;
                    return;
                }
            }
            talk16MemId[talk16MemCursor] = folkId;
            talk16MemTime[talk16MemCursor] = now;
            talk16MemCursor = (talk16MemCursor + 1) % Talk16MemoryCap;
        }

        static bool Talk16CanSee(Camera cam, Vector3 headWorld)
        {
            if (!Valley.Visible(headWorld, 0.65f)) return false;
            Vector3 vp = cam.WorldToViewportPoint(headWorld);
            return vp.z > 0.25f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
        }

        static float Talk16SegDistSq(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 closest = a + ab * t;
            return (p - closest).sqrMagnitude;
        }

        uint Talk16NextU32()
        {
            talk16Rng = Valley.Hash(talk16Rng + 0x9E3779B9u);
            if (talk16Rng == 0u) talk16Rng = 1u;
            return talk16Rng;
        }

        int Talk16NextInt(int exclusiveMax)
        {
            return exclusiveMax <= 1 ? 0 : (int)(Talk16NextU32() % (uint)exclusiveMax);
        }

        float Talk16NextRange(float min, float max)
        {
            float u = (Talk16NextU32() >> 8) * (1f / 16777216f);
            return min + (max - min) * u;
        }

        // ------------------------------------------------------------ speech bubble HUD
        string coop29Measured;
        bool Talk16DrawBubble(Homecoming game,Vector3 head,string words,float fade)
        {
            if(game.Scene94)return false;
            var cam = Valley.Cam != null ? Valley.Cam : game.GameCamera;
            if (cam == null) return false;
            Vector3 pt = cam.WorldToScreenPoint(head);
            if (pt.z <= 0.1f) return false;

            float scale = Hud.Scale;
            if (scale <= 0.01f) return false;
            float W = Hud.W;
            float H = Hud.H;

            float distScale = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((pt.z - 3f) / 11f));
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(15f * distScale), 12, 15);

            if (coop29Measured!=words || talk16MeasureSerial != talk16BubbleSerial || talk16MeasureSize != fontSize)
            {
                coop29Measured=words;
                Vector2 sz = Hud.Measure(words, fontSize);
                talk16MeasuredW = sz.x;
                talk16MeasuredH = sz.y;
                talk16MeasureSerial = talk16BubbleSerial;
                talk16MeasureSize = fontSize;
            }

            float padX = 14f * distScale;
            float padY = 8f * distScale;
            float maxBw = Mathf.Max(260f, Mathf.Min(520f, W - 40f));
            float bw = Mathf.Clamp(talk16MeasuredW + padX * 2f, 76f * distScale, maxBw);
            float bh = Mathf.Max(28f * distScale, talk16MeasuredH + padY * 2f);
            float tailH = 7f * distScale;
            float radius = 10f * distScale;

            float hx = pt.x / scale;
            float hy = H - pt.y / scale;
            float wantX = hx - bw * 0.5f;
            float wantY = hy - bh - tailH - 4f * distScale;

            int keepCount = Talk16FillKeepOut(W, H, game);
            Rect box = Talk16PlaceBox(wantX, wantY, bw, bh, W, H, keepCount, out bool overlapped);

            float a = fade;
            var shadowCol = new Color(0f, 0f, 0f, 0.32f * a);
            var panelCol = new Color(0.032f, 0.048f, 0.072f, 0.88f * a);
            var rimCol = new Color(1f, 0.95f, 0.84f, 0.22f * a);
            var screen = Hud.Layer("talk");
            screen.Block(box.x, box.y + 2f, box.width, box.height, radius, shadowCol);
            screen.Block(box.x, box.y, box.width, box.height, radius, panelCol);
            screen.Block(box.x, box.y, box.width, box.height, radius, rimCol, null, 1f);

            if (talk16TailTex != null && hy >= box.yMax - 2f && hy <= box.yMax + 96f && hx >= box.xMin + radius + 4f && hx <= box.xMax - radius - 4f)
            {
                float tw = 12f * distScale;
                float tx = Mathf.Clamp(hx - tw * 0.5f, box.xMin + radius + 3f, box.xMax - radius - tw - 3f);
                var tailRect = new Rect(tx, box.yMax - 1f, tw, tailH);
                if (tailRect.yMax <= H - 40f && !Talk16AnyOverlap(tailRect, keepCount, 0f))
                {
                    screen.Block(tailRect.x, tailRect.y, tailRect.width, tailRect.height, 0f, panelCol, talk16TailTex);
                }
            }

            screen.Word(words, box.x, box.y, box.width, box.height, fontSize, new Color(1f, 0.96f, 0.86f, a), null, TextAnchor.MiddleCenter);
#if AMHERST_TESTS
            game.Drawn76(words,head,box);
#endif

            LastDrawnFrame = Time.frameCount;
            LastDrawnRect = box;
            LastCanvasW = W;
            LastCanvasH = H;
            LastOverlappedHud = overlapped;
            return true;
        }

        int Talk16FillKeepOut(float W, float H, Homecoming game)
        {
            int n = 0;
            // Top-left: objective / mission goal panel.
            talk16KeepOut[n++] = new Rect(0f, 0f, 366f, game.Talk16MissionRunning ? 248f : 96f);
            // Top-right: title, stars, cash and health.
            talk16KeepOut[n++] = new Rect(W - 256f, 0f, 256f, 174f);
            // Bottom-left: minimap, street name and destination card.
            talk16KeepOut[n++] = new Rect(0f, H - 248f, 252f, 248f);
            // Bottom-centre: subtitles and prompts.
            talk16KeepOut[n++] = new Rect(W * 0.5f - 310f, H - 160f, 620f, 160f);
            // Bottom-right: speedometer, speed limit and hint.
            talk16KeepOut[n++] = new Rect(W - 216f, H - 126f, 216f, 126f);
            if (game.Talk16ToastUp)
                talk16KeepOut[n++] = new Rect(W * 0.5f - 330f, 0f, 660f, 68f);
            if (game.Talk16BannerUp)
                talk16KeepOut[n++] = new Rect(W - 356f, Homecoming.BannerTop88 - 6f, 356f, 90f);
            return n;
        }

        Rect Talk16PlaceBox(float wantX, float wantY, float bw, float bh, float W, float H, int keepCount, out bool overlapped)
        {
            const float margin = 12f;
            const float bottomPad = 42f;
            float minX = margin;
            float maxX = Mathf.Max(minX, W - bw - margin);
            float minY = margin;
            float maxY = Mathf.Max(minY, H - bh - bottomPad);

            Rect box = new Rect(Mathf.Clamp(wantX, minX, maxX), Mathf.Clamp(wantY, minY, maxY), bw, bh);

            for (int pass = 0; pass < 3; pass++)
            {
                int hit = -1;
                for (int i = 0; i < keepCount; i++)
                {
                    if (Talk16Overlaps(box, talk16KeepOut[i], 4f))
                    {
                        hit = i;
                        break;
                    }
                }
                if (hit < 0)
                {
                    overlapped = false;
                    return box;
                }

                Rect r = talk16KeepOut[hit];
                float bestScore = float.MaxValue;
                Rect bestBox = box;
                for (int side = 0; side < 4; side++)
                {
                    float cx = box.x, cy = box.y;
                    if (side == 0) cy = r.yMin - bh - 6f;
                    else if (side == 1) cy = r.yMax + 6f;
                    else if (side == 2) cx = r.xMin - bw - 6f;
                    else cx = r.xMax + 6f;
                    if (cx < minX || cx > maxX || cy < minY || cy > maxY) continue;
                    var cand = new Rect(cx, cy, bw, bh);
                    float penalty = Talk16AnyOverlap(cand, keepCount, 4f) ? 1e7f : 0f;
                    float dx = cx - wantX, dy = cy - wantY;
                    float score = penalty + dx * dx + dy * dy;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestBox = cand;
                    }
                }
                box = bestBox;
            }

            if (Talk16AnyOverlap(box, keepCount, 2f))
            {
                float safeMinX = Mathf.Min(maxX, 372f);
                float safeMaxX = Mathf.Max(safeMinX, W - bw - 262f);
                float safeMinY = Mathf.Min(maxY, 180f);
                float safeMaxY = Mathf.Max(safeMinY, H - bh - 166f);
                box = new Rect(Mathf.Clamp(wantX, safeMinX, safeMaxX), Mathf.Clamp(wantY, safeMinY, safeMaxY), bw, bh);
            }

            overlapped = Talk16AnyOverlap(box, keepCount, 0f);
            return box;
        }

        bool Talk16AnyOverlap(Rect box, int keepCount, float pad)
        {
            for (int i = 0; i < keepCount; i++)
                if (Talk16Overlaps(box, talk16KeepOut[i], pad)) return true;
            return false;
        }

        static bool Talk16Overlaps(Rect a, Rect b, float pad)
        {
            return a.xMin < b.xMax + pad && a.xMax > b.xMin - pad && a.yMin < b.yMax + pad && a.yMax > b.yMin - pad;
        }

        static Texture2D Talk16MakeTail()
        {
            const int w = 16, h = 10;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            // Row y=h-1 is top (full width); row y=0 is bottom tip at center.
            for (int y = 0; y < h; y++)
            {
                float half = (y + 0.5f) / h * (w * 0.5f);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f);
                    float cov = Mathf.Clamp01(half - dx + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, cov));
                }
            }
            tex.Apply(false, true);
            return tex;
        }
    }
}
