using System.Globalization;
using UnityEngine;

namespace Amherst
{
    // Phone screens for the valley exchange. Drawn with the same glass helpers as the other apps.
    public sealed partial class Homecoming
    {
        const int Market15ListTop=3;
        int market15Page,market15Co,market15Tab,market15Range,market15Amt=1,market15Pend,market15PendN;
        int market15Stamp=-1,market15ChartStamp=-1,market15SparkStamp=-1;
        int market15ListN,market15NewsRows;
        readonly int[] market15List=new int[Market15Host.Market15Count];
        readonly string[] market15Px=new string[Market15Host.Market15Count];
        readonly string[] market15Ch=new string[Market15Host.Market15Count];
        readonly string[] market15Arr=new string[Market15Host.Market15Count];
        readonly Texture2D[] market15Spark=new Texture2D[Market15Host.Market15Count];
        Texture2D market15Chart;
        string market15Port="",market15PortCh="",market15Hold="",market15Avg="",market15Pl="",market15Note="";
        string market15Hi="",market15Lo="",market15Last="",market15Confirm="",market15Cash="",market15CashLine="Cash $0";
        int market15CashN=-1;
        float market15BannerLeft=99;
        string market15BannerShown;
        Color32[] market15PixSpark,market15PixChart;

        internal int Market15Rows(){
            var m=Market15Host.Live;
            if(m==null||!m.market15Ready)return 1;
            if(market15Page==1){
                int n=11;
                if(market15Pend!=0)n++;
                if(m.market15LimSide[market15Co]!=0)n++;
                return n;
            }
            if(market15Tab==2)return Market15ListTop+Mathf.Max(1,m.market15NewsN);
            Market15FillList(m);
            return Market15ListTop+Mathf.Max(1,market15ListN);
        }

        internal bool Market15Back(){
            if(Showing14!=Screen14.Market)return false;
            if(market15Pend!=0){market15Pend=0;market15PendN=0;market15Stamp=-1;return true;}
            if(market15Page==1){market15Page=0;focus14[(int)Screen14.Market]=Market15ListTop;scroll14[(int)Screen14.Market]=0;market15Stamp=-1;return true;}
            return false;
        }

        internal void Market15Press(int row){
            var m=Market15Host.Live;
            if(m==null)return;
            if(market15Page==1){Market15PressCo(m,row);return;}
            if(row==0){market15Tab=0;market15Stamp=-1;return;}
            if(row==1){market15Tab=1;market15Stamp=-1;return;}
            if(row==2){market15Tab=2;market15Stamp=-1;return;}
            if(market15Tab==2)return;
            Market15FillList(m);
            int k=row-Market15ListTop;
            if((uint)k>=(uint)market15ListN)return;
            Market15ShowCompany(market15List[k]);
        }

        internal void Market15ShowCompany(int i){
            market15Co=Mathf.Clamp(i,0,Market15Host.Market15Count-1);
            market15Page=1;market15Pend=0;market15PendN=0;market15Amt=1;market15Range=0;
            focus14[(int)Screen14.Market]=7;scroll14[(int)Screen14.Market]=0;market15Stamp=-1;market15ChartStamp=-1;
        }

        void Market15PressCo(Market15Host m,int row){
            if(row==0){market15Range=0;market15ChartStamp=-1;market15Stamp=-1;return;}
            if(row==1){market15Range=1;market15ChartStamp=-1;market15Stamp=-1;return;}
            if(row==2){market15Range=2;market15ChartStamp=-1;market15Stamp=-1;return;}
            if(row==3){market15Amt=1;market15Pend=0;market15Stamp=-1;return;}
            if(row==4){market15Amt=10;market15Pend=0;market15Stamp=-1;return;}
            if(row==5){market15Amt=100;market15Pend=0;market15Stamp=-1;return;}
            if(row==6){market15Amt=0;market15Pend=0;market15Stamp=-1;return;}
            if(row==7){market15Pend=1;market15PendN=Market15TradeN(m,true);market15Stamp=-1;return;}
            if(row==8){market15Pend=2;market15PendN=Market15TradeN(m,false);market15Stamp=-1;return;}
            if(row==9){market15Pend=3;market15PendN=Market15TradeN(m,true);market15Stamp=-1;return;}
            if(row==10){market15Pend=4;market15PendN=Market15TradeN(m,false);market15Stamp=-1;return;}
            int extra=11;
            if(m.market15LimSide[market15Co]!=0){
                if(row==extra){m.Market15CancelLimit(market15Co);market15Note="Limit cancelled";market15Stamp=-1;return;}
                extra++;
            }
            if(market15Pend!=0&&row==extra)Market15Confirm(m);
        }

