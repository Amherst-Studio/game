using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The opening: the film (Intro30.cs), then the school bus. It plays once for every saved game. A new game goes on at the
    // school, a saved one returns to its place. The pause menu can play it again (Opening.cs).
    // Test builds: -amherstTest -shotTour -afterSchool, with -schoolCheck, -schoolFilm or -schoolSkip.
    public sealed partial class Homecoming
    {
        // East drop-off curb from scripts/high-drive.mjs. Bay between paint 20067 and 20068.
        static readonly Vector2 SchoolStop=new Vector2(275.98f,1099.2f);
        static readonly Vector2 SchoolBay=new Vector2(255.785f,1152.11f);
        const float SchoolBearing=Mathf.PI+.09967f,SchoolLength=17.5f;
        static readonly Vector2 SchoolForward=Direction(SchoolBearing),SchoolRight=Direction(SchoolBearing+Mathf.PI/2);
        static Vector2 SchoolMap(float right,float forward)=>SchoolStop+SchoolRight*right+SchoolForward*forward;
        static float SchoolEase(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        // Down the real two treads, out onto the pavement, then turn down the walk.
        // Right and forward are measured from the bus, not from the moving lens.
        static Vector2 SchoolPath(float t){
            float outwards=.25f+.79f*SchoolEase(6.75f,8.11f,t)+1.85f*SchoolEase(7.95f,10.45f,t);
            float along=2.01f+1.43f*SchoolEase(9.09f,11.15f,t)+1.74f*SchoolEase(10.48f,12.68f,t);
            return SchoolMap(outwards,along);
        }

        float schoolTime;
        void SchoolTitles(){
            var panel=Hud.Layer("loading");
            float t=schoolTime,w=Hud.W,h=Hud.H;
            float bar=Mathf.Max(0,(h-w/2.22f)*.5f)*(1-SchoolEase(14,17.2f,t));
            panel.Block(0,0,w,bar,0,Color.black);
            panel.Block(0,h-bar,w,bar,0,Color.black);
            float dark=Mathf.Max(openingDark,1-SchoolEase(.28f,1.55f,t));
            if(dark>0)panel.Block(0,0,w,h,0,new Color(0,0,0,dark));
            float a=SchoolEase(1.26f,1.97f,t)*(1-SchoolEase(4.35f,4.95f,t));
            if(a>0){
                float x=w*.068f,y=h-bar-105;
                panel.Block(x,y,43,3,0,new Color(1,.69f,.18f,a));
                panel.Word("Amherst Regional High School",x+1,y+11,616,41,31,new Color(0,0,0,.72f*a),"heavy");
                panel.Word("Amherst Regional High School",x,y+10,616,41,31,new Color(1,.98f,.9f,a),"heavy");
                panel.Word("AMHERST, MA     /     4:18 PM",x+1,y+55,520,19,13,new Color(1,.99f,.94f,a),"heavy");
            }
        }

        // Keep the wheel contact patches on the road, including the gentle approach grade.
        Vector3 SchoolRoad(float z){
            var pt=SchoolMap(0,z);
            return data.World(pt,.012f);
        }
        Quaternion SchoolSlope(float z)=>Quaternion.LookRotation(SchoolRoad(z+3.4f)-SchoolRoad(z-3.4f),Vector3.up);

        // Plant the stance foot while the other passes the lip. The regular walk takes
        // over beyond the curb. Solve on the existing bind lengths and retain ankle roll.
        void SchoolFoot(BodySide leg,float t,float a,float b,Vector2 from,Vector2 to,Vector3 door,Quaternion basis,float weight){
            float u=SchoolEase(a,b,t);
            Vector2 q=Vector2.Lerp(from,to,u);
            var sole=door+basis*new Vector3(q.x,q.y+.115f*Mathf.Sin(Mathf.PI*u),leg.sign*-.105f);
            var angle=leg.ankle.rotation;
            var target=sole+Vector3.up*leg.heelHeight;
            Reach(leg.thigh,leg.knee,leg.ankle,Vector3.Lerp(leg.ankle.position,target,weight),walker.forward);
            leg.ankle.rotation=Quaternion.Slerp(angle,walker.rotation*leg.restFoot,weight);
        }
        void SchoolActor(float t,float dt){
            var at=SchoolPath(t);
            var delta=at-player;
            var facing=SchoolPath(t+.06f)-SchoolPath(t-.06f);
            float angle=SchoolBearing+Mathf.PI*.5f;
            if(facing.sqrMagnitude>.000001f)angle=Heading(facing);
            if(t>11.9f)angle+=Angle(angle,Heading(SchoolBay-at))*SchoolEase(11.9f,12.65f,t);
            bodyAngle=heading=yaw=angle;
            player=at;
            lastPose=player;
            float metres=delta.magnitude;
            pace=Mathf.Clamp01(metres/Mathf.Max(.001f,dt*1.55f));
            if(metres>0)AdvanceStride(metres,false);
            Pose(dt);
            if(t<6.58f){walker.gameObject.SetActive(false);return;}
            if(t<9.8f){
                var basis=SchoolSlope(0);
                var door=SchoolRoad(0)+basis*new Vector3(0,0,2.01f);
                float floorY=door.y+.98f-.21f*SchoolEase(6.91f,7.48f,t)-.21f*SchoolEase(7.48f,8.1f,t);
                float landing=SchoolEase(8.08f,8.78f,t);
                var p=walker.position;
                p.y=Mathf.Lerp(floorY,p.y,landing)-.067f*Mathf.Sin(Mathf.PI*landing);
                walker.position=p;
                var top=new Vector2(.23f,.98f);var mid=new Vector2(.625f,.77f);
                var edge=new Vector2(.99f,.56f);var road=new Vector2(1.64f,.02f);
                float k=1-SchoolEase(8.79f,9.18f,t);
                if(t<7.78f)SchoolFoot(activePerson.left,t,6.78f,7.36f,top,mid,door,basis,k);
                else SchoolFoot(activePerson.left,t,7.96f,8.68f,mid,road,door,basis,k);
                if(t<8.45f)SchoolFoot(activePerson.right,t,7.34f,8.03f,top,edge,door,basis,k);
                else SchoolFoot(activePerson.right,t,8.45f,9.11f,edge,new Vector2(2.17f,.14f),door,basis,k);
            }
            // Glance back at the closing door before looking across the lot.
            float look=SchoolEase(10.35f,11.16f,t)*(1-SchoolEase(11.7f,12.6f,t));
            var rig=activePerson;
            rig.spine.rotation=Quaternion.AngleAxis(-14*look,Vector3.up)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-39*look,Vector3.up)*rig.head.rotation;
        }

        // Focal lengths are vertical fields of view. Each cut resets the temporal
        // history. The last framing blends into the live collision-adjusted follow pose.
        void SchoolCamera(float t,float z,int shot){
            var anchor=SchoolRoad(0);
            var basis=SchoolSlope(0);
            Vector3 Local(float x,float y,float along)=>anchor+basis*new Vector3(x,y,along);
            Vector3 eye,aim;
            float fov;
            if(shot==0){
                float k=SchoolEase(0,5.4f,t);
                eye=Local(-13.4f+3.6f*k,5.1f-2.7f*k,12.8f+1.9f*k);
                aim=Local(2.8f,1.36f,z+1.25f);
                fov=31;
            }else if(shot==1){
                eye=Local(4.6f-.42f*SchoolEase(5,7.1f,t),.39f,5.35f);
                aim=Local(1.08f,.78f+.31f*SchoolEase(5.62f,7.3f,t),z+2.97f);
                fov=33;
            }else if(shot==2){
                float k=SchoolEase(7,10.44f,t);
                eye=Local(5.46f+k*.73f,1.25f+.29f*k,3.75f-.76f*k);
                aim=Vector3.Lerp(Local(.98f,1.45f,2.04f),walker.position+Vector3.up*.99f,SchoolEase(7,8.85f,t));
                fov=43+7*k;
            }else{
                float k=SchoolEase(10.28f,16.65f,t);
                eye=walker.position+basis*new Vector3(1.04f*(1-k),1.42f+.55f*k,-3.42f);
                aim=walker.position+Vector3.up*1.1f+basis*new Vector3(-.56f*(1-k),0,.72f);
                fov=39+9*k;
            }
            float blend=SchoolEase(13,SchoolLength-.12f,t);
            var cam=lens.transform;
            var rotation=Quaternion.Slerp(Quaternion.LookRotation(aim-eye),cam.rotation,blend);
            cam.SetPositionAndRotation(Vector3.Lerp(eye,cam.position,blend),rotation);
            lens.fieldOfView=Mathf.Lerp(fov,lens.fieldOfView,blend);
        }

        // Ease to a halt, wait until the player has cleared the door, follow the
        // school loop west. Distance and wheel angle come from the same curve.
        static float SchoolTravel(float t){
            float approach=Mathf.Min(0,t-6.12f);
            float pull=Mathf.Clamp(t-10.97f,0,4);
            return -.59f*approach*approach+.83f*pull*pull+6.64f*Mathf.Max(0,t-14.97f);
        }
        Vector3 SchoolLane(float metres){
            const float radius=11.4f,turn=14;
            if(metres<turn)return SchoolRoad(metres);
            float angle=Mathf.Min((metres-turn)/radius,Mathf.PI*.5f);
            return data.World(SchoolMap(radius*(1-Mathf.Cos(angle))+Mathf.Max(0,metres-turn-radius*Mathf.PI*.5f),
                turn+radius*Mathf.Sin(angle)),.012f);
        }
        void SchoolBusAt(OpeningBus bus,float t){
            float z=SchoolTravel(t);
            float speed=(SchoolTravel(t+.01f)-SchoolTravel(t-.01f))*50;
            float doors=SchoolEase(6.37f,7.15f,t)*(1-SchoolEase(9.83f,10.64f,t));
            var rear=SchoolLane(z-3.4f);var fore=SchoolLane(z+3.4f);
            bus.Place((rear+fore)*.5f,Quaternion.LookRotation(fore-rear),z,speed,doors,
                SchoolEase(0,1,t)*(1-SchoolEase(18,22,t)));
        }

        // The postcard trip is a separate activity. Keep its dashboard off the
        // screen until the first walk is over, then hand it back without advancing it.
        void SchoolGuidance(){
            if(!walking||Vector2.Distance(parked,SchoolBay)>5||Missions13OnJob){
                Hud.Paint-=SchoolGuidance;
                Hud.Paint+=I4Paint;
                I4Paint();
                return;
            }
            if(page!=0||cleanFrame||inspecting||rooms19Room!=null||up14||!SchoolTask46){
                I4Paint();
                return;
            }
            I4On("town");
            float distance=Vector2.Distance(player,parked);
            var marker=lens.WorldToViewportPoint(car.position+Vector3.up*4.6f);
            if(marker.z>0&&marker.x>.04f&&marker.x<.96f&&marker.y>.08f&&marker.y<.91f&&distance>5){
                var point=new Vector2(marker.x*W,(1-marker.y)*H);
                Circle(point,10,Ink,dot);
                Circle(point,6,Gold,dot);
                Fill(point.x-32,point.y-39,64,24,Ink);
                Center(Mathf.RoundToInt(distance)+" m",point.x-32,point.y-39,64,24,14,Milk,bold);
            }
            Fill(40,40,284,73,Ink);
            Fill(40,40,4,73,Gold);
            Text("01    /    THE USUAL",61,48,248,24,14,Gold,bold);
            Task46();
            Text(distance>5?"Walk to your car":Pad16.Text(Pad16Hints.Either("{EnterExit}   Get in your car","{Board}   Get in your car")),61,70,248,32,21,Milk,bold);
        }

        // back: the saved game that the player returns to, or null for a new game.
        IEnumerator SchoolOpening(Progress back=null){
            bool film=false,check=false,fast=false;
#if AMHERST_TESTS
            film=Valley.Has("-schoolFilm");check=Valley.Has("-schoolCheck")||film;
            fast=Valley.Has("-schoolSkip")||Valley.Has("-first31Probe");
            if(openingProbe)fast=false;
            else if(testing){
            Directory.CreateDirectory(TestFolder);
            // Start() has already restored the actual profile and its navigation.
            // Decide before any staging, including changing the time or placing the car.
            if(U4Save.Get(SaveKey)!=null){
                Debug.Log($"AMHERST school resume {player} goal={target} visited={visited}");
                ride18Off=driveOff=true;
                testing=false;
                if(check){
                    yield return new WaitForEndOfFrame();
                    SchoolFrame(9100);
                    yield break;
                }
                while(true)yield return null;
            }
            }
#endif
            float hourBefore=Valley.Hour;int weatherBefore=weather;
            nextSave=float.PositiveInfinity;
            Navigate(-1);
            page=0;inspecting=cockpit=false;
            Valley.RequestHour(16.3f,true);Valley.RequestWeather(0,true);
            schoolTime=0;
            cleanFrame=true;
            ParkPhysics();
            yield return PreparePlace31(SchoolBay,"school");
            Place(SchoolBay,SchoolBearing+.08f);
            parked=SchoolBay;
            walking=true;player=SchoolPath(0);floor=null;
            heading=yaw=bodyAngle=SchoolBearing+Mathf.PI*.5f;
            lastPose=player;
            Pose(1);
            Hud.Paint+=SchoolTitles;
            OpeningBus bus=null;
            var end=new WaitForEndOfFrame();
            try{
                // Keep loading, rig creation and the first material upload under black.
                var file=Path.Combine(Application.streamingAssetsPath,"Amherst","schoolbus.bin");
                var model=System.Threading.Tasks.Task.Run(()=>OpeningBus.Read(file));
                yield return OpeningSettle();
                double wait31=Time.realtimeSinceStartupAsDouble;
                while(!model.IsCompleted)yield return null;
                double build31=Time.realtimeSinceStartupAsDouble;
                bus=new OpeningBus(town.SchoolBusWindows,townAudio,model.GetAwaiter().GetResult());
                if(testing)Debug.Log($"AMHERST bus31 afterSettle={(build31-wait31)*1000:F1}ms publish={(Time.realtimeSinceStartupAsDouble-build31)*1000:F2}ms");
                SchoolBusAt(bus,0);
                for(int i=0;i<8;i++){
                    SchoolActor(0,1f/30);SchoolCamera(0,SchoolTravel(0),0);
                    yield return null;
                }
                Debug.Log($"AMHERST school opening ready. Bay {parked}, curb {SchoolPath(SchoolLength)}, hour {Valley.Hour:F2}");
                intro30Under=true;                  // the bus stands: the film or logo may go
                while(Intro30Covers)yield return null;
                int frame=0,oldShot=-1;
                float last=-1;
                Vector3 door=SchoolRoad(0)+SchoolSlope(0)*new Vector3(1.2f,1,2.01f);
                while(schoolTime<SchoolLength){
                    float t=schoolTime;
                    if(fast||(!check&&Intro30Skipped))break;
                    int shot=t<5.04f?0:t<7.22f?1:t<10.36f?2:3;
                    if(shot!=oldShot){CutCamera();oldShot=shot;}
                    SchoolBusAt(bus,t);
                    SchoolActor(t,last<0?1f/30:Mathf.Max(.001f,t-last));
                    SchoolCamera(t,SchoolTravel(t),shot);
                    if(last<6.12f&&t>=6.12f)BusStop(door,true);
                    if(last<9.83f&&t>=9.83f)BusStop(door,false);
                    void Step(float at,int side){
                        if(last<at&&t>=at)townAudio?.Landing23(walker.position,false,false,side);
                    }
                    Step(7.36f,0);Step(8.03f,1);Step(8.68f,0);Step(9.11f,1);
                    Step(9.62f,0);Step(10.12f,1);Step(10.68f,0);Step(11.23f,1);Step(11.81f,0);
#if AMHERST_TESTS
                    if(film||check&&frame%12==0){
                        yield return end;
                        SchoolFrame(frame);
                    }
#endif
                    if(back!=null)openingDark=SchoolEase(SchoolLength-1.1f,SchoolLength-.15f,t);
                    last=t;frame++;
                    yield return null;
                    schoolTime=check?frame/24f:t+Mathf.Min(.08f,Time.unscaledDeltaTime);
                }
                bool skipped=schoolTime<SchoolLength;
                if(back!=null){
                    // A saved game goes on exactly where it was.
                    openingDark=1;
                    bus.Dispose();bus=null;
                    // Stream the walker's cell on return. The car stays in the life record.
                    var life=back.lives!=null&&traveler<back.lives.Length?back.lives[traveler]:null;
                    bool foot=Switch30Valid(life)&&life.onFoot;
                    if(foot){back.x=life.map.x;back.z=life.map.y;back.heading=life.yaw;back.layer=life.layer;}
                    Valley.RequestHour(hourBefore,true);Valley.RequestWeather(weatherBefore,true);
                    yield return PreparePlace31(new Vector2(back.x,back.z),"return");
                    Place(new Vector2(back.x,back.z),back.heading,back.layer);
                    if(foot)Switch30RestoreFoot(life);
                    if(back.goal==PinId)RestorePin31(back);
                    else if(back.goal>=0&&back.goal<data.stops.Length)Navigate(back.goal);
                    CutCamera();
                    yield return OpeningSettle();
                    OpeningDone();
                    yield break;
                }
                player=lastPose=SchoolPath(SchoolLength);
                heading=bodyAngle=yaw=Heading(parked-player);pace=runWeight=0;
                walking=true;
                if(skipped){CutCamera();bus.Dispose();bus=null;}
                if(Move10On)Move10Begin();
                Pose(skipped?1:1f/60);
                cleanFrame=false;
                Hud.Paint-=SchoolTitles;
                P1Resume();
                Hud.Paint-=I4Paint;
                Hud.Paint+=SchoolGuidance;
                OpeningDone();
                Debug.Log($"AMHERST school handoff skipped={skipped} player={player} car={parked} walking={walking} blocked={town.Blocked(player,.24f)}");
#if AMHERST_TESTS
                if(check){
                    Require(walking&&walker.gameObject.activeSelf&&!cleanFrame&&!town.Blocked(player,.24f),"school handoff obstructed");
                    var start=player;
                    castHeld.Add(Actions.Legacy(Cmd.Forward));
                    try{
                        for(int i=0;i<36;i++){
                            yield return null;
                            if(bus!=null)SchoolBusAt(bus,SchoolLength+(i+1)/24f);
                            yield return end;
                            SchoolFrame(frame+i);
                        }
                    }finally{castHeld.Remove(Actions.Legacy(Cmd.Forward));}
                    Require(Vector2.Distance(start,player)>.15f,"walking did not resume");
                    Debug.Log($"AMHERST school walk passed {Vector2.Distance(start,player):F2}m after {frame} film frames");
                }else
#endif
                {
#if AMHERST_TESTS
                    // Input now comes from the player. Valley.Testing and U4Save retain
                    // the isolated rehearsal profile selected before scene startup.
                    // Leave the live ride log and its retention policy alone.
                    if(testing&&!openingProbe&&!Valley.Has("-first31Probe")){ride18Off=driveOff=true;testing=false;}
#endif
                    for(float t=SchoolLength;bus!=null&&t<22;t+=Time.deltaTime){
                        SchoolBusAt(bus,t);
                        yield return null;
                    }
                }
            }finally{
                OpeningEnd();
                bus?.Dispose();
            }
#if AMHERST_TESTS
            // The normal shot runner quits after the final picture. Leave live play running.
            if(Valley.Has("-afterSchool"))
            try{
                if(!check)while(true)yield return null;
            }finally{
                Hud.Paint-=SchoolGuidance;
            }
#endif
        }

#if AMHERST_TESTS
        void SchoolFrame(int frame){
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try{File.WriteAllBytes(Path.Combine(TestFolder,"school-"+frame.ToString("D4")+(Intro30Covers&&intro30Studio==null?"-film":"")+".jpg"),image.EncodeToJPG(94));}
            finally{Destroy(image);}
        }
#endif
    }
}
