using UnityEngine;

// The rally's HUD on the 1280x720 canvas: the card, the lights, the clock and splits, pace notes, Marge, the
// result and the fade. Words are built when they change, not every frame.
namespace Amherst
{
    public sealed class Rally21Hud
    {
        static readonly Color Ink=new Color(.045f,.092f,.136f,.95f),Shade=new Color(.018f,.03f,.044f,.84f),
            Milk=new Color(1,.956f,.838f),Gold=new Color(1,.745f,.234f),Mint=new Color(.34f,.906f,.814f),
            Mute=new Color(.68f,.765f,.77f),Red=new Color(1,.33f,.27f),Green=new Color(.36f,.92f,.42f);
        readonly Homecoming g;readonly Rally21Event e;
        readonly GUIStyle style=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset()};
        readonly Font normal,bold;
        readonly Texture2D[] corners=new Texture2D[12];
        readonly Texture2D[] signs=new Texture2D[10];  // hairpin L R, square L R, crest, jump, mud, narrow
        float width=1280,height=720;

        // the card
        int cardStamp=-1;
        string title="",about="",facts="",times="",best="",car="",mode="",sky="",keys="",start="",busyKeys="";
        // the run
        int clockStamp=-1,penaltyStamp=-1,gapStamp=int.MinValue,damageStamp=-1;
        string clock="",tenth="",penalty="",gap="",splitName="",damage="",offer="";
        bool offerWas;int secondStamp=-1;
        static readonly string[] Tenths={".0",".1",".2",".3",".4",".5",".6",".7",".8",".9"};
        // the result
        int resultStamp=-1;
        readonly string[] result=new string[9];

        public Rally21Hud(Homecoming game,Rally21Event owner){
            g=game;e=owner;
            normal=Resources.Load<Font>("barlow600");
            bold=Resources.Load<Font>("barlow800");
        }

        public void Drop(){
            foreach(var t in corners)if(t)Object.Destroy(t);
            foreach(var t in signs)if(t)Object.Destroy(t);
        }

        public Texture2D Picture(in Rally21Note n){
            if(n.icon==Rally21Icon.Corner){
                int i=(n.grade-1)*2+(n.side>0?1:0);
                return corners[i]?corners[i]:corners[i]=Rally21Notes.Picture(n.icon,n.grade,n.side);
            }
            int k=n.icon==Rally21Icon.Hairpin?(n.side>0?1:0):n.icon==Rally21Icon.Square?(n.side>0?3:2):(int)n.icon+1;
            return signs[k]?signs[k]:signs[k]=Rally21Notes.Picture(n.icon,1,n.side);
        }

        public static string Time(float seconds){
            int cs=Mathf.Max(0,Mathf.RoundToInt(seconds*100));
            return (cs/6000)+":"+(cs/100%60).ToString("00")+"."+(cs%100).ToString("00");
        }

        public void Draw(){
            if(g.Clean21||Valley.Page!=0||Event.current.type!=EventType.Repaint)return;
            if(e.Now==Rally21Event.State.Idle&&e.Fade<=0)return;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            width=Screen.width/scale;height=Screen.height/scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(e.Stage>=0)switch(e.Now){
                case Rally21Event.State.Card:Card();break;
                case Rally21Event.State.Count:
                case Rally21Event.State.Run:Run();break;
                case Rally21Event.State.Results:if(e.Ended.Length==0)Result();break;
            }
            if(e.Fade>0)Fill(0,0,width,height,new Color(0,0,0,e.Fade));
            GUI.matrix=keep;
        }

