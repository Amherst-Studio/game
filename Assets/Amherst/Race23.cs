using System;
using System.Collections.Generic;
using System.Globalization;

namespace Amherst
{
    public enum RaceMood23 : byte { Grid, Race, Spin, Off, Finished, Out }
    public enum RaceEvent23 : byte { Go, Pass, Lead, Lap, Spin, Off, Touch, Finish, Over }

    public struct RaceNews23
    {
        public RaceEvent23 kind;
        public int who, other;
        public float time;
    }

    public sealed class RaceDriver23
    {
        public string name, about;
        public int body;
        public float skill, brave, steady, start, late;
        public string[] before, passing, passed, spun, won, lost;
    }

    public sealed class RaceTrack23
    {
        public float step, length, half;
        public float[] pace, bend;
    }

    public struct RaceCar23
    {
        public int driver;
        public float along, across, speed, slew, damage, best, lapStart, finish;
        public int lap, place;
        public RaceMood23 mood;
        public bool braking;
    }

    public sealed class Race23
    {
        public static readonly RaceDriver23[] Drivers = new RaceDriver23[]
        {
            new RaceDriver23
            {
                name = "Danny",
                about = "Fast, loud, late on the brakes, and never short on talk.",
                body = 14,
                skill = 0.972f, brave = 0.91f, steady = 0.40f, start = 0.84f, late = 0.50f,
                before = new[] { "If you hear me coming, it's already over.", "Brakes are for second place, bro.",
                    "I already know how this ends. You're cooked.", "Try to keep up. No pressure. Some pressure.",
                    "Nice day for a race. Nicer when I win it.", "Aight, less talking. Kidding, I never stop." },
                passing = new[] { "Coming through. Mind the paint, bro.", "Left, right, whatever. Just move.",
                    "That gap had my name on it.", "Thanks for the draft. Bet, I got it from here.",
                    "You blinked. Skill issue.", "Aight, see you at the finish." },
                passed = new[] { "Bet. Enjoy it while it lasts.", "Aight, cute pass. Do it again.",
                    "I let you have that. No cap.", "Fine. Wanted a look at your bumper anyway.",
                    "Don't get comfy up there, bro.", "Temporary. Lowkey embarrassing for you." },
                spun = new[] { "That was a demo. Of spinning.", "Track was slick. I'm sticking with that.",
                    "Nobody saw that. Bro, nobody saw that.", "I meant to do that. I did not.",
                    "Aight, my bad. That one's on me.", "Bruh." },
                won = new[] { "Told you. Easy.", "Another day, another W.",
                    "Pay up. I already spent it in my head.", "Good race, no cap. Better ending, though.",
                    "Rematch? Bet. Bring a faster car.", "And that's how we do it in this town." },
                lost = new[] { "You got lucky, bro. Straight up lucky.", "Second is just first with more talking.",
                    "I'm gonna remember this. No cap.", "Aight, good race. Wrong winner, but good race.",
                    "Don't let it go to your head. Too late.", "Next time I'm braking even later. Bet." }
            },
            new RaceDriver23
            {
                name = "Bah",
                about = "Few words, slow start, last lap is where he lives.",
                body = 13,
                skill = 0.970f, brave = 0.56f, steady = 0.98f, start = 0.20f, late = 1.00f,
                before = new[] { "Grid is set.", "I am ready.", "Hold steady.", "We race soon." },
                passing = new[] { "Coming through.", "Let me by.", "Moving up.", "On the left." },
                passed = new[] { "You are clear.", "Go ahead.", "I will wait.", "Fair pass." },
                spun = new[] { "I spun out.", "Give me room.", "Back soon.", "My mistake." },
                won = new[] { "That will do.", "Thank you all.", "Race is over.", "We finished first." },
                lost = new[] { "You drove well.", "Next race then.", "Close enough.", "Good work today." }
            },
            new RaceDriver23
            {
                name = "Dot Kowalski",
                about = "Keeps the books, hits the apex, rarely wastes a lap.",
                body = 15,
                skill = 0.964f, brave = 0.66f, steady = 0.76f, start = 0.74f, late = 0.62f,
                before = new[] { "I checked the tires and the ledger.", "Clean lap beats a loud lap.",
                    "If it adds up, I will take it.", "Save the chatter for the finish." },
                passing = new[] { "Room on the inside. I counted.", "Excuse me. This is the racing line.",
                    "You left a gap. I used it.", "Books closed. Passing now." },
                passed = new[] { "Noted. I will bill you later.", "Fine. I still have two laps.",
                    "That one goes in the debit column.", "Enjoy the view while it lasts." },
                spun = new[] { "That was not in the budget.", "Hold on. Recalculating.",
                    "Well, the numbers slipped.", "Give me a second to add this up." },
                won = new[] { "The books balance. I won.", "Paid in full, and then some.",
                    "Quiet work. Loud result.", "Write that down. I already did." },
                lost = new[] { "Close. The ledger says otherwise.", "I will check the math at home.",
                    "Good race. Next one is mine.", "Second place still pays the feed bill." }
            },
            new RaceDriver23
            {
                name = "Ray Pelletier",
                about = "Local hothead. Brave into corners, messy on the exit.",
                body = 14,
                skill = 0.968f, brave = 0.80f, steady = 0.60f, start = 0.76f, late = 0.46f,
                before = new[] { "Do not blink at the green.", "I came here to pass people.",
                    "Talk later. Drive now.", "If it fits, I am going." },
                passing = new[] { "Move over. I am not asking twice.", "Inside, outside, I do not care.",
                    "You hesitated. I did not.", "See you in the mirror." },
                passed = new[] { "Lucky gap. I will take it back.", "Do not get used to the front.",
                    "Fine. I still have the last lap.", "That was rude. I respect it." },
                spun = new[] { "Too much corner. My bad.", "Hold the lane. I am coming around.",
                    "That ditch looked closer than it was.", "Give me a second. Pride first." },
                won = new[] { "That is how you take a town race.", "Told the diner I would win.",
                    "Pay the man. I am buying pie.", "Next time bring more car." },
                lost = new[] { "You had the better last lap.", "I will be louder next time.",
                    "Fine win. Do not grin so much.", "Rematch. Same track. Fewer mistakes." }
            },
            new RaceDriver23
            {
                name = "June Abernathy",
                about = "Clean starts, tidy lines, and a long memory for gaps.",
                body = 13,
                skill = 0.960f, brave = 0.52f, steady = 0.84f, start = 0.92f, late = 0.74f,
                before = new[] { "Lights soon. Hands steady.", "I like a clean first corner.",
                    "No need to rush the start.", "Let the race come to us." },
                passing = new[] { "There is room if you leave it.", "Coming by on the left. Easy.",
                    "Thank you for the tidy gap.", "I will just slip through here." },
                passed = new[] { "Well driven. I will wait.", "You earned that one.",
                    "I will see you at the line.", "Fair enough. Carry on." },
                spun = new[] { "That was unlike me. Sorry.", "Give me a moment to settle.",
                    "I will rejoin when it is clear.", "A rare mess. Back in a tick." },
                won = new[] { "A tidy race. Thank you.", "Start clean, finish first.",
                    "That will do for a Saturday.", "Grateful. And a little proud." },
                lost = new[] { "You were sharper today.", "Good race. I will sleep fine.",
                    "Next time I will start meaner.", "Well earned. Drive safe home." }
            },
            new RaceDriver23
            {
                name = "Otis Fenn",
                about = "Quiet farmer pace. Shows up, finishes, sometimes wins.",
                body = 15,
                skill = 0.956f, brave = 0.62f, steady = 0.72f, start = 0.68f, late = 0.66f,
                before = new[] { "Truck is parked. We can start.", "Same loop as last time. Good.",
                    "I will just keep it on the black.", "Sun is fine. Track is dry." },
                passing = new[] { "Coming by. No hurry, but still.", "Left side is open. Taking it.",
                    "You slowed. I did not.", "Mind if I use this lane?" },
                passed = new[] { "Go on. I will keep rolling.", "Fair pass. Road is wide enough.",
                    "I will see you at the barn.", "No fuss. Keep it straight." },
                spun = new[] { "Hit a soft patch. Hang on.", "Give me room. I am turning around.",
                    "That was a farm turn, not a race turn.", "Back on it in a minute." },
                won = new[] { "Well. The old car still runs.", "Supper tastes better after that.",
                    "Did not expect it. Glad I stayed.", "Tell the feed store I won." },
                lost = new[] { "You had more pace. Fair.", "I finished. That counts.",
                    "Next time I will leave earlier.", "Good race. Cows still need milking." }
            }
        };

