using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using A13 = Amherst.Activities;

namespace Amherst
{
    // Public static hooks for other systems to notify the Quad town feed without coupling.
    public static class Feed21
    {
        public static void Tell(string kind, string value = "") => Homecoming.Game?.FeedTell21(kind, value);
        public static void Tell(string kind, int value) => Tell(kind, value.ToString(CultureInfo.InvariantCulture));
    }

    // The town feed behind the Quad phone app. The phone owns it: made with the phone, ticked with it,
    // saved in the errands store. A fault here switches only the feed off.
    public sealed class Feed21Host
    {
        public const int Feed21Cap = 36;
        public const int Feed21RemCap = 24;
        public const float Feed21MinGap = 120f;     // 2 minutes of play
        public const float Feed21MaxGap = 240f;     // 4 minutes of play
        public const float Feed21BannerGap = 600f;  // at most one banner per 10 minutes
        public const float Feed21PollGap = 1.0f;    // poll world state once a second at most
        // Seconds between two posts of one kind, in the order of the Feed21Posts.Kind constants.
        static readonly float[] Feed21Cool = { 0, 120, 180, 300, 60, 60, 600, 600, 600, 900, 600, 300, 300, 300, 300 };
        const float Feed21MarketMove = .12f;       // a company is news once per market day, from this far off its open
        const int Feed21RecentCap = 24;

        public const byte RemMission = 0;
        public const byte RemTill = 1;
        public const byte RemHome = 2;
        public const byte RemRace = 3;

        public sealed class Entry
        {
            public int uid;            // stays with this copy of the post while the list moves
            public int defId;
            public float madeAt;
            public int hearts;
            public bool liked;
            public string heartText = "0";
            public string heartDetail = "Heart  0";
            public int layoutUnit;
            public float textH;
            public readonly float[] cmtH = new float[3];
        }

        public struct Reminder
        {
            public byte kind;
            public string title, sub;
            public Vector2 pos;
        }

        static Feed21Host feed21Live;
        public static Feed21Host Live => feed21Live;

        static readonly string[] Feed21AgeMin = MakeAgeMin();
        static readonly string[] Feed21AgeHr = MakeAgeHr();
        static readonly string[] Feed21AgeDay = { "1 d", "2 d", "3 d", "4 d", "5 d", "6 d", "7 d", "7+ d" };
        static readonly string[] Feed21RemTabLabel = MakeRemTabLabels();

        static string[] MakeAgeMin()
        {
            var a = new string[60];
            a[0] = "now";
            for (int i = 1; i < 60; i++) a[i] = i + " min";
            return a;
        }

        static string[] MakeAgeHr()
        {
            var a = new string[24];
            for (int i = 0; i < 24; i++) a[i] = (i == 0 ? 1 : i) + " hr";
            return a;
        }

        static string[] MakeRemTabLabels()
        {
            var a = new string[Feed21RemCap + 1];
            a[0] = "Reminders";
            for (int i = 1; i <= Feed21RemCap; i++) a[i] = "Reminders · " + i;
            return a;
        }

        public readonly Entry[] feed21Items = new Entry[Feed21Cap];
        public readonly Reminder[] feed21Rems = new Reminder[Feed21RemCap];
        public int feed21Count, feed21RemCount, feed21Unread, feed21Serial, feed21RemSerial;
        public float feed21PlayTime, feed21NextWait, feed21BannerWait = Feed21BannerGap;
        public bool feed21Ready;
        int feed21Uid, feed21MarketDay = -1, feed21MarketSaid, feed21ShopKind;

        // Pending banner data consumed by Homecoming.FeedBannerTick21
        public bool feed21BannerPending;
        public int feed21BannerAuthor;
        public string feed21BannerHead = "";
        public string feed21BannerBody = "";

        Homecoming feed21Game;
        uint feed21Rng = 1;
        float feed21PollClock;
        readonly int[] feed21Recent = new int[Feed21RecentCap];
        int feed21RecentHead, feed21RecentCount;
        readonly float[] feed21KindAt = new float[Feed21Posts.KindCount];

        // Polled state snapshots (at most once per second)
        bool feed21PolledOnce, feed21WasRain, feed21WasFog, feed21WasNight;
        bool feed21WasShopOpen;
        int feed21WasStars, feed21SeenImpacts, feed21SeenWrecks;
        int feed21SeenJumps, feed21SeenCash, feed21SeenMarketTick = -1;
        int feed21RemStamp = int.MinValue;

