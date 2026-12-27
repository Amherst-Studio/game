#if AMHERST_TESTS
using System;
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
#endif
