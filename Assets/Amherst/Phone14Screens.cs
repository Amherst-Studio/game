using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Amherst.WorldData;

namespace Amherst
{
    // All apps use the same 236 x 516 points inside the handset.
    public sealed partial class Homecoming
    {
        const float PhoneWide14=252,PhoneHigh14=532,Rim14=8;
        const float SheetWide14=PhoneWide14-2*Rim14,SheetHigh14=PhoneHigh14-2*Rim14;
        static readonly Color Ground14=new Color(.045f,.055f,.075f),Card14=new Color(.115f,.135f,.17f),Lit14=new Color(.20f,.235f,.29f),
            White14=new Color(.965f,.97f,.98f),Dim14=new Color(.62f,.67f,.74f),Green14=new Color(.20f,.74f,.42f),Red14=new Color(.90f,.27f,.25f),Blue14=new Color(.25f,.52f,.93f);
        static readonly string[] AppName14={"Contacts","Messages","Map","Camera","Vehicles","Settings","Market","Travelers","Quad","Quests","Friends"};
        static readonly Color[] AppColor14={new Color(.20f,.66f,.42f),new Color(.24f,.50f,.92f),new Color(.93f,.60f,.17f),new Color(.40f,.43f,.50f),new Color(.62f,.17f,.24f),new Color(.36f,.40f,.62f),new Color(.18f,.42f,.34f),new Color(.10f,.53f,.52f),new Color(.42f,.22f,.64f),new Color(.20f,.28f,.38f)};
        static readonly string[] RingName14={"Single","Double","Triple"};
        Rect glass14;
        double hudCost14;long hudHeap14;int hudRuns14;

        const float GlassCorner14=27;

