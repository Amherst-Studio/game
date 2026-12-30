#if AMHERST_TESTS
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal IEnumerator Woods128View(Vector2 eye,Vector2 aim,string label,float fov=56){
            Place(eye,WorldData.Heading(aim-eye));
            walking=true;
            parked=eye+Vector2.right*400;
            HoldCamera(data.World(eye,1.72f),data.World(aim,1.15f),fov);
            try{
                yield return Stream13Settle(35);
                Require(town.Tile(eye)!=null&&town.Tile(aim)!=null,label+" streamed");
                yield return Shot("woods128-"+label);
            }finally{ReleaseCamera();}
        }

        internal IEnumerator Woods128Edge(string time){
            // Keep the same road and camera positions when the canopy survey changes.
            var at=new Vector2(5470.53f,-6089.31f);
            yield return VisitPond84(at);
            var road=town.Street(at);
            var along=WorldData.Direction(road.heading);
            var side=new Vector2(-along.y,along.x);
            var target=road.point+side*(road.width+9);
            yield return Woods128View(road.point-along*13,target,time+"-forward");
            yield return Woods128View(road.point+along*13,target,time+"-reverse");
            foreach(int distance in new[]{108,132,157}){
                var eye=road.point-along*Mathf.Sqrt(distance*distance-(target-road.point).sqrMagnitude);
                yield return Woods128View(eye,target,time+"-"+distance+"m",22);
            }
            var site=Shelter28Site.Find(data);
            yield return Woods128View(site.Map(-8,7),site.Map(3,-8),time+"-clearing");
        }

        internal bool Woods128OnSand=>SkipBeach()!=0;
        internal bool Woods128IdleHidden=>Woods128YieldLesson;
        internal bool Woods128ThrowVisible(){
            var saved=stone;
            try{
                stone=default;
                stone.TapStone();
                if(Woods128YieldLesson)return false;
                stone.TapStone();
                if(Woods128YieldLesson)return false;
                stone.Tick(5);
                return stone.phase==SkipPhase.Result&&!Woods128YieldLesson;
            }finally{stone=saved;}
        }
        internal IEnumerator Woods128BeachPhoto(string label){
            for(int i=0;i<10;i++)yield return null;
            yield return Shot("woods128-"+label);
        }
    }

    public sealed partial class Events16Host
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Woods128Probe(){
            if(!Valley.Probe("-woods128Probe")||Valley.Headless)return;
            Events16Boot();
            Live.events16Probe=true;
            Live.StartCoroutine(Live.Woods128Run());
        }
        int woods128Failures;
        void Woods128Check(bool ok,string label){
            if(!ok)woods128Failures++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} woods128 {label}");
        }
        IEnumerator Woods128Pond(Homecoming g,string time,int kind){
            var race=(StoryPond84)Quest84Of(kind);
            yield return g.VisitPond84(race.ProbeCenter);
            if(!race.ProbePlace(g,out var at,out float face)){
                Woods128Check(false,"race start");yield break;
            }
            var forward=WorldData.Direction(face);
            var near=at+forward*2.5f;
            g.StandPond84(near,at);
            if(!Events16Begin(g,kind,at,face,true)){
                Woods128Check(false,"race offer");yield break;
            }
            try{
                Events16LiveTick(g,.05f);
                Woods128Check(g.Woods128OnSand&&g.Woods128IdleHidden,time+" leader offer");
                Woods128Check(g.Woods128ThrowVisible(),time+" aim, flight and result");
                yield return g.Woods128BeachPhoto(time+"-offer");
                g.coop29Helper=near;
                try{
                    Woods128Check(g.Woods128IdleHidden,time+" helper offer");
                    g.coop29Helper=at+forward*12;
                    Woods128Check(!g.Woods128IdleHidden,time+" distant helper");
                }finally{g.coop29Helper=null;}
                if(kind==20){
                    Events16Help(g);
                    Woods128Check(Events16Asking&&g.Woods128IdleHidden,"choosing stake");
                }
                // Stay on the same sand so the lesson can return without resetting the beach.
                var side=new Vector2(-forward.y,forward.x);
                for(int i=0;i<20;i++){
                    var p=near+side*((i%2==0?1:-1)*(10+i/2));
                    if(!g.TownView.OnSand(p)||!Foot42(g,p))continue;
                    g.StandPond84(p,at);
                    break;
                }
                Events16LiveTick(g,.05f);
                Woods128Check(g.Woods128OnSand&&!Events16Offers&&!g.Woods128IdleHidden,time+" walk away");
                yield return g.Woods128BeachPhoto(time+"-away");
            }finally{Events16Clear("fresh");}
        }
        IEnumerator Woods128Run(){
            float until=Time.realtimeSinceStartup+120;
            while((!events16Ready||!events16Game.Events16FolkReady)&&Time.realtimeSinceStartup<until)yield return null;
            if(!events16Ready||!events16Game.Events16FolkReady){
                Woods128Check(false,"cast ready");Application.Quit(3);yield break;
            }
            var g=events16Game;
            g.SetupPond84(false);
            for(int pass=0;pass<2;pass++){
                string time=pass==0?"day":"night";
                Valley.RequestHour(pass==0?13:22,true);
                yield return g.Woods128Edge(time);
                yield return Woods128Pond(g,time,20+pass);
            }
            Debug.Log($"PROBE woods128 failures={woods128Failures}");
            Application.Quit(woods128Failures==0?0:3);
        }
    }
}
#endif