        public const int Most = 6, Laps = 3;
        public const float Tick = 1f / 30f, Long = 4.3f, Wide = 1.8f;

        public readonly RaceCar23[] Cars;
        public float Time;
        public bool Over;
        public int NewsCount;
        public readonly RaceNews23[] News;
        public int[] Order;

        const float Clearance = Wide + .20f, Headway = Long + .32f;
        const float Brake = 7.5f, Steering = 2.6f * Tick, YieldTime = .5f;

        struct Pilot
        {
            public float reaction, form, rhythm, goal, change;
            public float elapsed, duration, angle, outside, recoverySpeed;
            public float pace, bend, turn, factor, line, speed, priority;
            public float left, right, road, wait, back86;
            public int attempts86;
            public bool avoiding, blocked, returning;
        }

        struct Pair
        {
            public int side, attacker;
            public bool ahead, contact;
            public int hold;
        }

        readonly RaceTrack23 track;
        readonly int bots;
        readonly int[] coop29Original=new int[Most];

        // Human slots keep the same score and braking-distance rules as slot
        // five. If a friend leaves, the original driver resumes in place.
        public void Coop29Human(int slot,bool human)
        {
            if(slot<2||slot>=bots)return;
            Cars[slot].driver=human?-1:coop29Original[slot];
        }
        readonly float edge, hazard;
        readonly float[] limit, line;
        readonly Pilot[] plan = new Pilot[Most];
        readonly Pair[] pairs = new Pair[Most * Most];
        uint random;
        int ticks;
        float firstFinish, inputAlong, inputAcross, inputSpeed;

