#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Gif212Width=960,Gif212Height=540;
        static readonly string[] Gif212Scenes={"sprint","turn","stop","bump","vault"};

        // Start at the sidewalk and leave room for the camera on the street side.
        bool Gif212Street(Front front,out Vector2 at,out Vector2 way,out Vector2 side){
            way=front.direction.normalized;
            side=new Vector2(-way.y,way.x);
            if(Vector2.Dot(side,front.door-front.lane)>0)side=-side;
            for(int i=0;i<=20;i++){
                at=front.lane-way*12-side*(10-i*.5f);
                if(Move10Run(at-way*3,way,34)<34||Move10Run(at+side*3,way,31)<31)continue;
                if(data.spans.At(at)==null&&!town.InBuilding(at))return true;
            }
            at=default;
            return false;
        }

        IEnumerator MoveGifs212(){
            Time.captureFramerate=60;
            // Photo mode pauses the motor. The lens target excludes screen UI on its own.
            cleanFrame=showStats=onFootView=false;
            trafficNone=crash8NoParked=true;
            folkCheck=anchorClock=1e9f;folkTarget=0;
            var prior=auditTarget;
            var target=TestPicture(Gif212Width,Gif212Height);
            var frames=new Texture2D[100];
            auditTarget=lens.targetTexture=target;
            try{
                Vector2 at=default,way=default,side=default;
                bool readyToFilm=false;
                if(!Valley.Headless&&!coop16On){
                    ChooseTraveler(0);
                    foreach(int row in new[]{11,3,8,1}){
                        var front=fronts[row];
                        yield return Move10Visit(front.lane);
                        FolkClear();
                        if(!Gif212Street(front,out at,out way,out side))continue;
                        Debug.Log($"AMHERST gif212 {front.street} start={at} direction={way}");
                        readyToFilm=true;
                        break;
                    }
                }
                if(!readyToFilm||traveler!=0||traveler==Danny14){
                    foreach(string scene in Gif212Scenes)Move10Line(false,$"gif212 {scene} frames=0 needs offline graphics, default traveler and clear downtown lane");
                    yield break;
                }
                // Hold one take so compression and file I/O never interrupt the motion.
                for(int i=0;i<frames.Length;i++){
                    frames[i]=new Texture2D(Gif212Width,Gif212Height,TextureFormat.RGB24,false);
                    if(i%5==4)yield return null;
                }
                foreach(string scene in Gif212Scenes){
                    var result=new Gif212Result();
                    yield return Gif212Take(scene,at,way,side,false,frames,result);
                    if(scene=="sprint"||scene=="turn")yield return Gif212Take(scene,at,way,side,true,frames,result);
                    Move10Line(result.failure==null,$"gif212 {scene} frames={result.rear} side={result.side} {result.failure}");
                }
            }finally{
                auditTarget=lens.targetTexture=prior;
                target.Release();Destroy(target);
                foreach(var frame in frames)if(frame)Destroy(frame);
            }
        }

        sealed class Gif212Result {
            internal int rear,side;
            internal string failure;
        }

        Folk Gif212Adult(Vector2 at,Vector2 way,out int slot){
            for(slot=0;slot<12;slot++){
                var f=FolkMake(slot,at,Heading(-way));
                if((f.wear&Child22)==0&&Weight134Near(f)&&f.act==Doing.None){
                    f.state=FolkState.Standing;
                    f.think=f.clock=8;f.pace=0;f.vel=default;
                    return f;
                }
                FolkRemove(slot);
            }
            return null;
        }

        // Keep the play lens and its motion history. Frame the pivot even as the runner reverses.
        void Gif212Frame(Vector2 side,bool profile,bool bump){
            var focus=walker.position+Vector3.up*(.91f*PlayerSize);
            var eye=lens.transform.position;
            var back=Vector3.ProjectOnPlane(eye-focus,Vector3.up).normalized;
            if(profile)back=Hit132World(side);
            else if(bump)back=(back+Hit132World(side)*.65f).normalized;
            float distance=1.49f*PlayerSize/Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad);
            eye=focus+back*distance+Vector3.up*(bump?.55f:.26f);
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

        static bool Gif212Black(Texture2D frame){
            var pixels=frame.GetRawTextureData<byte>();
            for(int i=0;i<pixels.Length;i+=127)if(pixels[i]>8)return false;
            return true;
        }

        IEnumerator Gif212Take(string scene,Vector2 at,Vector2 way,Vector2 side,bool profile,Texture2D[] frames,Gif212Result result){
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
                    m10Block=Weight134Box(at+way*4.75f,way,.09f,.88f);
                    m10HasBlock=true;wall=Move10ShowWall();
                }
                yield return Move10Frames(25);
                int lead=turn||stop?216:0,length=sprint?300:turn?240:180;
                int impacts=Weight134Catches,vaults=m10Vaults,resets=m10Resets,hidden=0,count=0;
                bool full=false,reacted=false,recovered=false,caught=false,cleared=false,walked=false,jogged=false;
                var end=new WaitForEndOfFrame();
                var reverse=Move10Turn(way,Mathf.PI);
                for(int n=-lead-12;n<length;n++){
                    bool going=n>=-lead&&(!sprint||n>=24)&&(!stop||n<54)&&(!bump||!caught);
                    m10InDir=!going?default:turn&&n>=54?reverse:way;
                    m10InJog=going&&(bump||sprint&&n>=67&&n<107);
                    m10InRun=going&&!bump&&(!sprint||n>=107);
                    if(profile)heading=Heading(-side);
                    else if(turn)heading=bodyAngle;
                    Gif212Frame(side,profile,bump);
                    yield return end;
                    if(n>=0){
                        if(sprint&&n<67)walked|=m10Vel.magnitude>M10WalkSpeed-.2f;
                        if(sprint&&n<107)jogged|=m10Vel.magnitude>M10JogSpeed-.5f;
                        if(n<54||sprint)full|=m10Vel.magnitude>=M10SprintSpeed-.12f;
                        caught|=Weight134Catches>impacts;
                        if(bump){
                            reacted|=adult.Weight134Walk.body.Recoveries>0;
                            recovered|=Weight134Motion.Recoveries>0;
                        }
                        if(vault&&m10State==M10.Vault)cleared=true;
                        if(!walker.gameObject.activeInHierarchy||!activePerson.body.gameObject.activeInHierarchy||
                            !Gif212Inside(activePerson.head.position+Vector3.up*.13f)||!Gif212Inside(activePerson.pelvis.position)||
                            !Gif212Inside(activePerson.left.ankle.position)||!Gif212Inside(activePerson.right.ankle.position))
                            result.failure??=$"{name} cropped at {n}";
                        hidden=Gif212Hidden()?hidden+1:0;
                        if(hidden>3)result.failure??=$"{name} obscured at {n}";
                        var frame=frames[count];
                        ReadPicture(auditTarget,frame);
                        if(Gif212Black(frame))result.failure??=$"{name} black at {n}";
                        if(n%3==2)count++;
                    }
                    yield return null;
                }
                bool action=sprint?walked&&jogged&&full:turn?full&&Vector2.Dot(m10Vel,reverse)>M10JogSpeed:
                    stop?full&&m10Vel.magnitude<.05f:bump?caught&&reacted&&recovered&&adult.alive&&adult.rag==null:
                    cleared&&m10Vaults==vaults+1&&m10State==M10.Ground&&Vector2.Dot(player-m10Block.c,way)>0;
                if(!action||resets!=m10Resets||traveler!=0)result.failure??=$"{name} action incomplete";
                m10InDir=default;m10InRun=m10InJog=false;
                for(int i=0;i<count;i++){
                    File.WriteAllBytes(Path.Combine(path,$"{i+1:0000}.jpg"),frames[i].EncodeToJPG(92));
                    if(i%5==4)yield return null;
                }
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
