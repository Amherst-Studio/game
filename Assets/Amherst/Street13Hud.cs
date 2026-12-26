using UnityEngine;
using static Amherst.WorldData;

// Stars, cash and health under the title at the top right, the money ticks, the two
// outcomes, and the police on the map. IMGUI on the 1280x720 canvas, as Dashboard.cs.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        Texture2D street13Star;
        float street13Flash,street13TickClock;
        string street13CashText="$0",street13TickText="";
        int street13CashShown,street13TickSum;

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
            street13CashShown=-1;
        }
        void Street13HudDispose(){if(street13Star)Destroy(street13Star);}
        void Street13Ticker(int moved,string why){
            street13TickSum=street13TickClock>0&&(moved>0)==(street13TickSum>0)?street13TickSum+moved:moved;
            street13TickText=(street13TickSum>0?"+$":"-$")+Mathf.Abs(street13TickSum)+(string.IsNullOrEmpty(why)?"":"  "+why);
            street13TickClock=2.5f;
        }
        void Street13HudClock(float dt){
            street13TickClock-=dt;street13Flash-=dt;
            if(street13CashShown!=street13Cash){street13CashShown=street13Cash;street13CashText="$"+street13Cash;}
        }
        partial void PlayHud(){
            if(!street13On||aboard14)return;
            var shade=new Color(.018f,.03f,.044f,.88f);
            float x=W-222,y=72;
            bool weapon=street13Bat||Knife20Owned;
            Fill(x,y,196,weapon?92:76,shade);
            for(int i=0;i<5;i++){
                Color c=new Color(.3f,.32f,.36f,.7f);
                if(i<street13Stars)c=street13Searching&&Mathf.Repeat(Time.unscaledTime*2,1)<.5f?new Color(Gold.r,Gold.g,Gold.b,.28f):Gold;
                Fill(x+38+i*31,y+6,26,26,c,street13Star);
            }
            Right(street13CashText,x+8,y+34,180,26,23,Milk,bold);
            Text("HEALTH",x+10,y+59,56,14,10,Muted,bold);
            float part=street13Health/Street13MaxHealth;
            Fill(x+66,y+62,122,8,Ink);
            Fill(x+66,y+62,122*part,8,street13Flash>0||part<.3f?new Color(.93f,.27f,.19f):Mint);
            if(street13Bat)Text("BAT",x+10,y+74,60,14,10,Gold,bold);
            else if(Knife20Owned)Text(Pad16.Text(Knife20Drawn?"KNIFE   H SHEATH":"KNIFE   H DRAW"),x+10,y+74,176,14,10,Knife20Drawn?Gold:Muted,bold);
            if(street13TickClock>0)Right(street13TickText,x-230,y+34,220,26,17,street13TickSum>0?Mint:new Color(.95f,.45f,.35f),bold);
            if(street13CarNear&&walking&&street13Outcome==0)Center(Pad16.Text("F   TAKE CAR"),W*.5f-90,H-92,180,26,15,Gold,bold);
            if(street13Outcome==0)return;
            float t=street13OutcomeClock;
            float dark=Mathf.Clamp01(t/1.2f)*Mathf.Clamp01((Street13OutcomeTime-t)/1.2f);
            Fill(0,0,W,H,new Color(0,0,0,dark));
            string title=street13Outcome==1?"KNOCKED OUT":"ARRESTED";
            var tone=street13Outcome==1?new Color(.95f,.4f,.3f):new Color(.45f,.66f,1);
            tone.a=Mathf.Clamp01(t*2)*Mathf.Clamp01((Street13OutcomeTime-t)*2);
            Center(title,0,H*.5f-60,W,120,84,tone,bold);
        }
        partial void PlayMap(in Valley.MapView view){
            if(!street13On||aboard14||street13Stars==0)return;
            if(street13Searching)for(int i=0;i<64;i++){
                var p=view.Project(street13LastSeen+Direction(i*Mathf.PI/32)*Street13Sight);
                if(view.Inside(p))Circle(p,view.small?2:3,new Color(.95f,.35f,.3f,.9f),dot);
            }
            bool red=Mathf.Repeat(Time.unscaledTime*2.5f,1)<.5f;
            foreach(var c in street13Cops){
                if(c==null||!c.on)continue;
                var p=view.Project(c.map);
                if(!view.Inside(p))continue;
                Circle(p,view.small?5:8,Ink,dot);
                Circle(p,view.small?3.5f:6,red?new Color(1,.2f,.15f):new Color(.25f,.45f,1),dot);
            }
        }
    }
}