        public Race23(RaceTrack23 track, int seed, bool withPlayer)
        {
            this.track = track;
            edge = track.half - 1;
            bots = withPlayer ? Most - 1 : Most;
            Cars = new RaceCar23[Most];
            News = new RaceNews23[16];
            Order = new int[Most];
            Time = -5;
            random = (uint)Meet23.Seed(seed);

            int n = track.pace.Length;
            limit = (float[])track.pace.Clone();
            line = new float[n];
            float exposure = 0;
            int offset = Math.Max(1, (int)(45 / track.step)) % n;
            for (int i = 0; i < n; i++)
            {
                float b = track.bend[i];
                float flanks = track.bend[(i + offset) % n] + track.bend[(i + n - offset) % n];
                line[i] = edge * Clamp(65 * b - 24 * flanks, -.88f, .88f);
                exposure += Risk(b) * track.step;
            }
            hazard = .53f / (exposure * Laps);
            // Propagate braking points back through the start line, once per track.
            for (int i = 2 * n - 1; i >= 0; i--)
            {
                float next = limit[(i + 1) % n];
                limit[i % n] = Math.Min(limit[i % n], Root(next * next + 13 * track.step));
            }

            int omit = withPlayer ? 2 + (int)(Roll() * 4) : Most;
            for (int i = 0; i < bots; i++) Order[i] = i < omit ? i : i + 1;
            for (int i = bots - 1; i > 0; i--)
            {
                int j = (int)(Roll() * (i + 1));
                int swap = Order[j];
                Order[j] = Order[i];
                Order[i] = swap;
            }
            for (int i = 0; i < Most; i++)
            {
                int id = i < bots ? Order[i] : -1;
                coop29Original[i]=id;
                Cars[i] = new RaceCar23 { driver = id, along = -6 - i * 3.5f,
                    across = i % 2 == 0 ? -1.6f : 1.6f, place = i + 1 };
                Order[i] = i;
                if (id < 0) continue;
                ref Pilot p = ref plan[i];
                p.reaction = .65f * (1 - Drivers[id].start) + .12f * Roll();
                p.form = (Roll() - .5f) * .028f;
                p.rhythm = (Roll() - .5f) * .11f;
            }
            Player(Cars[5].along, Cars[5].across, 0);
        }