        internal Feed21Host(Homecoming game)
        {
            feed21Game = game;
            feed21Live = this;
            for (int i = 0; i < Feed21Cap; i++) feed21Items[i] = new Entry();
            for (int i = 0; i < feed21KindAt.Length; i++) feed21KindAt[i] = -999f;
            feed21Rng = Valley.Testing ? 2107u : FreshSeed();
            feed21NextWait = NextArrivalGap();
        }

        internal void Close() { if (feed21Live == this) feed21Live = null; }

        // The saved list, or a first handful of posts.
        internal void Load(string saved)
        {
            if (!string.IsNullOrEmpty(saved)) Feed21Load(saved);
            if (feed21Count == 0) Feed21SeedInitial();
            feed21Ready = true;
        }

        public void Feed21Advance(float dt)
        {
            if (dt <= 0f) return;
            feed21PlayTime += dt;
            feed21BannerWait += dt;

            // Scheduled ambient posts every 2 to 4 minutes of play.
            feed21NextWait -= dt;
            if (feed21NextWait <= 0f)
            {
                feed21NextWait = NextArrivalGap();
                int pick = PickAmbientPost();
                if (pick >= 0) Feed21Push(pick, true, true);
            }

            // Poll world state at most once per second.
            feed21PollClock += dt;
            if (feed21PollClock >= Feed21PollGap)
            {
                feed21PollClock = 0f;
                Feed21PollWorld(feed21Game);
                Feed21RefreshReminders(feed21Game);
            }
        }

        void Feed21SeedInitial()
        {
            // Seed 8 varied general/place posts aged 4 to 95 minutes ago, newest first.
            if (feed21PlayTime < 6000f) feed21PlayTime = 6000f;
            int[] agesMin = { 95, 74, 56, 41, 28, 19, 11, 4 };
            var general = Feed21Posts.ByKind[Feed21Posts.KindGeneral];
            if (general == null || general.Length == 0) return;
            for (int i = 0; i < agesMin.Length; i++)
            {
                int defId = (i == 3 || i == 6) ? PickPlacePost() : PickFromBucket(general);
                if (defId < 0) defId = PickFromBucket(general);
                if (defId < 0) break;
                Feed21PushInternal(defId, feed21PlayTime - agesMin[i] * 60f, false, false);
            }
            feed21Unread = 0;
        }

        int PickPlacePost()
        {
            int n = Feed21Posts.All.Length;
            int start = (int)(Next() % (uint)n);
            for (int step = 0; step < n; step++)
            {
                int id = (start + step) % n;
                if (Feed21Posts.All[id].hasPlace && !IsRecent(id)) return id;
            }
            return -1;
        }

        public void Feed21MarkSeen()
        {
            if (feed21Unread != 0)
            {
                feed21Unread = 0;
                feed21Serial++;
            }
        }

        public void Feed21ToggleHeart(int index)
        {
            if ((uint)index >= (uint)feed21Count) return;
            var e = feed21Items[index];
            e.liked = !e.liked;
            e.hearts = Math.Max(0, e.hearts + (e.liked ? 1 : -1));
            BakeHeartStrings(e);
            feed21Serial++;
        }

        static void BakeHeartStrings(Entry e)
        {
            e.heartText = e.hearts.ToString(CultureInfo.InvariantCulture);
            e.heartDetail = (e.liked ? "Hearted  " : "Heart  ") + e.heartText;
        }

        public string Feed21AgeText(int index)
        {
            if ((uint)index >= (uint)feed21Count) return "now";
            float age = Math.Max(0f, feed21PlayTime - feed21Items[index].madeAt);
            int mins = (int)(age / 60f);
            if (mins < 60) return Feed21AgeMin[mins];
            int hrs = mins / 60;
            if (hrs < 24) return Feed21AgeHr[hrs];
            int days = hrs / 24;
            return Feed21AgeDay[Mathf.Clamp(days - 1, 0, Feed21AgeDay.Length - 1)];
        }

        public string Feed21RemTabText()
        {
            int n = Mathf.Clamp(feed21RemCount, 0, Feed21RemCap);
            return Feed21RemTabLabel[n];
        }

