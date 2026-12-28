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
            Navigate(PinId);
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
                if(i!=hover31)map31.Add(m.kind,p,m.Rim?11:9,m.Alpha,0,m.active&&!m.faint,offset:Shift31(i),stack:m.count);
                if(m.kind==Kind31.Event)Events16MapDrawn++;
                SeenSymbol46(m.kind);Drawn31(0,i);
            }
            I5aShow(info31,hover31>=0);
            if(hover31>=0){
                var m=marks31[hover31];
                var p=MapPoint31(hover31);
                map31.Add(m.kind,p,12,m.Alpha,0,true,offset:Shift31(hover31),stack:m.count);
                if(titleKey31!=m.name||detailKey31!=m.description||rewardKey31!=m.reward||doneKey31!=m.done){
                    rewardKey31=m.reward;doneKey31=m.done;
                    titleKey31=m.name;detailKey31=m.description;
                    title31.text=(m.Story?m.Category+"   /   ":"")+m.name+(m.giver!=null?"   /   "+m.giver:"")+"   /   "+m.reward+(m.done?"   /   Done":"");
                    line31.text=m.description;
                }
                float w=i5aViewport.contentRect.width,h=i5aViewport.contentRect.height;
                info31.style.left=Mathf.Clamp(p.x-258,12,w-528);
                info31.style.top=Mathf.Clamp(p.y>h*.47f?p.y-92:p.y+24,117,h-(pad30Active?146:238));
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
        static int JournalRank31(in Mark31 m)=>m.objective?0:m.Story?1:2;
        static bool JournalAfter31(in Mark31 a,in Mark31 b)=>JournalRank31(a)>JournalRank31(b)||
            JournalRank31(a)==JournalRank31(b)&&a.d2>b.d2;
        int JournalCount31(){
            if(journalFrame31==Time.frameCount)return journal31.Count;
            journalFrame31=Time.frameCount;
            Collect31();
            journal31.Clear();
            foreach(var m in marks31){
                if(!m.open)continue;
                int i=journal31.Count;
                while(i>0&&JournalAfter31(journal31[i-1],m))i--;
                journal31.Insert(i,m);
            }
            return journal31.Count;
        }
        void Journal31(){
            Head14("Journal");
            int count=JournalCount31()+1;
            int f=Mathf.Clamp(focus14[(int)Screen14.Journal],0,Mathf.Max(0,count-1));
            int top=Mathf.Clamp(f-3,0,Mathf.Max(0,count-7));
            for(int i=top;i<count&&i<top+7;i++){
                int slot=i-top;
                float y=72+slot*54;
                Row14(i,y,49,i==f);
                if(i==0){
                    Word14("Sightseeing",46,y+4,169,21,13,White14,true);
                    Word14(chapter<tour.Length?data.stops[tour[chapter]].name:"All trips complete",46,y+25,169,18,11.5f,Dim14);
                    continue;
                }
                var m=journal31[i-1];
                SeenSymbol46(m.kind);
                i5bSheet.Element<Symbols31>(17,y+12,24,24).Single(m.kind,24);
                Word14(m.name,46,y+4,169,21,m.name.Length>24?11.5f:13,White14,true,ellipsis:true);
                int d=Mathf.RoundToInt(Mathf.Sqrt(m.d2));
                if(metres31[slot]!=d){metres31[slot]=d;distances31[slot]=DistanceText(d);}
                Word14(m.yard?m.description:m.Category,46,y+25,78,18,11.5f,m.Color);
                Word14(distances31[slot],128,y+25,85,18,11.5f,Dim14,false,TextAnchor.MiddleRight);
            }
            if(promptVersion31!=Pad16Hints.Stamp||prompt31==null){
                promptVersion31=Pad16Hints.Stamp;prompt31=Pad16.Text(Pad16Hints.Either("{Select}   Set route","{Accept}   Set route"));
            }
            if(count>0)Word14(prompt31,
                12,454,212,27,13,Green14,true,TextAnchor.MiddleCenter);
        }
    }
}