        float Roll()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return (random >> 8) * (1f / 16777216);
        }

        static float Root(float v) => (float)Math.Sqrt(v);
        static float Clamp(float x, float lo, float hi) => x < lo ? lo : x > hi ? hi : x;
        static float Risk(float bend) => .002f + Math.Abs(bend);

        float Distance(float d)
        {
            float half = track.length * .5f;
            while (d > half) d -= track.length;
            while (d < -half) d += track.length;
            return d;
        }

        public void Player(float along, float across, float speed)
        {
            if (bots == Most || Retired || Math.Abs(along - Cars[5].along) > 40) return;
            inputAlong = along;
            inputAcross = across;
            inputSpeed = speed;
        }

        // The player has left: the others race on without them.
        public bool Retired { get; private set; }
        bool inWay;
        public void Retire() { Retired = bots < Most; inWay = false; }
        // Their car can still stand on the course, and is driven round. It counts no laps.
        public void Obstacle(bool there, float along, float across, float speed)
        {
            inWay = Retired && there;
            if (!inWay) return;
            while (along >= track.length) along -= track.length;
            while (along < 0) along += track.length;
            inputAlong = along;
            inputAcross = across;
            inputSpeed = speed;
        }

        public void Run(float seconds)
        {
            while (Time < seconds && !Over) Step();
        }

        public void Step()
        {
            NewsCount = 0;
            if (Over) return;
            Time = (++ticks - 150) * Tick;
            if (Time == 0)
            {
                Note(RaceEvent23.Go, -1);
                for (int i = 0; i < Most; i++)
                {
                    Cars[i].mood = RaceMood23.Race;
                    Cars[i].lap = 1;
                }
            }
            if (bots < Most && (!Retired || inWay))
            {
                ref RaceCar23 me = ref Cars[5];
                me.along = inputAlong;
                me.across = inputAcross;
                me.braking = inputSpeed < me.speed;
                me.speed = inputSpeed;
            }
            if (Time < 0) return;

            for (int i = 0; i < Most; i++) Prepare(i);
            for (int i = 0; i < bots; i++)
                if(Cars[i].driver>=0)
                for (int j = i + 1; j < (Retired && !inWay ? bots : Most); j++)
                    Traffic(i, j, Distance(Cars[j].along - Cars[i].along));

            for (int i = 0; i < bots; i++)
            {
                ref RaceCar23 c = ref Cars[i];
                if(c.driver<0)continue;
                ref Pilot p = ref plan[i];
                if (!p.avoiding) { p.wait = p.back86 = 0; p.attempts86 = 0; }
                else if (p.wait < YieldTime) p.wait = p.speed < .5f ? p.wait + Tick : 0;
                if (p.wait >= YieldTime) {
                    p.speed = Math.Min(p.speed, 3);
                    if (p.back86 <= 0 && p.speed < .1f && c.speed == 0 && p.attempts86 < 5) {
                        p.back86 = 4;
                        p.attempts86++;
                    }
                    if (p.back86 > 0) {
                        // Keep the rear corridor clear for the full steering arc.
                        float step = Math.Min(p.back86, 1.5f * Tick);
                        for (int j = 0; j < (Retired && !inWay ? bots : Most); j++) {
                            if (j == i || Math.Abs(Cars[j].across - c.across) > Clearance + 1) continue;
                            float behind = Distance(c.along - Cars[j].along);
                            if (behind > 0 && behind < Headway + step + Math.Max(0, Cars[j].speed) * .6f) {
                                step = 0; break;
                            }
                        }
                        // A try that never moved the car was no try.
                        if (step == 0 && p.back86 == 4) p.attempts86--;
                        p.back86 -= step;
                        p.speed = -step / Tick;
                        if (step == 0 || p.back86 < .001f) { p.back86 = 0; p.wait = 0; }
                    }
                }
                c.braking = p.speed < c.speed;
                c.speed = p.speed;
                float from86 = c.along;
                c.along += c.speed * Tick;
                float aim = Clamp(p.line, p.left, p.right);
                float travel = Math.Min(Steering, .5f * Math.Abs(c.along - from86));
                c.across += Clamp(aim - c.across, -travel, travel);
            }
            Score();
        }