        void Card(){
            var s=Rally21.Stages[e.Stage];var r=e.Records[e.Stage];
            if(cardStamp!=e.CardStamp){
                cardStamp=e.CardStamp;
                bool mud=false,gravel=false;
                foreach(var part in s.sections){mud|=part.soil==Rally21Soil.Mud;gravel|=part.soil==Rally21Soil.Gravel;}
                title=s.name.ToUpperInvariant()+" STAGE";
                about=s.about;
                int weather=e.Sky==1?2:s.weather;float hour=e.Sky==2?23:s.hour;
                facts=((s.finish-s.start)/1000).ToString("0.0")+" km    "+(mud&&gravel?"gravel and mud":mud?"mud":"gravel")
                    +"    "+(weather==2?"rain":weather==0?"clear":weather==1?"cloudy":"overcast")+", "+((int)hour)+":"+((int)(hour*60)%60).ToString("00");
                times="Three stars "+Time(s.gold)+"    two "+Time(s.silver)+"    one "+Time(s.bronze);
                best=r.best>0?"Best "+Time(r.best)+"    "+r.stars+" of 3 stars":"No time yet";
                car=e.Choice==0?"Car:  your own, "+g.Ride21:"Car:  "+Rally21.Cars[e.Choice-1].name+" on loan  ("+Rally21.Cars[e.Choice-1].about.ToLowerInvariant()+")";
                mode=e.Versus?"Mode:  against three rivals (their times)":"Mode:  against the clock";
                sky=e.First?"Conditions:  set for a first run":"Conditions:  "+Rally21Event.Skies[e.Sky].ToLowerInvariant();
                keys=Actions.Label(Cmd.SignalLeft,",")+" car      "+Actions.Label(Cmd.SignalRight,".")+" mode"+(e.First?"":"      "+Actions.Label(Cmd.Lights,"L")+" conditions");
                start=Actions.Label(Cmd.Interact,"E")+"   Start";
                if(Pad16.UsingPad){keys="D-pad left car      right mode"+(e.First?"":"      X conditions");start="Left stick click   Start";}
            }
            // On the right, so that the car and the start stay in view.
            float x=width-546,y=height*.5f-180;
            Fill(x,y,520,300,Ink);Fill(x,y,520,3,Rally21Event.Orange);
            Text(title,x+24,y+12,472,30,23,Gold,bold);
            Text(about,x+24,y+44,472,22,15,Mute,normal);
            Text(facts,x+24,y+72,472,22,16,Milk,bold);
            Text(times,x+24,y+98,472,22,14,Milk,normal);
            Text(best,x+24,y+122,472,22,14,Mint,normal);
            Fill(x+24,y+152,472,1,Mute);
            Text(car,x+24,y+160,472,24,16,Milk,bold);
            Text(mode,x+24,y+186,472,24,16,Milk,bold);
            Text(sky,x+24,y+212,472,24,16,e.First?Mute:Milk,bold);
            Text(keys,x+24,y+242,472,20,13,Mute,normal);
            Text(start,x+24,y+264,472,28,19,Gold,bold);
        }

        void Run(){
            // the clock
            int stamp=Mathf.FloorToInt(Rally21.Clock*10);
            if(stamp!=clockStamp){
                clockStamp=stamp;tenth=Tenths[stamp%10];
                if(stamp/10!=secondStamp){secondStamp=stamp/10;clock=(secondStamp/60)+":"+(secondStamp%60).ToString("00");}
            }
            int p=Mathf.RoundToInt(e.Penalties);
            if(p!=penaltyStamp){penaltyStamp=p;penalty=p>0?"+"+p+" s":"";}
            float x=width*.5f;
            Fill(x-90,14,180,46,Shade);
            Text(clock,x-90,14,110,46,30,Milk,bold,TextAnchor.MiddleRight);
            Text(tenth,x+20,14,50,46,30,Milk,bold);
            if(p>0){Fill(x+92,14,74,46,Shade);Text(penalty,x+92,14,74,46,18,Red,bold,TextAnchor.MiddleCenter);}
            if(e.SplitShown>0&&e.Gate>0){
                int g2=e.HasGap?Mathf.RoundToInt(e.Gap*100):int.MaxValue;
                int key=g2==int.MaxValue?g2-e.Gate:g2*16+e.Gate*4+e.Place;
                if(key!=gapStamp){
                    gapStamp=key;
                    splitName=(e.Gate==1?"Split 1   ":"Split 2   ")+Time(e.Split[e.Gate-1])+(e.Versus?"   "+Ordinal(e.Place):"");
                    gap=!e.HasGap?"":(e.Gap<=0?"-":"+")+Mathf.Abs(e.Gap).ToString("0.00");
                }
                Text(splitName,x-200,62,400,22,15,Milk,normal,TextAnchor.MiddleCenter);
                if(e.HasGap)Text(gap,x-100,82,200,30,24,e.Gap<=0?Green:Red,bold,TextAnchor.MiddleCenter);
            }
            // pace note
            var notes=e.Notes[e.Stage];
            if(e.Shown>=0){
                var n=notes[e.Shown];
                Fill(x-230,116,460,78,Shade);
                Icon(in n,x-222,123);
                int second=e.Shown+1;
                bool pair=n.covers>1&&second<notes.Length;
                if(pair){var m=notes[second];Icon(in m,x-152,123);}
                Text(n.call,x-(pair?80:150),118,pair?306:376,74,21,Milk,bold,TextAnchor.MiddleLeft,true);
                // what has been called since, so that no call waits for the one on screen
                int after=e.Shown+Mathf.Max(1,n.covers);
                if(after<e.Called&&after<notes.Length){
                    Fill(x-230,196,460,30,Shade);
                    Text("then",x-218,196,50,30,13,Mute,normal);
                    Text(notes[after].call,x-164,196,390,30,16,Milk,normal);
                }
            }
            if(e.Now==Rally21Event.State.Count){
                for(int i=0;i<3;i++)Fill(x-105+i*75,230,60,60,i<e.Lamps?Red:Shade,30);
            }else if(Rally21.Clock<1.2f)Text("GO",x-100,224,200,70,56,Green,bold,TextAnchor.MiddleCenter);
            if(e.Offer){
                if(!offerWas){offer=e.Missed?"Missed gate.  Hold "+Context()+" to go back  (+10 s)":"Stuck or off the stage.  Hold "+Context()+" to be put back  (+10 s)";}
                Fill(x-260,322,520,40,Shade);
                Text(offer,x-260,322,520,34,17,Gold,bold,TextAnchor.MiddleCenter);
                Fill(x-260,356,520*Mathf.Clamp01(e.HoldTime/Rally21Event.HoldFor),6,Gold);
            }
            offerWas=e.Offer;
            int d=Mathf.RoundToInt(e.Damage*100);
            if(d!=damageStamp){damageStamp=d;damage="Damage: "+d+" % less power";}
            if(d>0){Fill(width-229,height-198,203,24,Shade);Text(damage,width-229,height-198,196,24,13,Red,bold,TextAnchor.MiddleRight);}
            if(e.RemarkLeft>0){
                Fill(x-330,height-150,660,48,Shade);
                Text("MARGE",x-316,height-146,70,40,13,Mint,bold);
                Text(e.Remark,x-246,height-150,566,48,16,Milk,normal,TextAnchor.MiddleLeft,true);
            }
        }
        static string Context()=>Pad16.UsingPad?"left stick click":Actions.Label(Cmd.Interact,"E");

