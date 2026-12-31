using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Font normal,bold,script;
        Texture2D atlas,central,dot;
        ScreenLayer i4Layer;
        readonly Dictionary<(string text,float width,int size,int least),(int size,float width)> i4Fits=new Dictionary<(string,float,int,int),(int,float)>(64);
        float fit17Width;
        // The largest size from size down to least at which the heavy text fits the width. fit17Width is what it takes then.
        int Fitted(string s,float w,int size,int least){
            if(string.IsNullOrEmpty(s)){fit17Width=0;return size;}
            var key=(s,w,size,least);
            if(!i4Fits.TryGetValue(key,out var hit)){
                hit.size=size;
                while((hit.width=Hud.Measure(s,hit.size,true).x)>w&&hit.size>least)hit.size--;
                if(i4Fits.Count>=64)i4Fits.Clear();
                i4Fits[key]=hit;
            }
            fit17Width=hit.width;
            return hit.size;
        }
        static float W=>Hud.W;
        static float H=>Hud.H;
        static float scale=>Hud.Scale;
        static readonly Color Ink=new Color(.045f,.092f,.136f,.95f),Milk=new Color(1,.956f,.838f),Gold=new Color(1,.745f,.234f),
            Mint=new Color(.34f,.906f,.814f),Muted=new Color(.68f,.765f,.77f),Glass=new Color(.025f,.055f,.082f,.82f);
        void PrepareUI(){
            normal=Resources.Load<Font>("barlow600");bold=Resources.Load<Font>("barlow800");script=Resources.Load<Font>("yellowtail400");
            gameObject.AddComponent<Screens>().game=this;
            if(!Valley.Headless){gameObject.AddComponent<Hud>();Hud.Paint+=I4Paint;}
            atlas=Resources.Load<Texture2D>("PioneerValley");central=Resources.Load<Texture2D>("Central");
            double start=Time.realtimeSinceStartupAsDouble;
            dot=Icon();
            if(testing)Debug.Log($"AMHERST icons31 work={(Time.realtimeSinceStartupAsDouble-start)*1000:F2}ms");
        }
        static Texture2D Icon(){
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            var pixels=tex.GetPixelData<Color32>(0);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float dx=x-31.5f,dy=y-31.5f;
                bool draw=dx*dx+dy*dy<966;
                pixels[y*64+x]=draw?new Color32(255,255,255,255):default;
            }
            tex.Apply();return tex;
        }
        string DistanceText(float meters)=>meters<152?Mathf.RoundToInt(meters*3.28084f)+" ft":(meters/1609.344f).ToString(meters>16000?"0.0":"0.00")+" mi";
        // Everything drawn goes to one named layer of the display.
#if AMHERST_TESTS
        long i4At;int i4Frame;string i4Was;
        void I4On(string layer){
            // What was drawn since the last change of layer, when it took more than a millisecond.
            long now=System.Diagnostics.Stopwatch.GetTimestamp();
            double ms=(now-i4At)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            if(Load13.Hitch130Active&&i4Frame==Time.frameCount&&ms>1)Debug.Log(System.FormattableString.Invariant($"AMHERST hud419 layer {i4Was} {ms:F2} ms, frame {i4Frame}"));
            i4At=now;i4Frame=Time.frameCount;i4Was=layer;
            i4Layer=Hud.Layer(layer);
        }
#else
        void I4On(string layer)=>i4Layer=Hud.Layer(layer);
