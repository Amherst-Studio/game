using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Cast, posts and comments for the Quad phone app.
    // All place coordinates are taken directly from existing tables in the codebase.
    public static class Feed21Posts
    {
        public const byte KindGeneral = 0;
        public const byte KindChase = 1;
        public const byte KindCrash = 2;
        public const byte KindStunt = 3;
        public const byte KindRaceWin = 4;
        public const byte KindRaceLoss = 5;
        public const byte KindRain = 6;
        public const byte KindFog = 7;
        public const byte KindNight = 8;
        public const byte KindMarket = 9;
        public const byte KindProtest = 10;
        public const byte KindSkydive = 11;
        public const byte KindShop = 12;
        public const byte KindLook = 13;
        public const byte KindGarage = 14;
        public const int KindCount = 15;

        public readonly struct Person
        {
            public readonly string name, handle, initials;
            public readonly Color color;
            public Person(string name, string handle, string initials, float r, float g, float b)
            {
                this.name = name;
                this.handle = handle;
                this.initials = initials;
                color = new Color(r, g, b);
            }
        }

        public readonly struct Post
        {
            public readonly int author;
            public readonly byte kind;
            public readonly int baseHearts;
            public readonly string text;
            public readonly bool hasPlace;
            public readonly string placeName;
            public readonly Vector2 placePos;
            public readonly int raceIndex; // >= 0 resolves live Side15 race start when available
            public readonly int commentStart;
            public readonly int commentCount;
            public readonly int findSet;    // >= 0 points near a find of that Side15 set that is still out there
            public readonly sbyte company;  // market posts: the company named, -1 for none
            public readonly sbyte sign;     // market posts: +1 up, -1 down, 0 either way
            public Post(int author, byte kind, int baseHearts, string text, bool hasPlace, string placeName, Vector2 placePos, int raceIndex, int commentStart, int commentCount,
                int findSet = -1, int company = -1, int sign = 0)
            {
                this.findSet = findSet;
                this.company = (sbyte)company;
                this.sign = (sbyte)sign;
                this.author = author;
                this.kind = kind;
                this.baseHearts = baseHearts;
                this.text = text;
                this.hasPlace = hasPlace;
                this.placeName = placeName;
                this.placePos = placePos;
                this.raceIndex = raceIndex;
                this.commentStart = commentStart;
                this.commentCount = commentCount;
            }
        }

        public readonly struct Comment
        {
            public readonly int author;
            public readonly string text;
            public Comment(int author, string text)
            {
                this.author = author;
                this.text = text;
            }
        }

        // Cast indices
        const int Dale = 0;      // Over-invested parking-ticket guy
        const int Pembrook = 1;  // Professor in grading despair
        const int Hank = 2;      // Dairy farmer with one famous cow (Duchess)
        const int Treble = 3;    // A cappella group nobody asked for
        const int Gerry = 4;     // Landlord with "cozy" basements
        const int Raccoon = 5;   // Pleasant Street raccoon account
        const int Frat = 6;      // Frat that just discovered "philanthropy"
        const int Miriam = 7;    // Town meeting regular (points of order)
        const int Vern = 8;      // Conspiracy uncle (library is sinking)
        const int Saffron = 9;   // Barista poet
        const int Toby = 10;     // Rotary / traffic obsessive
        const int Nadia = 11;    // 9th-year grad student
        const int Biff = 12;     // Retired gym coach / 5 AM jogger
        const int Marge = 13;    // Farm-stand perfectionist & gossip
        const int Devon = 14;    // Bay Street mechanic
        const int Chloe = 15;    // Sophomore thrift "curator"
        const int Wally = 16;    // Plow & pothole philosopher
        const int Cho = 17;      // Geology professor debunking Vern
        const int Bramwell = 18; // Record shop snob
        const int Tessa = 19;    // Moralizing year-round cyclist
        const int Lenny = 20;    // Night-shift cab driver
        const int Faye = 21;     // Aggressive Puffer's Pond birdwatcher
        const int Gordy = 22;    // Amateur Valley exchange day-trader
        const int Jules = 23;    // Campus radio DJ & zine snob
        const int Stu = 24;      // Leaf-blower suburban lawn absolutist
        const int Dottie = 25;   // Owner of Barnaby the freeloading cat
        const int Rico = 26;     // 1:30 AM pizza-line correspondent
        const int Patrice = 27;  // Hedge-height & porch-etiquette critic
        const int Ollie = 28;    // No-brakes campus longboarder
        const int Alerts = 29;   // Parody civic scanner with binoculars

        public static readonly Person[] Cast =
        {
            new Person("Dale Kowalski",     "@meterwarden",     "DK", .17f, .36f, .52f),
            new Person("Prof. Pembrook",    "@pembrook_lit",    "AP", .36f, .24f, .43f),
            new Person("Hank Breckenridge", "@breckdairy",      "HB", .24f, .43f, .25f),
            new Person("The Treble Makers", "@treblemakers",    "TM", .55f, .23f, .42f),
            new Person("Gerry Vance",       "@vanceprops",      "GV", .48f, .36f, .18f),
            new Person("Pleasant Raccoon",  "@trashbandit01002","PR", .29f, .31f, .34f),
            new Person("Lawn Chair House",  "@lch_philanthropy","LC", .62f, .23f, .20f),
            new Person("Miriam Osgood",     "@pointoforder",    "MO", .18f, .42f, .43f),
            new Person("Uncle Vern",        "@vernsinkwatch",   "UV", .43f, .32f, .20f),
            new Person("Saffron Bell",      "@pour_over_verse", "SB", .49f, .27f, .35f),
            new Person("Toby Callahan",     "@rotarywatch",     "TC", .20f, .36f, .46f),
            new Person("Nadia Al-Mansoor",  "@quietcar_nadia",  "NA", .23f, .48f, .38f),
            new Person("Coach Harlowe",     "@biff_runs_it",    "BH", .62f, .35f, .14f),
            new Person("Marge Lindholm",    "@marge_bakes",     "ML", .56f, .28f, .24f),
            new Person("Devon Park",        "@devon_fixes",     "DP", .23f, .31f, .48f),
            new Person("Chloe Vance-Ruiz",  "@chloe_thrifts",   "CV", .41f, .31f, .54f),
            new Person("Wally Griggs",      "@wally_plows",     "WG", .31f, .39f, .26f),
            new Person("Dr. Evelyn Cho",    "@cho_geology",     "EC", .17f, .42f, .34f),
            new Person("Bramwell",          "@bramwell_vinyl",  "BR", .37f, .22f, .26f),
            new Person("Tessa Kowal",       "@tessa_bikes",     "TK", .16f, .45f, .50f),
            new Person("Lenny Okafor",      "@lenny_cabs",      "LO", .54f, .42f, .15f),
            new Person("Faye Bellamy",      "@faye_birds",      "FB", .27f, .42f, .31f),
            new Person("Gordy Pratt",       "@gordy_tape",      "GP", .14f, .35f, .29f),
            new Person("Jules Ferreira",    "@jules_zines",     "JF", .53f, .25f, .35f),
            new Person("Stu McAllister",    "@stu_mows",        "SM", .31f, .43f, .21f),
            new Person("Dottie Hargrove",   "@dottie_cat",      "DH", .48f, .31f, .45f),
            new Person("Rico Delgado",      "@rico_nights",     "RD", .39f, .24f, .46f),
            new Person("Patrice Vance",     "@patrice_porch",   "PV", .23f, .35f, .41f),
            new Person("Ollie Mercer",      "@ollie_skates",    "OM", .57f, .32f, .17f),
            new Person("Unofficial Alerts", "@unofficial01002", "UA", .58f, .20f, .18f),
        };

        public static readonly Post[] All;
        public static readonly Comment[] Comments;
        public static readonly int[][] ByKind;

        static Feed21Posts()
        {
            var posts = new List<Post>(160);
            var cmts = new List<Comment>(320);

            void Add(int who, byte kind, int hearts, string text, params (int w, string t)[] replies)
            {
                int start = cmts.Count;
                for (int i = 0; i < replies.Length; i++) cmts.Add(new Comment(replies[i].w, replies[i].t));
                posts.Add(new Post(who, kind, hearts, text, false, "", Vector2.zero, -1, start, replies.Length));
            }

            void Place(int who, int hearts, string text, string placeName, Vector2 pos, int raceIdx, params (int w, string t)[] replies)
            {
                int start = cmts.Count;
                for (int i = 0; i < replies.Length; i++) cmts.Add(new Comment(replies[i].w, replies[i].t));
                posts.Add(new Post(who, KindGeneral, hearts, text, true, placeName, pos, raceIdx, start, replies.Length));
            }

            void Stock(int who, int hearts, int company, int sign, string text, params (int w, string t)[] replies)
            {
                int start = cmts.Count;
                for (int i = 0; i < replies.Length; i++) cmts.Add(new Comment(replies[i].w, replies[i].t));
                posts.Add(new Post(who, KindMarket, hearts, text, false, "", Vector2.zero, -1, start, replies.Length, -1, company, sign));
            }

            void Finds(int who, int hearts, string text, string placeName, Vector2 pos, int set, params (int w, string t)[] replies)
            {
                int start = cmts.Count;
                for (int i = 0; i < replies.Length; i++) cmts.Add(new Comment(replies[i].w, replies[i].t));
                posts.Add(new Post(who, KindGeneral, hearts, text, true, placeName, pos, -1, start, replies.Length, set));
            }

            // ============================================================
            // REACTIVE POSTS (53 total — one third of the feed)
            // ============================================================

            // --- Chase / Wanted (5) ---
            Add(Alerts, KindChase, 41,
                "Multiple cruisers out at speed. Please move your scooters off the curb.",
                (Toby, "One of them cut the rotary clean. Better form than any commuter."),
                (Dale, "Do not care how fast they are going, that sedan still owes $25 on Boltwood."),
                (Lenny, "Half my fares just leaned out the window to watch."));

            Add(Dale, KindChase, 19,
                "Someone blew past me with sirens behind them. I still got the plate. Running from the law does not void a meter.",
                (Devon, "Dale, you have got to take one weekend off."),
                (Rico, "You are the final boss of this town."));

            Add(Lenny, KindChase, 34,
                "Two cruisers just boxed a guy in while my fare asked if Amherst is always this cinematic.",
                (Marge, "Tell your fare the quiet part costs extra."),
                (Rico, "Free dinner theater right outside the slice window."));

            Add(Tessa, KindChase, 22,
                "A high-speed chase went past my bike lane and somehow the guy fleeing used a turn signal before the SUVs did.",
                (Ollie, "Finally, a fugitive with manners."),
                (Biff, "Good cardio for the officers on foot."));

            Add(Raccoon, KindChase, 63,
                "Sirens rattled my favorite bin behind my alley. Lost a perfectly good bagel to the panic. This town is lawless.",
                (Dottie, "Barnaby came home smelling like burnt rubber and smugness."),
                (Alerts, "We are logging the bagel as collateral damage."));

            // --- Crash (5) ---
            Add(Devon, KindCrash, 38,
                "Heard a bumper meet a curb three blocks away. Putting the coffee on. Somebody is visiting Bay Street shortly.",
                (Gordy, "Long BAYR. Every crunch is a quarterly dividend."),
                (Wally, "Check the tie rods. They always say it only tapped the stone."));

            Add(Toby, KindCrash, 27,
                "Fresh skid marks and a loose hubcap in the road. Nobody ever reads the yield triangle until steel bends.",
                (Miriam, "Point of order: that hubcap is now municipal litter."),
                (Wally, "I will toss it in the truck bed on my afternoon loop."));

            Add(Gordy, KindCrash, 16,
                "Just watched a fender fold like a cheap syllabus. Harbrook Mutual adjusters are about to earn their lunch.",
                (Devon, "Do not worry, they will still blame the pothole."));

            Add(Marge, KindCrash, 29,
                "A car clipped the corner so hard my pie tins rattled on the rack. Check your mirrors, people.",
                (Patrice, "If they touched my boxwood hedge I am calling a special session."),
                (Hank, "Duchess did not even blink. That cow has nerves of cast iron."));

            Add(Alerts, KindCrash, 31,
                "Crash reported. Four witnesses, five versions, one man selling the hubcap.",
                (Lenny, "Ten-minute delay because four drivers needed a clear photo."));

            // --- Stunt / Big Jump (4) ---
            Add(Ollie, KindStunt, 52,
                "A whole car just left the ground and came back on purpose. Meanwhile I hit one acorn and eat asphalt.",
                (Devon, "Those shock absorbers are writing their will right now."),
                (Biff, "Great hang time. Terrible spine hygiene."),
                (Frat, "We are adding car jumps to next semester's calendar, under academics."));

            Add(Alerts, KindStunt, 44,
                "Reports of an airborne vehicle. This is not an approved town traffic-calming device.",
                (Miriam, "Point of order: was a permit pulled for vertical travel?"),
                (Wally, "Whoever that was knows their grade math."));

            Add(Hank, KindStunt, 48,
                "A car went flying by loud enough to wake Duchess. She gave it a six out of ten.",
                (Faye, "You scattered three cedar waxwings. I hope the air time was worth it."));

            Add(Gordy, KindStunt, 23,
                "Amherst is a stunt reel now. Buying Trackmill Tyres before their treads peel off.",
                (Toby, "At least they cleared the crosswalk without stopping in it."));

            // --- Won Race (4) ---
            Add(Lenny, KindRaceWin, 37,
                "Four cars came screaming off the line and one left the other three eating exhaust. Nobody tell Dale.",
                (Dale, "I already heard them. I am lacing my boots."),
                (Ollie, "Whoever it was, I need a tow up the hill on Tuesdays."));

            Add(Devon, KindRaceWin, 41,
                "Word around the bays is somebody just took first in a street race and actually kept all four tires on the rim.",
                (Gordy, "Trackmill stock is smiling today."),
                (Biff, "Did they stretch? Nobody ever says if they stretched."));

            Add(Rico, KindRaceWin, 28,
                "Someone just won a street race and is now driving like they own the zip code.",
                (Chloe, "Honestly kind of iconic. Terrible for my study walk though."));

            Add(Alerts, KindRaceWin, 33,
                "Street race over. The winner waved. Everyone else is now explaining it to a passenger.",
                (Toby, "Cleaner merges than Tuesday at 5 PM."));

            // --- Lost Race (4) ---
            Add(Devon, KindRaceLoss, 35,
                "A driver just came off the race course smelling like cooked brakes and wounded pride. Better luck tomorrow.",
                (Lenny, "Saw them sitting at a green light staring at the steering wheel."));

            Add(Rico, KindRaceLoss, 26,
                "Losing a street race is just winning with worse gas mileage.",
                (Ollie, "At least they did not wrap it around a phone pole."),
                (Frat, "We would have won if our hatchback had four matching tires."));

            Add(Biff, KindRaceLoss, 18,
                "A racer finished, did not win, and drove home in third gear. That is a mindset problem.",
                (Nadia, "I have had a mindset problem since year five, Coach. It has tenure."));

            Add(Toby, KindRaceLoss, 21,
                "You cannot win a street race if you brake like you are hauling loose soup. Better lines next time.",
                (Marge, "Leave my soup out of your driving commentary, Toby."));

            // --- Rain (4) ---
            Add(Saffron, KindRain, 31,
                "Rain on the shop glass / forty umbrellas inside out / nobody tips in a downpour.",
                (Nadia, "You spelled wet shoes wrong, Saffron."),
                (Raccoon, "Wet cardboard tastes awful. Terrible weather for dining."));

            Add(Wally, KindRain, 24,
                "First real rain and the whole town forgot wipers have more than one setting. Puddles on Pleasant are shin-deep.",
                (Tessa, "My fenders work fine. Everyone in a dry cabin still looks miserable."));

            Add(Pembrook, KindRain, 39,
                "Rain started ten minutes before lecture. Attendance dropped 64 percent. Apparently literature is water-soluble.",
                (Chloe, "In my defense, my vintage suede boots are irreplaceable."),
                (Nadia, "Your TA is also considering dissolving into the quad."));

            Add(Hank, KindRain, 45,
                "Good rain for the east pasture. Duchess refuses to leave the barn until someone holds a golf umbrella over her.",
                (Marge, "I would also like an umbrella holder. Is that cow hiring?"));

            // --- Fog (4) ---
            Add(Vern, KindFog, 37,
                "Valley fog this thick is not weather. They are hiding how many inches the library dropped overnight.",
                (Cho, "Vern, it is radiation fog over a river valley. Go back inside."),
                (Alerts, "Visibility down to two porch lengths. Drive with lights on."));

            Add(Faye, KindFog, 25,
                "Thick fog on Puffer's Pond. Cannot see a single heron, just a guy skipping rocks into the void.",
                (Saffron, "Sounds peaceful. Writing a poem about the void guy."));

            Add(Toby, KindFog, 29,
                "Fog so thick nobody can see my hand signals. That has never been the reason before.",
                (Devon, "Job security for Bay Street, Toby."));

            Add(Lenny, KindFog, 22,
                "Fog rolled in so hard the campus towers vanished. Feels like driving through cold clam chowder.",
                (Rico, "Do not give the dining halls ideas."));

            // --- Night (4) ---
            Add(Rico, KindNight, 46,
                "Sun went down and the downtown line tripled instantly. Nothing unites Amherst like bad decisions after dark.",
                (Treble, "Catch our 10 PM surprise harmony outside the corner slice shop!"),
                (Rico, "Please threaten someone else's sidewalk."));

            Add(Raccoon, KindNight, 71,
                "Night shift has started. Every unlocked lid between Amity and Pine is now under federal inspection.",
                (Patrice, "I bought bungee cords specifically because of you."),
                (Raccoon, "Cute. Bring thicker rubber next week."));

            Add(Jules, KindNight, 20,
                "Late-night radio set starts now. Four hours of unlabeled cassette loops for the six insomniacs still awake.",
                (Nadia, "Five insomniacs and one raccoon listening through a vent."));

            Add(Lenny, KindNight, 32,
                "Headlights on, meters ticking. Everybody swears they live two minutes away until we hit South Amherst.",
                (Gerry, "South Amherst is practically downtown if you squint on the listing."));

            // --- Market Moves (8): company numbers are Market15Name in Market15.cs ---
            Stock(Gordy, 24, 0, -1,
                "Harbrook Mutual is down hard. I am calling it a discount, loudly, so I can hear it.",
                (Devon, "Maybe stop betting your lunch money on local insurance, Gordy."),
                (Nadia, "I have $11 in checking, is that enough for one share of soup?"));

            Stock(Gordy, 19, 10, 1,
                "Orchard Bell is up. Never underestimate a college town's panic-buying of butter.",
                (Hank, "Every time Orchard Bell bumps a point, Duchess asks for better hay."),
                (Marge, "Sell the rumor, buy the butter."));

            Stock(Marge, 28, 14, 1,
                "Millrace Power is up. My neighbor explains the grid over the fence now, and I have no reason left to go outside.",
                (Gordy, "It is called technical analysis, Marge. Look at the 1D sparkline."));

            Stock(Devon, 31, 2, 1,
                "Baywell Repair is up again. Tell me Amherst drivers are terrible without telling me.",
                (Toby, "Every curb hit on Main Street prints money for Baywell."));

            Stock(Bramwell, 17, 6, 0,
                "Watched a guy check Trackmill Tyres while blocking the jazz bin. It can wait two minutes.",
                (Gordy, "It was a limit order, Bramwell. Have some respect."));

            Stock(Gordy, 22, -1, 0,
                "The tape moved. I moved with it, in the wrong direction, at speed.",
                (Marge, "You could have stood still for free."));

            Stock(Pembrook, 27, -1, 0,
                "A student asked me what to buy. I teach poetry. He bought it anyway.",
                (Nadia, "Bought what? Arthur. Bought what?"));

            Stock(Nadia, 21, -1, 0,
                "Everyone on the quiet floor is refreshing the exchange. Loudly, somehow.",
                (Bramwell, "A library used to be for judging people in silence."));

            // --- Protest (4) ---
            Add(Miriam, KindProtest, 38,
                "A crowd has gathered downtown with cardboard signs and zero Robert's Rules compliance. I am drafting a motion.",
                (Alerts, "Traffic slowing near the Common. Megaphone battery at roughly 40 percent."),
                (Frat, "We brought bottled water. The sign says it is $3."),
                (Saffron, "A marcher ordered four oat cortados and left a flyer."));

            Add(Saffron, KindProtest, 29,
                "Chants echo off brick / marker ink bleeds on damp card / nobody buys decaf.",
                (Bramwell, "The rhythm is off by a beat. Embarrassing percussion."));

            Add(Pembrook, KindProtest, 44,
                "My whole seminar skipped class to march downtown, then emailed asking if holding a sign counts as participation.",
                (Nadia, "Depends whether they cited their slogan in Chicago style."));

            Add(Toby, KindProtest, 23,
                "Marchers crossed cleanly on the walk signal, which already puts them in the top 5 percent of Amherst road users.",
                (Dale, "Still checking the meters behind them. Civic duty never pauses."));

            // --- Skydive (3) ---
            Add(Alerts, KindSkydive, 61,
                "Multiple callers report a person floating down into town under a canopy. Not on the select board calendar.",
                (Vern, "They are surveying the sinkhole from above. I told everybody."),
                (Faye, "My binoculars were aimed at a red-tailed hawk and instead I got sneakers."));

            Add(Hank, KindSkydive, 54,
                "A kid just dropped out of the sky near the fields. Duchess stared straight up for five minutes and walked away.",
                (Ollie, "Okay, that beats bombing the campus hill."),
                (Faye, "Nothing scares the meadowlarks quite like falling sneakers."));

            Add(Pembrook, KindSkydive, 47,
                "A person just parachuted past my office window and somehow still arrived on campus earlier than my 10 AM section.",
                (Chloe, "Parking is impossible, honestly air drop makes sense."));

            // --- Money Spent (4): food and homes, barber and clothes, garage ---
            Add(Marge, KindShop, 25,
                "Someone paid full price today and did not sigh once. We are watching them.",
                (Saffron, "Probably bought the expensive plate and still asked for extra napkins."));

            Add(Chloe, KindLook, 33,
                "Saw someone drop real money on a new look today. Finally, one fewer free tote shirt in this town.",
                (Bramwell, "A new jacket does not fix bad taste in records."));

            Add(Devon, KindGarage, 36,
                "Real money just got spent on a car in a gravel town. By Friday the car will have met the gravel.",
                (Dale, "It still gets a bright yellow envelope on the wiper."));

            Add(Gerry, KindShop, 18,
                "People out here spending cash at every counter in town instead of saving for a charming 140-square-foot basement unit.",
                (Nadia, "Gerry, the toaster and the shower share a circuit breaker."));

            // ============================================================
            // PLACE-LINKED POSTS (28 total — exact coordinates from code)
            // ============================================================

            // --- Race Starts (4) — Side15Races.cs: Side15BuildRaces ---
            Place(Lenny, 36,
                "Cars keep idling by the Mill River sprint arch after lunch. If you think your coupe is quick, prove it there.",
                "Mill River sprint", new Vector2(-250f, -400f), 0, // Side15Races.cs: mill
                (Devon, "Check your coolant before you line up."),
                (Toby, "Please use the turn lane when you finish."));

            Place(Rico, 42,
                "Night lantern run starts right off Pleasant. Loud exhausts, nervous engines, and three rivals who hate losing.",
                "Night lantern run", new Vector2(-400f, 1500f), 2, // Side15Races.cs: pleasant
                (Dale, "I will be waiting with a clipboard at the finish."),
                (Lenny, "Clear the intersection before I haul my late fares through."));

            Place(Biff, 31,
                "Russell Street is flat and straight, and people still find a way to lose there. I blame breakfast.",
                "Russell Street dash", new Vector2(-3307f, 3814f), 3, // Side15Races.cs: russell
                (Gordy, "Long TRAC every time somebody lines up on Russell."),
                (Wally, "I patched that straight last month, do not chew it up."));

            Place(Ollie, 39,
                "People have been running the Campus ring again. Fast corners around Massachusetts Ave if you like your doors intact.",
                "Campus ring", new Vector2(-1155f, 83f), 4, // Side15Races.cs: campus
                (Tessa, "Stay out of the bike gutter when you dive into the turn."));

            // --- Stunt Ramps (4) — Side15Stunts.cs: Side15JumpTable ---
            Place(Ollie, 49,
                "Some maniac nailed a full wooden kicker onto Blue Hills Road. Hit it near 55 if you want to see over the hedges.",
                "Blue Hills Road jump", new Vector2(-1105.4f, 1897.2f), -1, // Side15Stunts.cs: Side15JumpTable[0]
                (Devon, "Bring your own alignment rack."),
                (Patrice, "That ramp is three inches over the neighborhood aesthetic guideline."));

            Place(Frat, 34,
                "Found a massive wooden ramp on Stadium Drive. We are calling our afternoon jump session a lab.",
                "Stadium Drive jump", new Vector2(-2052.5f, 1418.4f), -1, // Side15Stunts.cs: Side15JumpTable[4]
                (Pembrook, "None of you are engineering majors."),
                (Alerts, "We can hear the oil pans from here."));

            Place(Devon, 41,
                "There is a timber ramp sitting on Mullins Way that keeps sending me strut work. Approach straight or walk home.",
                "Mullins Way jump", new Vector2(-1783.5f, 409.3f), -1, // Side15Stunts.cs: Side15JumpTable[6]
                (Lenny, "Watched a pickup clear it clean at dusk."));

            Place(Wally, 29,
                "Big wooden kicker out on Rocky Hill Road. Cleared the sightline myself, mostly so nobody lands in my ditch.",
                "Rocky Hill Road jump", new Vector2(-2669.9f, 1918.5f), -1, // Side15Stunts.cs: Side15JumpTable[9]
                (Hank, "Good run-up out there if your springs are young."));

            // --- Hidden Finds Areas (4) — Side15Finds.cs: the set number picks the live hint, the point is that set's fallback anchor ---
            Finds(Faye, 28,
                "Odd glowing trinkets keep turning up in the grassy pockets around town. Look off the pavement.",
                "Park finds area", new Vector2(-200f, -600f), 0, // Side15Finds.cs: Side15FillParks
                (Raccoon, "I tried chewing one. Zero calories. Hard pass."),
                (Jules, "Pretty sure it is an uncredited sculpture thesis."));

            Finds(Dottie, 33,
                "Barnaby came home from the rooftops staring at shiny markers tucked near the eaves. Look up.",
                "Rooftop finds area", new Vector2(-380f, 1560f), 1, // Side15Finds.cs: Side15FillRoofs
                (Gerry, "If it is on my roof, I am charging it $950 a month."));

            Finds(Faye, 37,
                "Odd markers are tucked along the trails and shores around Puffer's Pond. Keep your voice down if you look.",
                "Puffer's Pond shore", new Vector2(-355f, -2857f), 2, // Side15Finds.cs: Side15FillPonds
                (Biff, "Great loop for a 6 AM run and a scavenger hunt."));

            Finds(Vern, 35,
                "Strange glowing shapes spotted up on the higher roads. Probably tracking the bedrock tilt.",
                "Overlook finds area", new Vector2(662f, -1016f), 4, // Side15Finds.cs: Side15FillOverlooks
                (Cho, "Vern, those are not tectonic sensors."),
                (Vern, "That is exactly what a geologist would say."));

            // --- Encounter destinations (3) — Events16Kinds.cs: where rides are taken, not where they begin ---
            Place(Devon, 30,
                "Every stranded driver in town gets dropped at my yard on Bay Street. None of them were speeding. All of them were speeding.",
                "Bay Street yard", new Vector2(-402.82f, 1475.02f), -1, // Events16Kinds.cs: Events16Yards[0]
                (Lenny, "I drop them off. I do not hear confessions for free."));

            Place(Nadia, 26,
                "Every late student in town asks to be dropped at the campus gate. Not the exam. The gate. The rest is on them.",
                "Campus gate", new Vector2(-1065f, 67f), -1, // Events16Kinds.cs: Events16CampusGate
                (Pembrook, "My exam started twelve minutes ago. Let them sprint."));

            Place(Marge, 24,
                "The Hadley yard is where dead cars go to be looked at and sighed over. I sell pie across from the sighing.",
                "Hadley repair yard", new Vector2(-2689f, 3491f), -1, // Events16Kinds.cs: Events16Yards[2]
                (Hank, "The pie is the only thing over there that starts every morning."));

            // --- Shops (5) — Shops15Places.cs: All ---
            Place(Saffron, 38,
                "Hearth and Kettle on Main still serves the only tea in town that makes you walk faster out of pure caffeine fear.",
                "Hearth and Kettle", new Vector2(-374.7f, 1580.4f), -1, // Shops15Places.cs: All[0]
                (Nadia, "Their $7 tea carried my entire chapter three."),
                (Biff, "Real athletes drink broth."));

            Place(Rico, 51,
                "Lantern Slice has a $3 slice and one working stool. I have seen friendships end over the stool.",
                "Lantern Slice", new Vector2(-387.2f, 1532.3f), -1, // Shops15Places.cs: All[2]
                (Frat, "Can confirm. Saved our whole Saturday."),
                (Raccoon, "Their back alley deserves a dress code."),
                (Nadia, "Basically the fifth food group during finals."));

            Place(Chloe, 34,
                "Comb and Collar asked what I wanted. I said effortless. It took two hours.",
                "Comb and Collar", new Vector2(-413.37f, 1664.1f), -1, // Shops15Places.cs: All[8]
                (Bramwell, "Clean work, terrible playlist."));

            Place(Devon, 43,
                "A repair is $85. Telling me it was already like that is free, and I hear it nine times a day.",
                "Bay Street Motors", new Vector2(-426.2f, 1473.4f), -1, // Shops15Places.cs: All[11]
                (Lenny, "It was already like that."));

            Place(Marge, 32,
                "North Loaf calls that a biscuit. I drove up to Montague Road to be angry in person. Bought six.",
                "North Loaf", new Vector2(-1320.9f, -2309.1f), -1, // Shops15Places.cs: All[6]
                (Hank, "Stopped by after milking. Two thumbs up."));

            // --- Homes & Businesses For Sale (4) — Homes16Places.cs: All ---
            Place(Gerry, 21,
                "Kettle Rooms near campus edge is up for grabs at $1,500. Cozy lower-level vibe, natural concrete acoustics.",
                "Kettle Rooms", new Vector2(-561.8f, 1094.9f), -1, // Homes16Places.cs: All[0]
                (Nadia, "Natural concrete acoustics means you hear the boiler sneeze."),
                (Gerry, "Character is priceless, Nadia."));

            Place(Gerry, 19,
                "Churchill Loft downtown is listed at $8,000. Two parking bays, walking distance to every parking ticket Dale writes.",
                "Churchill Loft", new Vector2(-158f, 1644.9f), -1, // Homes16Places.cs: All[1]
                (Dale, "I patrol Churchill twice an hour. Fair warning."));

            Place(Hank, 40,
                "East Field Farmhouse in South Amherst is on the market. Pricey at $180,000, but six bays and zero a cappella.",
                "East Field Farmhouse", new Vector2(964f, 5574.6f), -1, // Homes16Places.cs: All[5]
                (Treble, "Challenge accepted. We have cars."),
                (Hank, "We have electric fences."));

            Place(Bramwell, 36,
                "Needle and Sleeve on South Pleasant is looking for a buyer. If you turn it into a juice bar I am leaving the state.",
                "Needle and Sleeve", new Vector2(-413.34f, 1676.5f), -1, // Homes16Places.cs: All[9]
                (Jules, "Keep the tape rack or we riot."));

            // --- Viewpoints & Landmarks (4) — CollegeRow.cs, StreetFinder.cs, Downtown.cs ---
            Place(Saffron, 44,
                "Walked up to Memorial Hill at sunset. Even the people talking loudly on speakerphone went quiet for ten seconds.",
                "Memorial Hill", new Vector2(-161.1f, 2191.23f), -1, // CollegeRow.cs: CollegeRow[2]
                (Faye, "Best ridge view in town when the hill is clear."),
                (Jules, "Great spot to brood with a thermos of lukewarm tea."));

            Place(Faye, 47,
                "Water is pouring hard over Puffer's Pond waterfall today. Stand on the Mill Street bridge rail and breathe.",
                "Puffer's Pond waterfall", new Vector2(-390.35f, -2849.8f), -1, // StreetFinder.cs: Waterfall
                (Ollie, "Solid spot to sit after wiping out on State Street."));

            Place(Vern, 39,
                "Look at the granite walk at Jones Library yourself. Half an inch lower than Tuesday. Bring a spirit level.",
                "Jones Library", new Vector2(-483.5f, 1575.55f), -1, // Downtown.cs: libraries[1]
                (Cho, "Your spirit level is from 1974 and has an air bubble the size of a grape."),
                (Vern, "Big Geology is scared of the truth."));

            Place(Miriam, 27,
                "Amherst Town Hall steps are clear for tonight's bylaw hearing. Please bring three copies of every objection.",
                "Amherst Town Hall", new Vector2(-329.29f, 1608.839f), -1, // StreetFinder.cs: HallName
                (Stu, "If item 4 is leaf blowers again, I am bringing two blowers as exhibits."));

            // ============================================================
            // EVERYDAY AMHERST SATIRE POSTS (72 total)
            // ============================================================

            Add(Dale, KindGeneral, 28,
                "Chalked 44 tires before 9 AM. Five people tried the 'just grabbing coffee' plea. The law does not drink lattes.",
                (Saffron, "You literally ticketed the delivery van bringing our oat milk."),
                (Dale, "Oat milk can walk thirty feet like everybody else."));

            Add(Dale, KindGeneral, 35,
                "Two inches over the white line is not 'basically in the space.' It is anarchy with a hatchback.",
                (Toby, "Rare Dale W. Stay between the stripes."));

            Add(Dale, KindGeneral, 19,
                "Putting your hazards on does not turn a loading zone into your personal driveway. That button only blinks, folks.",
                (Lenny, "Dale, we both know hazards grant 90 seconds of diplomatic immunity."),
                (Dale, "Try me, Lenny."));

            Add(Dale, KindGeneral, 24,
                "Found a note on a windshield saying 'I am a poor grad student.' Moved it slightly to fit the ticket underneath.",
                (Nadia, "That was my 2004 wagon, Dale. You have no soul."));

            Add(Pembrook, KindGeneral, 62,
                "Student cited 'a guy on a podcast' as a primary source. I stared at the ceiling for four full minutes.",
                (Nadia, "Wait until you see the bibliography that just says 'vibes and the internet.'"),
                (Chloe, "Okay but the podcast had really good audio quality."),
                (Bramwell, "Podcasts ruined reading and listening at the same time."));

            Add(Pembrook, KindGeneral, 54,
                "An essay today began: 'Since the dawn of time, people have lived in society.' I need a sabbatical and a boat.",
                (Cho, "Mine started with 'Rocks have existed for a very long time.' Stay strong."));

            Add(Pembrook, KindGeneral, 49,
                "Asked the class to read forty pages. Six students looked at me like I asked them to build a stone wall by hand.",
                (Biff, "Make them do twenty pushups per missing page. Fixes retention fast."));

            Add(Pembrook, KindGeneral, 41,
                "A freshman referred to the year 1998 as 'the late nineteen-hundreds.' I am going to walk into Puffer's Pond.",
                (Bramwell, "1998 was the last year anybody pressed decent vinyl anyway."));

            Add(Hank, KindGeneral, 74,
                "Duchess learned how to unlatch the feed gate again. She ate half a bale and stared at me like I work for her.",
                (Marge, "You do work for her, Hank."),
                (Dottie, "Barnaby and Duchess would run this town better than the board."),
                (Miriam, "Point of order: livestock cannot hold office without residency proof."));

            Add(Hank, KindGeneral, 58,
                "Tourists pulled over to take pictures of Duchess. She turned her back to them for twenty straight minutes. Proud dad.",
                (Faye, "Finally a local resident who respects quiet observation."));

            Add(Hank, KindGeneral, 46,
                "Milk truck arrived at 5:15. Nobody downtown was awake except Dale and one raccoon dragging a pizza box.",
                (Raccoon, "That box still had two crusts. Do not judge my commute."));

            Add(Hank, KindGeneral, 51,
                "Someone asked if Duchess is organic. She eats grass, hay, and once half a canvas glove. Make of that what you will.",
                (Saffron, "More candor than any menu downtown."));

            Add(Treble, KindGeneral, 12,
                "Flash harmony at the crosswalk in ten minutes! Nobody asked, everybody is getting six-part doo-wop anyway!",
                (Bramwell, "This should carry a minimum $300 fine."),
                (Toby, "Please clear the crosswalk before the light turns green."));

            Add(Treble, KindGeneral, 9,
                "Lost our beatboxer to organic chemistry. Auditions tonight: must own a vest and maintain terrifying eye contact.",
                (Jules, "I would rather listen to a faulty radiator for three hours."));

            Add(Treble, KindGeneral, 15,
                "We harmonized the crosswalk beep today and three pedestrians ran across early just to escape us. Standing ovation!",
                (Nadia, "That was fear, not applause."));

            Add(Treble, KindGeneral, 11,
                "Rehearsing our acoustic medley of early-2000s pop in the stairwell! Acoustics are crisp and nobody locked the door!",
                (Pembrook, "I am calling campus facilities right now."));

            Add(Gerry, KindGeneral, 14,
                "NEW LISTING: Sun-drenched lower-level studio! One window (faces gravel), built-in dehumidifier, $1,750 utilities not included.",
                (Nadia, "Sun-drenched means a flashlight works down there."),
                (Patrice, "The gravel is not even raked, Gerry."),
                (Raccoon, "I inspected the crawlspace last week. Three stars."));

            Add(Gerry, KindGeneral, 11,
                "People complain about 5-foot-9 ceilings like slouching is not totally in style right now. Cozy equals lower heating bills.",
                (Ollie, "I bonked my head twice just reading this post."));

            Add(Gerry, KindGeneral, 16,
                "Tenant asked why the bedroom door does not close past the radiator. Told him it is an open-concept historic layout.",
                (Devon, "My garage has better insulation and a nicer sink."));

            Add(Gerry, KindGeneral, 13,
                "Reminder to all renters: the sump pump hum is a complimentary white-noise machine. No extra charge.",
                (Raccoon, "Love that basement. Great entry gap by the dryer vent."));

            Add(Raccoon, KindGeneral, 82,
                "Hadley raccoons crossed the bridge last night talking tough. Sent them home with empty paws and bruised egos.",
                (Dottie, "Barnaby said he supervised from the fence."),
                (Alerts, "We are not dispatching officers for inter-town mammal disputes."),
                (Hank, "Tell them to stay away from the barn latch."));

            Add(Raccoon, KindGeneral, 69,
                "Dumpster behind North Pleasant: 9/10. Warm garlic knots, minimal rain damage, sturdy hinge. Would dine again.",
                (Rico, "You are eating better than the sophomores."));

            Add(Raccoon, KindGeneral, 64,
                "Whoever washed out their yogurt cup before recycling it: you have made a lifelong enemy on this block.",
                (Patrice, "That is literally the town guideline."),
                (Raccoon, "Your hydrangeas are next, Patrice."));

            Add(Raccoon, KindGeneral, 76,
                "Learned how to open the latch-top bins. Evolution comes for us all, Amherst.",
                (Wally, "I bolted two latches shut yesterday. Let us see what you have got."));

            Add(Frat, KindGeneral, 17,
                "Hosting our $3 Pancake Philanthropy on the front lawn Saturday! Proceeds go to awareness and replacing our front porch.",
                (Miriam, "Point of order: repairing your own porch is not a charitable trust."),
                (Patrice, "There is still a couch on that lawn from October."));

            Add(Frat, KindGeneral, 22,
                "Just found out you can call any loud Saturday a 'community philanthropy mixer' and people hesitate before complaining.",
                (Dale, "I do not hesitate."),
                (Pembrook, "Please look up the Greek root of philanthropy before Monday."));

            Add(Frat, KindGeneral, 19,
                "We raised $40 for the river. The river has not said thank you.",
                (Chloe, "Putting this energy on my resume immediately."));

            Add(Frat, KindGeneral, 14,
                "Does anyone have a spare megaphone for our quiet mindfulness hour? Asking for our social chair.",
                (Faye, "Do not bring that within two miles of the pond."));

            Add(Miriam, KindGeneral, 23,
                "Point of order: the sandwich board on South Pleasant encroaches 4.5 inches into the pedestrian easement. I brought tape.",
                (Saffron, "It says 'iced oat latte,' Miriam. Walk around it."),
                (Dale, "I admire the tape-measure commitment."));

            Add(Miriam, KindGeneral, 27,
                "Motion to table all casual conversation until the minutes from last Tuesday's parking subcommittee are ratified.",
                (Hank, "Motion to go outside and look at a tree, Miriam."),
                (Toby, "Seconding Hank's motion."));

            Add(Miriam, KindGeneral, 21,
                "A resident spoke for three minutes and fourteen seconds during a three-minute public comment slot. Chaos.",
                (Stu, "I was only halfway through defending my mulch blower."));

            Add(Miriam, KindGeneral, 25,
                "Point of personal privilege: if you clap at town meeting instead of raising a placard, you are eroding democracy.",
                (Jules, "Stricter than my punk basement shows."));

            Add(Vern, KindGeneral, 42,
                "Measured the library front steps again. Down another quarter inch since April. The whole building is heading for bedrock.",
                (Cho, "Vern, you measured from a different crack in the sidewalk."),
                (Vern, "The cracks are moving too, Evelyn. Wake up."),
                (Wally, "It is frost heave, Vern. Put the yardstick away."));

            Add(Vern, KindGeneral, 34,
                "Why does the library basement stay so cool in August? Because it is halfway to the old mill river tunnel. Think.",
                (Cho, "It is called thermal mass and air conditioning, Vern."));

            Add(Vern, KindGeneral, 38,
                "Counted seven heavy book carts going in this morning and zero coming out. They are weighing the foundation down on purpose.",
                (Nadia, "Those were my overdue interlibrary loans. Sorry, Vern."));

            Add(Vern, KindGeneral, 31,
                "Put a marble on the sidewalk by Amity Street. Rolled west. Case closed.",
                (Toby, "That is a drainage grade, Uncle Vern."));

            Add(Saffron, KindGeneral, 28,
                "He asked for 'just a regular coffee' / I handed him despair in 12 ounces / he tipped two dollars anyway.",
                (Hank, "Give me black coffee in a paper cup and keep the sonnet, kid."),
                (Lenny, "Two bucks on a black coffee is generous, stop complaining."));

            Add(Saffron, KindGeneral, 33,
                "Oat foam collapses / like a sophomore's fall schedule / at 8:02 AM.",
                (Pembrook, "Too real. Delete this."),
                (Chloe, "Feeling personally attacked while holding a warm cup."));

            Add(Saffron, KindGeneral, 26,
                "Wrote a three-stanza elegy on a pastry bag. Customer threw it straight into compost without reading line two.",
                (Raccoon, "I read it later. Middle stanza dragged."));

            Add(Toby, KindGeneral, 44,
                "If you stop INSIDE the Triangle roundabout to wave someone in, you should have to take the written test in public.",
                (Lenny, "Preach, Toby. Twice this morning already."),
                (Wally, "We painted giant white arrows and people treat them as suggestions."));

            Add(Toby, KindGeneral, 37,
                "Left turn out of North Pleasant at 4:45 PM is not driving, it is an exercise in spiritual patience.",
                (Tessa, "Passed twelve stuck sedans on my bike while smiling politely."));

            Add(Toby, KindGeneral, 30,
                "Watched a driver use the crosswalk paint as a stop bar, then look offended when pedestrians walked around the hood.",
                (Dale, "Send me the plate number next time."));

            Add(Nadia, KindGeneral, 48,
                "Year nine of a five-year doctorate. My advisor asked if I have considered 'tightening chapter two' since 2022.",
                (Pembrook, "You have not sent me the revised draft, Nadia."),
                (Nadia, "It is marinating, Arthur."));

            Add(Nadia, KindGeneral, 53,
                "Walked twenty minutes across campus for free department bagels. Only poppy-seed halves left. Still took three.",
                (Chloe, "Honestly the grad student survival instinct is unmatched."));

            Add(Nadia, KindGeneral, 39,
                "A man ate a crunchy apple on the quiet floor of Frost. Twelve people stared at them until they fled.",
                (Bramwell, "Justice still exists in small pockets."));

            Add(Biff, KindGeneral, 22,
                "5:15 AM six-miler down South Pleasant complete. Everybody still asleep is leaving daylight on the table.",
                (Rico, "I just got to sleep at 4:30, Coach. Let us live."),
                (Hank, "Some of us were already done milking by 5:15, Biff."));

            Add(Biff, KindGeneral, 25,
                "Saw three college kids jogging with iced coffees in hand. That is not training, that is a parade.",
                (Saffron, "Cold brew is a performance enhancer, Coach."));

            Add(Biff, KindGeneral, 19,
                "Calves do not care about your midterms. Hydrate, stretch, stop slouching over laptops.",
                (Nadia, "My spine is shaped like a question mark and it is too late now."));

            Add(Marge, KindGeneral, 41,
                "Somebody backed into the blue mailbox on East Pleasant and drove off like nobody has kitchen windows.",
                (Patrice, "It was a silver wagon. I have the make and model."),
                (Dale, "DM me the plate immediately, Patrice."));

            Add(Marge, KindGeneral, 36,
                "Apple pies are cooling on the sill. If Barnaby tries the screen door again he is getting sprayed with the mister.",
                (Dottie, "Barnaby was merely inspecting your ventilation, Marge."));

            Add(Marge, KindGeneral, 32,
                "People move here for 'small-town charm' and then look shocked when everybody knows what car they bought by noon.",
                (Lenny, "Saw the temporary tag at 9 AM, heard the price by 10:30."));

            Add(Devon, KindGeneral, 45,
                "Customer said the car 'just started making a tiny squeak.' Brake pads were down to hopes and prayers.",
                (Wally, "Route 9 is mostly inspection stickers holding cars together."),
                (Gordy, "Bullish on Ironwell Parts after reading this."));

            Add(Devon, KindGeneral, 38,
                "Friendly reminder: hitting a curb at 30 mph does not 'pop itself back out' if you turn the radio up.",
                (Frat, "Worked fine on our truck until last Tuesday though."));

            Add(Chloe, KindGeneral, 29,
                "Found a faded canvas jacket in a free pile on Lincoln. Steamed it, photographed it on brick: $74 archival workwear.",
                (Wally, "Wait. Did it have a grease stain on the left cuff? That was mine."),
                (Chloe, "Distressed patina adds $15, Wally."));

            Add(Chloe, KindGeneral, 34,
                "Move-out week is my harvest festival. Just scored a wooden stool and a lamp that only flickers when you breathe.",
                (Gerry, "I will buy both for my luxury basement unit."));

            Add(Wally, KindGeneral, 43,
                "Frost heave on Route 9 is back in the exact same spot it has owned since 1996. At this point it gets a vote.",
                (Miriam, "Point of order: potholes must reside here six months to vote."),
                (Devon, "Please do not fix it, Wally, it pays my shop rent."));

            Add(Wally, KindGeneral, 31,
                "Paved a smooth apron on Tuesday and somebody drove over the wet edge on Wednesday to save four seconds.",
                (Toby, "Classic Amherst shortcut math."));

            Add(Cho, KindGeneral, 37,
                "Bedrock under Amherst is solid Triassic sandstone and arkose. Nothing downtown is sinking. Please stop emailing me.",
                (Vern, "Triassic is just what they call it before it gives way."),
                (Pembrook, "Vern, please let Evelyn have one peaceful afternoon."));

            Add(Cho, KindGeneral, 29,
                "Students keep asking if Mount Holyoke is an active volcano. No, but I appreciate the optimism before finals.",
                (Ollie, "Would be sick for longboarding if it erupted though."));

            Add(Bramwell, KindGeneral, 26,
                "A kid came in asking for 'chill vinyl for studying.' Handed them a 1973 Swedish bassoon solo. Grow up.",
                (Jules, "I owned that one before it was a punishment."),
                (Nadia, "Jokes on you, I finished six pages listening to that bassoon."));

            Add(Bramwell, KindGeneral, 22,
                "If your turntable came in a suitcase from a department store, do not make eye contact with me in the shop.",
                (Chloe, "It matches my dorm rug, Bramwell, relax."));

            Add(Tessa, KindGeneral, 31,
                "Biked six miles in freezing headwind today. Passed four idling SUVs warming up for a three-block errand.",
                (Stu, "My heated seats do not apologize to anybody, Tessa."),
                (Biff, "Great grit in the wind, Tessa. Horrible posture though."));

            Add(Tessa, KindGeneral, 27,
                "A bell ring means 'passing on your left,' not 'jump directly left into my handlebars like a startled deer.'",
                (Biff, "Good lateral agility drill though."));

            Add(Lenny, KindGeneral, 46,
                "Picked up a guy pitching an app that 'disrupts walking.' He needed a ride four blocks because his shoes were new.",
                (Nadia, "He probably got seed funding before you dropped him off."),
                (Gordy, "What is the ticker symbol? Asking for a friend."));

            Add(Faye, KindGeneral, 33,
                "A barred owl was sitting right over the north trail until someone arrived playing music out of a phone speaker.",
                (Jules, "To be fair, the owl might appreciate experimental tape drone."),
                (Faye, "The owl left, Jules."));

            Add(Gordy, KindGeneral, 21,
                "Down $38 on the day. Not a loss, just building a high-conviction base in local soup and window glass.",
                (Marge, "You could have bought four loaves of bread and eaten them."),
                (Devon, "Nobody has ever gone hungry owning bread, Gordy."));

            Add(Jules, KindGeneral, 18,
                "New 12-page photocopied zine about Amherst bus shelters drops tonight. Edition of 15. Eight are going to my mom.",
                (Saffron, "Save me one. I will trade a stale scone."));

            Add(Stu, KindGeneral, 20,
                "Fired up the backpack blower at 7:01 AM sharp. Ordinance says 7:00. Precision is respect.",
                (Miriam, "My stopwatch read 6:59:48, Stuart. Expect a letter."),
                (Patrice, "Your clippings landed two inches onto my verge."));

            Add(Dottie, KindGeneral, 59,
                "Barnaby left at 8 AM slim and came home at 4 PM round as a squash. Whoever on Amity is feeding him salmon, confess.",
                (Marge, "It was half a cheddar biscuit, Dottie, do not flatter him."),
                (Raccoon, "He shook me down for half a turkey wrap too."),
                (Hank, "At this rate he will weigh more than a calf by November."));

            Add(Patrice, KindGeneral, 24,
                "Left a friendly laminated reminder on three porches about symmetrical pumpkin placement. Community standards matter.",
                (Frat, "We framed yours and hung it above the sink, thanks Patrice."));

            Add(Ollie, KindGeneral, 38,
                "Hit 28 mph bombing down from campus with no gloves. Walked into class shaking like a chihuahua. Felt alive.",
                (Devon, "Your knees are going to send you an invoice at age thirty."));

            Add(Alerts, KindGeneral, 49,
                "Caller reported a 'suspiciously confident turkey' blocking the crosswalk on East Pleasant. Units advised to yield.",
                (Hank, "Those wild turkeys have more authority than the select board."),
                (Dale, "No license plate, outside my jurisdiction."),
                (Toby, "That turkey signals more than most drivers."));

            All = posts.ToArray();
            Comments = cmts.ToArray();

            var buckets = new List<int>[KindCount];
            for (int k = 0; k < KindCount; k++) buckets[k] = new List<int>(16);
            for (int i = 0; i < All.Length; i++) buckets[All[i].kind].Add(i);
            ByKind = new int[KindCount][];
            for (int k = 0; k < KindCount; k++) ByKind[k] = buckets[k].ToArray();
        }
    }
}
