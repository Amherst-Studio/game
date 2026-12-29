#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// -amherstTest lake -lake27Probe: the road north to the lake, the boat, one lap, out onto the dock and into the water.
// "-lake27Short" leaves out the drive. Pictures go to AMHERST_SHOTS_DIR, else to the test folder.
namespace Amherst
{
    sealed class Lake27ProbeHost:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(!Valley.Has("-lake27Probe"))return;
            var host=new GameObject("Lake27Probe");
            DontDestroyOnLoad(host);host.AddComponent<Lake27ProbeHost>();
        }
        void Update(){
            var game=Homecoming.Game;
            if(!game||!game.TriumphReady||Valley.Frame<60)return;
            enabled=false;
            game.StartCoroutine(game.Lake27Probe());
        }
    }

    public sealed partial class Homecoming
    {
        // One lap in open water, 25 m and more from every shore, dock and boat.
        static readonly Vector2[] lake27Lap={new(7300,-12105),new(7235,-12165),new(7194,-12283),new(7151,-12400),new(7109,-12517),new(7022,-12594),new(6900,-12588),
            new(6779,-12556),new(6683,-12487),new(6665,-12372),new(6762,-12293),new(6858,-12215),new(6955,-12136),new(7073,-12095),new(7190,-12068),new(7300,-12095)};
        int lake27Fails;
        string lake27Folder;
        void Lake27Line(bool pass,string what,FormattableString numbers=null){
            if(!pass)lake27Fails++;
            Debug.Log((pass?"PROBE PASS lake27 ":"PROBE FAIL lake27 ")+what+" "+(numbers==null?"":FormattableString.Invariant(numbers)));
        }
        static IEnumerator Lake27Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Lake27Press(Key key){castTaps.Add(key);yield return null;castTaps.Clear();yield return null;}
        IEnumerator Lake27Shot(string name){
            if(Application.isBatchMode)yield break;
            yield return new WaitForEndOfFrame();
            var frame=CaptureView();
            try{File.WriteAllBytes(Path.Combine(lake27Folder,"lake27-"+name+".png"),frame.EncodeToPNG());}
            finally{Destroy(frame);}
        }
        // A picture from a place on the map, so many metres over the ground or the water there.
        IEnumerator Lake27Look(string name,Vector2 from,float up,Vector2 at,float high){
            Place(from,Heading(at-from));walking=true;parked=from+new Vector2(3,3);
            yield return Settle(40);
            float Floor(Vector2 p)=>Mathf.Max(data.Height(p)+town.WalkLift(p),data.lake27.Water(p,out float level)?level:float.NegativeInfinity);
            var eye=new Vector3(from.x,Floor(from)+up,-from.y);
            HoldCamera(eye,new Vector3(at.x,Floor(at)+high,-at.y),60);
            yield return Lake27Frames(30);
            yield return Lake27Shot(name);
            ReleaseCamera();
        }
        // What the picture's tiles hold must be there: a cell of the lake with ground, and where the record has them trees and houses.
        IEnumerator Lake27Cells(Vector2 at,string where){
            Place(at,0);yield return Settle(40);
            int found=0,want=0;
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                var cell=Cell(at)+new Vector2Int(x,y);
                if(!data.lake27.Strip(cell))continue;
                want++;if(town.Tile(Origin(cell)+Vector2.one*72)!=null)found++;
            }
            Lake27Line(want>0&&found==want,"tiles "+where,$"{found} of {want}");
        }

        internal IEnumerator Lake27Probe(){
            Application.quitting+=castHeld.Clear;
            yield return ShotGuard(Lake27Run());
            castHeld.Clear();castTaps.Clear();lake27Scripted=false;Time.captureDeltaTime=0;ReleaseCamera();
            Debug.Log($"AMHERST lake27 probe done: {lake27Fails} failed");
            Application.Quit(lake27Fails==0?0:3);
        }
        IEnumerator Lake27Run(){
            mute=true;page=0;
            lake27Folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR")??TestFolder;Directory.CreateDirectory(lake27Folder);
            var lake=data.lake27;
            Lake27Line(lake!=null,"data");
            if(lake==null)yield break;
            Lake27Line(lake.docks.Count==102&&lake.boats.Count==38&&lake.sheets.Count==9,"counts",$"docks {lake.docks.Count}, boats {lake.boats.Count}, waters {lake.sheets.Count}");
            Lake27Line(MathF.Abs(data.Height(new Vector2(8481,-8400.2f))-data.Height(new Vector2(8481,-8399.8f)))<.1f,"no step at the seam");
            clearDay=true;weather=0;rain=0;LightingPreset();Valley.RequestHour(14,true);

            // ---- the road from the old edge of the map, driven by the game's own guided ride
            var start=new Vector2(8481.9f,-8290);
            if(!Valley.Has("-lake27Short"))yield return Lake27Drive(start);
            yield return Lake27Cells(new Vector2(8300,-9400),"on the way");
            yield return Lake27Cells(lake.Berth.at,"at the berth");

            // ---- pictures of the place
            yield return Lake27Look("seam",new Vector2(8481,-8330),2.4f,new Vector2(8478,-8480),1);
            yield return Lake27Look("road",new Vector2(8278,-9560),1.7f,new Vector2(8250,-9660),1);
            yield return Lake27Look("shore",new Vector2(7400,-12062),6,new Vector2(7100,-12200),0);
            yield return Lake27Look("dam",new Vector2(6470,-12430),5,new Vector2(6640,-12420),0);
            yield return Lake27Look("air",new Vector2(7420,-11900),60,new Vector2(6900,-12400),0);

            // ---- the boat
            Time.captureDeltaTime=1f/60;
            var berth=lake.Berth.at;var bow=Direction(lake.Berth.heading);var side=new Vector2(-bow.y,bow.x);
            var onDock=lake.DockAt(berth,3)?.Nearest(berth)??berth+side*1.6f;
            Place(onDock,lake.Berth.heading);walking=true;parked=new Vector2(7433,-12059);
            yield return Settle(60);
            for(int i=0;i<1200&&!(town.Lake27Ready&&Lake27Boat.Live!=null&&Lake27Boat.Live.body);i++)yield return null;
            var boat=Lake27Boat.Live;
            Lake27Line(town.Lake27Ready,"docks and moored boats stand");
            if(boat==null||!boat.body){Lake27Line(false,"boat at the berth");yield break;}
            Move10Put(onDock,lake.Berth.heading);
            yield return Lake27Frames(60);
            float feet=m10Y,deck=lake.DockAt(onDock,.5f)?.top??float.NaN;
            Lake27Line(MathF.Abs(feet-deck)<.12f,"stands on the dock",$"feet {feet:F2}, deck {deck:F2}");
            yield return Lake27Frames(600);
            var up=boat.body.rotation*Vector3.up;float drift=Vector2.Distance(TriumphMap(boat.body.position),berth);
            Lake27Line(boat.Afloat&&up.y>.98f&&drift<1.2f&&boat.body.linearVelocity.magnitude<.4f,"lies still at its ropes",
                $"drift {drift:F2} m, draws {lake.Level-boat.body.position.y:F3} m, lean {Mathf.Acos(Mathf.Clamp01(up.y))*Mathf.Rad2Deg:F1} deg, bumps {boat.Bumps}");
            yield return Lake27Shot("moored");
            yield return Lake27Press(Key.F);yield return Lake27Frames(5);
            Lake27Line(lake27Riding,"gets in",$"from {Vector2.Distance(onDock,TriumphMap(boat.body.position)):F1} m");
            if(!lake27Riding)yield break;
            yield return Lake27Frames(60);yield return Lake27Shot("seated");

            // through the keys: ahead, and the tiller to the right
            castHeld.Add(Key.W);yield return Lake27Frames(240);
            float went=boat.hull.Speed,was=heading;
            castHeld.Add(Key.D);yield return Lake27Frames(90);castHeld.Clear();
            Lake27Line(went>1,"runs ahead on W",$"{went:F1} m/s");
            Lake27Line(Mathf.DeltaAngle(was*Mathf.Rad2Deg,heading*Mathf.Rad2Deg)>4,"D turns right",$"{Mathf.DeltaAngle(was*Mathf.Rad2Deg,heading*Mathf.Rad2Deg):F0} deg");

            // one lap
            lake27Scripted=true;
            float top=0,lean=0,seconds=0,slowest=0;int bumps=boat.Bumps,reached=0;
            foreach(var mark in lake27Lap){
                float leg=0;
                while(Vector2.Distance(player,mark)>14&&leg<90&&lake27Riding){
                    float off=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,Heading(mark-player)*Mathf.Rad2Deg);
                    lake27Way=Mathf.Clamp(off/25,-1,1);lake27Gas=Mathf.Abs(off)>50?.45f:1;
                    yield return null;
                    leg+=Time.deltaTime;seconds+=Time.deltaTime;
                    top=Mathf.Max(top,boat.hull.Speed);lean=Mathf.Max(lean,Vector3.Angle(boat.body.rotation*Vector3.up,Vector3.up));
                    slowest=Mathf.Max(slowest,Time.unscaledDeltaTime);
                }
                if(!lake27Riding||leg>=90)break;
                if(++reached==4||reached==9)yield return Lake27Shot("lap"+reached);
            }
            Lake27Line(reached==lake27Lap.Length,"one lap",$"{reached} of {lake27Lap.Length} marks in {seconds:F0} s");
            Lake27Line(top>5.5f&&top<9,"top speed 12 to 20 mph",$"{top*2.23694f:F1} mph, most lean {lean:F0} deg, touched {boat.Bumps-bumps} times");
            Lake27Line(lean<35,"keeps upright");
            if(!lake27Riding)yield break;

            // over the side, a swim, and back in
            lake27Gas=0;lake27Way=0;
            for(int i=0;i<1800&&Mathf.Abs(boat.hull.Speed)>.8f;i++)yield return null;
            lake27Scripted=false;
            // Coasting past the last mark can put the boat over a shoal.
            float need=Mathf.Max(Swim21Float,Swim21Body);
            if(Lake27Depth66(Lake27SwimExit61(boat))<need){
                for(int i=lake27Lap.Length-1;i>=0;i--){
                    var p=lake27Lap[i];
                    bool deep=Lake27Depth66(p)>=need;
                    for(int k=0;k<8;k++)
                        if(Lake27Depth66(p+Direction(k*Mathf.PI/4)*2)<need){deep=false;break;}
                    if(!deep)continue;
                    Debug.Log($"PROBE NOTE lake27 shallow finish at {player}, testing swim exit at {p}");
                    boat.Set(p,heading);yield return Lake27Frames(30);break;
                }
            }
            yield return Lake27Press(Key.F);yield return Lake27Frames(90);
            float targetY=Mathf.Max(Move10Base(player),swim21Surf-Swim21Body);
            Lake27Line(!lake27Riding&&walking&&Swim21Swimming&&Mathf.Approximately(m10Y,targetY),
                "out into the water, swimming",$"depth {Swim21Depth(player):F2} m, immersed {Swim21Immersion():F2} of {swim21Surf-targetY:F2} m at {player}");
            yield return Lake27Shot("swimming");
            player=lastPose=TriumphMap(boat.body.position)+Direction(heading+Mathf.PI/2)*1.3f;yield return Lake27Frames(4);
            yield return Lake27Press(Key.F);yield return Lake27Frames(5);
            Lake27Line(lake27Riding,"back in from the water");

            // home to the dock, set down beside it, and out onto it
            if(!lake27Riding)boat.Board();
            boat.Set(berth,lake.Berth.heading);yield return Lake27Frames(30);
            yield return Lake27Press(Key.F);yield return Lake27Frames(60);
            var landed=lake.DockAt(player,.1f);
            Lake27Line(!lake27Riding&&walking&&landed!=null&&!Swim21Swimming,"out onto the dock",$"{Vector2.Distance(player,TriumphMap(boat.body.position)):F1} m from the boat");
            yield return Lake27Frames(300);
            Lake27Line(Vector2.Distance(TriumphMap(boat.body.position),berth)<2,"tied up again",$"{Vector2.Distance(TriumphMap(boat.body.position),berth):F1} m off");
            yield return Lake27Shot("home");
        }
        IEnumerator Lake27Drive(Vector2 start){
            Time.captureDeltaTime=1f/30;
            Place(start,0);yield return Settle(60);
            pin=data.Pin(data.lake27.Berth.at,"Lake");Navigate(PinId);GuidedRide();
            Lake27Line(cruise&&route.Count>0,"the guide knows the way",$"{remaining:F0} m");
            if(!cruise)yield break;
            float length=remaining,clock=0,still=0,step=0;var last=player;float ground=data.Height(player);
            float front=tires[0].transform.localPosition.z,rear=tires[2].transform.localPosition.z;
            float peak=0,span=0,rise=0;
            var peakAt=player;var stepAt=player;
            string peakRoad="",stepRoad="";
            var shots=new List<(float left,string name)>{(length-150,"drive-seam"),(length-1400,"drive-wood"),(length-3600,"drive-downhill"),(900,"drive-cottages")};
            while(cruise&&clock<1500&&still<25){
                yield return null;
                clock+=Time.deltaTime;
                float moved=Vector2.Distance(player,last),h=data.Height(player);
                if(moved>.05f){
                    float change=Mathf.Abs(h-ground);
                    if(change/moved>peak){
                        peak=change/moved;span=moved;rise=change;peakAt=(player+last)*.5f;
                        peakRoad=RoadNear(peakAt,out var road)?road.name:"off road";
                    }
                    // A frame can span inches. Measure the pitch between the axles.
                    var ahead=Direction(heading);
                    float grade=Mathf.Abs(data.Height(player+ahead*front)-data.Height(player+ahead*rear))/(front-rear);
                    if(grade>step){
                        step=grade;stepAt=player;
                        stepRoad=RoadNear(player,out var road)?road.name:"off road";
                    }
                    last=player;ground=h;
                }
                still=Mathf.Abs(speed)<.3f?still+Time.deltaTime:0;
                if(shots.Count>0&&remaining<shots[0].left){yield return Lake27Shot(shots[0].name);shots.RemoveAt(0);}
            }
            float left=Vector2.Distance(player,pin.position);
            Lake27Line(left<30,"drove to the lake",$"{length-remaining:F0} of {length:F0} m in {clock:F0} s, {left:F0} m from the end, at {player.x:F0},{player.y:F0}");
            Debug.Log($"PROBE NOTE lake27 short sample {peak*100:F1} % at {peakAt} on {peakRoad}, rise {rise:F3} m over {span:F3} m");
            Lake27Line(front>rear&&step<.35f,"no jump in the road",$"steepest {step*100:F1} % over {front-rear:F2} m at {stepAt} on {stepRoad}");
            Time.captureDeltaTime=0;
        }
    }
}
#endif
