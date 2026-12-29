using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;
using A13=Amherst.Activities;

namespace Amherst
{
    // Somebody at the wheel of every moving car. The fleet draws the cars without objects (Fleet.cs),
    // so the people are a pool of their own, put on each car's pose after traffic has moved. Near:
    // whole figures of the town's people, posed once. Farther: one still mesh of head, body and arms.
    // Beyond that nothing. Who sits there follows from the car's number alone, so guests see the same.
    public sealed partial class Homecoming
    {
        const float Near23=25,NearSlack23=2,Far23=50,Lift23=.09f;
        const int Full23=6,Twins23=2,Simple23=64,Rides23=80,Types23=Cars18.Count;
        enum Seat23 { Driver,Passenger,Back }
        enum Tuck23 { None,Foot,Knee,Elbow,Shoulder }
        Tuck23[] tuck23;

        // One moving car as far as its people care.
        struct Ride23 { public int key,type;public Vector3 at;public Quaternion turn;public float speed,away;public bool police,driverOut; }
        readonly Ride23[] rides23=new Ride23[Rides23];
        // A place somebody sits, within sight.
        struct Sitter23 { public int ride,key,rig,look;public Seat23 seat;public float away;public bool full; }
        readonly Sitter23[] sitters23=new Sitter23[Rides23*3];
        int rideCount23,sitterCount23;

        sealed class Figure23 {
            public Transform root;
            public CastRig rig;
            public int body,key=-1,type;
            public Seat23 seat;
            public Quaternion head,upper,lower,wrist;   // head as posed, in the car; the right arm's own turns
            public float look;
        }
        sealed class Still23 { public Transform root;public MeshFilter filter;public MeshRenderer renderer;public int rig=-1,look=-1,seat=-1; }
        // What a car has been doing, for the head and the hand.
        struct Mind23 { public int key,seen;public Vector3 forward;public float turning,wave;public bool waiting; }

        Transform root23;
        readonly Figure23[] figures23=new Figure23[Full23];
        readonly List<Figure23> spare23=new List<Figure23>(40);
        readonly Still23[] stills23=new Still23[Simple23];
        readonly Mind23[] minds23=new Mind23[128];
        Mesh[] meshes23;                     // body*2+(passenger?1:0), around the hips
        Material[][] dress23,wear23;         // body*Outfits+look, one entry per submesh: whole figure, still mesh
        float[] above23;                     // crown of the head over the hips as seated, at full size, measured
        int built23,frame23;
        Vector3[][] heads23;                 // per body: the outline of the head, in the head bone
        Vector2[] fit23;bool[] fitted23;     // (type*3+seat)*bodies+body: slid forward, sunk
        int fitting23=-1;                    // the one being posed now
        Figure23 trial23;Seat23 trialSeat23;int trialType23,trialTurn23;   // a fit under way, a turn a frame
#if AMHERST_TESTS
        bool driving23;                      // loaded: what follows counts driving frames
        int fits23,turns23,reads23,loadReads23;
        double fitWorst23,takeWorst23,readWorst23,loadWorst23,loadAll23;
        static double Drivers23Ms(long from)=>(System.Diagnostics.Stopwatch.GetTimestamp()-from)*1000.0/System.Diagnostics.Stopwatch.Frequency;
#endif
        const int Looks23=People20Rig.Outfits;

        void Drivers23Tick(float dt){
            if(root23==null||built23<Police28Bodies||coop16ServerOn)return;
            frame23++;
            Drivers23Cars();
            Drivers23Sitters();
            Drivers23Place(dt);
        }
        // While the game loads: the people, and every car's shape. No driving frame reads a mesh.
        void Drivers23Start(){
            if(!folk9On||people20==null||coop16ServerOn||root23!=null)return;
            for(int type=0;type<Types23;type++)Drivers23Read(type);
            for(;built23<Police28Bodies;built23++)Drivers23Build(built23);
#if AMHERST_TESTS
            driving23=true;
#endif
        }
        void Drivers23Dispose(){
            if(root23)Destroy(root23.gameObject);
            if(meshes23!=null)foreach(var m in meshes23)if(m)Destroy(m);
            root23=null;meshes23=null;built23=0;spare23.Clear();trial23=null;
            System.Array.Clear(shapes23,0,shapes23.Length);
            System.Array.Clear(figures23,0,figures23.Length);
        }

        // ------------------------------------------------------------ where one sits
        // THE seat pose: everything that puts a person into a car asks here. Hips in the car's own
        // space (x right, y up from the road, z ahead) and the size that keeps the head under the roof.
        // Slouch: how far this body has to slide forward and down in this seat to have its head free.
        // Found on the car's own shape when the first such figure is posed (Drivers23Pose).
        bool Drivers23Seat(int type,Seat23 seat,int body,out Vector3 hips,out float size){
            var c=Cars18.Body(type);
            hips=seat==Seat23.Driver?c.Seat:Cars18.V(c.passenger);
            hips+=new Vector3(0,.13f,-.04f);
            if(seat==Seat23.Driver&&body<folk9Bodies)hips+=Stature27.SeatShift(Stature27.Of(folk9Prefabs[body].name)); // officers keep their size
            if(seat==Seat23.Back){
                hips+=new Vector3(-.02f,0,-.82f);
                // Cabs have no second row.
                if(type==Cars18.Van||type==Cars18.BoxTruck||type==Cars18.Ambulance||type==Cars18.Pickup||type==Cars18.Muscle){size=0;return false;}
            }
            // Leave room for the outside shoulder and the Vetta's rear pillar.
            if(type==Rally21.Vetta&&seat==Seat23.Back){hips.x=Mathf.MoveTowards(hips.x,0,.065f);hips.z+=.055f;}
            if(type==Rally21.Quabbin&&seat==Seat23.Passenger)hips.x=Mathf.MoveTowards(hips.x,0,.05f);
            float room=c.roofInside-Lift23,tall=above23[body];
            size=Mathf.Clamp((room-hips.y+.07f)/tall,.82f,.93f);
            hips.y-=Mathf.Max(0,hips.y+tall*size-room);
            int slot=(type*3+(int)seat)*Police28Bodies+body;
            var slouch=fitted23[slot]||slot==fitting23?fit23[slot]:Vector2.zero;
            // Never through the floor.
            hips=new Vector3(hips.x,Mathf.Max(hips.y-slouch.y,Mathf.Min(hips.y,c.floor+.05f)),hips.z+slouch.x);
            return true;
        }
        // THE car pose of a lane car, as SubmitCars draws it.
        void Drivers23CarPose(Neighbor car,out Vector3 at,out Quaternion turn){
            if(car.crash8!=0){var m=Crash8Pose(car);at=m.GetColumn(3);turn=m.rotation;return;}
            at=data.spans.Position(car.lane,car.deck,.012f);turn=data.spans.Rotation(car.lane,Heading(car.Facing),car.deck);
        }

