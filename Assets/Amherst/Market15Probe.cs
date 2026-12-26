using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Amherst
{
    // -market15Probe: book, trade, news, catch-up. Logs PROBE PASS or PROBE FAIL, then quits.
    [DefaultExecutionOrder(120)]
    public sealed class Market15Probe:MonoBehaviour
    {
        static Market15Probe market15ProbeLive;
        bool market15ProbeDone;
        float market15ProbeWait;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Market15ProbeBoot(){
            if(!Valley.Has("-market15Probe")||market15ProbeLive!=null)return;
            var go=new GameObject("market probe");
            DontDestroyOnLoad(go);
            market15ProbeLive=go.AddComponent<Market15Probe>();
        }

        void Update(){
            if(market15ProbeDone)return;
            market15ProbeWait+=Time.unscaledDeltaTime;
            var game=Homecoming.Game;
            var host=Market15Host.Live;
            if((game==null||!game.Market15Ready||host==null||!host.market15Ready)&&market15ProbeWait<20f)return;
            market15ProbeDone=true;
            Market15ProbeRun(game,host);
        }

        void Market15ProbeRun(Homecoming game,Market15Host host){
            int fails=0;
            void Check(bool ok,string what,string numbers){
                if(!ok)fails++;
                Debug.Log(ok?"PROBE PASS "+what:"PROBE FAIL "+what+" "+numbers);
            }
            try{
                Check(host!=null,"host live",host==null?"0":"1");
                if(host==null){Debug.Log("PROBE FAIL market15 fails="+fails);Application.Quit();return;}
                Check(Market15Host.Market15Count==16,"sixteen companies",Market15Host.Market15Count.ToString());
                int[] sec=new int[Market15Host.Market15Sectors];
                bool priceOk=true,symOk=true;
                for(int i=0;i<Market15Host.Market15Count;i++){
                    sec[host.Market15Sector[i]]++;
                    if(host.Market15Base[i]<4f||host.Market15Base[i]>480f)priceOk=false;
                    int sl=host.Market15Symbol[i].Length;
                    if(sl<3||sl>4)symOk=false;
                    if(host.market15Price[i]<4f||host.market15Price[i]>480f)priceOk=false;
                }
                int used=0;for(int s=0;s<sec.Length;s++)if(sec[s]>0)used++;
                Check(used==6,"six sectors",used.ToString());
                Check(priceOk,"base prices 4 to 480",priceOk?"1":"0");
                Check(symOk,"symbols 3 to 4 letters",symOk?"1":"0");
                Check(host.Market15HeadlineCount>=40,"forty headlines",host.Market15HeadlineCount.ToString());

                host.Market15ResetBook(77);
                for(int t=0;t<40;t++)host.Market15Advance(10f,14f,0);
                var snap=new float[Market15Host.Market15Count];
                for(int i=0;i<Market15Host.Market15Count;i++)snap[i]=host.market15Price[i];
                host.Market15ResetBook(77);
                for(int t=0;t<40;t++)host.Market15Advance(10f,14f,0);
                bool same=true;float worst=0;
                for(int i=0;i<Market15Host.Market15Count;i++){
                    float d=Mathf.Abs(host.market15Price[i]-snap[i]);
                    if(d>worst)worst=d;
                    if(d>1e-4f)same=false;
                }
                Check(same,"same seed same prices",worst.ToString("0.0000",CultureInfo.InvariantCulture));

                float Market15MeanAbs(float hour,float night){
                    host.Market15ResetBook(77);
                    var prev=new float[Market15Host.Market15Count];
                    for(int i=0;i<Market15Host.Market15Count;i++)prev[i]=host.market15Price[i];
                    double sum=0;int n=0;
                    for(int t=0;t<200;t++){
                        host.Market15Advance(10f,hour,night);
                        for(int i=0;i<Market15Host.Market15Count;i++){
                            sum+=Mathf.Abs(host.market15Price[i]-prev[i]);
                            prev[i]=host.market15Price[i];
                            n++;
                        }
                    }
                    return n>0?(float)(sum/n):0;
                }
                float dayMove=Market15MeanAbs(14f,0);
                float nightMove=Market15MeanAbs(22f,1);
                float ratio=dayMove>1e-6f?nightMove/dayMove:0;
                Check(ratio>=.4f&&ratio<=.7f,"night half speed",nightMove.ToString("0.000",CultureInfo.InvariantCulture)+" "+dayMove.ToString("0.000",CultureInfo.InvariantCulture)+" "+ratio.ToString("0.000",CultureInfo.InvariantCulture));

                int tick0=host.market15Tick;
                host.Market15CatchHours(1f,0);
                Check(host.market15Tick==tick0+12,"catch up one hour", (host.market15Tick-tick0).ToString());

                Check(Market15Host.Market15Key=="amherst.market.v1","save key",Market15Host.Market15Key);
                if(Valley.Testing){
                    int before=PlayerPrefs.HasKey(Market15Host.Market15Key)?1:0;
                    host.Market15SaveNow();
                    int after=PlayerPrefs.HasKey(Market15Host.Market15Key)?1:0;
                    Check(after==before,"no save while testing",before+" "+after);
                }else Check(true,"save allowed outside tests","0");

                if(game!=null){
                    int[] held=new int[Market15Host.Market15Count];
                    for(int i=0;i<Market15Host.Market15Count;i++)held[i]=host.market15Shares[i];
                    game.StreetPay(5000,"probe");
                    int cash=game.StreetCash;
                    int cost=host.Market15BuyCost(0,1);
                    bool bought=host.Market15Buy(game,0,1,out _);
                    Check(bought&&game.StreetCash==cash-cost&&host.market15Shares[0]==held[0]+1,"buy one share",game.StreetCash+" "+cost);
                    int gain=host.Market15SellGain(0,1);
                    int cash2=game.StreetCash;
                    bool sold=host.Market15Sell(game,0,1,out _);
                    Check(sold&&game.StreetCash==cash2+gain&&host.market15Shares[0]==held[0],"sell one share",game.StreetCash+" "+gain);
                    Check(cost>Mathf.RoundToInt(host.market15Price[0]),"spread and fee on buy",cost+" "+host.market15Price[0].ToString("0.00",CultureInfo.InvariantCulture));
                    host.Market15PlaceLimit(1,1,1,host.market15Price[1]+50f,out _);
                    Check(host.market15LimSide[1]==1,"one limit order",host.market15LimSide[1].ToString());
                    host.Market15CancelLimit(1);
                    int hits=host.market15DayHits[0];
                    host.Market15Player(0,0,-1,.04f,"probe stolen");
                    host.Market15Player(0,0,-1,.04f,"probe stolen");
                    Check(host.market15DayHits[0]==hits+2,"diminishing day count",host.market15DayHits[0].ToString());
                    int[] after=new int[Market15Host.Market15Count];
                    bool kept=true;
                    for(int i=0;i<Market15Host.Market15Count;i++){after[i]=host.market15Shares[i];if(after[i]!=held[i])kept=false;}
                    Check(kept,"knock out leaves holdings",kept?"1":"0");
                    int div=0;for(int i=0;i<Market15Host.Market15Count;i++)if(host.Market15Div[i]>0)div++;
                    Check(div==4,"four dividends",div.ToString());

                    var glass=Homecoming.Phone14GlassSheet;
                    var bar=Homecoming.Phone14BarSheet;
                    var rects=new List<Rect>(48);
                    int badLayout=0;float worstY=0f;
                    void VerifyRects(List<Rect> list){
                        for(int k=0;k<list.Count;k++){
                            var r=list[k];
                            if(r.yMax>worstY)worstY=r.yMax;
                            bool inside=r.xMin>=glass.xMin&&r.xMax<=glass.xMax&&r.yMin>=glass.yMin&&r.yMax<=glass.yMax;
                            if(!inside||r.Overlaps(bar))badLayout++;
                        }
                    }
                    Homecoming.Phone14HomeRects(false,rects);VerifyRects(rects);
                    Homecoming.Phone14HomeRects(true,rects);VerifyRects(rects);
                    Homecoming.Market15ListRects(rects);VerifyRects(rects);
                    for(int mask=0;mask<16;mask++){
                        Homecoming.Market15CoRects((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0,rects);
                        VerifyRects(rects);
                    }
                    Check(badLayout==0,"phone home and market layout clear of bar",badLayout+" maxY="+worstY.ToString("0.0",CultureInfo.InvariantCulture)+" barY="+bar.yMin.ToString("0.0",CultureInfo.InvariantCulture));

                    game.Market15ShowCompany(1);
                    int baseRows=game.Market15Rows();
                    float p0=host.market15Price[1];
                    game.Market15Press(11);
                    float expectDn=Mathf.Clamp((float)Math.Round(p0*.99f,2),4f,480f);
                    bool dnOk=Mathf.Abs(game.Market15LimitTarget-expectDn)<.005f;
                    game.Market15Press(9);
                    bool confirmRowOk=game.Market15Rows()==baseRows+1;
                    game.Market15Press(13);
                    bool limBuyOk=host.market15LimSide[1]==1&&Mathf.Abs(host.market15LimPrice[1]-expectDn)<.005f&&Mathf.Abs(host.market15LimPrice[1]-p0)>.01f;
                    game.Market15Press(13);
                    bool cancelOk=host.market15LimSide[1]==0;
                    host.Market15Buy(game,1,1,out _);
                    game.Market15Press(12);
                    game.Market15Press(12);
                    float expectUp=Mathf.Clamp((float)Math.Round(Mathf.Clamp((float)Math.Round(expectDn*1.01f,2),4f,480f)*1.01f,2),4f,480f);
                    bool upOk=Mathf.Abs(game.Market15LimitTarget-expectUp)<.005f&&game.Market15LimitTarget>p0;
                    game.Market15Press(10);
                    game.Market15Press(13);
                    bool limSellOk=host.market15LimSide[1]==2&&Mathf.Abs(host.market15LimPrice[1]-expectUp)<.005f;
                    host.Market15CancelLimit(1);
                    host.Market15Sell(game,1,1,out _);
                    Check(baseRows==13&&dnOk&&confirmRowOk&&limBuyOk&&cancelOk&&upOk&&limSellOk,"market limit 1% controls",
                        baseRows+" "+expectDn.ToString("0.00",CultureInfo.InvariantCulture)+" "+expectUp.ToString("0.00",CultureInfo.InvariantCulture));

                    // Max limit buy sized at max(spot, limit) including spread & fee, and recomputed on +1% while pending.
                    game.Market15ShowCompany(1);
                    float spot1=host.market15Price[1];
                    int cashMax=game.StreetCash;
                    game.Market15Press(6); // Max
                    for(int k=0;k<5;k++)game.Market15Press(12); // +1%
                    game.Market15Press(9); // Limit buy (pend 3)
                    for(int k=0;k<3;k++)game.Market15Press(12); // +1% while pend 3
                    float hiLim=game.Market15LimitTarget;
                    game.Market15Press(13); // Confirm
                    int hiShares=host.market15LimShares[1];
                    int expectHi=host.Market15MaxBuyAt(hiLim,cashMax);
                    bool hiSizedOk=hiLim>spot1&&host.market15LimSide[1]==1&&hiShares==expectHi
                        &&hiShares>0&&host.Market15BuyCostAt(hiLim,hiShares)<=cashMax
                        &&host.Market15BuyCostAt(hiLim,hiShares+1)>cashMax;
                    host.Market15CancelLimit(1);

                    // Below spot: Max limit buy still uses max(spot, limit) = spot.
                    game.Market15ShowCompany(1);
                    game.Market15Press(6);
                    for(int k=0;k<5;k++)game.Market15Press(11); // -1%
                    float loLim=game.Market15LimitTarget;
                    game.Market15Press(9);
                    game.Market15Press(13);
                    int loShares=host.market15LimShares[1];
                    int expectLo=host.Market15MaxBuyAt(spot1,cashMax);
                    bool loSizedOk=loLim<spot1&&host.market15LimSide[1]==1&&loShares==expectLo;
                    host.Market15CancelLimit(1);
                    Check(hiSizedOk&&loSizedOk,"market max limit buy sizing",
                        hiShares+"=="+expectHi+" "+loShares+"=="+expectLo);

                    // A resting limit buy that fails for lack of cash stays active and notifies once, then fills when cash returns.
                    int h2=host.market15Shares[2];
                    int wantShares=10;
                    int cashBefore=game.StreetCash;
                    int drain=Mathf.Max(0,cashBefore-5);
                    if(drain>0)game.StreetPay(-drain,"probe");
                    host.Market15PlaceLimit(2,1,wantShares,480f,out _);
                    host.market15FillNote=null;host.market15Banner=null;host.market15BannerWait=99f;
                    host.Market15Advance(10f,14f,0);
                    bool stayed1=host.market15LimSide[2]==1&&host.market15LimShares[2]==wantShares&&host.market15Shares[2]==h2;
                    bool toldOnce=!string.IsNullOrEmpty(host.market15FillNote)
                        &&host.market15FillNote.IndexOf("cash",StringComparison.OrdinalIgnoreCase)>=0
                        &&host.market15Banner==host.market15FillNote;
                    host.market15FillNote=null;host.market15Banner=null;host.market15BannerWait=99f;
                    host.Market15Advance(10f,14f,0);
                    bool stayed2=host.market15LimSide[2]==1&&host.market15LimShares[2]==wantShares&&host.market15Shares[2]==h2;
                    bool silentAgain=host.market15FillNote==null&&host.market15Banner==null;
                    if(drain>0)game.StreetPay(drain,"probe");
                    int needNow=host.Market15BuyCost(2,wantShares);
                    int extraTop=game.StreetCash<needNow?needNow-game.StreetCash+100:0;
                    if(extraTop>0)game.StreetPay(extraTop,"probe");
                    host.Market15Advance(10f,14f,0);
                    bool filledAfter=host.market15LimSide[2]==0&&host.market15Shares[2]==h2+wantShares;
                    if(filledAfter)host.Market15Sell(game,2,wantShares,out _);
                    else host.Market15CancelLimit(2);
                    Check(stayed1&&toldOnce&&stayed2&&silentAgain&&filledAfter,"market limit cash fail stays and tells once",
                        $"{(stayed1?1:0)}{(toldOnce?1:0)}{(stayed2?1:0)}{(silentAgain?1:0)}{(filledAfter?1:0)}");

                    // Buy Max then price tick up before Confirm: clamps shares in both confirm text and Confirm.
                    game.Market15ShowCompany(1);
                    float maxTickPx=host.market15Price[1];
                    int maxHeld0=host.market15Shares[1];
                    game.Market15Press(6); // Max
                    game.Market15Press(7); // Buy
                    int nBeforeTick=host.Market15MaxBuy(1,game.StreetCash);
                    host.market15Price[1]=Mathf.Min(480f,maxTickPx*1.25f);
                    host.market15Serial++;
                    int nAfterTick=host.Market15MaxBuy(1,game.StreetCash);
                    game.Market15BakeNow(host);
                    string expectConfirm="Buy "+nAfterTick+"  $"+host.Market15BuyCost(1,nAfterTick);
                    bool confirmTextOk=nAfterTick>0&&nAfterTick<nBeforeTick&&game.Market15ConfirmText==expectConfirm;
                    game.Market15Press(13); // Confirm
                    bool buyClampedOk=host.market15Shares[1]==maxHeld0+nAfterTick;
                    if(host.market15Shares[1]>maxHeld0)host.Market15Sell(game,1,host.market15Shares[1]-maxHeld0,out _);
                    host.market15Price[1]=maxTickPx;host.market15Serial++;
                    Check(confirmTextOk&&buyClampedOk,"market buy max clamps after tick",
                        nBeforeTick+"->"+nAfterTick+" text="+(confirmTextOk?1:0)+" bought="+(buyClampedOk?1:0));

                    // Resting limit order shown next to Cancel limit, and "Limit @ $x" hidden while it rests.
                    game.Market15ShowCompany(1);
                    host.Market15PlaceLimit(1,1,10,84.10f,out _);
                    game.Market15BakeNow(host);
                    bool restTextOk=game.Market15RestingText=="Limit buy 10 @ $84.10";
                    var lRest=Homecoming.Market15ComputeCoLayout(true,true,false,false);
                    bool restLayoutOk=lRest.showCancel&&!lRest.showLimLabel&&lRest.limRest.width>0f&&!lRest.limRest.Overlaps(lRest.cancel);
                    host.Market15CancelLimit(1);
                    game.Market15BakeNow(host);
                    var lFree=Homecoming.Market15ComputeCoLayout(true,false,false,false);
                    bool clearedLayoutOk=game.Market15RestingText==""&&!lFree.showCancel&&lFree.showLimLabel;
                    Check(restTextOk&&restLayoutOk&&clearedLayoutOk,"market resting limit visible and hides draft line",
                        $"{(restTextOk?1:0)}{(restLayoutOk?1:0)}{(clearedLayoutOk?1:0)}");

                    // Unfillable limit sell notifies the player once when cleared.
                    host.Market15Buy(game,3,2,out _);
                    host.Market15PlaceLimit(3,2,2,4f,out _);
                    host.Market15Sell(game,3,2,out _);
                    host.market15FillNote=null;host.market15Banner=null;host.market15BannerWait=99f;
                    host.Market15Advance(10f,14f,0);
                    bool deadCleared=host.market15LimSide[3]==0;
                    bool deadTold=!string.IsNullOrEmpty(host.market15FillNote)&&host.market15Banner==host.market15FillNote;
                    host.market15FillNote=null;host.market15Banner=null;host.market15BannerWait=99f;
                    host.Market15Advance(10f,14f,0);
                    bool deadSilent=host.market15FillNote==null&&host.market15Banner==null;
                    Check(deadCleared&&deadTold&&deadSilent,"market unfillable limit notifies once",
                        $"{(deadCleared?1:0)}{(deadTold?1:0)}{(deadSilent?1:0)}");
                }else Check(false,"game for trade", "0");

                Check(fails==0,"market15",fails.ToString());
            }catch(Exception e){
                Debug.Log("PROBE FAIL market15 exception "+e.GetType().Name);
            }
            Application.Quit();
        }

        void OnDestroy(){if(market15ProbeLive==this)market15ProbeLive=null;}
    }
}
