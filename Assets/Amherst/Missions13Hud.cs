using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using A13=Amherst.Activities;
using Object=UnityEngine.Object;

// Laid out on the 1280x720 canvas; the top right corner is left alone.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly Color missions13Shade=new Color(.018f,.03f,.044f,.88f);
        Mesh missions13Tube;
        Texture2D missions13Fall;
        Material missions13Warm;
        List<Vector2> missions13Route=new List<Vector2>();
        Vector2 missions13RouteTo;
        float missions13SaidLeft,missions13SignLeft,missions13CardLeft,missions13FadeLeft,missions13DistanceClock;
        string missions13Said1="",missions13Speaker="",missions13Heading1="",missions13SignText="";
        Voice76.Line76 waitingMission76;
        bool MissionCaption76=>missions13SaidLeft>0&&waitingMission76==null;
        // Cached so that the screen allocates only when a number changes.
        string missions13Distance="",missions13Clocked="",missions13Counted="",missions13Kicker="";
        int missions13DistanceWas=-1,missions13SecondsWas=-1,missions13CountWas=-1;
        bool missions13Aiming;
        // Offer and cards.
        string missions13OfferWho="",missions13Yes="",missions13No="";
        string missions13CardTitle="",missions13CardTime="",missions13CardMoney="",missions13Unlocks="",missions13Why="";
        int missions13CardStars;
        bool missions13DoneUp;
        readonly List<string> missions13CardLines=new List<string>(4);
        string missions13Prompt="";
        int missions13PromptFor=-1;
        string[] missions13Rows;

        void Missions13HudStart(){
            int n=missions13Book.Activities.Length;
            missions13Rows=new string[n];
            // The phone can start guidance before the full mission list ever opens.
            foreach(var a in missions13Book.Activities)missions13Rows[a.Index]=a.Texts[a.Title];
            const int Sides=24;
            var v=new Vector3[(Sides+1)*2];var uv=new Vector2[v.Length];var tri=new int[Sides*12];
            for(int i=0;i<=Sides;i++){
                float a=i*Mathf.PI*2/Sides;var p=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                v[i*2]=p;v[i*2+1]=p+Vector3.up;uv[i*2]=new Vector2(0,0);uv[i*2+1]=new Vector2(0,1);
            }
            for(int i=0;i<Sides;i++){
                int b=i*2,t=i*12;
                // Both faces, so it reads from inside too.
                int[] quad={b,b+1,b+2,b+2,b+1,b+3,b,b+2,b+1,b+2,b+3,b+1};
                quad.CopyTo(tri,t);
            }
            missions13Tube=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Activity column",vertices=v,uv=uv,triangles=tri};
            missions13Fall=new Texture2D(1,32,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<32;y++){float f=Mathf.Pow(1-y/31f,1.6f);missions13Fall.SetPixel(0,y,new Color(f,f,f,f));}
            missions13Fall.Apply();
            Material Column(Color c){
                var m=Valley.NewMaterial("UnlitAdditive");
                m.SetColor("_BaseColor",c);m.SetTexture("_BaseMap",missions13Fall);
                return m;
            }
            missions13Warm=Column(new Color(.5f,.34f,.08f));
        }
        void Missions13HudDispose(){
            if(missions13Shown)Object.Destroy(missions13Shown.gameObject);
            Object.Destroy(missions13Tube);Object.Destroy(missions13Fall);
            Object.Destroy(missions13Warm);
        }

        // ---------------------------------------------------------------- what happens
        void Missions13Said(string who,string text,float seconds){
            if(coop16ServerOn||Valley.Headless)return;
            if(missions13SaidLeft>0&&missions13Speaker==who&&missions13Said1==text)return;
            if(missions13.Now!=null&&Heard278(missions13.Now.Index)&&
                text==missions13.Now.Texts[missions13.Now.Message])return;
            bool near=who=="The machine";                  // a voice without a body, and never on the phone
#if AMHERST_TESTS
            // Host and guest each write what their own screen got, so a two-game run shows the finished words.
            if(near&&testing)Debug.Log("PROBE NOTE machine line "+(coop16Client?"(guest): ":": ")+text);
#endif
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a.here&&a.name==who&&(a.aboard||(a.at-player).sqrMagnitude<40*40))near=true;
            }
            if(missions13SaidLeft>0)Face127Stop(missions13Said1);
            missions13Speaker=who;missions13Said1=text;
            missions13SaidLeft=Mathf.Max(seconds,A13.Engine.Reading(text));
            var take=Voice76.Request76(text,Caller76(who));
            waitingMission76=take?.pending76!=null?take:null;
            if(waitingMission76!=null)Voice76.Hush76(Voice133Channel);
            else StartMissionVoice76();
            string shown=who=="Candido Vega"&&Missions13PlayerIsCandido()?"Stunt Candido":who;
            missions13Heading1=near?shown:shown+"   /   on the phone";
        }
        void StartMissionVoice76(){
            waitingMission76=null;
            missions13SaidLeft=Voice133Line(missions13Speaker,missions13Said1,missions13SaidLeft);
            voice133Duration=missions13SaidLeft;
            face127MissionPending=true;
        }
        bool Missions13Speaking(string name)=>missions13SaidLeft>0&&missions13Speaker==name;
        bool Missions13OnJob=>missions13!=null&&missions13.State!=A13.State.Idle;
        void Missions13Sign(string text){missions13SignText=text;missions13SignLeft=2.5f;}
        void Missions13Fade(){missions13FadeLeft=1.2f;}
        void Missions13GoalChanged(){
            missions13CountWas=-1;
            missions13Kicker=missions13.Now!=null?missions13.Now.Texts[missions13.Now.Title].ToUpperInvariant():"";
        }
        void Missions13ClearCard(){missions13DoneUp=false;missions13CardLines.Clear();missions13Unlocks="";missions13CardMoney="";missions13Why="";}
        void Missions13FailCard(string why){Silence278();marked278=stick278=0;missions13DoneUp=false;missions13Why=why;}
        void Missions13CardStar(string text){if(!missions13DoneUp)missions13CardLines.Add(text);}
        void Missions13DoneCard(string title,int stars,float seconds){
            missions13DoneUp=true;missions13CardLeft=14;missions13CardTitle=title;missions13CardStars=stars;
            missions13CardTime="Time   "+Missions13Minutes(seconds);missions13SignLeft=0;
        }
        void Missions13CardCash(int cash,int total){missions13CardMoney="$"+cash+" earned     /     $"+total+" from activities";}
        void Missions13CardUnlock(string word){
            missions13Unlocks=(missions13Unlocks.Length==0?"Yours now:   ":missions13Unlocks+",  ")+word.Replace('_',' ');
        }
        static string Missions13Minutes(float seconds){
            int s=Mathf.CeilToInt(seconds);
            return (s/60)+":"+(s%60).ToString("00");
        }

        // ---------------------------------------------------------------- every frame
        partial void MissionsLate(float dt){
            if(missions13==null)return;
            var e=missions13;
            // Before the town draws, and after the car has its pose for this frame.
            Missions13Cars();
            Heist29LotLate(dt);
            if(!typing&&!cleanFrame&&page==0&&!up14&&actionFrame74!=Time.frameCount&&I1Tap(Cmd.Activities))OpenQuests74();
            int job=Running74?e.Now.Index:-1;
            int step=Running74?e.StepIndex:-1;
            if(SideRunning74){Side15Host.Active74(out step,out _,out _);job=int.MaxValue;}
            if(job!=priorJob74||step!=priorStep74){
                if(job>=0)stepUntil74=Time.unscaledTime+3;
                priorJob74=job;priorStep74=step;
            }
            // Keep the channel reserved, but start sound, caption and speech
            // track together. A skip or a replacement cancels the old take.
            if(missions13SaidLeft<=0)waitingMission76=null;
            if(waitingMission76==null)missions13SaidLeft-=dt;
            else if(waitingMission76.pending76==null)StartMissionVoice76();
            if(face127MissionPending&&waitingMission76==null)Face127MissionLine();
            missions13SignLeft-=dt;missions13FadeLeft-=dt;
            if(missions13DoneUp&&!Cine132Active){missions13CardLeft-=dt;if(missions13CardLeft<=0)missions13DoneUp=false;}
            CandidoLate(dt);
            if(Cine132Active)Cine132Pose(dt);
            if(page!=0||cleanFrame)return;

            // The one place to make for.
            Vector2 goal=default;missions13Aiming=false;
            if(e.State==A13.State.Running&&e.MarkerCount>0){goal=new Vector2(e.Markers[0].X,e.Markers[0].Y);missions13Aiming=true;}
            else if(Aim46){goal=missions13Starts[Guide46];missions13Aiming=true;}
            else if(present74&&HasQuest74&&SideTask46&&!SceneBox46&&!Side15Host.Events16SideBusy){
                goal=quest74.at;missions13Aiming=true;
            }
            if(missions13Aiming)bearing74=directions31[Mathf.RoundToInt(WorldData.Heading(goal-player)*4/Mathf.PI)&7];
            missions13DistanceClock-=dt;
            if(missions13RouteDirty||missions13Aiming&&(Running74||Aim46)&&missions13Route.Count==0&&(missions13RouteTo!=goal||missions13DistanceClock<=0)){
                if(dt>0){
                    missions13RouteDirty=false;missions13Route.Clear();
                    if(missions13Aiming&&(Running74||Aim46)){missions13Route=RouteBetween(player,goal);missions13RouteTo=goal;}
                }
            }
            if(!missions13Aiming||!Running74&&!Aim46)missions13Route.Clear();
            if(missions13DistanceClock<=0)missions13DistanceClock=2;
            if(missions13Aiming){
                float d=Vector2.Distance(player,goal);
                int rounded=d<152?Mathf.RoundToInt(d*3.28084f/5):100+Mathf.RoundToInt(d/16);
                if(rounded!=missions13DistanceWas){missions13DistanceWas=rounded;missions13Distance=Distance74(5,d*d);}
            }
            if(e.TimeLeft>=0){
                int s=Mathf.CeilToInt(e.TimeLeft);
                if(s!=missions13SecondsWas){missions13SecondsWas=s;missions13Clocked=Missions13Minutes(e.TimeLeft);}
            }
            if(e.Of>0&&e.Count*100+e.Of!=missions13CountWas){missions13CountWas=e.Count*100+e.Of;missions13Counted=e.Count+" of "+e.Of;}
        }
        MaterialPropertyBlock missions13Ink;
        Shown18 missions13Shown;
        void Missions13Column(Color tint,Vector2 at,float radius,float height,float fade){
            // The column is a world mesh, outside the marker's UI layer.
            fade*=Hud.GameOpacity36;
            if(fade<=0)return;
            var foot=data.World(at,0);
            missions13Ink??=new MaterialPropertyBlock();
            missions13Ink.SetColor("_BaseColor",tint*(.27f*fade));
            if(!missions13Shown)missions13Shown=Shown18.New("Activity columns",transform);
            var view=missions13Shown.Put(missions13Tube,missions13Warm,Matrix4x4.TRS(foot,Quaternion.identity,new Vector3(radius,height,radius)),0,ShadowCastingMode.Off);
            view.receiveShadows=false;view.SetPropertyBlock(missions13Ink);
        }

        // ---------------------------------------------------------------- the screen
        void Talk132Card(float x,float top,string name,string body,string accept,string decline){
            Fill(x,top,600,254,Ink);Fill(x,top,600,3,Gold);
            Text(name,x+22,top+10,556,28,17,Mint,bold);
            Text(body,x+22,top+42,556,128,17,Milk,normal,TextAnchor.UpperLeft,true);
            Text(Pad16.Text(accept),x+22,top+178,556,30,17,Gold,bold);
            Text(Pad16.Text(decline),x+22,top+208,556,25,17,Milk,bold);
        }
        partial void MissionsHud(){
            if(missions13==null)return;
            if(InTalk36){Cine132Hud();return;}
            var e=missions13;
            Missions13SignHud();
            if(!QuestOn84&&!Missions13OnJob&&missions13Offer<0&&!missions13DoneUp&&!RaceBusy23)CandidoHud();
            float y=90;
            if(Time.unscaledTime<stepUntil74&&(Running74||SideRunning74||present74)){
                Fill(26,y-25,110,24,missions13Shade);
                Text("New step",38,y-25,95,24,13,Mint,bold);
            }
            // The phone's ride writes its pills and the friend's words along the bottom.
            float low=aboard14||sayTime14<sayLong14?H-82:H;
            if(e.State==A13.State.Running){
                Task46();
                Fill(26,y,330,104,missions13Shade);Fill(26,y,3,104,Mint);
                Text(missions13Kicker,42,y+4,306,20,12,Mint,bold);
                Text(e.GoalText,42,y+24,304,54,16,Milk,bold,TextAnchor.UpperLeft,true);
                if(e.Missing>=0)Text(e.Missing==(int)A13.Is.Foot?"Get out":"Back to the vehicle",42,y+78,200,20,14,Gold,bold);
                if(e.Of>0)Right(missions13Counted,236,y+78,108,20,14,Milk,bold);
                y+=108;
                if(missions13Aiming){Missions13Direction(y);y+=38;}
                if(e.TimeLeft>=0){
                    Fill(26,y,150,34,missions13Shade);
                    Text("TIME",38,y,50,34,12,Muted,bold);
                    Right(missions13Clocked,70,y,96,34,21,e.TimeLeft<30?Gold:Milk,bold);
                    y+=38;
                }
                if(e.Cargo>=0)y=Missions13Bar(y,Heist29Take(e.CargoName),e.Cargo,e.Cargo<.4f?Gold:Mint);
                if(e.Holding>0)y=Missions13Bar(y,Heist29Bar("Wait"),e.Holding,Mint);
                if(e.Warn>0){
                    bool turned=e.Look!=0;
                    y=Missions13Bar(y,e.WarnText,e.Warn,turned?Milk:Gold,turned);
                }
                // A row of its own: the prompt "E     Talk" is drawn only while nobody speaks.
                if(Heist29CanPay){Fill(26,y,330,30,missions13Shade);Text(Pad16.Text(Pad16Hints.Either("{Answer1}     Pay it a dollar","{Wheel} + {Look}: Pay it a dollar")),38,y,306,30,13,e.Warn>0?Gold:Milk,bold);y+=34;}
            }else if((TrackTask46&&!Side15Host.Events16SideBusy||present74&&SideTask46&&!SceneBox46&&!Side15Host.Events16SideBusy)&&missions13Aiming){
                Task46();
                Fill(26,y,330,64,missions13Shade);
                Text(present74?quest74.name:Dob46?"See Dob about the pies":missions13Rows[missions13Tracked],42,y,306,24,15,Gold,bold);
                Text(present74?quest74.description:"Talk to the giver.",42,y+24,306,40,13,Milk,bold,TextAnchor.UpperLeft,true);
                Missions13Direction(y+66);
            }
            // Checkpoints, finds and wrong tries.
            if(missions13SignLeft>0){
                float top=Time.unscaledTime<toastUntil?66:28;
                float wide=Mathf.Max(210,missions13SignText.Length*9+24),left=W*.5f-wide*.5f;
                Fill(left,top,wide,32,missions13Shade);Fill(left,top,3,32,Gold);
                Center(missions13SignText,left,top,wide,32,15,Gold,bold);
            }
            var street278=StreetCount278>0?Events16Host.Live:null;
            if(MissionCaption76||street278?.Words278!=null){
                float base278=Answers278?Top278(Count278)-40:low-56;
                Fill(W*.5f-290,base278-110,580,110,missions13Shade);
                Text(street278?.Who278??missions13Heading1,W*.5f-274,base278-106,548,22,13,Mint,bold);
                Text(street278?.Words278??missions13Said1,W*.5f-274,base278-84,548,82,17,Milk,normal,TextAnchor.UpperLeft,true);
            }
            if(Answers278)Choices278(Hud.Layer("caption36"));
            int talk=missions13Near>=0?missions13Near:-1;
            if(!QuestOn84&&!Answers278&&missions13SaidLeft<=0){
                string prompt=null;
                if(talk>=0){
                    if(missions13PromptFor!=talk){
                        missions13PromptFor=talk;var a=missions13Book.Activities[talk];
                        missions13Prompt="{Use} Talk to "+missions13Book.People[a.Giver].Name;
                    }
                    prompt=missions13Prompt;
                }else if(Missions13Listener()>=0)prompt="{Use} Talk";
                if(prompt!=null){Fill(W*.5f-170,H-104,340,34,missions13Shade);Center(Pad16.Text(prompt),W*.5f-170,H-104,340,34,16,Gold,bold);}
            }
            if(e.State==A13.State.Stopped){
                Task46();
                float x=W*.5f-290,top=Top278(2)-154;
                Fill(x,top,580,150,Ink);Fill(x,top,580,3,Gold);
                Center(e.Resumed?"Go on where you were?":"That did not work",x,top+12,580,48,30,Gold,bold);
                Text(e.Resumed?e.GoalText:missions13Why,x+28,top+62,524,76,18,Milk,normal,TextAnchor.MiddleCenter,true);
            }
            if(missions13DoneUp&&e.State==A13.State.Idle&&missions13Offer<0){
                Task46();
                float x=W*.5f-300,top=138;   // under the money label
                Fill(x,top,600,312,Ink);Fill(x,top,600,3,Gold);
                Center(missions13CardTitle,x,top+14,600,44,30,Gold,bold);
                for(int i=0;i<3;i++){
                    var p=new Vector2(W*.5f+(i-1)*44,top+84);
                    Circle(p,15,i<missions13CardStars?Gold:new Color(.2f,.27f,.3f),dot);
                }
                Center(missions13CardTime,x,top+110,600,28,18,Milk,bold);
                for(int i=0;i<missions13CardLines.Count&&i<2;i++)Center(missions13CardLines[i],x+20,top+142+i*30,560,28,16,Mint);
                Center(missions13CardMoney,x,top+210,600,30,19,Milk,bold);
                Center(missions13Unlocks,x+20,top+246,560,26,15,Muted);
                Center(Pad16.Text(Pad16Hints.Either("{Activities} All activities","{Wheel} + {Look}: Activities")),x,top+278,600,24,13,Muted,bold);
            }
            if(missions13FadeLeft>0)I4Black(Mathf.Clamp01(missions13FadeLeft));
        }
        static readonly string[] numbers278={"{Answer1}","{Answer2}","{Answer3}","{Answer4}"};
        void Choices278(ScreenLayer panel){
            int count=Count278;
            if(count==0)return;
            float x=Hud.W*.5f-290,y=Top278(count);
            bool stopped=missions13.State==A13.State.Stopped;
            string title=StreetCount278>0?Events16Host.Live.Question278:candidoAsk278?"Candido Vega":Organizer30Open?"Marge":missions13Offer>=0?missions13OfferWho:"";
            if(!stopped){
                panel.Block(x,y-32,580,32,0,Ink);
                panel.Word(title,x+14,y-32,414,32,15,Mint,"heavy",TextAnchor.MiddleLeft,true);
                panel.Word(Pad16.Text(Pad16Hints.Either("{Select}   Choose","{Accept}   Choose")),
                    x+430,y-32,134,32,15,Milk,"heavy",TextAnchor.MiddleRight);
            }
            if(StreetCount278>0)Events16Host.Live.Countdown278(panel,y);
            for(int i=0;i<count;i++){
                var row=AnswerRect278(count,i);
                bool marked=i==marked278;
                string text=stopped?(i==0?"Again":"Leave it"):missions13.Question!=null?missions13.Option(i):
                    candidoAsk278?(i==0?"Help with the carts":"Not now"):Organizer30Open?live23.Option278(i):
                    missions13Offer>=0?(i==0?missions13Yes:missions13No):Events16Host.Live.Option278(i);
                panel.Block(row.x,row.y,row.width,row.height,0,marked?Gold:missions13Shade);
                if(!Pad16.UsingPad)panel.Word(Pad16.Text(numbers278[i]),x+14,y,34,38,16,marked?Ink:Gold,"heavy");
                panel.Word(text,x+48,y,518,38,17,marked?Ink:Milk,"heavy",TextAnchor.MiddleLeft,true);
                y+=40;
            }
        }
        string bearing74;
        void Missions13Direction(float y){
            Fill(26,y,256,34,missions13Shade);
            Text(bearing74,166,y,110,34,15,Mint,bold);
            Collect31();
            if(mode31!=2){
                var kind=Kind31.Goal;
                foreach(var m in marks31)if(m.Story&&m.open&&m.active){kind=m.kind;break;}
                SeenSymbol46(kind);
                i4Layer.Element<Symbols31>(35,y+5,24,24).Single(kind,24);
            }
            Text(missions13Distance,mode31==2?42:68,y,104,34,18,Milk,bold);
        }
        static readonly Color missions13Alarm=new Color(.55f,.09f,.06f,.95f);
        float Missions13Bar(float y,string label,float value,Color c,bool alarm=false){
            Fill(26,y,330,30,alarm?missions13Alarm:missions13Shade);
            Text(label,38,y,190,30,13,Milk,bold);
            Fill(232,y+11,112,8,new Color(.2f,.27f,.3f));
            Fill(232,y+11,112*Mathf.Clamp01(value),8,c);
            return y+34;
        }

    }
}
