using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Pad16Host
    {
        internal bool hold81;
        internal void Tug81()=>Pad16Pulse(.56f,.34f,.13f);
    }
    public sealed partial class Homecoming
    {
        const float Round81=2.45f;
        Dog81 event81;
        int round81,token81,taps81,tug81;
        bool turned81,answered81,slow81;
        float elapsed81,held81;
        bool Right81=>((token81+round81)&1)!=0;
        bool Hold81=>Pad16.Host!=null&&Pad16.Host.hold81;
        void Resume81(){
            if(!slow81)return;
            if(Time.timeScale==.6f)Time.timeScale=1;
            if(p1ResumeScale==.6f)p1ResumeScale=1;
            slow81=false;
        }
        void StopEvent81(){
            Resume81();event81=null;
        }
        void Input81(){
#if AMHERST_TESTS
            if(freeze81&&!keys81)return;
#endif
            if(live81==0&&event81==null)return;
            Dog81 bite=null;
            foreach(var d in dogs81)
                if(d.mode81==DogMode81.Bite&&d.slot81<0&&d.seat81==Coop16Me)bite=d;
            if(bite==null||LocalSafe81){StopEvent81();return;}
            if(event81!=bite||round81!=bite.round81||token81!=bite.token81){
                event81=bite;round81=bite.round81;token81=bite.token81;
                elapsed81=held81=taps81=0;tug81=-1;answered81=turned81=false;
                if(!coop16On&&Time.timeScale==1&&round81==0){Time.timeScale=.6f;slow81=true;}
                Guns27Holster();street13Swing=-1;
                if(round81==0&&Move10Active&&m10State==M10.Ground){
                    m10State=M10.Stagger;m10Time=0;m10Length=.26f;m10Impact=1;m10Vel=Direction(bite.yaw81)*.7f;
                }
            }
            heat21Claim=Time.frameCount;
            if(answered81)return;
            float x=Switch30Stick.x;
            if(I1Held(Cmd.Left))x=-1;
            if(I1Held(Cmd.Right))x=1;
            UpdateRing81(Time.unscaledDeltaTime,x,I1Tap(Cmd.Interact),I1Held(Cmd.Interact));
        }
        void UpdateRing81(float dt,float x,bool tap,bool held){
            elapsed81+=dt;
            if(elapsed81>=.7f)Resume81();
            int tug=(int)(elapsed81/.45f);
            if(tug!=tug81){tug81=tug;Pad16.Host?.Tug81();}
            if(!turned81)turned81=(Right81?x:-x)>.52f;
            else if(Hold81){
                held81=held?held81+dt:0;
                taps81=Mathf.Min(3,(int)(held81/.24f));
            }else if(tap)taps81++;
            if(taps81<3&&elapsed81<Round81)return;
            answered81=true;Resume81();
            int result=taps81>=3?1:2;
            if(coop16Client)Answer81(event81,result);
            else event81.result81=result;
        }
        void Resolve81(Dog81 d,float dt){
            if(d.slot81>=0){
                if(d.time81<3)return;
                var f=folks[d.slot81];
                Guns27ShooterDown(d.slot81,d.id81);
                for(int i=0;i<street13People.Length;i++)
                    if(street13People[i].mode!=0&&street13People[i].id==d.id81)street13People[i]=default;
                var m=Factions28Whose(d.slot81);
                if(m!=null){m.outOfFight=true;m.target=-1;m.arm=Faction28Arm.None;m.pace=0;m.pose=Life21Pose.HandsUp;}
                f.pinned=false;f.gawk=4;f.flee=0;
                if(FootUp76(d.officer81))FootCall76(d.officer81,"police.dog.praise",3);
                Change81(d,DogMode81.Guard);return;
            }
            if(d.result81==0&&d.time81<Round81+(coop29Away?1.25f:.35f))return;
            if(d.result81==1){
                d.goal81=d.map81-Direction(d.yaw81)*1.5f;
                if(!OpenStep65(d.goal81))d.goal81=d.map81;
                Change81(d,DogMode81.Toss);return;
            }
            Street13Hurt(6/Street13Tough);
            d.result81=0;d.time81=0;dirty81=true;
            if(++d.round81<3)return;
            Recall81(d);
            foreach(var o in street13Officers)
                if(FootUp76(o)&&street13Cops[o.cop].who==d.seat81&&(o.map-player).sqrMagnitude<=4){
                    Street13Begin(2);break;
                }
        }
        void Ring81(){
            if(event81==null||answered81||!GameOwnsInput)return;
            string line=!turned81?(Right81?(Pad16.UsingPad?"{Move} MOVE RIGHT":"{Right} MOVE RIGHT"):
                (Pad16.UsingPad?"{Move} MOVE LEFT":"{Left} MOVE LEFT")):
                Hold81?"HOLD {Use} TO SHAKE FREE":"TAP {Use} THREE TIMES";
            ArrestPrompt81(line);
            float radius=Mathf.Lerp(30,12,Mathf.Clamp01(elapsed81/Round81));
            var p=new Vector2(W*.5f,H-201);
            Circle(p,radius,Gold,heat21Ring);
            for(int i=-1;i<=1;i++)Circle(p+Vector2.right*i*8,3,i+1<taps81?Mint:Milk,dot);
        }
        void ArrestPrompt81(string line){
            Fill(W*.5f-150,H-162,300,34,Ink);Fill(W*.5f-150,H-162,3,34,Gold);
            Center(Pad16.Text(line),W*.5f-150,H-162,300,34,15,Milk,bold);
        }
    }
}
