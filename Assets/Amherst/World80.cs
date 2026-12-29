using UnityEngine;
using UnityEngine.Networking;
using Clock80=System.Diagnostics.Stopwatch;
using District80=Amherst.Valley.District;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Keep the streaming decoder only while the listener is close enough.
        sealed class Layer80
        {
            internal AudioSource source80;
            internal AudioLowPassFilter filter80;
            internal UnityWebRequest request80;
            internal Voice76.Line76 line80;
            internal float level80,target80,cut80;
            internal Vector3 origin80;
            internal void Release80(){
                request80?.Dispose();request80=null;
                source80.Stop();
                var clip=source80.clip;
                source80.clip=null;
                if(clip)Object.Destroy(clip);
                line80=null;level80=target80=0;
            }
        }
        struct Want80
        {
            internal string group80;
            internal float gain80,score80,cut80;
            internal Vector3 at80;
            internal bool spatial80;
        }
        // TownSound reserves three more layers for pine, highway and field insects.
        readonly Want80[] wanted80=new Want80[7];
        readonly Layer80[] layers80=new Layer80[7];
        int n80,minute80=-1;
        float poll80,duck80=1,smoke80;
        bool room80,cabin80;
        readonly System.Collections.Generic.Dictionary<string,int> takes80=new(96);
        void Begin80(){
            for(int i=0;i<layers80.Length;i++){
                var go=new GameObject("World ambience");
                go.transform.SetParent(transform,false);
                var src=go.AddComponent<AudioSource>();
                src.playOnAwake=false;src.loop=true;src.dopplerLevel=0;src.volume=0;
                src.priority=160;src.rolloffMode=AudioRolloffMode.Linear;
                var filter=go.AddComponent<AudioLowPassFilter>();
                layers80[i]=new Layer80{source80=src,filter80=filter};
            }
        }
        void End80(){
            foreach(var l in layers80)if(l!=null){l.Release80();Destroy(l.source80.gameObject);}
            System.Array.Clear(layers80,0,layers80.Length);
        }
        void Bed80(string group,float gain,bool outside=true,Vector3? at=null,float radius=0,float priority=1){
            float distance=at.HasValue?Vector3.Distance(at.Value,Valley.CamPos):0;
            float far=radius>0?Mathf.Clamp01(distance/radius):0;
            bool shut=outside&&(room80||cabin80);
            gain*= (shut?.28f:1)*(1-far)*(1-far);
            if(gain<.003f)return;
            float score=gain*priority;
            // Two nearby counters can request the same recording.
            for(int k=0;k<n80;k++)if(wanted80[k].group80==group){
                if(score<=wanted80[k].score80)return;
                n80--;
                for(int j=k;j<n80;j++)wanted80[j]=wanted80[j+1];
                break;
            }
            int i=0;
            while(i<n80&&wanted80[i].score80>=score)i++;
            if(i>=wanted80.Length)return;
            n80=Mathf.Min(wanted80.Length,n80+1);
            for(int j=n80-1;j>i;j--)wanted80[j]=wanted80[j-1];
            wanted80[i]=new Want80{group80=group,gain80=gain,score80=score,at80=at??Valley.CamPos,
                spatial80=at.HasValue,cut80=shut?1250:Mathf.Lerp(19500,1800,far)};
        }
        void Match80(){
            foreach(var l in layers80)l.target80=0;
            for(int i=0;i<n80;i++){
                ref var w=ref wanted80[i];
                Layer80 slot=null;
                foreach(var l in layers80){
                    if(l.line80?.group==w.group80){slot=l;break;}
                    if(l.line80==null)slot=l;
                }
                if(slot==null)continue;
                if(slot.line80==null){
                    if(!takes80.TryGetValue(w.group80,out int index))index=minute80&1;
                    var line=Voice76.Loop80(w.group80,index);
                    if(line==null||!line.loop80)continue;
                    takes80[w.group80]=1-index;
                    slot.line80=line;
                    var get=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(line.path).AbsoluteUri,AudioType.OGGVORBIS);
                    ((DownloadHandlerAudioClip)get.downloadHandler).streamAudio=true;
                    slot.request80=get;get.SendWebRequest();
                }
                slot.target80=w.gain80;slot.origin80=w.at80;
                slot.cut80=w.cut80;
                slot.source80.spatialBlend=w.spatial80?1:0;
                // Distance has already been applied for ranking.
                slot.source80.maxDistance=1100;slot.source80.minDistance=1000;
            }
        }
        void World80(float dt){
            if(Valley.Headless||coop16ServerOn||!ready||data==null||town==null)return;
#if AMHERST_TESTS
            long stamp=Clock80.GetTimestamp();
#endif
            if(layers80[0]==null)Begin80();
            bool silent=mute||Valley.Muted||Valley.Paused||!On(Valley.Sys.Audio);
            bool duck=Voice76.Duck80||Score17Talk||!Valley.OnFoot&&Valley.Load>.32f;
            duck80=Mathf.MoveTowards(duck80,duck?.55f:1,Time.unscaledDeltaTime*(duck?7:1.4f));
            if(!silent&&(poll80-=dt)<=0){
                poll80=.14f;n80=0;Survey80();Match80();
            }
            foreach(var l in layers80){
                if(l.line80==null)continue;
                var src=l.source80;
                var get=l.request80;
                if(get!=null&&get.isDone){
                    if(get.result==UnityWebRequest.Result.Success)src.clip=DownloadHandlerAudioClip.GetContent(get);
                    get.Dispose();l.request80=null;
                    if(!src.clip){
                        Debug.LogError("World sound unavailable "+l.line80.file);
                        l.line80.loop80=false;l.Release80();continue;
                    }
                    src.volume=0;src.Play();
                }
                l.level80=Mathf.MoveTowards(l.level80,l.target80,dt*.38f);
                if(l.target80==0&&l.level80==0){l.Release80();continue;}
                src.transform.position=src.spatialBlend>0?l.origin80:Valley.CamPos;
                l.filter80.cutoffFrequency=Mathf.Lerp(l.filter80.cutoffFrequency,l.cut80,Mathf.Min(1,dt*8));
                src.volume=silent?0:l.level80*MixBus.AmbienceVolume*duck80;
            }
#if AMHERST_TESTS
            ticks80+=Clock80.GetTimestamp()-stamp;frames80++;
#endif
        }
        void Survey80(){
            Vector2 p=Valley.PlayerMap;
            var district=Valley.Region;
            float h=Valley.Hour,rain=Mathf.Clamp01(Valley.Rain),wind=Valley.Wind.magnitude;
            bool day=h>=6&&h<18,evening=h>=18&&h<22;
            bool campus=district==District80.College||district==District80.Campus;
            bool city=district==District80.Downtown||district==District80.Commercial;
            bool homes=district==District80.Home||district==District80.Residential;
            bool trees=district==District80.Woods||!city&&!campus&&canopy>.62f;
            bool dealer=town.DealerFound78&&DealerLot78.Inside78(p);
            room80=rooms19Room!=null||dealer;
            cabin80=ClosedCar76&&(Valley.FirstPerson||SeatView);     // the seat view is only known later in the frame
            float chill=season22?.cold??Valley.Night;
            float hill=Span(data.Height(p),105,155);
            float elevation=1-Span(Valley.CamPos.y-data.Height(p),4,55);
            float water=1-Span(Mathf.Abs(data.lakes.Distance(p)),2,12);
            bool pond=(p-data.stops[1].position).sqrMagnitude<420*420;
            float dry=(1-rain*.74f)*Mathf.Lerp(.38f,1,elevation);
            Bed80(h>=3&&h<5?"fx.beforeday":city?(day?"fx.center":evening?"fx.supper":"fx.latenight"):
                campus&&h>=8&&h<20?"fx.quad":trees?(day?"fx.grove":"fx.darkwood"):homes?(day||evening?"fx.porch":"fx.lowair"):
                hill>.6f?"fx.ridge":day?(chill>.3f?"fx.fields":"fx.field"):"fx.lowair",.18f*dry,true,null,0,3);
            Bed80(city||campus?"fx.tarmac":homes?"fx.hedge":wind>5?"fx.gale":"fx.breeze",
                (city||campus?.085f:Mathf.Clamp(.06f+wind*.018f,.07f,.21f))*dry,true,null,0,2);
            if(water>0)Bed80(pond?(wind>4?"fx.pondwind":day?"fx.reed":"fx.pondnight"):
                "fx.current",.32f*water*elevation);
            if(trees||canopy>.28f)Bed80(chill>.72f?"fx.wintertwig":"fx.canopy",Mathf.Min(.23f,wind*.036f));
            if(city&&wind>3)Bed80("fx.whistle",Mathf.Min(.16f,(wind-3)*.035f));
            if(room80)Interior80(dealer);
            if(rain>.72f)Storm80(h,p);
            if(rain>.015f){
                Bed80(trees||canopy>.54f?"fx.rainleaf":
                    rain<.29f?"fx.drizzle":rain>.81f?"fx.pour":"fx.rainroad",rain*.31f);
                if(cabin80){
                    Bed80("fx.raincab",rain*.38f,false,null,0,5);
                    Bed80(rain>.6f?"fx.windshield":"fx.mistglass",rain*.17f,false);
                }
                if(room80)Bed80(dealer?"fx.raintin":"fx.rainpane",rain*.31f,false);
                if(city||homes)Bed80(room80?"fx.gutter":"fx.drain",rain*.1f);
            }
            if(!room80&&!cabin80&&(walking||TriumphRiding||Bike29Riding)){
                float rush=Mathf.Max(Mathf.Abs(Valley.Speed),m10State==M10.Air?Mathf.Abs(m10Vy):0);
                Bed80("fx.ears",Mathf.Min(.34f,(rush-2.8f)*.024f),false);
            }
            Objects80(p,rain);
            Passing80(p,h,city,campus,homes,trees,water,pond,chill);
            Car80();
        }
    }
}