        int Market15TradeN(Market15Host m,bool buy){
            if(market15Amt>0)return buy?market15Amt:Mathf.Min(market15Amt,m.market15Shares[market15Co]);
            return buy?m.Market15MaxBuy(market15Co,StreetCash):m.market15Shares[market15Co];
        }

        void Market15Confirm(Market15Host m){
            string why="";
            bool ok=false;
            int n=market15PendN;
            if(market15Pend==1)ok=m.Market15Buy(this,market15Co,n,out why);
            else if(market15Pend==2)ok=m.Market15Sell(this,market15Co,n,out why);
            else if(market15Pend==3)ok=m.Market15PlaceLimit(market15Co,1,n,m.market15Price[market15Co],out why);
            else if(market15Pend==4)ok=m.Market15PlaceLimit(market15Co,2,n,m.market15Price[market15Co],out why);
            market15Note=why;
            if(ok)Tell(why,2.4f);
            else if(why.Length>0)Tell(why,2.2f);
            market15Pend=0;market15PendN=0;market15Stamp=-1;
        }

        void Market15FillList(Market15Host m){
            market15ListN=0;
            for(int i=0;i<Market15Host.Market15Count;i++){
                if(market15Tab==1&&m.market15Shares[i]<=0)continue;
                market15List[market15ListN++]=i;
            }
        }

        internal void Market15Draw(){
            var m=Market15Host.Live;
            Head14(market15Page==1&&m!=null?m.Market15Symbol[market15Co]:"Market");
            if(m==null||!m.market15Ready){
                Word14("Market is closed",0,200,SheetWide14,24,13,Dim14,false,TextAnchor.MiddleCenter);
                return;
            }
            Market15Bake(m);
            if(market15Page==1)Market15DrawCo(m);
            else Market15DrawList(m);
        }

        void Market15Bake(Market15Host m){
            if(market15Stamp==m.market15Serial&&market15CashN==StreetCash)return;
            var inv=CultureInfo.InvariantCulture;
            market15Stamp=m.market15Serial;
            market15CashN=StreetCash;
            market15Cash=market15CashN.ToString();
            market15CashLine="Cash $"+market15Cash;
            for(int i=0;i<Market15Host.Market15Count;i++){
                market15Px[i]=m.market15Price[i].ToString("0.00",inv);
                float ch=m.Market15Change(i)*100f;
                market15Ch[i]=(ch>=0?"+":"")+ch.ToString("0.0",inv)+"%";
                market15Arr[i]=(ch>=0?"▲ ":"▼ ")+market15Ch[i];
            }
            float val=m.Market15PortValue(),open=m.Market15PortOpen();
            float d=val-open,pct=open>1e-3f?d/open*100f:0;
            market15Port="$"+val.ToString("0.00",inv);
            market15PortCh=(d>=0?"+":"")+d.ToString("0.00",inv)+"   "+(pct>=0?"+":"")+pct.ToString("0.0",inv)+"%";
            int sh=m.market15Shares[market15Co];
            market15Hold=sh+" shares";
            market15Avg=sh>0?"avg $"+m.market15Avg[market15Co].ToString("0.00",inv):"none held";
            float pl=sh>0?(m.market15Price[market15Co]-m.market15Avg[market15Co])*sh:0;
            float plp=sh>0&&m.market15Avg[market15Co]>0?(m.market15Price[market15Co]-m.market15Avg[market15Co])/m.market15Avg[market15Co]*100f:0;
            market15Pl=(pl>=0?"+":"")+"$"+pl.ToString("0.00",inv)+"   "+(plp>=0?"+":"")+plp.ToString("0.0",inv)+"%";
            Market15HiLo(m);
            market15Last="$"+m.market15Price[market15Co].ToString("0.00",inv);
            if(market15Pend!=0){
                int n=market15PendN;
                int tot=market15Pend==1||market15Pend==3?m.Market15BuyCost(market15Co,n):m.Market15SellGain(market15Co,n);
                string verb=market15Pend==1?"Buy":market15Pend==2?"Sell":market15Pend==3?"Limit buy":"Limit sell";
                market15Confirm=verb+" "+n+"  $"+tot;
            }else market15Confirm="";
            Market15Sparks(m);
            if(market15Page==1)Market15Chart(m);
        }

