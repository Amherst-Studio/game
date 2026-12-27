using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int selection;
        Vector2 mapCenter;
        float zoom,tripLength;
        List<Vector2> preview;
        void OpenMap(){
            page=1;CloseSearch();previewPin=pin;Select(target>=0?target:SuggestedStop(),true);
        }
        void Select(int id,bool fit){
            selection=id;preview=data.Route(player,id==PinId?previewPin:data.stops[id],floor);tripLength=Length(preview,player);
            if(!fit)return;
            var low=player;var high=player;
            foreach(var p in preview){low=Vector2.Min(low,p);high=Vector2.Max(high,p);}
            mapCenter=(low+high)*.5f;
            zoom=Mathf.Clamp(Mathf.Min(720/(high.x-low.x+580),450/(high.y-low.y+580)),.019f,.39f);
        }
        void DrawMap(){
            Fill(0,0,W,H,Ink);
            var region=new Rect(383,0,W-383,H);
            var e=Event.current;
            if(region.Contains(e.mousePosition)){
                if(e.type==EventType.MouseDown&&e.button==1){
                    previewPin=data.Pin(mapCenter+(e.mousePosition-region.center)/zoom,"Custom stop");
                    Select(PinId,false);CloseSearch();e.Use();
                }
                if(e.type==EventType.ScrollWheel){
                    float old=zoom;
                    zoom=Mathf.Clamp(zoom*Mathf.Pow(1.11f,-e.delta.y),.019f,1.25f);
                    mapCenter+=(e.mousePosition-region.center)*(1/old-1/zoom);e.Use();
                }
                if(e.type==EventType.MouseDrag){mapCenter-=e.delta/zoom;e.Use();}
                mapCenter.x=Mathf.Clamp(mapCenter.x,-10600,21200);mapCenter.y=Mathf.Clamp(mapCenter.y,-9200,13600);
            }
            Chart(region,mapCenter,zoom,preview,0,false);Pad16.Map(this);
            Fill(0,0,383,H,Ink);
            Text("Places",28,10,260,72,52,Gold,script);
            Right(Pad16.Text("M   CLOSE"),230,34,123,25,14,Muted,bold);
            float step=(H-153)/16;
            for(int i=0;i<data.stops.Length&&query.Length==0;i++){
                var r=new Rect(18,114+step*i,347,step-2);
                bool chosen=selection==i;
                if(chosen||r.Contains(e.mousePosition))Fill(r.x,r.y,r.width,r.height,chosen?Gold:Glass);
                Text((i+1).ToString("00"),31,r.y,35,r.height,15,chosen?Ink:Muted,bold);
                Text(data.stops[i].name,73,r.y,260,r.height,19,chosen?Ink:Milk,chosen?bold:normal);
                if((visited&(1<<i))!=0)Circle(new Vector2(346,r.center.y),4,chosen?Ink:Mint,dot);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)||Pad16.Press(data.stops[i].name,r))Select(i,true);
            }
            SearchBox();
            Text("© OpenStreetMap contributors  ·  ODbL",28,H-39,345,30,13,Muted);
            if(Button("−",new Rect(W-131,22,44,42)))zoom=Mathf.Max(.019f,zoom/1.45f);
            if(Button("+",new Rect(W-79,22,44,42)))zoom=Mathf.Min(1.25f,zoom*1.45f);
            if(Button("FIT ROUTE",new Rect(W-267,22,128,42)))Select(selection,true);
            Fill(414,22,422,42,Glass);Center(Pad16.Text("Drag to pan    /    Scroll to zoom    /    Right-click to pin"),414,22,422,42,16,Milk);
            var s=selection==PinId?previewPin:data.stops[selection];
            float left=414,top=H-166,width=W-left-32;
            Fill(left,top,width,136,Ink);
            Text(s.area.ToUpperInvariant()+"    /    "+DistanceText(tripLength),left+22,top+9,width-387,28,15,Mint,bold);
            Text(s.name,left+22,top+30,width-387,44,s.name.Length>31?21:29,Milk,bold);
            Text(Pad16.Text(s.note),left+22,top+70,width-393,57,17,Muted,normal,TextAnchor.MiddleLeft,true);
            if(Button("SET ROUTE",new Rect(W-380,top+20,154,43),true)){pin=previewPin;Navigate(selection);page=0;}
            if(Button("GO THERE",new Rect(W-215,top+20,160,43))){pin=previewPin;Jump(selection);Save();}
            if(Button("GUIDED RIDE",new Rect(W-380,top+73,325,42))){
                if(walking){player=parked;heading=parkedHeading;walking=false;town.Stream(player,true);}
                pin=previewPin;Navigate(selection);GuidedRide();page=0;
            }
        }
        static int Count(int mask){
            int n=0;for(;mask>0;mask>>=1)n+=mask&1;return n;
        }
        Label i5aClose,i5aObjective,i5aCopy,i5aTotals;
        VisualElement i5aTrips;
        void Journal(){
            i5aTrips=i2Root.Q("trips");
            for(int i=0;i<chapters.Length;i++){
                var row=new VisualElement();
                row.AddToClassList("trip");
                row.Add(new Label((i+1).ToString("00")));
                row.Add(new Label(chapters[i]));
                row.Add(new Label());
                row[0].AddToClassList("number");
                row[1].AddToClassList("chapter");
                row[2].AddToClassList("progress");
                i5aTrips.Add(row);
            }
            i5aClose=i2Root.Q<Label>("close");
            i5aObjective=i2Root.Q<Label>("objective");
            i5aCopy=i2Root.Q<Label>("copy");
            i5aTotals=i2Root.Q<Label>("totals");
            ReadSkips();
            string goal=BothBeaches?"Both beaches done":RecordAt(skipRecords,0)>=5?"Skip 5 at North Beach":
                RecordAt(skipRecords,1)>=5?"Skip 5 at South Beach":"Skip 5 at both beaches";
            i2Root.Q<Label>("skips").text="PUFFER’S POND     /     U on the sand     /     "+goal+"       South "+RecordAt(skipRecords,0)+"       North "+RecordAt(skipRecords,1);
            I2Bind("show-map",()=>{
                page=1;Select(chapter<tour.Length?tour[chapter]:SuggestedStop(),true);
            }).Focus();
            I2Bind("roam",()=>{Navigate(-1);page=0;});
            I2Bind("town",()=>page=0);
        }
        void I5aJournalUpdate(){
            for(int i=0;i<chapters.Length;i++){
                var row=i5aTrips[i];
                row.EnableInClassList("current",Act==i);
                I5aText((Label)row[2],Act>i?"DONE":Act==i?"NOW":"");
            }
            I5aText(i5aClose,Pad16.Text("J    CLOSE"));
            I5aText(i5aObjective,Pad16.Text(Objective()));
            string copy=chapter==0&&walking&&AtBeach?
                "Frame the pond and press P to keep a postcard. Skipping stones is optional. Your postcard unlocks School days.":
                chapter==0?"Head north to State Street. Park near the Puffer’s Pond sign. Walk to the water, then press P to keep a postcard.":chapter==tour.Length?
                "Try a photo tour. Take a picture within 100 m of every stop. Your postcards are in Pictures / Amherst.":data.stops[tour[chapter]].note;
            I5aText(i5aCopy,Pad16.Text(copy));
            I5aText(i5aTotals,$"{Count(visited)} / 16    PLACES VISITED       {Count(photos)} / 16    PLACES PHOTOGRAPHED");
        }
        void PauseMenu(){
            var keys=new[]{"W A S D   /   ARROWS","SPACE   /   SHIFT","F   /   G","DRAG   /   Q E","M   /   J","P   /   C","R   /   T   /   Y",live14?"O   /   V   /   F3":"V   /   F3","TAB   /   N   /   B   /   K"};
            var labels=new[]{"Drive or walk","Brake or jump / run","Get in or out / toggle guided ride","Look around / turn on foot / E horn","Map / journal","Save postcard / switch camera","Return to road / time / weather",live14?"Phone / sound / performance display":"Sound / performance display","Inspect / traveler / car / paint"};
            var shortcuts=i2Root.Q("shortcuts");
            for(int i=0;i<keys.Length;i++){
                var row=new VisualElement();
                row.AddToClassList("shortcut");
                var key=new Label(Pad16Hints.KeyboardText(keys[i]));
                key.AddToClassList("key");
                row.Add(key);
                row.Add(new Label(labels[i]));
                shortcuts.Add(row);
            }
            i2Root.Q<Label>("sources").text="© OpenStreetMap contributors   /   ODbL     •     Elevation USGS 3DEP     •     Sky and materials Poly Haven";
            i2Root.Q<Label>("models").text="People   Microsoft Rocketbox     •     Cars   vicent091036, Eric Chadwick and vinish.dev    /    CC BY 4.0";
            I2Bind("journal",()=>page=2);
            I2Bind("quit",()=>{Save();Application.Quit();});
            var coop=I2Bind("coop-link",()=>Coop16Open(),!Valley.Off("coop"));
            coop.text=coop16On?"PLAYERS":"PLAY TOGETHER";
            coop.EnableInClassList("primary",coop16On);
            bool active=valleyOn&&On(Valley.Sys.Missions)&&missions13!=null&&missions13.State!=Amherst.Activities.State.Idle;
            I2Bind("leave",()=>{missions13.Quit();Missions13Drain();page=0;},active);
            I2Bind("controls",()=>Pad16.Host.pad16Settings=true,Pad16.On);
            PlayPause(default);
            I2Bind("resume",()=>page=0).Focus();
        }
    }
}