        void Prepare(int i)
        {
            ref RaceCar23 c = ref Cars[i];
            ref Pilot p = ref plan[i];
            float s = c.along;
            while (s >= track.length) s -= track.length;
            while (s < 0) s += track.length;
            s /= track.step;
            int k = Math.Min((int)s, limit.Length - 1);
            int z = k + 1 == limit.Length ? 0 : k + 1;
            float f = s - k;
            p.bend = track.bend[k] + (track.bend[z] - track.bend[k]) * f;
            c.slew = Clamp(p.bend * 10, -.45f, .45f);
            // An excursion reserves its path back to the edge of the road.
            p.road = c.mood == RaceMood23.Off ? Clamp(c.across, -edge, edge) : c.across;
            if (c.driver < 0) return;

            RaceDriver23 d = Drivers[c.driver];
            if (Time >= p.change)
            {
                p.goal = (Roll() - .5f) * .125f;
                p.change = Time + 9 + 10 * Roll();
            }
            p.rhythm += Clamp(p.goal - p.rhythm, -.025f * Tick, .025f * Tick);
            p.factor = .928f + (d.skill - .965f) * .46f + (d.brave - .65f) * .009f
                + (d.steady - .7f) * .004f + .04f * Math.Max(0, d.brave - .80f)
                + p.form + p.rhythm + (c.lap == Laps ? .025f * d.late : 0);
            float brakingPoint = limit[z] < limit[k] ? Math.Min(1, (1 - d.brave) / track.step) : 0;
            p.pace = limit[k] + (limit[z] - limit[k]) * (f + brakingPoint);
            p.line = line[k] + (line[z] - line[k]) * f;
            p.turn = track.bend[(k + (int)(32 / track.step)) % limit.Length];
            p.priority = float.MaxValue;
            p.avoiding = false;
            p.left = -edge;
            p.right = edge;
            float target = Time < p.reaction ? 0 : p.pace * p.factor;
            if (c.mood == RaceMood23.Finished) target = 12;
            else
            {
                if (c.mood == RaceMood23.Race && c.speed > 7 && c.speed < 22 &&
                    c.along < Laps * track.length - 100 &&
                    Roll() < hazard * Risk(p.bend) * c.speed * Tick * (2.15f - 1.6f * d.steady)
                        * (p.blocked ? 1.45f : 1))
                    Mistake(i);
                if (c.mood != RaceMood23.Race) target = Recover(i);
            }
            p.blocked = false;
            float power = 5.5f - Clamp((c.speed - 12) * (4f / 23), 0, 4);
            p.speed = c.speed < 0 ? 0 : Clamp(target, c.speed - Brake * Tick, c.speed + power * Tick);
        }

        void Mistake(int i)
        {
            ref RaceCar23 c = ref Cars[i];
            ref Pilot p = ref plan[i];
            p.elapsed = 0;
            p.outside = p.bend > 0 ? -1 : 1;
            if (Roll() < .17f)
            {
                c.mood = RaceMood23.Spin;
                p.duration = Math.Max(1.5f, c.speed / Brake);
                p.angle = -p.outside * (180 + 220 * Roll()) * .017453293f;
                Note(RaceEvent23.Spin, i);
            }
            else
            {
                // Leave enough time to reach the shoulder without crossing another car.
                if (edge - c.across * p.outside > 6.6f) return;
                for (int j = 0; j < Most; j++)
                    if ((Cars[j].across - c.across) * p.outside > 0 &&
                        Math.Abs(Distance(Cars[j].along - c.along)) < 6) return;
                c.mood = RaceMood23.Off;
                p.returning = false;
                p.recoverySpeed = .4f * c.speed;
                float travel = (edge + .5f - c.across * p.outside) / 2.6f;
                p.duration = Clamp(travel + 1.15f + .6f * Roll(), 2.7f, 3.95f);
                Note(RaceEvent23.Off, i);
            }
        }

