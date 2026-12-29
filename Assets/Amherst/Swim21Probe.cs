#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Amherst.WorldData;

// -amherstTest -detail -swim21Probe: every rule of swimming, through the keys and a pad.
// Pictures go to AMHERST_SHOTS_DIR.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        int swim21ProbeFails;
        void Swim21Line(bool pass,string what,string numbers=""){
            if(pass)Debug.Log("PROBE PASS swim21 "+what+" "+numbers);
            else{swim21ProbeFails++;Debug.Log("PROBE FAIL swim21 "+what+" "+numbers);}
        }
        static string Swim21N(FormattableString s)=>FormattableString.Invariant(s);
        IEnumerator Swim21Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Swim21Visit(Vector2 at){
            Place(at,0);walking=true;parked=at+new Vector2(400,400);
            Pose(1);yield return Settle(25);
            Solid8Ensure(at,62);
        }
        IEnumerator Swim21Shot(string name){
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(dir))yield break;
            Directory.CreateDirectory(dir);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"swim21-"+name+".png"));
            yield return Swim21Frames(3);
        }
        // Walk one officer toward the player from 'from', stopping within reach so nobody is booked.
        void Swim21Officer(Street13Officer o,Vector2 from,int steps){
            // These steps run without the pursuit tick that normally records a sighting.
            bool seen=street13Seen;
            var last=street13LastSeen;
            street13LastSeen=player;
            o.rig.steps48.Clear48();
            o.best65=o.stalled65=o.detour65=o.back94=o.coop29Down=0;o.side65=1;
            o.on=true;o.cop=0;o.map=from;o.heading=Heading(player-from);o.phase=o.clock=o.arrest=o.cool=o.down=0;o.hits=0;o.rag=null;
            o.rig.body.gameObject.SetActive(true);
            int index=Array.IndexOf(street13Officers,o);
            for(int i=0;i<steps&&o.on&&o.arrest<.2f;i++){
                if(i%6==0){
                    bool near=false;
                    street13Seen=false;
                    Police30Eye(2,index,o.map,Direction(o.heading),Police30Range,ref street13Seen,ref near);
                }
                Street13Walk(o,1/30f);
            }
            street13Seen=seen;street13LastSeen=last;
        }
        // How far the player's figure leans off the way it stands at rest.
        float Swim21Tipped()=>Quaternion.Angle(activePerson.body.localRotation,m10RestTurn[traveler]);
        // Put them down and let go of everything.
        IEnumerator Swim21Put(Vector2 p,float bearing){
            castHeld.Clear();castTaps.Clear();move10Scripted=false;
            Move10Put(p,bearing);yield return Swim21Frames(12);
        }
        IEnumerator Swim21Press(Key key){
            castTaps.Add(key);yield return null;castTaps.Clear();yield return null;
        }
        // The deepest water within 'reach' of p, of the body whose surface is at 'want' (0: any).
        float Swim21Deepest(Vector2 around,float reach,out Vector2 at,float want=0){
            float best=0;at=around;
            for(float x=-reach;x<=reach;x+=3)for(float y=-reach;y<=reach;y+=3){
                var p=around+new Vector2(x,y);
                if(Neighborhood.Swim21Weir(p)||!town.Swim21Surface(p,out float level)||want!=0&&Mathf.Abs(level-want)>.02f)continue;
                float d=Swim21Depth(p);
                if(d>best+.02f){best=d;at=p;}
            }
            return best;
        }
        // From deep water, a straight and gentle way out onto dry ground with nothing in it.
        bool Swim21Shore(Vector2 deep,out Vector2 dry,out Vector2 toWater){
            for(int k=0;k<32;k++){
                var dir=Direction(k*Mathf.PI/16);
                float y=data.Height(deep),land=0;
                for(float s=.4f;s<70;s+=.4f){
                    var p=deep+dir*s;
                    Move10Gather(p,4);
                    float h=data.Height(p);
                    bool solid=Move10Blocked(p,.3f);
                    for(int i=0;i<m10Count;i++)if(m10Near[i].Distance(p,out _)<m10Near[i].walk+.1f&&m10Near[i].y1>h+.1f)solid=true;
                    if(solid||Mathf.Abs(h-y)>.25f)break;
                    y=h;
                    land=Swim21Depth(p)<=0?land+.4f:0;
                    if(land>=3){dry=p;toWater=-dir;return true;}
                }
            }
            dry=toWater=default;return false;
        }
        // The places round a body of water where a person on foot can walk in: from 'water' the edge is looked for in
        // every direction, each piece of it is visited, and the mover's own rules say whether the way is open.
        Vector2 swim21Dry,swim21Way,swim21Deep;bool swim21Found;
        IEnumerator Swim21Open(string name,Vector2 water){
            swim21Found=false;
            var edges=new System.Collections.Generic.List<(float far,Vector2 at,Vector2 dir)>();
            for(int k=0;k<48;k++){
                var dir=Direction(k*Mathf.PI/24);
                for(float s=2;s<900;s+=2)if(Neighborhood.Swim21Weir(water+dir*s))break;else if(Swim21Depth(water+dir*s)<=0){
                    if(Swim21Depth(water+dir*(s+4))<=0)edges.Add((s,water+dir*s,dir));
                    break;
                }
            }
            edges.Sort((a,b)=>a.far.CompareTo(b.far));
            int open=0,tried=0;
            for(int i=0;i<edges.Count&&tried<12;i+=Mathf.Max(1,edges.Count/12)){
                var (far,at,dir)=edges[i];
                float back=0;while(back<30&&back<far&&Swim21Depth(at-dir*back)<Swim21Float+.3f)back+=.5f;
                var deep=at-dir*Mathf.Min(back,far);
                tried++;
                if(Swim21Depth(deep)<Swim21Float)continue;      // one floats from there; Puffer's Pond is 1.25 m deep
                yield return Swim21Visit(at);
                bool ok=Swim21Shore(deep,out var dry,out var way);
                Debug.Log(Swim21N($"AMHERST swim21 {name} edge at ({at.x:F0},{at.y:F0}), {far:F0} m out: {(ok?"open":"closed")}"));
                if(!ok)continue;
                open++;
                if(!swim21Found){swim21Found=true;swim21Dry=dry;swim21Way=way;swim21Deep=deep;}
            }
            Swim21Line(swim21Found,name+" can be walked into",Swim21N($"at {open} of {tried} places tried, first ({swim21Dry.x:F0},{swim21Dry.y:F0})"));
        }
        // In on the real keys until afloat, turn round, and out again.
        IEnumerator Swim21InAndOut(string name){
            yield return Swim21Visit(swim21Dry);
            yield return Swim21Put(swim21Dry,Heading(swim21Way));
            castHeld.Add(Key.W);
            for(int i=0;i<900&&m10State!=M10.Swim;i++)yield return null;
            bool swam=m10State==M10.Swim;
            yield return Swim21Frames(60);yield return Swim21Shot(name.Split(' ')[0].Replace("'","")+"-in");
            heading=yaw=Heading(-swim21Way);
            for(int i=0;i<900&&(m10State==M10.Swim||Swim21Immersion()>0);i++)yield return null;
            castHeld.Clear();yield return Swim21Frames(15);
            Swim21Line(swam&&m10State==M10.Ground&&Swim21Immersion()<.05f,name+": walks in, swims, walks out",Swim21N($"swam {swam}, {m10State} at ({player.x:F0},{player.y:F0})"));
            yield return Swim21Shot(name.Split(' ')[0].Replace("'","")+"-out");
        }
        IEnumerator Swim21Probe(){
            while(!ready)yield return null;
            mute=true;testThrottle=false;
            float old=Time.captureDeltaTime;Time.captureFramerate=30;
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            page=0;Navigate(-1);
            folkTarget=0;
            var lake=new Vector2(2580,-3648);
            yield return Swim21Visit(lake);

            // ---- the heights are the renderer's own
            bool wet=town.Swim21Surface(lake,out float level);
            Swim21Line(wet&&Mathf.Abs(level-38.7f)<.06f&&level-data.Height(lake)>Swim21Float,"reservoir surface at its own level",Swim21N($"{level:F2} depth {level-data.Height(lake):F2}"));
            Swim21Line(town.Blocked(lake,.24f)&&!Move10Blocked(lake,.24f),"cars and people still find a wall in the water, the player on foot does not");
            var island=new Vector2(2597.6f,-3772.9f);
            Swim21Line(Swim21Depth(island)==0,"a dry island is dry");

            // ---- wading, swimming and walking out, on the real keys
            // (That point is over 100 m from any shore; the rest is played 25 m off the nearest open one.)
            yield return Swim21Open("Reservoir",lake);
            if(!swim21Found){Swim21Done(old);yield break;}
            Vector2 dry=swim21Dry,way=swim21Way;
            for(float s=4;s<34;s+=1)if(Swim21Depth(dry+way*s)>=1.9f)lake=dry+way*s;
            yield return Swim21Visit(dry);
            float bearing=Heading(way);
            yield return Swim21Put(dry,bearing);
            Swim21Line(m10State==M10.Ground&&!Skills16InWater,"dry on the shore");
            castHeld.Add(Key.W);
            float wading=0,start=0;
            for(int i=0;i<600&&m10State!=M10.Swim;i++){
                yield return null;
                float deep=Swim21Immersion();
                if(start==0&&deep>.15f)start=m10Speed;
                if(deep>.85f&&wading==0){wading=m10Speed;Swim21Line(Skills16InWater,"wading counts as time in water");yield return Swim21Shot("wading");}
            }
            Swim21Line(wading>.2f&&wading<M10WalkSpeed*.8f,"wading slows with the depth",Swim21N($"walk {M10WalkSpeed:F2} waist deep {wading:F2} m/s"));
            Swim21Line(m10State==M10.Swim&&Swim21Immersion()>=Swim21Float-.05f,"floats from 1.2 m",Swim21N($"{m10State} immersion {Swim21Immersion():F2}"));
            yield return Swim21Frames(90);
            Swim21Line(Mathf.Abs(m10Vel.magnitude-Swim21Slow)<.12f&&Mathf.Abs(swim21Surf-m10Y-Swim21Body)<.1f,"surface swim",Swim21N($"{m10Vel.magnitude:F2} m/s feet {swim21Surf-m10Y:F2} under"));
            yield return Swim21Shot("crawl");
            Swim21Line(Skills16InWater,"swimming counts as time in water");
            yield return Swim21Press(Key.Z);
            Swim21Line(street13On&&street13Swing<0,"no punch in the water");
            Raise14();
            Swim21Line(!up14,"no phone in the water");
            var keepCar=parked;var keepDeck=parkFloor;
            parked=player+Direction(heading)*3;parkFloor=null;
            yield return Swim21Press(Key.F);
            Swim21Line(walking&&m10State==M10.Swim,"the car key does nothing in the water, even beside the car");
            parked=keepCar;parkFloor=keepDeck;
            float wind=swim21Wind;
            castHeld.Add(Key.LeftShift);yield return Swim21Frames(75);
            Swim21Line(Mathf.Abs(m10Vel.magnitude-Swim21Fast)<.15f&&swim21Wind<wind-1.5f,"sprint swim spends wind",Swim21N($"{m10Vel.magnitude:F2} m/s wind {wind:F1} to {swim21Wind:F1}"));
            swim21Wind=.1f;yield return Swim21Frames(60);
            Swim21Line(m10Vel.magnitude<Swim21Slow+.15f,"no wind, no sprint",Swim21N($"{m10Vel.magnitude:F2} m/s"));
            castHeld.Clear();yield return Swim21Frames(75);
            Swim21Line(m10Vel.magnitude<.1f&&m10State==M10.Swim,"treads water when still");
            yield return Swim21Shot("treading");

            // ---- diving and breath
            float turned=heading;
            castHeld.Add(Key.E);yield return Swim21Frames(75);
            Swim21Line(swim21Dive>.6f&&swim21Breath<Swim21Lungs-1.5f,"hold E dives and spends breath",Swim21N($"dive {swim21Dive:F2} breath {swim21Breath:F1}"));
            Swim21Line(Mathf.Abs(Mathf.DeltaAngle(turned*Mathf.Rad2Deg,heading*Mathf.Rad2Deg))<1,"E does not turn the camera while swimming");
            // The turn that Events16 gives back when E means talk to an event person: not while swimming (the same guard is in Missions13).
            float giveBack=heading;Events16UndoTurn(.5f);
            Swim21Line(Mathf.Abs(Mathf.DeltaAngle(giveBack*Mathf.Rad2Deg,heading*Mathf.Rad2Deg))<1,"the turn given back for event people stays off while swimming",Swim21N($"{Mathf.DeltaAngle(giveBack*Mathf.Rad2Deg,heading*Mathf.Rad2Deg):F1} degrees"));
            castHeld.Add(Key.W);yield return Swim21Frames(40);
            yield return Swim21Shot("dive");
            castHeld.Clear();
            yield return Swim21Press(Key.Space);yield return Swim21Frames(70);
            Swim21Line(swim21Dive<.05f,"Space comes up",Swim21N($"dive {swim21Dive:F2}"));
            yield return Swim21Frames(90);
            Swim21Line(swim21Breath>=Swim21Lungs-.1f,"breath comes back at the surface");
            castHeld.Add(Key.LeftCtrl);yield return Swim21Frames(45);
            Swim21Line(swim21Dive>.35f,"Left Ctrl dives too");
            float health=street13Health=100;swim21Breath=.2f;
            yield return Swim21Frames(105);
            Swim21Line(street13On&&street13Health<health-10,"out of breath, health falls",Swim21N($"{health:F0} to {street13Health:F0}"));
            yield return Swim21Frames(150);
            Swim21Line(swim21Dive<.1f,"a swimmer out of air is brought up even with the key held",Swim21N($"{swim21Dive:F2}"));
            health=street13Health;yield return Swim21Frames(90);
            Swim21Line(swim21Dive<.1f&&street13Health>=health-.5f,"and stays up, unharmed, while the key is still held",Swim21N($"dive {swim21Dive:F2} health {health:F0} to {street13Health:F0}"));
            castHeld.Clear();street13Health=100;yield return Swim21Frames(60);

            // ---- the cold
            int lines=swim21Lines;swim21Cold=Swim21Complain-.5f;swim21Said=false;
            yield return Swim21Frames(45);
            Swim21Line(swim21Lines==lines+1,"complains about October after 90 s");
            yield return Swim21Frames(60);
            Swim21Line(swim21Lines==lines+1&&street13Health>99,"once, and no harm yet");
            swim21Cold=Swim21Hurting;yield return Swim21Frames(300);
            Swim21Line(street13Health<99&&street13Health>90,"after 3 minutes health falls slowly",Swim21N($"{street13Health:F0} after 10 s"));
            street13Health=15;yield return Swim21Frames(200);
            Swim21Line(street13Health>=14,"the cold alone never finishes anyone",Swim21N($"{street13Health:F0}"));
            street13Health=100;swim21Cold=0;

            // ---- nothing allocated while swimming
            long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<200;i++){Swim21Swim(1/60f);Swim21Tick(1/60f);}
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            Swim21Line(bytes<4000,"steady swimming allocates nothing",bytes+" bytes over 200 frames");

            // ---- out on the shore again
            yield return Swim21Put(lake,bearing+Mathf.PI);
            Swim21Line(m10State==M10.Swim,"a swimmer again");
            swim21Wind=12;
            castHeld.Add(Key.W);
            for(int i=0;i<2400&&m10State==M10.Swim;i++)yield return null;
            for(int i=0;i<600&&Swim21Immersion()>0;i++)yield return null;
            Swim21Line(m10State!=M10.Swim&&Swim21Immersion()<.05f,"walks out up a flat shore",Swim21N($"{m10State} immersion {Swim21Immersion():F2}"));
            castHeld.Clear();yield return Swim21Frames(20);
            Swim21Line(swim21Wet>.8f&&swim21Shade>0,"clothes are wet afterwards",Swim21N($"{swim21Wet:F2}"));
            yield return Swim21Shot("wet");
            float dripping=swim21Wet;
            for(int i=0;i<100;i++)Swim21Tick(1);
            Swim21Line(dripping>0&&swim21Wet==0,"and dry within a minute and a half");

            // ---- falling in from height
            yield return Swim21Put(lake,bearing);
            street13Health=100;int dolls=m10Ragdolls;m10LastLandFall=0;int splashes=swim21Splashes;
            m10State=M10.Air;m10Time=0;m10Vy=0;m10Y=level+9;m10Peak=m10Y;
            for(int i=0;i<90&&m10State==M10.Air;i++)yield return null;
            yield return Swim21Frames(2);
            Swim21Line(m10State==M10.Swim&&street13Health>99.9f&&m10Ragdolls==dolls&&m10LastLandFall==0&&swim21Splashes>splashes,
                "a 9 m fall into deep water: splash, no harm",Swim21N($"{m10State} health {street13Health:F0} dive {swim21Dive:F2}"));
            yield return Swim21Shot("splash");

            // ---- never trapped
            for(int i=0;i<600&&swim21Dive>0;i++)yield return null;
            Swim21Line(swim21Dive==0&&m10State==M10.Swim,"after a fall they bob up by themselves",Swim21N($"dive {swim21Dive:F2}"));
            yield return Swim21Frames(15);
            swim21Barred=.5f;swim21CanClimb=false;
            yield return Swim21Press(Key.Space);
            Swim21Line(swim21Offer>0,"a barred bank brings the offer");
            yield return Swim21Shot("offer");
            int hops=swim21Hops;
            yield return Swim21Press(Key.Space);yield return Swim21Frames(30);
            Swim21Line(swim21Hops==hops+1&&m10Speed<.1f,"the rescue is not counted as running",Swim21N($"{m10Speed:F2} m/s"));
            Swim21Line(m10State==M10.Ground&&Swim21Depth(player)<=.02f&&!Move10House(player,0),"the offer puts them on dry ground",
                Swim21N($"{m10State} {Vector2.Distance(player,lake):F0} m from where they were"));

            // ---- a bank or dock within reach, by the mantle
            bool found=false;Vector2 from=default,face=default;
            for(int k=0;k<64&&!found;k++){
                var dir=Direction(k*Mathf.PI/32);
                for(float s=1;s<90&&!found;s+=.3f){
                    var p=lake+dir*s;
                    if(Swim21Depth(p)<Swim21Float)continue;
                    Move10Gather(p,5);
                    player=p;swim21Surf=level;m10Y=level-Swim21Body;
                    if(Swim21Climb(dir,out var f,out _,out _,out _)){found=true;from=p;face=f;}
                }
            }
            if(!found)Debug.Log("AMHERST swim21 note: no ledge in reach of deep water here, the climb out was not played");
            else{
                yield return Swim21Put(from,Heading(face));
                castHeld.Add(Key.W);yield return Swim21Frames(30);
                int mantles=m10Mantles;
                float tipped=Swim21Tipped(),last=tipped,jolt=0,upright=0;int ashore=0;
                Swim21Line(tipped>30,"lying flat before the climb",Swim21N($"{tipped:F0} degrees"));
                castTaps.Add(Key.Space);
                for(int i=0;i<90;i++){
                    yield return null;
                    castTaps.Clear();
                    tipped=Swim21Tipped();jolt=Mathf.Max(jolt,Mathf.Abs(tipped-last));last=tipped;
                    if(m10Mantles>mantles&&m10State==M10.Ground&&ashore<20){ashore++;upright=Mathf.Max(upright,tipped);castHeld.Clear();}
                }
                castHeld.Clear();
                Swim21Line(ashore==20&&upright<5&&jolt<30,"upright on the bank, with no snap on the way",Swim21N($"{upright:F1} degrees ashore, largest step {jolt:F1}"));
                Swim21Line(m10Mantles==mantles+1&&m10State==M10.Ground&&Swim21Immersion()<.05f,"climbs out by the mantle",m10State.ToString());
            }

            // ---- the ponds and the river
            foreach(var (name,at,reach,want) in new[]{("Puffer's Pond",new Vector2(-260,-3040),240f,-28.96f),("Campus Pond",new Vector2(-1008,70),140f,-29.08f),("Mill River",new Vector2(-400,-2845),60f,0f)}){
                yield return Swim21Visit(at);
                float depth=Swim21Deepest(at,reach,out var deepAt,want);
                Debug.Log(Swim21N($"AMHERST swim21 {name}: deepest {depth:F2} m at ({deepAt.x:F0},{deepAt.y:F0})"));
                town.Swim21Surface(deepAt,out float surface);
                Swim21Line(depth>0&&(want==0||Mathf.Abs(surface-want)<.02f),name+" has water at the drawn height",Swim21N($"surface {surface:F2} depth {depth:F2}"));
                if(depth<Swim21Float+.02f)continue;
                yield return Swim21Visit(deepAt);
                yield return Swim21Put(deepAt,0);
                Swim21Line(m10State==M10.Swim,name+" is swum",m10State.ToString());
                castHeld.Add(Key.W);yield return Swim21Frames(45);castHeld.Clear();
                yield return Swim21Shot(name.Split(' ')[0]);
                Swim21Line(Move10Blocked(new Vector2(-350,-2848),.24f),"the weir is solid for a swimmer too");
                yield return Swim21Open(name,Swim21Depth(at)>Swim21Float+.02f?at:deepAt);
                if(swim21Found)yield return Swim21InAndOut(name);
            }

            // ---- police and the water, with a real officer walking
            yield return Swim21Visit(lake);
            var inWater=lake;
            for(float s=.4f;s<70;s+=.4f){var p=dry+way*s;if(Swim21Depth(p)>=Swim21Float+.1f){inWater=p;break;}}
            yield return Swim21Put(inWater,bearing);
            var officer=street13Officers[0];
            if(!street13On||officer==null)Swim21Line(false,"no officer to walk");
            else{
                Swim21Officer(officer,dry,900);
                Swim21Line(Swim21Depth(officer.map)<=.36f&&Vector2.Distance(officer.map,dry)>.5f&&street13Outcome==0&&officer.arrest==0,
                    "an officer comes down the shore and stops at the water",Swim21N($"depth under him {Swim21Depth(officer.map):F2}, {Vector2.Distance(officer.map,player):F1} m short"));
                // A guest on land while the host swims is still arrested.
                var swimmer=player;
                var guest=coop16Guests[1];
                coop16Guests[1]=new Coop16Guest{map=dry,flags=F16Walking,here=true,heard=true};
                coop16PoliceFor=1;coop29Away=true;player=dry;
                Swim21Officer(officer,dry+way*-1,15);
                Swim21Line(Swim21Swimming&&officer.arrest>0,"co-op: the host swimming does not protect a guest on land",
                    Swim21N($"arrest {officer.arrest:F2}, depth {Swim21Depth(player):F2}"));
                coop16PoliceFor=-1;coop29Away=false;coop16Guests[1]=guest;player=swimmer;officer.arrest=0;
                Street13Dismiss(officer);

                // The Campus Pond footbridge stands over deep water and is not one of the road decks.
                yield return Swim21Visit(new Vector2(-945,173));
                Vector2 on=default,bankEnd=default;float most=0;
                for(float x=-965;x<-924;x+=1)for(float y=165;y<181;y+=1){
                    var p=new Vector2(x,y);
                    if(town.BridgeFloor(p,.3f,out _)!=0||Swim21Depth(p)<most)continue;
                    for(int k=0;k<32;k++){
                        var q=p+Direction(k*Mathf.PI/16)*8;
                        bool deckAll=true;
                        for(float t=0;t<=1&&deckAll;t+=.02f)deckAll=town.BridgeFloor(Vector2.Lerp(q,p,t),.05f,out _)==0;
                        if(deckAll){most=Swim21Depth(p);on=p;bankEnd=q;break;}
                    }
                }
                if(most<=.35f)Swim21Line(false,"no stretch of footbridge over water found",Swim21N($"{most:F2}"));
                else{
                    yield return Swim21Put(on,Heading(bankEnd-on));
                    Swim21Officer(officer,bankEnd,150);
                    Swim21Line(!Swim21Holds(on)&&Swim21Immersion()==0&&Vector2.Distance(officer.map,player)<=Street13ArrestReach,
                        "an officer crosses the footbridge over deep water",Swim21N($"depth {most:F2}, {Vector2.Distance(officer.map,player):F1} m away"));
                    yield return Swim21Shot("bridge");
                }
                Street13Dismiss(officer);
            }

            // ---- wet roads are not water
            Valley.RequestWeather(3,true);
            yield return Swim21Visit(dry);
            yield return Swim21Put(dry,bearing);
            Swim21Line(Swim21Immersion()==0&&!Skills16InWater&&m10State==M10.Ground,"rain and wet ground are not water");
            Valley.RequestWeather(0,true);

            // ---- the pad: stick to swim, left stick click to sprint, D-right to dive, A to come up
            yield return Swim21Visit(lake);
            yield return Swim21Put(lake,bearing);
            if(Pad16.Host==null)Debug.Log("AMHERST swim21 note: no pad host, the pad was not played");
            else{
                var host=Pad16.Host;
                bool was=host.pad16Probe;
                Pad16.Host.Swim21PadOwn();            // or the pad's own probe starts, and takes the player away
                host.pad16Probe=true;
                var pad=InputSystem.AddDevice<Gamepad>();
                host.pad16Virtual=pad;
                IEnumerator Hold(GamepadState state,int frames){
                    for(int i=0;i<frames;i++){InputSystem.QueueStateEvent(pad,state);InputSystem.Update();yield return null;}
                }
                yield return Hold(new GamepadState(),10);
                swim21Wind=12;
                yield return Hold(new GamepadState{leftStick=Vector2.up},60);
                Swim21Line(m10State==M10.Swim&&Mathf.Abs(m10Vel.magnitude-Swim21Slow)<.3f,"pad stick swims",Swim21N($"{m10State} {m10Vel.magnitude:F2} m/s"));
                yield return Hold(new GamepadState{leftStick=Vector2.up}.WithButton(GamepadButton.LeftStick),60);
                Swim21Line(m10State==M10.Swim&&m10Vel.magnitude>Swim21Slow+.4f,"pad left stick click sprints",Swim21N($"{m10State} {m10Vel.magnitude:F2} m/s"));
                yield return Hold(new GamepadState().WithButton(GamepadButton.DpadRight),60);
                Swim21Line(swim21Dive>.5f,"pad D-right dives",Swim21N($"{swim21Dive:F2}"));
                yield return Swim21Shot("pad-dive");
                yield return Hold(new GamepadState(),2);
                yield return Hold(new GamepadState().WithButton(GamepadButton.South),2);
                yield return Hold(new GamepadState(),75);
                Swim21Line(swim21Dive<.05f,"pad A comes up",Swim21N($"{swim21Dive:F2}"));
                host.pad16Virtual=null;InputSystem.RemoveDevice(pad);
                host.pad16Probe=was;
            }
            Swim21Done(old);
        }
        void Swim21Done(float old){
            castHeld.Clear();castTaps.Clear();Time.captureDeltaTime=old;
            Debug.Log("AMHERST swim21 probe done, fails "+swim21ProbeFails);
            Application.Quit(swim21ProbeFails>0?2:0);
        }
    }
    public sealed partial class Pad16Host
    {
        internal void Swim21PadOwn()=>pad16ProbeStarted=true;
    }
}
#endif
