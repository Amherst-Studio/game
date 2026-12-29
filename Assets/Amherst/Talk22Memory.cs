using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;
using Word = Amherst.TalkWord22;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The last occurrence of each deed per witness. A hundred horn blasts
        // cannot evict the theft somebody saw ninety seconds ago.
        const int TalkSlots22 = FolkCapacity + Street13OfficerCount;
        const int TalkDeeds22 = 15;
        struct Sighting22
        {
            public Word deed;
            public Vector2 place;
            public float time;
            public int serial;
        }
        struct Acquaintance22
        {
            public int identity, generation, opinion, step;
            public Word role, pressure;
            public float attention, lastAttention, leaveAlone, quiet, afraid;
            public bool nearCar, touching;
        }
        sealed class Memory22
        {
            public readonly Acquaintance22[] people = new Acquaintance22[TalkSlots22];
            public readonly Sighting22[] seen = new Sighting22[TalkSlots22 * TalkDeeds22];
            public readonly Sighting22[] latest = new Sighting22[TalkDeeds22];
            public readonly int[] answeredThrough = new int[TalkDeeds22];
            public int generation, serial, impacts, knocks, weekday;
            public float lastHour, wetUntil, mudUntil, previousSpeed, lastFall;
            public bool sampled, swimming, other;
            public Vector2 previous;
        }
        Memory22 memory22;

        // A camera shutter must never count as a shot.
        internal bool TalkBarefoot22 { get; set; }
        internal bool TalkFirearm22 { get; set; }
        internal bool TalkMirrored22 => !Coop29OwnCrowd;

        void TalkForget22(int slot)
        {
            if (memory22 == null || (uint)slot>=TalkSlots22) return;
            if (current22.scene!=null && (current22.a==slot || current22.b==slot)) {StopTalk76();current22=default;}
            if (interrupted22.scene!=null && (interrupted22.a==slot || interrupted22.b==slot)) interrupted22=default;
            if (prompt22==slot) prompt22=-1;
            memory22.people[slot] = default;
            Array.Clear(memory22.seen,slot*TalkDeeds22,TalkDeeds22);
        }

        bool TalkBody22(int slot, out Vector2 map, out float yaw22)
        {
            map=default; yaw22=0;
            if ((uint)slot >= TalkSlots22) return false;
            if (slot >= FolkCapacity)
            {
                var o = street13Officers[slot-FolkCapacity];
                if (!street13On || o==null || !o.on || o.rag!=null || o.rig?.head==null) return false;
                map=o.map; yaw22=o.heading;
                return true;
            }
            if (!folkReady || folks==null || slot>=folks.Length) return false;
            var f=folks[slot];
            if (f==null || !f.alive || f.rag!=null || f.life21!=0 || Assigned22(f) || f.seasonJump22>0 ||
                f.state==FolkState.Crossing || f.state==FolkState.Waiting) return false;
            map=f.map; yaw22=f.heading;
            return true;
        }

        // Occupations aren't authored on pooled pedestrians. Keep a plausible
        // role for their whole lifetime, even as they cross a district boundary.
        Word TalkRole22(int slot)
        {
            if (slot>=FolkCapacity) return Word.cop;
            var f=folks[slot];
            if (f.jogger) return Word.jogger;
            var place=TalkPlace22(f.map,f.act==Doing.Bus);
            int pick=Valley.HashInt(f.id*313+22,12);
            if ((place & Word.campus)!=0)
            {
                if (Has(f,StreetKit.Item.Backpack) || pick<7) return Word.student;
                if (pick<10) return Word.professor;
            }
            if ((place & Word.farm)!=0 && pick<8) return Word.farmer;
            if ((place & (Word.downtown|Word.mall))!=0 && pick<3) return Word.shopkeeper;
            if (Has(f,StreetKit.Item.Backpack)) return Word.student;
            return pick switch { 3 or 4 => Word.elder, 5 or 6 => Word.tourist, 7 => Word.student, _ => Word.worker };
        }

        ref Acquaintance22 TalkKnow22(int slot)
        {
            ref var person=ref memory22.people[slot];
            int identity=slot<FolkCapacity ? folks[slot].id : slot;
            if (person.generation==0 || person.identity!=identity)
            {
                TalkForget22(slot);
                person.identity=identity;
                person.generation=++memory22.generation;
                person.role=TalkRole22(slot);
            }
            return ref person;
        }

        static Word TalkDistrict22(Valley.District district, Vector2 at, bool bus)
        {
            Word mask=district switch {
                Valley.District.Campus or Valley.District.College => Word.campus,
                Valley.District.Downtown => Word.downtown,
                Valley.District.Commercial => Word.mall,
                Valley.District.Home or Valley.District.Residential => Word.suburb,
                Valley.District.Rural => Word.farm,
                Valley.District.Waterside => Word.pond,
                Valley.District.Woods => Word.woods,
                _ => 0
            };
            if (Mathf.Abs(at.x+393)<90 && Mathf.Abs(at.y-1650)<171) mask |= Word.common;
            if ((mask & Word.campus)!=0 && ((at-new Vector2(-1450,585)).sqrMagnitude < 320*320
                || (at-new Vector2(-749,-240)).sqrMagnitude < 260*260)) mask |= Word.dorms;
            return bus ? mask | Word.busstop : mask;
        }
        Word TalkPlace22(Vector2 at, bool bus)
        {
            if (!bus)
                for (int i=0;i<lifeStops.Count;i++)
                    if ((lifeStops[i].pole-at).sqrMagnitude<64) { bus=true; break; }
            return TalkDistrict22(DistrictOf(at),at,bus);
        }

        static Word TalkSky22(float hour,int sky,float rainfall,int weekday,bool gameDay)
        {
            Word w=hour<5 || hour>=21 ? Word.night : hour<11 ? Word.morning : hour<17 ? Word.day : Word.evening;
            if (rainfall>.25f || sky==2) w |= Word.rain;
            else if (sky==3) w |= Word.fog;
            else if (sky==0) w |= Word.clear;
            if (hour<10 || hour>17) w |= Word.cold; // same as StreetDress
            if (weekday==0 || weekday==6) w |= Word.weekend;
            if (gameDay) w |= Word.gameday;
            return w;
        }

        static Word TalkPlayer22(bool foot,bool bike,bool fast,bool wreck,bool bare,bool wet,bool mud,
            bool armed,int stars,int cash,int who)
        {
            Word w=bike ? Word.motorcycle : foot ? Word.onfoot : Word.incar;
            if (w==Word.incar)
            {
                if (fast) w |= Word.fastcar;
                if (wreck) w |= Word.wreckcar;
            }
            if (bare) w |= Word.barefoot;
            if (wet) w |= Word.wet;
            if (mud) w |= Word.muddy;
            if (armed) w |= Word.armed;
            if (stars>=1 && stars<=5) w |= (Word)((ulong)Word.wanted1 << (stars-1));
            if (cash>=5000) w |= Word.rich;
            if (cash<20) w |= Word.broke;
            if (who==3) w |= Word.candido;
            return w;
        }

        Word TalkWorld22(float now)
        {
            int day=RoutineOn22 ? (RoutineDay22+1)%7 : memory22.weekday;
            bool gameDay=(Talk16MissionRunning && missions13.Now?.Id=="gameday") || (day==6 && Valley.Hour>=9 && Valley.Hour<19);
            return TalkSky22(Valley.Hour,Valley.Weather,Valley.Rain,day,gameDay) |
                TalkPlayer22(Feet13,TriumphRiding,Mathf.Abs(speed)>18 || !street13Other && !touring,
                    Crash8Deepest>.08f,TalkBarefoot22,now<memory22.wetUntil,now<memory22.mudUntil,
                    Arms29Tool || TalkFirearm22,StreetStars,StreetCash,traveler);
        }

        bool TalkClear22(Vector2 from,Vector2 to)
        {
            var ray=to-from;
            float d=ray.magnitude;
            for (float r=.55f;r<d-.18f;r+=1.1f)
                if (town.InBuilding(from+ray*(r/d))) return false;
            return true;
        }

        static int TalkIndex22(Word deed)
        {
            ulong bits=(ulong)deed>>37;
            int index=0;
            while (bits>1) { bits>>=1; index++; }
            return index;
        }

        // Call on the main thread, at the event, before anyone can spawn into
        // the crowd. Directed attention is private to the person being bothered.
        internal void TalkDeed22(Word deed,int directed=-1)
        {
            if(coop16PoliceFor>0)return;
            if (memory22==null) return;
            try { RecordDeed22(deed,directed); }
            catch (Exception error) { TalkFault22(error); }
        }
        void RecordDeed22(Word deed,int directed)
        {
            var m=memory22;
            if ((deed & TalkBook22.Deeds)!=deed || deed==0 || ((ulong)deed & ((ulong)deed-1))!=0 || !Talk16Alive) return;
            int index=TalkIndex22(deed);
            float now=Valley.Time;
            var e=new Sighting22 { deed=deed, place=player, time=now, serial=++m.serial };
            m.latest[index]=e;
            bool loud=(deed & (Word.honked|Word.shot|Word.crash))!=0;
            float range=loud ? 40 : deed==Word.bumped ? 7 : 26;
            int closest76=-1;float distance76=range*range+1;
            for (int i=0;i<TalkSlots22;i++)
            {
                if (directed>=0 && i!=directed) continue;
                if (!TalkBody22(i,out var at,out float facing)) continue;
                var rel=e.place-at;
                if (rel.sqrMagnitude>range*range) continue;
                if (directed<0 && deed!=Word.honked && rel.sqrMagnitude>9 && Vector2.Dot(rel,Direction(facing))<0) continue;
                if (!TalkClear22(at,e.place)) continue;
                ref var p=ref TalkKnow22(i);
                m.seen[i*TalkDeeds22+index]=e;
                if(i<FolkCapacity&&(folks[i].wear&Child22)==0&&folks[i].faction28==0){
                    float score76=current22.speaker76==100000+folks[i].id?-1:rel.sqrMagnitude;
                    if(score76<distance76){closest76=i;distance76=score76;}
                }
                if ((deed & (Word.shot|Word.ranover|Word.punched|Word.crash))!=0)
                    p.afraid=now+(deed==Word.shot ? 7 : 2.5f);
                if (deed==Word.stolecar && i<FolkCapacity && folks[i].id==street13LastDriver && rel.sqrMagnitude<12) p.role=Word.driver;
            }
            if(closest76>=0&&React76(closest76,WordCue76(deed)))TalkAnswered22(closest76,deed);
        }

        Word TalkSeen22(int slot,float now,out Word fresh)
        {
            Word bits=0;
            fresh=0;
            for (int j=0;j<TalkDeeds22;j++)
            {
                ref var e=ref memory22.seen[slot*TalkDeeds22+j];
                if (e.deed==0 || now-e.time>=120) continue;
                bits|=e.deed;
                if (e.serial>memory22.answeredThrough[j]) fresh|=e.deed;
            }
            return bits;
        }

        // One response to a particular incident across the crowd. A remark
        // about the horn shouldn't consume a separate witness's theft report.
        void TalkAnswered22(int slot,Word conditions)
        {
            for (int i=0;i<TalkDeeds22;i++)
            {
                ref var e=ref memory22.seen[slot*TalkDeeds22+i];
                if ((conditions & e.deed)!=0)
                    memory22.answeredThrough[i]=Math.Max(memory22.answeredThrough[i],e.serial);
            }
        }

        void TalkTrack22(float now)
        {
            var m=memory22;
            if (m.lastHour>20 && Valley.Hour<5) m.weekday=(m.weekday+1)%7;
            m.lastHour=Valley.Hour;
            bool swimming=Feet13 && (Skills16InWater || Valley.OnSurface==Valley.Ground.Water);
            if (swimming || Feet13 && Valley.Rain>.3f) m.wetUntil=now+55;
            if (Feet13 && Valley.Wet>.3f && Valley.OnSurface==Valley.Ground.Dirt) m.mudUntil=now+110;
            if (swimming) m.mudUntil=0;
            if (m.sampled && (player-m.previous).sqrMagnitude<144)
            {
                if (swimming && !m.swimming) TalkDeed22(Word.swam);
                if (!Feet13 && ((crash8Impacts>m.impacts && crash8LastDv>3) ||
                    (!Crash8On && m.previousSpeed-Mathf.Abs(Pace13)>9))) TalkDeed22(Word.crash);
                if (Feet13 && (m10Knocks>m.knocks || m10LastLandFall>2.8f && m10LastLandFall!=m.lastFall)) TalkDeed22(Word.fell);
                if (!walking && street13Other && !m.other) TalkDeed22(Word.stolecar);
                if (!walking && !inspecting && Tap(Key.E)) TalkDeed22(Word.honked);
                bool bump=false, miss=false;
                for (int i=0;i<Talk16FolkCount;i++)
                {
                    if (!TalkBody22(i,out var at,out _)) continue;
                    float d2=(at-player).sqrMagnitude;
                    if (d2>25 && memory22.people[i].generation==0) continue;
                    ref var p=ref TalkKnow22(i);
                    bool touch=Feet13 ? d2<.72f*.72f && (player-m.previous).sqrMagnitude>1e-7f
                        && Vector2.Dot(player-m.previous,at-m.previous)>0 : d2<16 && folks[i].bump>0;
                    bool close=!Feet13 && Mathf.Abs(Pace13)>8 && d2<9 && !touch;
                    if (touch && !p.touching) bump=true;
                    if (close && !p.nearCar) miss=true;
                    if (d2>1 || touch) p.touching=touch;
                    p.nearCar=close;
                }
                if (bump) TalkDeed22(Word.bumped);
                if (miss) TalkDeed22(Word.nearmiss);
            }
            m.sampled=true; m.previous=player; m.previousSpeed=Mathf.Abs(Pace13);
            m.knocks=m10Knocks; m.lastFall=m10LastLandFall; m.impacts=crash8Impacts;
            m.swimming=swimming; m.other=street13Other;
        }
    }
}