        float Recover(int i)
        {
            ref RaceCar23 c = ref Cars[i];
            ref Pilot p = ref plan[i];
            p.elapsed += Tick;
            if (c.mood == RaceMood23.Off)
            {
                float toEdge = p.outside * c.across - edge;
                if (p.elapsed + Math.Max(.1f, toEdge / 2.6f + .10f) >= p.duration) p.returning = true;
                p.line = p.outside * (p.returning ? edge - .5f : edge + 2.4f);
                p.left = -edge - 2.4f;
                p.right = edge + 2.4f;
                if (p.elapsed >= p.duration && Math.Abs(c.across) <= edge) c.mood = RaceMood23.Race;
                if (!p.returning || Math.Abs(c.across) > edge) return p.recoverySpeed;
            }
            else
            {
                p.line = c.speed > 0 ? (c.across < 0 ? -edge : edge) : c.across;
                c.slew = p.angle * Math.Min(1, p.elapsed / p.duration);
                if (p.elapsed < p.duration) return c.speed * (p.duration - p.elapsed) / (p.duration - p.elapsed + Tick);
                if (c.speed > 0) return 0;
                if (p.elapsed < p.duration + 1.5f)
                    for (int j = 0; j < Most; j++)
                    {
                        float gap = Distance(c.along - Cars[j].along);
                        if (gap > 0 && gap < 25) return 0;
                    }
                c.mood = RaceMood23.Race;
                c.slew = 0;
            }
            return p.pace * p.factor;
        }

        void Traffic(int i, int j, float distance)
        {
            ref Pair pair = ref pairs[i * Most + j];
            float gap = Math.Abs(distance);
            int rear = distance > 0 ? i : j;
            int front = distance > 0 ? j : i;
            ref RaceCar23 a = ref Cars[rear];
            ref RaceCar23 b = ref Cars[front];
            float closing = a.speed - b.speed;
            float x = plan[rear].road - plan[front].road;
            float width = Math.Abs(x);
            if (gap < 8) plan[i].blocked = plan[j].blocked = true;

            float reserve = 0;
            bool stopping = (b.driver < 0 && b.speed == 0) || b.mood == RaceMood23.Spin;
            if (stopping && a.driver >= 0 && a.mood != RaceMood23.Spin && gap < 18 + a.speed * 2)
            {
                ref Pilot p = ref plan[rear];
                // Keep an open lane. Otherwise aim for the wider side, even at close range.
                int side = width >= Clearance || b.across == 0 ? (x < 0 ? -1 : 1)
                    : (b.across > 0 ? -1 : 1);
                p.priority = 0;
                p.line = side * edge;
                p.avoiding = width < Clearance || p.wait >= YieldTime;
                // Steering needs two metres forward per metre sideways. Leave that
                // much room to pull out if another car pins us in the queue.
                if (width < Clearance && p.wait < YieldTime)
                    reserve = 2 * (Clearance - side * x);
            }
            else if (Cars[j].driver < 0)
            {
                if (gap < 18 + Math.Max(0, closing) * 2)
                {
                    ref Pilot p = ref plan[i];
                    float side = Cars[i].across < Cars[j].across ? -1 : 1;
                    if (side * Cars[j].across + Clearance > edge && gap > 7) side = -side;
                    p.priority = 0;
                    if (Cars[i].mood != RaceMood23.Spin || Cars[i].speed > 0)
                        p.line = side * Math.Min(edge, 2.35f + Math.Max(0, side * Cars[j].across));
                }
            }
            else if (pair.side != 0 || gap < 24 + Math.Max(0, closing) * 2)
                Pass(ref pair, rear, front, gap, x, closing);

            // Keep either a full lateral corridor or the difference in stopping distances.
            // Even if both brake flat out next tick, the follower can still stop short.
            float room = gap - Headway;
            if (room > 0 && closing < -.6f) return;
            if (width < Clearance && a.driver >= 0 && room > 0)
            {
                float follow = Root(b.speed * b.speed + 12 * Math.Max(0, room - reserve)) - Brake * Tick;
                float minimum = Math.Max(0, a.speed - Brake * Tick);
                plan[rear].speed = Math.Min(plan[rear].speed, Math.Max(minimum, follow));
            }
            float next = a.driver < 0 ? a.speed : plan[rear].speed;
            float slow = Math.Max(0, b.speed - Brake * Tick);
            float remaining = room - (next - slow) * Tick;
            if (remaining > 0 && next * next <= slow * slow + 2 * Brake * remaining) return;

            if (width >= Clearance - .01f)
            {
                int left = x < 0 ? rear : front;
                int right = x < 0 ? front : rear;
                float slack = Math.Max(0, width - Clearance) * .5f;
                plan[left].right = Math.Min(plan[left].right, plan[left].road + slack);
                plan[right].left = Math.Max(plan[right].left, plan[right].road - slack);
            }
            else if (a.driver >= 0)
                plan[rear].speed = Math.Max(0, a.speed - Brake * Tick);
        }