        void Icon(in Rally21Note n,float x,float y){
            bool corner=n.icon<=Rally21Icon.Square;
            var tint=!corner?Gold:n.icon==Rally21Icon.Hairpin||n.grade<=2?Red:n.grade<=4?Gold:Green;
            GUI.color=tint;GUI.DrawTexture(new Rect(x,y,64,64),Picture(in n));GUI.color=Color.white;
            if(n.icon==Rally21Icon.Corner)Text(Digit[n.grade],n.side>0?x:x+40,y+38,24,26,22,Milk,bold,TextAnchor.MiddleCenter);
        }
        static readonly string[] Digit={"","1","2","3","4","5","6"};
        static string Ordinal(int place)=>place==1?"1st":place==2?"2nd":place==3?"3rd":"4th";

        void Result(){
            if(resultStamp!=e.CardStamp){
                resultStamp=e.CardStamp;
                var s=Rally21.Stages[e.Stage];
                result[0]=s.name.ToUpperInvariant()+" STAGE    "+e.Stars+" of 3 stars";
                result[1]=Time(e.FinishTime)+(e.NewBest?"    new best":e.MissedGates>0?"    missed gate, no record":"");
                result[2]="Splits  "+Time(e.Split[0])+"    "+Time(e.Split[1])+(e.Penalties>0?"    penalties "+Mathf.RoundToInt(e.Penalties)+" s":"");
                result[3]="Paid  $"+e.Money;
                for(int i=4;i<8;i++)result[i]="";
                if(e.Versus){
                    // the three and the player, fastest first
                    int row=4;
                    for(int place=1;place<=4;place++){
                        if(place==e.Place){result[row++]=place+".  You    "+Time(e.FinishTime);continue;}
                        for(int r=0;r<3;r++){
                            int at=1;for(int o=0;o<3;o++)if(e.RivalTime[o]<e.RivalTime[r])at++;
                            if(e.FinishTime<=e.RivalTime[r])at++;
                            if(at==place)result[row++]=place+".  "+Rally21Event.Rivals[r]+"    "+Time(e.RivalTime[r]);
                        }
                    }
                }
                result[8]=Context()+"   Continue";
            }
            float x=width-546,y=height*.5f-180;
            Fill(x,y,520,300,Ink);Fill(x,y,520,3,Gold);
            Text(result[0],x+24,y+12,472,28,20,Gold,bold);
            Text(result[1],x+24,y+44,472,40,32,Milk,bold);
            Text(result[2],x+24,y+90,472,22,15,Mute,normal);
            Text(result[3],x+24,y+116,472,24,18,Mint,bold);
            for(int i=4;i<8;i++)Text(result[i],x+24,y+148+(i-4)*24,472,22,15,Milk,normal);
            Text(result[8],x+24,y+262,472,28,17,Gold,bold);
            if(e.RemarkLeft>0){Fill(x,y+304,520,34,Shade);Text("MARGE",x+14,y+304,60,34,13,Mint,bold);Text(e.Remark,x+78,y+304,432,34,15,Milk,normal);}
        }

        static void Fill(float x,float y,float w,float h,Color c,float round=0){
            if(w<=0)return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,round);
        }
        void Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false){
            style.font=font;style.fontSize=size;style.alignment=align;style.wordWrap=wrap;style.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),s,style);
        }
    }
}