#endif
        void Fill(float x,float y,float w,float h,Color c,Texture2D texture=null)=>i4Layer.Block(x,y,w,h,0,c,texture);
        void Circle(Vector2 p,float r,Color c,Texture2D texture)=>i4Layer.Block(p.x-r,p.y-r,r*2,r*2,0,c,texture);
        void Text(string s,float x,float y,float w,float h,int size,Color color,Font font=null,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)=>
            i4Layer.Word(s,x,y,w,h,size,color,ReferenceEquals(font,bold)?"heavy":ReferenceEquals(font,script)?"script":null,align,wrap);
        void Center(string s,float x,float y,float w,float h,int size,Color color,Font font=null)=>Text(s,x,y,w,h,size,color,font,TextAnchor.MiddleCenter);
        void Right(string s,float x,float y,float w,float h,int size,Color color,Font font=null)=>Text(s,x,y,w,h,size,color,font,TextAnchor.MiddleRight);
        // The black between two places. The small map is still drawn above this display and darkens itself by the same amount.
        internal float i4Dark;
        void I4Black(float dark){i4Dark=Mathf.Max(i4Dark,dark);Fill(0,0,W,H,new Color(0,0,0,dark));}
        void I4Paint(){
            i4Dark=0;
            if(auditTarget!=null||cleanFrame)return;
            if(!ready){
                if(use72)return;
                I4On("loading");
                Fill(0,0,W,H,Ink);
                Center("Amherst",0,H*.5f-109,W,118,92,Gold,script);
                Center(status.ToUpperInvariant(),0,H*.5f+18,W,33,15,Milk,bold);
                Fill(W*.5f-100,H*.5f+70,200,3,Muted);Fill(W*.5f-100,H*.5f+70,200*Mathf.PingPong(Time.unscaledTime*.6f,1),3,Mint);
                return;
            }
            if(page!=0)return;
            I4On("town");
            if(inspecting)InspectPanel();
            else Dashboard();
            if(showStats){I4On("messages");TimingPanel();}
        }
        string StreetName(){
            string shore=town.NearShore(player);
            if(shore!=null)return shore;
            if(AtBeach)return "South Beach";
            if(street.distance<22&&!string.IsNullOrEmpty(street.name))return street.name;
            int nearest=0;
            for(int i=1;i<data.stops.Length;i++)if((player-data.stops[i].position).sqrMagnitude<(player-data.stops[nearest].position).sqrMagnitude)nearest=i;
            // The journal stop for the whole pond is on State Street.
            // Use a neutral label away from either actual beach.
            return nearest==1?"Puffer’s Pond":data.stops[nearest].area;
        }
        // The numbers on the display and the words made from them.
        int i4Act=-1,i4Left=-1,i4Tag=-1,i4Pace=-1;
        string i4Row;
        float i4RowWidth;
        string i4ActText,i4LeftText,i4TagText,i4PaceText;
        void Dashboard(){
            var shade=new Color(.018f,.03f,.044f,.88f);
            if(Scene94){
                I4On("street");PlayHud();
                I4On("messages");
                var notice=Notice94();
                if(notice!=null)Banner97(Pad16.Text(notice),shade);
                return;
            }
            if(Tour46){
                string obj=Pad16.Text(Objective());
                int objSize=Fitted(obj,260,17,13);
                float boxW=fit17Width>260?Mathf.Min(420,Mathf.Ceil(fit17Width)+22):280;
                Task46(true);
            Fill(26,23,boxW,59,shade);Fill(26,23,3,59,Gold);
            if(i4Act!=Act){i4Act=Act;i4ActText=Act<5?$"{Act+1:00}   /   "+chapters[Act].ToUpperInvariant():"FREE ROAM";}
            Text(i4ActText,42,26,256,22,12,Gold,bold);
            Text(obj,42,43,boxW-20,30,objSize,Milk,bold);
            }
            if(!showStats){
                Right("Amherst",W-240,17,213,51,39,Ink,script);Right("Amherst",W-242,15,213,51,39,Milk,script);
            }
            if(target>=0&&!Switch30Strip&&Rally21.Running<0&&(target==PinId||!Missions13OnJob&&!TrackTask46)){
                var to=Destination(target);
                Fill(25,H-238,244,49,shade);
                Text(to.name,36,H-238,194,25,16,Milk,bold);
                int left=remaining<152?Mathf.RoundToInt(remaining*3.28084f):1000+Mathf.RoundToInt(remaining/8);
                if(i4Left!=left){i4Left=left;i4LeftText=DistanceText(remaining);}
                Text(i4LeftText,36,H-217,60,23,15,Gold,bold);
                Right(Pad16.Text(cruise?Pad16Hints.Either("{Guided} TAKE OVER","{Wheel} + {Look}: TAKE OVER"):Pad16Hints.Either("{Guided} GUIDED RIDE","{Wheel} + {Look}: GUIDED")),94,H-217,170,23,13,Mint,bold);
            }
            if(!walking){
                int speedTag=data.controls.Speed(street.id,player,WorldData.Direction(heading));
                if(speedTag>0&&street.distance<street.width+.7f){
                    Fill(W-192,H-100,43,54,Milk);Fill(W-190,H-98,39,50,Ink);Fill(W-189,H-97,37,48,Milk);
                    Center("SPEED",W-191,H-97,41,13,10,Ink,bold);
                    Center("LIMIT",W-191,H-87,41,13,10,Ink,bold);
                    if(i4Tag!=speedTag){i4Tag=speedTag;i4TagText=speedTag.ToString();}
                    Center(i4TagText,W-191,H-77,41,28,24,Ink,bold);
                }
                int pace=Mathf.RoundToInt(Mathf.Abs(speed)*2.23694f);
                if(i4Pace!=pace){i4Pace=pace;i4PaceText=pace.ToString("00");}
                Right(i4PaceText,W-173,H-112,98,78,57,Ink,bold);Right(i4PaceText,W-175,H-114,98,78,57,Milk,bold);
                Text("MPH",W-70,H-90,48,31,16,Gold,bold);
                Fill(W-144,H-45,115,3,Ink);Fill(W-144,H-45,115*Mathf.Clamp01(Mathf.Abs(speed)/38),3,Gold);
            }
            else WalkPrompt();
            Hoops21Host.hoops21Live?.Hoops21DrawHud(i4Layer);
            I4On("pond");Swim21Hud();DrawPondSkips();
            I4On("bike");TriumphHud();Lake27Hud();
            HudHooks();
            I4On("players");Coop16Hud();
            I4On("messages");
            if(memory22!=null)try{TalkPrompt22();}catch(System.Exception e){TalkFault22(e);}
            string hint=BailHint70()??Hint14??(rooms19Room!=null?Pad16Hints.Either("{Phone} PHONE     {Camera} VIEW     {Map} MAP","{Wheel} + {Look}: VIEW     {Raise} PHONE     {OpenMap} MAP"):walking?live14?
                Pad16Hints.Either("{EnterExit} CAR     {Phone} PHONE     {Traveler} SWITCH     {Inspect} INSPECT     {Camera} VIEW     {Map} MAP","{Wheel} + {Look}: SWITCH, INSPECT, VIEW     {Board} CAR     {Raise} PHONE     {OpenMap} MAP"):
                Pad16Hints.Either("{EnterExit} CAR     {Traveler} SWITCH     {Inspect} INSPECT     {Camera} VIEW     {Map} MAP","{Wheel} + {Look}: SWITCH, INSPECT, VIEW     {Board} CAR     {OpenMap} MAP"):
                !cruise&&Mathf.Abs(speed)<.2f?Pad16Hints.Either("{EnterExit} WALK     {Traveler} SWITCH     {SwapCar} CAR     {Paint} PAINT     {Inspect} INSPECT     {Map} MAP","{Wheel} + {Look}: SWITCH, CAR, PAINT, INSPECT     {Board} WALK     {OpenMap} MAP"):
                Pad16Hints.Either("{EnterExit} WALK     {Camera} VIEW     {Map} MAP     {Journal} JOURNAL     {Pause} MENU","{Wheel} + {Look}: JOURNAL     {Board} WALK     {View} VIEW     {OpenMap} MAP     {Menu} MENU"));
            // On a strip of its own: the near black buttons are lost on dark asphalt.
            string row=Pad16.Text(hint);
            if(row.Length>0){
                if(row!=i4Row){i4Row=row;i4RowWidth=Mathf.Ceil(Hud.Measure(row,14,true).x);}
                Fill(W-40-i4RowWidth,H-37,i4RowWidth+24,28,shade);
                Right(row,W-928,H-35,900,24,14,Milk,bold);
            }
            if(Time.unscaledTime<toastUntil&&QuietNotice46){
                Banner97(ToastDisplay(),shade);
            }
        }
        void Banner97(string told,Color shade){
            float width=Mathf.Clamp(Hud.Measure(told,15).x+46,285,646);
            Fill((W-width)/2,24,width,35,shade);Center(told,0,23,W,36,15,Milk);
        }
    }
}