        void Pass(ref Pair pair, int rear, int front, float gap, float x, float closing)
        {
            ref Pilot p = ref plan[rear];
            ref Pilot q = ref plan[front];
            bool obstacle = Cars[front].mood != RaceMood23.Race || Cars[front].speed < q.pace * .71f;
            bool bend = Math.Abs(p.turn) > .035f && Math.Abs(p.bend) < .025f;
            float advantage = (p.factor - q.factor) * p.pace;
            if (pair.side != 0)
            {
                bool clear = pair.attacker == front && gap > 6;
                bool abort = gap > 7 && !obstacle && (bend || advantage < -.55f);
                if (clear || abort || gap > 32 || (pair.attacker == rear && gap > 8 && closing < -1))
                    pair.side = 0;
            }
            if (pair.side == 0)
            {
                float courage = Drivers[Cars[rear].driver].brave;
                if (gap > 6 && !obstacle && (bend || gap > 11 + 10 * courage ||
                    Math.Max(advantage, closing) < .7f - courage * .6f)) return;
                int side = Math.Abs(x) > .6f ? Math.Sign(x) : Cars[front].across > 0 ? -1 : 1;
                if (side * Cars[front].across > edge - Clearance && gap > 6 && Math.Abs(x) < Clearance)
                    side = -side;
                float lane = side * (edge - .35f);
                for (int k = 0; k < Most; k++)
                {
                    if (k == rear || k == front || Math.Abs(Cars[k].across - lane) >= Clearance) continue;
                    float d = Distance(Cars[k].along - Cars[rear].along);
                    if (d > -7 && d < gap + 5) return;
                }
                pair.side = side;
                pair.attacker = rear;
            }
            int sign = pair.attacker == rear ? pair.side : -pair.side;
            Reserve(rear, sign, gap);
            Reserve(front, -sign, gap);
        }

        void Reserve(int i, int side, float gap)
        {
            ref Pilot p = ref plan[i];
            if (gap >= p.priority || Cars[i].mood == RaceMood23.Off || Cars[i].mood == RaceMood23.Spin) return;
            p.priority = gap;
            p.line = side * (edge - .35f);
        }

