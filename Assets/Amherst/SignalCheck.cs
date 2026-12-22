using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        void SetSignal(int group,float phase){
            town.TickRoads(Mathf.Repeat(phase-group*4.71f-town.RoadTime,38));
        }
        IEnumerator WalkDesk(){
            mute=true;clearDay=true;LightingPreset();yield return Settle(30);
            OpenMap();CloseSearch();typing=true;
            foreach(char ch in "East Pleasant & Eastman")Listen(ch);
            Require(results.Count>0&&(results[0].point+results[0].approach-new Vector2(-54.1f,-943.9f)).magnitude<.3f,"Eastman lookup");
            CloseSearch();typing=true;foreach(char ch in "Eastman crossing")Listen(ch);
            Require(results.Count==1&&results[0].name==CrossName,"crossing place");
            yield return Settle(8);yield return Shot("lookup");
            FindStreet(results[0]);pin=previewPin;Jump(selection);
            yield return Settle(32);yield return Shot("arrival");
            ToggleCar();Require(walking,"passenger door");
            var east=new Vector2(-46.8f,-931.31f);
            Debug.Log($"AMHERST Eastman arrived {player}, east ramp {Vector2.Distance(player,east):F1} m from exit");
            Navigate(-1);toastUntil=0;
            void StepTo(Vector2 dest){
                for(int j=0;j<140&&(player-dest).magnitude>.12f;j++){
                    heading=WorldData.Heading(dest-player);
                    Walk(.05f,1,0);
                }
                Require((player-dest).magnitude<.12f,"obstructed path at "+player+" toward "+dest);
            }
            StepTo(player+Vector2.down*4.5f);
            StepTo(new Vector2(-46.93f,-924.3f));
            StepTo(east);
            heading=yaw=WorldData.Heading(new Vector2(-59.48f,-932.51f)-player);pitch=.084f;
            onFootView=true;Pose(1);
            yield return Settle(23);
            Require(data.controls.Button(player)?.cycle.group==19,"right sidewalk");
            var c=data.controls.Button(player).cycle;
            Require(town.Blocked(data.controls.Button(player).pos,.24f),"walk post collision");
            yield return Shot("button");SetSignal(19,10);
            Require(CallWalk(),"request from ramp");yield return Settle(12);yield return Shot("pending");
            town.TickRoads(c.WalkAt-town.RoadTime+.1f);
            yield return Settle(17);yield return Shot("cross");
            town.TickRoads(c.CountAt-town.RoadTime+.05f);
            yield return Settle(8);yield return Shot("finish");
            town.TickRoads(c.Resume-town.RoadTime+.2f);
            Require(CallWalk(),"window second call");
            town.TickRoads(c.WalkAt-town.RoadTime+.1f);
            StepTo(new Vector2(-59.25f,-930.29f));
            Require(data.controls.Button(player)?.cycle==c,"opposite sidewalk");
            Debug.Log("AMHERST window crossing HUD passed");
        }
        IEnumerator WalkCheck(){
            // Test the actual loaded approaches, including all repeated calls.
            var calls=new System.Collections.Generic.Dictionary<int,Streets.Cycle>();
            var bars=new System.Collections.Generic.List<Streets.Approach>();
            int ends=0;
            foreach(var d in data.controls.Districts){
                foreach(var b in d.buttons){
                    calls[b.cycle.group]=b.cycle;ends++;
                    Require(data.controls.Button(b.pos)?.cycle==b.cycle,"landing not reachable");
                }
                foreach(var b in d.bars)if(b.cycle!=null)bars.Add(b);
            }
            Require(calls.Count==40&&ends==216&&bars.Count==138,"pedestrian coverage");
            foreach(var call in calls.Values){
                var c=new Streets.Cycle{group=call.group,clearance=call.clearance};
                float now=7.6f;
                for(int n=0;n<12;n++){
                    Require(c.Call(now)&&!c.Call(now)&&c.start>=now&&c.start-now<19.01f,"duplicate or delayed request");
                    Require(c.At(c.WalkAt)==Streets.Indication.Walk&&!c.Call(c.WalkAt),"walk onset");
                    Require(c.At(c.BufferAt)==Streets.Indication.Buffer&&!c.Call(c.BufferAt),"buffer");
                    for(int j=0;j<c.clearance;j++)
                        Require(c.Left(c.CountAt+j+.1f)==c.clearance-j,"seconds");
                    Require(c.At(c.Resume)==Streets.Indication.Idle,"pedestrian release");
                    foreach(var b in bars){
                        if(b.group!=call.group)continue;
                        var probe=new Streets.Approach{cycle=c,phase=b.phase,kind=b.kind,group=b.group};
                        Require(b.cycle==call,"split controller");
                        for(float t=c.start-.9f;t<c.Resume;t+=.125f)Require(probe.Aspect(t)==0,"premature traffic release");
                        Require(probe.Aspect(c.start-.1f)==0&&probe.Aspect(c.Resume-.01f)==0,"red edges");
                        Require(probe.Aspect(c.Resume+.02f)==probe.Aspect(c.Resume+14.3f),"shortened next phase");
                        Require(probe.Aspect(c.Resume+.02f)+probe.Aspect(c.Resume+19.02f)==2,"alternate greens");
                    }
                    now=c.Resume+5.83f*n;
                }
            }
            Debug.Log($"AMHERST validated {ends} stations, {calls.Count} junctions, {bars.Count} approaches, 480 calls");
            clearDay=true;LightingPreset();page=3;
            Vector2 from=new Vector2(-59.25f,-930.29f),to=new Vector2(-46.85f,-931.26f);
            Place(from,WorldData.Heading(to-from));
            Require(!CallWalk(),"driver called crossing");
            walking=onFootView=true;parked=data.stops[1].position;Pose(1);
            SetSignal(19,3);
            var post=data.controls.Button(player);
            Require(post!=null&&post.cycle.group==19,"Eastman landing");
            var clock=post.cycle;
            Require(CallWalk()&&!CallWalk(),"pedestrian input");
            var driver=new Streets.Driver();
            int directions=0;
            foreach(var bar in bars)if(bar.cycle==clock){
                var point=bar.point-bar.forward*3;
                Require(driver.Limit(data.controls,point,bar.forward,0,clock.WalkAt,.04f)==0,"road traffic hold");
                float green=clock.Resume+(bar.phase==1?.3f:19.3f);
                Require(driver.Limit(data.controls,point,bar.forward,0,green,.04f)>10,"traffic restart");
                directions++;
            }
            Require(directions==4,"Eastman directions");
            IEnumerator Mark(string id,float time,float zoom=19){
                town.TickRoads(time-town.RoadTime);
                lens.transform.position=data.World(new Vector2(-54.4f,-932.4f),1.72f);
                lens.transform.LookAt(data.World(new Vector2(-46.46f,-933.48f),2.49f));lens.fieldOfView=zoom;
                yield return Settle(21);yield return Shot(id);
            }
            yield return Mark("wait",clock.start-.5f,32);
            yield return Mark("walk",clock.WalkAt+.1f);
            for(int i=0;i<87;i++){Walk(.05f,1,0);town.TickRoads(.05f);}
            Require(Vector2.Distance(player,to)<.2f&&data.controls.Button(player)?.cycle==clock,"Eastman walk");
            Require(clock.At(town.RoadTime)==Streets.Indication.Walk,"crossing time");
            yield return Mark("clearance",clock.CountAt+.22f,13);
            yield return Mark("two",clock.BufferAt-1.84f,13);
            yield return Mark("steady",clock.BufferAt+1.17f,13);
            town.TickRoads(clock.Resume-town.RoadTime+.5f);
            Require(CallWalk(),"second request");
            Debug.Log("AMHERST Eastman 4 approaches stopped and released, 12.4 m sidewalk to sidewalk, second request accepted");
        }
        IEnumerator SignalTour(){
            clearDay=true;LightingPreset();
            IEnumerator View(string name,float x,float z,float a,float b,float H=3.6f,float eye=1.68f,float angle=43f,int group=19,float phase=23){
                var p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(a,b)-p));page=3;
                walking=onFootView=true;parked=data.stops[1].position;
                Pose(1);
                SetSignal(group,phase);
                lens.transform.position=data.World(p,eye);
                lens.transform.LookAt(data.World(new Vector2(a,b),H));
                lens.fieldOfView=angle;
                yield return Settle(29);yield return Shot(name);page=0;
            }
            yield return View("eastman",-51,-917,-54,-943,4,2.06f,38);
            yield return View("southwire",-55,-940,-52,-933,5.83f,2.15f,30);
            yield return View("northwire",-50,-946,-54,-954,6.05f,3.7f,28);
            yield return View("back",-50,-926,-52,-933,5.81f,3.15f,24);
            yield return View("diodes",-51,-946,-52.56f,-956.4f,6.56f,4.3f,14);
            yield return View("green",-51,-912,-54,-947,4.5f,2.45f,28,19,3);
            yield return View("corner",-42,-928,-46,-933,1.98f,1.64f,49);
            yield return View("ladder",-61,-930,-46,-931,1.39f,1.63f,39);
            yield return View("university",-40,-928,-68,-934,3,1.69f,31);
            yield return View("kellogg",-403,1417,-405,1377,4.74f,2.36f,34,39,16);
            yield return View("arm",-402,1382,-402,1373,5.88f,2.27f,26,39,3);
            yield return View("bybooks",-380,1594,-405,1594,3.2f,2.05f,37,34,8);
            yield return View("hastings",-406,1561,-412.89f,1563.82f,3.19f,1.73f,37,34,5);
            yield return View("main",-384,1604,-388,1585,2.91f,1.78f,36,34,11);
            yield return View("amity",-416,1583,-414,1564,2.57f,1.8f,31,34,22);
            yield return View("pleasant",-388,1562,-413,1564,2.05f,1.66f,25,34,20);
            yield return View("russell",-2715,3427,-2670,3396,4.6f,2.13f,29,7,22);
            yield return View("mall",-2674,3400,-2667,3396,5.96f,1.97f,37,7,2);
            yield return View("hadley",-2660,3387,-2680,3400,4,1.66f,36,7,27);
            clearDay=false;LightingPreset();
            yield return View("gold",-49,-908,-54,-945,4.5f,2.29f,32,19,21);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return View("rain",-400,1617,-399,1582,3.31f,2.24f,35,34,21);
            yield return View("wet",-51,-911,-54,-944,5.4f,2.13f,30);
            Debug.Log("AMHERST signal views complete");
        }
    }
}
