using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int giver47=-1;
        bool dismissDob47;
        string clearHint47;
        bool GiverCall74=>depth14>0&&stack14[depth14-1]==Screen14.Journal&&Showing14==Screen14.Giver;
        float ringUntil74;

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
            var person=missions13Book.People[who];
            string name=person.Name;
            int hash=Missions13Hash(person.Id);
            bool longHair=Missions13Woman(person.Look,hash);
            var hair=person.Look.StartsWith("old_",System.StringComparison.Ordinal)?Dim14:Ground14;
            Block14(20,y,38,38,19,AppColor14[hash%AppColor14.Length],Icons14.Shade);
            Block14(28,y+4,22,longHair?25:16,10,hair);
            Block14(30,y+8,18,19,9,new Color(1,.79f,.58f));
            Block14(33,y+14,2,3,1,Ground14);Block14(42,y+14,2,3,1,Ground14);
            Block14(36,y+21,6,1,1,Ground14);
            Block14(26,y+28,26,8,5,White14);
            if((hash&2)!=0){
                Block14(30,y+12,8,7,3,Ground14,null,1);
                Block14(40,y+12,8,7,3,Ground14,null,1);
            }
            Word14(name,68,y,130,20,14,White14,true,ellipsis:true);
        }
        void CallRow47(int i,float y){
            var a=missions13Book.Activities[i];
            GiverFace47(i,y+8);
            Word14(a.Texts[a.Title],68,y+27,136,17,11,Dim14,ellipsis:true);
            Mark14(Icons14.Call,202,y+20,14,Missed47(i)?Gold:Dim14);
        }
        void Giver47(){
            bool call=GiverCall74;
            bool ringing=call&&Time.unscaledTime<ringUntil74;
            Head14(call?"Call giver":"Messages");
            if(!call&&!Called47(giver47))return;
            var a=missions13Book.Activities[giver47];
            GiverFace47(giver47,82);
            Word14(ringing?"Calling…":call?"Message from giver":Missed47(giver47)?"Missed call":"Call",68,102,134,18,11,Dim14);
            Word14(a.Texts[a.Title],20,132,196,24,14,White14,true,ellipsis:true);
            Block14(12,166,212,226,14,Card14);
            Word14(ringing?"":call&&Running74&&missions13.Now.Index==giver47?missions13.GoalText:a.Texts[a.Message>=0?a.Message:a.Blurb],23,176,190,206,13,White14,false,TextAnchor.UpperLeft,true);
            if(call)Chip74(0,"End call",20,441,196,true);
            else if(Available47(giver47)){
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

        static bool Same47(in Mark31 a,in Mark31 b)=>a.kind==b.kind&&a.id==b.id&&a.name==b.name&&(a.Story||a.kind==Kind31.Event&&!a.yard&&!b.yard&&b.objective||(a.at-b.at).sqrMagnitude<100);
        int Index47(in Mark31 m)=>m.Story?missions13Book.Find(m.id):-1;
        Mark31 quest74;
        bool HasQuest74=>quest74.name!=null;
        bool present74;
        int actionFrame74=-1,returnFrame74=-1;
        bool Hint132Event=>QuestOn84&&(uint)eventRim31<marks31.Count&&marks31[eventRim31].kind==Kind31.Event;
        bool SideRunning74=>!Running74&&Side15Host.Events16SideBusy;
        bool Running74=>missions13?.State==Activities.State.Running;
        int tab74=1,filter74;
        readonly int[] last74=new int[4];
        int JournalTabs88=>Events16Host.Live?.Done84("special")==true?4:3;
        float stepUntil74,confirmUntil74;
        int priorStep74=-1,priorJob74=-1;
        void SaveQuest74(Valley.Store s){
            s.SetString("quests.name",quest74.name);
            s.SetString("quests.id",quest74.id);
            s.SetInt("quests.kind",(int)quest74.kind);
            s.SetFloat("quests.x",quest74.at.x);
            s.SetFloat("quests.y",quest74.at.y);
        }
        void LoadQuest74(Valley.Store s){
            string name=s.GetString("quests.name"),id=s.GetString("quests.id");
            quest74=name.Length==0?default:new Mark31{name=name,id=id.Length==0?null:id,
                kind=(Kind31)s.GetInt("quests.kind"),at=new Vector2(s.GetFloat("quests.x"),s.GetFloat("quests.y"))};
            missions13Tracked=-1;present74=false;missions13RouteDirty=true;
        }
        bool IsQuest74(in Mark31 m)=>HasQuest74&&(quest74.Story?quest74.id==m.id:Same47(quest74,m));
        void RestoreQuest74(){
            if(!HasQuest74||missions13==null)return;
            int i=Index47(quest74);
            int guide=i>=0&&missions13HasStart!=null&&missions13HasStart[i]&&Missions13Waiting(i)&&(!coop16Client||coop16MissionHeard)?i:-1;
            if(guide!=missions13Tracked){missions13Tracked=guide;missions13RouteDirty=true;}
        }
        void MatchQuest74(){
            present74=false;
            if(!HasQuest74)return;
            for(int j=0;j<marks31.Count;j++){
                var m=marks31[j];
                if(Running74&&missions13.Now.Id==quest74.id&&m.kind==Kind31.Goal&&!m.faint&&m.name==missions13.Now.Texts[missions13.Now.Title]){
                    m.tracked74=true;marks31[j]=m;return;
                }
                if(!m.open||!IsQuest74(m))continue;
                m.tracked74=true;marks31[j]=quest74=m;present74=true;
                return;
            }
        }
        void SetQuest74(in Mark31 m){
            if(Stage46==Start46.Dob)dismissDob47=true;
            quest74=m;present74=HasQuest74;
            missions13Tracked=Index47(m);
            missions13RouteDirty=true;frame31=journalFrame31=-1;
            if(missions13Tracked>=0)missions13Declined.Remove(missions13Tracked);
            stepUntil74=Time.unscaledTime+3;
            if(HasQuest74){tourOff46=true;focus14[0]=QuestApp14;}
        }
        void Track47(int i){
            Collect31();
            foreach(var m in marks31)if(m.open&&Index47(m)==i){Toggle74(m);return;}
        }
        void Toggle74(Mark31 m){
            bool off=IsQuest74(m);
            Navigate(-1);
            SetQuest74(off?default:m);
            if(!off&&Index47(m)<0)Route31(m);
        }
        void Tab74(int tab){
            last74[tab74]=focus14[(int)Screen14.Journal];
            tab74=tab;confirmUntil74=0;
            journalFrame31=-1;journal31.Clear();
            focus14[(int)Screen14.Journal]=tab==0?0:last74[tab];
        }
        void OpenQuests74(){
            if(!live14||!CanHold14){Tell("Slow down to open Quests.");return;}
            returnFrame74=Time.frameCount;page=0;up14=true;Go14(Screen14.Journal,true);
        }
        void PressJob47(int row){
            if(row>=-3&&row<0){Tab74(-row-1);return;}
            if(row==-6&&JournalTabs88==4){Tab74(3);return;}
            if(tab74==3)return;
            if(row==-5){
                if(tab74==1){filter74=(filter74+1)%filters74.Length;Tab74(1);focus14[(int)Screen14.Journal]=0;}
                return;
            }
            int count=JournalCount31();
            if(row==-4){actionFrame74=Time.frameCount;if(tab74==0)row=1;}
            if(tab74==0){
                if(count==1){if(HasQuest74&&row==0)SetQuest74(default);Tab74(1);return;}
                if(row<0||row>=count)return;
                if(row==0||row==1){
                    if(Running74&&missions13.MarkerCount==0){Tell("No map location for this step.");return;}
                    var m=ActiveMark74();
                    if(row==0){Lower14(false);OpenMap();fromQuest74=true;
                        previewPin=data.Pin(m.at,m.name);Select(PinId,false);mapCenter=m.at;zoom=.35f;}
                    else{
                        if(!Running74&&Index47(m)<0)Route31(m);
                        else{Navigate(-1);missions13RouteDirty=true;}
                        Lower14();Tell("Follow the marked route.");
                    }
                }else if(row==2&&GiverIndex74()>=0){
                    if(RefuseOdd84(LaneOdd84.Call))return;
                    giver47=GiverIndex74();ringUntil74=Time.unscaledTime+.9f;if(!silent14)voice14?.Ring(ring14Kind);Go14(Screen14.Giver);
                }else if(!Running74&&!SideRunning74){Toggle74(quest74);Tab74(1);}
                else if(Time.unscaledTime>=confirmUntil74)confirmUntil74=Time.unscaledTime+3;
                else{
                    if(SideRunning74)Side15Host.Quit74();
                    else if(!Coop16Ask(C16Quit,0)){missions13.Quit();Missions13Drain();}
                    Lower14();confirmUntil74=0;
                }
                return;
            }
            int at=row==-4?focus14[(int)Screen14.Journal]:row;
            if(at<0||at>=count)return;
            var mark=journal31[at];
            int i=Index47(mark);
            if(row==-4){
                if(!mark.open)return;
                Route31(mark);Lower14();
            }else if(tab74==2&&i>=0){
                if(mark.open&&Missions13Begin(i))Lower14();
            }else if(mark.open)Toggle74(mark);
        }
        int GiverIndex74(){
            if(SideRunning74||Hint132Event)return -1;
            int i=Running74?missions13.Now.Index:Index47(quest74);
            return i>=0&&missions13Book.Activities[i].Giver>=0?i:-1;
        }
        Mark31 ActiveMark74(){
            if(Hint132Event)return marks31[eventRim31];
            if(SideRunning74){
                var side=Side15Host.Active74(out _,out _,out _);
                side.d2=(side.at-player).sqrMagnitude;
                return side;
            }
            if(!Running74)return quest74;
            var e=missions13;var a=e.Now;
            var at=e.MarkerCount>0?new Vector2(e.Markers[0].X,e.Markers[0].Y):player;
            return new Mark31{at=at,name=a.Texts[a.Title],description=e.GoalText,reward=Reward31(a),open=true,d2=(at-player).sqrMagnitude};
        }
    }
}
