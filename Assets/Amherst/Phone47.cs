using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int giver47=-1;
        bool places47,dismissDob47;
        string clearHint47;
        string[] initials47;

        // The book owns the message. Friend indices and their rolling history stay separate.
        bool Called47(int i)=>missions13!=null&&i>=0&&missions13.Offered[i]&&
            missions13Book.Activities[i].OfferPlace<0&&(!coop16Client||coop16MissionHeard);
        bool Available47(int i)=>Called47(i)&&missions13HasStart[i]&&Missions13Waiting(i);
        bool Missed47(int i)=>Available47(i)&&missions13.Times[i]==0;
        int MissedCount47(){
            int count=0;
            if(missions13!=null)for(int i=0;i<missions13.Offered.Length;i++)if(Missed47(i))count++;
            return count;
        }
        int Calls47(){
            int count=0;
            if(missions13!=null)for(int i=0;i<missions13.Offered.Length;i++)if(Called47(i))count++;
            return count;
        }
        int CallAt47(int row){
            for(int pass=0;pass<2;pass++)
                for(int i=0;i<missions13.Offered.Length;i++)
                    if(Called47(i)&&Missed47(i)==(pass==0)&&row--==0)return i;
            return -1;
        }
        void GiverFace47(int i,float y){
            int who=missions13Book.Activities[i].Giver;
            string name=missions13Book.People[who].Name;
            initials47??=new string[missions13Book.People.Count];
            initials47[who]??=name.Substring(0,1);
            Block14(20,y,38,38,19,Blue14,Icons14.Shade);
            Word14(initials47[who],20,y,38,38,15,White14,true,TextAnchor.MiddleCenter);
            Word14(name,68,y,130,20,14,White14,true,ellipsis:true);
        }
        void CallRow47(int i,float y){
            var a=missions13Book.Activities[i];
            GiverFace47(i,y+8);
            Word14(a.Texts[a.Title],68,y+27,136,17,11,Dim14,ellipsis:true);
            Mark14(Icons14.Call,202,y+20,14,Missed47(i)?Gold:Dim14);
        }
        void Giver47(){
            Head14("Messages");
            if(!Called47(giver47))return;
            var a=missions13Book.Activities[giver47];
            GiverFace47(giver47,82);
            Word14(Missed47(giver47)?"Missed call":"Call",68,102,134,18,11,Dim14);
            Word14(a.Texts[a.Title],20,132,196,24,14,White14,true,ellipsis:true);
            Block14(12,166,212,226,14,Card14);
            Word14(a.Texts[a.Message],23,176,190,206,13,White14,false,TextAnchor.UpperLeft,true);
            if(Available47(giver47)){
                Row14(0,442,46,true);
                RouteHint47(missions13Tracked==giver47);
            }else Word14(missions13.Times[giver47]>0?"Completed":"Unavailable",12,450,212,28,13,Dim14,false,TextAnchor.MiddleCenter);
        }
        void RouteHint47(bool clear){
            if(promptVersion31!=Pad16Hints.Stamp||prompt31==null){
                promptVersion31=Pad16Hints.Stamp;
                prompt31=Pad16.Text(Pad16Hints.Either("{Select}   Set route","{Accept}   Set route"));
                clearHint47=Pad16.Text(Pad16Hints.Either("{Select}   Clear route","{Accept}   Clear route"));
            }
            Word14(clear?clearHint47:prompt31,12,452,212,27,13,Green14,true,TextAnchor.MiddleCenter);
        }

        void Tab47(bool places){
            places47=places;
            journalFrame31=-1;journal31.Clear();
            focus14[(int)Screen14.Journal]=0;
        }
        static bool Job47(in Mark31 m)=>m.Story||m.kind==Kind31.Job||m.kind==Kind31.Race||
            m.kind==Kind31.Rally||m.kind==Kind31.Setup||m.kind==Kind31.Mission;
        static bool Same47(in Mark31 a,in Mark31 b)=>a.kind==b.kind&&a.id==b.id&&a.name==b.name&&(a.Story||(a.at-b.at).sqrMagnitude<100);
        int Index47(in Mark31 m)=>m.Story?missions13Book.Find(m.id):-1;
        bool TourChosen47=>!tourOff46&&chapter<tour.Length&&target==tour[chapter];
        Mark31 TourRow47()=>new Mark31{kind=Kind31.Goal,name="Sightseeing",
            reward=chapter<tour.Length?"No cash":"Complete",
            d2=chapter<tour.Length?(data.stops[tour[chapter]].position-player).sqrMagnitude:0};
        bool Chosen47(in Mark31 m){
            int i=Index47(m);
            return i>=0?missions13Tracked==i:target==PinId&&pin!=null&&pin==pad30Placed&&
                pin.name==m.name&&(pad30PinAim-m.at).sqrMagnitude<100;
        }
        void Track47(int i){
            if(Stage46==Start46.Dob)dismissDob47=true;
            Navigate(-1);
            missions13Tracked=missions13Tracked==i?-1:i;
            missions13RouteDirty=true;
            if(missions13Tracked>=0)missions13Declined.Remove(i);
        }
        void PressJob47(int row){
            if(row<0){Tab47(!places47);return;}
            if(row>=JournalCount31())return;
            if(places47&&row==0){
                if(TourChosen47){tourOff46=true;Navigate(-1);}
                else if(chapter<tour.Length)Sightseeing46();
                return;
            }
            var m=journal31[row-(places47?1:0)];
            int i=Index47(m);
            if(i>=0){if(Missions13Waiting(i))Track47(i);return;}
            if(Stage46==Start46.Dob)dismissDob47=true;
            missions13Tracked=-1;missions13RouteDirty=true;
            if(Chosen47(m)){Navigate(-1);pad30Placed=null;}
            else Route31(m);
        }
    }
}
