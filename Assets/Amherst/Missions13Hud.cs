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
        int route126Place=-1,route126Actor=-1;
        float missions13SaidLeft,missions13SignLeft,missions13CardLeft,missions13FadeLeft,missions13DistanceClock;
        string missions13Said1="",missions13Speaker="",missions13Heading1="",missions13SignText="";
        // Cached so that the screen allocates only when a number changes.
        string missions13Distance="",missions13Clocked="",missions13Counted="",missions13Kicker="";
        int missions13DistanceWas=-1,missions13SecondsWas=-1,missions13CountWas=-1;
        bool missions13Aiming;
        // Offer and cards.
        string missions13OfferBody="",missions13OfferWho="",missions13Yes="",missions13No="";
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
            Cine132Remember(who,text);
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
            if(cine132Line!=null){
                Face127Stop(cine132Line);
                cine132Line=null;cine132LineLeft=0;
            }
            missions13Speaker=who;missions13Said1=text;
            missions13SaidLeft=Voice133Line(who,text,Mathf.Max(seconds,A13.Engine.Reading(text)));
            voice133Duration=missions13SaidLeft;
            face127MissionPending=!Valley.Headless&&!coop16ServerOn;
            string shown=who=="Candido Vega"&&Missions13PlayerIsCandido()?"Stunt Candido":who;
            missions13Heading1=near?shown:shown+"   /   on the phone";
        }
        bool Missions13Speaking(string name)=>missions13SaidLeft>0&&missions13Speaker==name;
        bool Missions13OnJob=>missions13!=null&&missions13.State!=A13.State.Idle;
        void Missions13Sign(string text){missions13SignText=text;missions13SignLeft=2.5f;}
        void Missions13Fade(){missions13FadeLeft=1.2f;}
        void Missions13OfferText(string body,string who,string yes,string no){
            Voice133Line(who,body,0);
            missions13OfferBody=body;missions13OfferWho=who;missions13Yes=Pad16Hints.Either("{Answer1} ","{Wheel} + {Look}: Answer 1      ")+yes;missions13No=Pad16Hints.Either("{Answer2} ","{Wheel} + {Look}: Answer 2      ")+no;
        }
        void Missions13GoalChanged(){
            missions13CountWas=-1;
            missions13Kicker=missions13.Now!=null?missions13.Now.Texts[missions13.Now.Title].ToUpperInvariant():"";
        }
        void Missions13ClearCard(){missions13DoneUp=false;missions13CardLines.Clear();missions13Unlocks="";missions13CardMoney="";missions13Why="";}
        void Missions13FailCard(string why){missions13DoneUp=false;missions13Why=why;}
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
            missions13SaidLeft-=dt;missions13SignLeft-=dt;missions13FadeLeft-=dt;
            if(face127MissionPending)Face127MissionLine();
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
            bool route=missions13Aiming&&(Running74||Aim46);
            int place=route&&Running74?e.Markers[0].Place:-1;
            int actor=route&&Running74?e.Markers[0].Actor:-1;
            missions13DistanceClock-=dt;
            // Change stops at once without rerouting for every step an actor takes.
            bool changed=place!=route126Place||actor!=route126Actor||actor<0&&goal!=missions13RouteTo;
            if(!route){
                missions13Route.Clear();missions13RouteDirty=true;
            }else if(dt>0&&(missions13RouteDirty||changed||missions13DistanceClock<=0&&
                (missions13Route.Count==0||(goal-missions13RouteTo).sqrMagnitude>=20*20))){
                missions13RouteDirty=false;missions13DistanceClock=2;
                route126Place=place;route126Actor=actor;missions13RouteTo=goal;
                missions13Route=RouteBetween(player,goal);
            }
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
            if(Cine132Active){Cine132Hud();return;}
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
                if(e.Missing>=0)Text(Pad16.Text(Hint132Travel()),42,y+78,e.Of>0?194:304,20,14,Gold,bold);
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
            if(InTalk36){
                var caption=Hud.Layer("caption36");
                caption.Word(introShotHeading,W*.5f-400,H-128,800,26,16,Mint,"heavy",TextAnchor.MiddleCenter);
                caption.Word(missions13Said1,W*.5f-400,H-100,800,88,24,Milk,"heavy",TextAnchor.UpperCenter,true);
            }else if(missions13SaidLeft>0&&missions13Offer<0){
                Fill(W*.5f-290,low-150,580,92,missions13Shade);
                Text(missions13Heading1,W*.5f-274,low-146,548,22,13,Mint,bold);
                Text(missions13Said1,W*.5f-274,low-124,548,62,17,Milk,normal,TextAnchor.UpperLeft,true);
            }
            var question=e.Question;
            if(e.State==A13.State.Running&&question!=null){
                int n=question.Options.Length;
                float top=low-154-n*34;
                for(int i=0;i<n;i++){
                    Fill(W*.5f-290,top+i*34,580,31,missions13Shade);
                    float inset=Pad16.UsingPad?76:32;
                    Text(Pad16.Text(missions13Numbers[i&3]),W*.5f-276,top+i*34,inset,31,17,Gold,bold);
                    Text(e.Option(i),W*.5f-276+inset,top+i*34,556-inset,31,16,Milk,bold);
                }
            }
            int talk=missions13Near>=0?missions13Near:-1;
            if(!QuestOn84&&e.State!=A13.State.Stopped&&missions13Offer<0&&question==null&&missions13SaidLeft<=0){
                string prompt=null;
                if(talk>=0){
                    if(missions13PromptFor!=talk){
                        missions13PromptFor=talk;var a=missions13Book.Activities[talk];
                        missions13Prompt="{Use} Talk to "+missions13Book.People[a.Giver].Name;
                    }
                    prompt=missions13Prompt;
                }else if(e.State==A13.State.Running)prompt=Hint132Step();
                if(prompt!=null){Fill(W*.5f-170,H-104,340,34,missions13Shade);Center(Pad16.Text(prompt),W*.5f-170,H-104,340,34,16,Gold,bold);}
            }
            if(missions13Offer>=0&&e.State==A13.State.Idle){
                Task46();
                float x=W*.5f-300,top=low-312;
                Talk132Card(x,top,missions13OfferWho,missions13OfferBody,missions13Yes,missions13No);
                if(missions13Book.Activities[missions13Offer].OfferPlace<0)
                    Text("Later? Find this call in Messages or Jobs.",x+22,top+231,556,21,14,Mint,normal);
            }
            if(e.State==A13.State.Stopped){
                Task46();
                float x=W*.5f-280,top=200;
                Fill(x,top,560,230,Ink);Fill(x,top,560,3,Gold);
                Center(e.Resumed?"Go on where you were?":"That did not work",x,top+14,560,48,32,Gold,bold);
                Text(e.Resumed?e.GoalText:missions13Why,x+28,top+72,504,76,18,Milk,normal,TextAnchor.MiddleCenter,true);
                Fill(x+12,top+166,264,44,Gold);Center(Pad16.Text(Pad16Hints.Either("{Answer1} Again","{Wheel} + {Look}: Answer 1    Again")),x+12,top+166,264,44,16,Ink,bold);
                Fill(x+284,top+166,264,44,new Color(.16f,.232f,.26f));Center(Pad16.Text(Pad16Hints.Either("{Answer2} Leave it","{Wheel} + {Look}: Answer 2    Leave it")),x+284,top+166,264,44,16,Milk,bold);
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
        static readonly string[] missions13Numbers={
            Pad16Hints.Either("{Answer1}","{Wheel} + {Look} 1"),Pad16Hints.Either("{Answer2}","{Wheel} + {Look} 2"),
            Pad16Hints.Either("{Answer3}","{Wheel} + {Look} 3"),Pad16Hints.Either("{Answer4}","{Wheel} + {Look} 4")
        };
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
