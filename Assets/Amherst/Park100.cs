using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Folk { internal Park100Seat park100; }

        sealed partial class Park100Seat
        {
            internal int site,role,slot=-1,signal,stamp;
            internal Vector2 home;
            internal float yaw;
            internal int key=>site*16+role;
            internal float time,blend,swing,bend;
        }

        sealed class Park100Site
        {
            internal readonly Park100Seat[] seats;
            internal readonly Vector2[] spots;
            internal readonly float[] headings;
            internal int turn,throws,catches,intercept,lines,car;
            internal float elapsed,cooldown,notice,packing,throwError,catchError,wait;
            internal bool paused,launched,landed,dropped,reacted,caught;
            internal Vector3 release,landing;
            internal Park100Site(int site){
                seats=new Park100Seat[site==0?16:13];
                spots=new Vector2[seats.Length];headings=new float[seats.Length];
                for(int i=0;i<seats.Length;i++)seats[i]=new Park100Seat{site=site,role=i};
            }
        }
        readonly Park100Site[] park100={new(0),new(1),new(2)};

        void Park100Release(Folk f,bool drop){
            var s=f.park100;
            if(s==null)return;
            Park100Hide(s,drop);
            s.slot=-1;s.grounded100=s.settled=false;s.hand=default;
            f.park100=null;
            if(f.act==Doing.Park)f.act=Doing.None;
            var site=park100[s.site];
            site.dropped|=drop;
            if(s.role>1||!Park100Disc(s.site))return;
            var disc=Park100Disc(s.site);
            if(!drop)disc.gameObject.SetActive(false);
            else if(disc.gameObject.activeSelf){
                var p=disc.position;
                p.y=Park100Floor(p,false)+.017f;
                disc.SetPositionAndRotation(p,Quaternion.identity);
            }
        }

        void Park100Leave(Park100Site site,bool panic,Vector2 cause){
            foreach(var s in site.seats){
                if(s.slot<0)continue;
                var f=folks[s.slot];
                Park100Release(f,panic);
                if(f.rag!=null||f.coop29Down>0||f.life21!=0||f.pinned||f.hurt||f.flee>0)continue;
                f.state=FolkState.Walking;f.clock=f.think=0;
                var away=f.map-cause;
                var way=panic&&away.sqrMagnitude>.01f?away.normalized:Direction(f.heading);
                if(!panic&&Valley.Weather==2&&SidewalkNear(f.map,out var walk))way=(walk-f.map).normalized;
                f.want=Heading(way);
                f.fleeWay=way;f.fleeWait=.04f*s.role;
                if(panic||Valley.Weather==2)f.flee=panic?5:3;
                else f.speed=1.45f;
            }
            site.packing=0;site.cooldown=panic?75:8;
        }

        // Trade an unseen walker for a lawn place when the local crowd is full.
        bool Park100Room(Vector2 eye,int target){
            CrowdRadius99(eye,target,out int count);
            if(count<target&&CrowdRoom99>0)return true;
            for(int i=folks.Length-1;i>=0;i--){
                var f=folks[i];
                if(!f.alive||f.state!=FolkState.Walking||f.act!=Doing.None||f.lead>=0||f.partner>=0||
                    f.faction28!=0||f.life21!=0||Interrupted22(f)||Protected22(i,f)||Coop29Held(i)||Rage27Driver(f.id))continue;
                float d=(f.map-eye).sqrMagnitude;
                if(d<24*24||d>=120*120||CrowdSeen99(f.map)||Coop29Keeps(f.map,94))continue;
                FolkRemove(i);return true;
            }
            return false;
        }

        bool Park100Danger(int site,Vector2 p,bool car,bool alarm){
            if((p-Park100Center(site)).sqrMagnitude>85*85)return false;
            if(alarm)return true;
            if(car)foreach(var spot in park100[site].spots)
                if(spot!=default&&(spot-p).sqrMagnitude<27*27)return town.Park100Surface(p);
            return false;
        }

        bool Park100Alarm(int index,out Vector2 cause){
            cause=player;
            if(!coop16ServerOn&&Park100Danger(index,player,motoring,street13Stars>0||street13Swing>=0||
                Valley.Time-guns27FiredAt<1))return true;
            if(coop16On)for(int j=0;j<coop16Guests.Length;j++){
                if(j==Coop16Me||!Coop29Present(j))continue;
                var g=coop16Guests[j];
                bool alarm=g.stars>0||g.pose.pose==1||g.pose.pose==2||g.pose.pose==Fight30StompPose||
                    g.firedAt77>=0&&Valley.Time-g.firedAt77<1;
                if(!Park100Danger(index,g.map,(g.flags&(F16Walking|F16Riding))==0,alarm))continue;
                cause=g.map;return true;
            }
            // Spread road checks across frames. A direct impact still goes through Rag10.
            var site=park100[index];
            int cars=Mathf.Min(Valley.CarCount,Valley.Cars.Length);
            for(int j=0;j<Mathf.Min(2,cars);j++){
                site.car=(site.car+1)%cars;
                ref var car=ref Valley.Cars[site.car];
                if(car.upper||Mathf.Abs(car.speed)<.5f||!Park100Danger(index,car.map,true,false))continue;
                cause=car.map;return true;
            }
            foreach(var s in site.seats){
                if(s.slot<0)continue;
                var f=folks[s.slot];
                if(f.rag==null&&f.coop29Down<=0&&f.flee<=0&&!f.hurt&&f.life21==0&&f.act==Doing.Park)continue;
                cause=f.map;return true;
            }
            return false;
        }

        void Park100Tick(float dt,bool fill){
            long until=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/5000;
            bool dry=Valley.Weather!=2&&rain<.1f;
            bool open=dry&&Valley.Hour>=10&&SkyVector(Valley.Hour+1-SolarNoon,Declination).y>0;
            for(int i=0;i<park100.Length;i++){
                var site=park100[i];
                var center=Park100Center(i);
                var eye=coop16On?Coop29Nearest(center):FolkEye;
                float d=(center-eye).sqrMagnitude;
                if(d<345*345&&park100Survey[i].done<8)
                    Park100Layout(i,site.spots,site.headings,until);
                int occupied=0;
                foreach(var s in site.seats)if(s.slot>=0)occupied++;
                if(d>205*205){
                    if(occupied>0)foreach(var s in site.seats)if(s.slot>=0)FolkRemove(s.slot);
                    if(site.dropped){
                        foreach(var s in site.seats)Park100Hide(s,false);
                        if(Park100Disc(i))Park100Disc(i).gameObject.SetActive(false);
                        site.dropped=false;
                    }
                    site.cooldown=0;
                    continue;
                }
                site.cooldown-=dt;
                if(occupied==0&&(!open||site.cooldown>0))continue;
                if(occupied==0&&park100Survey[i].places==0)continue;
                if(Park100Alarm(i,out var cause)){
                    Park100Leave(site,true,cause);continue;
                }
                if(!open||site.packing>0&&occupied>0){
                    site.packing+=dt*(dry?.69f:1.8f);
                    if(site.packing>=1){Park100Leave(site,false,center);site.packing=0;continue;}
                }else if(occupied<park100Survey[i].places&&d<180*180){
                    int target=CrowdShare99(eye);
                    foreach(var s in site.seats){
                        if(s.slot>=0||site.spots[s.role]==default)continue;
                        var p=site.spots[s.role];
                        if((p-eye).sqrMagnitude>118*118||!fill&&CrowdSeen99(p,3)||!FolkFree(p,.68f))continue;
                        if(target<=0||!Park100Room(eye,target))break;
                        int slot=FolkSlot();if(slot<0)break;
                        var f=FolkMake(slot,p,site.headings[s.role]);
                        f.wear=0;f.speed=1.35f;f.jogger=false;
                        f.act=Doing.Park;f.state=FolkState.Standing;
                        f.pace=f.lift=0;f.clock=1e6f;
                        park100Dirty=true;f.park100=s;s.slot=slot;s.blend=fill?1:0;
                        s.home=p;s.yaw=f.heading;
                        if(occupied++==0){
                            site.elapsed=site.packing=site.wait=0;site.turn=site.intercept=0;
                            site.launched=site.landed=false;
                        }
                        if(!fill)break;
                    }
                }
                if(occupied>0)Park100Play(site,dt,false);
            }
        }

        // Lawn actors have no street accessories. Their two color bytes carry the
        // place and play state, and the normal gait phase carries the play clock.
        void Park100Mirror(int slot,Folk f,Coop16Person p){
            if(f.park100!=null&&(f.act!=Doing.Park||f.park100.key!=p.coat)){
                var site=park100[f.park100.site];
                bool changing=f.act==Doing.Park;
                Park100Release(f,p.dead||(p.flags&2)!=0||site.packing==0&&Valley.Weather!=2);
                if(changing)f.act=Doing.Park;
            }
            if(f.act!=Doing.Park)return;
            if((uint)p.coat/16>=park100.Length||p.coat%16>=park100[p.coat/16].seats.Length){
                f.act=Doing.None;f.coat=f.trim=0;return;
            }
            var s=park100[p.coat/16].seats[p.coat%16];
            if(s.slot>=0&&s.slot!=slot)Park100Release(folks[s.slot],false);
            if(s.slot<0){s.blend=1;park100Dirty=true;}
            // A new keeper can inherit a pair while one player is retrieving a miss.
            if(s.role<2){
                int turn=p.trim%10;
                if(turn%5==4&&s.role!=(turn&1)&&p.phase>.35f&&p.phase<.995f){
                    var other=park100[s.site].seats[1-s.role];
                    if(other.slot>=0){
                        var source=coop16Folk[other.slot];
                        s.home=source.map+Direction(source.heading)*10;
                        s.yaw=source.heading+Mathf.PI;
                    }else if(s.home==default){s.home=p.map;s.yaw=p.heading;}
                }else{s.home=p.map;s.yaw=p.heading;}
            }
            f.park100=s;s.slot=slot;f.coat=f.trim=0;
        }

        const float Park100Period=4.8f;
        void Park100MirrorTick(float dt){
            foreach(var site in park100){
                int latest=-1;
                foreach(var s in site.seats)
                    if(s.slot>=0&&(latest<0||crowdHeard71[s.slot]>crowdHeard71[latest]))latest=s.slot;
                if(latest<0)continue;
                var p=coop16Folk[latest];
                int turn=p.trim%10;
                if(turn!=site.turn){site.launched=site.landed=false;site.landing=default;}
                site.turn=turn;site.paused=p.trim/10==1;
                site.intercept=Mathf.Max(0,p.trim/10-2);
                site.packing=p.trim/10==2?Mathf.Min(1,site.packing+dt*(Valley.Weather==2?1.8f:.69f)):0;
                site.elapsed=Mathf.Min(Park100Period,p.phase*Park100Period+
                    (site.paused?0:(float)(Coop16Now-crowdHeard71[latest])));
                Park100Play(site,dt,true);
            }
        }

        static readonly string[] park100Calls={
            "That's a bold place to stand.  {Interact} Catch","You're in the game now.  {Interact} Catch",
            "He thinks you have the ball.","You're on his team now.",
            "Requests cost extra.","That was the quiet part.",
            "You're blocking the good light.","I just lost my page.",
            "Is this on the exam?","Office hours are over.",
            "Watch the lunch.","We only packed three."
        };

        Vector3 Park100Reach(Folk f)=>data.World(f.map)+Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0)*
            new Vector3(.275f,1.31f,.45f)*f.scale;
        static Vector3 Park100Arc(Vector3 a,Vector3 b,float u)=>
            Vector3.Lerp(a,b,u)+Vector3.up*(2.12f*u*(1-u));

        void Park100Play(Park100Site site,float dt,bool mirror){
            var seats=site.seats;
            bool pair=seats[0].slot>=0&&seats[1].slot>=0;
            var a=pair?folks[seats[site.turn&1].slot]:null;
            var b=pair?folks[seats[1-(site.turn&1)].slot]:null;
            bool blocked=false;
            int call=-1;
            if(!coop16ServerOn&&walking){
                if(pair&&Park100Gap(player,a.map,b.map)<1.4f){blocked=true;call=0;}
                else if(seats[2].slot>=0){
                    var owner=folks[seats[2].slot];
                    if(Park100Gap(player,owner.map,owner.map+Direction(owner.heading)*6)<1){call=1;blocked=true;}
                }
                if(call<0)foreach(var s in seats){
                    if(s.role>=3&&s.slot>=0&&(folks[s.slot].map-player).sqrMagnitude<1.45f){
                        call=s.role<=4?s.role-1:s.role<=6?4:5;break;
                    }
                }
                site.notice-=dt;
                if(call>=0&&site.notice<=0){
                    Tell(park100Calls[call*2+(site.lines++&1)],3);site.notice=7;
                }
            }
            if(!mirror){
                if(pair&&coop16On)for(int j=0;j<coop16Guests.Length;j++)
                    if(j!=Coop16Me&&Coop29Present(j)&&Park100Gap(coop16Guests[j].map,a.map,b.map)<1.4f)blocked=true;
                // Wait for a clear lane, then let a player who stays join the exchange.
                if(!blocked)site.wait=0;
                else site.wait+=dt;
                site.paused=blocked&&site.wait<2.4f&&site.elapsed<.66f;
                if(!site.paused)site.elapsed+=dt;
                if(site.elapsed>=Park100Period){
                    site.elapsed-=Park100Period;site.turn=(site.turn+1)%10;
                    site.launched=site.landed=false;site.intercept=0;site.landing=default;
                }
            }
            float t=site.elapsed;
            int from=site.turn&1;
            bool miss=site.turn%5==4;
            if(site.intercept==0){site.caught=false;site.reacted=false;}
            if(pair&&!mirror&&!miss&&t>=.8f&&t<1.8f&&site.intercept==0){
                float u=t-.8f;
                var point=Park100Arc(Park100Reach(a),Park100Reach(b),u);
                var map=new Vector2(point.x,-point.z);
                if(!coop16ServerOn&&walking&&(map-player).sqrMagnitude<.46f){
                    site.intercept=Mathf.Clamp(Mathf.RoundToInt(u*20),1,20);
                }
                if(coop16On)for(int j=0;j<coop16Guests.Length;j++){
                    if(j==Coop16Me||!Coop29Present(j))continue;
                    var g=coop16Guests[j];
                    if((g.flags&F16Walking)!=0&&(map-g.map).sqrMagnitude<.46f)
                        site.intercept=Mathf.Clamp(Mathf.RoundToInt(u*20),1,20);
                }
            }
            if(pair&&!site.reacted&&site.intercept>0&&!coop16ServerOn&&walking){
                site.reacted=true;
                var hit=Park100Arc(Park100Reach(a),Park100Reach(b),site.intercept*.05f);
                if((player-new Vector2(hit.x,-hit.z)).sqrMagnitude<1.21f){
                    site.caught=GameOwnsInput&&I1Held(Cmd.Interact);
                    if(!site.caught&&Move10Active&&m10State==M10.Ground){
                        m10State=M10.Stagger;m10Time=0;m10Length=.26f;m10Impact=.4f;
                        m10Vel=(b.map-a.map).normalized*.65f;
                    }
                    Tell(site.caught?"Nice hands.":"Heads up.",2);
                }
            }
            foreach(var s in seats){
                if(s.slot<0)continue;
                var f=folks[s.slot];
                s.time=site.turn*Park100Period+t;
                s.blend=site.packing>0?Mathf.SmoothStep(1,0,site.packing):Mathf.MoveTowards(s.blend,1,dt);
                s.signal=site.turn+10*(site.packing>0?2:site.paused?1:site.intercept>0?2+site.intercept:0);
                s.stamp=Mathf.RoundToInt(t*255/Park100Period);
                if(s.role>1||!pair)continue;
                bool receiver=s.role!=from;
                float reach=receiver?(site.intercept>0?2.75f:1.8f):.8f;
                s.swing=1-Mathf.SmoothStep(0,1,(Mathf.Abs(t-reach)-.08f)/.39f);
                s.bend=0;
                if(!miss||!receiver){
                    if(!mirror&&f.vel!=default){f.vel=default;f.pace=0;}
                    continue;
                }
                s.bend=1-Mathf.SmoothStep(0,1,(Mathf.Abs(t-3.22f)-.08f)/.38f);
                if(mirror||dt<=0)continue;
                var dir=Direction(s.yaw);
                var home=s.home;
                float outWay=Ramp(1.9f,2.92f,t)-Ramp(3.55f,4.76f,t);
                var goal=home-dir*(1.32f*outWay);
                f.heading=FolkTurn(f.heading,Heading(dir)+(t>1.73f&&t<2.72f?Mathf.PI:0),dt*9);
                Rag10Walk(f,(goal-f.map)/dt,dt,false);
            }
        }

        Vector3 Park100Hold(Folk f,Park100Seat s){
            var q=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
            var reach=Vector3.Lerp(new Vector3(-.052f,1.13f,.341f),new Vector3(.275f,1.31f,.45f),s.swing);
            reach.x+=.096f*Mathf.Sin(s.swing*Mathf.PI);
            var hand=data.World(f.map)+q*reach*f.scale;
            if(s.bend>0)hand.y=Mathf.Lerp(hand.y,Park100Floor(hand,false)+.045f,s.bend);
            return hand;
        }

        void Park100Draw(){
            if(!park100Root)return;
            Park100Flatten();
            foreach(var site in park100){
                var seats=site.seats;
                if(seats[0].slot<0||seats[1].slot<0)continue;
                var left=seats[site.turn&1];var right=seats[1-(site.turn&1)];
                var a=folks[left.slot];var b=folks[right.slot];
                float t=site.elapsed;
                bool miss=site.turn%5==4;
                float catchAt=miss?3.22f:site.intercept>0?2.75f:1.8f;
                Vector3 end=Park100Reach(b);
                if(miss&&(!site.launched||site.landing==default)){
                    var p=right.home-Direction(right.yaw)*1.32f;
                    end=data.World(p)+Quaternion.Euler(0,right.yaw*Mathf.Rad2Deg,0)*
                        new Vector3(-.052f,0,.341f)*b.scale;
                    end.y=Park100Floor(end,false)+.019f;
                    site.landing=end;
                }
                if(miss)end=site.landing;
                // Keep the same flight endpoints on every camera.
                if(t>=.8f&&!site.launched){
                    site.release=Park100Reach(a);
                    if(a.near>=0&&left.hand!=default&&t<.89f){
                        site.throwError=Mathf.Max(site.throwError,Vector3.Distance(site.release,left.hand));site.throws++;
                    }
                    site.launched=true;
                }
                if(t>=catchAt&&!site.landed){
                    if(!miss&&b.near>=0&&right.hand!=default&&t<catchAt+.09f){
                        site.catchError=Mathf.Max(site.catchError,Vector3.Distance(end,right.hand));site.catches++;
                    }
                    site.landed=true;
                }
                Vector3 pos;
                if(t<.8f)pos=a.near>=0?left.hand:Park100Hold(a,left);
                else if(t>=catchAt)pos=b.near>=0?right.hand:Park100Hold(b,right);
                else if(site.intercept>0){
                    float hit=site.intercept*.05f;
                    Vector3 point=Park100Arc(site.release,end,hit);
                    float since=t-.8f-hit;
                    if(site.caught&&walking&&activePerson!=null&&since>=0&&since<.38f){
                        var root=activePerson.body;
                        float weight=Mathf.Min(Ramp(0,.08f,since),1-Ramp(.29f,.38f,since));
                        var palm=point-root.forward*.109f;
                        Grip77(activePerson.right,palm,root.right-Vector3.up,root.forward,root.right,.014f,weight);
                    }
                    pos=since<0?Park100Arc(site.release,end,t-.8f):
                        Park100Arc(point,end,Mathf.Clamp01((since-.38f)/(1.57f-hit)));
                }else pos=Park100Arc(site.release,end,Mathf.Clamp01((t-.8f)/(miss?1.36f:1)));
                if(pos==default)continue;
                Park100Show(Park100Disc(left.site),pos,Quaternion.Euler(0,1250*t,0));
            }
        }
    }
}