        // Seat prompts and pocket notifications are part of the display during play.
        partial void ErrandsHud(){
            if(!live14)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp(),bytes=testing?GC.GetAllocatedBytesForCurrentThread():0;
            SeatHud14();
            ReadSlip88();
            Market15BannerTick();FeedBannerTick21();
            if(lift14<=0){Banner14();Market15DrawBanner();FeedDrawBanner21();}
            else if(i5bApp!=null)i4Layer.Block(i5bDisplay.x/scale,i5bDisplay.y/scale,i5bDisplay.width/scale,i5bDisplay.height/scale,0,Color.white,i5bTexture);
            if(testing){hudHeap14=i5bBytes+GC.GetAllocatedBytesForCurrentThread()-bytes;hudRuns14++;}
            hudCost14=i5bTime+(System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        void Phone14(){
            i5bSheet.Begin();
            var show=Showing14;
            I5bVisible(i5bBack,show!=Screen14.Home&&show!=Screen14.Call);
            I5bVisible(i5bBar,show!=Screen14.Call);
            I5bVisible(i5bThread,show==Screen14.Thread);
            if(show==Screen14.Home)Home14();
            else if(show==Screen14.Call)Call14();
            else{
                switch(show){
                    case Screen14.Friends132:Talk132List();break;
                    case Screen14.Talk132:Talk132Screen();break;
                    case Screen14.Contacts:People14(false);break;
                    case Screen14.Messages:People14(true);break;
                    case Screen14.Friend:FriendCard14();break;
                    case Screen14.Where:Places14();break;
                    case Screen14.Map:MapApp14();break;
                    case Screen14.Thread:Thread14();break;
                    case Screen14.Settings:Settings14();break;
                    case Screen14.Giver:Giver47();break;
                    case Screen14.Journal:Journal31();break;
                    case Screen14.Vehicles:Vehicles14();break;
                    case Screen14.Market:Market15Draw();break;
                    case Screen14.Feed:FeedDraw21();break;
                }
            }
            i5bSheet.End();
            I5bText(i5bClock,Clock14());
            I5bVisible(i5bSilent,silent14);
        }
        Texture2D Sky14(){
            if(Valley.Rain>.3f)return Icons14.Rain;
            if(Valley.Weather==3)return Icons14.Fog;
            if(Valley.Weather==1)return Icons14.Cloud;
            return Valley.Night>.5f?Icons14.Moon:Icons14.Sun;
        }
        const float HomeGridTop14=SheetHigh14-292,HomeGridStep14=84,Tile14=46;
        internal static Rect Phone14GlassSheet=>new Rect(0,0,SheetWide14,SheetHigh14);
        internal static Rect Phone14BarSheet=>new Rect(SheetWide14*.5f-60,SheetHigh14-22,120,22);
        internal static void Home14AppOrigin(int i,out float x,out float y){
            const int across=4;
            float gap=(SheetWide14-across*Tile14)/(across+1);
            x=gap+(i%across)*(Tile14+gap);
            y=HomeGridTop14+(i/across)*HomeGridStep14;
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
                rideName=new Rect(66,146,150,19),
                rideEta=new Rect(66,166,150,18)
            };
        }
        internal static Phone14AppLayout Phone14ComputeAppLayout(int i){
            Home14AppOrigin(i,out float x,out float y);
            return new Phone14AppLayout{
                focus=new Rect(x-4,y-4,Tile14+8,Tile14+8),
                tile=new Rect(x,y,Tile14,Tile14),
                icon=new Rect(x+9,y+9,28,28),
                label=new Rect(x-4,y+50,Tile14+8,16),
                badge=new Rect(x+32,y-4,18,18),
                touch=new Rect(x,y,Tile14,66)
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
            else Bus30Card();
            int f=focus14[0];
            for(int i=0;i<Rows14();i++){
                var A=Phone14ComputeAppLayout(i);
                Block14(A.focus.x,A.focus.y,A.focus.width,A.focus.height,19,f==i?new Color(1,1,1,.92f):Color.clear,null,2.4f);
                Block14(A.tile.x,A.tile.y,A.tile.width,A.tile.height,14.5f,i==10?Green14:AppColor14[i],Icons14.Shade);
                var icon=i==0?Icons14.Call:i==1?Icons14.Chat:i==2?Icons14.Pin:i==3?Icons14.Camera:i==4?Icons14.Car:i==5?Icons14.Gear:i==6?Icons14.Market:i==7?Icons14.Wheel:Icons14.Quad;
                Mark14(i==10?Icons14.Chat:i==9?Icons14.Quests74:icon,A.icon.x,A.icon.y,A.icon.width,Color.white);
                Word14(AppName14[i],A.label.x,A.label.y,A.label.width,A.label.height,f==i?11.5f:10.5f,White14,f==i,TextAnchor.MiddleCenter,ellipsis:true);
                int fresh=i==1?Unread14(-1):i==9?MissedCount47():0;
                if(fresh>0){Block14(A.badge.x,A.badge.y,A.badge.width,A.badge.height,9,Red14);Word14(Digit14(fresh),A.badge.x,A.badge.y,A.badge.width,A.badge.height,10.5f,White14,true,TextAnchor.MiddleCenter);}
                else if(i==8&&FeedUnread21()>0)Block14(A.badge.x+2,A.badge.y+2,12,12,6,Red14);
                Touch14(i,A.touch.x,A.touch.y,A.touch.width,A.touch.height);
            }
        }
        static readonly string[] digits14={"0","1","2","3","4","5","6","7","8","9","9+"};
        static string Digit14(int n)=>digits14[Mathf.Clamp(n,0,10)];
        int Unread14(int friend){int n=0;for(int i=0;i<messages14.Count;i++)if(!messages14[i].read&&!messages14[i].mine&&(friend<0||messages14[i].friend==friend))n++;return n;}
        void Face14(Friends14.Friend14 f,float x,float y,float size,float letters){
            if(Danny27Face(i5bSheet,f,x,y,size))return;
            Block14(x,y,size,size,size*.5f,f.tint,Icons14.Shade);
            Word14(f.initials,x,y,size,size,letters,White14,true,TextAnchor.MiddleCenter);
        }
        void Head14(string title){
            Mark14(Icons14.Prev,13,41,16,White14);
            Word14(title,32,36,SheetWide14-50,26,17,White14,true);
        }
        void Row14(int row,float y,float h,bool on){
            Block14(10,y,SheetWide14-20,h,12,on?Lit14:Card14);
            Block14(10,y,SheetWide14-20,h,12,on?new Color(1,1,1,.55f):Color.clear,null,1.3f);
            Touch14(row,10,y,SheetWide14-20,h);
        }
        void People14(bool threads){
            Head14(threads?"Messages":"Contacts");
            int f=focus14[(int)Showing14];
            int calls=threads?Calls47():coop16On?1:0,count=calls+Friends14.All.Count;
            int top=Mathf.Clamp(f-3,0,Mathf.Max(0,count-7));
            for(int row=top;row<count&&row<top+7;row++){
                float y=74+(row-top)*60;
                Row14(row,y,54,f==row);
                if(!threads&&row<calls){
                    Mark14(Icons14.Chat,25,y+14,26,Green14);
                    Word14("Friends",68,y+6,144,22,15,White14,true);
                    Word14("Call or video call",68,y+27,144,18,12,Mint);
                    continue;
                }
                if(row<calls){CallRow47(CallAt47(row),y);continue;}
                int i=row-calls;
                var p=Friends14.All[i];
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
                Block14(x-5,y-5,62,62,31,f==row?new Color(1,1,1,.9f):Color.clear,null,2.2f);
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
            const float step=58;float room=SheetHigh14-74-20;
            float want=Mathf.Clamp(f*step-room*.45f,0,Mathf.Max(0,n*step-room));
            ref float roll=ref scroll14[(int)Screen14.Where];
            roll=Mathf.Lerp(roll,want,1-Mathf.Exp(-Time.unscaledDeltaTime*14));
            if(far14==null||Time.unscaledTime>farAt14+2){
                far14??=new string[data.stops.Length+2];farAt14=Time.unscaledTime;
                for(int i=0;i<data.stops.Length;i++)far14[i]=DistanceText(Vector2.Distance(player,data.stops[i].position));
                far14[data.stops.Length+1]=DistanceText(Vector2.Distance(player,Store30.Door));
                far14[data.stops.Length]=target>=0?DistanceText(Vector2.Distance(player,Destination(target).position)):"";
            }
            Open14(0,70,SheetWide14,SheetHigh14-70-20);
            for(int i=0;i<n;i++){
                float y=4+i*step-roll;
                if(y<-step||y>SheetHigh14)continue;
                int row=WhereRow14(i);
                bool dull=row==0&&target<0;
                Row14(i,y,54,f==i);
                Block14(18,y+13,28,28,14,row==-1?Red14:row==0?AppColor14[2]:row==1?AppColor14[4]:new Color(.27f,.32f,.40f));
                Mark14(row==1?Icons14.Wheel:row==-1?Icons14.Car:Icons14.Pin,24,y+19,16,Color.white);
                bool store=row==data.stops.Length+2;
                string title=row==-1?"Let me out here":row==0?target<0?"No pin on the map":"The pin on my map":row==1?"Just drive around":store?Store30.Title:data.stops[row-2].name;
                string under=row==-1?"next good spot":row==0?target<0?Pad16Hints.Either("{Map} opens the big map","{OpenMap} opens the big map"):Destination(target).name:row==1?"no plan, see the valley":store?"Hampshire Mall, Hadley, 9 to 21":data.stops[row-2].area;
                // A custom pin puts the long street name on the second line.
                bool pinMiles=row==0&&target>=0;
                Word14(title,54,y+2,SheetWide14-(pinMiles?116:70),18,12.5f,dull?Dim14:White14,true);
                Word14(dull?Pad16.Text(under):under,54,y+20,SheetWide14-(row>=2?116:70),32,10.5f,Dim14,wrap:true);
                if(row>=2||pinMiles){
                    int index=store?data.stops.Length+1:pinMiles?data.stops.Length:row-2;
                    Word14(far14[index],SheetWide14-62,y+(pinMiles?2:20),46,pinMiles?18:32,10.5f,Dim14,true,TextAnchor.MiddleRight);
                }
            }
            I5bEndViewport();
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
        bool i5bMissingMap;
        void MapApp14(){
            const float Head=66;float high=SheetHigh14-(ride14.Wanted?92:26);
            Open14(0,Head,SheetWide14,high-Head);
            var centre=player;float zoom=.40f;
            bool car=rideCar14!=null&&ride14.Wanted;
            if(car&&!aboard14){
                // Both in the picture: the player and the car, or the corner to walk to.
                var other=meetAt14!=null&&ride14.state==Ride14.Waiting?meet14:rideCar14.lane;
                centre=(player+other)*.5f;
                float span=Mathf.Max(60,Mathf.Max(Mathf.Abs(player.x-other.x)/SheetWide14,Mathf.Abs(player.y-other.y)/(high-Head-24))*1.35f*SheetWide14);
                zoom=Mathf.Min(1.1f,SheetWide14/span);
            }
            bool waypoint=target>=0||missions13Aiming;
            Vector2 goal=target==PinId?pin==pad30Placed?pad30PinAim:pin.position:
                missions13Aiming?present74&&!Running74?quest74.at:missions13RouteTo:target>=0?Destination(target).position:player;
            if(waypoint){
                var delta=goal-centre;
                zoom=Mathf.Min(zoom,(SheetWide14*.5f-14)/(Mathf.Abs(delta.x)+.01f));
                zoom=Mathf.Min(zoom,((high-Head)*.5f-14)/(Mathf.Abs(delta.y)+.01f));
            }
            var mid=new Vector2(SheetWide14*.5f,.5f*(high-Head));
            Vector2 Put(Vector2 p)=>mid+(p-centre)*zoom;
            Vector2 low=centre-mid/zoom,top=centre+mid/zoom;
            bool fine=low.x>=-4608&&low.y>=-5184&&top.x<=5632&&top.y<=5056;
            var from=fine?new Vector2(-4608,-5184):new Vector2(-10800,-9300);var size=fine?new Vector2(10240,10240):new Vector2(32768,23440);
            var a=Put(from);var b=Put(from+size);
            var map=fine?central:atlas;
            if(low.y<Lake27Data.Seam&&Lake27MapPicture()){a=Put(Lake27MapFrom);b=Put(Lake27MapFrom+Lake27MapSize);Block14(a.x,a.y,b.x-a.x,b.y-a.y,0,Color.white,Lake27MapPicture());a=Put(from);b=Put(from+size);}
            if(map)Block14(a.x,a.y,b.x-a.x,b.y-a.y,0,Color.white,map);
            else if(!i5bMissingMap){
                Debug.LogError("Missing phone map texture in Resources: "+(fine?"Central":"PioneerValley"));
                i5bMissingMap=true;
            }
            if(car&&track14!=null&&!stand14){
                float end=roam14?Mathf.Min(track14.Length,s14+500):stop14;
                float gap=Mathf.Max(3.2f/zoom,(end-s14)/260);
                for(float s=s14;s<end;s+=gap){
                    var p=Put(track14.Sample(s,out _,out _,out _));
                    if(p.x>-4&&p.y>-4&&p.x<SheetWide14+4&&p.y<high+4)Dot14(p,2.7f,friend14.tint);
                }
                if(!roam14){var g=Put(track14.goal);Dot14(g,7,Color.white);Dot14(g,5,friend14.tint);}
            }
            {var g=Put(Store30.Door);
                if(g.x>0&&g.y>0&&g.x<SheetWide14&&g.y<high-Head){Dot14(g,6,Color.white);Dot14(g,4.6f,new Color(.12f,.42f,.3f));}}
            if(meetAt14!=null){var g=Put(meet14);Dot14(g,8,Color.white);Dot14(g,6,Red14);}
            for(int yard=0;yard<2;yard++){
                if(!Factions28Known(yard))continue;
                var g=Put(Factions28Page.Centre[yard]);
                if(g.x>0&&g.y>0&&g.x<SheetWide14&&g.y<high-Head){Dot14(g,6,Color.white);Dot14(g,4.6f,Factions28Colour(yard));}
            }
            if(coop16On)for(int seat=0;seat<coop16Guests.Length;seat++){
                if(!Coop16Player(seat,out var peerMap,out var colour))continue;
                var dot=Put(peerMap);Dot14(dot,7,Color.white);Dot14(dot,5,colour);
            }
            Collect31();
            if(car){
                var g=Put(rideCar14.lane);Dot14(g,13,Color.white);Dot14(g,11.4f,friend14.paint.grayscale>.6f?friend14.tint:friend14.paint);
                float w=15;Mark14(Icons14.Car,g.x-w*.5f,g.y-w*.5f,w,Color.white);
            }
            var symbols=i5bSheet.Element<Symbols31>(0,0,SheetWide14,high-Head);
            symbols.Begin();
            foreach(var m in marks31){
                if(!Visible31(m))continue;
                var pt=Put(m.at);
                if(pt.x>0&&pt.x<SheetWide14&&pt.y>0&&pt.y<high-Head)symbols.Add(m.kind,pt,m.tracked74?12:m.Rim?8:6,m.Alpha,stack:m.count);
            }
            if(waypoint&&(!present74||(goal-quest74.at).sqrMagnitude>4))symbols.Add(Kind31.Goal,Put(goal),10,focus:true);
            symbols.Player(Put(player),Facing31,9);symbols.Finish();
            I5bEndViewport();
            Head14("Map");
            if(!ride14.Wanted)return;
            Face14(friend14,16,high+4,34,13.5f);
            Word14(friend14.nickname,60,high+2,100,19,13.5f,White14,true);
            Word14(Eta14(),60,high+20,SheetWide14-68,17,11.5f,Dim14);
            float yy=high+44;
            Row14(0,yy,30,true);
            Word14(Riding14?"Change destination":"Never mind",0,yy,SheetWide14,30,12.5f,White14,true,TextAnchor.MiddleCenter);
        }
        void Dot14(Vector2 p,float r,Color c)=>Mark14(Icons14.Disc,p.x-r,p.y-r,2*r,c);
        void Thread14(){
            var p=Friends14.All[chosen14];
            Head14(p.nickname);
            // Column-reverse anchors the latest bubble at the bottom. Even a
            // single line plus its timestamp takes more than 40 points.
            int used=0;
            for(int i=messages14.Count-1;i>=0&&used<24;i--){
                var m=messages14[i];
                if(m.friend!=chosen14)continue;
                I5bMessage(used++,m.text,m.mine,"bubble");
                I5bMessage(used++,m.when,m.mine,"time");
            }
            for(int i=used;i<i5bThread.childCount;i++)I5bVisible(i5bThread[i],false);
            if(used==0)Word14("No messages yet",0,220,SheetWide14,24,13,Dim14,false,TextAnchor.MiddleCenter);
        }
        void I5bMessage(int index,string value,bool mine,string kind){
            if(index==i5bThread.childCount){
                var item=new Label{enableRichText=false,pickingMode=PickingMode.Ignore};
                item.AddToClassList(kind);
                i5bThread.Add(item);
            }
            var label=(Label)i5bThread[index];
            I5bVisible(label,true);
            I5bText(label,value);
            label.EnableInClassList("mine",mine);
        }
        void Settings14(){
            Head14("Settings");
            int f=focus14[(int)Screen14.Settings];
            for(int i=0;i<4;i++){
                float y=74+i*58;
                Row14(i,y,52,f==i);
                Word14(i==0?"Ring tone":i==1?"Background":i==2?"Silent":"Markers",22,y+(i==2?0:7),150,i==2?52:20,14,White14,true);
                if(i==3)Word14(modes31[mode31],22,y+26,180,17,11.5f,Dim14);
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
                Block14(10,324,SheetWide14-20,96,12,new Color(.36f,.12f,.13f));
                Word14("Contacts could not be read",22,330,SheetWide14-44,20,12.5f,White14,true);
                Word14(Friends14.trouble,22,350,SheetWide14-44,64,11,White14,false,TextAnchor.UpperLeft,true);
            }
        }
        void Vehicles14(){
            Head14("My vehicles");
            int f=focus14[(int)Screen14.Vehicles];
            for(int i=0;i<OwnCount78;i++){
                float y=74+i*64;
                Row14(i,y,58,f==i);
                Block14(20,y+10,38,38,10,OwnRow78==i?AppColor14[4]:new Color(.27f,.32f,.40f),Icons14.Shade);
                Mark14(Icons14.Car,28,y+18,22,Color.white);
                Word14(NameOf78(ModelAt78(i)),68,y+10,150,20,14,White14,true);
                Word14(OwnRow78!=i?"Switch to this car":walking||street13Other?"Route to parked car":"Currently driving",68,y+29,150,18,11.5f,Dim14);
            }
        }
        // A message while the phone is in the pocket.
        void Banner14(){
            if(banner14==null||bannerTime14>6.2f)return;
            float t=Mathf.Clamp01(bannerTime14*4)*Mathf.Clamp01((6.2f-bannerTime14)*4);t=t*t*(3-2*t);
            var f=Friends14.All[banner14.friend];
            float w=318,h=62,x=W-w*t-26*t,y=BannerTop88;
            i4Layer.Block(x,y+3,w,h,17,new Color(0,0,0,.25f));
            i4Layer.Block(x,y,w,h,16,new Color(.05f,.062f,.085f,.95f));
            if(!Danny27Face(i4Layer,f,x+12,y+12,38)){
                i4Layer.Block(x+12,y+12,38,38,19,f.tint,Icons14.Shade);
                i4Layer.Word(f.initials,x+12,y+12,38,38,15,White14,"heavy",TextAnchor.MiddleCenter);
            }
            i4Layer.Word(f.nickname,x+60,y+7,170,18,13,White14,"heavy");
            i4Layer.Word(Pad16.Text(Pad16Hints.Either("{Phone} phone","{Raise} phone")),x+w-86,y+7,72,18,10.5f,Dim14,"heavy",TextAnchor.MiddleRight);
            i4Layer.Word(banner14.text,x+60,y+23,w-74,35,12.5f,White14,null,TextAnchor.UpperLeft,true);
        }
    }
}