        public Vector2 Feed21ResolvePlace(int defId)
        {
            if ((uint)defId >= (uint)Feed21Posts.All.Length) return Vector2.zero;
            ref readonly var def = ref Feed21Posts.All[defId];
            if (def.raceIndex >= 0)
            {
                var side = Side15Host.FeedLive21;
                if (side != null && side.FeedRaceStart21(def.raceIndex, out var liveStart))
                    return liveStart;
            }
            if (def.findSet >= 0 && Side15Host.FeedLive21 != null && Side15Host.FeedLive21.FeedFindHint21(def.findSet, out var hint))
                return hint;
            return def.placePos;
        }

        // True when every find of the set a post points to is already picked up.
        public bool Feed21FindsDone(int defId)
        {
            if ((uint)defId >= (uint)Feed21Posts.All.Length) return false;
            int set = Feed21Posts.All[defId].findSet;
            var side = Side15Host.FeedLive21;
            return set >= 0 && side != null && side.FeedFindsReady21 && !side.FeedFindHint21(set, out _);
        }

        public bool Feed21CanBanner(Homecoming game)
        {
            if (feed21BannerWait < Feed21BannerGap) return false;
            if (game == null) return false;
            if (game.StreetStars > 0) return false;
            if (game.FeedInMission21) return false;
            if (game.FeedPhoneUp21) return false;
            return true;
        }

        public bool Feed21Tell(string kind, string value = "")
        {
            if (!feed21Ready) return false;
            byte k = ParseKind(kind, value);
            if (k == Feed21Posts.KindGeneral) return false;
            return Feed21React(k, true);
        }

        static byte ParseKind(string kind, string value)
        {
            if (string.IsNullOrEmpty(kind)) return Feed21Posts.KindGeneral;
            string s = kind.Trim().ToLowerInvariant();
            switch (s)
            {
                case "chase": case "stars": case "wanted": return Feed21Posts.KindChase;
                case "crash": case "wreck": case "impact": return Feed21Posts.KindCrash;
                case "stunt": case "jump": return Feed21Posts.KindStunt;
                case "race_win": case "racewin": case "won_race": case "win": return Feed21Posts.KindRaceWin;
                case "race_loss": case "raceloss": case "lost_race": case "loss": return Feed21Posts.KindRaceLoss;
                case "race":
                    if (!string.IsNullOrEmpty(value))
                    {
                        string v = value.Trim().ToLowerInvariant();
                        if (v == "1" || v.Contains("win") || v.Contains("won")) return Feed21Posts.KindRaceWin;
                    }
                    return Feed21Posts.KindRaceLoss;
                case "rain": return Feed21Posts.KindRain;
                case "fog": return Feed21Posts.KindFog;
                case "night": return Feed21Posts.KindNight;
                case "market": case "stock": case "stocks": return Feed21Posts.KindMarket;
                case "protest": case "march": case "rally": return Feed21Posts.KindProtest;
                case "skydive": case "skydived": case "chute": case "parachute": return Feed21Posts.KindSkydive;
                case "shop": case "spent": case "buy": return Feed21Posts.KindShop;
                case "look": case "barber": case "clothes": return Feed21Posts.KindLook;
                case "garage": case "respray": return Feed21Posts.KindGarage;
                default: return Feed21Posts.KindGeneral;
            }
        }

        bool Feed21React(byte kind, bool allowBanner, int company = -1, int sign = 0)
        {
            if (kind <= Feed21Posts.KindGeneral || kind >= Feed21Posts.KindCount) return false;
            if (feed21PlayTime - feed21KindAt[kind] < Feed21Cool[kind]) return false;
            var bucket = Feed21Posts.ByKind[kind];
            if (bucket == null || bucket.Length == 0) return false;
            int defId = kind == Feed21Posts.KindMarket ? PickMarketPost(company, sign) : PickFromBucket(bucket);
            if (defId < 0) return false;
            feed21KindAt[kind] = feed21PlayTime;
            Feed21Push(defId, true, allowBanner);
            return true;
        }

        // A post about this company moving this way, else one that names no company.
        int PickMarketPost(int company, int sign)
        {
            var bucket = Feed21Posts.ByKind[Feed21Posts.KindMarket];
            int n = bucket.Length;
            int start = (int)(Next() % (uint)n);
            int neutral = -1;
            for (int step = 0; step < n; step++)
            {
                int id = bucket[(start + step) % n];
                if (IsRecent(id)) continue;
                ref readonly var def = ref Feed21Posts.All[id];
                if (def.company < 0) neutral = id;
                else if (def.company == company && (def.sign == 0 || def.sign == sign)) return id;
            }
            return neutral;
        }

