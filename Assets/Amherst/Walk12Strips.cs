#if AMHERST_TESTS
using System;
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// -detail -moveProbe -walk12Strips [-walk12Land | -walk12Hit]: film strips of every
// landing kind from the side and of hits at 5, 8 and 15 m/s from front, side and
// rear (through the game's own lens), with PASS or FAIL lines.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator Walk12Strips(Vector2 lane,Vector2 way){
            bool land=!Valley.Has("-walk12Hit"),hit=!Valley.Has("-walk12Land");
            if(land)yield return Walk12Landings(lane,way);
            if(hit)yield return Walk12Hits();
        }
        IEnumerator Walk12Landings(Vector2 lane,Vector2 way){
            // drop, speed, direction held, what should come of it
            var cases=new (string name,float drop,float speed,bool held,M10 kind,bool run)[]{
                ("runon-2m-sprint",1.8f,6.5f,true,M10.Land,true),
                ("runon-1m5-walk",1.5f,1.6f,true,M10.Land,true),
                ("roll-3m-sprint",3f,6.5f,true,M10.Roll,true),
                ("roll-4m8-jog",4.8f,3.6f,true,M10.Roll,true),
                ("crouch-2m-still",2f,0,false,M10.Land,false),
                ("crouch-4m5-let-go",4.5f,3.6f,false,M10.Land,false),
                ("over-5m-6m-held",6f,3.6f,true,M10.Roll,true),
            };
            var end=new WaitForEndOfFrame();
            yield return Move10Visit(lane);FolkClear();
            foreach(var c in cases){
                Move10Put(lane,Heading(way));yield return Move10Frames(10);
                m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=c.drop;m10Peak=m10Y;m10Vel=way*c.speed;
                bool run=c.speed>2;
                m10LastLandKind=M10.Ground;
                Move10SheetBegin();
                float height=m10Y-c.drop,slow=99,late=0;int down=-1,frame=0;M10 kind=M10.Ground;
                for(;frame<200&&move10Cell<Move10Across*2;frame++){
                    m10InDir=c.held?way:default;m10InRun=c.held&&run;
                    m10InJog=c.held&&c.speed>2&&c.speed<4;
                    Move10Watch(0,way,height);
                    yield return end;
                    if(down<0&&m10LastLandKind!=M10.Ground){down=frame;kind=m10LastLandKind;}
                    if(down>=0){
                        int since=frame-down;
                        if(since<30)slow=Mathf.Min(slow,m10Vel.magnitude);
                        if(since==30)late=m10Vel.magnitude;
                    }
                    bool take=down<0?Mathf.Max(0,m10Y-height)<.9f&&frame%3==0:(frame-down)%3==0;
                    if(take)Move10SheetAdd();
                    yield return null;
                }
                Move10SheetSave("land-"+c.name);
                m10InDir=default;m10InRun=m10InJog=false;
                yield return Move10Frames(40);
                bool keeps=!c.held||c.drop>5||slow>=c.speed*.7f;     // over 5 m is the old landing
                bool stops=c.held||late<.4f;
                Move10Line(kind==c.kind&&keeps&&stops&&m10State==M10.Ground,
                    Move10F($"landing {c.name}: {kind}, came down at {c.speed:F1} m/s, slowest in the next second {slow:F1}, at 1 s {late:F1}, then {m10State}"));
            }
            ReleaseCamera();
        }
        IEnumerator Walk12Hits(){
            var old=Valley.TrafficCap;Valley.TrafficCap=14;
            yield return Move10Visit(new Vector2(-389.5f,1575));FolkClear();
            for(int i=0;i<240;i++)yield return null;
            string[] faces={"front","side","rear"};
            var at=new[]{0,2,4,6,8,10,12,15,18,22,27,33,42,55,70,95};
            var end=new WaitForEndOfFrame();
            foreach(float pace in new[]{5f,8f,15f})for(int face=0;face<3;face++){
                ReleaseCamera();
                bool hit=false;
                yield return Move10Struck("hit",pace,face,.25f,false,(h,c)=>hit=h);
                if(!hit){Move10Line(false,Move10F($"hit {pace:F0} m/s {faces[face]}: never touched"));continue;}
                Move10SheetBegin();
                float thrown=0;var from=player;int frame=0,cell=0,out_=0,inside=0,after=0;float fold=0,high=0;
                walk12Ticks=walk12Worst=0;walk12Timed=0;
                // How deep the head and trunk go under the drawn bodywork of the car that struck them.
                var car=walk12Striker;float[] shell=car==null?null:Walk12Hull(car.type);
                float headSink=0,trunkSink=0;int sunkFrames=0;
                while(frame<600&&after<20){
                    yield return end;
                    if(cell<at.Length&&frame==at[cell]){Move10SheetAdd();cell++;}
                    if(m10Doll!=null){
                        thrown=Mathf.Max(thrown,(player-from).magnitude);
                        fold=walk12Fold;high=walk12High;
                        if(!m10Doll.rising&&frame>12){
                            var d=m10Doll.doll;bool gone=false;
                            for(int i=0;i<d.count;i++){
                                var v=lens.WorldToViewportPoint(d.now[i]);
                                if(v.z<0||v.x<0||v.x>1||v.y<0||v.y>1)gone=true;
                            }
                            if(gone)out_++;
                        }
                        if(Move10InShape(lens.transform.position))inside++;
                        if(shell!=null&&!m10Doll.rising){
                            var drawn=car.forward.normalized;var aside=new Vector2(-drawn.y,drawn.x);
                            float deck=data.Height(car.lane),half=BodyWidth(car)*.5f,long_=BodyLength(car)*.5f;bool under=false;
                            var doll=m10Doll.doll;
                            for(int i=0;i<4;i++){
                                float y=Rag10Lowest(doll.body[i],doll.shape[i]);
                                var rel=Move10Map(doll.body[i].worldCenterOfMass)-car.lane;
                                float back=long_-Vector2.Dot(rel,drawn);
                                if(Mathf.Abs(Vector2.Dot(rel,aside))>half-.15f||back<.1f||back>long_*2-.2f)continue;
                                float k=back/Walk12Slice;int k0=Mathf.Min((int)k,shell.Length-2);
                                float sink=deck+Mathf.Lerp(shell[k0],shell[k0+1],k-k0)-y;
                                // Below the car altogether is not "in the bonnet".
                                if(y<deck+.45f)continue;
                                if(i==3)headSink=Mathf.Max(headSink,sink);else trunkSink=Mathf.Max(trunkSink,sink);
                                under|=sink>.08f;
                            }
                            if(under)sunkFrames++;
                        }
                    }else after++;
                    frame++;
                    yield return null;
                }
                Move10SheetSave(Move10F($"hit-{pace:F0}mps-{faces[face]}"));
                bool stood=m10State==M10.Ground&&m10Doll==null;
                Move10Line(stood&&out_==0&&(!walk12Hits||fold>40)&&thrown>1,
                    Move10F($"hit {pace:F0} m/s from the {faces[face]}: trunk tipped {fold:F0} deg while the car pushed, hips rose to {high:F2} m, thrown {thrown:F1} m, body partly out of the picture {out_} frames, lens inside something {inside}, stood {stood}, type {(car==null?-1:car.type%6)}, under the drawn bodywork: head {headSink*100:F0} cm, trunk {trunkSink*100:F0} cm, {sunkFrames} frames over 8 cm, solid car {Move10Ms(walk12Ticks)/Math.Max(1,walk12Timed):F3} ms a step, worst {Move10Ms(walk12Worst):F3}"));
                yield return Move10Frames(30);
            }
            Valley.TrafficCap=old;
        }
    }
}
#endif
