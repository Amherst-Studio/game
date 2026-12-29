#if AMHERST_TESTS
using System.Collections;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The drawn crowns can be taller and wider than their trunk colliders.
        internal bool CrownContact73(Vector3 center){
            var at=new Vector2(center.x,-center.z);
            var lo=Cell(at-Vector2.one*19);
            var hi=Cell(at+Vector2.one*19);
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block))continue;
                foreach(var tree in block.grove){
                    if(tree.brushRange>0||(uint)tree.species>=18)continue;
                    var m=tree.pose;
                    if(m.m13+Canopy.Heights[tree.species]*m.m11<center.y-4)continue;
                    if((at-new Vector2(m.m03,-m.m23)).sqrMagnitude<144)return true;
                }
            }
            return false;
        }
    }

    sealed partial class Rooms19Host
    {
        // Enter without teleporting, which would reset the chase.
        internal IEnumerator Diner73()=>StepIn(Index("diner"),0);
        internal void Door73()=>game.Rooms19AtDoor(DinerDoor,doorHeadings[Index("diner")][0]);
    }

    public sealed partial class Homecoming
    {
        int heliFails73;
        float deadline73;

        void CheckAir73(bool ok,string name,string numbers){
            if(!ok)heliFails73++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} heli73 {name} {numbers}");
        }

        IEnumerator Picture73(string name,Vector3 offset,float fov,bool night=false){
            var h=heli73;
            shotCamera=true;shotFov=fov;
            for(int frame=0;frame<6;frame++){
                var target=night?Vector3.Lerp(h.pos73,h.beam73,.43f):h.pos73;
                shotEye=target+(night?offset:h.rot73*offset);
                shotRotation=Quaternion.LookRotation(target-shotEye);
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            var root=GameObject.Find("Air patrol 73");
            var center=lens.WorldToViewportPoint(root?root.transform.position:h.pos73);
            bool visible=false;
            if(root)foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
                if(r.enabled&&r.isVisible&&r.bounds.size.sqrMagnitude>1){visible=true;break;}
            var image=CaptureView();
            float lo=1,hi=0;
            if(image){
                int x=Mathf.RoundToInt(center.x*image.width),y=Mathf.RoundToInt(center.y*image.height);
                int radius=Mathf.Max(5,image.height/(night?35:10));
                for(int i=-radius;i<=radius;i+=2)for(int j=-radius;j<=radius;j+=2){
                    float value=image.GetPixel(Mathf.Clamp(x+i,0,image.width-1),Mathf.Clamp(y+j,0,image.height-1)).grayscale;
                    lo=Mathf.Min(lo,value);hi=Mathf.Max(hi,value);
                }
                File.WriteAllBytes(Path.Combine(TestFolder,(name.StartsWith("drive83-")?name:"heli73-"+name)+".png"),image.EncodeToPNG());
                Destroy(image);
            }
            CheckAir73(visible&&center.z>0&&Mathf.Abs(center.x-.5f)<.4f&&Mathf.Abs(center.y-.5f)<.4f&&hi-lo>.035f,
                name,$"viewport={center:F3} contrast={hi-lo:F3}");
            if(night){
                var lamp=root?root.transform.Find("Searchlight"):null;
                var light=lamp?lamp.GetComponent<Light>():null;
                var haze=lamp?lamp.Find("Haze"):null;
                var feet=data.World(player,1);
                var spot=lens.WorldToViewportPoint(feet);
                float error=lamp?Vector3.Angle(lamp.forward,feet-lamp.position):180;
                CheckAir73(light&&light.isActiveAndEnabled&&light.type==LightType.Spot&&haze&&haze.gameObject.activeInHierarchy&&
                    error<light.spotAngle*.5f&&spot.z>0&&spot.y>0&&spot.y<center.y&&spot.x>0&&spot.x<1,
                    "beam below nose",$"angle={error:F1} feet={spot:F3}");
            }
            shotCamera=false;
        }

        bool Round73(int row,Vector3 local){
            var h=heli73;
            Vector3 dir=h.rot73*Vector3.up,from=h.pos73+h.rot73*local-dir*18;
            var hit=Guns27Trace(from,dir,0,Arms29.Rows[row].range);
            if(hit.kind!=6)return false;
            return Hit73(hit,row);
        }

        IEnumerator DamageProbe73(){
            var h=heli73;
            bool lamp=Round73(7,new Vector3(0,-.85f,1.65f))&&h.broken73;
            bool tail=Round73(7,new Vector3(0,.4f,-5))&&Mathf.Abs(h.spin73)>0;
            CheckAir73(lamp&&tail,"components",$"broken={lamp} spin={h.spin73:F1}");
            int[] expected={16,10,32,6,24};
            foreach(int row in new[]{7,8,9,11,10}){
                ResetDamage73();
                StreetSetStars(3);street13Spawn=999;
                int hits=0,smoke=0;
                while(!h.falling73&&hits<40&&Round73(row,Vector3.zero)){
                    hits++;
                    if(smoke==0&&h.damage73>=.25f)smoke=hits;
                }
                CheckAir73(h.falling73&&hits==expected[row-7]&&smoke==Mathf.CeilToInt(hits*.25f),
                    Arms29.Rows[row].hud,$"pellets={hits} rounds={hits/(float)Arms29.Rows[row].pellets:F1} smoke={smoke}");
            }
            float start=h.pos73.y;
            for(float end=police30Clock+6;h.pos73.y>=start&&police30Clock<end;)yield return Police30Frame();
            yield return Police30Wait(.85f);
            CheckAir73(h.falling73&&h.pos73.y<start,"fall",$"drop={start-h.pos73.y:F2}");
            yield return Picture73("falling",new Vector3(12,4,9),50);
            for(float end=police30Clock+16;!h.wreck73&&police30Clock<end;)yield return Police30Frame();
            CheckAir73(h.wreck73&&street13Stars==4,"wreck",$"drop={start-h.pos73.y:F1} stars={street13Stars}");
            yield return Police30Wait(.6f);
            yield return Picture73("wreck",Quaternion.Inverse(h.rot73)*new Vector3(9,5,8),52);
        }

        // Advance dispatch without spending a rendered frame per step.
        float ProbeDispatch73(){
            StreetSetStars(0);ResetHeli73();StreetSetStars(3);
            float elapsed=0;
            while(!heli73.active73&&elapsed<21){TickHeli73(.05f);elapsed+=.05f;}
            return elapsed;
        }

        IEnumerator Escape73(int route){
            int wins=0;
            var rooms=Rooms19Host.Live;
            for(int run=0;run<6&&Time.realtimeSinceStartup<deadline73;run++){
                StreetSetStars(0);ResetHeli73();
                var at=route==0?rooms.DinerDoor:police30Starts[route][run];
                Teleport(at,0);
                yield return Police30Wait(.65f);
                if(route==0)rooms.Door73();
                else if(RoadNear(at,out var road))Teleport(data.LanePoint(road.id,road.point,Direction(road.heading)),road.heading);
                if(route==2){
                    ParkPhysics();parkedHeading=heading;parked=player+Direction(heading-Mathf.PI/2)*3;
                    walking=true;lastPose=player;speed=0;
                }
                yield return Police30Wait(.5f);
                ProbeDispatch73();
                bool arrived=heli73.active73;
                // Start from a confirmed sighting so the dispatch wait cannot mask lost sight.
                yield return Police30Post(player-Direction(heading)*20,Direction(heading),1);
                street13Spawn=0;
                float began=police30Clock,broken=-1;
                int arrests=street13Arrests;
                bool tracked=heli73.seeing73,covered=false,confirmed=street13Seen;
                // The officer needs a moment to be sure. Only then does the clock mean anything.
                for(float end=police30Clock+4;!confirmed&&police30Clock<end;){yield return Police30Frame();confirmed|=street13Seen;}
                if(route==0)yield return rooms.Diner73();
                IEnumerator robot=route==1?Police30Drive(3,1,run):Police30Hike();
                while(street13Stars!=0&&street13Outcome==0&&police30Clock-began<105&&Time.realtimeSinceStartup<deadline73){
                    if(route==0){
                        // Inside the diner the player waits. Run the same police tick between frames.
                        for(int i=0;i<20&&street13Stars>0&&rooms19Room!=null;i++){
                            Street13PoliceTick(.05f);
                            police30Clock+=.05f;
                        }
                        yield return Police30Frame();
                    }
                    else if(robot.MoveNext())yield return robot.Current;
                    else break;
                    tracked|=heli73.seeing73;
                    confirmed|=street13Seen;
                    covered|=route==0?rooms19Room!=null:route==2?Police30Wood(player):Mathf.Abs(speed)>10;
                    if(broken<0&&street13Searching)broken=police30Clock-police30Unseen;
                    if(broken>=0&&police30Clock-broken>=45)break;
                }
                castHeld.Clear();
                float took=broken<0?-1:police30Clock-broken;
                bool free=confirmed&&arrived&&covered&&broken>=0&&took<45&&street13Stars==0&&street13Outcome==0&&street13Arrests==arrests;
                if(free)wins++;
                Debug.Log($"PROBE NOTE heli73 route={route} run={run} saw={tracked} confirmed={confirmed} cover={covered} seconds={took:F2} free={free}");
                if(rooms19Room!=null)yield return rooms.CoopLeave();
                for(float end=police30Clock+8;street13Outcome!=0&&police30Clock<end;)yield return Police30Frame();
            }
            CheckAir73(wins>=5,route==0?"diner":route==1?"car":"woods",$"under45={wins}/6");
        }

        IEnumerator RunAir73(){
            var probe=ShotGuard(HeliProbe73());
            float limit=Time.realtimeSinceStartup+425;
            while(probe.MoveNext()){
                if(Time.realtimeSinceStartup>=limit){
                    CheckAir73(false,"timeout","seconds=425");
                    break;
                }
                yield return probe.Current;
            }
        }

        void WireProbe73(){
            var buffer=new Net16Writer(Net16Session.MaxDatagram);
            var reader=new Net16Reader();
            var packet=new Coop29Police{
                heat=new Coop29Heat{status=16},stamp=1234,stars=3,
                air73=new AirWire73[Net16Session.MaxPeers]
            };
            bool good=true;
            int size=0;
            for(int mask=0;mask<1<<Net16Session.MaxPeers;mask++){
                packet.mask73=mask;
                for(int i=0;i<packet.air73.Length;i++)
                    packet.air73[i]=new AirWire73{x73=100+i,y73=44,bz73=-25,flags73=2,hits73=255};
                packet.Write(buffer.Reset());
                size=buffer.Length;
                var copy=new Coop29Police{air73=new AirWire73[Net16Session.MaxPeers]};
                good&=buffer.Ok&&copy.Read(reader.Set(buffer.Data,0,size))&&copy.mask73==mask;
                for(int i=0;i<copy.air73.Length;i++)if((mask&(1<<i))!=0){
                    var air=copy.air73[i];
                    good&=air.x73==100+i&&air.y73==44&&air.bz73== -25&&air.flags73==2&&air.hits73==255;
                }
                if(mask!=0)good&=!copy.Read(reader.Set(buffer.Data,0,size-1));
            }
            CheckAir73(good,"police packets",$"masks={1<<Net16Session.MaxPeers} bytes={size}");
        }

        IEnumerator HeliProbe73(){
            deadline73=Time.realtimeSinceStartup+410;
            WireProbe73();
            while(!ready)yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            Teleport(police30Starts[1][0],0);
            yield return Police30Wait(2);
            StreetSetStars(0);ResetHeli73();StreetSetStars(2);
            int early=0;
            for(int i=0;i<440;i++){TickHeli73(.05f);if(heli73.active73)early++;}
            CheckAir73(early==0,"two stars",$"activeFrames={early}/440");
            float delay=ProbeDispatch73();
            street13Spawn=999;
            CheckAir73(heli73.active73&&delay>=12&&delay<=20&&!Valley.Visible(heli73.pos73,6),"three stars",
                $"seconds={delay:F2} viewport={lens.WorldToViewportPoint(heli73.pos73):F2}");
            yield return Police30Wait(5);
            yield return Picture73("day",new Vector3(11,2,9),42);
            yield return Picture73("below",new Vector3(-3,-13,4),50);
            Valley.RequestHour(23,true);
            yield return Police30Wait(2);
            yield return Picture73("night",new Vector3(67,4,42),68,true);
            Valley.RequestHour(13,true);
            yield return Police30Wait(1);
            yield return DamageProbe73();
            int samples=0,blocked=0;
            long ticks=0,bytes=0;
            for(int sortie=0;sortie<5&&samples<1800;sortie++){
                Teleport(police30Starts[sortie%3][sortie],0);
                yield return Police30Wait(1);
                ProbeDispatch73();
                for(int i=0;i<1900&&heli73.active73&&samples<1800;i++){
                    long before=System.GC.GetAllocatedBytesForCurrentThread();
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    TickHeli73(.05f);
                    ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                    bytes+=System.GC.GetAllocatedBytesForCurrentThread()-before;
                    if(!heli73.active73)break;
                    var p=heli73.pos73;
                    if(!ClearFlight73(p)||town.CrownContact73(p)||WildObstruction22(Flat73(p),7,p.y-4,8))blocked++;
                    samples++;
                }
            }
            CheckAir73(samples==1800&&blocked==0,"clearance",$"seconds={samples*.05f:F1} contacts={blocked}");
            double ms=ticks*1000.0/System.Diagnostics.Stopwatch.Frequency/Mathf.Max(1,samples);
            CheckAir73(ms<.25&&bytes==0,"flight tick",$"meanMs={ms:F4} bytes={bytes} samples={samples}");
            float scale=Time.timeScale;
            Time.timeScale=4;
            for(int route=0;route<3;route++)yield return Escape73(route);
            Time.timeScale=scale;
            CheckAir73(Time.realtimeSinceStartup<deadline73,"runtime",$"seconds={410+Time.realtimeSinceStartup-deadline73:F1}");
        }
    }
}
#endif