        public void Feed21Push(int defId, bool markUnread, bool allowBanner)
        {
            Feed21PushInternal(defId, feed21PlayTime, markUnread, allowBanner);
        }

        void Feed21PushInternal(int defId, float madeAt, bool bumpUnread, bool allowBanner)
        {
            if ((uint)defId >= (uint)Feed21Posts.All.Length) return;
            // Shift down reusing the tail slot so steady-state posting allocates zero objects.
            int keep = Math.Min(feed21Count, Feed21Cap - 1);
            Entry slot = feed21Items[keep];
            for (int i = keep; i > 0; i--) feed21Items[i] = feed21Items[i - 1];
            feed21Items[0] = slot;
            if (feed21Count < Feed21Cap) feed21Count++;

            ref readonly var def = ref Feed21Posts.All[defId];
            int jitter = (int)(Next01() * 7f) - 2;
            slot.uid = ++feed21Uid;
            slot.defId = defId;
            slot.madeAt = madeAt;
            slot.hearts = Math.Max(1, def.baseHearts + jitter);
            slot.liked = false;
            slot.layoutUnit = 0;
            BakeHeartStrings(slot);

            RememberRecent(defId);
            feed21Serial++;

            if (bumpUnread)
            {
                if (feed21Game != null) feed21Game.FeedShifted21(def.hasPlace ? 3 : 2);
                bool viewingFeed = feed21Game != null && feed21Game.FeedShowing21;
                if (!viewingFeed) feed21Unread++;
            }

            if (allowBanner && Feed21CanBanner(feed21Game))
            {
                var who = Feed21Posts.Cast[def.author];
                feed21BannerAuthor = def.author;
                feed21BannerHead = who.name + " · Quad";
                feed21BannerBody = def.text;
                feed21BannerPending = true;
                feed21BannerWait = 0f;
            }
        }

        void Feed21PollWorld(Homecoming game)
        {
            int stars = game.StreetStars;
            int impacts = game.FeedImpacts21;
            int wrecks = game.FeedWrecks21;
            int cash = game.StreetCash;
            bool rain = Valley.Weather == 2 || Valley.Rain > .45f;
            bool fog = Valley.Weather == 3;
            bool night = Valley.Night > .65f;

            var side = Side15Host.FeedLive21;
            int jumps = side != null ? side.FeedJumpsFound21 : 0;

            var shops = Shops15Host.FeedLive21;
            var homes = Homes16Host.FeedLive21;
            bool shopOpen = (shops != null && shops.FeedOpen21) || (homes != null && homes.FeedOpen21);
            // Remembered while the menu is up, for a purchase seen just after it closed.
            if (shops != null && shops.FeedOpen21) feed21ShopKind = shops.FeedKind21;
            else if (shopOpen) feed21ShopKind = Shops15Places.Home;

            var market = Market15Host.Live;
            int marketTick = market != null && market.market15Ready ? market.market15Tick : -1;

            if (!feed21PolledOnce)
            {
                feed21PolledOnce = true;
                feed21WasStars = stars;
                feed21SeenImpacts = impacts;
                feed21SeenWrecks = wrecks;
                feed21SeenCash = cash;
                feed21WasRain = rain;
                feed21WasFog = fog;
                feed21WasNight = night;
                feed21SeenJumps = jumps;
                feed21WasShopOpen = shopOpen;
                feed21SeenMarketTick = marketTick;
                return;
            }

            // 1. Chase (stars)
            if ((feed21WasStars > 0 && stars == 0) || (stars >= 2 && stars > feed21WasStars))
                Feed21React(Feed21Posts.KindChase, true);
            feed21WasStars = stars;

            // 2. Crash
            if (wrecks > feed21SeenWrecks || (impacts > feed21SeenImpacts && game.FeedLastDv21 > 9f))
                Feed21React(Feed21Posts.KindCrash, true);
            feed21SeenImpacts = impacts;
            feed21SeenWrecks = wrecks;

            // 3. First clean flight off a named ramp. Other long flights and race results come in
            // through Feed21.Tell from Side15Stunts.cs and Side15Races.cs.
            if (jumps > feed21SeenJumps) Feed21React(Feed21Posts.KindStunt, true);
            feed21SeenJumps = jumps;

            // 5. Rain and fog
            if (rain && !feed21WasRain) Feed21React(Feed21Posts.KindRain, true);
            if (fog && !feed21WasFog) Feed21React(Feed21Posts.KindFog, true);
            feed21WasRain = rain;
            feed21WasFog = fog;

            // 6. Night
            if (night && !feed21WasNight) Feed21React(Feed21Posts.KindNight, true);
            feed21WasNight = night;

            // 7. Market moves. Market15Change counts from the day's open, so each company is said once a day.
            if (market != null && marketTick != feed21SeenMarketTick && marketTick > 0)
            {
                feed21SeenMarketTick = marketTick;
                if (market.market15DayId != feed21MarketDay)
                {
                    feed21MarketDay = market.market15DayId;
                    feed21MarketSaid = 0;
                }
                int bestCo = -1;
                float bestAbs = Feed21MarketMove;
                for (int i = 0; i < Market15Host.Market15Count; i++)
                {
                    if ((feed21MarketSaid >> i & 1) != 0) continue;
                    float a = Mathf.Abs(market.Market15Change(i));
                    if (a >= bestAbs) { bestAbs = a; bestCo = i; }
                }
                if (bestCo >= 0 && Feed21React(Feed21Posts.KindMarket, true, bestCo, market.Market15Change(bestCo) > 0f ? 1 : -1))
                    feed21MarketSaid |= 1 << bestCo;
            }

            // 8. Money spent at a shop. A bank machine only moves it.
            if (cash < feed21SeenCash && (shopOpen || feed21WasShopOpen) && feed21ShopKind != Shops15Places.Bank)
                Feed21React(feed21ShopKind == Shops15Places.Look ? Feed21Posts.KindLook :
                            feed21ShopKind == Shops15Places.Garage ? Feed21Posts.KindGarage : Feed21Posts.KindShop, true);
            feed21WasShopOpen = shopOpen;
            feed21SeenCash = cash;
        }

