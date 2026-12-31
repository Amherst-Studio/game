#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly string[] Gif212Scenes={"sprint","turn","stop","bump","vault"};

        // Start at the sidewalk and leave room for the camera on the street side.
        bool Gif212Street(Front front,out Vector2 at,out Vector2 way,out Vector2 side){
            way=front.direction.normalized;
            side=new Vector2(-way.y,way.x);
            if(Vector2.Dot(side,front.door-front.lane)>0)side=-side;
            for(int i=0;i<=20;i++){
                at=front.lane-way*12-side*(10-i*.5f);
                // Leave space on both sides for the arc of the reversal and the camera.
                if(Move10Run(at-way*3,way,34)<34||Move10Run(at+side*3,way,31)<31||
                    Move10Run(at+side,way,31)<31||Move10Run(at-side,way,31)<31)continue;
                if(data.spans.At(at)==null&&!town.InBuilding(at))return true;
            }
            at=default;
            return false;
        }

        IEnumerator MoveGifs212(){
            Time.captureFramerate=60;
            // Photo mode pauses the motor. The lens target excludes screen UI on its own.
            cleanFrame=showStats=onFootView=false;
            if(!coop16On){
                trafficNone=crash8NoParked=true;
                Valley.TrafficCap=0;
                ResetTraffic();SolidClear();
            }
            folkCheck=anchorClock=1e9f;folkTarget=0;
            using(var take=new Gif235Take(this,100)){
                Vector2 at=default,way=default,side=default;
                bool readyToFilm=false;
                if(!Valley.Headless&&!coop16On){
                    ChooseTraveler(0);
                    foreach(int row in new[]{11,3,8,1}){
                        var front=fronts[row];
                        yield return Move10Visit(front.lane);
                        ResetTraffic();FolkClear();
                        if(!Gif212Street(front,out at,out way,out side))continue;
                        Debug.Log($"AMHERST gif212 {front.street} start={at} direction={way}");
                        readyToFilm=true;
                        break;
                    }
                }
                if(!readyToFilm&&!Valley.Headless&&!coop16On){
                    yield return Move10Visit(move10Areas[0]);
                    readyToFilm=Move277Lane(move10Areas[0],36,out at,out way);
                    side=new Vector2(-way.y,way.x);
                }
                if(!readyToFilm||traveler!=0||traveler==Danny14){
                    foreach(string scene in Gif212Scenes)Move10Line(false,$"gif212 {scene} frames=0 needs offline graphics, default traveler and clear downtown lane");
                    yield break;
                }
                yield return take.Prepare();
                foreach(string scene in Gif212Scenes){
                    var result=new Gif212Result();
                    yield return Gif212Take(scene,at,way,side,false,take,result);
                    if(scene=="sprint"||scene=="turn")yield return Gif212Take(scene,at,way,side,true,take,result);
                    Move10Line(result.failure==null,$"gif212 {scene} frames={result.rear} side={result.side} {result.failure}");
                }
            }
        }

        sealed class Gif212Result {
            internal int rear,side;
            internal string failure;
        }

        Folk Gif212Adult(Vector2 at,Vector2 way,out int slot){
            for(slot=0;slot<12;slot++){
                var f=FolkMake(slot,at,Heading(-way));
                if((f.wear&Child22)==0&&Move277Near(f)&&f.act==Doing.None){
                    // An unpaired pedestrian leaves immediately without a waiting visit.
                    f.state=FolkState.Standing;f.visit71=-1;f.want=f.heading;
                    f.think=f.clock=8;f.pace=0;f.vel=default;
                    return f;
                }
                FolkRemove(slot);
            }
            return null;
        }

        // Frame the visible skeleton. The capsule can be a meter below the vault pose.
        void Gif212Frame(Vector2 way,Vector2 side,bool profile,bool bump,bool vault){
            var rig=activePerson;
            var bounds=new Bounds(rig.pelvis.position,Vector3.zero);
            bounds.Encapsulate(rig.head.position+Vector3.up*.18f);
            bounds.Encapsulate(rig.left.ankle.position-Vector3.up*.11f);
            bounds.Encapsulate(rig.right.ankle.position-Vector3.up*.11f);
            bounds.Encapsulate(rig.left.wrist.position);
            bounds.Encapsulate(rig.right.wrist.position);
            var focus=bounds.center;
            var across=Hit132World(side);
            var back=profile||vault||bump?across:-walker.forward;
            if(bump)back=(across-Hit132World(way)*.34f).normalized;
            float radius=Mathf.Max(1.49f*PlayerSize,bounds.extents.magnitude+.34f);
            float distance=radius/Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad);
            var eye=focus+back*distance+Vector3.up*(vault?.78f:bump?.56f:.26f);
            var chest=Vector3.Lerp(rig.pelvis.position,rig.head.position,.5f);
            for(int i=0;i<6&&!ClearTalk32(chest,eye);i++){
                float angle=(i%2==0?1:-1)*(18+19*(i/2));
                eye=focus+Quaternion.AngleAxis(angle,Vector3.up)*back*distance+Vector3.up*.89f;
            }
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        }

        bool Gif212Inside(Vector3 point){
            var p=lens.WorldToViewportPoint(point);
            return p.z>lens.nearClipPlane&&p.x>0&&p.x<1&&p.y>0&&p.y<1;
        }

        bool Gif212Hidden(){
            var eye=lens.transform.position;
            var chest=Vector3.Lerp(activePerson.pelvis.position,activePerson.head.position,.5f);
            return !ClearTalk32(chest,eye);
        }

        IEnumerator Gif212Take(string scene,Vector2 at,Vector2 way,Vector2 side,bool profile,Gif235Take take,Gif212Result result){
            bool sprint=scene=="sprint",turn=scene=="turn",stop=scene=="stop",bump=scene=="bump",vault=scene=="vault";
            string name=profile?scene+"-side":scene;
            string path=Path.Combine(TestFolder,"gif212",name);
            Directory.CreateDirectory(path);
            FolkClear();ReleaseCamera();Move10Put(at,Heading(way));folk9Traveler=-1;
            int slot=-1;
            Folk adult=null;
            GameObject wall=null;
            try{
                if(bump){
                    adult=Gif212Adult(at+way*2.68f+side*.16f,way,out slot);
                    if(adult==null){result.failure="adult unavailable";yield break;}
                }
                if(vault){
                    m10Block=Move277Box(at+way*4.75f,way,.09f,.88f);
                    m10HasBlock=true;wall=Move10ShowWall();
                }
                yield return Move10Frames(25);
                int lead=turn||stop?216:0,length=sprint?300:turn?240:180;
                int impacts=Move277Catches,vaults=m10Vaults,resets=m10Resets,hidden=0,count=0;
                bool reversed=false,full=false,reacted=false,recovered=false,caught=false,cleared=false,walked=false,jogged=false;
                var end=new WaitForEndOfFrame();
                var reverse=Move10Turn(way,Mathf.PI);
                for(int n=-lead-12;n<length;n++){
                    bool going=n>=-lead&&(!sprint||n>=24)&&(!stop||n<54)&&(!bump||!caught);
                    m10InDir=!going?default:turn&&n>=54?reverse:way;
                    m10InJog=going&&(bump||sprint&&n>=67&&n<107);
                    m10InRun=going&&!bump&&(!sprint||n>=107);
                    if(profile)heading=Heading(-side);
                    else if(turn)heading=bodyAngle;
                    Gif212Frame(way,side,profile,bump,vault);
                    yield return end;
                    if(n>=0){
                        if(sprint&&n<67)walked|=m10Vel.magnitude>M10WalkSpeed-.2f;
                        if(sprint&&n<107)jogged|=m10Vel.magnitude>M10JogSpeed-.5f;
                        if(n<54||sprint)full|=m10Vel.magnitude>=M10SprintSpeed-.12f;
                        if(turn&&n>=54&&n<=90&&!move277Turning&&Vector2.Dot(Direction(bodyAngle),reverse)>.98f)
                            reversed=true;
                        caught|=Move277Catches>impacts;
                        if(bump){
                            reacted|=adult.hit132!=null;
                            recovered|=move277Recoil>0;
                        }
                        if(vault&&m10State==M10.Vault)cleared=true;
                        if(!walker.gameObject.activeInHierarchy||!activePerson.body.gameObject.activeInHierarchy||
                            !Gif212Inside(activePerson.head.position+Vector3.up*.13f)||!Gif212Inside(activePerson.pelvis.position)||
                            !Gif212Inside(activePerson.left.ankle.position)||!Gif212Inside(activePerson.right.ankle.position))
                            result.failure??=$"{name} cropped at {n}";
                        hidden=Gif212Hidden()?hidden+1:0;
                        if(hidden>3)result.failure??=$"{name} obscured at {n}";
                        if(take.CaptureBlack(count))result.failure??=$"{name} black at {n}";
                        if(n%3==2)count++;
                    }
                    yield return null;
                }
                bool action=sprint?walked&&jogged&&full:turn?full&&reversed&&Vector2.Dot(m10Vel,reverse)>M10JogSpeed:
                    stop?full&&m10Vel.magnitude<.05f:bump?caught&&reacted&&recovered&&adult.alive&&adult.rag==null:
                    cleared&&m10Vaults==vaults+1&&m10State==M10.Ground&&Vector2.Dot(player-m10Block.c,way)>0;
                if(bump&&!action)result.failure??=$"bump caught={caught} reacted={reacted} recoil={recovered} alive={adult.alive} down={adult.rag!=null}";
                if(!action||resets!=m10Resets||traveler!=0)result.failure??=$"{name} action incomplete";
                m10InDir=default;m10InRun=m10InJog=false;
                yield return take.Save(path,count);
                if(profile)result.side=count;else result.rear=count;
            }finally{
                m10InDir=default;m10InRun=m10InJog=m10HasBlock=false;
                if(wall)Destroy(wall);
                if(adult!=null&&adult.alive)FolkRemove(slot);
            }
        }
    }
}
#endif
