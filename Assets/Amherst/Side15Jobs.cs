using System.Collections.Generic;
using UnityEngine;

// Taxi fares and porch suppers. Hold 5 or 6 in a car to start or stop.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15MissLimit=3;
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
        string side15JobLine="",side15JobWho="",side15JobSub="";
        int side15JobShown=-1,side15JobLeftShown=-1;

        void Side15JobsStart(){
            side15JobRoute.Clear();
            side15JobOn=false;
        }

        void Side15ToggleJob(Homecoming game,bool food){
            if(side15RaceOn){game.Side15Tell("Finish the race first");return;}
            if(side15JobOn&&side15JobFood==food){Side15JobsClear("shift ended");game.Side15Tell(food?"Supper run ended":"Fare shift ended");return;}
            if(side15JobOn)Side15JobsClear("switched");
            if(game.Side15Walking){game.Side15Tell("Get in a car first");return;}
            side15JobOn=true;side15JobFood=food;side15JobMiss=0;side15JobCarry=false;
            if(food)side15FoodStreak=0;else side15TaxiStreak=0;
            game.Side15Tell(food?"Hold 6 again to stop the supper run":"Hold 5 again to stop the fare shift");
            Side15JobNext(game);
        }

        void Side15JobsClear(string why){
            side15JobOn=false;side15JobCarry=false;side15JobRoute.Clear();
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
            if(path==null||path.Count==0){side15JobRoute.Add(from);side15JobRoute.Add(to);return;}
            for(int i=0;i<path.Count&&side15JobRoute.Count<240;i++)side15JobRoute.Add(path[i]);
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
