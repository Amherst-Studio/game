using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float hint132After;
        internal void Hint132Notice(string line){
            float now=Time.unscaledTime;
            // A stale instruction is worse than missing a turn in the notice queue.
            if(now<hint132After||now<toastUntil||HoldNotices36||coop16ServerOn||coop29Away||
               page!=0||window16||up14||typing||cleanFrame||!GameOwnsInput||missions13Offer>=0)return;
            hint132After=now+4;
            Tell(line,2.5f);
        }

        internal static string Hint132Walk=>Pad16Hints.Either("{EnterExit} Get off and walk","{Board} Get off and walk");
        internal static string Hint132Car=>Pad16Hints.Either("{EnterExit} Get in a car","{Board} Get in a car");
        internal static string Hint132Stop=>Pad16Hints.Either("{ReverseDrop} Stop here","{Brake} Stop here");

        string hint135Name,hint135Label;
        int hint135Seat;
        bool hint135Bike;
        string Hint135Borrower(int actor,bool bike){
            int seat=Coop16LoanHolder(actor);
            if(seat<0&&coop16Client){
                seat=(coop16ActorFlags[actor]>>5)-1;
                // A new occupant must not inherit the previous roster's parked loan.
                if((uint)seat<coop16Guests.Length&&coop16Guests[seat].loan135RetiredAt==coop16MissionStamp)seat=-1;
            }
            if((uint)seat>=coop16Guests.Length||seat==Coop16Me||!coop16Guests[seat].here||
                string.IsNullOrEmpty(coop16Guests[seat].name))return bike?"A friend has the bike":"In use by a friend";
            string name=coop16Guests[seat].name;
            if(hint135Seat!=seat||hint135Name!=name||hint135Bike!=bike){
                hint135Seat=seat;hint135Name=name;hint135Bike=bike;
                string prefix=bike?"Bike / ":"Car / ";
                hint135Label=prefix+name;
                for(int n=name.Length-1;n>0&&Hud.Measure(hint135Label,14,true).x>194;n--)
                    hint135Label=prefix+name.Substring(0,n-1)+"\u2026"+name[name.Length-1];
            }
            return hint135Label;
        }

        // The same unmet requirement travels to the driver's friends in the mission snapshot.
        string Hint132Travel(){
            var e=missions13;
            if(e.Missing==(int)A13.Is.Foot)return coop16On&&RacingPond84?"Team needs someone on foot":Hint132Walk;
            if(e.Missing==(int)A13.Is.Drive){
                if(Pad16Riding||aboard14||Coop16Riding)return Hint132Walk;
                return walking?Hint132Car:"Drive a car for this job";
            }
            if(e.Missing!=(int)A13.Is.In)return null;
            foreach(var c in e.Now.Steps[e.StepIndex].Need){
                if(c.Is!=A13.Is.In)continue;
                var a=missions13Actors[c.Actor];
                if(a.model=="bicycle"){
                    if(Bike29Loan!=c.Actor&&Loan128Reserved(c.Actor))return Hint135Borrower(c.Actor,true);
                    if(!walking||TriumphRiding||Coop16Riding||aboard14)return Hint132Walk;
                    if((player-Bike29At).sqrMagnitude>4)return "Walk up to the bike";
                    if(!Bike29Nearby())return "Move beside the bike";
                    return Pad16Hints.Either("{EnterExit} Ride the bike","{Board} Ride the bike");
                }
                if(missions13LoanActor!=c.Actor&&Loan128Reserved(c.Actor))return Hint135Borrower(c.Actor,false);
                if(!walking||Pad16Riding||Coop16Riding||aboard14)return Hint132Walk;
                if((player-a.at).sqrMagnitude>25)return "Walk to the marked vehicle";
                return Pad16Hints.Either("{EnterExit} Use marked ride","{Board} Use marked ride");
            }
            return null;
        }

        void Hint132Approach(){
            if(Events16First||Rooms19Host.WantsE||Shops15Host.Events16ShopWantsE||CandidoTalkable)return;
            var e=missions13;
            if(e.State==A13.State.Idle){
                for(int i=0;i<missions13HasStart.Length;i++){
                    if(!missions13HasStart[i]||!Missions13Waiting(i))continue;
                    if((player-missions13Starts[i]).sqrMagnitude>(walking?49:169))continue;
                    Hint132Notice(!walking&&Mathf.Abs(speed)>1.5f?Hint132Stop:"Move closer to talk   {Use}");
                    return;
                }
            }else if(e.State==A13.State.Running&&e.Missing<0){
                foreach(var c in e.Now.Steps[e.StepIndex].Need){
                    if(c.Is!=A13.Is.Talk)continue;
                    var a=missions13Actors[c.Actor];
                    if(a.here&&!a.aboard&&(player-a.at).sqrMagnitude<=49)Hint132Notice("Move closer to talk   {Use}");
                }
            }
        }

        string Hint132Step(){
            var e=missions13;
            if(e.Missing>=0)return null;
            var need=e.Now.Steps[e.StepIndex].Need;
            for(int i=0;i<e.MarkerCount;i++){
                var m=e.Markers[i];
                if(m.Kind==A13.Mark.Next)continue;
                float d=(player-new Vector2(m.X,m.Y)).sqrMagnitude;
                foreach(var c in need){
                    if(c.Not)continue;
                    if(c.Is==A13.Is.Talk&&m.Actor==c.Actor&&m.Kind==A13.Mark.Person&&Missions13Listener()==c.Actor)
                        return "{Use} Talk";
                    if(e.Warn>0)continue;
                    if(c.Is==A13.Is.Aboard&&m.Actor==c.Actor&&d<60*60){
                        if(Pad16Riding||Coop16Riding||aboard14)return Hint132Walk;
                        if(walking)return Hint132Car;
                        return Mathf.Abs(speed)>=1?Hint132Stop:"Wait for your passenger";
                    }
                    if(c.Is==A13.Is.Collect&&!c.Stop&&c.Hold>0&&m.Place>=0&&d<=m.Radius*m.Radius)
                        return "Stay here until the bar fills";
                    if(m.Kind==A13.Mark.Photo&&(c.Is==A13.Is.Photo||c.Photo)){
                        float radius=m.Actor<0?m.Radius:c.Radius;
                        if(d<=radius*radius)return Pad16Hints.Either("Center subject   {Postcard} Photo","Center subject   {Wheel} Postcard");
                    }
                    if(c.Is==A13.Is.Posts&&m.Actor==c.Actor&&m.Kind==A13.Mark.Go&&d<=m.Radius*m.Radius)
                        return !RacingPond84?Hint132Walk:"Stay on this side to rock the box";
                    if(c.Is==A13.Is.Speed&&Mathf.Abs(speed)>c.Max)
                        foreach(var near in need)if(near.Is==A13.Is.Near&&near.Actor==m.Actor&&d<=near.Max*near.Max)return Hint132Stop;
                    if(c.Is==A13.Is.Near&&m.Actor==c.Actor&&d<=c.Max*c.Max&&e.Holding>0&&c.Hold>0)
                        return "Stay close until the bar fills";
                    if(c.Stop&&m.Place>=0&&d<=m.Radius*m.Radius&&m.Kind is A13.Mark.Stop or A13.Mark.Search or A13.Mark.Go){
                        if(Coop16Riding||aboard14)return "Have the driver stop here";
                        if(walking&&!Bike29Riding)return "Stand still here";
                        if(Mathf.Abs(speed)>=.6f||Bike29Riding&&Mathf.Abs(Bike29Core.Speed)>=.6f)return Hint132Stop;
                        if(c.Hold>0)return "Stay stopped until the bar fills";
                    }
                }
            }
            return null;
        }

        string hint132Goal,hint132Tip,hint132Description;
        string Hint132Goal(){
            var e=missions13;
            string tip=null;
            foreach(var c in e.Now.Steps[e.StepIndex].Need){
                if(c.Not)continue;
                if(c.Is==A13.Is.Photo||c.Photo)tip="Center it in a postcard.";
                else if(c.Is==A13.Is.Search)tip="Stop inside a search area.";
                else if(c.Is==A13.Is.Collect&&c.Stop)tip="Stay parked at each stop.";
                else if(c.Is==A13.Is.At&&c.Stop)tip="Come to a full stop.";
                else if(c.Is==A13.Is.Collect&&c.Hold>0)tip="Wait at each marker.";
                else if(c.Is==A13.Is.Air)tip="Land near the marker.";
                else if(c.Is==A13.Is.Wanted&&c.Max==0)tip="Lose all stars.";
                else if(c.Is==A13.Is.Talk)tip="Get close to talk.";
                else if(c.Is==A13.Is.Near&&c.Hold>0)tip="Stay close.";
                else if(c.Is==A13.Is.Posts)tip="Stand on a side mark.";
            }
            if(tip==null)return e.GoalText;
            if(hint132Goal!=e.GoalText||hint132Tip!=tip){
                hint132Goal=e.GoalText;hint132Tip=tip;
                hint132Description=hint132Goal+"  /  "+tip;
            }
            return hint132Description;
        }
    }
}
