using System;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The glass of the phone. Everything is laid out on a 252 x 532 sheet and set in whole pixels of the
    // display, so that letters and edges stay sharp at every size. No text is put together while drawing:
    // what changes is kept and only written anew when it does.
    public sealed partial class Homecoming
    {
        const float PhoneWide14=252,PhoneHigh14=532,Rim14=8;
        const float SheetWide14=PhoneWide14-2*Rim14,SheetHigh14=PhoneHigh14-2*Rim14;
        static readonly Color Ground14=new Color(.045f,.055f,.075f),Card14=new Color(.115f,.135f,.17f),Lit14=new Color(.20f,.235f,.29f),
            White14=new Color(.965f,.97f,.98f),Dim14=new Color(.62f,.67f,.74f),Green14=new Color(.20f,.74f,.42f),Red14=new Color(.90f,.27f,.25f),Blue14=new Color(.25f,.52f,.93f);
        static readonly string[] AppName14={"Contacts","Messages","Map","Camera","Vehicles","Settings","Market"};
        static readonly Color[] AppColor14={new Color(.20f,.66f,.42f),new Color(.24f,.50f,.92f),new Color(.93f,.60f,.17f),new Color(.40f,.43f,.50f),new Color(.62f,.17f,.24f),new Color(.36f,.40f,.62f),new Color(.18f,.42f,.34f)};
        static readonly string[] RingName14={"Lantern","Two notes","Creek"};
        const int HitLimit14=40;
        readonly Rect[] hit14=new Rect[HitLimit14];readonly int[] hitRow14=new int[HitLimit14];int hits14;
        Rect glass14,back14,bar14;
        float u14;Vector2 base14;               // pixels per unit of the sheet; where the present group starts on the display
        GUIStyle type14;
        double hudCost14;long hudHeap14;int hudRuns14;

        static readonly Vector4 Flat14=Vector4.zero;
        const float GlassCorner14=27;                 // the corners of the glass; square ones would stick out past the case
        // Pictures take their colour in linear light, letters as it is written: hence the '.linear' here and in the marks and dots.
        void Block14(float x,float y,float w,float h,float r,Color c,Texture t=null,float line=0){
            GUI.DrawTexture(new Rect(Mathf.Round(x*u14),Mathf.Round(y*u14),Mathf.Round(w*u14),Mathf.Round(h*u14)),t!=null?t:Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,c.linear,line>0?Vector4.one*(line*u14):Flat14,Vector4.one*(r*u14));
        }
        void Mark14(Texture t,float x,float y,float size,Color c){
            GUI.DrawTexture(new Rect(Mathf.Round(x*u14),Mathf.Round(y*u14),Mathf.Round(size*u14),Mathf.Round(size*u14)),t,ScaleMode.StretchToFill,true,0,c.linear,0,0);
        }
        void Word14(string s,float x,float y,float w,float h,float size,Color c,bool strong=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false){
            type14.font=strong?bold:normal;type14.fontSize=Mathf.Max(6,Mathf.RoundToInt(size*u14));type14.alignment=align;type14.wordWrap=wrap;
            type14.normal.textColor=c;
            GUI.Label(new Rect(Mathf.Round(x*u14),Mathf.Round(y*u14),Mathf.Round(w*u14),Mathf.Round(h*u14)),s,type14);
        }
        // A name that is too long for its place ends in dots. Worked out once for each name and size of display.
        readonly System.Collections.Generic.Dictionary<string,string> cut14=new System.Collections.Generic.Dictionary<string,string>();float cutAt14;
        string Cut14(string s,float w,float size,bool strong){
            if(cutAt14!=u14){cutAt14=u14;cut14.Clear();}
            if(cut14.TryGetValue(s,out string made))return made;
            type14.font=strong?bold:normal;type14.fontSize=Mathf.Max(6,Mathf.RoundToInt(size*u14));type14.wordWrap=false;
            made=s;
            for(int n=s.Length-1;n>3&&type14.CalcSize(new GUIContent(made)).x>w*u14;n--)made=s.Substring(0,n).TrimEnd()+"…";
            return cut14[s]=made;
        }
        void Open14(float x,float y,float w,float h){
            var r=new Rect(Mathf.Round(x*u14),Mathf.Round(y*u14),Mathf.Round(w*u14),Mathf.Round(h*u14));
            GUI.BeginGroup(r);base14+=r.position;
        }
        void Shut14(float x,float y){GUI.EndGroup();base14-=new Vector2(Mathf.Round(x*u14),Mathf.Round(y*u14));}
        void Touch14(int row,float x,float y,float w,float h){
            if(hits14<HitLimit14){hit14[hits14]=new Rect(base14.x+x*u14,base14.y+y*u14,w*u14,h*u14);hitRow14[hits14++]=row;Pad16.Note("phone",hit14[hits14-1]);}
        }

        partial void ErrandsHud(){
            if(!live14||bold==null)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp(),bytes=testing?GC.GetAllocatedBytesForCurrentThread():0;
            type14??=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset(),richText=false};
            var matrix=GUI.matrix;GUI.matrix=Matrix4x4.identity;
            u14=scale;
            SeatHud14();
            Market15BannerTick();
            if(lift14>0)Phone14();
            else{hits14=0;glass14=default;Banner14();Market15DrawBanner();}
            GUI.matrix=matrix;
            if(testing){hudHeap14=GC.GetAllocatedBytesForCurrentThread()-bytes;hudRuns14++;}
            hudCost14=(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        void Phone14(){
            float ease=1-Mathf.Pow(1-lift14,3);
            u14=scale*1.06f;
            float wide=Screen.width/u14,high=Screen.height/u14;
            float x=wide-PhoneWide14-34,y=high-(PhoneHigh14+22)*ease;
            hits14=0;
            // A soft shadow, then the glass, and the body last: its inner corner covers the square ones of the glass.
            for(int i=3;i>0;i--)Block14(x-i*3,y-i*3+5,PhoneWide14+i*6,PhoneHigh14+i*6,40+i*3,new Color(0,0,0,.13f));
            Block14(x-1.5f,y-1.5f,PhoneWide14+3,PhoneHigh14+3,37.5f,new Color(.50f,.53f,.58f));
            Block14(x,y,PhoneWide14,PhoneHigh14,36,new Color(.02f,.022f,.027f));
            float left=x+Rim14,top=y+Rim14;
            base14=default;
            glass14=new Rect(x*u14,y*u14,PhoneWide14*u14,PhoneHigh14*u14);
            Open14(left,top,SheetWide14,SheetHigh14);
            var show=Showing14;
            back14=default;
            if(show==Screen14.Home)Home14();
            else if(show==Screen14.Call)Call14();
            else{
                Block14(0,0,SheetWide14,SheetHigh14,GlassCorner14,Ground14);
                switch(show){
                    case Screen14.Contacts:People14(false);break;
                    case Screen14.Messages:People14(true);break;
                    case Screen14.Friend:FriendCard14();break;
                    case Screen14.Where:Places14();break;
                    case Screen14.Map:MapApp14();break;
                    case Screen14.Thread:Thread14();break;
                    case Screen14.Settings:Settings14();break;
                    case Screen14.Vehicles:Vehicles14();break;
                    case Screen14.Market:Market15Draw();break;
                }
            }
            Status14();
            if(show!=Screen14.Call){
                var bar=Phone14BarSheet;
                Block14(bar.x+18,bar.y+13,bar.width-36,3.6f,1.8f,new Color(1,1,1,.72f));
                bar14=new Rect(base14.x+bar.x*u14,base14.y+bar.y*u14,bar.width*u14,bar.height*u14);
            }else bar14=default;
            Shut14(left,top);
            // The rim, drawn as a thick line round the glass.
            Block14(x,y,PhoneWide14,PhoneHigh14,36,new Color(.02f,.022f,.027f),null,Rim14+1);
            for(int c=0;c<4;c++)Corner14(c,left,top);
        }
        // What is left of the square corner inside the round rim.
        static Texture2D corner14;
        void Corner14(int which,float left,float top){
            if(corner14==null){
                const int n=64;
                corner14=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Phone14 corner",wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<n;i++)for(int j=0;j<n;j++){
                    float d=Mathf.Sqrt((n-i-.5f)*(n-i-.5f)+(j+.5f)*(j+.5f));   // round the lower right corner of the picture
                    corner14.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(d-n+1.5f)*Mathf.Clamp01(n*35.5f/28-d+.5f)));
                }
                corner14.Apply(false,true);
            }
            const float R=28;
            bool right=(which&1)!=0,low=(which&2)!=0;
            float x=right?left+SheetWide14-R:left,y=low?top+SheetHigh14-R:top;
            var r=new Rect(Mathf.Round(x*u14),Mathf.Round(y*u14),Mathf.Round(R*u14),Mathf.Round(R*u14));
            // Grown by a pixel outward, so that no line of the glass shows through.
            if(right)r.xMax+=1;else r.xMin-=1;
            if(low)r.yMax+=1;else r.yMin-=1;
            GUI.color=new Color(.02f,.022f,.027f).linear;
            GUI.DrawTextureWithTexCoords(r,corner14,new Rect(right?1:0,low?1:0,right?-1:1,low?-1:1));
            GUI.color=Color.white;
        }
        void Status14(){
            Word14(Clock14(),20,9,90,16,11.5f,White14,true);
            float x=SheetWide14-22;
            // Battery, signal.
            Block14(x-20,12.5f,19,9.5f,2.8f,new Color(1,1,1,.55f),null,1);
            Block14(x-18.2f,14.3f,11.8f,5.9f,1.4f,White14);
            Block14(x-.3f,15.3f,1.6f,4,.8f,new Color(1,1,1,.55f));
            for(int i=0;i<4;i++)Block14(x-42+i*4.4f,19.6f-i*2.4f,3,2.4f+i*2.4f,.8f,White14);
            if(silent14)Word14("SILENT",x-92,9,44,16,8,Dim14,true,TextAnchor.MiddleRight);
        }
        Texture2D Sky14(){
            if(Valley.Rain>.3f)return Icons14.Rain;
            if(Valley.Weather==3)return Icons14.Fog;
            if(Valley.Weather==1)return Icons14.Cloud;
            return Valley.Night>.5f?Icons14.Moon:Icons14.Sun;
        }
        const float HomeGridTop14=SheetHigh14-292,HomeGridStep14=84;
        internal static Rect Phone14GlassSheet=>new Rect(0,0,SheetWide14,SheetHigh14);
        internal static Rect Phone14BarSheet=>new Rect(SheetWide14*.5f-60,SheetHigh14-22,120,22);
        internal static void Home14AppOrigin(int i,out float x,out float y){
            float gap=(SheetWide14-3*54)/4;
            x=gap+(i%3)*(54+gap);
            y=HomeGridTop14+(i/3)*HomeGridStep14;
        }
        internal struct Phone14HomeLayout
        {
            public Rect clock,sky,weather,rideCard,rideFace,rideName,rideEta;
            public bool hasRide;
        }
        internal struct Phone14AppLayout
        {
            public Rect focus,tile,icon,label,badge,touch;
        }
        internal static Phone14HomeLayout Phone14ComputeHomeLayout(bool hasRide){
            return new Phone14HomeLayout{
                clock=new Rect(0,48,SheetWide14,52),
                sky=new Rect(SheetWide14*.5f-52,103,18,18),
                weather=new Rect(SheetWide14*.5f-28,102,120,20),
                hasRide=hasRide,
                rideCard=new Rect(14,140,SheetWide14-28,54),
                rideFace=new Rect(24,150,34,34),
                rideName=new Rect(66,147,150,20),
                rideEta=new Rect(66,166,150,18)
            };
        }
        internal static Phone14AppLayout Phone14ComputeAppLayout(int i){
            Home14AppOrigin(i,out float x,out float y);
            return new Phone14AppLayout{
                focus=new Rect(x-5,y-5,64,64),
                tile=new Rect(x,y,54,54),
                icon=new Rect(x+11,y+11,32,32),
                label=new Rect(x-14,y+57,82,16),
                badge=new Rect(x+42,y-6,18,18),
                touch=new Rect(x,y,54,70)
            };
        }
        internal static void Phone14HomeRects(bool hasRide,System.Collections.Generic.List<Rect> into){
            into.Clear();
            var H=Phone14ComputeHomeLayout(hasRide);
            into.Add(H.clock);into.Add(H.sky);into.Add(H.weather);
            if(H.hasRide){into.Add(H.rideCard);into.Add(H.rideFace);into.Add(H.rideName);into.Add(H.rideEta);}
            for(int i=0;i<Apps14;i++){
                var A=Phone14ComputeAppLayout(i);
                into.Add(A.focus);into.Add(A.tile);into.Add(A.icon);into.Add(A.label);into.Add(A.badge);into.Add(A.touch);
            }
        }
        void Home14(){
            Block14(0,0,SheetWide14,SheetHigh14,GlassCorner14,Color.white,Icons14.Papers[paper14]);
            Block14(0,0,SheetWide14,190,GlassCorner14,new Color(1,1,1,.55f),Icons14.Glow);
            var H=Phone14ComputeHomeLayout(ride14.Wanted||meetAt14!=null);
            string clock=Clock14();
            Word14(clock,H.clock.x,H.clock.y,H.clock.width,H.clock.height,43,White14,true,TextAnchor.MiddleCenter);
            Mark14(Sky14(),H.sky.x,H.sky.y,H.sky.width,White14);
            Word14(conditions[Mathf.Clamp(Valley.Weather,0,conditions.Length-1)],H.weather.x,H.weather.y,H.weather.width,H.weather.height,13,White14);
            // A card with what is going on, if anything is.
            if(H.hasRide){
                Block14(H.rideCard.x,H.rideCard.y,H.rideCard.width,H.rideCard.height,14,new Color(.05f,.06f,.08f,.72f));
                Face14(friend14,H.rideFace.x,H.rideFace.y,H.rideFace.width,13);
                Word14(friend14.nickname,H.rideName.x,H.rideName.y,H.rideName.width,H.rideName.height,13,White14,true);
                Word14(Eta14(),H.rideEta.x,H.rideEta.y,H.rideEta.width,H.rideEta.height,11.5f,Dim14);
            }
            int f=focus14[0];
            for(int i=0;i<Apps14;i++){
                var A=Phone14ComputeAppLayout(i);
                if(f==i)Block14(A.focus.x,A.focus.y,A.focus.width,A.focus.height,19,new Color(1,1,1,.92f),null,2.4f);
                Block14(A.tile.x,A.tile.y,A.tile.width,A.tile.height,14.5f,AppColor14[i],Icons14.Shade);
                var icon=i==0?Icons14.Call:i==1?Icons14.Chat:i==2?Icons14.Pin:i==3?Icons14.Camera:i==4?Icons14.Car:i==5?Icons14.Gear:Icons14.Market;
                Mark14(icon,A.icon.x,A.icon.y,A.icon.width,Color.white);
                Word14(AppName14[i],A.label.x,A.label.y,A.label.width,A.label.height,10.5f,White14,false,TextAnchor.MiddleCenter);
                int fresh=i==1?Unread14(-1):0;
                if(fresh>0){Block14(A.badge.x,A.badge.y,A.badge.width,A.badge.height,9,Red14);Word14(Digit14(fresh),A.badge.x,A.badge.y,A.badge.width,A.badge.height,10.5f,White14,true,TextAnchor.MiddleCenter);}
                Touch14(i,A.touch.x,A.touch.y,A.touch.width,A.touch.height);
            }
        }
        static readonly string[] digits14={"0","1","2","3","4","5","6","7","8","9","9+"};
        static string Digit14(int n)=>digits14[Mathf.Clamp(n,0,10)];
        int Unread14(int friend){int n=0;for(int i=0;i<messages14.Count;i++)if(!messages14[i].read&&!messages14[i].mine&&(friend<0||messages14[i].friend==friend))n++;return n;}
        void Face14(Friends14.Friend14 f,float x,float y,float size,float letters){
            Block14(x,y,size,size,size*.5f,f.tint,Icons14.Shade);
            Word14(f.initials,x,y,size,size,letters,White14,true,TextAnchor.MiddleCenter);
        }
        void Head14(string title){
            Mark14(Icons14.Prev,13,41,16,White14);
            Word14(title,32,36,SheetWide14-50,26,17,White14,true);
            back14=new Rect(base14.x,base14.y+30*u14,120*u14,36*u14);
        }
        void Row14(int row,float y,float h,bool on){
            Block14(10,y,SheetWide14-20,h,12,on?Lit14:Card14);
            if(on)Block14(10,y,SheetWide14-20,h,12,new Color(1,1,1,.55f),null,1.3f);
            Touch14(row,10,y,SheetWide14-20,h);
        }
        void People14(bool threads){
            Head14(threads?"Messages":"Contacts");
            int f=focus14[(int)Showing14];
            for(int i=0;i<Friends14.All.Count;i++){
                var p=Friends14.All[i];float y=74+i*60;
                Row14(i,y,54,f==i);
                Face14(p,20,y+8,38,15);
                Word14(p.nickname,68,y+8,130,20,14,White14,true);
                Message14 last=null;
                for(int k=messages14.Count-1;k>=0&&last==null;k--)if(messages14[k].friend==i)last=messages14[k];
                if(threads)Word14(last!=null?last.text:"No messages yet",68,y+27,SheetWide14-104,17,11,Dim14);
                else Word14(!p.rides?"":p.drives.looks,68,y+27,SheetWide14-104,17,11,Dim14);
                int fresh=threads?Unread14(i):0;
                if(fresh>0){Block14(SheetWide14-40,y+18,18,18,9,Red14);Word14(Digit14(fresh),SheetWide14-40,y+18,18,18,10.5f,White14,true,TextAnchor.MiddleCenter);}
                else Mark14(Icons14.Next,SheetWide14-34,y+20,14,Dim14);
            }
        }
        void FriendCard14(){
            var p=Friends14.All[chosen14];
            Head14("");
            Face14(p,SheetWide14*.5f-38,62,76,31);
            Word14(p.nickname,0,146,SheetWide14,26,19,White14,true,TextAnchor.MiddleCenter);
            Word14(Mine14&&ride14.Wanted?Eta14():p.rides?p.drives.looks:"",0,170,SheetWide14,18,12,Dim14,false,TextAnchor.MiddleCenter);
            int f=focus14[(int)Screen14.Friend],n=Rows14();
            for(int i=0;i<n;i++){
                float y=212+i*56;
                Row14(i,y,48,f==i);
                bool ask=p.rides&&i==1,write=i==n-1;
                bool off=ask&&Mine14&&(ride14.state==Ride14.OnTheWay||ride14.state==Ride14.Waiting);
                Block14(20,y+9,30,30,15,i==0?Green14:write?Blue14:off?Red14:AppColor14[2]);
                Mark14(i==0?Icons14.Call:write?Icons14.Chat:Icons14.Car,27,y+16,16,Color.white);
                Word14(i==0?"Call":write?"Messages":AskLabel14,62,y,150,48,14,White14,true);
            }
        }
        void Call14(){
            var p=friend14??Friends14.All[chosen14];
            Block14(0,0,SheetWide14,SheetHigh14,GlassCorner14,Color.white,Icons14.Papers[paper14]);
            Block14(0,0,SheetWide14,SheetHigh14,GlassCorner14,new Color(.03f,.04f,.06f,.80f));
            bool ringing=ride14.state==Ride14.Ringing;
            if(ringing)for(int i=0;i<2;i++){
                float t=Mathf.Repeat(ride14.time*.55f+i*.5f,1);
                float r=46+t*46;Block14(SheetWide14*.5f-r,124-r,r*2,r*2,r,new Color(1,1,1,.22f*(1-t)),null,1.6f);
            }
            Face14(p,SheetWide14*.5f-46,78,92,37);
            Word14(p.nickname,0,180,SheetWide14,30,22,White14,true,TextAnchor.MiddleCenter);
            Word14(ringing?"calling…":callOver14?"call ended":Talk14(),0,207,SheetWide14,18,12,Dim14,false,TextAnchor.MiddleCenter);
            if(callLine14.Length>0){
                Block14(20,240,SheetWide14-40,64,16,new Color(1,1,1,.13f));
                Word14(callLine14,32,243,SheetWide14-64,58,13.5f,White14,false,TextAnchor.MiddleCenter,true);
            }
            int f=focus14[(int)Screen14.Call];
            if(offer14==1&&!callOver14){
                Row14(0,322,40,f==0);Word14("Can you pick me up?",0,322,SheetWide14,40,13.5f,White14,true,TextAnchor.MiddleCenter);
                Row14(1,368,40,f==1);Word14("Just checking in",0,368,SheetWide14,40,13.5f,White14,true,TextAnchor.MiddleCenter);
            }
            if(!callOver14){
                int row=offer14==1?2:0;
                float x=SheetWide14*.5f-26,y=SheetHigh14-86;
                if(f==row)Block14(x-5,y-5,62,62,31,new Color(1,1,1,.9f),null,2.2f);
                Block14(x,y,52,52,26,Red14);
                Mark14(Icons14.Down,x+13,y+13,26,Color.white);
                Word14("End",0,y+55,SheetWide14,16,10.5f,Dim14,false,TextAnchor.MiddleCenter);
                Touch14(row,x,y,52,66);
            }
        }
        string talk14Text="0:00";int talkSecond14;
        string Talk14(){
            int s=Mathf.FloorToInt(ride14.time);
            if(s!=talkSecond14){talkSecond14=s;talk14Text=(s/60)+":"+(s%60).ToString("00");}
            return talk14Text;
        }
        string[] far14;float farAt14=-99;
        void Places14(){
            Head14(Riding14?"Where to now?":"Where to?");
            int n=WhereRows14,f=focus14[(int)Screen14.Where];
            const float step=46;float room=SheetHigh14-74-20;
            float want=Mathf.Clamp(f*step-room*.45f,0,Mathf.Max(0,n*step-room));
            ref float roll=ref scroll14[(int)Screen14.Where];
            roll=Mathf.Lerp(roll,want,1-Mathf.Exp(-Time.unscaledDeltaTime*14));
            if(far14==null||Time.unscaledTime>farAt14+2){
                far14??=new string[data.stops.Length+1];farAt14=Time.unscaledTime;
                for(int i=0;i<data.stops.Length;i++)far14[i]=DistanceText(Vector2.Distance(player,data.stops[i].position));
                far14[data.stops.Length]=target>=0?DistanceText(Vector2.Distance(player,Destination(target).position)):"";
            }
            Open14(0,70,SheetWide14,SheetHigh14-70-20);
            for(int i=0;i<n;i++){
                float y=4+i*step-roll;
                if(y<-step||y>SheetHigh14)continue;
                int row=WhereRow14(i);
                bool dull=row==0&&target<0;
                Row14(i,y,42,f==i);
                Block14(18,y+7,28,28,14,row==-1?Red14:row==0?AppColor14[2]:row==1?AppColor14[4]:new Color(.27f,.32f,.40f));
                Mark14(row==1?Icons14.Wheel:row==-1?Icons14.Car:Icons14.Pin,24,y+13,16,Color.white);
                string title=row==-1?"Let me out here":row==0?target<0?"No pin on the map":"The pin on my map":row==1?"Just drive around":data.stops[row-2].name;
                string under=row==-1?"next good spot":row==0?target<0?"M opens the big map":Destination(target).name:row==1?"no plan, see the valley":data.stops[row-2].area;
                float room14=row>=2||row==0&&target>=0?SheetWide14-122:SheetWide14-70;
                Word14(Cut14(title,room14,12.5f,true),54,y+4,room14,19,12.5f,dull?Dim14:White14,true);
                Word14(Cut14(Pad16.Text(under),SheetWide14-122,10.5f,false),54,y+21,SheetWide14-122,16,10.5f,Dim14);
                if(row>=2||row==0&&target>=0)Word14(far14[row>=2?row-2:data.stops.Length],SheetWide14-74,y,54,42,10.5f,Dim14,true,TextAnchor.MiddleRight);
            }
            Shut14(0,70);
        }
        // How the ride stands, in words. Written anew only when it changes.
        string eta14="";int etaKey14=-1;
        string Eta14(){
            int minutes=Minutes14();
            int key=(int)ride14.state*1000+(ride14.state==Ride14.OnTheWay&&(track14==null||pending14||rideCar14==null)?900:Mathf.Min(899,minutes))+(meetAt14!=null?100000:0)+(roam14?200000:0);
            if(key!=etaKey14){
                etaKey14=key;
                switch(ride14.state){
                    case Ride14.OnTheWay:eta14=key%1000==900?"getting in the car":meetAt14!=null?"meet at "+meetAt14:minutes<=1?"about a minute away":minutes+" min away";break;
                    case Ride14.Waiting:eta14=meetAt14!=null?"waiting at "+meetAt14:"waiting outside";break;
                    case Ride14.Riding:eta14=roam14?"driving around":minutes<=1?"there in a minute":minutes+" min to go";break;
                    case Ride14.Arriving:eta14="you are there";break;
                    default:eta14="";break;
                }
            }
            return eta14;
        }
        void MapApp14(){
            const float Head=66;float high=SheetHigh14-(ride14.Wanted?92:26);
            Open14(0,Head,SheetWide14,high-Head);
            var centre=player;float zoom=.40f*u14;
            bool car=rideCar14!=null&&ride14.Wanted;
            if(car&&!aboard14){
                // Both in the picture: the player and the car, or the corner to walk to.
                var other=meetAt14!=null&&ride14.state==Ride14.Waiting?meet14:rideCar14.lane;
                centre=(player+other)*.5f;
                float span=Mathf.Max(60,Mathf.Max(Mathf.Abs(player.x-other.x)/SheetWide14,Mathf.Abs(player.y-other.y)/(high-Head-24))*1.35f*SheetWide14);
                zoom=Mathf.Min(1.1f,SheetWide14/span)*u14;
            }
            var mid=new Vector2(SheetWide14*.5f*u14,.5f*(high-Head)*u14);
            Vector2 Put(Vector2 p)=>mid+(p-centre)*zoom;
            Vector2 low=centre-mid/zoom,top=centre+mid/zoom;
            bool fine=low.x>=-4608&&low.y>=-5184&&top.x<=5632&&top.y<=5056;
            var from=fine?new Vector2(-4608,-5184):new Vector2(-10800,-9300);var size=fine?new Vector2(10240,10240):new Vector2(32768,23440);
            var a=Put(from);var b=Put(from+size);
            GUI.DrawTexture(Rect.MinMaxRect(a.x,a.y,b.x,b.y),fine?central:atlas);
            if(car&&track14!=null&&!stand14){
                float end=roam14?Mathf.Min(track14.Length,s14+500):stop14;
                float gap=Mathf.Max(3.2f*u14/zoom,(end-s14)/260);
                for(float s=s14;s<end;s+=gap){
                    var p=Put(track14.Sample(s,out _,out _,out _));
                    if(p.x>-4&&p.y>-4&&p.x<SheetWide14*u14+4&&p.y<high*u14+4)Dot14(p,2.7f*u14,friend14.tint);
                }
                if(!roam14){var g=Put(track14.goal);Dot14(g,7*u14,Color.white);Dot14(g,5*u14,friend14.tint);}
            }
            if(meetAt14!=null){var g=Put(meet14);Dot14(g,8*u14,Color.white);Dot14(g,6*u14,Red14);}
            if(target>=0){var g=Put(Destination(target).position);Dot14(g,6.5f*u14,Ground14);Dot14(g,5*u14,Gold);}
            if(!aboard14){
                var g=Put(player);Dot14(g,8*u14,new Color(1,1,1,.95f));Dot14(g,5.6f*u14,Blue14);
            }
            if(car){
                var g=Put(rideCar14.lane);Dot14(g,13*u14,Color.white);Dot14(g,11.4f*u14,friend14.paint.grayscale>.6f?friend14.tint:friend14.paint);
                float w=15*u14;GUI.DrawTexture(new Rect(g.x-w*.5f,g.y-w*.5f,w,w),Icons14.Car);
            }
            Shut14(0,Head);
            Head14("Map");
            if(!ride14.Wanted)return;
            Face14(friend14,16,high+4,34,13.5f);
            Word14(friend14.nickname,60,high+2,100,19,13.5f,White14,true);
            Word14(Eta14(),60,high+20,SheetWide14-68,17,11.5f,Dim14);
            float yy=high+44;
            Row14(0,yy,30,true);
            Word14(Riding14?"Change destination":"Never mind",0,yy,SheetWide14,30,12.5f,White14,true,TextAnchor.MiddleCenter);
        }
        void Dot14(Vector2 p,float r,Color c)=>GUI.DrawTexture(new Rect(p.x-r,p.y-r,2*r,2*r),Icons14.Disc,ScaleMode.StretchToFill,true,0,c.linear,0,0);
        void Thread14(){
            var p=Friends14.All[chosen14];
            Head14(p.nickname);
            float top=70,y=SheetHigh14-26;
            Open14(0,top,SheetWide14,SheetHigh14-top);
            y-=top;
            bool any=false;
            for(int i=messages14.Count-1;i>=0&&y>-60;i--){
                var m=messages14[i];
                if(m.friend!=chosen14)continue;
                any=true;
                int unit=Mathf.RoundToInt(u14*100);
                if(m.unit!=unit){
                    m.unit=unit;
                    type14.font=normal;type14.fontSize=Mathf.RoundToInt(13*u14);type14.wordWrap=false;type14.alignment=TextAnchor.MiddleLeft;
                    var content=new GUIContent(m.text);
                    m.width=Mathf.Min(166,type14.CalcSize(content).x/u14+1);
                    type14.wordWrap=true;m.height=type14.CalcHeight(content,Mathf.Round(m.width*u14))/u14;
                }
                float h=m.height+15,w=m.width+22;
                y-=h;
                float x=m.mine?SheetWide14-w-12:12;
                Block14(x,y,w,h,Mathf.Min(14,h*.5f),m.mine?Blue14:Card14);
                Word14(m.text,x+11,y,m.width+2,h,13,White14,false,TextAnchor.MiddleLeft,true);
                Word14(m.when,m.mine?0:16,y-14,m.mine?SheetWide14-16:120,13,9.5f,Dim14,false,m.mine?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
                y-=20;
            }
            if(!any)Word14("No messages yet",0,150,SheetWide14,24,13,Dim14,false,TextAnchor.MiddleCenter);
            Shut14(0,top);
        }
        void Settings14(){
            Head14("Settings");
            int f=focus14[(int)Screen14.Settings];
            for(int i=0;i<3;i++){
                float y=74+i*58;
                Row14(i,y,52,f==i);
                Word14(i==0?"Ring tone":i==1?"Background":"Silent",22,y+(i==2?0:7),150,i==2?52:20,14,White14,true);
                if(i==0)Word14(RingName14[ring14Kind],22,y+26,180,17,11.5f,Dim14);
                if(i==1){
                    Word14(Icons14.PaperNames[paper14],22,y+26,160,17,11.5f,Dim14);
                    Block14(SheetWide14-52,y+7,24,38,5,Color.white,Icons14.Papers[paper14]);
                }
                if(i==2){
                    Block14(SheetWide14-64,y+15,40,22,11,silent14?Green14:new Color(.33f,.37f,.44f));
                    Block14(SheetWide14-(silent14?43:62),y+17,18,18,9,Color.white);
                }
            }
            if(Friends14.trouble!=null){
                Block14(10,264,SheetWide14-20,96,12,new Color(.36f,.12f,.13f));
                Word14("Contacts could not be read",22,270,SheetWide14-44,20,12.5f,White14,true);
                Word14(Friends14.trouble,22,290,SheetWide14-44,64,11,White14,false,TextAnchor.UpperLeft,true);
            }
        }
        // My vehicles: the two cars of now. A motorcycle would be one more row (Rows14, Vehicles14).
        string[] vehicle14;float vehicleAt14=-99;
        void Vehicles14(){
            Head14("My vehicles");
            if(vehicle14==null||Time.unscaledTime>vehicleAt14+1){
                vehicle14??=new string[2];vehicleAt14=Time.unscaledTime;
                for(int i=0;i<2;i++){
                    bool here=touring==(i==0);
                    vehicle14[i]=!here?"in the garage, B swaps":walking?"parked "+DistanceText(Vector2.Distance(player,parked))+" away":"you are in it";
                }
            }
            int f=focus14[(int)Screen14.Vehicles];
            for(int i=0;i<2;i++){
                float y=74+i*64;
                Row14(i,y,58,f==i);
                Block14(20,y+10,38,38,10,touring==(i==0)?AppColor14[4]:new Color(.27f,.32f,.40f),Icons14.Shade);
                Mark14(Icons14.Car,28,y+18,22,Color.white);
                Word14(i==0?"Touring coupe":"Valley GT",68,y+10,150,20,14,White14,true);
                Word14(vehicle14[i],68,y+29,150,18,11.5f,Dim14);
            }
        }
        // A message while the phone is in the pocket.
        void Banner14(){
            if(banner14==null||bannerTime14>6.2f)return;
            u14=scale;
            float t=Mathf.Clamp01(bannerTime14*4)*Mathf.Clamp01((6.2f-bannerTime14)*4);t=t*t*(3-2*t);
            var f=Friends14.All[banner14.friend];
            float wide=Screen.width/u14,w=318,h=62,x=wide-w*t-26*t,y=74;
            Block14(x,y+3,w,h,17,new Color(0,0,0,.25f));
            Block14(x,y,w,h,16,new Color(.05f,.062f,.085f,.95f));
            Face14(f,x+12,y+12,38,15);
            Word14(f.nickname,x+60,y+7,170,18,13,White14,true);
            Word14(Pad16.Text("O  phone"),x+w-86,y+7,72,18,10.5f,Dim14,true,TextAnchor.MiddleRight);
            Word14(banner14.text,x+60,y+23,w-74,35,12.5f,White14,false,TextAnchor.UpperLeft,true);
        }
        // The friend's car on the town's own maps.
        partial void ErrandsMap(in Valley.MapView view){
            if(!live14||Event.current.type!=EventType.Repaint)return;
            if(meetAt14!=null){
                var g=view.Project(meet14);
                if(view.Inside(g,8)){Circle(g,view.small?7:10,Milk,dot);Circle(g,view.small?5:7.5f,Red14,dot);}
            }
            if(rideCar14==null||!ride14.Wanted||aboard14)return;
            var p=view.Project(rideCar14.lane);
            float r=view.small?7:11;
            if(view.small)p=new Vector2(Mathf.Clamp(p.x,r,view.width-r),Mathf.Clamp(p.y,r,view.height-r));
            else if(!view.Inside(p,12))return;
            Circle(p,r+1.5f,Milk,dot);Circle(p,r,friend14.paint.grayscale>.6f?friend14.tint:friend14.paint,dot);Circle(p,r*.72f,Color.white,Icons14.Car);
        }
    }
}
