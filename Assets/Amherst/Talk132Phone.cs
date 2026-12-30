using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal bool Talk132OnPhone=>Showing14==Screen14.Talk132||Showing14==Screen14.Friends132;
        bool Talk132EarPose=>walking&&!Coop16Riding&&!aboard14&&!Bike29Riding&&!TriumphRiding&&
            (talk132Call!=0||talk132Outgoing>=0)&&talk132Video==0&&!talk132Speaker;
        int talk132AnswerFrame=-1;
        bool talk132ReleaseButtons;
        internal bool Talk132Answering=>talk132AnswerFrame==Time.frameCount||
            talk132Incoming>=0&&page==0&&!typing&&!window16&&!cleanFrame&&!inspecting;
        internal bool Talk132OwnButtons{
            get{
                if(talk132ReleaseButtons&&!Actions.Held(Cmd.Accept)&&!Actions.Held(Cmd.Return))talk132ReleaseButtons=false;
                return talk132ReleaseButtons||Talk132Answering&&(Actions.Tap(Cmd.Accept)||Actions.Tap(Cmd.Return));
            }
        }
        readonly int[] talk132List=new int[4];

        int Talk132Friends(){
            int n=0;
            for(int id=0;id<coop16Guests.Length;id++)
                if(id!=Coop16Me&&Talk132Live(id)&&(talk132Call&(1<<id))==0)talk132List[n++]=id;
            return n;
        }

        void Talk132List(){
            Head14(talk132Call==0?"Friends":"Add to call");
            int n=Talk132Friends();
            if(n==0)Word14(talk132Call==0?"Waiting for friends":"Everyone is here",10,150,216,48,16,Dim14,true,TextAnchor.MiddleCenter);
            for(int i=0;i<n;i++){
                float y=80+i*112;
                int id=talk132List[i];
                Block14(10,y,216,102,15,Card14);
                Block14(23,y+14,12,12,6,coop16Colors[id]);
                Word14(Talk132Name(id),45,y+4,168,32,16,White14,true,ellipsis:true);
                Talk132Button(2*i,"Call",16,y+44,97,Green14);
                Talk132Button(2*i+1,"Video call",119,y+44,100,Blue14);
            }
            if(talk132Mode==0)Word14("Voice is off in Options",12,435,212,30,13,Gold,true,TextAnchor.MiddleCenter);
        }

        void Talk132Dial(int row){
            if(row<0||row>=Talk132Friends()*2)return;
            if(talk132Outgoing>=0||talk132Incoming>=0||ride14.OnCall){Tell("Line busy.");return;}
            Talk132Command((row&1)==0?Talk132Op.Dial:Talk132Op.Video,talk132List[row/2]);
        }

        void Talk132Press(int row){
            if(talk132Call==0){Talk132Command(Talk132Op.Cancel);return;}
            switch(row){
                case 0:if(talk132MicMuted)talk132MicMuted=false;else talk132Mute=!talk132Mute;break;
                case 1:talk132Speaker=!talk132Speaker;break;
                case 2:Talk132Command(Talk132Op.Camera);break;
                case 3:
                    if(talk132Outgoing>=0)Talk132Command(Talk132Op.Cancel);
                    else Go14(Screen14.Friends132);
                    break;
                case 4:Lower14();break;
                case 5:Talk132Command(Talk132Op.Leave);break;
            }
        }

        void Talk132Button(int row,string title,float x,float y,float width,Color color){
            bool active=row==focus14[(int)Showing14];
            Block14(x,y,width,46,14,color);
            Block14(x,y,width,46,14,active?White14:Color.clear,null,2);
            Word14(title,x,y,width,46,13,White14,true,TextAnchor.MiddleCenter);
            Touch14(row,x,y,width,46);
        }

        static readonly string[] talk132Digits={"0","1","2","3","4","5","6","7","8","9"};
        void Talk132Time(){
            int time=Mathf.Max(0,(int)(Coop16Now-talk132Started));
            for(int i=4;i>=0;i--){
                int radix=i==3?6:10;
                Word14(i==2?":":talk132Digits[time%radix],146+i*13,36,13,26,16,Mint,true,TextAnchor.MiddleCenter);
                if(i!=2)time/=radix;
            }
        }

        // Keep faces in proportion in portrait previews and square group tiles.
        sealed class Talk132Picture : UnityEngine.UIElements.Image {
            public Talk132Picture(){scaleMode=ScaleMode.ScaleAndCrop;}
        }
        static void Talk132Draw(ScreenLayer layer,Texture texture,float x,float y,float w,float h){
            var image=layer.Element<Talk132Picture>(x,y,w,h);
            if(image.image!=texture)image.image=texture;
        }
        void Talk132Tile(int id,float x,float y,float w,float h,bool small=false){
            var picture=(talk132Video&(1<<id))!=0?Selfie132Picture(id):null;
            Block14(x,y,w,h,13,Card14);
            if(picture)Talk132Draw(i5bSheet,picture,x,y,w,h);
            else{
                float size=Mathf.Min(w*.42f,h*.37f);
                Block14(x+(w-size)*.5f,y+(h-size)*.43f,size,size,size*.5f,coop16Colors[id],Icons14.Shade);
                Mark14(Icons14.Call,x+w*.5f-size*.23f,y+(h-size)*.43f+size*.27f,size*.46f,White14);
            }
            if(!small){
                Block14(x+5,y+h-29,w-10,24,9,new Color(.02f,.04f,.06f,.8f));
                Word14(id==Coop16Me?"You":Talk132Name(id),x+9,y+h-29,w-18,24,12,White14,true,TextAnchor.MiddleCenter,ellipsis:true);
            }
            Block14(x,y,w,h,13,Talk132Speaking(id)?Green14:Color.clear,null,1.5f+Talk132Level(id)*2);
        }

        void Talk132Screen(){
            Head14(talk132Call==0?"Calling…":"On call");
            if(talk132Call==0){
                if(talk132Outgoing>=0)Talk132Tile(talk132Outgoing,12,78,212,308);
                Talk132Button(0,"Hang up",33,423,170,Red14);return;
            }
            Talk132Time();
            int count=Count(talk132Call),tile=0;
            for(int id=0;id<coop16Guests.Length;id++){
                if((talk132Call&(1<<id))==0)continue;
                if(count==2){
                    if(id!=Coop16Me)Talk132Tile(id,5,68,226,253);
                }else{
                    float x=count==3&&tile==2?62:6+114*(tile%2);
                    Talk132Tile(id,x,68+128*(tile/2),110,124);
                }
                tile++;
            }
            if(count==2&&talk132Video!=0)Talk132Tile(Coop16Me,161,76,62,85,true);
            string hint=talk132Outgoing>=0?Talk132Name(talk132Outgoing):talk132Mode==0?"Voice is off":
                talk132Mute||talk132MicMuted?"Muted":"They can hear you";
            Word14(hint,8,322,220,23,12,Mint,true,TextAnchor.MiddleCenter,ellipsis:true);
            bool muted=talk132Mute||talk132MicMuted;
            Talk132Button(0,muted?"Unmute":"Mute",9,346,106,muted?Red14:Lit14);
            Talk132Button(1,"Speaker",121,346,106,talk132Speaker?Blue14:Lit14);
            Talk132Button(2,"Video",9,396,106,(talk132Video&(1<<Coop16Me))!=0?Green14:Lit14);
            Talk132Button(3,talk132Outgoing>=0?"Cancel":"Add",121,396,106,Lit14);
            Talk132Button(4,"Minimize",9,446,106,Lit14);
            Talk132Button(5,"Hang up",121,446,106,Red14);
        }

        void Talk132Answer(double now){
            if(talk132Incoming<0)return;
            if(ride14.OnCall||GiverCall74&&up14){
                if(now>=talk132LeaveAt){Talk132Command(Talk132Op.Decline);talk132LeaveAt=now+.5;}
                return;
            }
            if(now>=talk132RingAt){
                if(!silent14)voice14?.Ring(ring14Kind);
                talk132RingAt=now+4;
            }
            if(!Talk132Answering)return;
            bool accept=Actions.Tap(Cmd.Answer1)||Actions.Tap(Cmd.Accept);
            bool decline=Actions.Tap(Cmd.Answer2)||Actions.Tap(Cmd.Return);
            if(Actions.Tap(Cmd.Primary)){
                var mouse=Actions.Vector(Cmd.Pointer);
                float x=mouse.x/scale-W*.5f,y=(Screen.height-mouse.y)/scale-(H-340);
                if(Mathf.Abs(x)<280&&y>=178&&y<234){accept=y<208;decline=!accept;}
            }
            if(!accept&&!decline)return;
            talk132ReleaseButtons=Actions.Held(Cmd.Accept)||Actions.Held(Cmd.Return);
            talk132AnswerFrame=Time.frameCount;
            Talk132Command(accept?Talk132Op.Accept:Talk132Op.Decline);
        }

        void Talk132Bars(float x,float y,float level){
            float h=4+level*11;
            Fill(x,y+6,3,4,Mint);Fill(x+5,y+8-h*.5f,3,h,Mint);Fill(x+10,y+4,3,8,Mint);
        }

        void Talk132Hud(){
            if(!coop16On)return;
            if(Coop16Now<talk132Sent){
                Fill(24,54,94,26,Ink);
                Talk132Bars(34,59,talk132Meter);
                Text("LIVE",58,54,54,26,14,Mint,bold);
            }
            if(talk132Incoming>=0&&Talk132Answering){
                Talk132Card(W*.5f-300,H-340,Talk132Name(talk132Incoming),
                    talk132RingingVideo?"Video call. Accept to share your camera.":"Incoming voice call",
                    talk132Call!=0?Pad16Hints.Either("{Answer1}  Merge calls","{Accept}  Merge calls"):
                    Pad16Hints.Either("{Answer1}  Accept","{Accept}  Accept"),
                    Pad16Hints.Either("{Answer2}  Decline","{Return}  Decline"));
            }else if(!up14&&talk132Call!=0){
                float x=W-206,y=78;
                Fill(x,y,180,36,Ink);
                Text(Pad16.Text(Pad16Hints.Either("{Phone}  On call","{Raise}  On call")),x+12,y,155,36,15,Mint,bold);
                if(walking&&!aboard14&&!Coop16Riding&&talk132Video!=0){
                    int tile=0;
                    for(int id=0;id<coop16Guests.Length;id++){
                        if(id==Coop16Me||(talk132Video&(1<<id))==0)continue;
                        var picture=Selfie132Picture(id);
                        if(picture)Talk132Draw(i4Layer,picture,x+60*tile++,y+37,59,80);
                    }
                }
            }
        }
    }
}
