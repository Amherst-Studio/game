using UnityEngine;

// Side-job display on the 1280x720 panel. Kept off the mission, cash, subtitle and phone areas.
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
            if(side15Stats)Side15DrawStats();
            else if(Valley.Page==0)Side15DrawPlay();
        }

        void Side15DrawPlay(){
            if(side15Game.QuestOn84)return;
            // Left column, under the mission card and the shop prompt.
            float x=26,y=168,w=280;
            if(side15Game.SideTask46&&side15JobOn&&side15JobLine.Length>0){
                side15Game.Task46();
                Side15Fill(x,y,w,52,Side15Shade);
                Side15Fill(x,y,3,52,side15JobFood?Side15Mint:Side15Gold);
                Side15Text(side15JobLine,x+14,y+4,w-22,22,15,Side15Milk,true);
                Side15Text(side15JobSub,x+14,y+26,w-22,20,13,Side15Mute,false);
                y+=58;
            }
            else if(side15RaceLine.Length>0&&(side15RaceOn?side15Game.SideTask46:side15Game.RacePrompt46)){
                side15Game.Task46();
                Side15Fill(x,y,w,52,Side15Shade);
                Side15Fill(x,y,3,52,Side15Gold);
                Side15Text(side15RaceLine,x+14,y+4,w-22,22,16,Side15Gold,true);
                Side15Text(Pad16.Text(side15RaceSub),x+14,y+26,w-22,20,13,Side15Milk,false);
            }
            // Stunt line, centre, above the hint and clear of the subtitle band.
            if(side15LineLeft>0&&side15Line.Length>0){
                float a=Mathf.Clamp01(side15LineLeft/.45f);
                var c=Side15Mint;c.a=a;
                if(side15LineCash!=side15ComboCash||side15LineMul!=side15ComboMul){
                    side15LineCash=side15ComboCash;side15LineMul=side15ComboMul;
                    side15LineDraw=side15ComboCash>0?side15Line+"    "+side15ComboCash+"  x"+side15ComboMul:side15Line;
                }
                Side15Text(side15LineDraw,Hud.W*.5f-180,Hud.H-214,360,24,16,c,true,TextAnchor.MiddleCenter);
            }
            if(side15RaceOn&&side15RaceCount>0&&side15RaceCount<=3){
                Side15Text(side15RaceLine,Hud.W*.5f-80,Hud.H*.5f-70,160,70,54,Side15Gold,true,TextAnchor.MiddleCenter);
            }
        }

        void Side15DrawStats(){
            float w=520,h=390,x=(Hud.W-w)*.5f,y=(Hud.H-h)*.5f;
            Side15Fill(x,y,w,h,Side15Ink);
            Side15Fill(x,y,w,3,Side15Gold);
            Side15Text("BETWEEN MISSIONS",x+24,y+16,w-48,28,20,Side15Gold,true);
            int pct=Side15Percent();
            if(pct!=side15CashStamp){
                side15CashStamp=pct;
                side15CashLine=pct+" % complete";
                side15Stat[0]="Fares  "+side15Fares+"     streak "+side15TaxiStreak;
                side15Stat[1]="Suppers  "+side15Foods+"     streak "+side15FoodStreak;
                side15Stat[2]="Races won  "+side15RaceWins+" / 6";
                side15Stat[3]="Jumps  "+side15JumpsFound+" / 12";
                side15Stat[4]="Finds  "+side15FindsFound+" / 40";
                side15Stat[5]="Stunts landed  "+side15StuntPays+"     best combo "+side15BestCombo;
                side15Stat[6]=Pad16Hints.Either("Hold {Taxi} taxi    Hold {Supper} supper    {Race} race    {SideStats} this page","{Wheel} wheel: Taxi, Supper (hold), Race, Side stats");
                side15Stat[7]="";
                for(int i=0;i<6;i++){
                    if(i>0)side15Stat[7]+= "   ";
                    side15Stat[7]+=side15Best[i]>0?Side15Clock(side15Best[i]):"--";
                }
            }
            Side15Text(side15CashLine,x+24,y+48,w-48,26,18,Side15Mint,true);
            Side15Fill(x+24,y+80,(w-48)*pct/100f,8,Side15Mint);
            Side15Fill(x+24+(w-48)*pct/100f,y+80,(w-48)*(1-pct/100f),8,new Color(.16f,.22f,.26f));
            for(int i=0;i<6;i++)Side15Text(side15Stat[i],x+24,y+104+i*28,w-48,26,16,Side15Milk,false);
            Side15Text("Best times",x+24,y+278,w-48,20,13,Side15Mute,true);
            Side15Text(side15Stat[7],x+24,y+298,w-48,22,14,Side15Milk,false);
            Side15Text(Pad16.Text(side15Stat[6]),x+24,y+340,w-48,22,13,Side15Mute,false);
        }

        static void Side15Fill(float x,float y,float w,float h,Color c)=>Hud.Layer("sidejobs").Block(x,y,w,h,0,c);
        static void Side15Text(string s,float x,float y,float w,float h,int size,Color color,bool heavy,TextAnchor align=TextAnchor.MiddleLeft)=>
            Hud.Layer("sidejobs").Word(s,x,y,w,h,size,color,heavy?"heavy":null,align);
    }
}