        void Score()
        {
            int leader = Order[0], finished = 0;
            for (int i = 0; i < Most; i++)
            {
                ref RaceCar23 c = ref Cars[i];
                if (c.finish == 0 && c.along >= track.length * c.lap && (i < bots || !Retired))
                {
                    float lapTime = Time - c.lapStart;
                    if (c.best == 0 || lapTime < c.best) c.best = lapTime;
                    c.lapStart = Time;
                    Note(RaceEvent23.Lap, i);
                    if (c.lap < Laps) c.lap++;
                    else
                    {
                        c.finish = Time;
                        c.mood = RaceMood23.Finished;
                        if (firstFinish == 0) firstFinish = Time;
                        Note(RaceEvent23.Finish, i);
                    }
                }
                if (c.finish > 0) finished++;
            }
            for (int i = 1; i < Most; i++)
            {
                int car = Order[i], k = i;
                while (k > 0 && Ahead(Cars[car], Cars[Order[k - 1]]))
                {
                    Order[k] = Order[k - 1];
                    k--;
                }
                Order[k] = car;
            }
            for (int i = 0; i < Most; i++) Cars[Order[i]].place = i + 1;
            if (Order[0] != leader) Note(RaceEvent23.Lead, Order[0]);
            for (int i = 0; i < Most; i++)
                for (int j = i + 1; j < (Retired ? bots : Most); j++)
                    Observe(i, j);
            if (finished == (Retired && Cars[5].finish == 0 ? bots : Most) || (firstFinish > 0 && Time - firstFinish >= 60))
            {
                Over = true;
                Note(RaceEvent23.Over, Order[0]);
            }
        }

        void Observe(int i, int j)
        {
            ref Pair pair = ref pairs[i * Most + j];
            bool ahead = Cars[j].place < Cars[i].place;
            if (Cars[i].mood != RaceMood23.Race || Cars[j].mood != RaceMood23.Race)
                pair.ahead = ahead;
            if (ahead == pair.ahead) pair.hold = 0;
            else if (++pair.hold > 30)
            {
                Note(RaceEvent23.Pass, ahead ? j : i, ahead ? i : j);
                pair.ahead = ahead;
                pair.hold = 0;
            }
            if (j != bots) return;
            bool hit = Math.Abs(Distance(Cars[i].along - Cars[j].along)) < Long
                && Math.Abs(Cars[i].across - Cars[j].across) < Wide;
            if (hit && !pair.contact) Note(RaceEvent23.Touch, j, i);
            pair.contact = hit;
        }

        static bool Ahead(RaceCar23 a, RaceCar23 b)
        {
            if (a.finish > 0) return b.finish == 0 || a.finish < b.finish;
            return b.finish == 0 && a.along > b.along;
        }

        void Note(RaceEvent23 kind, int who, int other = -1)
        {
            if (NewsCount < News.Length)
                News[NewsCount++] = new RaceNews23 { kind = kind, who = who, other = other, time = Time };
        }

        public static int Pay(int place, bool danny)
        {
            int p = 0;
            if (place == 1) p = 220;
            else if (place == 2) p = 140;
            else if (place == 3) p = 90;
            else if (place == 4) p = 50;
            else if (place == 5) p = 30;
            else if (place == 6) p = 20;
            if (danny && place >= 1 && place <= 6) p += 40;
            return p;
        }

        public static int Points(int place)
        {
            if (place == 1) return 10;
            if (place == 2) return 7;
            if (place == 3) return 5;
            if (place == 4) return 3;
            if (place == 5) return 2;
            if (place == 6) return 1;
            return 0;
        }

    }

    public static class Meet23
    {
        public enum Phase : byte { Closed, Gather, Grid, Race, Cool }

        public static Phase At(int day, float hour, out int race, out float seconds)
        {
            race = 0;
            seconds = 0f;
            if (hour < 9f || hour >= 21.5f) return Phase.Closed;
            float rel = hour - 9f;
            int num = (int)(rel / 2.5f);
            if (num < 0) num = 0;
            if (num > 4) return Phase.Closed;
            float start = 9f + num * 2.5f;
            float real = (hour - start) * 120f;
            if (real < 0f) return Phase.Closed;
            race = day * 5 + num;
            if (real < 45f)
            {
                seconds = real;
                return Phase.Gather;
            }
            if (real < 60f)
            {
                seconds = real - 45f;
                return Phase.Grid;
            }
            if (real < 285f)
            {
                seconds = real - 60f;
                return Phase.Race;
            }
            if (real < 300f)
            {
                seconds = real - 285f;
                return Phase.Cool;
            }
            return Phase.Closed;
        }

        public static int Seed(int race)
        {
            unchecked
            {
                uint x = (uint)race;
                x += 0x9E3779B9u;
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                if (x == 0u) x = 0xA341316Cu;
                return (int)x;
            }
        }
    }
}