        public void Feed21RefreshReminders(Homecoming game)
        {
            if (game == null) return;
            var homes = Homes16Host.FeedLive21;
            var side = Side15Host.FeedLive21;

            int stamp = game.FeedMissionStamp21();
            if (homes != null) stamp = unchecked(stamp * 397 ^ homes.FeedStamp21());
            if (side != null) stamp = unchecked(stamp * 397 ^ side.FeedRaceStamp21());
            stamp = unchecked(stamp * 397 ^ (game.StreetCash / 500));
            if (stamp == feed21RemStamp) return;
            feed21RemStamp = stamp;

            int n = 0;

            // 1. Open or active missions
            game.FeedCollectMissions21(feed21Rems, ref n, Math.Min(Feed21RemCap, 6));

            // 2. Homes and business tills ready to collect
            if (homes != null && homes.FeedReady21)
            {
                int owned = homes.FeedOwned21;
                int evPlace = homes.FeedEventPlace21;
                int evKind = homes.FeedEventKind21;
                if (evPlace >= 0 && evPlace < Homes16Places.All.Length && n < Feed21RemCap)
                {
                    var p = Homes16Places.All[evPlace];
                    feed21Rems[n++] = new Reminder
                    {
                        kind = RemTill,
                        title = p.name,
                        sub = evKind > 0 && evKind < Homes16Places.EventTitle.Length ? Homes16Places.EventTitle[evKind] : "Needs attention",
                        pos = p.door
                    };
                }
                for (int i = 0; i < Homes16Places.All.Length && n < Feed21RemCap; i++)
                {
                    if ((owned & (1 << i)) == 0) continue;
                    var p = Homes16Places.All[i];
                    if (p.kind == Homes16Places.Business)
                    {
                        int till = homes.FeedTill21(i);
                        if (till > 0)
                        {
                            feed21Rems[n++] = new Reminder
                            {
                                kind = RemTill,
                                title = p.name,
                                sub = "Till ready · $" + till,
                                pos = p.door
                            };
                        }
                        else if (homes.FeedLimp21(i) && n < Feed21RemCap)
                        {
                            feed21Rems[n++] = new Reminder
                            {
                                kind = RemTill,
                                title = p.name,
                                sub = "Repair needed",
                                pos = p.door
                            };
                        }
                    }
                }
                int shownHomes = 0;
                for (int i = 0; i < Homes16Places.All.Length && n < Feed21RemCap && shownHomes < 2; i++)
                {
                    var p = Homes16Places.All[i];
                    if (p.kind != Homes16Places.Home) continue;
                    if ((owned & (1 << i)) != 0)
                    {
                        feed21Rems[n++] = new Reminder
                        {
                            kind = RemHome,
                            title = p.name,
                            sub = "Your home · rest here",
                            pos = p.door
                        };
                        shownHomes++;
                    }
                }
                if (shownHomes == 0 && n < Feed21RemCap)
                {
                    // Show the cheapest unowned home for sale as a helpful reminder.
                    for (int i = 0; i < Homes16Places.All.Length; i++)
                    {
                        var p = Homes16Places.All[i];
                        if (p.kind != Homes16Places.Home || (owned & (1 << i)) != 0) continue;
                        feed21Rems[n++] = new Reminder
                        {
                            kind = RemHome,
                            title = p.name,
                            sub = "Home for sale · $" + p.price,
                            pos = p.door
                        };
                        break;
                    }
                }
            }

            // 3. Race prizes available today
            if (side != null)
            {
                int count = side.FeedRaceCount21;
                for (int i = 0; i < count && n < Feed21RemCap; i++)
                {
                    int avail = side.FeedRaceAvail21(i);
                    if (avail <= 0) continue;
                    if (!side.FeedRaceStart21(i, out var start)) continue;
                    feed21Rems[n++] = new Reminder
                    {
                        kind = RemRace,
                        title = side.FeedRaceName21(i),
                        sub = "Race prize $" + avail + " today",
                        pos = start
                    };
                }
            }

            feed21RemCount = n;
            feed21RemSerial++;
        }

