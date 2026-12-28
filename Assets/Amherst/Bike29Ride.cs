using System;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly int Bike29Type = Activities.Book.Vehicle("bicycle");
        GameObject Bike29Prefab;
        Bike29Model Bike29Local;
        Rigidbody Bike29Body;
        Bike Bike29Core;
        bool Bike29Riding, Bike29Claim, Bike29View, Bike29Down, Bike29Prompt, Bike29Spent;
        float Bike29Gas, Bike29Way, Bike29FrontAngle, Bike29RearAngle, Bike29Click, Bike29Bell, Bike29Hit;
        bool Bike29Sprint, Bike29RearBrake;
        int Bike29Actor = -1;
        Vector2 Bike29Home, Bike29At;
        float Bike29Bearing, Bike29StartYaw;
        float Bike29Effort => Bike29Sprint && Bike29Gas>0 ? Mathf.Clamp01(Bike29Core.Stamina/.15f) : 0;
        int Bike29Loan => Bike29Riding ? Bike29Actor : -1;

        bool Bike29Live => !coop16Menu && !up14 && !window16;
        int Bike29FaultFrame=-1;
        double Bike29RecoveredUntil;

        void Bike29Fault(Exception e)
        {
            // Rebuild from the last validated pose. Reset alone retains crank and stamina.
            if (Bike29Body && Bike29FaultFrame==Time.frameCount) return;
            if (Bike29Body && Coop16Now>=Bike29RecoveredUntil) {
                Bike29FaultFrame=Time.frameCount;
                Bike29RecoveredUntil=Coop16Now+2;
                try {
                    Bike29Core=null;
                    Bike29FrontAngle=Bike29RearAngle=Bike29Gas=Bike29Way=0;
                    Bike29Park(Bike29At,Bike29Bearing);
                    if (Bike29Riding) {
                        Bike29Body.gameObject.SetActive(true);
                        Bike29SetCore(Bike29At,Bike29Bearing);
                        player=lastPose=Bike29At;
                    }
                    Debug.LogWarning("AMHERST bicycle reset "+e.Message);
                    return;
                } catch (Exception retry) {
                    // The ground or rig may still be unavailable this frame. Try parked next frame.
                    if (Bike29Riding) Bike29Leave();
                    Bike29Park(Bike29At,Bike29Bearing);
                    Debug.LogWarning("AMHERST bicycle parked "+retry.Message);
                    return;
                }
            }
            if (Bike29Riding) Bike29Leave();
            if (Bike29Local?.Bike29Root) Bike29Local.Bike29Root.gameObject.SetActive(false);
            Bike29Local = null;
            Bike29Prefab = null;
            missions13?.Can.Remove("bicycle");
            Valley.Disable("bike29",e.Message);
        }

        void Bike29Start()
        {
            try {
                var start = missions13Book.Places[missions13Book.FindPlace("trail_start")];
                var first = missions13Book.Places[missions13Book.FindPlace("gate_1")];
                Bike29Home = new Vector2(start.X,start.Y);
                Bike29StartYaw = Heading(new Vector2(first.X,first.Y)-Bike29Home);
                Bike29At = Bike29Home;
                Bike29Bearing = Bike29StartYaw;
                if (coop16ServerOn) return;
                Bike29Prefab = Resources.Load<GameObject>("Bike29/TownBike");
                if (!Bike29Prefab) throw new InvalidOperationException("Build the town bicycle prefab with Bike29Build.Bike29Batch");
                Bike29Local = new Bike29Model(Bike29Prefab,transform);
                var go = Bike29Local.Bike29Root.gameObject;
                go.SetActive(false);
                Bike29Body = go.AddComponent<Rigidbody>();
                Bike29Body.isKinematic = true;
                Bike29Body.useGravity = false;
                Bike29Body.interpolation = RigidbodyInterpolation.Interpolate;
            } catch (Exception e) { Bike29Fault(e); }
        }

        void Bike29Park(Vector2 at, float bearing)
        {
            Bike29At = at;
            Bike29Bearing = bearing;
            Bike29Down = false;
            if (Bike29Body && Bike29Body.gameObject.activeSelf) Bike29Body.gameObject.SetActive(false);
        }

        void Bike29SetCore(Vector2 at, float bearing)
        {
            Bike29Core ??= new Bike(VehicleTables.BikeTown,new TriumphGround { game=this },at.x,-at.y,bearing);
            var b = Bike29Core;
            float off = b.T.Wheelbase*(.5f-b.T.Front);
            b.X = at.x-Mathf.Sin(bearing)*off;
            b.Z = -at.y-Mathf.Cos(bearing)*off;
            b.Heading = bearing;
            b.Reset();
            Bike29At = at;
            Bike29Bearing = bearing;
            var p = b.Place;
            Bike29Body.position = new Vector3(p.X,p.Y,p.Z);
            Bike29Body.rotation = Quaternion.Euler(-b.Pitch*Mathf.Rad2Deg,bearing*Mathf.Rad2Deg,0);
        }

        void Bike29Mount()
        {
            Bike29Body.gameObject.SetActive(true);
            Bike29SetCore(Bike29At,Bike29Bearing);
            Bike29Riding = true;
            Bike29View = onFootView;
            onFootView = inspecting = cruise = move10Live = false;
            Bike29Down = false;
            pace = runWeight = gaze = pitch = speed = 0;
            player = lastPose = Bike29At;
            heading = bodyAngle = Bike29Bearing;
            Tell(Pad16Hints.Either("{Forward} Pedal   {ReverseDrop} Brake   {Run} Sprint   {Interact} Bell   {EnterExit} Get off",
                "{Gas} Pedal   {Brake} Brake   {Tune} Sprint   {Horn} Bell   {Dismount} Get off"),5);
        }

        void Bike29Leave()
        {
            Coop29ParkMount(1,Bike29At,Bike29Bearing);
            Bike29Prompt = Bike29Riding = Bike29Sprint = Bike29RearBrake = false;
            Bike29Gas = Bike29Way = 0;
            onFootView = Bike29View;
            move10Live = false;
            ReleaseCamera();
        }

        void Bike29Off(bool fall,bool jump70=false)
        {
            float carry70=Bike29Core.Speed;
            var f = Direction(Bike29Bearing);
            var r = new Vector2(-f.y,f.x);
            var spot = Bike29At;
            Span<Vector2> options = stackalloc Vector2[]{-r*.85f,r*.85f,-r*1.35f,r*1.35f,-f*1.4f,f*1.4f};
            foreach (var delta in options) {
                var q = Bike29At+delta;
                if (TriumphStandable(q,.3f) && Mathf.Abs(Move10Base(q)-Move10Base(Bike29At))<.52f) { spot=q; break; }
            }
            if (!fall && spot==Bike29At) { Tell("Find room to step off"); return; }
            Bike29Leave();
            player = lastPose = spot;
            heading = bodyAngle = yaw = Bike29Bearing;
            speed = pace = runWeight = 0;
            Bike29Down = fall;
            Bike29Body.gameObject.SetActive(false);
            if (!fall) return;
            onFootView = false;
            if(jump70){BailKnock70(new Vector3(f.x,0,-f.y)*carry70,Vector2.Dot(spot-Bike29At,r)>0?1:-1);return;}
            if (Move10On) {
                Move10Begin();
                Move10Knock(new Vector3(f.x,.42f,-f.y)*1.35f,default,default,"bike");
            }
            Tell("A tumble. Walk back to pick up the bicycle.",3);
        }

        bool Bike29Nearby()
        {
            if (!walking || rooms19Room!=null || aboard14 || Coop16Riding || TriumphRiding ||
                Board18Busy || Move10Busy || Move10Limp || Swim21Swimming || BoltwoodBelow ||
                (player-Bike29At).sqrMagnitude>4) return false;
            float d = (player-Bike29At).magnitude;
            if (triumphPlaced && (player-TriumphBikeMap).magnitude<d) return false;
            return TriumphGap(player,parked,Direction(parkedHeading),2,4.4f) >= d-.5f;
        }

        // Called before the car sees EnterExit. The mission actor and the free bike
        // are the same object, including after leaving the mission at Hadley.
        void Bike29Update(float dt)
        {
            Bike29Claim = false;
            if (Bike29Local==null || Bike29FaultFrame==Time.frameCount) return;
            try {
                if (Bike29Riding && (!walking || aboard14 || Coop16Riding)) {
                    Bike29Leave();
                    Bike29Park(Bike29At,Bike29Bearing);
                }
                if (Bike29Actor>=0 && (Bike29Actor>=missions13.CastCount || !missions13Actors[Bike29Actor].here ||
                    missions13Actors[Bike29Actor].model!="bicycle")) Bike29Actor=-1;
                if (Bike29Elsewhere()) return;
                if (Coop29Remote(1) && Bike29Actor<0) {
                    if (Bike29Body.gameObject.activeSelf) Bike29Body.gameObject.SetActive(false);
                    return;
                }
                if (!Bike29Riding) {
                    if (Bike29Actor>=0 && coop16Client) {
                        var a = missions13Actors[Bike29Actor];
                        if ((a.at-Bike29At).sqrMagnitude>.0004f || Mathf.Abs(Angle(Bike29Bearing,a.facing))>.01f) Bike29Park(a.at,a.facing);
                    }
                    bool loaded = town.Tile(Bike29At)!=null;
                    if (loaded && !Bike29Body.gameObject.activeSelf) {
                        Bike29Body.gameObject.SetActive(true);
                        Bike29SetCore(Bike29At,Bike29Bearing);
                        if (Bike29Down) {
                            Bike29Body.position += Vector3.up*.23f;
                            Bike29Body.rotation *= Quaternion.Euler(0,0,81);
                        }
                        Bike29Local.Bike29Pose(-12,Bike29FrontAngle,Bike29RearAngle,Bike29Core.Crank*Mathf.Rad2Deg,!Bike29Down);
                    } else if (!loaded) {
                        if (Bike29Body.gameObject.activeSelf) Bike29Body.gameObject.SetActive(false);
                        Bike29Prompt=false;
                        return;
                    }
                    if (Bike29Core!=null) Bike29Core.Stamina = Mathf.Min(1,Bike29Core.Stamina+dt*.014f);
                    bool near = Bike29Live && Bike29Nearby();
                    if (near && !Bike29Prompt)
                        Tell(Pad16Hints.Either("{EnterExit}","{Board}")+
                             (Bike29Down ? "   Pick up and ride" : "   Ride town bicycle"),3);
                    Bike29Prompt = near;
                    if (!near || !I1Tap(Cmd.EnterExit)) return;
                    Bike29Claim = true;
                    if (coop16On && Bike29Actor<0) Coop29RequestMount(1,Bike29At,Bike29Bearing);
                    else Bike29Mount();
                } else if (Bike29Core.Down!=Fall.None) {
                    Bike29Off(true);
                } else if (Bike29Live && I1Tap(Cmd.EnterExit)) {
                    Bike29Claim = true;
                    if (Bike29Core.Speed>BailSpeed70) Bike29Off(true,true);
                    else Bike29Off(false);
                }
            } catch (Exception e) { Bike29Fault(e); }
        }

        void Bike29Input(float gas, float way, float dt)
        {
            try {
                var b = Bike29Core;
                player = Bike29At;
                heading = bodyAngle = Bike29Bearing;
                pace = runWeight = 0;
                move10Live = false;
                bool live = Bike29Live;
                Bike29Gas = live ? gas : 0;
                Bike29Way = live ? way : 0;
                Bike29RearBrake = live && I1Held(Cmd.JumpBrake);
                Bike29Sprint = live && (I1Held(Cmd.Run) || I1Held(Cmd.RunAlt));
                if (b.Stamina<.12f && !Bike29Spent) { Bike29Spent=true; Tell("Out of breath. Coast for a moment."); }
                if (b.Stamina>.4f && Bike29Spent) { Bike29Spent=false; Tell("Caught your breath",2); }
                Bike29Click -= dt;
                Bike29Bell -= dt;
                if (live && I1Tap(Cmd.Interact) && Bike29Bell<=0 && missions13Near<0 && Missions13Listener()<0) {
                    Bike29Bell=.45f;
                    townAudio?.Bike29Sound(Bike29Body.position+Vector3.up,true);
                    if (folkReady && Rag10On) Rag10Threat(player,Direction(Bike29Bearing),b.Speed,9,1.25f);
                }
                if (Bike29Click<=0 && b.U>1 && b.Throttle<.02f && b.Braking<.02f) {
                    Bike29Click=1.7f;
                    townAudio?.Bike29Sound(Bike29Body.position,false);
                }
            } catch (Exception e) { Bike29Fault(e); }
        }

        static float Bike29Pedal(float gas, bool sprint, float speed)
        {
            if (gas<=0) return gas;
            // A town gear. The rider eases off at high cadence.
            return gas*(1-(sprint?.56f:.21f)*Mathf.Clamp01((speed-(sprint?5:3))/3));
        }

        void Bike29Fixed()
        {
            if (!Bike29Riding || !walking || World16Frozen || page!=0 && !Coop16Runs) return;
            try {
                var b = Bike29Core;
                if (b.Down!=Fall.None) return;
                b.Wet = rain;
                int steps = Mathf.Max(1,Mathf.CeilToInt(Time.fixedDeltaTime/Bike.Dt));
                float dt = Time.fixedDeltaTime/steps;
                TriumphGather(Bike29At);
                for (int i=0; i<steps; i++) {
                    float x=b.X,z=b.Z,h=b.Heading;
                    b.Step(Bike29Pedal(Bike29Gas,Bike29Sprint,b.U),Bike29Way,Bike29RearBrake,Bike29Sprint,dt);
                    var p = b.Place;
                    if (!float.IsFinite(p.X+p.Y+p.Z+b.Lean+b.Pitch+b.Heading+b.Crank))
                        throw new InvalidOperationException("Invalid bicycle pose");
                    var to = new Vector2(p.X,-p.Z);
                    bool person = false;
                    if (On(Valley.Sys.Folk)) {
                        float nose = b.U>=0 ? .64f : -.64f;
                        FolkWalkBlocked(Bike29At+Direction(h)*nose,to+Direction(b.Heading)*nose,ref person);
                    }
                    if (person || TriumphHits(Bike29At,h,to,b.Heading,out _)) {
                        float impact = b.Speed;
                        b.X=x; b.Z=z; b.Heading=h;
                        b.Reset();
                        Bike29Hit = Mathf.Max(Bike29Hit,impact);
                        if (impact>TriumphCrash) b.Drop(Fall.Kerb);
                        break;
                    }
                    Bike29FrontAngle = (Bike29FrontAngle+b.Wheels[0].Omega*dt*Mathf.Rad2Deg)%360;
                    Bike29RearAngle = (Bike29RearAngle+b.Wheels[1].Omega*dt*Mathf.Rad2Deg)%360;
                    Bike29At = to;
                    Bike29Bearing = b.Heading;
                    if (b.Down!=Fall.None) break;
                }
                var at = b.Place;
                Bike29Body.MovePosition(new Vector3(at.X,at.Y,at.Z));
                Bike29Body.MoveRotation(Quaternion.Euler(-b.Pitch*Mathf.Rad2Deg,b.Heading*Mathf.Rad2Deg,-b.Lean*Mathf.Rad2Deg));
            } catch (Exception e) { Bike29Fault(e); }
        }
    }

    public sealed partial class TownAudio
    {
        internal void Bike29Sound(Vector3 at,bool bell)
        {
            Play23(bell ? "door/shop_bell" : "bike/freewheel",at,0,bell ? -2 : -4,pitch:bell ? 1.6f : 1);
        }
    }
}
