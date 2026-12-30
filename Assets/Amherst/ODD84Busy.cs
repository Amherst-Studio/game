using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The activity owners still decide which ordinary activities mix. This table owns both
        // directions of the street scene boundary, including the time before a player answers.
        internal enum LaneOdd84
        {
            Quest, Street, Mission, Offer, Call, Candido, Job, Race, Rally, Circuit, Heist,
            Hoops, Echo, Shelter, Boat, Faction, Ride, Bus, Accident, Driver, Dealer, Shop,
            Stones, Talk, Police, Passenger, Phone, Transition, Count
        }

        static bool FitsOdd84(LaneOdd84 running,LaneOdd84 next,float distance2=0){
            if(running<=LaneOdd84.Street&&next<=LaneOdd84.Street)return distance2>=400*400;
            // Police can respond to crimes committed during the encounter.
            if(running<=LaneOdd84.Street)return next==LaneOdd84.Police;
            return next>LaneOdd84.Street;
        }

        bool YardOdd84(int seat){
            if(Factions28Off)return false;
            for(int y=0;y<2;y++){
                var mood=factions28Mood[y,seat];
                if(mood!=null&&mood.state>=Faction28State.First&&mood.state<=Faction28State.Searching)return true;
            }
            return false;
        }

        LaneOdd84 ActiveOdd84(bool counter=false){
            if(Heist29Running)return LaneOdd84.Heist;
            if(Events16MissionBusy)return LaneOdd84.Mission;
            if(missions13Offer>=0||missions13Later>=0||missions13DoneUp)return LaneOdd84.Offer;
            if(InTalk36||missions13SaidLeft>0||(missions13?.Speaking46??false))return LaneOdd84.Talk;
            if(CandidoTalking||CandidoTask46)return LaneOdd84.Candido;
            if(Side15Host.Events16SideBusy)return Side15Host.Coop16Race(out _)>=0?LaneOdd84.Race:LaneOdd84.Job;
            if(Rally21.Running>=0)return LaneOdd84.Rally;
            if(RaceBusy23)return LaneOdd84.Circuit;
            if(Hoops21Host.Hoops21Owns)return LaneOdd84.Hoops;
            if(Echo17Host.Running)return LaneOdd84.Echo;
            if(Shelter28Hands)return LaneOdd84.Shelter;
            if(lake27Riding||lake27Claim)return LaneOdd84.Boat;
            if(YardOdd84(Factions28Me))return LaneOdd84.Faction;
            if(ride14.OnCall||up14&&GiverCall74)return LaneOdd84.Call;
            if(ride14.Wanted||aboard14)return LaneOdd84.Ride;
            if(bus30Seat!=null)return LaneOdd84.Bus;
            if(life21Busy[1]||life21Busy[2]||life21Busy[3])return LaneOdd84.Accident;
            if(rage27Car!=null&&rage27Guest==null||coop16Client&&Life21Mirroring&&rage27Mirror>=0)return LaneOdd84.Driver;
            if(DealerUp78)return LaneOdd84.Dealer;
            if(Rooms19Host.Live!=null&&Rooms19Host.Live.Fading||Homes16Host.Pad16MenuUp||
                !counter&&(Rooms19Inside||window16||Shops15Host.Pad16MenuUp))return LaneOdd84.Shop;
            if(PondAiming||stone.phase==SkipPhase.Flight)return LaneOdd84.Stones;
            if(StreetStars>0||street13Outcome!=0)return LaneOdd84.Police;
            if(Coop16Riding)return LaneOdd84.Passenger;
            if(up14)return LaneOdd84.Phone;
            if(Switch30Scene||Switch30Open||active72||openingOn||Intro30Covers)return LaneOdd84.Transition;
            return LaneOdd84.Count;
        }
        internal bool OccupiedOdd84(){
            var lane=ActiveOdd84();
            return lane!=LaneOdd84.Count&&!FitsOdd84(lane,LaneOdd84.Street);
        }
        // A glance at the phone, a word with somebody or a shop door does not send a waiting event away.
        internal bool LeavesOdd84(){
            var lane=ActiveOdd84();
            return lane!=LaneOdd84.Count&&lane is not (LaneOdd84.Phone or LaneOdd84.Call or LaneOdd84.Talk or LaneOdd84.Shop or
                LaneOdd84.Dealer or LaneOdd84.Stones or LaneOdd84.Transition)&&!FitsOdd84(lane,LaneOdd84.Street);
        }
        internal bool RefuseOdd84(LaneOdd84 next){
            if(!QuestOn84||FitsOdd84(LaneOdd84.Quest,next))return false;
            // A shared Use press belongs to the nearby quest. Dedicated shortcuts still explain refusals.
            if(!Events16Host.Events16Offers||next is LaneOdd84.Job or LaneOdd84.Ride or LaneOdd84.Shelter or LaneOdd84.Race)
                Tell(Busy84,3);
            return true;
        }

        // Missions and their phone calls are shared by the session. Local encounters are not.
        bool SharedOdd84(bool includeOffers){
            if(includeOffers?SceneLive46:QuestOn84)return true;
            if(coop16On)foreach(var lease in coop29Leases)
                if(lease!=null&&lease.number!=0&&lease!=coop29Bay&&(includeOffers||lease.frame.part==1&&(lease.frame.phase&32)!=0))return true;
            return false;
        }
        bool NearOdd84(Vector2 at,Coop29Lease own=null){
            if(coop16On)foreach(var lease in coop29Leases){
                if(lease==null||lease.number==0||lease==own)continue;
                if(!FitsOdd84(LaneOdd84.Street,LaneOdd84.Quest,(lease.at-at).sqrMagnitude))return true;
            }
            return false;
        }
        static bool Order126Counter(Vector2 at){
            var rooms=Rooms19Host.Live;
            if(rooms==null)return false;
            for(int i=0;i<rooms.Count;i++){
                var room=rooms.Room(i);
                if(room.name!=Store30.Room)continue;
                var p=room.Local(at);
                if(p.x>-6&&p.x<3&&p.y>12.6f&&p.y<15)return true;
                foreach(var action in room.actions)
                    if(action.service=="guns"&&(p-new Vector2(action.x,action.y)).sqrMagnitude<1)return true;
                break;
            }
            return false;
        }
        internal bool Order126Ready()=>Shops15Host.Store30Up&&Rooms19Host.Live?.RoomTown84!=null&&
            Order126Counter(player)&&Store30Refuses()==null&&ActiveOdd84(true)==LaneOdd84.Count&&
            Stage46!=Start46.Hattie&&!Events16First&&sayTime14>=sayLong14&&
            (Talk16Host.Instance==null||!Talk16Host.Instance.Active);

        bool GuestBusyOdd84(int seat,Vector2 at,bool counter){
            if(seat==Coop16Me)return counter?!Order126Ready():!Calm31||OccupiedOdd84();
            var guest=coop16Guests[seat];
            if(counter&&((guest.flags&F16Walking)==0||!Order126Counter(at)))return true;
            if(stage46==Start46.Hattie||missions13Offer>=0||missions13Later>=0||(missions13?.Speaking46??false)||
               guest.stars>0||guest.loan>=0||guest.race>=0||YardOdd84(seat)||
               (guest.flags&(F16Riding|F16Down|Rage27Occupied))!=0||((guest.flags&F16Indoors)!=0)!=counter)return true;
            if(rage27Car!=null&&(rage27Guest==guest||(Rage27Target-at).sqrMagnitude<400*400))return true;
            if(life21Busy[1]||life21Busy[2]||life21Busy[3])
                for(int i=0;i<life21Spots.Length&&i<life21History;i++)
                    if((life21Spots[i]-at).sqrMagnitude<400*400)return true;
            return false;
        }

#if AMHERST_TESTS
        internal static bool ProbeOddBusy84(){
            bool ok=true;
            for(var lane=LaneOdd84.Quest;lane<LaneOdd84.Count;lane++)
                for(var scene=LaneOdd84.Quest;scene<=LaneOdd84.Street;scene++){
                    bool forward=FitsOdd84(scene,lane),reverse=FitsOdd84(lane,scene);
                    bool pass=forward==(lane==LaneOdd84.Police)&&!reverse;
                    if(lane<=LaneOdd84.Street)pass&=!FitsOdd84(scene,lane,399*399)&&FitsOdd84(scene,lane,400*400);
                    Debug.Log($"PROBE {(pass?"PASS":"FAIL")} odd84 {scene}/{lane} outgoing={(forward?1:0)} incoming={(reverse?1:0)} radius=400");
                    ok&=pass;
                }
            return ok;
        }
#endif
    }
}