        int PickAmbientPost()
        {
            var bucket = Feed21Posts.ByKind[Feed21Posts.KindGeneral];
            return PickFromBucket(bucket);
        }

        int PickFromBucket(int[] bucket)
        {
            if (bucket == null || bucket.Length == 0) return -1;
            int n = bucket.Length;
            int start = (int)(Next() % (uint)n);
            for (int step = 0; step < n; step++)
            {
                int id = bucket[(start + step) % n];
                if (!IsRecent(id)) return id;
            }
            return -1;
        }

        bool IsRecent(int defId)
        {
            for (int i = 0; i < feed21RecentCount; i++)
                if (feed21Recent[i] == defId) return true;
            return false;
        }

        void RememberRecent(int defId)
        {
            feed21Recent[feed21RecentHead] = defId;
            feed21RecentHead = (feed21RecentHead + 1) % Feed21RecentCap;
            if (feed21RecentCount < Feed21RecentCap) feed21RecentCount++;
        }

        float NextArrivalGap() => Mathf.Lerp(Feed21MinGap, Feed21MaxGap, Next01());

        uint Next()
        {
            feed21Rng = Valley.Hash(feed21Rng + 1u);
            if (feed21Rng == 0) feed21Rng = 1u;
            return feed21Rng;
        }

        float Next01() => (Next() >> 8) * (1f / 16777216f);

        static uint FreshSeed()
        {
            uint s = Valley.Hash(unchecked((uint)Environment.TickCount) ^ 0x21F3u);
            return s == 0 ? 1u : s;
        }

        internal string Feed21SaveText()
        {
                var inv = CultureInfo.InvariantCulture;
                var sb = new StringBuilder(1024);
                sb.Append(feed21PlayTime.ToString("R", inv)).Append('|');
                sb.Append(feed21Unread).Append('|');
                sb.Append(feed21BannerWait.ToString("R", inv)).Append('|');
                sb.Append(feed21Count).Append('|');
                for (int i = 0; i < feed21Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    var e = feed21Items[i];
                    float age = Math.Max(0f, feed21PlayTime - e.madeAt);
                    sb.Append(e.defId).Append(':').Append(Mathf.RoundToInt(age)).Append(':').Append(e.hearts).Append(':').Append(e.liked ? '1' : '0');
                }
                return sb.ToString();
        }

