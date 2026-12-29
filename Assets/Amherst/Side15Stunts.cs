using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

// Stunts anywhere the car is driven, and twelve named jumps on open corridors.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15JumpCount=12;
        static readonly string[] Side15JumpFallback={
            "Orchard crest","Mill rise","Campus lip","River brow","East bank","South pitch",
            "Quarry lip","North saddle","Pond shoulder","College hump","Ridge step","Home rise"
        };
        const float Side15JumpLand=45f,Side15JumpWide=5f,
            Side15RollOut=75f;   // at 57 mph the wheels touch down after 30 m, and nobody steers at once

        readonly Vector2[] side15JumpAt=new Vector2[Side15JumpCount];
        readonly string[] side15JumpName=new string[Side15JumpCount];
        readonly float[] side15JumpHead=new float[Side15JumpCount];
        readonly bool[] side15JumpRamp=new bool[Side15JumpCount];
        readonly GameObject[] side15RampGo=new GameObject[Side15JumpCount];
        bool side15JumpsReady;
        internal bool Side15JumpsReady=>side15JumpsReady;
        int side15Air,side15Drift,side15Near,side15Two,side15Top,side15ComboCash,side15ComboMul=1;
        float side15AirTime,side15DriftTime,side15TwoTime,side15TopHold,side15ComboLeft,side15LineLeft,side15NearCool;
        float side15BestSpeed,side15PayClock,side15Ride=.48f,side15JumpAir;
        string side15Line="",side15LineDraw="";
        int side15LineCash=-1,side15LineMul=-1,side15JumpLive=-1,side15JumpSettle;
        bool side15WasAir,side15JumpFlying;
        int side15NearSeen;

        void Side15StuntsStart(Homecoming game){
            Side15JumpSearchBegin(game);
            side15BestSpeed=0;
        }

        // Lip of each ramp and the way it is driven, in degrees: quiet streets that run straight and clear for 150 m.
        // Each was driven in the game from a standstill (57 mph, about 1.2 s in the air, landed on its wheels).
        static readonly (float x,float y,float turn,string road)[] Side15JumpTable={
            (-1105.4f,1897.2f,-15.0f,"Blue Hills Road"),   // 0.7 m in from the kerb: a post stands 38 m on
            (352.5f,1038.5f,-173.4f,"Gray Street"),
            (-808.1f,2586.0f,72.2f,"Snell Street"),
            (428.6f,343.0f,152.8f,"Hills Road"),
            (-2053.7f,1436.4f,3.9f,"Stadium Drive"),
            (-722.4f,3298.0f,77.9f,"Jeffrey Lane"),
            (-1783.5f,409.3f,162.9f,"Mullins Way"),
            (1018.5f,2918.3f,-74.8f,"Stanley Street"),
            (-204.1f,3708.6f,-90.5f,"Mill Lane"),
            (-2670.5f,1917.1f,66.7f,"Rocky Hill Road"),   // nearer the middle: a hydrant stands beside the run-up
            (-641.7f,4091.4f,28.7f,"East Hadley Road"),
            (-1142.8f,3996.5f,90.3f,"Columbia Drive"),
        };
        // The power grid is planned before the ramp objects exist.
        internal static bool Side15Landing56(Vector2 p){
            foreach(var jump in Side15JumpTable){
                var off=p-new Vector2(jump.x,jump.y);
                if(off.sqrMagnitude>Side15RollOut*Side15RollOut)continue;
                var way=WorldData.Direction(jump.turn*Mathf.Deg2Rad);
                float along=Vector2.Dot(off,way)+Side15RampLen;
                if(along>=0&&along<=Side15RollOut&&Mathf.Abs(off.x*way.y-off.y*way.x)<=Side15JumpWide*.5f)return true;
            }
            return false;
        }
        // On the run-up, the ramp or the landing of a jump: no car may be parked there (Parking17Plan).
        internal static bool Side15OnRun(Vector2 p){
            foreach(var jump in Side15JumpTable){
                var off=p-new Vector2(jump.x,jump.y);
                if(off.sqrMagnitude>130*130)continue;
                var way=WorldData.Direction(jump.turn*Mathf.Deg2Rad);
                float along=Vector2.Dot(off,way);
                if(along>-120&&along<80&&Mathf.Abs(off.x*way.y-off.y*way.x)<9)return true;
            }
            return false;
        }
        // Where the ramps stand, for traffic that has to go round them.
        internal static readonly Vector2[] Side15RampAt=new Vector2[Side15JumpCount],Side15RampWay=new Vector2[Side15JumpCount];
        internal static bool Side15RampsUp;
        void Side15JumpSearchBegin(Homecoming game){
            for(int i=0;i<Side15JumpCount;i++)Side15JumpSet(i,Side15JumpTable[i].x,Side15JumpTable[i].y,Side15JumpTable[i].turn,Side15JumpTable[i].road);
            Side15PlaceRamps(game);
            side15JumpsReady=true;
        }
        void Side15JumpSet(int i,float x,float y,float turn,string road){
            side15JumpAt[i]=new Vector2(x,y);side15JumpHead[i]=turn*Mathf.Deg2Rad;side15JumpName[i]=road+" jump";side15JumpRamp[i]=true;
        }

        PhysicsMaterial side15RampSkin;       // a scraping nose slides, wheels have their own grip
        void Side15PlaceRamps(Homecoming game){
            Side15DropRamps();
            var data=game!=null?game.TownData:null;
            if(data==null||side15Ramp==null)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i])continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                Side15RampPose(data,side15JumpAt[i],dir,out var at,out var rot);
                var go=new GameObject("side15 ramp "+i);
                go.transform.SetPositionAndRotation(at,rot);
                Side15RampAt[i]=side15JumpAt[i]-dir*(Side15RampLen*.5f);Side15RampWay[i]=dir;Side15RampsUp=true;
                var hit=go.AddComponent<MeshCollider>();
                hit.sharedMesh=side15Ramp;hit.sharedMaterial=side15RampSkin??=new PhysicsMaterial("side15 ramp"){dynamicFriction=0,staticFriction=0,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};
                side15RampGo[i]=go;
            }
        }

        void Side15DropRamps(){
            Side15RampsUp=false;
            for(int i=0;i<side15RampGo.Length;i++){
                if(side15RampGo[i]!=null){Object.Destroy(side15RampGo[i]);side15RampGo[i]=null;}
            }
        }

        void Side15DrawRamps(){
            if(!side15JumpsReady||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            var wood=side15Wood!=null?side15Wood:side15Body;
            var board=side15Paint[2]!=null?side15Paint[2]:wood;
            for(int i=0;i<Side15JumpCount;i++){
                if(!side15JumpRamp[i]||side15Ramp==null||wood==null)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var lat=new Vector2(-dir.y,dir.x);
                var centre=side15JumpAt[i]-dir*(Side15RampLen*.5f);
                if((Valley.PlayerMap-centre).sqrMagnitude>220*220)continue;
                Side15RampPose(data,side15JumpAt[i],dir,out var at,out var rot);
                Side15Put(side15Ramp,wood,Matrix4x4.TRS(at,rot,Vector3.one));
                if(side15Arrow!=null){
                    var post=centre+lat*(Side15RampWide*.5f+1.1f);
                    Side15Put(side15Arrow,board,Matrix4x4.TRS(data.World(post,0),rot,Vector3.one));
                }
            }
        }

        void Side15StuntsTick(Homecoming game,float dt){
            if(dt<=0){Side15LineFade(dt);return;}
            // On foot, not driving, or in a circuit race: passing race cars closely is no stunt.
            if(game.QuestOn84||game.Side15Walking||!Valley.Motoring||game.Live23Racing){
                if(side15ComboCash>0)Side15StuntBank(game);
                side15WasAir=false;side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;
                Side15LineFade(Valley.RealDt);return;
            }
            if(side15PlayProbe&&side15JumpFlying&&Side15HitHard(game))Debug.Log($"AMHERST sidejobs flight {side15JumpLive} broken by a hit: dv {game.Side15LastDv:F1}, up {(Valley.CarRot*Vector3.up).y:F2}, air {side15JumpAir:F2} s");
            if(Side15HitHard(game)){Side15StuntBreak(true);Side15LineFade(dt);return;}

            int grounded=0,left=0,right=0;
            for(int i=0;i<4;i++){
                if(!Valley.WheelGrounded[i])continue;
                grounded++;
                if(i==1||i==3)left++;else right++;
            }
            float speed=Mathf.Abs(game.Side15Speed);
            bool air=Side15Airborne(game,grounded,speed);
            side15PayClock-=dt;
            bool pay=side15PayClock<=0;
            if(pay)side15PayClock=.2f;
            if(air){
                side15AirTime+=dt;
                if(side15AirTime>.28f&&pay)Side15StuntAdd(ref side15Air,"Air",Mathf.RoundToInt(side15AirTime*40));
            }else{
                if(side15WasAir&&side15AirTime>.35f)Side15StuntNote("Air  "+side15AirTime.ToString("0.0")+" s");
                side15AirTime=0;
            }
            Side15JumpCheck(game,air,speed);
            side15WasAir=air;

            float slip=Side15Slip(game);
            if(!air&&speed>9&&Mathf.Abs(slip)>14){
                side15DriftTime+=dt;
                if(side15DriftTime>.35f&&pay)Side15StuntAdd(ref side15Drift,"Drift",Mathf.RoundToInt(Mathf.Abs(slip)*side15DriftTime));
            }else{
                if(side15DriftTime>.5f)Side15StuntNote("Drift  "+Mathf.RoundToInt(Mathf.Abs(slip))+" deg");
                side15DriftTime=0;
            }

            bool two=(left==2&&right==0)||(right==2&&left==0);
            if(two&&speed>7){
                side15TwoTime+=dt;
                if(side15TwoTime>.3f&&pay)Side15StuntAdd(ref side15Two,"Two wheels",Mathf.RoundToInt(side15TwoTime*30));
            }else side15TwoTime=0;

            if(speed>side15BestSpeed+0.4f&&speed>28){
                side15BestSpeed=speed;
                side15TopHold+=dt;
                if(side15TopHold>.4f){Side15StuntAdd(ref side15Top,"Top speed",Mathf.RoundToInt(speed*2.237f));side15TopHold=0;}
            }else side15TopHold=0;

            side15NearCool-=dt;
            if(side15NearCool<=0&&speed>8)Side15NearMiss(game,speed);

            if(side15ComboCash>0){
                side15ComboLeft-=dt;
                if(side15ComboLeft<=0)Side15StuntBank(game);
            }
            Side15LineFade(dt);
        }

        static float Side15Slip(Homecoming game){
            var v=Valley.PlayerVel;
            var f=Valley.PlayerForward;
            float forward=v.x*f.x+v.z*f.z;
            float side=v.x*f.z-v.z*f.x;
            if(forward<3)return 0;
            return Mathf.Atan2(side,forward)*Mathf.Rad2Deg;
        }

        void Side15NearMiss(Homecoming game,float speed){
            var me=game.Side15Player;
            var fwd=WorldData.Direction(game.Side15Heading);
            int count=Valley.CarCount;
            for(int i=0;i<count;i++){
                var c=Valley.Cars[i];
                var d=c.map-me;
                float dist=d.magnitude;
                if(dist<1.7f||dist>3.4f)continue;
                if(Mathf.Abs(Vector2.Dot(d,fwd))>4.5f)continue;
                if(c.speed<2&&speed<12)continue;
                side15NearSeen++;
                side15NearCool=.8f;
                Side15StuntAdd(ref side15Near,"Near miss",25);
                Side15StuntNote("Near miss");
                return;
            }
            // Race rivals count too.
            if(side15RaceOn){
                for(int i=0;i<Side15RivalCount;i++){
                    float dist=(side15Rival[i].map-me).magnitude;
                    if(dist>1.8f&&dist<3.3f){
                        side15NearCool=.8f;
                        Side15StuntAdd(ref side15Near,"Near miss",25);
                        Side15StuntNote("Near miss");
                        return;
                    }
                }
            }
        }

        void Side15StuntAdd(ref int bucket,string name,int points){
            if(points<=0)return;
            side15Game?.TalkDeed22(name=="Near miss"?TalkWord22.nearmiss:TalkWord22.stunt);
            int add=Mathf.Max(1,points/8);
            bucket=points;
            side15ComboCash+=add;
            side15ComboMul=Mathf.Min(8,1+side15ComboCash/40);
            side15ComboLeft=2.4f;
            if(side15ComboCash>side15BestCombo)side15BestCombo=side15ComboCash;
            Side15StuntNote(name);
        }

        void Side15StuntNote(string text){
            side15Line=text;
            side15LineLeft=1.6f;
            side15LineCash=-1;
        }

        void Side15StuntBank(Homecoming game){
            if(side15ComboCash<=0){side15ComboMul=1;return;}
            int score=side15ComboCash*side15ComboMul;
            side15StuntPays++;      // points and driving skill only, no money
            if(!game.QuestOn84&&Rally21.Running<0)game.Side15Tell("Stunt  "+score+" points   x"+side15ComboMul);     // the stage clock stands there
            if(side15Air>=40)Feed21.Tell("stunt",score);   // a second or more off the ground
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
        }

        void Side15StuntBreak(bool crash){
            if(crash&&side15ComboCash>0&&side15Game!=null)side15Game.Side15Tell("Combo lost");
            side15ComboCash=0;side15ComboMul=1;side15ComboLeft=0;
            side15AirTime=side15DriftTime=side15TwoTime=0;
            side15Air=side15Drift=side15Near=side15Two=side15Top=0;
            side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
        }

        bool Side15Airborne(Homecoming game,int grounded,float speed){
            if(speed<=6)return false;
            var data=game.TownData;
            float road=data!=null?data.Height(game.Side15Player):Valley.CarPos.y;
            float lift=Valley.CarPos.y-road;
            if(grounded>=2||lift<side15Ride+.08f)side15Ride=Mathf.Lerp(side15Ride,lift,.25f);
            bool lifted=lift>side15Ride+.32f;
            // Wheels stay marked down in classic tests, and a snapped pose never leaves the road.
            if(grounded==0&&lifted)return true;
            if(lifted&&Valley.PlayerVel.y>.15f)return true;
            return grounded==0&&speed>6&&lift>side15Ride+.18f;
        }

        void Side15JumpCheck(Homecoming game,bool air,float speed){
            if(!side15JumpsReady)return;
            var me=game.Side15Player;
            if(side15JumpFlying){
                if(air){side15JumpAir+=Valley.Dt>0?Valley.Dt:Time.deltaTime;side15JumpSettle=0;return;}
                if(++side15JumpSettle<3)return;
                int i=side15JumpLive;
                bool near=i>=0&&i<Side15JumpCount&&(me-side15JumpAt[i]).sqrMagnitude<52*52;
                bool landed=side15JumpAir>=.26f&&near&&speed>8;
                if(side15PlayProbe)Debug.Log($"AMHERST sidejobs landing {i}: {(landed?"counts":"NOT counted")}, air {side15JumpAir:F2} s, {Mathf.Sqrt((me-side15JumpAt[Mathf.Max(0,i)]).sqrMagnitude):F1} m from the lip, {speed:F1} m/s");
                side15JumpFlying=false;side15JumpLive=-1;side15JumpAir=0;side15JumpSettle=0;
                if(!landed||side15JumpBit[i]!=0)return;
                side15JumpBit[i]=1;side15JumpsFound=Side15Count(side15JumpBit);
                int prize=70+i*8;
                Side15Pay(game,prize,"jump");
                Side15BeginSlow(game);
                Homecoming.Ui76("step");
                game.Side15Tell(side15JumpName[i]+"   $"+prize);
                Side15StuntNote(side15JumpName[i]);
                return;
            }
            if(!air||speed<18f)return;
            for(int i=0;i<Side15JumpCount;i++){
                if(side15JumpBit[i]!=0)continue;
                var dir=WorldData.Direction(side15JumpHead[i]);
                var rel=me-side15JumpAt[i];
                float along=Vector2.Dot(rel,dir);
                if(along<.35f||along>48f)continue;
                if(rel.sqrMagnitude>52*52)continue;
                side15JumpFlying=true;side15JumpLive=i;side15JumpAir=Valley.Dt>0?Valley.Dt:Time.deltaTime;
                return;
            }
        }

        void Side15LineFade(float dt){
            if(side15LineLeft>0)side15LineLeft-=Mathf.Max(dt,Valley.RealDt);
        }
    }

    public sealed partial class Homecoming
    {
#if AMHERST_TESTS
        // Tests: one traffic car on the street here, driving that way; and how close it comes to the ramp.
        Neighbor side15ProbeCar;int side15ProbeCarUid;
        internal bool Side15ProbeCar(Vector2 at,Vector2 way){
            WorldData.Road best=null;int from=0,to=0;float near=7*7;Vector2 spot=at;
            foreach(var road in data.roads){
                if(road.type<1)continue;
                for(int i=1;i<road.points.Length;i++){
                    var a=road.points[i-1];var d=road.points[i]-a;float l=d.sqrMagnitude;if(l<1)continue;
                    var q=a+d*Mathf.Clamp01(Vector2.Dot(at-a,d)/l);float far=(q-at).sqrMagnitude;
                    if(far>=near)continue;
                    near=far;best=road;spot=q;bool up=Vector2.Dot(d,way)>0;from=up?1:-1;to=up?i:i-1;
                }
            }
            side15ProbeCar=best==null?null:SpawnAt(best,from,to,spot,true,true);
            side15ProbeCarUid=side15ProbeCar?.uid??0;
            return side15ProbeCar!=null;
        }
        internal bool Side15ProbeCarSee(Vector2 lip,Vector2 way,ref float gap,ref float past){
            var c=side15ProbeCar;if(c==null||c.uid!=side15ProbeCarUid||!traffic.Contains(c))return false;
            gap=Mathf.Min(gap,BoxGap(c.lane,c.forward,BodyLength(c),BodyWidth(c),lip-way*(Side15Host.Side15RampLen*.5f),way,Side15Host.Side15RampLen,Side15Host.Side15RampWide,out _));
            past=Vector2.Dot(c.lane-lip,way);return true;
        }
        internal string Side15ProbeCarWhy(){
            var c=side15ProbeCar;
            return c==null?"no car":$"{(traffic.Contains(c)?"in traffic":"taken out")} speed {c.speed:F1} stuck {c.stuck:F0} wait {c.waitReason62} on {c.waitUid62} gone {c.gone} held {c.held} road {c.road.name} at {c.lane}";
        }
        internal void Side15ProbeEmpty(){
            for(int i=traffic.Count-1;i>=0;i--)if(traffic[i].crash8==0&&(traffic[i].lane-player).sqrMagnitude<220*220)traffic.RemoveAt(i);
        }
        internal float StreetHealthNow=>street13Health;
        int side15SeenHit,side15SeenRule;float side15SeenHealth;
        internal float Side15ProbeLost;
        // A spin is logged even when no crash was counted: what is round the car, and under its wheels.
        float side15ProbeTold;
        internal void Side15ProbeSpin(int n,Vector2 lip,Vector2 dir){
            float spin=chassis.angularVelocity.y;
            if(Mathf.Abs(spin)<2.5f||Time.time-side15ProbeTold<.15f)return;
            side15ProbeTold=Time.time;
            var me=player-lip;var text=new System.Text.StringBuilder();
            foreach(var c in Physics.OverlapBox(chassis.position+Vector3.up*.6f,new Vector3(1.5f,1f,3f),chassis.rotation))
                if(!c.transform.IsChildOf(chassis.transform))text.Append($" near [{Crash16Name(c)}]");
            for(int i=0;i<4;i++)if(tires[i].GetGroundHit(out var w))
                text.Append($" wheel {i} on [{Crash16Name(w.collider)}] {w.point.y-data.Height(new Vector2(w.point.x,-w.point.z)):F2} m up");
            Debug.Log($"AMHERST sidejobs spin jump {n}: {spin:F1} rad/s at along {Vector2.Dot(me,dir):F1} aside {me.x*dir.y-me.y*dir.x:F1}, speed {speed:F1}{text}");
        }
        internal void Side15ProbeWatch(){side15SeenHit=crash8Impacts;side15SeenRule=crash8RuleHits;side15SeenHealth=street13Health;crash16Lines=0;crash16Last=null;}
        internal void Side15ProbeLog(int n,Vector2 lip,Vector2 dir,string phase){
            if(crash8Impacts==side15SeenHit&&street13Health>side15SeenHealth-.01f)return;
            var off=new Vector2(crash8Point.x,-crash8Point.z)-lip;var me=player-lip;
            Side15ProbeLost+=Mathf.Max(0,side15SeenHealth-street13Health);
            var near=new System.Text.StringBuilder();
            foreach(var c in Physics.OverlapSphere(crash8Point,.6f))if(!c.transform.IsChildOf(chassis.transform))near.Append(Crash16Name(c)).Append("; ");
            Debug.Log($"AMHERST sidejobs crash jump {n} {phase}: {crash8Impacts-side15SeenHit} hit(s), dv {crash8LastDv:F1} m/s, normal y {crash8Normal.y:F2}, at along {Vector2.Dot(off,dir):F1} aside {off.x*dir.y-off.y*dir.x:F1} above road {crash8Point.y-data.Height(new Vector2(crash8Point.x,-crash8Point.z)):F2}, car along {Vector2.Dot(me,dir):F1} aside {me.x*dir.y-me.y*dir.x:F1} turned {Mathf.DeltaAngle(Mathf.Atan2(dir.x,-dir.y)*Mathf.Rad2Deg,heading*Mathf.Rad2Deg):F0} speed {speed:F1}, rule hits {crash8RuleHits-side15SeenRule}, health {side15SeenHealth:F0} to {street13Health:F0}, near [{near}]");
            side15SeenHit=crash8Impacts;side15SeenRule=crash8RuleHits;side15SeenHealth=street13Health;
        }
#endif
    }
}
