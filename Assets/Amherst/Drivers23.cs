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
        Material[][] dress23,wear23;         // body*(Outfits+1)+look, one entry per submesh: whole figure, still mesh
        float[] above23;                     // crown of the head over the hips as seated, at full size, measured
        int built23,frame23;
        const int Looks23=People20Rig.Outfits+1;

        void Drivers23Tick(float dt){
            if(!folk9On||people20==null||coop16ServerOn)return;
            if(built23<folk9Bodies){Drivers23Build(built23);built23++;return;}   // one body a frame at the start
            frame23++;
            Drivers23Cars();
            Drivers23Sitters();
            Drivers23Place(dt);
        }
        void Drivers23Dispose(){
            if(root23)Destroy(root23.gameObject);
            if(meshes23!=null)foreach(var m in meshes23)if(m)Destroy(m);
            root23=null;meshes23=null;built23=0;spare23.Clear();
            System.Array.Clear(figures23,0,figures23.Length);
        }

        // ------------------------------------------------------------ where one sits
        // THE seat pose: everything that puts a person into a car asks here. Hips in the car's own
        // space (x right, y up from the road, z ahead) and the size that keeps the head under the roof.
        static bool Drivers23Seat(int type,Seat23 seat,float above,out Vector3 hips,out float size){
            var c=Cars18.Body(type);
            hips=seat==Seat23.Driver?c.Seat:Cars18.V(c.passenger);
            hips+=new Vector3(0,.13f,-.04f);
            if(seat==Seat23.Back){
                hips+=new Vector3(-.02f,0,-.82f);
                // Cabs have no second row.
                if(type==Cars18.Van||type==Cars18.BoxTruck||type==Cars18.Ambulance||type==Cars18.Pickup||type==Cars18.Muscle){size=0;return false;}
            }
            float room=c.roofInside-Lift23,tall=above;
            size=Mathf.Clamp((room-hips.y+.07f)/tall,.82f,.93f);
            hips.y-=Mathf.Max(0,hips.y+tall*size-room);
            return true;
        }
        // THE car pose of a lane car, as SubmitCars draws it.
        void Drivers23CarPose(Neighbor car,out Vector3 at,out Quaternion turn){
            if(car.crash8!=0){var m=Crash8Pose(car);at=m.GetColumn(3);turn=m.rotation;return;}
            at=data.spans.Position(car.lane,car.deck,.012f);turn=data.spans.Rotation(car.lane,Heading(car.Facing),car.deck);
        }

        // ------------------------------------------------------------ which cars move
        void Drivers23Add(int key,int type,Vector3 at,Quaternion turn,float speed,Vector3 eye,bool police=false,bool driverOut=false){
            float away=(at-eye).magnitude;
            if(away>Far23+NearSlack23||rideCount23==Rides23)return;
            rides23[rideCount23++]=new Ride23{key=key,type=type,at=at,turn=turn,speed=speed,away=away,police=police,driverOut=driverOut};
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
                if(car.ride14||(car.lane-mapEye).sqrMagnitude>reach*reach)continue;
                Drivers23CarPose(car,out var at,out var turn);
                Drivers23Add(car.uid,car.type,at,turn,car.speed,eye);
            }
            for(int i=0;i<street13Cops.Length;i++){
                var c=street13Cops[i];
                if(c==null||!c.on)continue;
                bool stepped=false;
                foreach(var o in street13Officers)if(o!=null&&o.on&&o.cop==i)stepped=true;
                Drivers23Add(-100-i,Street13PoliceType,c.at,c.turn,c.speed,eye,true,stepped);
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
            uint h=unchecked((uint)(key*73856093+salt*19349663)*2654435761u);h^=h>>15;h=unchecked(h*2246822519u);
            return (int)((h^h>>13)&0x7fffffff);
        }
        int Drivers23Rig(int key,Seat23 seat)=>Drivers23Hash(key,1+(int)seat*7)%folk9Bodies;
        static int Drivers23Look(int key,Seat23 seat,bool police)=>police?People20Rig.Outfits:Drivers23Hash(key,2+(int)seat*7)%People20Rig.Outfits;
        void Drivers23Sitters(){
            sitterCount23=0;
            for(int i=0;i<rideCount23;i++){
                ref var r=ref rides23[i];
                if(!r.driverOut)Drivers23Sit(i,ref r,Seat23.Driver);
                // Officers go in pairs; of the others every fourth car has company, one in ten somebody behind.
                if(r.police||Drivers23Hash(r.key,3)%4==0)Drivers23Sit(i,ref r,Seat23.Passenger);
                if(!r.police&&Drivers23Hash(r.key,4)%10==0)Drivers23Sit(i,ref r,Seat23.Back);
            }
        }
        void Drivers23Sit(int ride,ref Ride23 r,Seat23 seat){
            int rig=Drivers23Rig(r.key,seat);
            if(!Drivers23Seat(r.type,seat,above23[rig],out _,out _))return;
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
            // At most one new one a frame: posing a body is the dear part.
            int best=-1;float near=Near23;
            for(int i=0;i<sitterCount23;i++){
                if(sitters23[i].full||sitters23[i].away>=near||!Drivers23Spare(sitters23[i].rig))continue;
                best=i;near=sitters23[i].away;
            }
            if(best>=0&&full==Full23){
                // A nearer one takes the figure of the farthest.
                int far=-1;float most=near+4;
                for(int f=0;f<Full23;f++){float d=Drivers23Away(figures23[f]);if(d>most){most=d;far=f;}}
                if(far>=0){Drivers23Unfull(figures23[far]);Drivers23Free(far);full--;}
            }
            if(best>=0&&full<Full23)for(int f=0;f<Full23;f++)if(figures23[f]==null){
                figures23[f]=Drivers23Take(ref sitters23[best]);sitters23[best].full=figures23[f]!=null;break;
            }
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
        void Drivers23Pose(Figure23 g,int type,Seat23 seat){
            var rig=g.rig;
            Drivers23Seat(type,seat,above23[g.body],out var hips,out float size);
            g.root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.body.localScale=Vector3.one*size;
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(-6,0,0));
            rig.seat.Apply(.3f,1,.32f);
            rig.body.position+=hips-rig.pelvis.position;
            var c=Cars18.Body(type);
            Vector3 right=Vector3.right,up=Vector3.up,ahead=Vector3.forward;
            if(seat==Seat23.Driver){
                var hub=c.Wheel;
                var frame=Quaternion.Euler(Mathf.Atan2(c.wheelAxis[1],-c.wheelAxis[2])*Mathf.Rad2Deg,0,0);
                // As far forward as the arms need to hold the wheel, with the head kept level.
                for(int k=0;k<2;k++){
                    float need=Mathf.Clamp(Mathf.Max(Short14(rig.left,hub,frame,c.wheelSize),Short14(rig.right,hub,frame,c.wheelSize))/.40f*Mathf.Rad2Deg,0,16);
                    if(need<.2f)break;
                    rig.spine.rotation=Quaternion.AngleAxis(need,right)*rig.spine.rotation;
                    rig.head.rotation=Quaternion.AngleAxis(-need*.8f,right)*rig.head.rotation;
                }
                Hands14(rig.left,hub,frame,right,up,ahead,c.wheelSize);Hands14(rig.right,hub,frame,right,up,ahead,c.wheelSize);
            }
            // Feet on the floor, not through it; knees apart but inside the door.
            for(int s=-1;s<=1;s+=2){
                var side=s<0?rig.left:rig.right;
                var foot=new Vector3(hips.x+s*.11f,Mathf.Max(c.floor+.10f,hips.y-.50f),hips.z+(seat==Seat23.Back?.40f:.56f));
                Reach(side.thigh,side.knee,side.ankle,foot,up+.05f*s*right);
                side.ankle.rotation=Quaternion.Euler(-32,s*4,0)*side.restFoot;
            }
            g.head=rig.head.rotation;g.look=0;
            g.upper=rig.right.upper.localRotation;g.lower=rig.right.lower.localRotation;g.wrist=rig.right.wrist.localRotation;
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
            Drivers23Seat(r.type,g.seat,above23[g.body],out var hips,out float size);
            var raised=r.at+r.turn*(hips+new Vector3(.17f+.07f*Mathf.Sin(mind.wave*14),.46f*size,.34f));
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
            Drivers23Seat(r.type,s.seat,above23[s.rig],out var hips,out float size);
            int seat=s.seat==Seat23.Driver?0:1;
            if(still.rig!=s.rig||still.seat!=seat){still.rig=s.rig;still.seat=seat;still.filter.sharedMesh=meshes23[s.rig*2+seat];still.look=-1;}
            if(still.look!=s.look){still.look=s.look;still.renderer.sharedMaterials=wear23[s.rig*Looks23+s.look];}
            still.root.SetPositionAndRotation(r.at+r.turn*hips,r.turn);
            still.root.localScale=new Vector3(size,size,size);
            if(!still.root.gameObject.activeSelf)still.root.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------ made once
        void Drivers23Build(int body){
            if(body==0){
                root23=new GameObject("Drivers23").transform;
                meshes23=new Mesh[folk9Bodies*2];dress23=new Material[folk9Bodies*Looks23][];wear23=new Material[folk9Bodies*Looks23][];above23=new float[folk9Bodies];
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
                var g=new Figure23{root=go.transform,body=body,rig=new CastRig(folk9Prefabs[body],go.transform,body)};
                g.rig.body.gameObject.SetActive(true);
                foreach(var skin in g.rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.shadowCastingMode=ShadowCastingMode.Off;
                spare23.Add(g);
                if(i==0)first=g;else go.SetActive(false);
            }
            var rig=first.rig;var person=rig.person;
            var looks=people20.source.people[body].looks;
            var own=person.skin.sharedMaterials;
            for(int look=0;look<Looks23;look++){
                var set=(Material[])own.Clone();
                for(int s=0;s<set.Length;s++)if(looks.Length>0)set[s]=looks[look==People20Rig.Outfits?looks.Length-1:Mathf.Min(look,looks.Length-1)];
                dress23[body*Looks23+look]=set;
                var one=new Material[person.mid.sharedMesh.subMeshCount];
                for(int m=0;m<one.Length;m++)one[m]=set[Mathf.Min(m,set.Length-1)];
                wear23[body*Looks23+look]=one;
            }
            // Height of the seated head, hair and all, over the hips at full size.
            first.root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(-6,0,0));
            rig.seat.Apply(.3f,1,.32f);
            var shape=new Mesh();
            person.skin.BakeMesh(shape,true);
            var skinPose=person.skin.transform.localToWorldMatrix;
            float top=rig.head.position.y+.12f;
            foreach(var v in shape.vertices)top=Mathf.Max(top,skinPose.MultiplyPoint3x4(v).y);
            Destroy(shape);
            above23[body]=top-rig.pelvis.position.y;
            // The still meshes: the sedan's driver and passenger, cut off below the window line.
            for(int seat=0;seat<2;seat++){
                Drivers23Pose(first,Cars18.Sedan,(Seat23)seat);
                Drivers23Seat(Cars18.Sedan,(Seat23)seat,above23[body],out var hips,out float size);
                meshes23[body*2+seat]=Drivers23Bake(person.mid,hips,size);
            }
            first.root.gameObject.SetActive(false);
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
                f.rig=Drivers23Rig(key,Seat23.Driver);f.look=Mathf.Min(Drivers23Look(key,Seat23.Driver,false),FolkLooks.PerRig-1);return;
            }
        }
    }
}
