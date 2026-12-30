using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const double Coop29RewindSeconds=.6;
        const float Coop29BodyMargin=.25f;

#if AMHERST_TESTS
        int coop29TestSigns,coop29TestFlashes;
        void Coop29TestAim(int seat,bool head){
            var g=coop16Guests[seat];
            if(!g.track.Sample(Coop16Now,out var foot,out _)){Coop16Check(false,"victim has a track");return;}
            var eye=Guns27Muzzle;
            var camera=lens.transform;
            var old=camera.position;var turn=camera.rotation;
            camera.SetPositionAndRotation(eye,Quaternion.LookRotation(foot+Vector3.up*(head?1.62f:1.1f)-eye));
            guns27Aiming=true;arms29Bloom=0;
            try{Guns27Shoot(.016f);}
            finally{camera.SetPositionAndRotation(old,turn);guns27Aiming=false;}
        }
        void Seat133Probe(){
            var track=new Coop16Track();
            bool Shot(int before,int held){
                track.Clear();
                track.Add(1000,5,default,0,1,before);
                track.Add(1050,5.05,default,0,1,held);
                track.Fire128Pair(1100,2);
                return track.Shooter34(1100,2,5.1,Vector3.up);
            }
            Coop16Check(Shot(3,3)&&!track.Shooter34(1099,2,5.1,Vector3.up)&&
                !track.Shooter34(1100,2,5.1,Vector3.up*3.1f)&&!Shot(3,-1)&&!Shot(2,0),
                "paired pistol after bat at 50 ms, rejected after fall or disarm");

            var g=new Coop16Guest();
            void Park(Vector2 point,int layer,Overpasses.Deck deck,float height){
                var packet=new Coop29Player{generation124=0,parkX=point.x,parkY=point.y,seat133Park=Seat133Park(layer,deck)};
                var w=new Net16.Net16Writer(256);
                packet.Write(w);
                Coop29Player copy=default;
                bool read=copy.Read(new Net16.Net16Reader().Set(w.Data,0,w.Length));
                g.parkedMap=new Vector2(copy.parkX,copy.parkY);
                Seat133Parked(g,copy.seat133Park);
                ParkPose124(g,out var at,out var turn);
                Seat133Surface(g.parkedMap,height,out var road,out var site);
                Coop16Check(read&&road==deck&&g.parkDeck124==deck&&g.seat133Interior==layer&&
                    site.Surface==TunnelLevel(layer)&&Mathf.Abs(at.y+.012f-height)<.03f&&
                    (turn*Vector3.up).y>.8f,"parked body and collision floor "+layer,at.ToString());
            }
            var tunnels=data.tunnels;
            var cross=tunnels.east.Axis(tunnels.south.Center(tunnels.east.Center(tunnels.east.lip)));
            var bridge=data.spans.spans[0];
            Park(bridge.Center,0,bridge,data.spans.Position(bridge.Center,bridge).y);
            Park(cross,0,null,data.Height(cross));
            var oldPlayer=player;var oldSite=boltwoodPose;var oldFloor=floor;
            var oldRide=rideCar14;bool oldAboard=aboard14;
            int id=Coop16Me==0?1:0;
            var oldGuest=coop16Guests[id];
            try{
                floor=null;player=cross;
                foreach(var bore in new[]{tunnels.east,tunnels.south}){
                    Park(bore.Axis(bore.lip+5),InteriorLayer(bore.level),null,bore.floor);
                    Park(cross,InteriorLayer(bore.level),null,bore.floor);
                    boltwoodPose=bore.At(cross);
                    Coop16Check(Seat133Reach(cross,bore.floor)&&!Seat133Reach(cross,data.Height(cross))&&
                        !Seat133Reach(cross,bore.East?tunnels.south.floor:tunnels.east.floor),"only the same bore is reachable");
                    boltwoodPose=default;
                    Coop16Check(!Seat133Reach(cross,bore.floor),"no boarding from the hill");
                }
                if(coop16ServerOn)return;
                player=oldPlayer;
                aboard14=true;
                rideCar14=new Neighbor{type=Cars18.Hatchback,lane=player,forward=Vector2.up};
                var pose=CarPose14(rideCar14);
                bool Hired(int who)=>Door127Car(who,out var at,out _,out int shape,out var model,out bool sports)&&
                    at==pose.GetPosition()&&shape==rideCar14.type&&!model&&!sports;
                coop16Guests[id]=g;
                g.here=g.heard=true;g.flags=F16Riding|F16Coupe|F16Parked;g.ride=64;
                g.type=rideCar14.type;g.shape78=-1;g.at=pose.GetPosition();g.shell=car;
                bool near=Hired(id);
                g.shell=null;
                Coop16Check(near&&Hired(id)&&Hired(Coop16Me),"phone doors use hired body with or without the coupe");
            }finally{
                player=oldPlayer;floor=oldFloor;boltwoodPose=oldSite;
                rideCar14=oldRide;aboard14=oldAboard;coop16Guests[id]=oldGuest;
            }
        }
        // All peers, including a headless authority, use the same barriers. A
        // third player observes from the side and must never receive the harm.
        IEnumerator Coop29ShotsProbe(bool lead){
            Seat133Probe();
            // A later pose can overtake reliable fire, even when both land in one frame.
            var history=new Coop16Track();
            history.Add(1000,5,default,0,1,39);
            history.Add(1050,5.05,default,0,1,39);
            history.Add(1100,5.10,default,0,1,0);
            history.Add(1150,5.15,default,0,1,2);
            Coop16Check(history.Shooter34(1075,39,5.2,Vector3.up)&&
                !history.Shooter34(1100,39,5.2,Vector3.up)&&!history.Shooter34(1125,2,5.2,Vector3.up)&&
                !history.Shooter34(1150,39,5.2,Vector3.up)&&!history.Shooter34(1075,39,5.6,Vector3.up)&&
                !history.Shooter34(1075,39,5.2,Vector3.up*3.1f),"only shots before the fall, in time and in reach");
            bool body=!coop16ServerOn;
            bool victim=body&&!lead&&(coop16Duo>0||Coop16Me<2);
            int other=body?Coop16Other():-1;
            Vector2 origin=default;
            int stage=2;
            if(body){
                Coop16OnRoad(coop16Town,0);
                origin=player;
                guns27Along=Direction(heading);
                guns27Spot=player+guns27Along*(lead?0:victim?8:-15);
                yield return Coop16Wait(3);
                Guns27Stand();parked=player-guns27Along*25;
                Arms29Give(7,60);
                if(lead)Arms29Draw(7);else Arms29Draw(0);
                street13Health=100;
            }
            yield return Coop16Wait(4);
            yield return Coop16Stage(stage++);
            if(body)Coop16Check(Guns27Live&&Feet13&&(!lead||Guns27Out),"on foot with live weapons");
            int cash=StreetCash,own=arms29Own,knocked=street13KnockOuts;
            int signs=coop29TestSigns,flashes=coop29TestFlashes;
            // coop16Menu is worked out again every frame from the open page: open a real one.
            if(victim)page=3;
            yield return Coop16Wait(.6f);
            yield return Coop16Stage(stage++);
            if(lead)Coop29TestAim(other,false);
            yield return Coop16Wait(.7f);
            yield return Coop16Stage(stage++);
            if(body)Coop16Check(street13Health==100&&coop29TestSigns==signs,"menu protects victim, no sign");
            if(victim)page=0;
            yield return Coop16Wait(.8f);
            for(int i=1;i<=3;i++){
                yield return Coop16Stage(stage++);
                if(lead)Coop29TestAim(other,false);
                yield return Coop16Wait(.6f);
                yield return Coop16Stage(stage++);
                if(lead)Coop16Check(coop29TestSigns==signs+i,"confirmed body shot "+i,"signs "+(coop29TestSigns-signs));
                if(i==1)yield return Coop29ShotsPicture("pistol");
                if(victim){
                    Coop16Check(i<3?Mathf.Abs(street13Health-(100-i*40))<1:street13KnockOuts==knocked+1&&coop29KnockedBy==other,
                        "pistol health after "+i,street13Health.ToString("F1"));
                    Coop16Check(coop29TestFlashes>=flashes+i,"remote flash "+i);
                }else if(body)Coop16Check(street13Health==100,"no collateral damage");
            }
            if(victim){
                yield return Coop16Until(()=>street13Outcome==0,10);
                Coop16Check(coop16Waited&&street13Health==100&&arms29Own==own&&
                    StreetCash==cash-Mathf.Min(Street13KoMost,Mathf.RoundToInt(cash*Street13KoShare)),
                    "clinic, normal fee, kept weapons","cash "+StreetCash);
                Guns27Stand();
            }
            if(lead)Coop16Check(StreetCash==cash,"shooter receives no money");
            yield return Coop16Stage(stage++);
            yield return Coop16Wait(.6f);
            signs=coop29TestSigns;
            if(lead)Coop29TestAim(other,true);
            yield return Coop16Wait(.6f);
            if(body)Coop16Check(street13Health==100&&coop29TestSigns==signs,"protected after waking");
            yield return Coop16Wait(3);
            yield return Coop16Stage(stage++);
            if(lead)Coop29TestAim(other,true);
            yield return Coop16Wait(.7f);
            if(victim)Coop16Check(street13KnockOuts==knocked+2,"one head shot");
            if(lead)Arms29Draw(0);
            yield return Coop16Wait(6);
            // At four metres even the outer shotgun pellets land on the torso.
            // The receiver checks actual damage and one knockout per lethal shot.
            if(victim)guns27Spot-=guns27Along*4;
            foreach(int row in new[]{8,11,9,10}){
                // As before each blow: an arrested shooter fired the rifle from the station, 95 m off.
                Coop29ShotsCalm();
                if(lead){yield return Coop16Until(()=>street13Outcome==0&&!Move10Limp,18);Guns27Stand();}
                if(victim){
                    yield return Coop16Until(()=>street13Outcome==0&&!Coop29Safe(Coop16Me),18);
                    Coop16Check(coop16Waited,"ready for "+Arms29.Rows[row].name);
                    Guns27Stand();street13Health=100;
                    // Back from the clinic the game streams the street again and sends late. Report only after that.
                    yield return Coop16Wait(3);
                }
                if(lead){Arms29Give(row,Arms29.Rows[row].pickup);Arms29Draw(row);}
                yield return Coop16Stage(stage++);
                yield return Coop16Wait(.8f);
                signs=coop29TestSigns;knocked=street13KnockOuts;
                if(lead){
                    Coop16Check(arms29Held==row,"draw "+Arms29.Rows[row].name);
                    if(arms29Held==row){
                        Coop29TestAim(other,false);
                        if(row==11){
                            Coop16Check(coop29BatchShot.n==0,"automatic sent on the firing frame");
                            Arms29Choose(0);
                        }
                    }
                }
                yield return Coop16Wait(.8f);
                if(lead)Coop16Check(coop29TestSigns==signs+1,"one verdict for "+Arms29.Rows[row].name,
                    $"signs {coop29TestSigns-signs} victim safe {Coop29Safe(other)} at {coop16Guests[other].map} ({(coop16Guests[other].map-player).magnitude:F1} m)");
                if(row==10)yield return Coop29ShotsPicture("rifle");
                if(victim){
                    float harm=Arms29.Harm(row,4,false)*Arms29.Rows[row].pellets;
                    Coop16Check(harm>=100?street13KnockOuts==knocked+1:Mathf.Abs(100-street13Health-harm)<1,
                        "body damage from "+Arms29.Rows[row].name,"health "+street13Health);
                }
                yield return Coop16Stage(stage++);
            }
            if(victim){
                yield return Coop16Until(()=>street13Outcome==0&&!Coop29Safe(Coop16Me),18);
                guns27Spot-=guns27Along*2.8f;Guns27Stand();
                yield return Coop16Wait(3);      // as for the guns: the lead has to see the new place first
            }
            yield return Coop16Stage(stage++);
            yield return Coop16Wait(2);
            foreach(int row in new[]{0,3,4,2,1,5,6}){
                // Shooting in town brings the police, who arrest whoever stands and waits: the next blow would be
                // thrown from the station. Call them off, and stand where the blows are meant to be.
                Coop29ShotsCalm();
                if(body){yield return Coop16Until(()=>street13Outcome==0&&!Move10Limp,18);Guns27Stand();}
                if(lead){Arms29Give(row,0);Arms29Draw(row);}
                if(victim)street13Health=100;
                yield return Coop16Wait(.75f);
                yield return Coop16Stage(stage++);
                if(lead){bodyAngle=Heading(coop16Guests[other].map-player);street13Combo=1;Street13Land();}
                if(row==2||row==3)yield return Coop29ShotsPicture("melee"+row);
                yield return Coop16Wait(.65f);
                if(victim)Coop16Check(Mathf.Abs(100-street13Health-Arms29.Rows[row].harm)<1,
                    "melee row "+row,"health "+street13Health);
                yield return Coop16Stage(stage++);
                if(victim){
                    yield return Coop16Until(()=>!Move10Limp&&!Coop29Safe(Coop16Me),18);
                    Coop16Check(coop16Waited,"stood up and eligible again");
                }
                yield return Coop16Stage(stage++);
            }
            if(body)Arms29Draw(0);
            if(body&&coop16Duo==0){
                if(victim){yield return Coop16Until(()=>street13Outcome==0&&!Move10Limp,18);Guns27Stand();street13Health=100;}
                yield return Coop29ShotsTown(lead,origin,stage+20);
            }
        }
        void Coop29ShotsCalm(){
            if(!Coop29Host)return;
            StreetSetStars(0);
            for(int i=1;i<coop16Guests.Length;i++){coop16Guests[i].stars=0;coop16Heat[i]=0;Street13PoliceClear(i);}
            Street13PoliceClear();
        }
        // Use a street conversation. Assigned workers must stay on their feet.
        void ShotsPair35(int a,int b){
            int group=++groupSerial;
            var centre=(folks[a].map+folks[b].map)*.5f;
            void Join(Folk f){
                f.pace=0;f.act=Doing.Talk;f.group=group;f.face=centre;f.clock=30;
                f.heading=f.want=Heading(centre-f.map);
            }
            Join(folks[a]);Join(folks[b]);
        }
        IEnumerator Coop29ShotsPicture(string name){
            yield return new WaitForEndOfFrame();
            var folder=System.Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if(!string.IsNullOrEmpty(folder))ScreenCapture.CaptureScreenshot(folder+"/shots-"+name+".png");
            yield return null;
        }
        // What a player does to the town, with a friend watching: the host lays it out, the leader acts,
        // the host counts. Both know 'origin', the piece of road the probe began on.
        IEnumerator Coop29ShotsTown(bool lead,Vector2 origin,int stage){
            var along=guns27Along;var side=new Vector2(-along.y,along.x);
            var spot=origin+along*24;
            float crowd=folkScale;
            void Stand(Vector2 at){guns27Spot=at;Guns27Stand();street13Health=100;}
            Stand(lead?origin+along*6:spot+side*7);
            if(Coop29Host){Guns27Empty();Guns27NoCars();}
            Coop29ShotsCalm();
            yield return Coop16Wait(3);
            yield return Coop16Stage(stage++);

            // ---- into two people who are talking
            int a=-1,b=-1;
            if(Coop29Host){
                a=Guns27Person(spot-side*.55f,false);b=Guns27Person(spot+side*.55f,false);
                ShotsPair35(a,b);
            }
            if(lead){walking=false;Teleport(origin+along*8,Heading(along));}
            yield return Coop16Wait(2);
            yield return Coop16Stage(stage++);
            if(lead){
                speed=0;Engage();                     // a car that was only put there is parked
                crash8Along=along;Rag10Launch(8);     // the launch takes its direction from there
                yield return Coop16Until(()=>Vector2.Dot(player-spot,along)>-1,6);
                yield return Coop29ShotsPicture("drive");
                castHeld.Add(Key.Space);yield return Coop16Wait(2);castHeld.Remove(Key.Space);
            }else{
                yield return Coop16Wait(2);
                yield return Coop29ShotsPicture("drive");
            }
            yield return Coop16Stage(stage++);
            if(Coop29Host){
                Folk fa=folks[a],fb=folks[b];
                Coop16Check((fa.rag!=null||fa.coop29Down>0)&&(fb.rag!=null||fb.coop29Down>0),"the car knocks both talkers down");
                Coop16Check(!Guns27Dead(fa)&&!Guns27Dead(fb),"the talkers live");
                Guns27Empty();
            }

            // ---- one punch on one of them: down, unharmed, one bundle of money
            Coop29ShotsCalm();                  // or the officer who came for the driving takes the punch
            if(lead)Stand(spot-along*1.1f);
            yield return Coop16Wait(1);
            yield return Coop16Stage(stage++);
            int things=0;
            if(Coop29Host){
                a=Guns27Person(spot,false);b=Guns27Person(spot+side*1.4f,false);
                ShotsPair35(a,b);
                things=coop29Number;
            }
            yield return Coop16Wait(1.5f);
            yield return Coop16Stage(stage++);
            if(lead){Arms29Draw(0);heading=bodyAngle=Heading(spot-player);yield return Missions13Press(Key.Z);}
            yield return Coop16Wait(.5f);
            yield return Coop29ShotsPicture("punch");
            yield return Coop16Wait(1.5f);
            yield return Coop16Stage(stage++);
            if(Coop29Host){
                var fa=folks[a];
                Coop16Check(fa.rag!=null||fa.coop29Down>0,"the punched talker falls");
                Coop16Check(!Guns27Dead(fa)&&fa.guns27Hurt==0,"and is not harmed","hurt "+fa.guns27Hurt);
                Coop16Check(coop29Number-things==1,"one bundle of money","new things "+(coop29Number-things));
                Guns27Empty();
            }

            // ---- an officer on the ground, stomped
            if(lead)Stand(spot-along*3);
            yield return Coop16Wait(1);
            yield return Coop16Stage(stage++);
            Street13Officer cop=null;
            if(Coop29Host){
                if(lead)StreetSetStars(1);else{coop16Guests[1].stars=1;coop16Heat[1]=1;}
                cop=Guns27Cop(0,spot);
            }
            // Put there from somewhere else: the others must have seen him stand here before he falls.
            yield return Coop16Wait(1);
            if(Coop29Host)Street13Floor(cop,Vector3.up);
            yield return Coop16Wait(1.5f);
            yield return Coop16Stage(stage++);
            if(lead){
                Street13Officer lying=null;
                foreach(var o in street13Officers)if(o!=null&&o.on&&o.rag!=null)lying=o;
                Coop16Check(lying!=null,"sees the officer on the ground");
                if(lying!=null){
                    yield return Coop16Until(()=>Fight30Lies(lying.rag),4);
                    Fight30Beside(lying.rag,.8f);guns27Spot=player;
                    yield return Coop16Wait(.4f);
                    var r=lying.rag;
                    Coop16Check(Fight30Begin(),"can stomp the officer",r==null||!r.used||r.doll==null?"no doll":
                        $"lies {Fight30Lies(r)} rising {r.rising} hips {r.doll.now[0].y-Rag10Ground(r.doll.now[0]):F2} m up, officer {(lying.map-player).magnitude:F1} m, rag {(new Vector2(r.doll.now[0].x,-r.doll.now[0].z)-player).magnitude:F1} m");
                    yield return Coop16Wait(.45f);
                    yield return Coop29ShotsPicture("stomp");
                }
            }else{
                yield return Coop16Wait(.85f);
                yield return Coop29ShotsPicture("stomp");
            }
            yield return Coop16Wait(1.5f);
            yield return Coop16Stage(stage++);
            if(Coop29Host){
                Coop16Check(cop.guns27Hurt>=Fight30StompHarm-.1f,"the stomp counts at the host","hurt "+cop.guns27Hurt);
                Guns27Empty();Guns27NoCars();
                if(lead)StreetSetStars(0);else{coop16Guests[1].stars=0;coop16Heat[1]=0;}
            }

            // ---- both reach for the same pistol
            Stand(spot+side*(lead?2.5f:-2.5f));
            yield return Coop16Wait(2);
            yield return Coop16Stage(stage++);
            if(Coop29Host)Coop29Drop(5,spot,town.WalkLift(spot)+.025f,0,Coop29Item.Gun(12,7));
            int gun=-1;
            yield return Coop16Until(()=>{
                for(int i=0;i<coop29Count;i++)if(coop29Things[i].kind==5)gun=i;
                return gun>=0;
            },10);
            Coop16Check(gun>=0,"sees the dropped pistol");
            var drop=gun>=0?coop29Things[gun]:default;
            arms29Rounds[7]=0;
            yield return Coop29ShotsPicture("pistol-lying");
            yield return Coop16Stage(stage++);
            int replies=0;bool won=false;
            if(gun>=0){
                Coop29Ask(Coop29Pickup,5,drop.number,Coop29At(drop),0,(ok,value)=>{replies++;won=ok;Coop29GunPicked(ok,value);});
                yield return Coop16Until(()=>replies==1,15);
            }
            yield return Coop16Wait(1);
            yield return Coop16Stage(stage++);
            Coop16Check(replies==1&&(arms29Rounds[7]>0)==won,"one answer, rounds only for the winner",$"won {won} rounds {arms29Rounds[7]}");
            if(Coop29Host){
                int winners=0;
                foreach(var answer in coop29Answers)if(answer.answer&&answer.sub==Coop29Pickup&&answer.yes)winners++;
                Coop16Check(winners==1,"one winner for the pistol",winners.ToString());
                folkScale=crowd;
            }
            yield return Coop16Stage(stage++);
        }
#endif
    }
}
