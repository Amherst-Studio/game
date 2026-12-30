#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Amherst.WorldData;
using A13 = Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int Bike29Failures;
        Gamepad Bike29Pad;
        void Bike29Check(bool pass,string what)
        {
            if (!pass) Bike29Failures++;
            Debug.Log("PROBE "+(pass?"PASS":"FAIL")+" bike29 "+what);
        }

        IEnumerator Bike29Probe()
        {
            Directory.CreateDirectory(TestFolder);
            float capture = Time.captureDeltaTime;
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Time.captureDeltaTime = .02f;
            var stack = new Stack<IEnumerator>();
            stack.Push(Bike29Run());
            while (stack.Count>0) {
                object item;
                try {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    item = stack.Peek().Current;
                } catch (Exception e) {
                    Bike29Check(false,e.GetType().Name+" "+e.Message.Replace('\n',' ').Replace('\r',' '));
                    Debug.Log("AMHERST bike29 probe stopped at "+e.StackTrace);
                    break;
                }
                if (item is IEnumerator sub) stack.Push(sub);
                else yield return item;
            }
            castHeld.Clear(); castTaps.Clear();
            if (Bike29Pad!=null) {
                Pad16.Host.pad16Virtual=null;
                Pad16.Host.pad16Probe=false;
                InputSystem.RemoveDevice(Bike29Pad);
            }
            m10HasBlock=false;
            triumphScripted=false;
            Time.captureDeltaTime=capture;
            InputSystem.settings.backgroundBehavior=background;
            Debug.Log("PROBE bike29 done");
            Application.Quit(Bike29Failures==0?0:3);
        }

        // A known grade and square kerb exercise the same tyre, load and fall code
        // as the road test, independently of the map's street furniture.
        sealed class Bike29Course : IGround
        {
            internal float Bike29Grade, Bike29Kerb;
            public void At(float x,float z,out float height,out Vec normal,out Ground surface)
            {
                height = z*Bike29Grade+(z>=5?Bike29Kerb:0);
                normal = new Vec(0,1,-Bike29Grade).Unit;
                surface = Ground.Asphalt;
            }
        }

        void Bike29Measure()
        {
            var ground = new Bike29Course();
            var b = new Bike(VehicleTables.BikeTown,ground);
            for (int i=0;i<3500;i++) b.Step(Bike29Pedal(1,false,b.U),0,false,false);
            float easy = b.U*3.6f;
            var sprint = new Bike(VehicleTables.BikeTown,ground);
            float top=0;
            for (int i=0;i<10500;i++) {
                sprint.Step(Bike29Pedal(1,true,sprint.U),0,false,true);
                top=Mathf.Max(top,sprint.U*3.6f);
            }
            float tired=sprint.Stamina;
            for (int i=0;i<1500;i++) sprint.Step(0,0,false,false);
            Bike29Check(top>=29 && top<=33 && tired<.12f && sprint.Stamina>tired && sprint.Down==Fall.None,
                $"flat top {top:F2} km/h reserve {tired:P0} after coasting {sprint.Stamina:P0}");
            ground.Bike29Grade=.05f;
            b.Reset();
            for (int i=0;i<3500;i++) b.Step(Bike29Pedal(1,false,b.U),0,false,false);
            Bike29Check(easy>=15 && easy<21 && b.U>2 && b.U*3.6f<easy-2,
                $"cruise {easy:F2} km/h uphill 5% {b.U*3.6f:F2} km/h");
            ground.Bike29Grade=0;
            b = new Bike(VehicleTables.BikeTown,ground);
            b.Reset(3);
            for (int i=0;i<250;i++) b.Step(.35f,1,false,false);
            float start=b.Heading, turn=0, length=0, peak=0;
            for (int i=0;i<1800 && turn<2*Mathf.PI && b.Down==Fall.None;i++) {
                b.Step(.35f,1,false,false);
                turn=b.Heading-start;
                length+=b.Speed*Bike.Dt;
                peak=Mathf.Max(peak,b.Lean*Mathf.Rad2Deg);
            }
            float diameter=2*length/turn;
            Bike29Check(turn>=2*Mathf.PI && diameter>1 && diameter<16 && peak>5 && b.Down==Fall.None,
                $"turning circle {diameter:F2} m lean {peak:F1} deg");
            ground.Bike29Kerb=.04f;
            b = new Bike(VehicleTables.BikeTown,ground);
            b.Reset(4);
            for (int i=0;i<240;i++) b.Step(1,0,false,false);
            Bike29Check(b.Z>7 && b.Down==Fall.None && b.Place.Y>.039f,$"over 40 mm kerb z={b.Z:F2} {b.Down}");
        }

        void Bike29Controls(float gas=0,float steer=0,bool sprint=false,Cmd tap=Cmd.None)
        {
            castHeld.Clear(); castTaps.Clear();
            if (Bike29Pad==null) {
                if (tap!=Cmd.None) castTaps.Add(Actions.Legacy(tap));
                if (gas!=0) castHeld.Add(Actions.Legacy(gas>0?Cmd.Forward:Cmd.ReverseDrop));
                if (steer!=0) castHeld.Add(Actions.Legacy(steer>0?Cmd.Right:Cmd.Left));
                if (sprint) castHeld.Add(Actions.Legacy(Cmd.Run));
                return;
            }
            var state = new GamepadState();
            if (tap==Cmd.EnterExit) state=state.WithButton(GamepadButton.North);
            if (tap==Cmd.Interact) state=state.WithButton(GamepadButton.DpadRight);
            if (tap==Cmd.Answer1 || tap==Cmd.Answer2) {
                // On foot the left shoulder opens the weapons, the right one this wheel.
                state=state.WithButton(Bike29Riding?GamepadButton.LeftShoulder:GamepadButton.RightShoulder);
                float angle=2*Mathf.PI*(tap==Cmd.Answer1?8.5f:9.5f)/(Pad16.Skills?13:12);
                state.rightStick=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            }
            if (sprint) state=state.WithButton(GamepadButton.RightShoulder);
            if (Bike29Riding) {
                state.rightTrigger=Mathf.Max(0,gas);
                state.leftTrigger=Mathf.Max(0,-gas);
                if (steer!=0) {
                    float dead=Pad16.Host.pad16Dead;
                    float stick=dead+(1-dead)*Mathf.Pow(Mathf.Abs(steer),1/Pad16.Host.pad16Curve);
                    var settings=InputSystem.settings;
                    state.leftStick.x=Mathf.Sign(steer)*Mathf.Lerp(settings.defaultDeadzoneMin,settings.defaultDeadzoneMax,stick);
                }
            } else if (gas!=0) state.leftStick=Vector2.up;
            if (Pad16.Host.pad16Southpaw) (state.leftStick,state.rightStick)=(state.rightStick,state.leftStick);
            InputSystem.QueueStateEvent(Bike29Pad,state);
        }

        IEnumerator Bike29Press(Cmd cmd)
        {
            Bike29Controls(tap:cmd);
            yield return null;
            Bike29Controls();
            for (int n=0;n<4;n++) yield return null;
        }

        IEnumerator Bike29Picture(string title,Transform t,Vector3 offset)
        {
            var eye=t.TransformPoint(offset);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(t.TransformPoint(0,.91f,0)-eye));
            yield return new WaitForEndOfFrame();
            var picture=CaptureView();
            bool ok=picture!=null;
            if (picture!=null) {
                float low=1,high=0;
                for (int x=5;x<picture.width;x+=18) for (int y=5;y<picture.height;y+=18) {
                    float v=picture.GetPixel(x,y).grayscale;
                    low=Mathf.Min(v,low); high=Mathf.Max(v,high);
                }
                ok=high-low>.035f;
                File.WriteAllBytes(Path.Combine(TestFolder,"bike29-"+title+".png"),picture.EncodeToPNG());
                Destroy(picture);
            }
            Bike29Check(ok,"picture "+title);
        }

        // Two games (pair.sh with -bike29Coop): each takes the one town bicycle in turn and the other
        // looks at what is drawn. The guest takes it from where the host left it.
        IEnumerator Bike29Coop()
        {
            Directory.CreateDirectory(TestFolder);
            if (!LaneNear(coop16Town,coop16Town+Vector2.up*30,out var lane,out float bearing)) { lane=coop16Town; bearing=0; }
            var dir=Direction(bearing);
            var side=new Vector2(-dir.y,dir.x);
            bool host=!coop16Client;
            Coop16OnRoad(coop16Town,host?9:17);
            Missions13StepOut();
            yield return Coop16Stage(1);
            if (host) {
                Bike29Park(lane,bearing);
                yield return Bike29CoopRide(2,side);
                Teleport(lane-dir*9,bearing);
                Missions13StepOut();
                yield return Bike29CoopWatch(5,"guest");
            } else {
                yield return Bike29CoopWatch(2,"host");
                yield return Bike29CoopRide(5,side);
            }
            yield return Coop16Stage(8);
            castHeld.Clear(); castTaps.Clear();
            yield return Coop16Wait(host?1:0);
        }

        IEnumerator Bike29CoopRide(int stage,Vector2 side)
        {
            yield return Coop16Stage(stage-1);
            player=lastPose=Bike29At+side;
            move10Live=false;
            yield return Coop16Wait(1);
            yield return Bike29Press(Cmd.EnterExit);
            Coop16Check(Bike29Riding,"bike: mounts in a game of two");
            var from=Bike29At;
            // Until it has moved: seconds of the clock are little game time when several games share the computer.
            float began=Time.time,wall=Time.realtimeSinceStartup;
            int frames=Time.frameCount;
            Bike29Controls(.6f);
            yield return Coop16Until(()=>!Bike29Riding || (Bike29At-from).magnitude>4,20);
            Bike29Controls(-1);
            yield return Coop16Until(()=>!Bike29Riding || Bike29Core.Speed<.3f,8);
            Bike29Controls();
            Coop16Check(Bike29Riding && (Bike29At-from).magnitude>3,"bike: rides and stops",
                $"{(Bike29At-from).magnitude:F1} m, game {Time.time-began:F1} s, clock {Time.realtimeSinceStartup-wall:F1} s, {Time.frameCount-frames} frames");
            yield return Coop16Stage(stage);
            yield return Coop16Stage(stage+1);
            yield return Bike29Press(Cmd.EnterExit);
            Coop16Check(!Bike29Riding && walking,"bike: gets off");
            yield return Coop16Stage(stage+2);
        }

        IEnumerator Bike29CoopWatch(int stage,string who)
        {
            var home=Bike29At;
            yield return Coop16Stage(stage);
            yield return Coop16Wait(1.5f);
            var g=coop16Guests[Coop16Other()];
            var cycle=g.Bike29Cycle;
            bool drawn=Bike29Peer(g) && cycle!=null && cycle.Bike29Root.gameObject.activeSelf && g.Bike29PoseFailures==0;
            float off=drawn?Vector2.Distance(new Vector2(cycle.Bike29Root.position.x,-cycle.Bike29Root.position.z),g.map):-1;
            Coop16Check(drawn && off<1 && (g.map-home).magnitude>3,$"bike: the {who}'s bicycle is drawn where they ride",
                $"off {off:F2} m, peer {Bike29Peer(g)} failures {g.Bike29PoseFailures}");
            float seat=drawn && g.rig!=null && g.rig.body.gameObject.activeSelf?
                Vector3.Distance(g.rig.pelvis.position,cycle.Bike29Root.TransformPoint(0,1.01f,-.34f)):-1;
            Coop16Check(seat>=0 && seat<.25f,$"bike: the {who} sits on it",$"pelvis {seat:F2} m from the saddle");
            Coop16Check(!Bike29Body.gameObject.activeSelf,$"bike: no second bicycle while the {who} rides");
            var left=g.map;
            if (drawn) yield return Bike29Picture("coop-"+who+"-rides",cycle.Bike29Root,new Vector3(3.1f,1.08f,0));
            yield return Coop16Stage(stage+1);
            yield return Coop16Stage(stage+2);
            yield return Coop16Wait(1.5f);
            bool stands=Bike29Body.gameObject.activeSelf && (cycle==null || !cycle.Bike29Root || !cycle.Bike29Root.gameObject.activeSelf);
            Coop16Check(stands && (Bike29At-left).magnitude<1,$"bike: it stands where the {who} left it",
                $"{(Bike29At-left).magnitude:F2} m");
            if (stands) yield return Bike29Picture("coop-"+who+"-left",Bike29Local.Bike29Root,new Vector3(3.1f,1.08f,0));
        }

        // Exercise accepted peer state without starting a socket or yielding to the session loop.
        void Bike29PeerChecks()
        {
            var old=coop16Guests[1];
            var here=player;
            var peer=new Coop16Guest{here=true,heard=true,flags=F16Triumph,map=Bike29Home+Vector2.right*150,heading=.7f};
            Bike29Check(Bike29Type==12 && !Bike29Peer(peer),"motorcycle type zero");
            peer.type=Bike29Type;
            coop16Guests[1]=peer;
            coop16On=coop16Client=true;
            try {
                player=Bike29Home;
                Bike29Update(0);
                // A final riding packet and a dismount can arrive in the same frame.
                peer.map+=Vector2.right;
                var packet=new Net16.Net16Writer(80);
                new Coop29Player{seat=1,stamp=1,flags=F16Walking}.Write(packet);
                Coop16HearPlayer(0,new Net16.Net16Reader().Set(packet.Data,0,packet.Length));
                Bike29Update(0);
                Bike29Check(Bike29At==Bike29Home+Vector2.right*151 && Bike29Bearing==.7f,"client retains last free ride near home");
                // The packet said on foot, with no vehicle. They get on again.
                peer.flags=F16Triumph;
                peer.type=Bike29Type;
                peer.map=here;
                peer.Bike29PoseFailures=1;
                Bike29ShowPeer(peer,true,Quaternion.identity,0);
                Bike29Check(peer.Bike29Cycle!=null && peer.Bike29PoseFailures==0,"remote pose retried");
                Bike29ShowPeer(peer,false,Quaternion.identity,0);
                peer.Bike29PoseFailures=2;
                Bike29Update(0);
                Bike29Check(Bike29Body.gameObject.activeSelf && Bike29At==here,"remote rider still has a bicycle");
                peer.flags=F16Walking;
                Bike29ShowPeer(peer,false,Quaternion.identity,0);
                Bike29Check(peer.Bike29PoseFailures==0,"new ride clears remote faults");
            } finally {
                if (peer.Bike29Cycle?.Bike29Root) Destroy(peer.Bike29Cycle.Bike29Root.gameObject);
                coop16On=coop16Client=false;
                coop16Guests[1]=old;
                player=here;
            }
        }

        void Bike29CheckpointChecks()
        {
            int k=Bike29Loan;
            var at=Bike29At;
            float turn=Bike29Bearing;
            var old=coop16Guests[1];
            var peer=new Coop16Guest{here=true,heard=true,flags=F16Triumph,type=Bike29Type,loan=k,map=at+Vector2.right*3,heading=turn};
            try {
                Bike29Retry(k,at,turn,1);
                Bike29Check(!Bike29Riding && walking && Bike29At==at,"companion leaves checkpoint bike to requester");
                coop16Guests[1]=peer;
                coop16On=coop16ServerOn=true;
                var actor=missions13Actors[k];
                Missions13Act(actor,k,0);
                Bike29Check(actor.at==peer.map && Coop16Read(1,out var who) && who.driving && who.car==k &&
                    who.vehicle==Bike29Type && who.map==peer.map,"dedicated guest actor and gate input");
                Bike29Retry(k,at,turn,1);
                Bike29Check(actor.at==at && !Bike29Riding,"server resets actor without mounting");
            } finally {
                coop16On=coop16ServerOn=false;
                coop16Guests[1]=old;
            }
            var w=new Net16.Net16Writer(64);
            w.Byte((int)A13.EventKind.PutPlayer);w.I32(Bike29Type);w.I32(k);w.I32(Coop16Me);
            w.F32(at.x);w.F32(at.y);w.F32(turn*Mathf.Rad2Deg);w.F32(0);w.Byte(0);w.U16(0);w.U16(0);
            Coop16HearEvent(new Net16.Net16Reader().Set(w.Data,0,w.Length));
            Bike29Check(Bike29Loan==k && player==at,"retry event mounts designated rider");
        }

        IEnumerator Bike29Run()
        {
            for (int i=0;i<30;i++) yield return null;
            Bike29Check(Bike29Local!=null && Bike29Body.GetComponent<LODGroup>().lodCount==3,"prefab and LOD group");
            if (Bike29Local==null) yield break;
            Bike29Measure();
            move10Known=true;move10On=true;
            triumphScripted=true;
            bool clear=false;
            Vector2 road=default,dir=default;
            yield return TriumphRoad((ok,a,f)=>{clear=ok;road=a;dir=f;});
            Bike29Check(clear,"clear 70 m road");
            if (clear) {
                Missions13StepOut();
                Bike29PeerChecks();
                float bearing=Heading(dir);
                Bike29Park(road+dir*9,bearing);
                player=lastPose=Bike29At+new Vector2(-dir.y,dir.x);
                move10Live=false;
                yield return null;
                yield return Bike29Press(Cmd.EnterExit);
                Bike29Check(Bike29Riding && walking && !TriumphRiding && missions13LoanActor<0,"one tap mounts only bicycle");
                if (Bike29Riding) {
                    player-=dir*3;
                    Bike29Update(0);
                    Bike29Input(0,0,0);
                    Bike29Check(Bike29Riding && player==Bike29At,"hitch keeps rider");
                    Bike29Controls(tap:Cmd.EnterExit);
                    up14=true;Bike29Update(0);up14=false;
                    Bike29Check(Bike29Riding,"phone blocks dismount");
                    window16=true;Bike29Update(0);window16=false;
                    Bike29Check(Bike29Riding,"window blocks dismount");
                    Bike29Controls();
                    var from=Bike29At;
                    float began=Time.fixedTime,to20=-1,top=0;
                    Bike29Controls(1,0,true);
                    for (int i=0;i<600 && Bike29Riding && (Bike29At-from).magnitude<44;i++) {
                        yield return null;
                        float v=Bike29Core.Speed*3.6f;
                        if (v>=20 && to20<0) to20=Time.fixedTime-began;
                        top=Mathf.Max(v,top);
                        if (i==95) {
                            yield return Bike29Picture("side",Bike29Local.Bike29Root,new Vector3(3.1f,1.08f,0));
                            yield return null;
                            yield return Bike29Picture("behind",Bike29Local.Bike29Root,new Vector3(0,1.36f,-3.3f));
                            yield return null;
                            yield return Bike29Picture("front",Bike29Local.Bike29Root,new Vector3(.4f,1.2f,3.2f));
                        }
                    }
                    Bike29Check(Bike29Riding && to20>0 && to20<8,$"0 to 20 km/h {to20:F2} s");
                    Bike29Check(top>=26 && top<=36,$"road sprint over 44 m {top:F2} km/h");
                    Bike29Controls();
                    float phase=Bike29Core.Crank;
                    for (int i=0;i<14;i++) yield return null;
                    Bike29Check(Bike29Core.Speed>3 && Bike29Core.Crank-phase<1.5f,"coast");
                    var brake=Bike29At;
                    Bike29Controls(-1);
                    for (int i=0;i<220 && Bike29Riding && Bike29Core.Speed>.4f;i++) yield return null;
                    Bike29Controls();
                    float stop=(Bike29At-brake).magnitude;
                    Bike29Check(Bike29Riding && Bike29Core.Speed<.6f && stop>.5f && stop<15,$"braking {stop:F2} m");
                    yield return Bike29Press(Cmd.EnterExit);
                    Bike29Check(walking && !Bike29Riding,"dismount");
                    if (!Bike29Riding) yield return Bike29Press(Cmd.EnterExit);
                    var wall=road+dir*29;
                    float y=data.Height(wall);
                    m10Block=new Solid8Shape{source=Solid8Source.Rail,c=wall,axis=new Vector2(-dir.y,dir.x),
                        hx=4,hz=.05f,y0=y-1,y1=y+2,walk=.24f};
                    m10HasBlock=true;
                    Bike29SetCore(road+dir*10,bearing);
                    player=lastPose=Bike29At;
                    Bike29Controls(1,0,true);
                    for (int i=0;i<350 && Bike29Riding;i++) yield return null;
                    Bike29Controls();
                    m10HasBlock=false;
                    float gap=Vector2.Dot(wall-Bike29At,dir);
                    Bike29Check(Bike29Down && walking && gap>.65f && gap<1.5f,$"wall and tumble gap {gap:F2} m");
                    for (int i=0;i<450 && Move10Limp;i++) yield return null;
                }
            }
            triumphScripted=false;
            // A ride takes six minutes of game time: -bike29PadOnly repeats the controller's alone.
            if (!Valley.Has("-bike29PadOnly")) yield return Bike29MissionRun();
            var host=Pad16.Host;
            host.pad16ProbeStarted=true;
            host.pad16Probe=true;
            host.pad16Virtual=Bike29Pad=InputSystem.AddDevice<Gamepad>();
            yield return Bike29MissionRun();
        }

        // The trail's centre line from Snell Street to Hadley, from the source map: the game's
        // road table holds only roads for cars. The mission's gates lie on this line.
        static readonly Vector2[] Bike29Trail = {
            new(-1138.1f,2670.3f), new(-1239.4f,2924.1f), new(-1269.4f,2995.3f), new(-1290.2f,3032.2f),
            new(-1315.4f,3069.0f), new(-1462.1f,3274.4f), new(-1630.5f,3505.1f), new(-1694.8f,3590.7f),
            new(-1740.6f,3642.8f), new(-1782.9f,3677.0f), new(-1826.1f,3706.5f), new(-1872.0f,3732.3f),
            new(-1920.5f,3755.3f), new(-1953.9f,3766.9f), new(-2544.6f,3947.0f), new(-2989.3f,4083.5f)
        };

        // What the ride ended on: how the bicycle fell, and every solid thing around that place.
        void Bike29Fell()
        {
            var ahead=Bike29At+Direction(Bike29Bearing)*.8f;
            float ground=data.Height(ahead)+town.WalkLift(ahead);
            bool person=false;
            FolkWalkBlocked(Bike29At,ahead,ref person);
            TriumphGather(ahead);
            Debug.Log($"AMHERST bike29 fell {Bike29Core.Down} at {Bike29At} heading {Bike29Bearing*Mathf.Rad2Deg:F1} "+
                $"ground {ground:F2} person {person} clearance {TriumphClearance(ahead,ground,out _):F2}");
            for (int i=0;i<m10Count;i++) {
                var shape=m10Near[i];
                float d=shape.Distance(ahead,out _);
                if (d<1.5f && !shape.dead) Debug.Log($"AMHERST bike29 near {shape.source} at {shape.c} {d:F2} m "+
                    $"from {shape.y0-ground:F2} to {shape.y1-ground:F2} m over the ground");
            }
        }

        IEnumerator Bike29MissionRun()
        {
            bool pad=Bike29Pad!=null;
            string mode=pad?"controller":"keyboard";
            var e=missions13;
            if (e.State!=A13.State.Idle) { e.Quit(); Missions13Drain(); }
            int id=missions13Book.Find("railtrail");
            int before=e.Times[id];
            missions13Day+=2;
            Valley.RequestHour(9,true);
            ChangeWeather(0);
            Vector2 flag=missions13Starts[id];
            float face=Heading(Bike29Home-flag);
            Teleport(flag-Direction(face)*14,face);
            Missions13StepOut();
            player=lastPose=flag+Direction(face)*1.4f;
            heading=bodyAngle=yaw=face;
            move10Live=false;
            for (int i=0;i<100;i++) yield return null;
            if (missions13Offer>=0 && missions13Offer!=id) yield return Bike29Press(Cmd.Answer2);
            if (missions13Offer!=id) yield return Bike29Press(Cmd.Interact);
            if (missions13Offer==id) yield return Bike29Press(Cmd.Answer1);
            bool started=e.State==A13.State.Running && e.Now.Index==id && Bike29Actor>=0;
            if (!started) Debug.Log($"PROBE NOTE bike29 {mode} offer {missions13Offer} wanted {id} state {e.State} actor {Bike29Actor} "+
                $"away {(player-flag).magnitude:F1} m walking {walking} riding {Bike29Riding} stars {street13Stars}");
            Bike29Check(started,mode+" accepted railtrail");
            if (!started) yield break;
            for (int i=0;i<320 && (player-Bike29At).magnitude>1.1f;i++) {
                Bike29Controls(1);
                yield return null;
            }
            yield return Bike29Press(Cmd.EnterExit);
            Bike29Check(Bike29Riding && Bike29Loan>=0,mode+" took the start bicycle");
            if (!Bike29Riding) yield break;
            for (int i=0;i<1800 && e.State==A13.State.Running && e.StepIndex<2;i++) yield return null;

            if (!pad && Bike29Loan>=0 && e.StepIndex==2) {
                Bike29CheckpointChecks();
                yield return Bike29Press(Cmd.EnterExit);
                for (int i=0;i<700 && e.State==A13.State.Running;i++) yield return null;
                Bike29Check(e.State==A13.State.Stopped,"ten seconds away fails railtrail");
                yield return Bike29Press(Cmd.Answer1);
                Bike29Check(e.State==A13.State.Running && e.StepIndex==2 && Bike29Loan>=0,"retry resumes railtrail mounted");
                if (!Bike29Riding) yield break;
                Bike29Core.Crank=float.NaN;
                Bike29Fixed();
                Bike29Check(Bike29Riding && Bike29Loan>=0 && float.IsFinite(Bike29Core.Crank) &&
                    Bike29Core.Down==Fall.None && e.Can.Contains("bicycle"),"bad mission frame recovers upright");
            }

            var end=missions13Book.Places[missions13Book.FindPlace("trail_end")];
            var goal=new Vector2(end.X,end.Y);
            yield return Blur131RideTrail(goal,mode);
            if (e.StepIndex==4) {
                int giver=e.Now.Steps[4].Need[0].Actor;
                Bike29Check(Missions13Listener()==giver && Vector2.Distance(missions13Actors[giver].at,goal)<3,
                    mode+" Rufus in reach at Hadley");
                yield return Bike29Press(Cmd.Interact);
            }
            for (int i=0;i<900 && e.State==A13.State.Running;i++) yield return null;
            Bike29Check(e.State==A13.State.Idle && e.Times[id]==before+1 && missions13LastDone==id,
                $"{mode} railtrail complete {e.Last.Seconds:F1} s");
        }

        IEnumerator Blur131RideTrail(Vector2 goal,string solo=null)
        {
            var e=missions13;
            var line=Bike29Trail;
            // The way here can leave our own car on the trail. Stand it aside, as a player would.
            var clear=(line[0]-Bike29Home).normalized;clear=new Vector2(-clear.y,clear.x);
            float beside=Vector2.Dot(parked-Bike29Home,clear);
            if ((parked-Bike29At).sqrMagnitude<900 && Mathf.Abs(beside)<8) parked+=clear*((beside<0?-9:9)-beside);
            // A retry can start halfway along a long straight.
            int next=0;
            float nearest=float.PositiveInfinity;
            for (int i=0;i<line.Length;i++) {
                var a=i==0?Bike29Home:line[i-1];
                var edge=line[i]-a;
                var offset=Bike29At-a;
                float gap=(offset-edge*Mathf.Clamp01(Vector2.Dot(offset,edge)/edge.sqrMagnitude)).sqrMagnitude;
                if (gap<nearest) { nearest=gap; next=i; }
            }
            float pulses=0,metresRidden=0,drift=0;
            bool west=false;
            float until=Time.realtimeSinceStartup+1500;
            for (int i=0;Time.realtimeSinceStartup<until && e.State==A13.State.Running && Bike29Loan>=0;i++) {
                var p=Bike29At;
                var start=next==0?Bike29Home:line[next-1];
                var d=line[next]-start;
                float along=Vector2.Dot(p-start,d.normalized);
                if (along>d.magnitude-2 && next+1<line.Length) {
                    start=line[next++];d=line[next]-start;along=0;
                }
                float reach=along+10;
                var aim=start+d.normalized*Mathf.Min(d.magnitude,reach);
                if (reach>d.magnitude && next+1<line.Length)
                    aim+=(line[next+1]-line[next]).normalized*(reach-d.magnitude);
                float left=(p-goal).magnitude;
                if (left<18) aim=goal;
                // Metres right of the line. Aiming ahead alone let a cross slope carry the ride
                // off the paving and into the trees beside it.
                float off=left<18? 0 : Vector2.Dot(p-start,new Vector2(-d.y,d.x).normalized);
                drift=Mathf.Clamp(drift+.03f*off*Time.deltaTime,-.3f,.3f);
                var b=Bike29Core;
                float way=Mathf.Clamp(1.1f*Angle(b.Heading,Heading(aim-p))-.3f*b.TurnRate-.08f*off-drift,-1,1);
                // Full flicks of one frame for the stick as for the keys. Small stick values alone
                // left the ride weaving up to 8 m off the trail.
                pulses+=way;way=Mathf.Round(pulses);pulses-=way;
                bool push=b.Stamina>.1f && b.U<6.7f && left>20;
                if (e.StepIndex==3) west=true;
                if (e.StepIndex==4 && left<3.4f && b.Speed<.6f) break;
                Bike29Controls(left<b.U*b.U/7+2 ? (b.Speed>.45f?-1:0) : 1,way,push);
                if (i%100==0 || i<400 && i%10==0) Debug.Log($"AMHERST bike29 trail {p} off {off:F2} m "+
                    $"speed {b.Speed:F2} lean {b.Lean*Mathf.Rad2Deg:F1} way {way:F2} V {b.V:F2} turn {b.TurnRate:F2} ground {b.Place.Y:F2} {b.Down}");
                yield return null;
                metresRidden+=(Bike29At-p).magnitude;
            }
            if (!Bike29Riding) Bike29Fell();
            Bike29Controls();
            if (solo!=null) Bike29Check(west && e.StepIndex==4 && metresRidden>2400,
                $"{solo} six gates {metresRidden:F1} m step {e.StepIndex} at {player} {e.Why}");
            if (e.StepIndex==4 && Bike29Riding && Bike29Core.Speed<1.5f) yield return Bike29Press(Cmd.EnterExit);
        }
    }
}
#endif
