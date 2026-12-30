using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Zero belongs to saves made before the school handoff had a call schedule.
        enum Start46 { Legacy, Hattie, Scene, Dob, Free }
        Start46 stage46,remote46;
        int hattie46,dob46,board46,leader46;
        float elapsed46;
        bool tourOff46,notice46;
        bool Dob46=>!HasQuest74&&!dismissDob47&&Stage46==Start46.Dob&&dob46>=0&&target<0&&missions13Tracked<0&&tourOff46&&
            missions13!=null&&missions13.Times[dob46]==0&&Missions13Waiting(dob46);
        int Guide46=>Dob46?dob46:missions13Tracked;
        bool CandidoTask46=>CandidoOn&&candidoBeat!=CandidoBeat.Waiting;
        Start46 Stage46=>coop16Client?(coop16MissionHeard?remote46:Start46.Hattie):stage46;
        internal bool WaitScene46=>Stage46==Start46.Scene&&!SceneDue46;
        internal bool SceneDue46=>Stage46==Start46.Scene&&(!Coop16Runs||leader46==Coop16Me);
        bool SceneLive46=>Events16Host.Live!=null&&Events16Host.Live.Events16Active;
        // An event somebody drives past must not take his goal off the display. One with a line of its own does.
        bool SceneBox46=>Events16Host.Live!=null&&Events16Host.Live.Box46;
        bool Clear46=>coop16ServerOn?!Missions13OnJob&&!missions13.Speaking46:!active72&&!openingOn&&!Intro30Covers&&!Missions13OnJob&&!RaceBusy23&&!Side15Host.Events16SideBusy&&
            StreetStars==0&&rooms19Room==null&&!InTalk36&&!window16&&!Events16First&&!Switch30Scene&&
            missions13Offer<0&&missions13Later<0&&missions13SaidLeft<=0&&!missions13DoneUp&&
            !(missions13?.Speaking46??false)&&!ride14.OnCall&&sayTime14>=sayLong14&&
            !CandidoTalking&&!CandidoTask46;
        internal bool Calm31=>Stage46!=Start46.Hattie&&Clear46&&
            (Talk16Host.Instance==null||!Talk16Host.Instance.Active);
        // The way there stays through stars and talks. Its box makes room for whatever else has one.
        internal bool Aim46=>!QuestOn84&&missions13!=null&&missions13.State==Activities.State.Idle&&Guide46>=0&&Missions13Waiting(Guide46);
        bool TrackTask46=>Aim46&&SideTask46&&!SceneBox46;
        bool Tour46=>!tourOff46&&Calm31&&!SceneBox46&&!TrackTask46;
        internal bool RacePrompt46=>Calm31&&!SceneBox46&&!TrackTask46&&!Tour46;
        internal bool SideTask46=>!QuestOn84&&!Missions13OnJob&&missions13Offer<0&&!missions13DoneUp&&!InTalk36&&!RaceBusy23&&!CandidoTask46;
        bool SchoolTask46=>SideTask46&&!Side15Host.Events16SideBusy&&!SceneBox46&&StreetStars==0&&!ride14.OnCall;

        void LoadFirst46(Progress save){
            chapter=save?.chapter??0;
            bool fresh=save==null&&(!testing||coop16ServerOn||Valley.Has("-first31Probe")||Valley.Has("-afterSchool"));
            stage46=fresh?Start46.Hattie:(Start46)(save?.first46??0);
            elapsed46=save?.elapsed46??0;
            tourOff46=fresh||save!=null&&save.tourOff46;
        }

        void ResumeStop46(Progress save){
            if(save.goal>=0&&save.goal<data.stops.Length)Navigate(save.goal);
        }

        // Nobody has to say yes: a refused call, a mission left or an event without a place moves the opening on.
        float idle46,nextTip46;
        bool Idle46(bool idle,float dt,float limit){
            // A pause, not a new start: beside a talkative neighbor the wait would never end.
            if(idle)idle46+=dt;
            if(idle46<limit)return false;
            idle46=0;return true;
        }

        // The wreck update already visits every fire. Use the same blast radius for every seat.
        bool fireNear46;
        // Coop29 records the four guest positions in its normal seat pass.
        Vector4 fireX46,fireY46;
        bool FireNear46(Vector2 at){
            if(!coop16ServerOn&&rooms19Room==null&&Wreck31Damage.Pressure((player-at).magnitude)>0)return true;
            if(!coop16On||coop16Client)return false;
            return GuestFire46(at,fireX46,fireY46);
        }
        static bool GuestFire46(Vector2 at,Vector4 guestsX,Vector4 guestsY){
            var x=guestsX-Vector4.one*at.x;
            var y=guestsY-Vector4.one*at.y;
            var d=Vector4.Scale(x,x)+Vector4.Scale(y,y);
            return Wreck31Damage.Pressure(Mathf.Sqrt(Mathf.Min(Mathf.Min(d.x,d.y),Mathf.Min(d.z,d.w))))>0;
        }

        // Use the same sight test and range as a crash staged in view.
        bool Calls125Witness(Vector2 at)=>(player-at).sqrMagnitude<=70*70&&!Life21Hidden(at);
        Vector2 calls125Impact;
        float calls125ShockUntil;
        Coop16Car[] calls127Wrecks=new Coop16Car[Coop16CarsMost],calls127Next=new Coop16Car[Coop16CarsMost];
        int calls127Count;

        // A tipped car keeps its crash flag. Follow the ID across snapshot reordering.
        void Calls127Impacts(){
            int count=0;
            for(int i=0;i<coop16CarCount;i++){
                ref var c=ref coop16Cars[i];
                if((c.flags&2)==0)continue;
                int j=0;
                while(j<calls127Count&&calls127Wrecks[j].uid!=c.uid)j++;
                if(j<calls127Count){
                    ref var last=ref calls127Wrecks[j];
                    // Keep the last moving pose so slow rolls add up past network rounding.
                    if((last.at-c.at).sqrMagnitude<.05f*.05f&&Mathf.Abs(Quaternion.Dot(last.turn,c.turn))>.9999f){
                        calls127Next[count++]=last;
                        continue;
                    }
                }
                calls127Next[count++]=c;
                var at=new Vector2(c.at.x,-c.at.z);
                if(!Calls125Witness(at))continue;
                calls125Impact=at;calls125ShockUntil=Valley.Time+4;
            }
            var previous=calls127Wrecks;calls127Wrecks=calls127Next;calls127Next=previous;
            calls127Count=count;
        }

        bool Calls125Crash(){
            if(!walking&&crash8Hot>0&&crash8LastDv>4)return true;
            if(rooms19Room!=null)return false;
            if(!Life21Mirroring)return life21Stage is >=Life21Stage.Hit and <Life21Stage.Leave&&Calls125Witness(life21At);
            Calls127Impacts();
            // Cars can settle before either driver opens a door.
            if(Valley.Time<calls125ShockUntil&&Calls125Witness(calls125Impact))return true;
            for(int i=0;i<coop16CarCount;i++){
                ref var c=ref coop16Cars[i];
                if((c.flags&2)!=0)continue;
                // One empty driver's seat alone could be an abandoned car.
                if(c.speed!=0||(c.duty&224)==0||!Calls125Witness(new Vector2(c.at.x,c.at.z)))continue;
                if((c.duty&192)!=0)return true;
                for(int j=0;j<coop16CarCount;j++){
                    ref var other=ref coop16Cars[j];
                    if(j!=i&&(other.flags&2)==0&&(other.duty&32)!=0&&other.speed==0&&
                        (other.at-c.at).sqrMagnitude<100)return true;
                }
            }
            return false;
        }
        // Match the starter in TownSound. The server sees driver changes in seat snapshots.
        const float Call132Starter=.72f;
        float call132LocalUntil,call132GuestUntil;
        bool call132Driving;
        int call132Drivers;

        void Call132Seat(){
            bool driver=!walking&&!aboard14&&!Coop16Riding&&!Bike29Riding&&!TriumphRiding&&!Lake27Mounted;
            if(driver&&!call132Driving)call132LocalUntil=Valley.Time+Call132Starter;
            call132Driving=driver;
        }

        void Call132Seats(){
            int drivers=0;
            if(coop16On&&!coop16Client)for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(g.here&&g.heard&&(g.flags&(F16Walking|F16Riding|F16Triumph))==0&&
                    g.pose.pose!=Lake27BoatPose&&g.bus30Ride<0&&!Bus30Driver(g))drivers|=1<<id;
            }
            if((drivers&~call132Drivers)!=0)call132GuestUntil=Valley.Time+Call132Starter;
            call132Drivers=drivers;
        }

        bool Call132Hands()=>Guns27Out&&(Guns27Input(Cmd.Aim,Cmd.PadAim,false)||
            Guns27Input(Cmd.Fire,Cmd.PadFire,true)||Guns27Input(Cmd.Fire,Cmd.PadFire,false)||
            fire134Pending||guns27Clicking||arms29Burst>0||Guns27Input(Cmd.Reload,Cmd.PadReload,true));

        bool Calls125Local()=>Talk132Busy||call132Driving&&Valley.Time<call132LocalUntil||Call132Hands()||
            fireNear46||StreetStars>0||street13Outcome!=0||Move10Busy||Move10Limp||
            Shelter28Hands||shelter28Near&&shelter28Chopped<.5f||guns27Aiming||guns27Reload>0||street13Swing>=0||fight30Stomp>=0||
            (!walking||aboard14||Coop16Riding)&&Wreck31At(aboard14?Wreck31Phone(Coop16Me):Coop16Riding?Wreck31Peer(coop16Seat):Wreck31Active)?.Burning==true||
            Calls125Crash();

        // Only active shelter poses travel. A gun at rest or on the run is not aimed.
        static bool Calls125Pose(int pose,int phase)=>pose is >=1 and <=4 or 7 or >=23 and <=26 or Fight30StompPose||
            (pose==5||pose==6)&&phase>=192;

        // Only the scheduler considers other seats. Each screen can put its own call on hold.
        bool BusyCall46(){
            if(talk132Board!=null)foreach(var line in talk132Board.lines)if(line.group!=0||line.Busy)return true;
            if(call132Drivers!=0&&Valley.Time<call132GuestUntil)return true;
            if(coop16ServerOn?fireNear46:Calls125Local())return true;
            if(coop16On&&!coop16Client)for(int id=1;id<coop16Guests.Length;id++){
                var g=coop16Guests[id];
                if(!g.here||!g.heard)continue;
                if(g.stars>0||(g.flags&F16Down)!=0||g.pose.pose is >=9 and <=15||Calls125Pose(g.pose.pose,g.pose.phase)||
                    (g.flags&(F16Walking|F16Riding))==0&&Wreck31At(Wreck31Peer(id))?.Burning==true)return true;
            }
            return false;
        }

        // A headless host has no camera. Give one connected player the director request.
        void Calls46(float dt){
            Call132Seats();
            var e=missions13;
            var w=e.In;
            w.Request46=-1;
            w.QuietCalls46=stage46!=Start46.Legacy;
            if(SharedOdd84(true)||BusyCall46()){w.HoldCalls36=true;return;}
            w.HoldCalls36=!Calm31;
            if(stage46==Start46.Legacy||stage46==Start46.Free)return;
            w.HoldCalls36=true;
            bool seated=false,any=false;
            leader46=0;
            for(int id=0;id<(coop16On?coop16Guests.Length:1);id++){
                if(!Coop16Read(id,out var who))continue;
                if(!any)leader46=id;
                any=true;
                if(id==0?(!walking||aboard14||Coop16Riding)&&!Bike29Riding&&!TriumphRiding&&!Lake27Mounted:
                    !who.walking&&who.vehicle!=Bike29Type)seated=true;
            }
            if(!any||active72||openingOn||Intro30Covers)return;
            elapsed46+=dt;
            if(stage46==Start46.Hattie){
                w.Request46=hattie46;
                w.HoldCalls36=!Clear46||!seated&&elapsed46<90;
                bool asked=hattie46<0||e.Offered[hattie46]||elapsed46>300;
                if(Idle46(asked&&Clear46,dt,45))stage46=Start46.Scene;
                return;
            }
            if(stage46==Start46.Scene){
                if(Idle46(Calm31&&!SceneLive46,dt,240))stage46=Start46.Dob;
                return;
            }
            if(board46<0||e.Offered[board46]||elapsed46>1500){stage46=Start46.Free;e.Still(240);return;}
            w.Request46=board46;
            w.HoldCalls36=!Calm31||elapsed46<900;
        }

        internal void SceneStarted46(int kind){
            if(coop16Client||stage46!=Start46.Scene)return;
            if(kind!=Events16Host.Events16Visitor)return;
            stage46=Start46.Dob;
        }

        int visible46;
        bool QuietNotice46=>!notice46||Calm31;
        void SeenSymbol46(Kind31 kind)=>visible46|=1<<(int)kind;
        string Tip46(int k){
            switch((Kind31)k){
                case Kind31.Mission:return Pad16Hints.Either("Press {Interact} to talk.","Press {Talk} to talk.");
                case Kind31.Setup:return "Help the crew get ready.";
                case Kind31.Job:return "Follow the pickup and drop-off stops.";
                case Kind31.Race:return "Drive to the start.";
                case Kind31.Rally:return "Stop at a stage or see Marge.";
                case Kind31.Event:return "Go see what happened.";
                case Kind31.Game:return "Walk over to play.";
                case Kind31.Shop:return "Walk up to the door.";
                case Kind31.Goal:return "Follow the line to this mark.";
                default:return "Wait here for the bus.";
            }
        }

        void Sightseeing46(){
            tourOff46=false;
            SetQuest74(default);
            if(chapter<tour.Length)Navigate(tour[chapter]);
        }

        [System.Diagnostics.Conditional("AMHERST_TESTS")]
        internal void Task46(bool tour=false){
#if AMHERST_TESTS
            if(frame46!=Time.frameCount){frame46=Time.frameCount;boxes46=0;}
            boxes46++;
            if(tour)tourBoxes46++;
#endif
        }
    }
}
