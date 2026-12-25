using System;
using System.Diagnostics;
using UnityEngine;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

// The player struck by a car. The rag doll is given only what the walker was doing;
// everything else comes from a solid car shape (bumper, bonnet, windscreen, roof)
// that carries on into them, braking. So the bumper meets the legs, the body folds
// over the bonnet and the throw follows from where the contact was. The lens goes
// side on and keeps the whole body in the picture. -nohit12 gives the old hit.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Neighbor{public float walk12Hit;}     // braking hard after striking the walker

        static readonly bool walk12Hits=!Valley.Has("-nohit12");
        const float Walk12Brake=7;                          // m/s2, the rate TrafficLife brakes this car at

        Rigidbody walk12Car;
        readonly BoxCollider[] walk12Panel=new BoxCollider[5];
        PhysicsMaterial walk12Paint;
        Neighbor walk12Striker;
        bool walk12Shot;                                    // the lens is filming a hit
        Vector3 walk12CarAt,walk12CarWay;
        float walk12CarSpeed;
        int walk12Strikes;
        // Read by the probe.
        float walk12Fold,walk12High,walk12Touch;int walk12Steps;long walk12Ticks,walk12Worst;int walk12Timed;

        void Walk12Build(){
            var go=new GameObject("Walk12 struck car");
            walk12Car=go.AddComponent<Rigidbody>();
            walk12Car.isKinematic=true;walk12Car.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            walk12Paint=new PhysicsMaterial("Paint"){dynamicFriction=.3f,staticFriction=.35f,bounciness=.02f,frictionCombine=PhysicsMaterialCombine.Minimum};
            for(int i=0;i<walk12Panel.Length;i++){
                var part=new GameObject("Panel");part.transform.SetParent(go.transform,false);
                walk12Panel[i]=part.AddComponent<BoxCollider>();walk12Panel[i].sharedMaterial=walk12Paint;
            }
            go.SetActive(false);
        }
        // A panel whose top face runs from (z1,y1), nearer the nose, to (z0,y0).
        void Walk12Slab(int i,float z1,float y1,float z0,float y0,float thick,float width){
            var along=new Vector3(0,y1-y0,z1-z0);
            var turn=Quaternion.LookRotation(along);
            var mid=new Vector3(0,(y0+y1)*.5f,(z0+z1)*.5f)-turn*Vector3.up*(thick*.5f);
            walk12Panel[i].transform.localPosition=mid;walk12Panel[i].transform.localRotation=turn;
            walk12Panel[i].size=new Vector3(width,thick,along.magnitude);
        }
        // Stand the solid car where the drawn one is, moving as it moves.
        void Walk12Strike(Vector2 vel,Vector2 at,Vector2 f,float length,float width,float ground){
            if(!walk12Car)Walk12Build();
            float nose=length*.5f-.04f,tail=-nose,w=width-.1f;
            // Bumper and body, bonnet, windscreen, roof, boot.
            Walk12Slab(0,nose,.72f,tail,.72f,.48f,w);
            Walk12Slab(1,nose-.04f,.76f,nose-1.25f,1f,.3f,w-.04f);
            Walk12Slab(2,nose-1.25f,1f,nose-2.1f,1.42f,.14f,w-.2f);
            Walk12Slab(3,nose-2.1f,1.43f,nose-3.2f,1.42f,.5f,w-.3f);
            Walk12Slab(4,nose-3.2f,1.05f,tail,.95f,.34f,w-.1f);
            walk12CarWay=new Vector3(f.x,0,-f.y);
            walk12CarSpeed=Mathf.Max(0,Vector2.Dot(vel,f));
            walk12CarAt=new Vector3(at.x,ground,-at.y);
            var go=walk12Car.gameObject;
            var turn=Quaternion.LookRotation(walk12CarWay);
            go.SetActive(true);
            go.transform.SetPositionAndRotation(walk12CarAt,turn);
            walk12Car.position=walk12CarAt;walk12Car.rotation=turn;
            walk12Strikes++;
        }
        bool Walk12Striking=>walk12Car&&walk12Car.gameObject.activeSelf;
        // The car shape the walking code holds a body out of: not the one that is hitting them.
        bool Walk12Own(Solid8Shape s)=>Walk12Striking&&s.source==Solid8Source.Car
            &&(s.c-new Vector2(walk12CarAt.x,-walk12CarAt.z)).sqrMagnitude<16;
        // Once a physics step: move on to where the car will be after the next one.
        void Walk12Advance(){
            if(!Walk12Striking)return;
            long began=Stopwatch.GetTimestamp();
            walk12CarAt+=walk12CarWay*(walk12CarSpeed*Step);
            walk12CarSpeed=Mathf.Max(0,walk12CarSpeed-Walk12Brake*Step);
            walk12CarAt.y=data.Height(new Vector2(walk12CarAt.x,-walk12CarAt.z));
            walk12Car.MovePosition(walk12CarAt);
            if(m10Doll!=null&&m10Doll.doll!=null){
                var d=m10Doll.doll;
                float g=data.Height(Move10Map(d.now[0]));
                var trunk=d.body[2].rotation*Vector3.up;
                walk12Fold=Mathf.Max(walk12Fold,Vector3.Angle(Vector3.up,trunk));
                walk12High=Mathf.Max(walk12High,d.now[0].y-g);
                walk12Steps++;
            }
            long took=Stopwatch.GetTimestamp()-began;
            walk12Ticks+=took;walk12Worst=Math.Max(walk12Worst,took);walk12Timed++;
        }
        void Walk12HitEnd(){
            if(Walk12Striking)walk12Car.gameObject.SetActive(false);
        }
        // Knocked down by a lane car. False when the old hit should be used.
        bool Walk12Knock(Vector2 vel,Vector2 at,Vector2 f,float length,float width,float ground,float closing,Vector3 low){
            if(!walk12Hits||walk12Striker==null)return false;
            var own=new Vector3(m10Vel.x,0,-m10Vel.y);
            float speed=Vector2.Dot(vel,f);
            Walk12Strike(vel,at,f,length,width,ground);
            if(!Move10Knock(own,default,low,"car")){Walk12HitEnd();return false;}
            // Rag10 caps a limb's speed by what hit them.
            m10Doll.hitSpeed=speed;
            walk12Striker.walk12Hit=4;
            walk12Fold=walk12High=0;walk12Steps=0;
            // Side on to the car's path, on whichever side the lens already is, if there is room there.
            var side=new Vector2(-f.y,f.x);
            var eye=Move10Map(m10CamEye);
            float sign=Vector2.Dot(eye-player,side)>=0?1:-1;
            town.NearObstacles(player,7,slideWalls,slidePosts);
            if(Room(player,side*sign,5.5f)<3&&Room(player,-side*sign,5.5f)>Room(player,side*sign,5.5f))sign=-sign;
            m10CamYaw=Heading(-side*sign);
            walk12Shot=true;
            // A lens behind them in the car's path is about to be run over: cut to the side.
            if(Vector2.Dot(eye-player,f)<0&&Mathf.Abs(Vector2.Dot(eye-player,side))<width*.5f+.6f){
                var to=player+side*(sign*4.6f);
                m10CamEye=new Vector3(to.x,walker.position.y+1.9f,-to.y);
                m10CamLook=walker.position+Vector3.up*.9f;m10LookSpeed=default;
            }
            Rag10Thump(low,closing);
            return true;
        }
        // Where the lens should look and how far off it must stand to hold all of them.
        Vector3 Walk12Frame(out float range){
            var d=m10Doll.doll;
            Vector3 lo=d.now[0],hi=d.now[0];
            for(int i=1;i<d.count;i++){lo=Vector3.Min(lo,d.now[i]);hi=Vector3.Max(hi,d.now[i]);}
            var size=hi-lo;
            range=Mathf.Clamp(3.6f+size.magnitude*.7f,4.6f,6.2f);
            var mid=(lo+hi)*.5f;
            // Lead a little, so a body in flight does not run off the edge.
            var v=d.body[0].isKinematic?Vector3.zero:d.body[0].linearVelocity;
            return mid+Vector3.ClampMagnitude(v*.08f,.9f);
        }
    }
}