        void Market15HiLo(Market15Host m){
            int n=Mathf.Max(1,m.Market15HistN(market15Co,market15Range));
            float hi=m.market15Price[market15Co],lo=hi;
            int steps=Mathf.Min(n,48);
            for(int k=0;k<steps;k++){
                float v=m.Market15Hist(market15Co,market15Range,k,steps);
                if(v>hi)hi=v;if(v<lo)lo=v;
            }
            var inv=CultureInfo.InvariantCulture;
            market15Hi="H "+hi.ToString("0.00",inv);
            market15Lo="L "+lo.ToString("0.00",inv);
        }

        void Market15Sparks(Market15Host m){
            if(market15SparkStamp==m.market15Serial)return;
            market15SparkStamp=m.market15Serial;
            for(int i=0;i<Market15Host.Market15Count;i++){
                if(market15Spark[i]==null){
                    market15Spark[i]=new Texture2D(40,14,TextureFormat.RGBA32,false){name="market15 spark",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
                }
                Market15Plot(market15Spark[i],m,i,0,40,14,false);
            }
        }

        void Market15Chart(Market15Host m){
            if(market15ChartStamp==m.market15Serial&&market15Chart!=null)return;
            market15ChartStamp=m.market15Serial;
            int cw=Mathf.RoundToInt(Market15ChartW),ch=Mathf.RoundToInt(Market15ChartH);
            if(market15Chart==null||market15Chart.width!=cw||market15Chart.height!=ch){
                if(market15Chart!=null)Destroy(market15Chart);
                market15Chart=new Texture2D(cw,ch,TextureFormat.RGBA32,false){name="market15 chart",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            }
            Market15Plot(market15Chart,m,market15Co,market15Range,cw,ch,true);
        }

        static readonly Color Market15Mute=new Color(.82f,.85f,.88f);
        const float Market15ChartW=204,Market15ChartH=130;
        static readonly Color32 Market15Clear=new Color32(0,0,0,0);
        static readonly Color32 Market15Up=new Color32(51,189,107,255);
        static readonly Color32 Market15Dn=new Color32(230,69,64,255);
        static readonly Color32 Market15Line=new Color32(230,232,236,180);
        void Market15Plot(Texture2D tex,Market15Host m,int i,int range,int w,int h,bool lastLine){
            Color32[] pix;
            if(w*h<=560){if(market15PixSpark==null||market15PixSpark.Length!=w*h)market15PixSpark=new Color32[w*h];pix=market15PixSpark;}
            else{if(market15PixChart==null||market15PixChart.Length!=w*h)market15PixChart=new Color32[w*h];pix=market15PixChart;}
            for(int p=0;p<pix.Length;p++)pix[p]=Market15Clear;
            int n=Mathf.Max(2,Mathf.Min(w,Mathf.Max(2,m.Market15HistN(i,range))));
            float hi=-1e9f,lo=1e9f;
            for(int k=0;k<n;k++){
                float v=m.Market15Hist(i,range,k,n);
                if(v>hi)hi=v;if(v<lo)lo=v;
            }
            if(hi-lo<1e-4f){hi+=1;lo-=1;}
            var col=m.Market15Change(i)>=0?Market15Up:Market15Dn;
            int px=0,py=0;
            for(int k=0;k<n;k++){
                float v=m.Market15Hist(i,range,k,n);
                int x=n==1?0:k*(w-1)/(n-1);
                int y=Mathf.Clamp(Mathf.RoundToInt((v-lo)/(hi-lo)*(h-3))+1,0,h-1);
                if(k>0)Market15Seg(pix,w,h,px,py,x,y,col);
                px=x;py=y;
            }
            if(lastLine){
                int y=Mathf.Clamp(Mathf.RoundToInt((m.market15Price[i]-lo)/(hi-lo)*(h-3))+1,0,h-1);
                for(int x=0;x<w;x+=2)pix[y*w+x]=Market15Line;
            }
            tex.SetPixels32(pix);tex.Apply(false,false);
        }
        static void Market15Seg(Color32[] pix,int w,int h,int x0,int y0,int x1,int y1,Color32 c){
            int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=-Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=dx+dy;
            for(int g=0;g<64;g++){
                if((uint)x0<(uint)w&&(uint)y0<(uint)h)pix[y0*w+x0]=c;
                if(x0==x1&&y0==y1)break;
                int e2=err<<1;
                if(e2>=dy){err+=dy;x0+=sx;}
                if(e2<=dx){err+=dx;y0+=sy;}
            }
        }

        void Market15DrawList(Market15Host m){
            float val=m.Market15PortValue(),open=m.Market15PortOpen();
            Word14(market15Port,16,64,140,22,16,White14,true);
            Word14(market15PortCh,120,66,SheetWide14-136,20,11,val>=open?Green14:Red14,true,TextAnchor.MiddleRight);
            Word14(market15CashLine,16,84,SheetWide14-32,16,11,Dim14);
            int f=focus14[(int)Screen14.Market];
            Market15Tab(0,16,104,f==0);Market15Tab(1,88,104,f==1);Market15Tab(2,160,104,f==2);
            const float step=36;float room=SheetHigh14-136-22;
            int n=Rows14();
            float want=Mathf.Clamp((f-Market15ListTop)*step-room*.4f,0,Mathf.Max(0,(n-Market15ListTop)*step-room));
            ref float roll=ref scroll14[(int)Screen14.Market];
            roll=Mathf.Lerp(roll,want,1-Mathf.Exp(-Time.unscaledDeltaTime*14));
            Open14(0,134,SheetWide14,SheetHigh14-134-20);
            if(market15Tab==2){
                market15NewsRows=Mathf.Max(1,m.market15NewsN);
                if(m.market15NewsN==0)Word14("No headlines yet",0,20,SheetWide14,22,12,Dim14,false,TextAnchor.MiddleCenter);
                for(int i=0;i<m.market15NewsN;i++){
                    float y=4+i*step-roll;
                    if(y<-step||y>SheetHigh14)continue;
                    Row14(Market15ListTop+i,y,32,f==Market15ListTop+i);
                    Word14(Cut14(m.Market15NewsAt(i),SheetWide14-44,11,false),20,y,SheetWide14-44,32,11,White14,false,TextAnchor.MiddleLeft);
                }
            }else{
                Market15FillList(m);
                if(market15ListN==0)Word14("No shares held",0,20,SheetWide14,22,12,Dim14,false,TextAnchor.MiddleCenter);
                for(int r=0;r<market15ListN;r++){
                    int i=market15List[r];
                    float y=4+r*step-roll;
                    if(y<-step||y>SheetHigh14)continue;
                    Row14(Market15ListTop+r,y,32,f==Market15ListTop+r);
                    Word14(m.Market15Symbol[i],18,y,46,32,12,White14,true);
                    if(market15Spark[i]!=null)GUI.DrawTexture(new Rect(Mathf.Round(66*u14),Mathf.Round((y+9)*u14),Mathf.Round(40*u14),Mathf.Round(14*u14)),market15Spark[i]);
                    Word14(market15Px[i],108,y,50,32,11,White14,true,TextAnchor.MiddleRight);
                    float ch=m.Market15Change(i);
                    Word14(market15Arr[i],158,y,62,32,10.5f,ch>=0?Green14:Red14,true,TextAnchor.MiddleRight);
                }
            }
            Shut14(0,134);
        }

        void Market15Tab(int row,float x,float y,bool on){
            Block14(x,y,68,22,8,on?Lit14:Card14);
            Word14(row==0?"All":row==1?"Mine":"News",x,y,68,22,11,White14,true,TextAnchor.MiddleCenter);
            Touch14(row,x,y,68,22);
        }

        void Market15DrawCo(Market15Host m){
            int i=market15Co,f=focus14[(int)Screen14.Market];
            Word14(m.Market15Name[i],16,62,SheetWide14-32,20,15,White14,true);
            Word14(m.Market15About[i],16,82,SheetWide14-32,18,12,Market15Mute);
            if(market15Chart!=null)GUI.DrawTexture(new Rect(Mathf.Round(16*u14),Mathf.Round(104*u14),Mathf.Round(Market15ChartW*u14),Mathf.Round(Market15ChartH*u14)),market15Chart);
            string t0=market15Range==1?"1w":market15Range==2?"1m":"1d";
            string t1=market15Range==1?"3d":market15Range==2?"2w":"12h";
            Word14(t0,16,236,60,16,12,Market15Mute);
            Word14(t1,16,236,Market15ChartW,16,12,Market15Mute,false,TextAnchor.MiddleCenter);
            Word14("now",16,236,Market15ChartW,16,12,Market15Mute,false,TextAnchor.MiddleRight);
            Word14(market15Hi,16,254,70,16,12,Market15Mute);
            Word14(market15Lo,88,254,70,16,12,Market15Mute);
            Word14(market15Last,140,252,80,18,14,White14,true,TextAnchor.MiddleRight);
            Word14(market15Hold+"   "+market15Avg,16,274,SheetWide14-32,18,13,Market15Mute);
            Word14(market15Pl,16,294,SheetWide14-32,18,13,m.market15Shares[i]>0&&m.market15Price[i]>=m.market15Avg[i]?Green14:Red14,true);
            Market15Chip(0,16,318,"1D",f==0,market15Range==0);
            Market15Chip(1,70,318,"1W",f==1,market15Range==1);
            Market15Chip(2,124,318,"1M",f==2,market15Range==2);
            Market15Chip(3,16,352,"1",f==3,market15Amt==1);
            Market15Chip(4,70,352,"10",f==4,market15Amt==10);
            Market15Chip(5,124,352,"100",f==5,market15Amt==100);
            Market15Chip(6,178,352,"Max",f==6,market15Amt==0);
            int want=Market15TradeN(m,true);
            bool canBuy=want>0&&m.Market15BuyCost(i,want)<=StreetCash;
            Market15Act(7,16,386,"Buy",f==7,canBuy?Green14:Card14);
            Market15Act(8,124,386,"Sell",f==8,Red14);
            Market15Act(9,16,422,"Limit buy",f==9,Blue14);
            Market15Act(10,124,422,"Limit sell",f==10,Blue14);
            int extra=11;
            float y=458;
            if(!canBuy){
                Word14("No cash for this buy",16,y,SheetWide14-32,18,12,Market15Mute,false,TextAnchor.MiddleCenter);
                y+=22;
            }
            if(m.market15LimSide[i]!=0){
                Market15Act(extra,16,y,"Cancel limit",f==extra,Lit14);
                extra++;y+=32;
            }
            if(market15Pend!=0){
                Block14(16,y,SheetWide14-32,26,8,new Color(.18f,.22f,.16f));
                Word14(market15Confirm,16,y,SheetWide14-32,26,13,White14,true,TextAnchor.MiddleCenter);
                y+=30;
                Market15Act(extra,16,y,"Confirm",f==extra,new Color(1f,.745f,.234f));
            }else if(market15Note.Length>0)Word14(market15Note,16,y,SheetWide14-32,20,12,Market15Mute,false,TextAnchor.MiddleCenter);
        }

        void Market15Chip(int row,float x,float y,string s,bool focus,bool on){
            Block14(x,y,48,28,8,focus?Lit14:on?new Color(.18f,.28f,.24f):Card14);
            Word14(s,x,y,48,28,13,White14,true,TextAnchor.MiddleCenter);
            Touch14(row,x,y,48,28);
        }
        void Market15Act(int row,float x,float y,string s,bool focus,Color c){
            Block14(x,y,100,30,8,c);
            if(focus)Block14(x,y,100,30,8,new Color(1,1,1,.72f),null,1.5f);
            Word14(s,x,y,100,30,13,White14,true,TextAnchor.MiddleCenter);
            Touch14(row,x,y,100,30);
        }

        internal void Market15DropArt(){
            for(int i=0;i<market15Spark.Length;i++)if(market15Spark[i]!=null){Destroy(market15Spark[i]);market15Spark[i]=null;}
            if(market15Chart!=null){Destroy(market15Chart);market15Chart=null;}
        }

        internal void Market15BannerTick(){
            var m=Market15Host.Live;
            if(m==null)return;
            if(m.market15Banner!=null&&m.market15BannerWait<.05f){
                market15BannerShown=m.market15Banner;
                market15BannerLeft=0;
                m.market15Banner=null;
            }
            market15BannerLeft+=Valley.Dt>0?Valley.Dt:Valley.RealDt;
        }

        internal void Market15DrawBanner(){
            if(market15BannerShown==null||market15BannerLeft>6.2f||up14)return;
            if(banner14!=null&&bannerTime14<=6.2f)return;
            u14=scale;
            float t=Mathf.Clamp01(market15BannerLeft*4)*Mathf.Clamp01((6.2f-market15BannerLeft)*4);t=t*t*(3-2*t);
            float wide=Screen.width/u14,w=318,h=62,x=wide-w*t-26*t,y=74;
            Block14(x,y+3,w,h,17,new Color(0,0,0,.25f));
            Block14(x,y,w,h,16,new Color(.05f,.062f,.085f,.95f));
            Block14(x+12,y+12,38,38,10,new Color(.18f,.42f,.34f),Icons14.Shade);
            if(Icons14.Market!=null)Mark14(Icons14.Market,x+17,y+17,28,Color.white);
            Word14("Market",x+60,y+7,170,18,13,White14,true);
            Word14(Pad16.Text("O  phone"),x+w-86,y+7,72,18,10.5f,Dim14,true,TextAnchor.MiddleRight);
            Word14(market15BannerShown,x+60,y+23,w-74,35,12.5f,White14,false,TextAnchor.UpperLeft,true);
        }
    }
}
