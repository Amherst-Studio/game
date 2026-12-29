using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // A stop belongs to the wanted occupant, even when someone else drives.
        struct Stop94 {
            internal float still,time,retry,wait,held;
            internal int side,driver;
            internal bool spent,high,gripped;
            internal Street13Officer officer;
        }
        readonly Stop94[] stops94=new Stop94[Net16Session.MaxPeers];
        sealed partial class Street13Officer {
            internal float back94;
            internal int driver94,target94;
            internal Vector2 away94;
        }
        const float Open94=1.65f,Grab94=Open94+Open18Long+.30f;
        static readonly string Warn94=Pad16Hints.Either("Police approaching   Drive away or {EnterExit} get out",
            "Police approaching   Drive away or {Board} get out");
        const string Free94="{Use}   Break free";
        static readonly string Aim94=Pad16Hints.Either("Police have you covered   Drive away or {EnterExit} get out",
            "Police have you covered   Drive away or {Board} get out");
        float escape94,exit94;
        internal bool Scene94 {
            get {
                if(exit94>0||street13Outcome==2&&!street13Moved)return true;
                ref var s=ref stops94[Coop16Me];
                return s.time>=0&&FootUp76(s.officer)&&escape94<=0&&!PoliceFoot86&&street13Stars is >=1 and <=3;
            }
        }
        static bool CanBreak94(in Stop94 s)=>!s.high&&!s.spent&&!s.gripped&&s.time>=0&&s.time<Open94;
        string Notice94(){
            if(street13Outcome!=0)return null;
            ref var s=ref stops94[Coop16Me];
            return exit94>0?"Police have you":s.high?Aim94:CanBreak94(s)?Free94:Warn94;
        }
        int forceSide94;
        bool Signal94=>PoliceFoot86?exit94>0:Safe94||escape94>0;
        void Local94(float dt){
            escape94=Mathf.Max(0,escape94-dt);
            exit94=Mathf.Max(0,exit94-dt);
            ref var s=ref stops94[Coop16Me];
            if(Scene94&&TriumphRiding)onFootView=false;
            if(!FootUp76(s.officer)||street13Stars is <1 or >3||PoliceFoot86||Safe94||Speed94()>=1||escape94>0)return;
            if(CanBreak94(s)&&I1Tap(Cmd.Interact)){
                escape94=.8f;
                Tell("You broke free   Get moving!",2);
                return;
            }
            if(!s.gripped||I1Tap(Cmd.EnterExit))return;
            var body=Body94();
            var baseAt=Coop16Riding?coop16Guests[coop16Seat].at:data.spans.Position(player,floor,0);
            var turn=Quaternion.Euler(0,(Coop16Riding?coop16Guests[coop16Seat].yaw:heading)*Mathf.Rad2Deg,0);
            var half=TriumphRiding?new Vector3(.36f,.65f,1.15f):
                new Vector3(body?.width??1,(body?.height??1.6f)*.5f,body?.length??2.4f);
            if(TriumphRiding||Coop16Riding){
                if(s.high)Coop16GetOut(true);
                else if(!SeatExit94(s.side))return;
            }else{
                hood=false;
                forceSide94=s.side;
                if(!s.high)Board18Ask();
                ToggleCar();
                forceSide94=0;
                if(!walking){
                    // A high cab may have no legal standing point outside.
                    if(s.high&&!coop16Client)Street13Begin(2);
                    return;
                }
            }
            exit94=2.5f;
            vehicle97=baseAt;rotation97=turn;half97=half;
            toastUntil=0;
        }

        bool SeatExit94(int side){
            bool bike=TriumphRiding;
            var peer=bike?null:coop16Guests[coop16Seat];
            board18At=bike?data.spans.Position(player,floor,0):peer.at;
            board18Car=Quaternion.Euler(0,(bike?heading:peer.yaw)*Mathf.Rad2Deg,0);
            board18Rig=activePerson;board18Size=activePerson.body.localScale;
            board18Eye=lens.transform.position;board18Look=lens.transform.rotation;board18Fov=lens.fieldOfView;
            if(!bike){
                // The local passenger normally has only a chase camera.
                walker.SetPositionAndRotation(board18At,board18Car);
                activePerson.seat.Apply(0);
                int shape=(peer.flags&F16Other)!=0?peer.type:peer.shape78;
                int place=Coop29SeatNumber(coop16Seat);
                var seat=shape>=Cars18.Juniper124?Cars18.Passenger124(shape,place):Coop29Passenger(place,false);
                activePerson.body.position+=walker.TransformPoint(seat)-activePerson.pelvis.position;
            }
            motion52.Capture(activePerson,true);
            forceSide94=side;
            if(bike){
                if(!TriumphDismount()){forceSide94=0;return false;}
            }else Coop16GetOut(true);
            forceSide94=0;
            onFootView=false;
            motion52.Begin(false,null,false,null,board18At,board18Car,data.World(player,0));
            motion52.Forced94(bike);
            board18In=false;board18Walk=0;board18Time=Open18Long;
            board18Door=doors18Side=-1;
            return true;
        }

        // Bit 6 describes impact only on a fallen officer. A standing officer can
        // share the same fixed-point word between facing, target, door and clock.
        void Pack94(Street13Officer o,ref Coop29Unit q){
            int seat=street13Cops[o.cop].who;
            if((uint)seat>=stops94.Length||(q.cop&48)!=0)return;
            q.cop&=~64;
            ref var s=ref stops94[seat];
            if(s.officer!=o)return;
            int phase=s.gripped?98:s.time<0?0:1+Mathf.Clamp(Mathf.RoundToInt(s.time*36),0,96);
            // Five seats, six modes, 100 clock values and 20 headings fit in 60,000 codes.
            int mode=(s.high?2:s.side<0?0:1)+(s.spent?3:0);
            int turn=Mathf.RoundToInt(q.yaw*(10/Mathf.PI))%20;
            if(turn<0)turn+=20;
            q.yaw=(((seat*6+mode)*100+phase)*20+turn-30000)*.0001f;
            q.cop|=64;
        }
        void Read94(Street13Officer o,ref Coop29Unit q){
            if((q.cop&112)!=64){
                // The host has dropped the stop. Without this a guest who drove off stays in it.
                for(int i=0;i<stops94.Length;i++)if(stops94[i].officer==o)stops94[i]=default;
                return;
            }
            int word=Mathf.RoundToInt(q.yaw*10000)+30000;
            if((uint)word>=60000)return;
            q.cop&=~64;q.yaw=Coop16Wrap((word%20)*(Mathf.PI/10));
            int phase=word/20%100,mode=word/2000%6;
            int seat=word/12000;
            int ride=seat==Coop16Me?coop16Seat:coop16Guests[seat].seat;
            if(ride>=0)o.driver94=ride;
            else if(phase!=98||o.target94!=seat)o.driver94=seat;
            o.target94=seat;
            stops94[seat]=new Stop94{officer=o,driver=o.driver94,side=mode%3==1?1:-1,high=mode%3==2,
                spent=mode>=3,time=phase==0?-1:(phase-1)/36f,gripped=phase==98};
        }
        float Preview94(int driver,out int side){
            side=0;
            if(driver==Coop16Me&&TriumphRiding)return 0;
            for(int seat=0;seat<stops94.Length;seat++){
                ref var s=ref stops94[seat];
                if(s.officer==null||s.driver!=driver||s.high||s.time<Open94)continue;
                if(seat==Coop16Me&&(escape94>0||exit94<=0&&(PoliceFoot86||Speed94()>=1)))continue;
                side=s.side;
                if(s.gripped){
                    // A passenger uses the driver's shell, even after the seat is vacated.
                    if(driver==seat)return (seat==Coop16Me?exit94>0:coop16Guests[seat].elapsed52>=0)?0:1;
                    var t=seat==Coop16Me?board18Time:coop16Guests[seat].elapsed52;
                    if(t>=0)return motion52.Swing(t);
                }
                return Boarding52.Sweep53((s.time-Open94-Boarding52.Take55)/(Open18Long-Boarding52.Take55));
            }
            return 0;
        }
        static void Door94(Neighborhood.Open18 open,Cars18Body body,int side,float swing){
            if(body==null)return;
            for(int i=0;i<body.pieces.Length&&i<open.door.Length;i++)
                if(body.pieces[i].part==(side<0?"door_fl":"door_fr"))open.door[i]=swing;
        }
        void PreviewPeer94(Coop16Guest g){
            float swing=Preview94(g.coop29Id,out int side);
            if(swing<=0||(g.flags&(F16Triumph|F16Riding|F16Walking))!=0)return;
            int shape=(g.flags&F16Other)!=0?g.type:g.shape78;
            if(shape>=0){
                var open=g.open52;
                if(!open.on){open.on=true;Neighborhood.peers52.Add(open);}
                open.at=g.at;System.Array.Clear(open.door,0,open.door.Length);
                Door94(open,Cars18.Body(shape),side,swing);
            }else if(g.shell)g.swing52.Pose(g.shell.GetChild(0),g.shellCoupe?doors18Coupe:doors18GT,g.shellCoupe?62:56,side<0?0:1,swing);
        }
        Vector3 SoleGoal97(BodySide leg,Vector3 at,float scale,Quaternion turn){
            leg.ankle.rotation=turn*leg.restFoot;
            var toe=leg.toe.position-leg.ankle.position;
            at.y=Mathf.Max(FootSurface(at)+leg.heelHeight*scale,
                FootSurface(at+toe)+leg.toeHeight*scale-toe.y)+.004f;
            return at;
        }
        void Plant97(CastRig rig,bool left,bool right,bool stance){
            if(!left&&!right)return;
            var root=rig.body;
            var spread=root.right*.145f+root.forward*.075f;
            var a=rig.left;var b=rig.right;
            var l=left?SoleGoal97(a,stance?root.position-spread:a.ankle.position,root.lossyScale.y,root.rotation):default;
            var r=right?SoleGoal97(b,stance?root.position+spread:b.ankle.position,root.lossyScale.y,root.rotation):default;
            // Lower the hips before asking a straight knee to reach farther.
            rig.pelvis.position-=Vector3.up*Mathf.Max(left?Folk9Drop(a,l):0,right?Folk9Drop(b,r):0);
            if(left)Boarding52.Plant53(a,l,a.ankle.rotation);
            if(right)Boarding52.Plant53(b,r,b.ankle.rotation);
        }
        static Vector3 Grip97(BodySide arm)=>Vector3.Lerp(arm.upper.position,arm.lower.position,.84f);
        static void Tuck97(CastRig rig,BodySide arm,float weight){
            var shoulder=arm.upper.position;
            var wrist=shoulder-rig.body.up*.42f+rig.body.forward*.09f;
            TriumphLimb(arm.upper,arm.lower,arm.wrist,Vector3.Lerp(arm.wrist.position,wrist,weight),
                -rig.body.forward+rig.body.right*(arm.sign*.28f));
        }
        void Pose94(){
            for(int i=0;i<stops94.Length;i++){
                ref var s=ref stops94[i];
                if(s.time<0||!FootUp76(s.officer))continue;
                var rig=s.officer.rig;
                if(!s.gripped||!rig.steps48.moving48)Plant97(rig,true,true,true);
                if(s.high)continue;
                bool local=i==Coop16Me;
                var peer=local?null:coop16Guests[i];
                if(!local&&(peer==null||!peer.here))continue;
                if(local&&(escape94>0||!s.gripped&&(Safe94||Speed94()>=1||PoliceFoot86)))continue;
                var target=local?activePerson:peer.rig;
                if(target==null||!target.body.gameObject.activeInHierarchy)continue;
                var arm=s.side<0?target.left:target.right;
                var hand=s.side<0?rig.right:rig.left;
                float t=s.gripped?Mathf.Max(0,(local?board18Time:peer.elapsed52)-Open18Long):s.time-Grab94;
                if(s.gripped&&(local?exit94>0&&!Playing55:peer.elapsed52<0&&(peer.flags&(F16Walking|F16Riding))==F16Walking))continue;
                float tuck=Mathf.SmoothStep(0,1,(t+.32f)/.32f)*(1-Mathf.SmoothStep(0,1,(t-Climb18Long)/Shut18Long));
                if(tuck<=0)continue;
                float weight=tuck*(1-Mathf.SmoothStep(0,1,(t-Climb18Long)/.17f));
                Boarding52.Lean94(rig,hand,Grip97(arm),weight,false);
                Boarding52.Lean94(target,arm,hand.upper.position,weight,false);
                Tuck97(target,s.side<0?target.right:target.left,tuck);
                Tuck97(rig,s.side<0?rig.left:rig.right,tuck);
                Tuck97(target,arm,tuck);
                Tuck97(rig,hand,tuck);
                if(weight<=0)continue;
                // Offer the upper arm, keeping the forearm folded away from the swinging edge.
                var toward=hand.upper.position-arm.upper.position;
                var elbow=Vector3.Slerp(Vector3.down,toward.normalized,Mathf.InverseLerp(.38f,.86f,toward.magnitude));
                arm.upper.rotation=Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(arm.lower.position-arm.upper.position,elbow),weight)*arm.upper.rotation;
                arm.lower.rotation=Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(arm.wrist.position-arm.lower.position,Vector3.down+target.body.forward*.18f),weight)*arm.lower.rotation;
                var grip=Grip97(arm);
                Boarding52.Lean94(rig,hand,grip,weight,false);
                var palm=Arms29Palm(hand);
                // Across the bench, slide the seated hips only until the elbow is in reach.
                var reach=Vector3.Distance(hand.upper.position,hand.lower.position)+Vector3.Distance(hand.lower.position,palm);
                var line=hand.upper.position-grip;
                if(line.magnitude>reach&&t<.44f){
                    float slide=weight*(1-Mathf.SmoothStep(0,1,(t-.22f)/.22f));
                    var shift=line.normalized*(Mathf.Min(.36f,line.magnitude-reach+.005f)*slide);
                    target.body.position+=shift;grip+=shift;
                }
                var point=Vector3.Lerp(palm,grip,weight);
                var pole=Vector3.down+rig.body.right*(hand.sign*.4f);
                TriumphReach94(hand.upper,hand.lower,palm,point,pole);
                Arms29Curl(hand,1,32*weight);
            }
        }
        bool Safe94=>active72||Switch30Scene||Switch30Protected||inspecting||aboard14||Bike29Riding||
            lake27Riding||coop29OnBoat||Events16Host.Live?.Hitched94==true||board18Asked||Playing55||bailRoll70||Move10Limp||
            street13Outcome!=0||missions13FadeLeft>0||Heist29Fades()||page!=0||
            (shotCamera&&!testing&&!Coop16Riding&&!TriumphRiding)||openingOn||missions13Wrapping||
            (!TriumphRiding&&Wreck31At(Coop16Riding?Wreck31Peer(coop16Seat):Wreck31Active)?.Burning==true);

        float Speed94(){
            int driver=Passenger86?coop29Away?Coop29Guest.seat:coop16Seat:-1;
            if(driver<0)return Mathf.Abs(Pace13);
            if(driver==Coop16Me)return Mathf.Abs(coop29Away?coop29HomeSpeed94:speed);
            return driver<coop16Guests.Length&&coop16Guests[driver].here?Mathf.Abs(coop16Guests[driver].speed):99;
        }
        float coop29HomeSpeed94;
        Cars18Body homeBody94;
        bool DoorClear94(int side,float z){
            var point=player+Direction(heading+Mathf.PI*.5f)*(side*(TriumphRiding?.95f:1.94f));
            if(TriumphRiding&&!coop29Away&&!TriumphStandable(point,.3f))return false;
            var center=data.spans.Position(point,floor,1);
            return !Physics.CheckSphere(center,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                &&!BoltwoodDoorBlocked(point)&&!BridgeBarrier(point,.3f)&&(floor==null||floor.Contains(point))
                &&!town.Blocked(point+Direction(heading)*z,.31f);
        }
        void Back94(ref Stop94 s){
            var o=s.officer;
            if(FootUp76(o)&&street13Cops[o.cop].who==Coop29Quarry){
                o.back94=.38f;o.away94=(o.map-player).normalized;o.arrest=0;
            }
            s.officer=null;s.time=s.wait=s.held=0;s.gripped=false;
        }
        void Tick94(float dt){
            int seat=Coop29Quarry;
            if(street13Stars==0){stops94[seat]=default;return;}
            ref var s=ref stops94[seat];
            var g=Coop29Guest;
            bool bit=g!=null&&(g.pose.carsClear&128)!=0;
            if(s.officer!=null&&(!FootUp76(s.officer)||street13Cops[s.officer.cop].who!=seat))
                s=new Stop94{spent=s.spent};
            if(s.gripped&&PoliceFoot86){
                // A guest confirms the forced exit. Voluntary exits leave the chase on foot.
                if((g==null?exit94>0:bit)&&street13Stars is >=1 and <=3&&street13Outcome==0){
                    s.wait+=dt;
                    if(s.high||s.wait>=Climb18Long+Shut18Long){
                        s=default;Street13Begin(2);
                    }
                    return;
                }
                s=default;return;
            }
            bool moving=Speed94()>=1;
            if(PoliceFoot86||moving||street13Stars is <1 or >3||street13Outcome!=0||
               (coop16On&&Coop29Safe(seat))||(!coop29Away&&Safe94)||Inside73()){
                if(s.officer!=null)Back94(ref s);
                s=new Stop94{spent=s.spent&&!moving&&!PoliceFoot86};return;
            }
            if(g!=null?bit:escape94>0){
                s.still=0;
                if(s.officer!=null){
                    Back94(ref s);s.spent=true;s.retry=4;
                }
                return;
            }
            if(s.gripped){
                // Drop an unanswered request if the connection stalls.
                s.held+=dt;
                if(g!=null&&Coop16Now-g.last>1){Back94(ref s);s.still=0;}
                else if(s.held>Climb18Long+Shut18Long+1.5f){
                    // The occupant found no place to stand. A cab is arrested where it is.
                    if(s.high){s=default;Street13Begin(2);}
                    else{Back94(ref s);s.still=0;s.retry=4;}
                }
                return;
            }
            if(s.retry>0){s.retry-=dt;return;}
            int best=-1;
            float range=144;
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(!c.on||c.who!=seat||Collide16Wrecked(i)||Wreck31Dead(Wreck31Police(i)))continue;
                float d=(c.map-player).sqrMagnitude;
                if(d>range||s.officer==null&&c.sent&&!Coop29Deployed(i))continue;
                best=i;range=d;
            }
            if(best<0||!street13Seen){
                if(s.officer!=null)Back94(ref s);
                s.still=0;return;
            }
            s.still+=dt;
            if(s.still<2.5f||s.officer!=null)return;
            var unit=street13Cops[best];
            if(Mathf.Abs(unit.speed)>2)return;
            var body=Body94();
            s.driver=Passenger86?(g!=null?g.seat:coop16Seat):seat;
            s.high=(g!=null?Bus30Driver(g):bus30Taken||MissionBus56)||!TriumphRiding&&body!=null&&body.Seat.y>1.12f;
            int side=Passenger86?1:-1;
            float z=body?.Stand.z??0;
            if(!s.high&&!DoorClear94(side,z)){
                side=-side;
                if(!DoorClear94(side,z))return;
            }
            // Two wanted occupants must not claim the same door.
            for(int i=0;i<stops94.Length;i++){
                ref var other=ref stops94[i];
                if(other.officer!=null&&other.driver==s.driver&&other.side==side)return;
            }
            if(!unit.sent)Street13Deploy(unit,best);
            foreach(var o in street13Officers)if(FootUp76(o)&&o.cop==best){
                s.officer=o;s.side=side;s.time=-1;o.arrest=0;return;
            }
        }
        Cars18Body Body94(){
            if(TriumphRiding)return null;
            if(Passenger86){
                int id=coop29Away?Coop29Guest.seat:coop16Seat;
                if(id==Coop16Me)return homeBody94;
                if((uint)id>=coop16Guests.Length)return null;
                var d=coop16Guests[id];
                int car94=(d.flags&F16Other)!=0?d.type:d.shape78;
                return car94>=0?Cars18.Body(car94):null;
            }
            int shape=street13Other?street13Type:coop29Away?Coop29Guest.shape78:missions13LoanActor>=0?missions13LoanShape:FleetOwn78?OwnShape78:-1;
            return shape>=0?Cars18.Body(shape):null;
        }
        bool Walk94(Street13Officer o,float dt){
            if(o.back94>0){
                o.back94-=dt;
                var step=o.away94*(dt*1.9f);
                if(OpenStep65(o.map+step))o.map+=step;
                Street13Stand(o,step.magnitude,dt,true);return true;
            }
            ref var s=ref stops94[Coop29Quarry];
            if(s.officer!=o)return false;
            if(s.gripped){
                // Back toward the cuffing mark while the outside shoe plants.
                float step=0;
                if(s.wait>.10f){
                    var goal94=player-Direction(heading)*.82f;
                    var next=Vector2.MoveTowards(o.map,goal94,dt*1.75f);
                    if(OpenStep65(next)){step=(next-o.map).magnitude;o.map=next;}
                    if(s.wait>.55f)o.heading=FolkTurn(o.heading,heading,dt*6);
                }
                Street13Stand(o,step,dt,step==0);return true;
            }
            var f=Direction(heading);var r=Direction(heading+Mathf.PI*.5f);
            var body=Body94();
            float width=TriumphRiding?.36f:body?.width??.98f;
            float z=TriumphRiding?.16f:body?.Stand.z??.12f;
            var goal=player+r*(s.side*(width+(TriumphRiding?.34f:.40f)))+f*(z-.46f);
            float x=Vector2.Dot(o.map-player,r)*s.side;
            float along=Vector2.Dot(o.map-player,f);
            float end=TriumphRiding?1.48f:(body?.length??2.18f)+.46f;
            // Round the nearer bumper before crossing to the far door.
            if(x<width+.22f){
                float across=x<0&&Mathf.Abs(along)<end-.08f?-1:1;
                goal=player+f*(along<0?-end:end)+r*(s.side*across*(width+.39f));
            }
            var delta=goal-o.map;
            float moved=0;
            if(!s.high&&delta.sqrMagnitude>.0036f){
                var next=Approach65(o,delta.normalized,Mathf.Min(delta.magnitude,dt*2.65f),dt);
                moved=(next-o.map).magnitude;o.map=next;
                if(s.time>=0&&delta.sqrMagnitude>.16f)s.time=-1;
            }
            o.heading=FolkTurn(o.heading,Heading(moved>0?delta:player+f*z-o.map),dt*10);
            o.guns27Drawn=s.high;
            Street13Stand(o,moved,dt,moved==0);
            if(moved>0||!s.high&&delta.sqrMagnitude>.0036f)return true;
            if(s.time<0){
                FootCall76(o,"police.foot.stop.angry",3);
                s.time=0;
            }
            s.time+=dt;
            if(s.time<Grab94||s.high&&s.still<12)return true;
            if(!s.high&&!DoorClear94(s.side,z)){Back94(ref s);s.still=0;return true;}
            s.gripped=true;
            return true;
        }
    }
}