        // True while this car's driver is out of it: after a crash (Life21Crash.cs) or on a delivery (Routine22Routes.cs).
        static bool DriverOut23(Neighbor car)=>car.away23!=0&&car.away23==car.uid;
        // The driver gets out, in the body and clothes that sat at the wheel.
        void Drivers23StepOut(Neighbor car,Folk f){
            car.away23=car.uid;
            if(!folk9On||f==null)return;
            FolkChangeBody(f,Drivers23Rig(car.uid,Seat23.Driver));f.look=Mathf.Min(Drivers23Look(car.uid,Seat23.Driver,false),FolkLooks.PerRig-1);
        }

        // ------------------------------------------------------------ which cars move
        void Drivers23Add(int key,int type,Vector3 at,Quaternion turn,float speed,Vector3 eye,bool police=false,bool driverOut=false){
            float away=(at-eye).magnitude;
            if(away>Far23+NearSlack23||rideCount23==Rides23)return;
            rides23[rideCount23++]=new Ride23{key=key,type=type,at=at,turn=turn,speed=speed,away=away,police=police||type==Street13PoliceType,driverOut=driverOut};
        }
        void Drivers23Cars(){
            rideCount23=0;
            if(lens==null)return;
            var eye=lens.transform.position;
            float reach=Far23+8;
            var mapEye=new Vector2(eye.x,-eye.z);
            for(int i=0;i<traffic.Count&&!hiddenTraffic;i++){
                var car=traffic[i];
                // The friend's car has its own driver (Phone14Cabin.cs). Parked cars are not in this list.
                // The shuttle, the fire truck and the tractor are other shapes than Cars18: no seats are known for them.
                if(car.ride14||mannersLive22&&car.manners22.Special||(car.lane-mapEye).sqrMagnitude>reach*reach)continue;
                Drivers23CarPose(car,out var at,out var turn);
                Drivers23Add(car.uid,car.type,at,turn,car.speed,eye,false,DriverOut23(car));
            }
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null||!c.on)continue;
                bool stepped=false;
                foreach(var o in street13Officers)if(o!=null&&o.on&&o.cop==i)stepped=true;
                Drivers23Add(-100-i,Street13PoliceType,c.at,c.turn,c.speed,eye,true,stepped||Wreck31Dead(Wreck31Police(i)));
            }
            var events=Events16Host.Live;
            for(int i=0;events!=null&&events.Events16Car(i,out bool is_,out bool stranded,out var at,out float face,out float travel);i++){
                // The farmer's car has somebody in it only while it rolls.
                bool rolls=Mathf.Abs(travel-travelled23[i&7])>.001f;travelled23[i&7]=travel;
                if(is_&&!stranded&&rolls)Drivers23Add(-200-i,1,data.spans.Position(at,null,.012f),data.spans.Rotation(at,face,null),3,eye);
            }
            if(missions13==null)return;
            for(int k=0;k<missions13.CastCount;k++){
                var a=missions13Actors[k];
                if(a.here&&!a.aboard&&a.kind==A13.Stuff.Vehicle&&k!=missions13LoanActor&&!Coop16Loaned(k))Drivers23Mission(a,-300-k,eye);
            }
            for(int k=0;k<missions13Leaving.Count;k++)if(missions13Leaving[k].kind==A13.Stuff.Vehicle)Drivers23Mission(missions13Leaving[k],-400-k,eye);
        }
        readonly float[] travelled23=new float[8];
        void Drivers23Mission(Missions13Actor a,int key,Vector3 eye){
            if(a.speed>0)Drivers23Add(key,a.shape,data.World(a.at,-.012f),Quaternion.Euler(0,a.facing*Mathf.Rad2Deg,0),a.speed,eye);
        }

        // ------------------------------------------------------------ who sits where
        static int Drivers23Hash(int key,int salt){
            // Guests know a car by the low 16 bits of its number; negative keys never travel.
            if(key>0)key&=0xffff;
            uint h=unchecked((uint)(key*73856093+salt*19349663)*2654435761u);h^=h>>15;h=unchecked(h*2246822519u);
            return (int)((h^h>>13)&0x7fffffff);
        }
        int Drivers23Rig(int key,Seat23 seat)=>Drivers23Hash(key,1+(int)seat*7)%folk9Bodies;
        static int Drivers23Look(int key,Seat23 seat,bool police)=>police?0:Drivers23Hash(key,2+(int)seat*7)%People20Rig.Outfits;
        void Drivers23Sitters(){
            sitterCount23=0;
            for(int i=0;i<rideCount23;i++){
                ref var r=ref rides23[i];
                if(!r.driverOut)Drivers23Seated(i,ref r,Seat23.Driver);
                // Officers go in pairs; of the others every fourth car has company, one in ten somebody behind.
                if(r.police||Drivers23Hash(r.key,3)%4==0)Drivers23Seated(i,ref r,Seat23.Passenger);
                if(!r.police&&Drivers23Hash(r.key,4)%10==0)Drivers23Seated(i,ref r,Seat23.Back);
            }
        }
        void Drivers23Seated(int ride,ref Ride23 r,Seat23 seat){
            int rig=r.police?Police28Seat(r.key,seat):Drivers23Rig(r.key,seat);
            if(!Drivers23Seat(r.type,seat,rig,out _,out _))return;
            sitters23[sitterCount23++]=new Sitter23{ride=ride,key=r.key,seat=seat,rig=rig,look=Drivers23Look(r.key,seat,r.police),away=r.away};
        }

        // ------------------------------------------------------------ figures
        void Drivers23Place(float dt){
            // Whole figures for the nearest; one who already has one keeps it a little farther.
            int full=0;
            for(int f=0;f<Full23;f++){
                var g=figures23[f];
                if(g==null)continue;
                int at=-1;
                for(int i=0;i<sitterCount23;i++)if(sitters23[i].key==g.key&&sitters23[i].seat==g.seat){at=i;break;}
                if(at>=0&&sitters23[at].away<Near23+NearSlack23&&rides23[sitters23[at].ride].type==g.type){sitters23[at].full=true;full++;continue;}
                Drivers23Free(f);
            }
            // One posing a frame: a turn of the fit under way, else one new figure.
            if(trial23!=null)Drivers23Trial();
            else Drivers23New(full);
            for(int f=0;f<Full23;f++){
                var g=figures23[f];
                if(g==null)continue;
                for(int i=0;i<sitterCount23;i++)if(sitters23[i].key==g.key&&sitters23[i].seat==g.seat){
                    Drivers23Move(g,ref rides23[sitters23[i].ride],dt);break;
                }
            }
            int used=0;
            for(int i=0;i<sitterCount23&&used<Simple23;i++){
                ref var s=ref sitters23[i];
                if(s.full||s.away>Far23)continue;
                Drivers23Still(stills23[used++],ref s);
            }
            for(int i=used;i<Simple23;i++)if(stills23[i].root.gameObject.activeSelf)stills23[i].root.gameObject.SetActive(false);
        }
        void Drivers23New(int full){
            int best=-1;float near=Near23;
            for(int i=0;i<sitterCount23;i++){
                if(sitters23[i].full||sitters23[i].away>=near||!Drivers23Spare(sitters23[i].rig))continue;
                best=i;near=sitters23[i].away;
            }
            if(best<0)return;
            int type=rides23[sitters23[best].ride].type;
            var seat=sitters23[best].seat;
            if(!fitted23[(type*3+(int)seat)*Police28Bodies+sitters23[best].rig]){
                // Fit first, out of sight; the still mesh stays until that is done.
                for(int i=0;i<spare23.Count;i++){
                    if(spare23[i].body!=sitters23[best].rig)continue;
                    trial23=spare23[i];spare23.RemoveAt(i);break;
                }
                trialType23=type;trialSeat23=seat;trialTurn23=0;
                Drivers23Trial();
                return;
            }
            if(full==Full23){
                // A nearer one takes the figure of the farthest.
                int far=-1;float most=near+4;
                for(int f=0;f<Full23;f++){float d=Drivers23Away(figures23[f]);if(d>most){most=d;far=f;}}
                if(far>=0){Drivers23Unfull(figures23[far]);Drivers23Free(far);full--;}
            }
            if(full<Full23)for(int f=0;f<Full23;f++)if(figures23[f]==null){
#if AMHERST_TESTS
                long from=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                figures23[f]=Drivers23Take(ref sitters23[best]);sitters23[best].full=figures23[f]!=null;
#if AMHERST_TESTS
                takeWorst23=System.Math.Max(takeWorst23,Drivers23Ms(from));
#endif
                break;
            }
        }
        void Drivers23Trial(){
#if AMHERST_TESTS
            long from=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            var g=trial23;
            if(trialTurn23==0){g.rig.person.skin.enabled=false;g.root.gameObject.SetActive(true);}
            bool done=Drivers23Turn(g,trialType23,trialSeat23,trialTurn23++);
            if(done){
                g.root.gameObject.SetActive(false);g.rig.person.skin.enabled=true;
                spare23.Add(g);trial23=null;
            }
#if AMHERST_TESTS
            turns23++;if(done)fits23++;
            fitWorst23=System.Math.Max(fitWorst23,Drivers23Ms(from));
#endif
        }
        float Drivers23Away(Figure23 g){
            for(int i=0;i<sitterCount23;i++)if(sitters23[i].key==g.key&&sitters23[i].seat==g.seat)return sitters23[i].away;
            return float.MaxValue;
        }
        void Drivers23Unfull(Figure23 g){
            for(int i=0;i<sitterCount23;i++)if(sitters23[i].key==g.key&&sitters23[i].seat==g.seat)sitters23[i].full=false;
        }
        bool Drivers23Spare(int rig){
            for(int i=0;i<spare23.Count;i++)if(spare23[i].body==rig)return true;
            return false;
        }
        void Drivers23Free(int f){
            var g=figures23[f];
            g.root.gameObject.SetActive(false);g.key=-1;
            spare23.Add(g);figures23[f]=null;
        }
        Figure23 Drivers23Take(ref Sitter23 s){
            for(int i=0;i<spare23.Count;i++){
                if(spare23[i].body!=s.rig)continue;
                var g=spare23[i];spare23.RemoveAt(i);
                g.key=s.key;g.seat=s.seat;g.type=rides23[s.ride].type;g.look=0;
                g.root.gameObject.SetActive(true);
                g.rig.person.skin.sharedMaterials=dress23[s.rig*Looks23+s.look];
                Drivers23Pose(g,g.type,g.seat);
                return g;
            }
            return null;
        }
        // The pose, made with the car at the origin; afterwards the whole figure only rides along.
        // The first time a body meets a seat it is posed again, further slouched, until nothing of the
        // car is within 5 cm over its head; what was needed is kept in the seat pose.
        void Drivers23Pose(Figure23 g,int type,Seat23 seat){
            if(fitted23[(type*3+(int)seat)*Police28Bodies+g.body]){Drivers23Sit(g,type,seat);return;}
            for(int turn=0;!Drivers23Turn(g,type,seat,turn);turn++){}
        }
        // One turn of that: pose, look over the head, slouch further. True when it is settled.
        bool Drivers23Turn(Figure23 g,int type,Seat23 seat,int turn){
            int slot=(type*3+(int)seat)*Police28Bodies+g.body;
            fitting23=slot;
            Drivers23Sit(g,type,seat);
            bool done=true;
            if(turn<10){
                var car=shapes23[type];
                var head=g.rig.head;
                Drivers23Seat(type,seat,g.body,out var hips,out _);
                // The ceiling ahead of any headrest.
                float roof=car.Hit(new Vector3(hips.x,hips.y+.40f,hips.z+.05f),1,1);
                roof=roof<0?Cars18.Body(type).roofInside:hips.y+.40f+roof;
                float free=1,at=0;
                foreach(var sample in heads23[g.body]){
                    var p=head.TransformPoint(sample);
                    float d=car.Hit(p,1,1);
                    if(d>=0&&d<free){free=d;at=p.y+d;}
                }
                if(free<Free23){
                    // Something well under the roof is a headrest or a seat back: slide out of it. Else sink.
                    var slouch=fit23[slot];
                    if(at<roof-.09f&&slouch.x<.17f){slouch.x+=.035f;done=false;}
                    else if(slouch.y<.2f){slouch.y=Mathf.Min(.2f,slouch.y+Mathf.Max(.015f,Free23+.005f-free));done=false;}
                    fit23[slot]=slouch;
                }
            }
            fitting23=-1;
            if(done)fitted23[slot]=true;
            return done;
        }
        void Drivers23Sit(Figure23 g,int type,Seat23 seat){
            var rig=g.rig;
            Drivers23Seat(type,seat,g.body,out var hips,out float size);
            g.root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.body.localScale=Vector3.one*size;
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(-6,0,0));
            rig.seat.Apply(.3f,1,.32f);
            rig.body.position+=hips-rig.pelvis.position;
            var c=Cars18.Body(type);
            Vector3 right=Vector3.right,up=Vector3.up,ahead=Vector3.forward;
            var frame=Drivers23WheelTurn(c);
            if(seat==Seat23.Driver){
                var hub=c.Wheel;
                // As far forward as the arms need to hold the wheel, with the head kept level.
                for(int k=0;k<2;k++){
                    float need=Mathf.Clamp(Mathf.Max(Short14(rig.left,hub,frame,c.wheelSize),Short14(rig.right,hub,frame,c.wheelSize))/.40f*Mathf.Rad2Deg,0,16);
                    if(need<.2f)break;
                    rig.spine.rotation=Quaternion.AngleAxis(need,right)*rig.spine.rotation;
                    rig.head.rotation=Quaternion.AngleAxis(-need*.8f,right)*rig.head.rotation;
                }
                Hands14(rig.left,hub,frame,right,up,ahead,c.wheelSize);Hands14(rig.right,hub,frame,right,up,ahead,c.wheelSize);
            }
            var tuck=type==Rally21.Quabbin&&seat==Seat23.Passenger?tuck23[g.body]:Tuck23.None;
            if(tuck==Tuck23.Shoulder)rig.spine.rotation=Quaternion.AngleAxis(5,ahead)*rig.spine.rotation;
            if(tuck==Tuck23.Elbow)rig.right.upper.rotation=Quaternion.AngleAxis(-9,ahead)*rig.right.upper.rotation;
            // Feet on the floor, not through it; knees apart but inside the door.
            var car=shapes23[type];
            var feet=seat==Seat23.Driver?hips-Stature27.SeatShift(rig.stature):hips;
            for(int s=-1;s<=1;s+=2){
                var side=s<0?rig.left:rig.right;
                var foot=new Vector3(hips.x+s*.11f,Mathf.Max(c.floor+.10f,feet.y-.50f),feet.z+(seat==Seat23.Back?.40f:.56f));
                if(tuck==Tuck23.Foot)foot.z-=.07f;
                // Where the body has no side, as in a wheel arch, the foot comes back.
                float outer=Mathf.Sign(hips.x);
                for(int k=0;k<6&&seat!=Seat23.Back;k++){
                    var toe=foot+new Vector3(outer*.08f,-.07f,.19f);
                    if(car.Hit(toe,0,outer)>=0&&car.Hit(toe,1,1)>=0)break;
                    foot.z-=.05f;
                }
                if(seat==Seat23.Driver)Drivers23Legs(side,s,c,frame,foot,car,outer);
                else Reach(side.thigh,side.knee,side.ankle,foot,up+(tuck==Tuck23.Knee?-.12f:.05f)*s*right);
                side.ankle.rotation=Quaternion.Euler(-32,s*4,0)*side.restFoot;
            }
            g.head=rig.head.rotation;g.look=0;
            g.upper=rig.right.upper.localRotation;g.lower=rig.right.lower.localRotation;g.wrist=rig.right.wrist.localRotation;
        }
        static Quaternion Drivers23WheelTurn(Cars18Body c)=>Quaternion.Euler(Mathf.Atan2(c.wheelAxis[1],-c.wheelAxis[2])*Mathf.Rad2Deg,0,0);
        // A driver's leg under the rim: first as one sits, then knee out and down, then the foot further
        // ahead, until thigh and shin miss the wheel. Judged by this car's hub, axis and size alone.
        static readonly float[] spread23={.05f,.35f,.7f,1.1f,1.7f,2.8f},stretch23={0,.07f,.14f};
        void Drivers23Legs(BodySide side,int s,Cars18Body c,Quaternion frame,Vector3 foot,Shape23 car,float outer){
            Quaternion thigh=side.thigh.localRotation,shin=side.knee.localRotation;
            var back=Quaternion.Inverse(frame);
            Vector3 best=foot;float bestSpread=spread23[0],least=float.MaxValue;
            void Try(Vector3 goal,float k){
                side.thigh.localRotation=thigh;side.knee.localRotation=shin;
                Reach(side.thigh,side.knee,side.ankle,goal,Vector3.up+k*s*Vector3.right);
            }
            foreach(float ahead in stretch23)foreach(float k in spread23){
                if(least<=0)break;
                var goal=foot+new Vector3(s*.025f*k,0,ahead);
                Try(goal,k);
                Vector3 a=side.thigh.position,b=side.knee.position,d=side.ankle.position;
                // Also not out through the door.
                float into=Mathf.Max(0,Mathf.Abs(b.x)+.07f-(c.width-.08f));
                for(int i=1;i<=8;i++){
                    float t=i/8f;
                    into+=Drivers23Into(back*(Vector3.Lerp(a,b,t)-c.Wheel),c.wheelSize,Mathf.Lerp(.10f,.075f,t));
                    into+=Drivers23Into(back*(Vector3.Lerp(b,d,t)-c.Wheel),c.wheelSize,Mathf.Lerp(.075f,.05f,t));
                }
                // Nor the foot back into the arch.
                var toe=goal+new Vector3(outer*.08f,-.07f,.19f);
                if(car.Hit(toe,0,outer)<0||car.Hit(toe,1,1)<0)into+=.02f;
                if(into<least){least=into;best=goal;bestSpread=k;}
            }
            Try(best,bestSpread);
        }
        // How deep a limb of this thickness is in the disk of the wheel (in the wheel's own frame).
        static float Drivers23Into(Vector3 q,float size,float thick){
            float off=Mathf.Max(0,Mathf.Abs(q.z)-.03f),out_=Mathf.Max(0,new Vector2(q.x,q.y).magnitude-size-.02f);
            return Mathf.Max(0,thick-Mathf.Sqrt(off*off+out_*out_));
        }
        void Drivers23Move(Figure23 g,ref Ride23 r,float dt){
            g.root.SetPositionAndRotation(r.at,r.turn);
            var rig=g.rig;
            ref var mind=ref Drivers23Mind(ref r,dt);
            var up=r.turn*Vector3.up;
            // Where to look: at somebody stopped beside the car, else into the bend. Degrees, right is positive.
            float want=Mathf.Abs(mind.turning)>7&&r.speed>.5f?Mathf.Sign(mind.turning)*34:0;
            if(Drivers23Beside(ref r,out float to))want=to;
            if(g.seat!=Seat23.Driver)want*=Drivers23Hash(g.key,5)%2==0?1:.4f;
            g.look=Mathf.MoveTowards(g.look,Mathf.Clamp(want,-60,60),dt*110);
            rig.head.rotation=Quaternion.AngleAxis(g.look,up)*r.turn*g.head;
            if(g.seat!=Seat23.Driver)return;
            var arm=rig.right;
            arm.upper.localRotation=g.upper;arm.lower.localRotation=g.lower;arm.wrist.localRotation=g.wrist;
            if(mind.wave<=0)return;
            // The hand comes off the wheel, up beside the face, and goes back.
            float t=Mathf.Clamp01(Mathf.Min(Wave23-mind.wave,mind.wave)*4);
            var held=arm.wrist.position;
            Drivers23Seat(r.type,g.seat,g.body,out var hips,out _);
            var raised=r.at+r.turn*(hips+new Vector3(.17f+.07f*Mathf.Sin(mind.wave*14),.46f,.34f)*rig.WorldSize);
            Reach(arm.upper,arm.lower,arm.wrist,Vector3.Lerp(held,raised,t*t*(3-2*t)),r.turn*new Vector3(.6f,-1,-.2f));
            var fingers=arm.digits[2,0].position-arm.wrist.position;
            arm.wrist.rotation=Quaternion.Slerp(arm.wrist.rotation,Quaternion.FromToRotation(fingers,up)*arm.wrist.rotation,t);
        }
        const float Wave23=1.6f;
        ref Mind23 Drivers23Mind(ref Ride23 r,float dt){
            ref var m=ref minds23[r.key&127];
            var forward=r.turn*Vector3.forward;
            if(m.key!=r.key||frame23-m.seen>3)m=new Mind23{key=r.key,forward=forward,seen=frame23};
            else if(m.seen!=frame23&&dt>0){
                float rate=Vector3.SignedAngle(m.forward,forward,Vector3.up)/dt;
                m.turning=Mathf.Lerp(m.turning,rate,1-Mathf.Exp(-dt*5));
                m.forward=forward;m.seen=frame23;
                // Somebody stood in the way; now they are out of it: thank them.
                bool inWay=false,by=false;
                for(int i=0;Drivers23Player(i,out var p,out _,out bool here);i++){
                    if(!here)continue;
                    var rel=Quaternion.Inverse(r.turn)*(p-r.at);
                    if(rel.z>1&&rel.z<16&&Mathf.Abs(rel.x)<2)inWay=true;
                    else if(rel.z>-2&&rel.z<16&&Mathf.Abs(rel.x)<7)by=true;
                }
                if(inWay&&r.speed<1.2f)m.waiting=true;
                else if(m.waiting&&!inWay&&r.speed>.6f){m.waiting=false;if(by)m.wave=Wave23;}
                m.wave=Mathf.Max(0,m.wave-dt);
            }
            return ref m;
        }
        // Every player in the world: 0 is this one, the rest are the others of a shared game.
        bool Drivers23Player(int i,out Vector3 at,out float pace,out bool here){
            at=default;pace=0;here=false;
            if(i==0){at=data.spans.Position(player,floor,0);pace=Mathf.Abs(speed)+Mathf.Abs(this.pace);here=true;return true;}
            if(!coop16On||i>coop16Guests.Length)return false;
            var g=coop16Guests[i-1];
            if(g==null||!g.here||!g.heard||i-1==Coop16Me)return true;
            at=data.spans.Position(g.map,null,0);pace=Mathf.Abs(g.speed)+Mathf.Abs(g.pace);here=true;return true;
        }
        bool Drivers23Beside(ref Ride23 r,out float degrees){
            degrees=0;
            for(int i=0;Drivers23Player(i,out var p,out float moving,out bool here);i++){
                if(!here||moving>.4f)continue;
                var rel=Quaternion.Inverse(r.turn)*(p-r.at);
                if(Mathf.Abs(rel.x)<1.2f||Mathf.Abs(rel.x)>6||Mathf.Abs(rel.z)>4.5f||Mathf.Abs(rel.y)>2.5f)continue;
                degrees=Mathf.Atan2(rel.x,rel.z)*Mathf.Rad2Deg;return true;
            }
            return false;
        }
        void Drivers23Still(Still23 still,ref Sitter23 s){
            ref var r=ref rides23[s.ride];
            Drivers23Seat(r.type,s.seat,s.rig,out var hips,out float size);
            int seat=s.seat==Seat23.Driver?0:1;
            if(still.rig!=s.rig||still.seat!=seat){still.rig=s.rig;still.seat=seat;still.filter.sharedMesh=meshes23[s.rig*2+seat];still.look=-1;}
            if(still.look!=s.look){still.look=s.look;still.renderer.sharedMaterials=wear23[s.rig*Looks23+s.look];}
            still.root.SetPositionAndRotation(r.at+r.turn*hips,r.turn);
            still.root.localScale=new Vector3(size,size,size);
            if(!still.root.gameObject.activeSelf)still.root.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------ the car around them
        const float Free23=.055f;            // over the head; 5 cm are asked for
        // The triangles of a car sorted into squares across the ray, so that a ray meets only its few.
        sealed class Grid23x {
            const float Square=.08f;
            float a0,b0;int na,nb;
            int[] start,ids;
            float[] tris;                    // 13 each: bounds across, first corner, two edges
            // axis: the one the ray runs along, 0 (sideways) or 1 (up).
            public Grid23x(List<Vector3> corners,int axis){
                var data=new List<float>(corners.Count*5);
                float a1=float.MinValue,b1=float.MinValue;a0=b0=float.MaxValue;
                for(int i=0;i<corners.Count;i+=3){
                    Vector3 v=corners[i],u=corners[i+1]-v,w=corners[i+2]-v,q=corners[i+1],r=corners[i+2];
                    float va,vb,vc,ua,ub,uc,wa,wb,wc,qa,qb,ra,rb;
                    if(axis==1){va=v.z;vb=v.x;vc=v.y;ua=u.z;ub=u.x;uc=u.y;wa=w.z;wb=w.x;wc=w.y;qa=q.z;qb=q.x;ra=r.z;rb=r.x;}
                    else{va=v.y;vb=v.z;vc=v.x;ua=u.y;ub=u.z;uc=u.x;wa=w.y;wb=w.z;wc=w.x;qa=q.y;qb=q.z;ra=r.y;rb=r.z;}
                    if(Mathf.Abs(ua*wb-ub*wa)<1e-9f)continue;
                    float loa=Mathf.Min(va,Mathf.Min(qa,ra)),hia=Mathf.Max(va,Mathf.Max(qa,ra));
                    float lob=Mathf.Min(vb,Mathf.Min(qb,rb)),hib=Mathf.Max(vb,Mathf.Max(qb,rb));
                    data.Add(loa);data.Add(hia);data.Add(lob);data.Add(hib);
                    data.Add(va);data.Add(vb);data.Add(vc);data.Add(ua);data.Add(ub);data.Add(uc);data.Add(wa);data.Add(wb);data.Add(wc);
                    a0=Mathf.Min(a0,loa);a1=Mathf.Max(a1,hia);b0=Mathf.Min(b0,lob);b1=Mathf.Max(b1,hib);
                }
                tris=data.ToArray();
                if(tris.Length==0){a0=b0=0;start=new int[1];ids=new int[0];return;}
                na=(int)((a1-a0)/Square)+1;nb=(int)((b1-b0)/Square)+1;
                start=new int[na*nb+1];
                // Count, then fill.
                for(int pass=0;pass<2;pass++){
                    for(int t=0;t<tris.Length;t+=13){
                        int i1=(int)((tris[t+1]-a0)/Square),j1=(int)((tris[t+3]-b0)/Square);
                        for(int i=(int)((tris[t]-a0)/Square);i<=i1;i++)
                            for(int j=(int)((tris[t+2]-b0)/Square);j<=j1;j++){
                                if(pass==0)start[i*nb+j]++;
                                else ids[--start[i*nb+j]]=t;
                            }
                    }
                    if(pass==0){
                        for(int i=1;i<start.Length;i++)start[i]+=start[i-1];
                        ids=new int[start[start.Length-1]];
                    }
                }
            }
            public float Hit(float a,float b,float c,float sign){
                if(a<a0||b<b0)return -1;
                int i=(int)((a-a0)/Square),j=(int)((b-b0)/Square);
                if(i>=na||j>=nb)return -1;
                float best=-1;
                for(int k=start[i*nb+j],end=start[i*nb+j+1];k<end;k++){
                    int t=ids[k];
                    if(a<tris[t]||a>tris[t+1]||b<tris[t+2]||b>tris[t+3])continue;
                    float ua=tris[t+7],ub=tris[t+8],wa=tris[t+10],wb=tris[t+11];
                    float det=ua*wb-ub*wa,x=a-tris[t+4],y=b-tris[t+5],m=(x*wb-y*wa)/det,n=(ua*y-ub*x)/det;
                    if(m<0||n<0||m+n>1)continue;
                    float d=(tris[t+6]+m*tris[t+9]+n*tris[t+12]-c)*sign;
                    if(d>=0&&(best<0||d<best))best=d;
                }
                return best;
            }
        }
        sealed class Shape23 {
            public Grid23x side,up;
            // How far from p to the car's surface along x (axis 0) or y (1), towards sign; -1: nothing there.
            public float Hit(Vector3 p,int axis,float sign)=>axis==1?up.Hit(p.z,p.x,p.y,sign):side.Hit(p.y,p.z,p.x,sign);
        }
        readonly Shape23[] shapes23=new Shape23[Types23];
        // The shell and glass of a car round its seats. Only while the game loads.
        void Drivers23Read(int type){
#if AMHERST_TESTS
            long from=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            var c=Cars18.Body(type);
            town.Rival18(type,out var panes,out _);
            var corners=new List<Vector3>(60000);
            float rear=c.Seat.z-1.6f,front=c.Seat.z+1.3f;
            foreach(var mesh in new[]{town.Street13Shell(type),panes}){
                var v=mesh.vertices;var t=mesh.triangles;
                for(int k=0;k+2<t.Length;k+=3){
                    Vector3 p=v[t[k]],q=v[t[k+1]],r=v[t[k+2]];
                    if(Mathf.Max(p.z,Mathf.Max(q.z,r.z))<rear||Mathf.Min(p.z,Mathf.Min(q.z,r.z))>front)continue;
                    corners.Add(p);corners.Add(q);corners.Add(r);
                }
            }
            shapes23[type]=new Shape23{side=new Grid23x(corners,0),up=new Grid23x(corners,1)};
#if AMHERST_TESTS
            double ms=Drivers23Ms(from);
            if(driving23){reads23++;readWorst23=System.Math.Max(readWorst23,ms);}
            else{loadReads23++;loadAll23+=ms;loadWorst23=System.Math.Max(loadWorst23,ms);}
#endif
        }
        // The outline of a seated head: the highest and lowest point of each small square of it.
        static Vector3[] Drivers23Head(Transform head,Vector3[] skin,Matrix4x4 pose){
            var cells=new Dictionary<Vector2Int,(Vector3 lo,Vector3 hi)>();
            float from=head.position.y;
            foreach(var v in skin){
                var p=pose.MultiplyPoint3x4(v);
                if(p.y<from)continue;
                var key=new Vector2Int(Mathf.FloorToInt(p.x/.04f),Mathf.FloorToInt(p.z/.04f));
                if(!cells.TryGetValue(key,out var both))both=(p,p);
                cells[key]=(p.y<both.lo.y?p:both.lo,p.y>both.hi.y?p:both.hi);
            }
            var found=new List<Vector3>(cells.Count*2);
            foreach(var both in cells.Values){found.Add(head.InverseTransformPoint(both.lo));found.Add(head.InverseTransformPoint(both.hi));}
            return found.ToArray();
        }

        // ------------------------------------------------------------ made once
        void Drivers23Build(int body){
            if(body==0){
                root23=new GameObject("Drivers23").transform;
                meshes23=new Mesh[Police28Bodies*2];dress23=new Material[Police28Bodies*Looks23][];wear23=new Material[Police28Bodies*Looks23][];above23=new float[Police28Bodies];
                tuck23=new Tuck23[Police28Bodies];
                heads23=new Vector3[Police28Bodies][];fit23=new Vector2[Types23*3*Police28Bodies];fitted23=new bool[fit23.Length];
                for(int i=0;i<Full23;i++)figures23[i]=null;
                for(int i=0;i<Simple23;i++){
                    var go=new GameObject("Drivers23 still");go.transform.SetParent(root23,false);
                    var still=stills23[i]=new Still23{root=go.transform,filter=go.AddComponent<MeshFilter>(),renderer=go.AddComponent<MeshRenderer>()};
                    still.renderer.shadowCastingMode=ShadowCastingMode.Off;
                    go.SetActive(false);
                }
            }
            Figure23 first=null;
            for(int i=0;i<Twins23;i++){
                var go=new GameObject("Drivers23 figure");go.transform.SetParent(root23,false);
                var g=new Figure23{root=go.transform,body=body,rig=new CastRig(body<folk9Bodies?folk9Prefabs[body]:Police28Prefab(body-folk9Bodies),go.transform,body)};
                g.rig.body.gameObject.SetActive(true);
                foreach(var skin in g.rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.shadowCastingMode=ShadowCastingMode.Off;
                spare23.Add(g);
                if(i==0)first=g;else go.SetActive(false);
            }
            var rig=first.rig;var person=rig.person;
            bool officer=body>=folk9Bodies;
            var looks=person.looks;
            var own=person.skin.sharedMaterials;
            for(int look=0;look<Looks23;look++){
                var set=(Material[])own.Clone();
                for(int s=0;s<set.Length;s++)if(looks.Length>0)set[s]=looks[Mathf.Min(look,looks.Length-1)];
                dress23[body*Looks23+look]=set;
                if(officer){wear23[body*Looks23+look]=person.mid.sharedMaterials;break;}
                var one=new Material[person.mid.sharedMesh.subMeshCount];
                for(int m=0;m<one.Length;m++)one[m]=set[Mathf.Min(m,set.Length-1)];
                wear23[body*Looks23+look]=one;
            }
            // Height of the seated head, hair and all, over the hips at full size.
            first.root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(-6,0,0));
            rig.seat.Apply(.3f,1,.32f);
            var shape=new Mesh();
            var outline=officer?person.mid:person.skin; // includes the cap
            outline.BakeMesh(shape,true);
            var skinPose=outline.transform.localToWorldMatrix;
            float top=rig.head.position.y+.12f;
            var points=shape.vertices;
            foreach(var v in points)top=Mathf.Max(top,skinPose.MultiplyPoint3x4(v).y);
            heads23[body]=Drivers23Head(rig.head,points,skinPose);
            above23[body]=top-rig.pelvis.position.y;
            if(!officer&&Cars18.Loaded>Rally21.Quabbin)Drivers23Tuck(first,shape);
            Destroy(shape);
            // The still meshes: the sedan's driver and passenger, cut off below the window line.
            int carType=officer?Street13PoliceType:Cars18.Sedan;
            for(int seat=0;seat<2;seat++){
                Drivers23Pose(first,carType,(Seat23)seat);
                Drivers23Seat(carType,(Seat23)seat,body,out var hips,out float size);
                meshes23[body*2+seat]=Drivers23Bake(person.mid,hips,size);
            }
            first.root.gameObject.SetActive(false);
        }
        // Fit each passenger once at load. Moving the whole seat can't clear a wheel arch.
        void Drivers23Tuck(Figure23 g,Mesh shape){
            var skin=g.rig.person.skin;
            var car=shapes23[Rally21.Quabbin];
            var best=Tuck23.None;
            int least=int.MaxValue;
            var vertices=new List<Vector3>(skin.sharedMesh.vertexCount);
#if AMHERST_TESTS
            var weights=skin.sharedMesh.boneWeights;
            var bones=skin.bones;
            var hits=new int[bones.Length];
            var sum=new Vector3[bones.Length];
#endif
            for(var part=Tuck23.None;part<=Tuck23.Shoulder;part++){
                tuck23[g.body]=part;
                Drivers23Pose(g,Rally21.Quabbin,Seat23.Passenger);
                skin.BakeMesh(shape,true);
                shape.GetVertices(vertices);
                var pose=skin.transform.localToWorldMatrix;
                int outside=0;
                for(int i=0;i<vertices.Count;i++){
                    var p=pose.MultiplyPoint3x4(vertices[i]);
                    if(car.Hit(p,0,p.x<0?-1:1)>=0&&car.Hit(p,1,1)>=0)continue;
#if AMHERST_TESTS
                    if(part==Tuck23.None&&i<weights.Length){
                        int bone=weights[i].boneIndex0;
                        hits[bone]++;sum[bone]+=p;
                    }
#endif
                    outside++;
                    if(outside>=least)break;
                }
                if(outside<least){least=outside;best=part;}
                if(least==0)break;
            }
            tuck23[g.body]=best;
#if AMHERST_TESTS
            if(Valley.Has("-drivers23Probe"))for(int i=0;i<hits.Length;i++)if(hits[i]>0)
                Debug.Log($"drivers23 Quabbin passenger {g.body}: {hits[i]} outside on {bones[i].name} at {sum[i]/hits[i]:F3}, tuck {best}, {least} left");
#endif
        }

        Mesh Drivers23Bake(SkinnedMeshRenderer skin,Vector3 hips,float size){
            var baked=new Mesh();
            skin.BakeMesh(baked,true);
            var v=baked.vertices;var n=baked.normals;var t=baked.tangents;var shared=skin.sharedMesh;
            var pose=skin.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i++){
                v[i]=(pose.MultiplyPoint3x4(v[i])-hips)/size;
                n[i]=pose.MultiplyVector(n[i]).normalized;
                Vector3 along=pose.MultiplyVector(t[i]).normalized;
                t[i]=new Vector4(along.x,along.y,along.z,t[i].w);
            }
            Destroy(baked);
            var subs=new int[shared.subMeshCount][];var cell=new float[subs.Length];
            var kept=new List<int>(30000);
            for(int s=0;s<subs.Length;s++){
                var all=shared.GetTriangles(s);
                kept.Clear();
                for(int k=0;k<all.Length;k+=3)
                    if(v[all[k]].y>.14f&&v[all[k+1]].y>.14f&&v[all[k+2]].y>.14f){kept.Add(all[k]);kept.Add(all[k+1]);kept.Add(all[k+2]);}
                subs[s]=kept.ToArray();cell[s]=.025f;
            }
            return new FolkLooks.Reduction(v,shared.uv,subs,cell).Apply(v,n,t);
        }
        // The driver who is pulled out of a car is the one who sat in it (Street13Cars.cs).
        void Drivers23Match(int key){
            if(!folk9On)return;
            foreach(var f in folks)if(f!=null&&f.alive&&f.id==street13LastDriver){
                FolkChangeBody(f,Drivers23Rig(key,Seat23.Driver));f.look=Mathf.Min(Drivers23Look(key,Seat23.Driver,false),FolkLooks.PerRig-1);return;
            }
        }
    }
}