        void Feed21Load(string saved)
        {
            try
            {
                var inv = CultureInfo.InvariantCulture;
                var p = saved.Split('|');
                if (p.Length < 5) return;
                float.TryParse(p[0], NumberStyles.Float, inv, out feed21PlayTime);
                if (feed21PlayTime < 6000f) feed21PlayTime = 6000f;
                int.TryParse(p[1], NumberStyles.Integer, inv, out feed21Unread);
                feed21Unread = Mathf.Clamp(feed21Unread, 0, Feed21Cap);
                float.TryParse(p[2], NumberStyles.Float, inv, out feed21BannerWait);
                feed21BannerWait = Math.Max(0f, feed21BannerWait);

                feed21Count = 0;
                if (!string.IsNullOrEmpty(p[4]))
                {
                    var items = p[4].Split(',');
                    for (int i = 0; i < items.Length && feed21Count < Feed21Cap; i++)
                    {
                        var f = items[i].Split(':');
                        if (f.Length < 4) continue;
                        if (!int.TryParse(f[0], NumberStyles.Integer, inv, out int defId)) continue;
                        if ((uint)defId >= (uint)Feed21Posts.All.Length) continue;
                        int.TryParse(f[1], NumberStyles.Integer, inv, out int ageSec);
                        int.TryParse(f[2], NumberStyles.Integer, inv, out int hearts);
                        bool liked = f[3] == "1";
                        var e = feed21Items[feed21Count++];
                        e.uid = ++feed21Uid;
                        e.defId = defId;
                        e.madeAt = feed21PlayTime - Math.Max(0, ageSec);
                        e.hearts = Math.Max(0, hearts);
                        e.liked = liked;
                        e.layoutUnit = 0;
                        BakeHeartStrings(e);
                        RememberRecent(defId);
                    }
                }
                feed21Serial++;
            }
            catch (Exception e) { feed21Count = 0; Debug.LogWarning("AMHERST feed: saved posts unreadable: " + e.Message); }
        }
    }

    // Read-only partial accessors into existing systems. Every new member ends with 21.
    public sealed partial class Homecoming
    {
        Feed21Host feed21;

        // Called by the phone (Phone14.cs). Every entry catches its own faults: the game goes on without the feed.
        void FeedStart21() { try { feed21 = new Feed21Host(this); } catch (Exception e) { FeedFault21(e); } }
        void FeedLoad21(Valley.Store store) { try { feed21?.Load(store.GetString("errands.feed21")); } catch (Exception e) { FeedFault21(e); } }
        void FeedSave21(Valley.Store store)
        {
            try { if (feed21 != null && feed21.feed21Ready) store.SetString("errands.feed21", feed21.Feed21SaveText()); }
            catch (Exception e) { FeedFault21(e); }
        }
        void FeedTick21(float dt) { try { feed21?.Feed21Advance(dt); } catch (Exception e) { FeedFault21(e); } }
        void FeedFault21(Exception e)
        {
            Debug.LogException(e);
            FeedDispose21();
        }
        void FeedDispose21()
        {
            feed21?.Close();
            feed21 = null;
            FeedDropArt21();
        }
        // What other systems report to the feed. Never throws into the caller.
        internal void FeedTell21(string kind, string value)
        {
            try { feed21?.Feed21Tell(kind, value); } catch (Exception e) { FeedFault21(e); }
        }

        internal bool FeedPhoneUp21 => up14;
        internal bool FeedShowing21 => up14 && Showing14 == Screen14.Feed && feedPage21 == 0 && feedTab21 == 0;
        // A mission, a street race or a paid fare or delivery.
        internal bool FeedInMission21 => missions13 != null && missions13.State != A13.State.Idle
            || Side15Host.FeedLive21 != null && Side15Host.FeedLive21.FeedBusy21;
        internal int FeedImpacts21 => crash8Impacts;
        internal float FeedLastDv21 => crash8LastDv;
        internal int FeedWrecks21
        {
            get
            {
                if (crash8Cars == null) return 0;
                int n = 0;
                for (int i = 0; i < crash8Cars.Length; i++)
                    if (crash8Cars[i] != null && crash8Cars[i].active && crash8Cars[i].wreck) n++;
                return n;
            }
        }

        internal bool FeedPin21(Vector2 at, string name)
        {
            if (data == null) return false;
            pin = data.Pin(at, string.IsNullOrEmpty(name) ? "Quad pin" : name);
            previewPin = pin;
            Navigate(PinId);
            if (target == PinId) Tell("", 2.8f, literal: "Pin set: " + pin.name);
            return target == PinId;
        }

        internal int FeedMissionStamp21()
        {
            if (missions13 == null || missions13Book == null) return 0;
            int h = (int)missions13.State * 131 + weather * 17;
            if (missions13.State == A13.State.Running && missions13.Now != null)
            {
                // The marker moves with the step, and with a person or car that is being followed.
                if (missions13.MarkerCount > 0)
                {
                    var m = missions13.Markers[0];
                    h = unchecked(h * 31 + Mathf.RoundToInt(m.X * .1f) * 7919 + Mathf.RoundToInt(m.Y * .1f));
                }
                return h ^ (missions13.Now.Index * 997 + missions13.MarkerCount * 31);
            }
            if (missions13HasStart == null) return h;
            for (int i = 0; i < missions13HasStart.Length; i++)
                if (missions13HasStart[i] && Missions13Waiting(i)) h = unchecked(h * 31 + i + 1);
            return h;
        }

