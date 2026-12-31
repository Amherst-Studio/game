using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Button=UnityEngine.UIElements.Button;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int First31=2,People31=12;
        static int Group31(in Mark31 m)=>First31+(int)m.kind;
        Symbols31 map31;
        VisualElement legend31,info31;
        Label title31,line31;
        Vector2 pointer31;
        bool over31;
        int hover31=-1,filter31=-1;
        string titleKey31,detailKey31,rewardKey31;
        bool doneKey31;
        void MapOpen31(){
            map31=new Symbols31{name="symbols31"};
            i5aViewport.Add(map31);
            legend31=i2Root.Q("legend31");
            info31=i2Root.Q("info31");
            info31.BringToFront();
            title31=i2Root.Q<Label>("title31");
            line31=i2Root.Q<Label>("line31");
            filter31=hover31=-1;over31=false;titleKey31=null;
            for(int i=0;i<Pad30Groups.Length;i++){
                int group=i;
                var b=new Button(()=>Filter31(group)){text=Pad30Groups[i],focusable=false};
                if(i>=First31&&i<People31){
                    var symbol=new Symbols31();
                    symbol.AddToClassList("key31");
                    symbol.Single((Kind31)(i-First31),17);
                    b.Add(symbol);
                    b.AddToClassList("kind31");
                    if(i==First31+(int)Kind31.Mission||i==First31+(int)Kind31.Setup)b.AddToClassList("wide31");
                }
                legend31.Add(b);
            }
            i5aViewport.RegisterCallback<PointerMoveEvent>(e=>{pointer31=e.localPosition;over31=true;});
            i5aViewport.RegisterCallback<PointerLeaveEvent>(e=>over31=false);
        }
        void Filter31(int group){
            pad30Group=group;
            pad30Caption=null;
            hover31=-1;
        }
        bool MapVisible31(in Mark31 m)=>Visible31(m)&&(m.objective||pad30Group==0||Group31(m)==pad30Group);
        // Fan out tightly packed stops on the map. Snapping and picking use the same
        // displacement, but routing always uses the unmodified world coordinate.
        readonly List<Vector2> shifts31=new List<Vector2>(128);
        readonly List<Vector2> occupied31=new List<Vector2>(80);
        static readonly Vector2[] offsets31={Vector2.zero,new Vector2(22,0),new Vector2(-22,0),
            new Vector2(0,22),new Vector2(0,-22),new Vector2(22,22),new Vector2(-22,22),
            new Vector2(22,-22),new Vector2(-22,-22)};
        void Arrange31(){
            shifts31.Clear();occupied31.Clear();
            var view=i5aViewport.layout;
            foreach(var m in marks31){
                Vector2 offset=default;
                var at=view.size*.5f+(m.at-mapCenter)*zoom;
                if(MapVisible31(m)&&at.x>0&&at.y>0&&at.x<view.width&&at.y<view.height){
                    foreach(var d in offsets31){
                        var q=at+d;
                        if(q.x<9||q.x>view.width-9||q.y<9||q.y>view.height-9)continue;
                        bool clear=true;
                        foreach(var old in occupied31)if((q-old).sqrMagnitude<20*20){clear=false;break;}
                        if(clear){offset=d;break;}
                    }
                    occupied31.Add(at+offset);
                }
                shifts31.Add(offset);
            }
        }
        Vector2 Shift31(int row)=>row>=0&&row<shifts31.Count?shifts31[row]:Vector2.zero;
        Vector2 MapPoint31(int row)=>i5aView.Project(marks31[row].at)+Shift31(row);
        int Hit31(Vector2 point){
            float best=14*14;
            int hit=-1;
            for(int i=0;i<marks31.Count;i++){
                var m=marks31[i];
                if(!MapVisible31(m))continue;
                float d=(point-MapPoint31(i)).sqrMagnitude;
                if(d<best){hit=i;best=d;}
            }
            return hit;
        }
        void Route31(in Mark31 m){
            if(!m.open)return;
            pin=previewPin=data.Pin(m.at,m.name);
            pad30Placed=pin;pad30PinAim=m.at;
            selection=PinId;
            Navigate(PinId);MenuCue76("waypoint");
        }
        void MapDraw31(){
            long start=Begin31();
            I5aShow(legend31[First31+(int)Kind31.Transit],bus30Ready);
            if(filter31!=pad30Group){
                filter31=pad30Group;
                for(int i=0;i<legend31.childCount;i++)legend31[i].EnableInClassList("on31",i==filter31);
            }
            if(!pad30Active){Arrange31();hover31=over31?Hit31(pointer31):-1;}
            if(hover31>=marks31.Count||hover31>=0&&!MapVisible31(marks31[hover31]))hover31=-1;
            map31.Begin();
            Events16MapDrawn=0;
            for(int i=0;i<marks31.Count;i++){
                var m=marks31[i];
                if(!MapVisible31(m))continue;
                var p=MapPoint31(i);
                if(!i5aView.Inside(p,-6))continue;
                if(i!=hover31)map31.Add(m.kind,p,m.tracked74?17:m.Rim?11:9,m.Alpha,0,m.active&&!m.faint,offset:Shift31(i),stack:m.count);
                if(m.kind==Kind31.Event)Events16MapDrawn++;
                SeenSymbol46(m.kind);Drawn31(0,i);
            }
            I5aShow(info31,hover31>=0);
            if(hover31>=0){
                var m=marks31[hover31];
                var p=MapPoint31(hover31);
                map31.Add(m.kind,p,m.tracked74?18:12,m.Alpha,0,true,offset:Shift31(hover31),stack:m.count);
                if(titleKey31!=m.name||detailKey31!=m.description||rewardKey31!=m.reward||doneKey31!=m.done){
                    rewardKey31=m.reward;doneKey31=m.done;
                    titleKey31=m.name;detailKey31=m.description;
                    title31.text=(m.Story?m.Category+"   /   ":"")+m.name+(m.giver!=null?"   /   "+m.giver:"")+"   /   "+m.reward+(m.done?"   /   Done":"");
                    line31.text=Pad16.Text(m.description);
                }
                float w=i5aViewport.contentRect.width,h=i5aViewport.contentRect.height;
                // Keep the wrapped card between the legend and the bottom controls.
                float height=info31.layout.height;
                if(!float.IsNaN(height)){
                    float bottom=h-(pad30Active?84:38+i5aArea.parent.layout.height);
                    info31.style.left=Mathf.Clamp(p.x-258,12,w-528);
                    float top=p.y+24+height<=bottom?p.y+24:p.y-24-height;
                    info31.style.top=Mathf.Clamp(top,117,Mathf.Max(117,bottom-height));
                }
            }
            var here=i5aView.Project(player);
            if(i5aView.Inside(here,12))map31.Player(here,Facing31,12);
            map31.Finish();
            End31(start);
        }
        // Shoulder taps step through the selected category. From All, adopt the snapped kind.
        void Step31(int direction){
            if(pad30Marks.Count==0)return;
            if(pad30Group==0)Filter31(hover31>=0&&hover31<marks31.Count?Group31(marks31[hover31]):1);
            int from=-1;
            float nearest=float.MaxValue;
            for(int j=0;j<pad30Marks.Count;j++){
                var m=pad30Marks[j];
                if(!Pad30InGroup(m))continue;
                float d=(i5aViewport.layout.center+(m.point-mapCenter)*zoom+Shift31(m.row-1)-i4Cursor).sqrMagnitude;
                if(d<nearest){nearest=d;from=j;}
            }
            if(from<0)return;
            int count=pad30Marks.Count;
            for(int n=nearest<=196?1:0;n<=count;n++){
                var m=pad30Marks[(from+n*direction+count)%count];
                if(!Pad30InGroup(m))continue;
                mapCenter=m.point;
                Arrange31();
                pad30Aim=i4Cursor=i5aViewport.layout.center+Shift31(m.row-1);
                hover31=m.row-1;
                break;
            }
        }

        readonly List<Mark31> journal31=new List<Mark31>(96);
        int journalFrame31=-1,promptVersion31=-1;
        string prompt31;
        readonly int[] metres31={-1,-1,-1,-1,-1,-1,-1};
        readonly string[] distances31=new string[7];
        static readonly string[] tabs74={"ACTIVE","FIND","DONE","SLIP"};
        static readonly string[] filters74={"All quests","Story","Race","Work","Police","Friends","New"};
        static readonly string[] stars74={"0 / 3","1 / 3","2 / 3","3 / 3"};
        static readonly string[] actions74={"Show on map","Set route","Call giver","Give up"};
        int percent74=-1,step74=-1,total74=-1;
        string complete74,steps74,routeHint74,trackHint74,filterHint74;
        int hints74=-1;
        readonly Dictionary<float,string> times74=new Dictionary<float,string>();
        bool JournalAfter31(in Mark31 a,in Mark31 b)=>a.d2>b.d2;
        bool Include74(in Mark31 m){
            if(m.kind==Kind31.Shop)foreach(var shop in dealers124)if(m.name==shop.name)return filter74==0;
            if(!m.open||m.objective||m.yard||m.kind==Kind31.Shop||m.kind==Kind31.Goal||m.kind==Kind31.Transit)return false;
            if(m.kind==Kind31.Event&&m.d2>1000000)return false;
            bool race=m.kind==Kind31.Race||m.kind==Kind31.Rally||m.category=="Race";
            switch(filter74){
                case 1:return m.Story&&!race&&m.category!="Job"&&m.category!="Favour";
                case 2:return race;
                case 3:return m.kind==Kind31.Job||m.category=="Job"||m.category=="Find";
                case 4:
                    int i=Index47(m);
                    if(i>=0)foreach(var step in missions13Book.Activities[i].Steps)
                        if(step.Wanted>0||step.WantedThen>0)return true;
                    return m.name=="Mugging";
                case 5:return m.category=="Favour"||m.kind==Kind31.Event||m.kind==Kind31.Game;
                case 6:return !m.done&&(!m.Story||!seen31.Contains(m.id)||Missed47(Index47(m)));
                default:return true;
            }
        }
        int JournalCount31(){
            Collect31();
            if(tab74==3)return 0;
            if(tab74==0)return Hint132Event?2:Running74||SideRunning74||present74?(GiverIndex74()>=0?4:3):1;
            if(journalFrame31==Time.frameCount)return journal31.Count;
            journalFrame31=Time.frameCount;
            ref int focus=ref focus14[(int)Screen14.Journal];
            var kept=focus>=0&&focus<journal31.Count?journal31[focus]:default;
            journal31.Clear();
            int completed=0,total=0;
            foreach(var entry in marks31){
                var m=entry;
                if(tab74==2){
                    int i=Index47(m);
                    if(i>=0)total++;
                    if(!m.done)continue;
                    if(i>=0){
                        completed++;
                        var a=missions13Book.Activities[i];
                        m.name=a.Texts[a.Title];m.reward=Reward31(a);
                        m.at=missions13Starts[i];m.d2=(m.at-player).sqrMagnitude;
                    }else if(m.kind==Kind31.Shop||m.kind==Kind31.Goal)continue;
                }else if(!Include74(m))continue;
                int j=journal31.Count;
                while(j>0&&JournalAfter31(journal31[j-1],m))j--;
                journal31.Insert(j,m);
            }
            if(tab74==2){
                int pct=100*completed/Mathf.Max(1,total);
                if(pct!=percent74){percent74=pct;complete74=pct+"% of town missions complete";}
            }
#if AMHERST_TESTS
            if(limit47>0&&journal31.Count>limit47)journal31.RemoveRange(limit47,journal31.Count-limit47);
#endif
            if(kept.name!=null)for(int k=0;k<journal31.Count;k++)if(Same47(journal31[k],kept)){focus=k;break;}
            focus=Mathf.Clamp(focus,0,Mathf.Max(0,journal31.Count-1));
            return journal31.Count;
        }
        // Keep scrolling and driving free of number formatting.
        static readonly string[] feet74=MakeDistances74(51,true),miles74=MakeDistances74(501,false);
        static string[] MakeDistances74(int count,bool feet){
            var values=new string[count];
            for(int i=0;i<count;i++)values[i]=feet?(i*10)+" ft":(i*.1f).ToString("0.0")+" mi";
            return values;
        }
        string Distance74(int slot,float squared){
            int d=Mathf.RoundToInt(Mathf.Sqrt(squared));
            if(metres31[slot]!=d){
                metres31[slot]=d;
                int feet=Mathf.RoundToInt(d*.328084f);
                distances31[slot]=d<152?feet74[feet]:miles74[Mathf.Clamp(Mathf.RoundToInt(d/160.9344f),1,miles74.Length-1)];
            }
            return distances31[slot];
        }
        readonly Dictionary<string,float> widths74=new Dictionary<string,float>();
        float TitleSize74(string title,bool selected){
            if(!widths74.TryGetValue(title,out float width))widths74[title]=width=Hud.Measure(title,14,true).x;
            return width<175?(selected?14:12):width<230?(selected?10.5f:10):9.5f;
        }
        void Chip74(int key,string label,float x,float y,float w,bool selected){
            Block14(x,y,w,29,10,selected?Green14:Card14);
            Word14(label,x,y,w,29,selected?13:12,White14,true,TextAnchor.MiddleCenter);
            Touch14(key,x,y,w,29);
        }
        void Journal31(){
            Head14("Quests");
            Word14(Pad16.Text(Pad16Hints.Either("{Previous} {Next} Tabs","{Wheel} {Tune} Tabs")),114,36,106,26,11,Dim14,false,TextAnchor.MiddleRight);
            if(hints74!=Pad16Hints.Stamp||routeHint74==null){
                hints74=Pad16Hints.Stamp;
                routeHint74=Pad16.Text(Pad16Hints.Either("{Activities} Set route","{Board} Set route"));
                filterHint74=Pad16.Text(Pad16Hints.Either("{Answer4} Filter","{Pin} Filter"));
                trackHint74=Pad16.Text(Pad16Hints.Either("{Select} Track","{Accept} Track"));
            }
            int tabs=JournalTabs88;
            float stride=219f/tabs;
            for(int i=0;i<tabs;i++)Chip74(i==3?-6:-1-i,tabs74[i],10+stride*i,69,stride-3,i==tab74);
            if(tab74==3){
                Slip88(i5bSheet,new Rect(18,147,200,112.5f),1);
                Word14(Events16Host.Live?.SlipTown84==true?"Hand over the slip at the gun counter.":"Order picked up",
                    18,280,200,56,14,White14,true,TextAnchor.MiddleCenter,true);
                return;
            }
            int count=JournalCount31(),f=focus14[(int)Screen14.Journal];
            if(tab74==0){Active74(count,f);return;}
            if(tab74==1){
                Chip74(-5,filterHint74,10,104,106,false);
                Word14(filters74[filter74],120,104,106,29,13,Gold,true,TextAnchor.MiddleCenter);
            }else Word14(complete74,10,104,216,29,13,Gold,true,TextAnchor.MiddleCenter);
            if(count==0){Word14(tab74==1?"No matches nearby":"Finish a quest to see it here",10,215,216,48,13,Dim14,false,TextAnchor.MiddleCenter,true);return;}
            int top=Mathf.Clamp(f-2,0,Mathf.Max(0,count-5));
            for(int k=top;k<count&&k<top+5;k++){
                int slot=k-top;
                float y=138+slot*62;
                var m=journal31[k];int i=Index47(m);
                Row14(k,y,58,k==f);
                i5bSheet.Element<Symbols31>(15,y+6,22,22).Single(m.kind,22);
                Word14(m.name,41,y+1,178,24,TitleSize74(m.name,k==f),IsQuest74(m)?Green14:White14,true,wrap:true);
                Word14(m.reward,18,y+23,125,17,11,m.Color,ellipsis:true);
                Word14(Distance74(slot,m.d2),140,y+23,78,17,11,White14,false,TextAnchor.MiddleRight);
                string time=m.kind==Kind31.Race||m.kind==Kind31.Rally?"~5 min":"~3 min";
                float best=i>=0?missions13.Best[i]:m.best74;
                int stars=i>=0?missions13.Stars[i]:m.stars74;
                if(best>0){
                    if(!times74.TryGetValue(best,out time))times74[best]=time=Missions13Minutes(best);
                }else if(i>=0)time=missions13Book.Activities[i].Steps.Length>5?"~10 min":"~5 min";
                Word14(stars>=0?"Stars":m.Category,18,y+39,65,17,11,Dim14);
                if(stars>=0)Word14(stars74[Mathf.Clamp(stars,0,3)],80,y+39,52,17,11,Gold);
                Word14(tab74==2&&best<=0?"Done":time,136,y+39,82,17,11,Dim14,false,TextAnchor.MiddleRight);
            }
            var selected=journal31[f];
            bool replay=tab74==2&&Index47(selected)>=0;
            if(selected.open){
                Chip74(f,replay?"Replay":IsQuest74(selected)?"Untrack":trackHint74,10,454,102,true);
                Chip74(-4,routeHint74,115,454,111,false);
            }else Word14("Replay unavailable",10,454,216,29,13,Dim14,false,TextAnchor.MiddleCenter);
        }
        void Active74(int count,int f){
            if(count==1){
                Word14(HasQuest74?"Tracked quest unavailable":"No quest tracked",12,190,212,54,15,White14,true,TextAnchor.MiddleCenter,true);
                Chip74(0,HasQuest74?"Untrack and find":"Find a quest",32,260,172,true);return;
            }
            var m=ActiveMark74();int giver=GiverIndex74();
            if(giver>=0)GiverFace47(giver,108);
            else if(m.giver!=null)Word14(m.giver,17,108,202,40,15,White14,true,wrap:true);
            Word14(m.name,17,150,202,36,14,Gold,true,TextAnchor.MiddleLeft,true);
            Word14(Pad16.Text(m.description),17,187,202,72,13,White14,false,TextAnchor.UpperLeft,true);
            int done=Running74?Mathf.Max(0,missions13.StepIndex):0;
            int total=Running74?missions13.Now.Steps.Length:1;
            string timer=Running74&&missions13.TimeLeft>=0?missions13Clocked:"No timer";
            if(SideRunning74){
                Side15Host.Active74(out done,out total,out var sideTime);
                timer=sideTime??"No timer";
            }
            if(step74!=done||total74!=total){step74=done;total74=total;steps74=done+" done   /   "+(total-done)+" left";}
            Word14(Hint132Event?"In progress":steps74,17,260,134,23,12,White14,true);
            if(!Hint132Event)Word14(timer,127,260,92,23,11,Dim14,false,TextAnchor.MiddleRight);
            Word14(m.reward,17,284,122,23,13,Green14,true);
            Word14(Running74&&missions13.MarkerCount==0?"Here":Distance74(6,m.d2),139,284,80,23,13,White14,false,TextAnchor.MiddleRight);
            for(int k=0;k<count;k++){
                int action=k==count-1&&!Hint132Event?3:k;
                string label=action!=3?actions74[action]:!Running74&&!SideRunning74?"Untrack":Time.unscaledTime<confirmUntil74?"Confirm give up":actions74[action];
                Chip74(k,label,12,319+42*k,212,k==f);
            }
        }
    }
}
