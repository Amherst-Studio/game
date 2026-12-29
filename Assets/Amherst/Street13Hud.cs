using UnityEngine;
using static Amherst.WorldData;

// Stars, cash and health under the title at the top right, the money ticks, the two
// outcomes. On the 1280x720 panel, as Dashboard.cs.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Texture2D street13Star;
        float street13Flash,street13TickClock;
        string street13CashText="$0",street13TickText="";
        int street13TickSum,shownStars76;

        void Street13HudStart(){
            const int size=48;
            street13Star=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var corner=new Vector2[10];
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI/5,r=i%2==0?23:10;
                corner[i]=new Vector2(size*.5f+Mathf.Sin(a)*r,size*.5f+Mathf.Cos(a)*r);
            }
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int hit=0;
                // Four samples a pixel for a soft edge.
                for(int s=0;s<4;s++){
                    var p=new Vector2(x+.25f+.5f*(s%2),y+.25f+.5f*(s/2));
                    bool inside=false;
                    for(int i=0,j=9;i<10;j=i++){
                        var a=corner[i];var b=corner[j];
                        if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                    }
                    if(inside)hit++;
                }
                pixels[y*size+x]=new Color32(255,255,255,(byte)(hit*255/4));
            }
            street13Star.SetPixels32(pixels);street13Star.Apply(false,true);
            StreetWallet.Changed+=Street13CashChanged;
            Street13CashChanged(0,null);
        }
        void Street13HudDispose(){
            StreetWallet.Changed-=Street13CashChanged;
            if(street13Star)Destroy(street13Star);
        }
        void Street13CashChanged(int moved,string why){
            Earned78(moved,why);
            street13CashText="$"+StreetCash;
            if(moved!=0)Street13Ticker(moved,why);
        }
        void Street13Ticker(int moved,string why){
            // The register plays at the till itself.
            if(why!="till")Ui76(moved>0?"income":"expense");
            street13TickSum=street13TickClock>0&&(moved>0)==(street13TickSum>0)?street13TickSum+moved:moved;
            street13TickText=(street13TickSum>0?"+$":"-$")+Mathf.Abs(street13TickSum)+(string.IsNullOrEmpty(why)?"":"  "+why);
            street13TickClock=2.5f;
        }
        void Street13HudClock(float dt){
            if(street13Stars>shownStars76)Ui76("wanted");
            else if(shownStars76>0&&street13Stars==0)Ui76("clear");
            shownStars76=street13Stars;
            street13TickClock-=dt;street13Flash-=dt;
        }
        internal bool InDefeat36=>street13Outcome!=0&&street13OutcomeClock<Street13OutcomeTime-.6f;
        float Street13FadeStart32=>street13Outcome==2?2f:1.4f;
        float Street13Dark32=>(outcomeSkip36?1:Mathf.Clamp01((street13OutcomeClock-Street13FadeStart32)/(Street13MoveAt-Street13FadeStart32-.1f)))*
            Mathf.Clamp01((Street13OutcomeTime-street13OutcomeClock)/1.2f);
        const float StatusTop88=72,StatusTall88=92;
        internal const float BannerTop88=StatusTop88+StatusTall88+12;
        partial void PlayHud(){
            if(!street13On||aboard14)return;
            var shade=new Color(.018f,.03f,.044f,.88f);
            float x=W-222,y=StatusTop88;
            bool weapon=Arms29Any;
            Fill(x,y,196,weapon?StatusTall88:76,shade);
            for(int i=0;i<5;i++){
                Color c=new Color(.3f,.32f,.36f,.7f);
                if(i<street13Stars)c=street13Searching&&Mathf.Repeat(Time.unscaledTime*2,1)<.5f?new Color(Gold.r,Gold.g,Gold.b,.28f):Gold;
                Fill(x+38+i*31,y+6,26,26,c,Heat21Star(i));
            }
            Right(street13CashText,x+8,y+34,180,26,23,Milk,bold);
            Text("HEALTH",x+10,y+59,56,14,10,Muted,bold);
            float part=street13Health/Street13MaxHealth;
            Fill(x+66,y+62,122,8,Ink);
            Fill(x+66,y+62,122*part,8,street13Flash>0||part<.3f?new Color(.93f,.27f,.19f):Mint);
            Arms29Hud(x,y+74);
            if(wheelOpen70)WheelHud70();
            if(street13TickClock>0)Right(street13TickText,x-324,y+34,314,26,17,street13TickSum>0?Mint:new Color(.95f,.45f,.35f),bold);
            if(!Scene94){
                if(street13CarNear&&walking&&street13Outcome==0)Center(Pad16.Text(manual20Prompt),W*.5f-240,H-92,480,26,15,Gold,bold);
                Heat21Hud(x,y);
                Fight30Hud();
            }
            if(street13Outcome==0)return;
            float t=street13OutcomeClock;
            // Over everything: the rest of the display fades out for the scene.
            I4On("caption36");
            if(active72)return;
            I4Black(Street13Dark32);
            string title=street13Outcome==1?"KNOCKED OUT":"ARRESTED";
            var tone=street13Outcome==1?new Color(.95f,.4f,.3f):new Color(.45f,.66f,1);
            tone.a=Mathf.Clamp01((t-Street13FadeStart32)*2)*Mathf.Clamp01((Street13OutcomeTime-t)*2);
            Center(title,0,H*.5f-60,W,120,84,tone,bold);
        }
    }
}
