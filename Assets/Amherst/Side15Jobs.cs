using System.Collections.Generic;
using UnityEngine;

// Taxi fares and porch suppers. Hold 5 or 6 in a car to start or stop.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15MissLimit=3;
        const float Side15JobOffDist=40f,Side15JobReplanGap=2.4f;
        static readonly string[] Side15People={
            "Nell","Omar","Pia","Quinn","Rafi","Sable","Tomas","Una","Vera","Wes","Yara","Zeke"
        };
        static readonly string[] Side15Orders={
            "bean stew","corn cakes","river pie","apple rolls","lentil pot","honey bread"
        };

        bool side15JobOn,side15JobFood,side15JobCarry;
        int side15JobMiss,side15JobPay,side15JobHits,side15JobName;
        float side15JobLeft,side15JobClock,side15JobLimit,side15JobSmooth;
        Vector2 side15JobPick,side15JobDrop,side15JobMark;
        readonly List<Vector2> side15JobRoute=new List<Vector2>(128);
        int side15JobNext;
        float side15JobReplanWait;
        string side15JobLine="",side15JobWho="",side15JobSub="";
        int side15JobShown=-1,side15JobLeftShown=-1;

        void Side15JobsStart(){
            side15JobRoute.Clear();
            side15JobNext=0;side15JobReplanWait=0f;
            side15JobOn=false;
        }

        void Side15ToggleJob(Homecoming game,bool food){
            if(side15RaceOn){game.Side15Tell("Finish the race first");return;}
            if(side15JobOn&&side15JobFood==food){Side15JobsClear("shift ended");game.Side15Tell(food?"Supper run ended":"Fare shift ended");return;}
            if(side15JobOn)Side15JobsClear("switched");
            if(game.Side15Walking){game.Side15Tell("Get in a car first");return;}
            side15JobOn=true;side15JobFood=food;side15JobMiss=0;side15JobCarry=false;
            if(food)side15FoodStreak=0;else side15TaxiStreak=0;
            game.Side15Tell(food?Pad16Hints.Either("Hold {Supper} again to stop the supper run","Hold Supper on the {Wheel} wheel again to stop the supper run"):
                Pad16Hints.Either("Hold {Taxi} again to stop the fare shift","Hold Taxi on the {Wheel} wheel again to stop the fare shift"));
            Side15JobNext(game);
        }

        void Side15JobsClear(string why){
            side15JobOn=false;side15JobCarry=false;side15JobRoute.Clear();
            side15JobNext=0;side15JobReplanWait=0f;
            side15JobLine="";side15JobShown=-1;
        }

        void Side15JobsTick(Homecoming game,float dt){
            if(!side15JobOn||dt<=0)return;
            if(game.Side15Walking){Side15JobsClear("left the car");game.Side15Tell("The shift ended when you left the car");return;}
            if(Side15HitHard(game)){
                Side15JobsClear("wreck");
                game.Side15Tell("The car is wrecked. The shift is over");
                return;
            }
            if(game.Side15Impacts!=side15SeenImpacts)side15JobHits++;
            float pace=Mathf.Abs(game.Side15Speed);
            if(pace>1)side15JobSmooth+=dt;
            side15JobLeft-=dt;
            side15JobClock+=dt;
            if(side15JobLeft<=0){
                side15JobMiss++;
                side15TaxiStreak=side15JobFood?side15TaxiStreak:0;
                side15FoodStreak=side15JobFood?0:side15FoodStreak;
                game.Side15Tell(side15JobFood?"The order went cold":"The fare gave up");
                if(side15JobMiss>=Side15MissLimit){
                    Side15JobsClear("missed");
                    game.Side15Tell("Three missed. The shift is over");
                    return;
                }
                Side15JobNext(game);
                return;
            }
            var here=game.Side15Player;
            if(!side15JobCarry){
                if((here-side15JobPick).sqrMagnitude<9*9&&pace<2.4f){
                    side15JobCarry=true;
                    Side15JobRoute(game,here,side15JobDrop);
                    side15JobMark=side15JobDrop;
                    side15JobLimit=Side15LimitSeconds(game,side15JobRoute);
                    side15JobLeft=side15JobLimit;
                    side15JobClock=0;side15JobHits=0;side15JobSmooth=0;
                    Side15JobText();
                    Side15ChimePlay(side15Chime,.45f);
                    game.Side15Tell(side15JobFood?"Order aboard":"Passenger aboard");
                }
            }else if((here-side15JobDrop).sqrMagnitude<9*9&&pace<2.4f){
                Side15JobPay(game);
                Side15JobNext(game);
            }
            Side15JobRouteStep(game,here,dt);
            Side15JobText();
        }

        void Side15JobNext(Homecoming game){
            side15JobCarry=false;side15JobHits=0;side15JobSmooth=0;side15JobClock=0;
            var here=game.Side15Player;
            if(!Side15PickStop(game,here,180,780,side15JobFood?11:3,out side15JobPick))side15JobPick=here+new Vector2(40,20);
            if(!Side15PickStop(game,side15JobPick,220,980,side15JobFood?29:17,out side15JobDrop))side15JobDrop=side15JobPick+new Vector2(-60,80);
            if(game.SidewalkNear(side15JobPick,out var walk))side15JobPick=walk;
            if(game.SidewalkNear(side15JobDrop,out var walk2))side15JobDrop=walk2;
            side15JobMark=side15JobPick;
            Side15JobRoute(game,here,side15JobPick);
            side15JobLimit=Side15LimitSeconds(game,side15JobRoute);
            side15JobLeft=side15JobLimit;
            side15JobName=(side15Fares+side15Foods+side15JobMiss+Valley.Frame)&31;
            Side15JobText();
        }

        void Side15JobRoute(Homecoming game,Vector2 from,Vector2 to){
            side15JobRoute.Clear();
            var path=game.RouteBetween(from,to);
            if(path==null||path.Count==0){side15JobRoute.Add(from);side15JobRoute.Add(to);}
            else for(int i=0;i<path.Count&&side15JobRoute.Count<240;i++)side15JobRoute.Add(path[i]);
            side15JobNext=side15JobRoute.Count>1?1:0;
            side15JobReplanWait=Side15JobReplanGap;
            Side15JobAdvance(from,out _);
        }

        void Side15JobAdvance(Vector2 here,out float bestD2){
            int n=side15JobRoute.Count;
            if(n<2){
                side15JobNext=0;
                bestD2=n==1?(side15JobRoute[0]-here).sqrMagnitude:float.PositiveInfinity;
                return;
            }
            int startSeg=Mathf.Clamp(side15JobNext-1,0,n-2);
            bestD2=float.PositiveInfinity;
            int bestNext=Mathf.Clamp(side15JobNext,1,n-1);
            for(int i=startSeg;i<n-1;i++){
                var a=side15JobRoute[i];var ab=side15JobRoute[i+1]-a;
                float len2=ab.sqrMagnitude;
                float t=len2>1e-6f?Mathf.Clamp01(Vector2.Dot(here-a,ab)/len2):0f;
                var q=a+ab*t;
                float d2=(q-here).sqrMagnitude;
                if(d2<bestD2-1e-4f||(d2<=bestD2+1e-4f&&i+1>bestNext)){bestD2=d2;bestNext=i+1;}
            }
            if(bestNext>side15JobNext)side15JobNext=bestNext;
        }

        internal void Side15JobRouteStep(Homecoming game,Vector2 here,float dt){
            if(!side15JobOn)return;
            if(side15JobReplanWait>0f)side15JobReplanWait=Mathf.Max(0f,side15JobReplanWait-dt);
            Side15JobAdvance(here,out float d2);
            if(d2>Side15JobOffDist*Side15JobOffDist&&side15JobReplanWait<=0f)
                Side15JobRoute(game,here,side15JobMark);
        }

        bool Side15PickStop(Homecoming game,Vector2 from,float near,float far,int salt,out Vector2 stop){
            stop=from;
            var data=game.TownData;
            if(data==null||data.roads==null||data.roads.Length==0)return false;
            int n=data.roads.Length;
            for(int k=0;k<18;k++){
                int id=(Valley.HashInt(side15Fares*17+side15Foods*9+k+salt,n)+k)%n;
                var road=data.roads[id];
                if(road==null||road.points==null||road.points.Length<2||road.type<1)continue;
                int pi=Valley.HashInt(id+salt+k*3,road.points.Length);
                var p=road.points[pi];
                float d=Vector2.Distance(from,p);
                if(d<near||d>far)continue;
                if(!game.Side15Resident(p))continue;
                if(game.TownView!=null&&game.TownView.InBuilding(p))continue;
                stop=p;return true;
            }
            return false;
        }

        void Side15JobPay(Homecoming game){
            int streak=side15JobFood?side15FoodStreak:side15TaxiStreak;
            float early=side15JobLimit>1?Mathf.Clamp01(side15JobLeft/side15JobLimit):0;
            int basePay=side15JobFood?18:22;
            int tip=Mathf.RoundToInt(6+10*early+(side15JobHits==0?8:side15JobHits<3?3:0));
            int steps=streak<10?streak:10;
            int pay=Mathf.RoundToInt((basePay+tip+steps*2)*Skills16.FareBonus);
            side15JobPay=pay;
            Side15Pay(game,pay,side15JobFood?"supper":"fare");
            if(side15JobFood){side15Foods++;side15FoodStreak++;}
            else{side15Fares++;side15TaxiStreak++;}
            Side15ChimePlay(side15Chime,.55f);
            game.Side15Tell((side15JobFood?"Supper paid  $":"Fare paid  $")+pay+(streak>0?"   streak "+(streak+1):""));
        }

        void Side15JobText(){
            int left=Mathf.CeilToInt(Mathf.Max(0,side15JobLeft));
            int stamp=left+(side15JobCarry?1000:0)+side15JobMiss*10000;
            if(stamp==side15JobShown)return;
            side15JobShown=stamp;side15JobLeftShown=left;
            side15JobSub=left+" s    miss "+side15JobMiss+" / 3";
            string who=Side15People[side15JobName%Side15People.Length];
            side15JobWho=who;
            if(side15JobFood){
                string order=Side15Orders[side15JobName%Side15Orders.Length];
                side15JobLine=side15JobCarry?("Take the "+order+" to "+who):("Collect "+order+" for "+who);
            }else side15JobLine=side15JobCarry?("Drive "+who+" on"):("Pick up "+who);
        }

        internal static bool Radar15Job(out Vector2 mark,out bool food,out List<Vector2> route,out int next){
            var s=side15Live;
            if(s==null||!s.side15JobOn){mark=default;food=false;route=null;next=0;return false;}
            mark=s.side15JobMark;food=s.side15JobFood;route=s.side15JobRoute;next=s.side15JobNext;
            return true;
        }

        internal static void Radar15ProbeJob(bool on,Vector2 mark,bool food,List<Vector2> route){
            var s=side15Live;
            if(s==null)return;
            if(!on){s.Side15JobsClear("radar probe");return;}
            s.side15JobOn=true;s.side15JobFood=food;s.side15JobMark=mark;
            s.side15JobRoute.Clear();
            if(route!=null)for(int i=0;i<route.Count;i++)s.side15JobRoute.Add(route[i]);
            s.side15JobNext=s.side15JobRoute.Count>1?1:0;
            s.side15JobReplanWait=Side15JobReplanGap;
        }

        internal static void Radar15ProbeJobStep(Homecoming game,Vector2 here,float dt){
            var s=side15Live;
            if(s==null)return;
            s.Side15JobRouteStep(game,here,dt);
        }

        internal static float Radar15ProbeJobLimit{
            get=>side15Live!=null?side15Live.side15JobLimit:0f;
            set{if(side15Live!=null)side15Live.side15JobLimit=value;}
        }

        void Side15DrawJobMark(){
            if(!side15JobOn||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            var at=data.World(side15JobMark,1.4f+Mathf.Sin(Valley.Time*3f)*.15f);
            if(!Valley.Visible(at,3))return;
            var pose=Matrix4x4.TRS(at,Quaternion.Euler(0,Valley.Time*40,0),Vector3.one*1.1f);
            Side15Put(side15Spike,side15Glow,pose);
        }
    }
}
