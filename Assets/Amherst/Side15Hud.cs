using UnityEngine;

// Side-job HUD on the 1280x720 canvas. Kept off the mission, cash, subtitle and phone areas.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        string side15CashLine="";
        int side15CashStamp=-1;
        readonly string[] side15Stat=new string[8];

        void Side15DrawHud(){
            if(side15Game==null||Valley.Failed("sidejobs"))return;
            if(side15Game.Side15Clean)return;
            side15Scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            side15W=Screen.width/side15Scale;side15H=Screen.height/side15Scale;
            var keep=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(side15Scale,side15Scale,1));
            if(side15Stats)Side15DrawStats();
            else if(Valley.Page==0)Side15DrawPlay();
            GUI.matrix=keep;
        }

        void Side15DrawPlay(){
            // Left column, under the mission card and the shop prompt.
            float x=26,y=168,w=280;
            if(side15JobOn&&side15JobLine.Length>0){
                Side15Fill(x,y,w,52,Side15Shade);
                Side15Fill(x,y,3,52,side15JobFood?Side15Mint:Side15Gold);
                Side15Text(side15JobLine,x+14,y+4,w-22,22,15,Side15Milk,side15Bold);
                Side15Text(side15JobSub,x+14,y+26,w-22,20,13,Side15Mute,side15Normal);
                y+=58;
            }
            if(side15RaceLine.Length>0){
                Side15Fill(x,y,w,52,Side15Shade);
                Side15Fill(x,y,3,52,Side15Gold);
                Side15Text(side15RaceLine,x+14,y+4,w-22,22,16,Side15Gold,side15Bold);
                Side15Text(Pad16.Text(side15RaceSub),x+14,y+26,w-22,20,13,Side15Milk,side15Normal);
            }
            // Stunt line, centre, above the hint and clear of the subtitle band.
            if(side15LineLeft>0&&side15Line.Length>0){
                float a=Mathf.Clamp01(side15LineLeft/.45f);
                var c=Side15Mint;c.a=a;
                if(side15LineCash!=side15ComboCash||side15LineMul!=side15ComboMul){
                    side15LineCash=side15ComboCash;side15LineMul=side15ComboMul;
                    side15LineDraw=side15ComboCash>0?side15Line+"    $"+side15ComboCash+"  x"+side15ComboMul:side15Line;
                }
                Side15Text(side15LineDraw,side15W*.5f-180,side15H-214,360,24,16,c,side15Bold,TextAnchor.MiddleCenter);
            }
            if(side15RaceOn&&side15RaceCount>0&&side15RaceCount<=3){
                Side15Text(side15RaceLine,side15W*.5f-80,side15H*.5f-70,160,70,54,Side15Gold,side15Bold,TextAnchor.MiddleCenter);
            }
        }

        void Side15DrawStats(){
            float w=520,h=390,x=(side15W-w)*.5f,y=(side15H-h)*.5f;
            Side15Fill(x,y,w,h,Side15Ink);
            Side15Fill(x,y,w,3,Side15Gold);
            Side15Text("BETWEEN MISSIONS",x+24,y+16,w-48,28,20,Side15Gold,side15Bold);
            int pct=Side15Percent();
            if(pct!=side15CashStamp){
                side15CashStamp=pct;
                side15CashLine=pct+" % complete";
                side15Stat[0]="Fares  "+side15Fares+"     streak "+side15TaxiStreak;
                side15Stat[1]="Suppers  "+side15Foods+"     streak "+side15FoodStreak;
                side15Stat[2]="Races won  "+side15RaceWins+" / 6";
                side15Stat[3]="Jumps  "+side15JumpsFound+" / 12";
                side15Stat[4]="Finds  "+side15FindsFound+" / 40";
                side15Stat[5]="Stunt pays  "+side15StuntPays+"     best combo "+side15BestCombo;
                side15Stat[6]="Hold 5 taxi    Hold 6 supper    8 race    7 this page";
                side15Stat[7]="";
                for(int i=0;i<6;i++){
                    if(i>0)side15Stat[7]+= "   ";
                    side15Stat[7]+=side15Best[i]>0?Side15Clock(side15Best[i]):"--";
                }
            }
            Side15Text(side15CashLine,x+24,y+48,w-48,26,18,Side15Mint,side15Bold);
            Side15Fill(x+24,y+80,(w-48)*pct/100f,8,Side15Mint);
            Side15Fill(x+24+(w-48)*pct/100f,y+80,(w-48)*(1-pct/100f),8,new Color(.16f,.22f,.26f));
            for(int i=0;i<6;i++)Side15Text(side15Stat[i],x+24,y+104+i*28,w-48,26,16,Side15Milk,side15Normal);
            Side15Text("Best times",x+24,y+278,w-48,20,13,Side15Mute,side15Bold);
            Side15Text(side15Stat[7],x+24,y+298,w-48,22,14,Side15Milk,side15Normal);
            Side15Text(Pad16.Text(side15Stat[6]),x+24,y+340,w-48,22,13,Side15Mute,side15Normal);
        }

        void Side15Fill(float x,float y,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }

        void Side15Text(string s,float x,float y,float w,float h,int size,Color color,Font font,TextAnchor align=TextAnchor.MiddleLeft){
            if(side15Label==null)side15Label=new GUIStyle{clipping=TextClipping.Clip,padding=new RectOffset()};
            side15Label.font=font??side15Normal;side15Label.fontSize=size;side15Label.alignment=align;side15Label.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),s??"",side15Label);
        }
    }
}
