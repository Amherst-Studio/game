using UnityEngine;
using UiButton74=UnityEngine.UIElements.Button;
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
        static int Count(int mask){
            int n=0;for(;mask>0;mask>>=1)n+=mask&1;return n;
        }
        Label i5aClose,i5aObjective,i5aCopy,i5aTotals;
        string i5aSkips;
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
            i5aSkips="PUFFER’S POND     /     "+Pad16Hints.Either("{Stones} on the sand","Stones on the {Wheel} wheel")+"     /     "+goal+"       South "+RecordAt(skipRecords,0)+"       North "+RecordAt(skipRecords,1);
            var sightseeing=I2Bind("show-map",()=>{Sightseeing46();page=0;});
            sightseeing.text="Sightseeing";
            sightseeing.Focus();
            I2Bind("roam",()=>{tourOff46=true;Navigate(-1);page=0;});
            I2Bind("town",I4Back).text=fromPause74?"Back to pause":"Back to town";
        }
        void I5aJournalUpdate(){
            for(int i=0;i<chapters.Length;i++){
                var row=i5aTrips[i];
                row.EnableInClassList("current",Act==i);
                I5aText((Label)row[2],Act>i?"DONE":Act==i?"NOW":"");
            }
            I5aText(i5aClose,Pad16.Text(Pad16Hints.Either("{Pause} BACK","{Close} BACK")));
            I5aText(i5aObjective,Pad16.Text(Objective()));
            string copy=chapter==0&&walking&&AtBeach?
                Pad16Hints.Either("Frame the pond and press {Postcard} to keep a postcard.","Frame the pond and use Postcard on the {Wheel} wheel to keep a postcard.")+" Skipping stones is optional. Your postcard unlocks School days.":
                chapter==0?"Head north to State Street. Park near the Puffer’s Pond sign. Walk to the water, then "+Pad16Hints.Either("press {Postcard} to keep a postcard.","use Postcard on the {Wheel} wheel to keep a postcard."):chapter==tour.Length?
                "Try a photo tour. Take a picture within 100 m of every stop. Your postcards are in Pictures / Amherst.":data.stops[tour[chapter]].note;
            I5aText(i5aCopy,Pad16.Text(copy));
            I5aText(i2Root.Q<Label>("skips"),Pad16.Text(i5aSkips));
            I5aText(i5aTotals,$"{Count(visited)} / 16    PLACES VISITED       {Count(photos)} / 16    PLACES PHOTOGRAPHED");
        }
        internal const int Options74=74;
        bool fromOptions74,fromPause74,fromQuest74,fromPhoneMap74;
        string lastPause74,lastOption74;
        int settingsStamp74=-1;
        static string MenuHint74()=>Pad16.Text(Pad16Hints.Either("{Select} Choose    {Pause} Back","{Click} Choose    {Close} Back    {Menu} Resume"));
        void OptionsOpen74(){
            fromOptions74=true;settingsStamp74=-1;
            PlayPause(default);
            I2Bind("sound74",()=>page=Talk132Page);
            i2Root.Q("sound74").parent.Query<Label>(className:"explain74").ToList()[1].text="Adjust game audio, voice chat and your microphone.";
            I2Bind("input74",()=>page=Pad16.On?I4PadPage:I4KeysPage);
            I2Bind("friends74",Coop16Open);
            I2Bind("gore80",()=>SetGore80((gore80+1)%3));
            I2Bind("game74",()=>{mode31=(mode31+1)%3;U4Save.Set(Mode31,mode31.ToString());settingsStamp74=-1;});
            I2Bind("return74",I4Back);
            float resetUntil74=-1;
            I2Bind("reset74",()=>{
                if(Time.unscaledTime>resetUntil74){resetUntil74=Time.unscaledTime+4;i2Root.Q<Label>("note74").text="Press again within four seconds to reset all settings and bindings.";return;}
                resetUntil74=-1;
                SetGore80(0);Talk132Reset();mute=silent14=false;mode31=0;U4Save.Set(Mode31,"0");
                if(Pad16.On){
                    var p=Pad16.Host;
                    p.mouse132Speed=1;p.mouse132Invert=false;
                    p.pad16Dead=.18f;p.pad16Curve=1.35f;p.pad16LookX=2.4f;p.pad16LookY=1.8f;
                    p.pad16Invert=p.pad16Southpaw=p.pad20ShiftForMe=false;p.pad16Rumble=true;p.Pad16Save();
                }
                Actions.Standard();
                if(I2GraphicsAvailable){Gfx15Preset(gfx15,Gfx15Guess());gfx15.upscaler="";Gfx15Apply();Gfx15Store();}
                settingsStamp74=-1;
                i2Root.Q<Label>("note74").text="Standard settings restored.";
            });
            var picture=i2Root.Q<UiButton74>("graphics-link");
            picture.text="Picture";
            (i2Root.Q<UiButton74>(lastOption74??(I2GraphicsAvailable?"graphics-link":"sound74"))??picture).Focus();
            i2Root.RegisterCallback<FocusInEvent>(ev=>{
                if(ev.target is UiButton74 b&&b.name!="return74"&&b.name!="reset74")lastOption74=b.name;
            });
        }
        void OptionsUpdate74(){
            if(settingsStamp74==Pad16Hints.Stamp)return;
            settingsStamp74=Pad16Hints.Stamp;
            i2Root.Q<Label>("help74").text=MenuHint74();
            i2Root.Q<UiButton74>("sound74").text="Sound and voice";
            i2Root.Q<UiButton74>("gore80").text="Gore   /   "+(gore80==0?"Full":gore80==1?"Blood only":"Off");
            i2Root.Q<UiButton74>("game74").text="Game   /   "+modes31[mode31];
        }
        void PauseMenu(){
            fromOptions74=fromPause74=false;
            i4PauseDevice=-1;
            i4PauseKeys=new[]{"{Forward} {Left} {ReverseDrop} {Right}   /   {Up} {Previous} {Down} {Next}","{JumpBrake}   /   {Run}","{EnterExit}   /   {Guided}   /   {Knife}","Mouse   /   {Fire}   /   {Aim}",
                "{Map}   /   {Journal}   /   {Activities}","{Postcard}   /   {Camera}","{Recover}   /   {TimeOfDay}   /   {Weather}",live14?"{Phone}   /   {Mute}   /   {Stats}":"{Mute}   /   {Stats}","{Inspect}   /   {Traveler}   /   {SwapCar}   /   {Paint}"};
            i4KeyDoes=new[]{"Drive or walk","Brake or jump / run","Get in or out / guided ride / knife","Look around / fire or punch / aim","Map / sightseeing / quests","Save postcard / switch camera","Return to road / time / weather",live14?"Phone / sound / performance display":"Sound / performance display","Inspect / switch / car / paint"};
            var shortcuts=i2Root.Q("shortcuts");
            foreach(string word in i4KeyDoes){
                var row=new VisualElement();
                row.AddToClassList("shortcut");
                var key=new Label();
                key.AddToClassList("key");
                row.Add(key);
                row.Add(new Label(word));
                shortcuts.Add(row);
            }
            i2Root.Q<Label>("sources").text="© OpenStreetMap contributors   /   ODbL     •     Elevation USGS 3DEP     •     Sky and materials Poly Haven";
            i2Root.Q<Label>("models").text="People   Microsoft Rocketbox     •     Cars   vicent091036, Eric Chadwick and vinish.dev    /    CC BY 4.0\nVoices and sound effects made with ElevenLabs (elevenlabs.io)";
            I2Bind("journal",()=>{fromPause74=true;page=2;});
            I2Bind("quit",()=>{Save();Application.Quit();});
            var coop=I2Bind("coop-link",()=>Coop16Open());
            coop.text=coop16On?"PLAYERS":"PLAY TOGETHER";
            coop.EnableInClassList("primary",coop16On);
            bool active=valleyOn&&On(Valley.Sys.Missions)&&missions13!=null&&missions13.State!=Amherst.Activities.State.Idle;
            I2Bind("leave",()=>{if(!Coop16Ask(C16Quit,0)){missions13.Quit();Missions13Drain();}page=0;},active);
            I2Bind("controls",()=>page=I4PadPage,Pad16.On);
            I2Bind("opening",OpeningAgain,OpeningFree);
            Echo17Pause();
            I2Bind("map74",()=>{fromPause74=true;OpenMap();});
            I2Bind("quests74",()=>{fromPause74=CanHold14;OpenQuests74();},live14);
            I2Bind("save74",()=>{Save();i2Root.Q<UnityEngine.UIElements.Button>("save74").text="Saved";});
            I2Bind("options74",()=>page=Options74);
            var resume=I2Bind("resume",()=>page=0);
            var previous=lastPause74==null?null:i2Root.Q<UiButton74>(lastPause74);
            (previous==null||previous.style.display==DisplayStyle.None?resume:previous).Focus();
            i2Root.RegisterCallback<FocusInEvent>(ev=>{
                if(ev.target is UiButton74 b&&b.name!="quit"&&b.name!="leave")lastPause74=b.name;
            });
        }
    }
}
