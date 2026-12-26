using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// Scripted run of the Triumph: -amherstTest triumphProbe (add -detail for the rag doll and the other systems).
// Logs PASS or FAIL per item.
// Traffic is left out of the bike's collision during the run, so a passing car cannot decide it.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int triumphFailures;
        void TriumphCheck(string name,bool ok,string detail){
            if(!ok)triumphFailures++;
            Debug.Log($"AMHERST triumphProbe {(ok?"PASS":"FAIL")} {name}: {detail}");
        }
        IEnumerator TriumphFrames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator TriumphPress(Key key){
            castTaps.Add(key);
            yield return null;
            castTaps.Clear();
            yield return TriumphFrames(3);
        }
        // A straight stretch of road, 75 m or more, that is really clear for the bike. The car is put at its
        // start, so the first 4 m are the car's own.
        const float TriumphRun=70;
        float TriumphClear(Vector2 a,Vector2 dir,out string why){
            why="";
            for(float d=4;d<=TriumphRun;d+=.5f){
                var p=a+dir*d;
                why=town.Tile(p)==null?"not loaded":data.spans.At(p)!=null?"bridge":TriumphRule(p,.6f)?"map rule":!TriumphStandable(p,.6f)?"solid shape":"";
                if(why.Length>0)return d;
            }
            return TriumphRun;
        }
        IEnumerator TriumphRoad(Action<bool,Vector2,Vector2> found){
            var home=player;
            var list=new System.Collections.Generic.List<(float far,Vector2 a,Vector2 dir)>();
            foreach(var road in data.roads){
                var points=road.points;
                for(int i=0;i<points.Length-1;){
                    // The longest run from here that stays within .7 m of one line.
                    int end=i+1;
                    for(int j=i+2;j<points.Length;j++){
                        var line=(points[j]-points[i]).normalized;
                        bool straight=true;
                        for(int k=i+1;k<j&&straight;k++){var v=points[k]-points[i];straight=Mathf.Abs(v.x*line.y-v.y*line.x)<.7f;}
                        if(!straight)break;
                        end=j;
                    }
                    Vector2 a=points[i],b=points[end];
                    if((b-a).magnitude>=TriumphRun+5){var dir=(b-a).normalized;list.Add(((a-home).sqrMagnitude,a+dir*2,dir));}
                    i=end;
                }
            }
            list.Sort((x,y)=>x.far.CompareTo(y.far));
            float best=0;string reason="none straight enough";
            for(int i=0;i<Mathf.Min(250,list.Count);i++){
                Teleport(list[i].a,Heading(list[i].dir));
                yield return TriumphFrames(6);
                floor=null;
                float clear=TriumphClear(list[i].a,list[i].dir,out string why);
                if(clear>=TriumphRun){found(true,list[i].a,list[i].dir);yield break;}
                if(clear>best){best=clear;reason=why;}
            }
            Debug.Log($"AMHERST triumphProbe road search: {list.Count} straight runs, best clear {best:F0} m, stopped by {reason}");
            found(false,default,default);
        }
        void TriumphRestart(Vector2 at,Vector2 dir){
            castHeld.Clear();
            Move10LimpDrop();TriumphGiveMove10();triumphDoll=false;triumphLie=0;
            walking=true;player=lastPose=at;
            TriumphParkAt(at,Heading(dir));
            TriumphMount();
        }
        internal IEnumerator TriumphProbe(){
            triumphScripted=true;mute=true;
            Time.captureDeltaTime=1f/60;
            for(int i=0;i<3600&&!triumphPlaced;i++)yield return null;
            if(!triumphPlaced){TriumphCheck("setup",false,"no model or no free ground for the bike");TriumphFinish();yield break;}
            bool ok=false;Vector2 start=default,dir=default;
            yield return TriumphRoad((a,b,c)=>{ok=a;start=b;dir=c;});
            if(!ok){TriumphCheck("setup",false,"no clear straight road found");TriumphFinish();yield break;}
            Debug.Log($"AMHERST triumphProbe road at ({start.x:F1},{start.y:F1}) model {(triumphBare!=null?"bare":"loaded")}");
            float bearing=Heading(dir);

            // ---- F goes to whichever is nearer, the car or the bike
            Teleport(start,bearing);
            yield return TriumphFrames(30);
            yield return TriumphPress(Key.F);
            var out1=(player-parked).normalized;
            TriumphParkAt(player+out1*1.8f,bearing);
            yield return TriumphPress(Key.F);
            TriumphCheck("car keeps enter when nearer",!walking&&triumphState==TriumphState.Parked,$"walking {walking}, bike {triumphState}");
            if(!walking)yield return TriumphPress(Key.F);
            out1=(player-parked).normalized;
            TriumphParkAt(player+out1*.6f,bearing);
            yield return TriumphPress(Key.F);
            TriumphCheck("bike takes enter when nearer",walking&&triumphState==TriumphState.Riding,
                $"walking {walking}, bike {triumphState}, car {Vector2.Distance(TriumphBikeMap,parked):F1} m away");
            if(triumphState==TriumphState.Riding)yield return TriumphPress(Key.F);

            // ---- gets on
            if(!walking)yield return TriumphPress(Key.F);
            TriumphAbandon();
            var stand=parked+dir*9;
            player=lastPose=stand;
            TriumphParkAt(stand+dir*1.4f,bearing);
            yield return TriumphFrames(10);
            yield return TriumphPress(Key.F);
            TriumphCheck("gets on",triumphState==TriumphState.Riding,$"bike {triumphState}, rider {Vector2.Distance(player,TriumphBikeMap):F2} m from its origin");
            if(triumphState!=TriumphState.Riding){TriumphFinish();yield break;}

            // ---- 30 mph and stop
            var from=TriumphBikeMap;
            castHeld.Add(Key.W);
            int frames=0;
            while(frames<600&&triumphState==TriumphState.Riding&&triumphBike.Speed<13.42f){frames++;yield return null;}
            float top=triumphState==TriumphState.Riding?triumphBike.Speed:0;
            castHeld.Clear();castHeld.Add(Key.S);
            int braking=0;
            while(braking<600&&triumphState==TriumphState.Riding&&triumphBike.Speed>.3f){braking++;yield return null;}
            castHeld.Clear();
            TriumphCheck("30 mph and stops",top>=13.4f&&triumphState==TriumphState.Riding&&triumphBike.Speed<=.5f,
                $"{top*2.23694f:F1} mph in {frames/60f:F1} s, stop in {braking/60f:F1} s, {Vector2.Distance(from,TriumphBikeMap):F0} m, bike {triumphState}");

            // ---- turns
            TriumphRestart(start+dir*12,dir);
            yield return TriumphFrames(5);
            int hits=triumphHits;
            castHeld.Add(Key.W);
            for(int i=0;i<600&&triumphState==TriumphState.Riding&&triumphBike.Speed<7;i++)yield return null;
            float lean=0,right=0,left=0;
            for(int i=0;i<108&&triumphState==TriumphState.Riding;i++){
                castHeld.Clear();
                if(triumphBike.Speed<7)castHeld.Add(Key.W);
                castHeld.Add(i<27||i>=81?Key.D:Key.A);
                yield return null;
                lean=Mathf.Max(lean,Mathf.Abs(triumphBike.Lean)*Mathf.Rad2Deg);
                float off=Mathf.DeltaAngle(bearing*Mathf.Rad2Deg,triumphBike.Heading*Mathf.Rad2Deg);
                right=Mathf.Max(right,off);left=Mathf.Min(left,off);
            }
            castHeld.Clear();
            yield return TriumphFrames(60);
            TriumphCheck("turns without falling",triumphState==TriumphState.Riding&&lean>10&&right-left>10&&hits==triumphHits,
                $"lean {lean:F0} deg, heading {left:F0}..{right:F0} deg, wall hits {triumphHits-hits}, bike {triumphState}");

            // ---- a thin wall across the road at 30 mph or more
            TriumphRestart(start+dir*5,dir);
            yield return TriumphFrames(5);
            var wallAt=TriumphBikeMap+dir*55;
            var across=new Vector2(-dir.y,dir.x);
            float ground=data.Height(wallAt);
            var keepBlock=m10Block;bool keepHas=m10HasBlock;
            m10Block=new Solid8Shape{source=Solid8Source.Rail,c=wallAt,axis=across,hx=5,hz=.04f,y0=ground-1,y1=ground+2,walk=.24f};
            m10HasBlock=true;
            triumphLastHit=0;
            float fastest=0,deepest=-1e9f;
            castHeld.Add(Key.W);
            for(int i=0;i<600&&triumphState==TriumphState.Riding;i++){
                yield return null;
                fastest=Mathf.Max(fastest,triumphBike.Speed);
                deepest=Mathf.Max(deepest,Vector2.Dot(TriumphBikeMap+Direction(triumphBike.Heading)*.9f-wallAt,dir));
            }
            castHeld.Clear();
            for(int i=0;i<180;i++){
                yield return null;
                deepest=Mathf.Max(deepest,Vector2.Dot(TriumphBikeMap+Direction(triumphBike.Heading)*.9f-wallAt,dir));
            }
            bool doll=triumphDoll;
            TriumphCheck("does not pass through a wall",triumphLastHit>=13.4f&&deepest<0,
                $"hit at {triumphLastHit*2.23694f:F1} mph, front stayed {-deepest:F2} m short, bike {triumphState}");
            TriumphCheck("falls",triumphState==TriumphState.Down,$"bike {triumphState}, {(doll?"rag doll":"simple fall")}");

            // ---- gets up and picks the bike up
            for(int i=0;i<1500&&(Move10Limp||triumphLie>0);i++)yield return null;
            yield return TriumphFrames(10);
            player=lastPose=TriumphBikeMap-dir*1.4f;
            yield return TriumphFrames(5);
            yield return TriumphPress(Key.F);
            TriumphCheck("gets up and picks the bike up",triumphState==TriumphState.Parked&&walking&&!Move10Limp,$"bike {triumphState}, limp {Move10Limp}");
            m10Block=keepBlock;m10HasBlock=keepHas;

            // ---- gets off
            TriumphRestart(start+dir*20,dir);
            yield return TriumphFrames(5);
            castHeld.Add(Key.W);
            yield return TriumphFrames(60);
            castHeld.Clear();castHeld.Add(Key.S);
            for(int i=0;i<600&&triumphState==TriumphState.Riding&&triumphBike.Speed>.3f;i++)yield return null;
            castHeld.Clear();
            yield return TriumphFrames(10);
            yield return TriumphPress(Key.F);
            float away=Vector2.Distance(player,TriumphBikeMap);
            bool free=walking&&TriumphStandable(player,.28f);
            TriumphCheck("gets off on free ground",triumphState==TriumphState.Parked&&walking&&free&&away>.6f&&away<2.5f,
                $"bike {triumphState}, {away:F2} m beside it, free {free}");
            TriumphFinish();
        }
        void TriumphFinish(){
            castHeld.Clear();castTaps.Clear();
            Time.captureDeltaTime=0;
            Debug.Log($"AMHERST triumphProbe done: {triumphFailures} failed");
#if UNITY_EDITOR
            if(Application.isBatchMode)UnityEditor.EditorApplication.Exit(triumphFailures==0?0:3);
#endif
            Application.Quit(triumphFailures==0?0:3);
        }
    }

    // Takes over from the stock test run once the game is up.
    sealed class TriumphProbeDriver:MonoBehaviour{
        bool begun;
        internal static bool Wanted=>Valley.Testing&&(Valley.Has("triumphProbe")||Valley.Has("-triumphProbe"));
        void Update(){
            var game=Homecoming.Game;
            if(begun||game==null||!game.TriumphReady)return;
            begun=true;
            game.StopAllCoroutines();
            game.StartCoroutine(Guard(game.TriumphProbe()));
        }
        // An exception anywhere in the run is a failure, not a hang.
        static IEnumerator Guard(IEnumerator run){
            var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(run);
            while(stack.Count>0){
                object current;
                try{
                    if(!stack.Peek().MoveNext()){stack.Pop();continue;}
                    current=stack.Peek().Current;
                }catch(Exception e){
                    Debug.LogException(e);Debug.Log("AMHERST triumphProbe FAIL run: "+e.Message);
#if UNITY_EDITOR
                    if(Application.isBatchMode)UnityEditor.EditorApplication.Exit(3);
#endif
                    Application.Quit(3);yield break;
                }
                if(current is IEnumerator inner)stack.Push(inner);else yield return current;
            }
        }
#if UNITY_EDITOR
        // Headless run without a player build:
        // unity run . -- -amherstTest triumph triumphProbe -triumphEditorPlay
        [UnityEditor.InitializeOnLoadMethod]
        static void PlayInEditor(){
            if(!Application.isBatchMode||Array.IndexOf(Environment.GetCommandLineArgs(),"-triumphEditorPlay")<0)return;
            UnityEditor.EditorApplication.update+=Begin;
        }
        static void Begin(){
            if(UnityEditor.EditorApplication.isCompiling||UnityEditor.EditorApplication.isUpdating)return;
            UnityEditor.EditorApplication.update-=Begin;
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode||UnityEditor.SessionState.GetBool("triumphPlayed",false))return;
            UnityEditor.SessionState.SetBool("triumphPlayed",true);
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Amherst.unity");
            UnityEditor.EditorApplication.isPlaying=true;
        }
#endif
    }
}