        internal void FeedCollectMissions21(Feed21Host.Reminder[] into, ref int n, int max)
        {
            if (missions13 == null || missions13Book == null || into == null) return;
            if (missions13.State == A13.State.Running && missions13.Now != null && missions13.MarkerCount > 0 && n < max)
            {
                var m = missions13.Markers[0];
                into[n++] = new Feed21Host.Reminder
                {
                    kind = Feed21Host.RemMission,
                    title = missions13.Now.Texts[missions13.Now.Title],
                    sub = "Active mission",
                    pos = new Vector2(m.X, m.Y)
                };
                return;
            }
            if (missions13.State != A13.State.Idle || missions13HasStart == null || missions13Starts == null) return;
            for (int i = 0; i < missions13HasStart.Length && n < max; i++)
            {
                if (!missions13HasStart[i] || !Missions13Waiting(i)) continue;
                var a = missions13Book.Activities[i];
                into[n++] = new Feed21Host.Reminder
                {
                    kind = Feed21Host.RemMission,
                    title = a.Texts[a.Title],
                    sub = "Open mission",
                    pos = missions13Starts[i]
                };
            }
        }

    }

    public sealed partial class Side15Host
    {
        internal static Side15Host FeedLive21 => side15Live;
        internal int FeedJumpsFound21 => side15JumpsFound;
        internal bool FeedBusy21 => side15RaceOn || side15JobOn;
        internal bool FeedFindsReady21 => side15FindsReady;

        // Near the first find of the set that is still out there: about 60 m off, so it stays a hunt.
        internal bool FeedFindHint21(int set, out Vector2 at)
        {
            at = default;
            if (!side15FindsReady) return false;
            for (int i = set * 8; i < set * 8 + 8 && (uint)i < (uint)side15FindAt.Length; i++)
                if (side15FindBit[i] == 0) { at = side15FindAt[i] + new Vector2(46f, -38f); return true; }
            return false;
        }

        internal int FeedRaceCount21 => Side15RaceCount;

        internal bool FeedRaceStart21(int i, out Vector2 start)
        {
            start = default;
            if (!side15RaceBuilt || (uint)i >= (uint)Side15RaceCount) return false;
            if (side15RacePath[i] == null || side15RacePath[i].Count < 2) return false;
            start = side15RaceStart[i];
            return true;
        }

        internal string FeedRaceName21(int i) => (uint)i < (uint)Side15RaceName.Length ? Side15RaceName[i] : "Street race";

        internal int FeedRaceAvail21(int i)
        {
            if ((uint)i >= (uint)Side15RaceCount) return 0;
            return Math.Max(0, Side15RacePrize[i] - side15RacePaid[i]);
        }

        internal int FeedRaceStamp21()
        {
            int h = side15RaceBuilt ? 17 : 3;
            for (int i = 0; i < Side15RaceCount; i++) h = unchecked(h * 31 + side15RacePaid[i]);
            return h;
        }
    }

    public sealed partial class Homes16Host
    {
        internal static Homes16Host FeedLive21 => homes16Live;
        internal bool FeedReady21 => homes16Ready;
        internal bool FeedOpen21 => homes16Open;
        internal int FeedOwned21 => homes16Owned;
        internal int FeedEventPlace21 => homes16EventPlace;
        internal int FeedEventKind21 => homes16EventKind;
        internal int FeedTill21(int i) => (uint)i < (uint)homes16Till.Length ? homes16Till[i] : 0;
        internal bool FeedLimp21(int i) => (uint)i < (uint)homes16Limp.Length && homes16Limp[i] != 0;

        internal int FeedStamp21()
        {
            int h = homes16Owned ^ (homes16EventPlace * 97) ^ (homes16EventKind * 13);
            for (int i = 0; i < homes16Till.Length; i++) h = unchecked(h * 31 + homes16Till[i] + homes16Limp[i] * 7);
            return h;
        }
    }

    public sealed partial class Shops15Host
    {
        internal static Shops15Host FeedLive21 => shops15Live;
        internal bool FeedOpen21 => shops15Open;
        internal int FeedKind21 => shops15Kind;
    }
}
