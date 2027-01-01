#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Dictionary<string,int> voices278;
        int talkFailures278;

        void Check278(bool ok,string what){
            if(!ok)talkFailures278++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} talk278 {what}");
        }

        float Ground278(Vector3 eye){
            if(rooms19Room!=null)return rooms19Room.floorY;
            return Move10Base(Move10Map(eye),eye.y);
        }

        bool Wall278(Vector3 eye,out Solid8Source source,out Vector2 center){
            source=Solid8Source.Building;
            center=default;
            var at=Move10Map(eye);
            town.NearObstacles(at,Outlook,slideWalls,slidePosts);
            var host=Rooms19Host.Live;
            if(rooms19Room!=null){
                var live=rooms19Room;
                var local=live.room.Local(at);
                float height=eye.y-live.floorY;
                return !live.room.Airy(local.x,local.y,height)&&
                    !(height<live.room.doorHeight-.1f&&host!=null&&host.OpenSight(player,at));
            }
            bool opening=host!=null&&(OnThreshold||Rooms19Apron(player))&&
                (host.Apron(at)||host.OpenSight(player,at));
            if(!opening&&!BoltwoodBelow){
                foreach(var h in slideWalls)if(!h.low&&h.Contains(at,.1f,true)){center=h.center;return true;}
            }
            foreach(var post in slidePosts){
                float radius=post.z+.13f;
                if((at-new Vector2(post.x,post.y)).sqrMagnitude<radius*radius){
                    source=Solid8Source.Post;center=new Vector2(post.x,post.y);return true;
                }
            }
            if(Move10Active)for(int i=0;i<m10Count;i++){
                var shape=m10Near[i];
                if(shape.dead||eye.y<shape.y0-.08f||eye.y>shape.y1+.08f||!Move10Near56(shape,at,.1f))continue;
                if(opening&&shape.source==Solid8Source.Building)continue;
                if(shape.Distance(at,out _)<.09f&&eye.y<Move10Height(shape,at)+.08f){
                    source=shape.source;center=shape.c;return true;
                }
            }
            return false;
        }

        IEnumerator CameraCases278(){
            move10Known=move10On=true;
            onFootView=false;
            Navigate(-1);
            ChooseTraveler(0);
            var end=new WaitForEndOfFrame();
            void Stand(Vector2 at,Vector2 forward){
                ResetSlide();
                Move10Put(at,WorldData.Heading(forward));
                pitch=gaze=0;
                Pose(1);
            }
            IEnumerator Measure(string name,int frames){
                var last=lens.transform.position;
                float high=0,low=float.PositiveInfinity;
                int walls=0,worst=0;
                for(int n=0;n<frames;n++){
                    street13Health=Street13MaxHealth;
                    yield return null;
                    yield return end;
                    var eye=lens.transform.position;
                    float step=Vector3.Distance(eye,last);
                    if(step>high){high=step;worst=n;}
                    low=Mathf.Min(low,eye.y-Ground278(eye));
                    if(Wall278(eye,out var source,out var center)&&walls++==0)
                        Debug.Log($"PROBE talk278 {name} blocked frame={n} solid={source} center={center:F3} eye={eye:F3} player={player:F3}");
                    last=eye;
                }
                Check278(high<=.501f&&walls==0&&low>=.499f,
                    $"{name} largest lens step={high:F4} m frame={worst} wall frames={walls} min height={low:F3} m");
            }

            try{
                bool lane=false;
                foreach(var area in move10Areas){
                    yield return Move10Visit(area);
                    if(!Move277Lane(area,28,out var start,out var way))continue;
                    lane=true;
                    Stand(start+way*4,way);
                    yield return Settle(18);
                    var from=player;
                    m10InDir=way;
                    yield return Measure("walk",75);
                    Check278(Vector2.Distance(from,player)>.6f,"walk traveled");
                    m10InRun=true;
                    yield return Measure("sprint",110);
                    Check278(m10Speed>M10JogSpeed,"sprint reached speed");
                    m10InRun=false;m10InDir=default;
                    float before=yaw;
                    heading+=Mathf.PI;
                    yield return Measure("turn 180",65);
                    Check278(Mathf.Abs(Angle(before,yaw))>3,"camera turned 180");
                    Stand(start+way*4,way);
                    onFootView=true;
                    m10InRun=true;m10InDir=way;
                    yield return Measure("first person sprint",105);
                    m10InRun=false;m10InDir=default;
                    yield return Settle(40);
                    float standing=lens.transform.position.y;
                    Move277Crouched=true;
                    yield return Measure("first person crouch",50);
                    Check278(standing-lens.transform.position.y>.25f,"crouch lowered the eye");
                    onFootView=false;
                    // Use the animation probe's climb fixture and the actual jump planner.
                    var foot=start+way*6;
                    m10Block=Move277Box(foot+way*1.55f,way,1,1.44f);
                    m10HasBlock=true;
                    Stand(foot,way);
                    yield return Settle(22);
                    int climbs=m10Mantles;
                    m10InJump=true;
                    yield return Measure("climb",145);
                    Check278(m10Mantles>climbs&&m10State==M10.Ground,"completed mantle");
                    m10HasBlock=false;
                    break;
                }
                Check278(lane,"walk and climb lane");

                yield return Move10Visit(new Vector2(733,-1130));
                bool stairs=town.Move277Flight(out var bottom,out var up,out _);
                Check278(stairs,"stair flight");
                if(stairs){
                    Stand(bottom+up*5,-up);
                    yield return Settle(22);
                    var from=player;
                    int recovered=m10Recovered;
                    bool fell=Move10Knock(new Vector3(-up.x*4,0,up.y*4),default,default,"stairs");
                    yield return Measure("fall down stairs",420);
                    Check278(fell&&Vector2.Dot(from-player,up)>1&&m10Recovered>recovered,"fell down steps and got up");
                }
                var host=Rooms19Host.Live;
                int diner=-1;
                if(host!=null)for(int i=0;i<host.Count;i++)if(host.Room(i).name=="diner"){diner=i;break;}
                Check278(diner>=0,"doorway available");
                if(diner>=0){
                    var door=host.Doors(diner)[0];
                    var inside=WorldData.Direction(host.DoorHeading(diner,0)*Mathf.Deg2Rad);
                    var side=new Vector2(-inside.y,inside.x);
                    yield return Move10Visit(door-inside*3);
                    bool wall=WallSpot536(door,inside,out var wallAt);
                    if(wall)Stand(wallAt,-inside);
                    Check278(wall,"back to wall placement");
                    if(wall){
                        yield return Measure("back to wall",80);
                        var spot511=player;
                        foreach(float sign in new[]{-1f,1f}){
                            Stand(spot511,side*sign);
                            heading=WorldData.Heading(-inside);
                            yield return Settle(100);
                            var chest=lens.WorldToViewportPoint(walker.position+Vector3.up*(1.15f*PlayerSize));
                            Check278(chest.z>0&&chest.x>0&&chest.x<1,"wall slide keeps traveler in frame "+sign);
                            heading=WorldData.Heading(inside);
                            yield return Settle(120);
                            Check278(Mathf.Abs(Mathf.DeltaAngle(lens.transform.eulerAngles.y,yaw*Mathf.Rad2Deg))<1,
                                "open camera returns to input yaw "+sign);
                        }
                    }
                    Stand(door-inside*.38f,-inside);
                    yield return Measure("doorway",90);
                    Check278((player-door).sqrMagnitude<1,"stood in doorway");
                }
            }finally{
                m10HasBlock=move10Scripted=m10InRun=m10InJump=false;
                m10InDir=default;
            }
        }

        // Names the condition that turned a standing place down.
        void TalkWhy278(int k,CastRig rig,Vector3 here){
            var face=EyesTalk32(rig);
            var toward=walker.position-here;toward.y=0;
            float span=toward.magnitude;toward/=Mathf.Max(.01f,span);
            var hero=activePerson?.head!=null?activePerson.head.position+Vector3.up*.075f:walker.position+Vector3.up*(1.62f*PlayerSize);
            string say="";
            for(int i=-1;i<=1;i+=2){
                var side=Vector3.Cross(Vector3.up,toward)*i;
                var wide=ShoulderView36(face,hero,side);
                var close=here+toward*Mathf.Min(span*.65f,1.35f)+side*.82f+Vector3.up*1.54f;
                var portrait=new ViewTalk32(close,Quaternion.LookRotation(face-close)*Quaternion.Euler(5,0,0),32);
                say+=$" [wide heads={Heads160Clear(wide,face)} face={ClearTalk32(face,wide.eye)} hero={ClearTalk32(hero,wide.eye)} lens={ClearTalk32(lens.transform.position,wide.eye)}"+
                    $" close heads={Heads160Clear(portrait,face)} face={ClearTalk32(face,close)} lens={ClearTalk32(lens.transform.position,close)}]";
            }
            Debug.Log($"PROBE talk278 spot {k} span={span:F2} player={player:F1} lens={lens.transform.position:F1} heads={Heads160Clear(new ViewTalk32(lens),face)}{say}");
        }

        IEnumerator Talk278Probe(){
            talkFailures278=1; // A stopped coroutine must fail the run.
            Require(missions13!=null,"talk278 needs the mission book");
            var prior=Time.captureDeltaTime;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var end=new WaitForEndOfFrame();
            try{
                Time.captureFramerate=60;
                page=0;missions13.Still(3600);
                System.Array.Fill(missions13.Offered,true);
                yield return Settle(15);
                voices278=new Dictionary<string,int>();
                heard278=null;
                int job=missions13Book.Find("slice");
                for(int i=0;i<missions13Book.Activities.Length;i++){
                    var a=missions13Book.Activities[i];
                    string line=a.Texts[a.Message];
                    voices278.Clear();
                    Missions13Ask(i,true);
                    Silence278();
                    missions13Offer=-1;
                    Missions13Ask(i,true);
                    Check278(voices278.TryGetValue(line,out int count)&&count==1&&missions13SaidLeft<=0,
                        $"{a.Id} {missions13OfferWho} voice calls={count}");
                    missions13Offer=-1;
                }
                var store=new Valley.Store();
                Cine132Store(store,true);Cine132Store(store,false);
                Check278(Heard278(job),"offer survives save and load");
                missions13Day++;
                Check278(!Heard278(job),"new day allows a greeting");
                Missions13Unlock(job);
                missions13.Times[job]=0;
                missions13Tracked=job;
                var site=missions13Starts[job];
                Place(site,0);
                yield return Settle(40);
                var giver=missions13Givers[job];
                Require(giver?.body?.rig!=null,"talk278 missing giver");
                bool placed=false;
                for(int k=0;k<12&&!placed;k++){
                    var ahead=WorldData.Direction(k*Mathf.PI/6);
                    var stand=giver.at-ahead*2.35f;
                    if(!Missions13Free(stand)){Debug.Log($"PROBE talk278 spot {k} not free");continue;}
                    Place(stand,WorldData.Heading(ahead));
                    ParkAside(stand-ahead*14,ahead);
                    walking=true;SetView33(0);Pose(1);
                    introShotVisited=true;introShotSite=site;
                    yield return Settle(20);
                    // The walking camera stands behind the player and may see only a neck. The scene has its own view.
                    placed=IntroShotPlace(giver.body.rig,giver.body.root.transform.position);
                    if(!placed)TalkWhy278(k,giver.body.rig,giver.body.root.transform.position);
                }
                Require(placed,"talk278 could not find an open shoulder");
                var center=player;
                float height=0,turn=0;
                for(int view=0;view<2;view++){
                    onFootView=view!=0;Pose(1);
                    var before=new ViewTalk32(lens);
                    for(int n=0;n<90;n++){
                        float sign=(n&1)==0?1:-1;
                        player=center+new Vector2(.015f,.02f)*sign;
                        bodyAngle+=.15f;
                        m10ViewY+=.18f*sign;
                        Pose(1f/60);
                        height=Mathf.Max(height,Mathf.Abs(lens.transform.position.y-before.eye.y));
                        turn=Mathf.Max(turn,Quaternion.Angle(before.turn,lens.transform.rotation));
                        before=new ViewTalk32(lens);
                    }
                }
                Check278(height<=.015f&&turn<=.1f,$"jolts step={height:F4} m rotation={turn:F3} degrees");
                onFootView=false;player=center;bodyAngle=heading;Pose(1);
                yield return Settle(15);
                voices278.Clear();
                var def=missions13Book.Activities[job];
                string words=def.Texts[def.Message];
                var names=new[]{"mouse","number","controller","mouse break","stick break"};
                for(int pass=0;pass<names.Length;pass++){
                    if(pass>3){
                        heading=yaw=bodyAngle=WorldData.Heading(giver.at-player);pitch=gaze=0;
                        Pose(1);yield return Settle(12);
                    }
                    missions13Declined.Remove(job);
                    var last=new ViewTalk32(lens);
                    Missions13Ask(job);
                    Check278(Intro278&&shotCamera&&Count278==2,names[pass]+" in scene");
                    float enter=0,exit=0,inTurn=0,outTurn=0;
                    bool clear=true,answered=false;int settled277=0;
                    int blocked=0;
                    for(int frame=0;frame<220;frame++){
                        if(frame==50)InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(135,0)});
                        if(frame==54)InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(6,1)});
                        if(frame==60){
                            Check278(Intro278,"small motion stays in scene");
                            if(pass==0){
                                var point=new Vector2(Screen.width*.5f,Screen.height-(Top278(2)+60)*Hud.Scale);
                                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
                            }
                            if(pass==1)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Answer2)));
                            if(pass==2)InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.DpadDown));
                        }
                        if(frame==61){
                            InputSystem.QueueStateEvent(mouse,new MouseState());
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                            InputSystem.QueueStateEvent(pad,new GamepadState());
                        }
                        if(pass==2&&frame==63)InputSystem.QueueStateEvent(pad,new GamepadState(GamepadButton.South));
                        if(pass==2&&frame==64)InputSystem.QueueStateEvent(pad,new GamepadState());
                        if(pass==3&&frame>=61&&frame<68&&Intro278)
                            InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(20,0)});
                        if(pass==4&&frame>=61&&frame<99)
                            InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Intro278?Vector2.right:default});
                        yield return null;
                        yield return end;
                        var now=new ViewTalk32(lens);
                        float distance=Vector3.Distance(last.eye,now.eye),degrees=Quaternion.Angle(last.turn,now.turn);
                        if(Intro278){
                            enter=Mathf.Max(enter,distance);inTurn=Mathf.Max(inTurn,degrees);
                            var face=EyesTalk32(giver.body.rig);
                            bool sight=ClearTalk32(face,now.eye),heads=Heads160Clear(now,face);
                            bool wall=LensInWall(),passer=Passing278(now.eye,face,0);
                            int flags=(sight?0:1)|(heads?0:2)|(wall?4:0)|(passer?8:0);
                            if(flags!=blocked)
                                Debug.Log($"PROBE talk278 {names[pass]} frame={frame} game={Time.frameCount} ClearTalk32={sight} Heads160Clear={heads} LensInWall={wall} passer={passer} eye={now.eye} face={face}");
                            blocked=flags;
                            if(blendTime278>=easeTalk32){settled277++;clear&=flags==0;}
                        }else{
                            exit=Mathf.Max(exit,distance);outTurn=Mathf.Max(outTurn,degrees);
                            if(frame>=60&&!returningTalk32){answered=true;break;}
                        }
                        last=now;
                    }
                    if(blocked!=0)Debug.Log($"PROBE talk278 {names[pass]} obstruction through last scene frame {Time.frameCount-1}");
                    Check278(settled277>0&&clear&&answered&&enter<=.12f&&exit<=.12f&&inTurn<=3&&outTurn<=3,
                        $"{names[pass]} clear={clear} settled={settled277} entry={enter:F4} m/{inTurn:F3} deg return={exit:F4} m/{outTurn:F3} deg");
                    Check278(pass>=3?missions13Offer==job&&!Intro278:missions13Offer<0&&Missions13Turned(job),names[pass]+" decision");
                    missions13Offer=-1;StopTalk32();
                }
                Check278(voices278.TryGetValue(words,out int calls)&&calls==1,$"scene and revisits voice calls={calls}");
                heading=yaw=bodyAngle=WorldData.Heading(giver.at-player);pitch=gaze=0;
                Pose(1);yield return Settle(12);

                // Take the long approach too, then keep the scene through the first goal.
                // End the film's audio before starting another day and resetting the counter.
                Silence278();
                voices278.Clear();missions13Day++;missions13Declined.Remove(job);
                cine132Seen=null;
                Missions13Ask(job);
                yield return Settle(150);
                Check278(voices278.TryGetValue(words,out int beforeSkip)&&beforeSkip==1,$"offer before opening calls={beforeSkip}");
                Check278(Intro278&&shotCamera,"portrait holds for a decision");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Answer1)));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return end;
                Check278(missions13.State==Activities.State.Running&&Cine132Active&&shotCamera&&!returningTalk32,
                    "accept directly into opening");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Actions.Legacy(Cmd.Phone)));
                yield return Move10Frames(54);
                Debug.Log($"PROBE talk278 skip held={cine132Held:F3} active={Cine132Active} returning={returningTalk32} shot={shotCamera} offer={missions13Offer}");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Move10Frames(90);
                voices278.TryGetValue(words,out int afterSkip);
                Check278(!Cine132Active,$"skip frame=144 Cine132Active={Cine132Active}");
                Check278(!returningTalk32,$"skip frame=144 returningTalk32={returningTalk32} exit={exitTalk32:F3}");
                Check278(!shotCamera,$"skip frame=144 shotCamera={shotCamera}");
                Check278(missions13Offer<0,$"skip frame=144 missions13Offer={missions13Offer}");
                Check278(afterSkip==1,$"skip frame=144 offer calls={afterSkip} before={beforeSkip}");
                Check278(!Cine132Active&&!returningTalk32&&!shotCamera&&missions13Offer<0&&
                    afterSkip==1,"skip without offer replay");
                foreach(var pair in voices278)Check278(pair.Value==1,$"opening voice calls={pair.Value} {pair.Key}");
                Cine132Stop();StopTalk32();
                missions13.Quit();Missions13Drain();Missions13ClearCard();
                yield return CameraCases278();
            }finally{
                voices278=null;Time.captureDeltaTime=prior;
                InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(pad);
                StopTalk32();
            }
            talkFailures278--;
            Debug.Log($"PROBE talk278 done failures={talkFailures278}");
        }
    }
}
#endif
