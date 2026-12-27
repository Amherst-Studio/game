using System;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Solid traffic. The nearest moving cars carry kinematic boxes that follow
    // their lane poses, so the player's chassis collides with them and they are
    // never pushed. A struck car brakes, sounds its horn and waits; a car the
    // player is standing in the way of waits and taps the horn.
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            public float holdFor,blockedFor,hornIn,touchFor;
            public bool playerAhead;
            public int strikes;
            public void SolidFresh(){holdFor=blockedFor=hornIn=touchFor=0;playerAhead=false;strikes=0;Crash8Fresh();}
        }
        const int SolidCount=12;
        const float SolidReach=40;
        // The player's body box: the two cars differ, so read it off the chassis.
        float shellLength=4.09f,shellWidth=1.98f,shellShift=.075f;
        BoxCollider shellBox;
        sealed class SolidBox { public GameObject go; public Rigidbody body; public BoxCollider box; public Neighbor car; public int uid; public bool near; }
        readonly SolidBox[] solids=new SolidBox[SolidCount];
        PhysicsMaterial solidSkin;
        TrafficHorn hornVoice;
        bool solidLive;
        Vector2 parkedMap,shellMap,shellForward=Vector2.up;
        // Read by the probe.
        float solidClosest=float.PositiveInfinity,solidHitSpeed;
        int solidStrikes,solidHorns,solidStuckBlocks;
        Neighbor solidStruck;

        void SolidStart(){
            if(solidLive)return;
            solidSkin=new PhysicsMaterial("Traffic panel"){bounciness=0,dynamicFriction=.25f,staticFriction=.25f,
                bounceCombine=PhysicsMaterialCombine.Minimum,frictionCombine=PhysicsMaterialCombine.Average};
            for(int i=0;i<SolidCount;i++){
                var go=new GameObject("Traffic solid "+i);
                var body=go.AddComponent<Rigidbody>();
                body.isKinematic=true;body.useGravity=false;
                var box=go.AddComponent<BoxCollider>();
                box.sharedMaterial=solidSkin;
                go.SetActive(false);
                solids[i]=new SolidBox{go=go,body=body,box=box};
            }
            if(GetComponent<AudioSource>()!=null)hornVoice=gameObject.AddComponent<TrafficHorn>();
            solidLive=true;
        }
        void SolidClear(){
            Crash8CarsClear();
            Collide16Reset();
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s==null||s.go==null)continue;
                s.car=null;s.go.SetActive(false);
            }
        }
        void SolidDispose(){
            ReleaseManners22();
            if(!solidLive)return;
            solidLive=false;
            Crash8CarsDispose();
            for(int i=0;i<SolidCount;i++)if(solids[i]?.go!=null)Destroy(solids[i].go);
            if(solidSkin!=null)Destroy(solidSkin);
            if(hornVoice!=null)Destroy(hornVoice);
        }
        // Where the player's car body is, driven or parked.
        void SolidShell(){
            if(car==null)return;
            if(shellBox==null&&chassis!=null)shellBox=chassis.GetComponent<BoxCollider>();
            if(shellBox!=null){shellLength=shellBox.size.z;shellWidth=shellBox.size.x;shellShift=shellBox.center.z;}
            // The drawn car is a frame behind: on slow frames a traffic car was met before it could be made loose.
            bool live=motoring&&chassis!=null&&!crash16Old;
            var f=live?chassis.rotation*Vector3.forward:car.forward;
            var flat=new Vector2(f.x,-f.z);
            if(flat.sqrMagnitude<.01f)return;
            shellForward=flat.normalized;
            var p=live?chassis.position:car.position;
            parkedMap=new Vector2(p.x,-p.z);
            shellMap=parkedMap+shellForward*shellShift;
        }
        static Vector2 SolidMap(Vector3 world)=>new Vector2(world.x,-world.z);
        // Hand the boxes to the nearest cars, keeping each box with its car.
        void SolidPlace(){
            if(!solidLive)return;
            SolidShell();
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s.car!=null&&(s.car.uid!=s.uid||!traffic.Contains(s.car)||(s.car.lane-shellMap).sqrMagnitude>(SolidReach+4)*(SolidReach+4))){
                    s.car=null;s.go.SetActive(false);
                }
            }
            bool moved=false;
            for(int n=0;n<traffic.Count;n++){
                var c=traffic[n];
                float d=(c.lane-shellMap).sqrMagnitude;
                if(d>SolidReach*SolidReach||c.crash8!=0)continue;
                SolidBox free=null,far=null;float farthest=d;bool held=false;
                for(int i=0;i<SolidCount&&!held;i++){
                    var s=solids[i];
                    if(s.car==c){held=true;break;}
                    if(s.car==null){free??=s;continue;}
                    float other=(s.car.lane-shellMap).sqrMagnitude;
                    if(other>farthest){farthest=other;far=s;}
                }
                if(held)continue;
                var box=free??far;
                if(box==null)continue;
                box.car=c;box.uid=c.uid;
                float length=BodyLength(c),width=BodyWidth(c);
                box.box.size=new Vector3(width,1.17f,length);box.box.center=new Vector3(0,.87f,0);
                box.go.transform.SetPositionAndRotation(data.spans.Position(c.lane,c.deck,0),data.spans.Rotation(c.lane,Heading(c.Facing),c.deck));
                box.go.SetActive(true);moved=true;
            }
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                if(s.car==null)continue;
                var at=data.spans.Position(s.car.lane,s.car.deck,0);
                var turn=data.spans.Rotation(s.car.lane,Heading(s.car.Facing),s.car.deck);
                s.go.transform.SetPositionAndRotation(at,turn);
                s.body.position=at;s.body.rotation=turn;
                s.near=(s.car.lane-shellMap).sqrMagnitude<9*9;
                moved=true;
            }
            if(moved)Physics.SyncTransforms();
        }
        // Signed clearance of two boxes seen from above (separating axes);
        // normal points from the first toward the second.
        static float BoxGap(Vector2 a,Vector2 af,float al,float aw,Vector2 b,Vector2 bf,float bl,float bw,out Vector2 normal){
            var d=b-a;
            var ar=new Vector2(-af.y,af.x);var br=new Vector2(-bf.y,bf.x);
            al*=.5f;aw*=.5f;bl*=.5f;bw*=.5f;
            float best=float.NegativeInfinity;normal=af;
            for(int i=0;i<4;i++){
                var axis=i==0?af:i==1?ar:i==2?bf:br;
                float along=Vector2.Dot(d,axis);
                float gap=Mathf.Abs(along)-al*Mathf.Abs(Vector2.Dot(af,axis))-aw*Mathf.Abs(Vector2.Dot(ar,axis))
                    -bl*Mathf.Abs(Vector2.Dot(bf,axis))-bw*Mathf.Abs(Vector2.Dot(br,axis));
                if(gap>best){best=gap;normal=along<0?-axis:axis;}
            }
            return best;
        }
        // A traffic car will not roll into the player's car.
        bool SolidBlocks(Neighbor c,Vector2 next,Vector2 dir,Overpasses.Deck level){
            if(!solidLive||level!=(walking?parkFloor:floor))return false;
            if((next-shellMap).sqrMagnitude>8*8)return false;
            // Only a step that closes the gap: a car touching along its flank may slide past.
            float then=BoxGap(next,dir,BodyLength(c),BodyWidth(c),shellMap,shellForward,shellLength,shellWidth,out _);
            return then<.25f&&then<BoxGap(c.lane,dir,BodyLength(c),BodyWidth(c),shellMap,shellForward,shellLength,shellWidth,out _)-.0002f;
        }
        // Called for every physics step of the player's car.
        partial void TrafficDriveBlocked(Vector2 centre,Vector2 forward,float forwardSpeed,ref bool blocked){
            if(!solidLive||!Living)return;
            SolidShell();
            var shell=centre+forward*shellShift;
            var velocity=chassis.linearVelocity;
            var mine=new Vector2(velocity.x,-velocity.z);
            for(int i=0;i<SolidCount;i++){
                var s=solids[i];
                var c=s.car;
                if(c==null||!s.near||c.uid!=s.uid||c.deck!=floor)continue;
                if((c.lane-shell).sqrMagnitude>8*8)continue;
                float gap=BoxGap(shell,forward,shellLength,shellWidth,c.lane,c.forward,BodyLength(c),BodyWidth(c),out var normal);
                if(gap<solidClosest)solidClosest=gap;
                if(gap>.09f)continue;
                float closing=Vector2.Dot(mine-c.forward*c.speed,normal);
                if(c.touchFor<=0&&(closing>.35f||Vector2.Dot(mine,normal)>.35f))Strike(c,shell,normal,Mathf.Max(closing,Vector2.Dot(mine,normal)),forwardSpeed);
                c.touchFor=.6f;
                // Wait while still being pushed. Merely touching must not pin a car for good.
                if(closing>.3f&&c.holdFor<.6f)c.holdFor=.6f;
                // Safety net only: the physics keeps the bodies apart.
                if(gap<-.45f&&Vector2.Dot(mine,normal)>.2f){blocked=true;solidStuckBlocks++;}
            }
        }
        void Strike(Neighbor c,Vector2 shell,Vector2 normal,float closing,float forwardSpeed){
            c.strikes++;solidStrikes++;solidStruck=c;solidHitSpeed=closing;
            c.holdFor=Mathf.Max(c.holdFor,1.6f+1.4f*Valley.Hash01(c.uid,c.strikes));
            c.braking=true;
            if(c.hornIn<=0)Sound(c,1,1);
            c.hornIn=3;
            // With crashes on, the contact itself is what is heard.
            if(!On(Valley.Sys.Audio)||chassis==null||Crash8On)return;
            var impact=new Valley.Impact{point=player,probe=shell+normal*2,normal=-normal,heading=heading,forwardSpeed=closing*(forwardSpeed<0?-1:1),
                front=forwardSpeed>=0,rear=forwardSpeed<0,velocity=chassis.linearVelocity,safePosition=chassis.position,safeRotation=chassis.rotation};
            try{AudioImpact(in impact);}catch(Exception e){Fault(Valley.Sys.Audio,e);}
        }
        void Sound(Neighbor c,int taps,float volume){
            solidHorns++;
            if(Life21On)Life21Noise(c.lane,Life21Sound.Horn);
            if(hornVoice==null)return;
            var at=data.spans.Position(c.lane,c.deck,.8f)-Valley.CamPos;
            float far=at.magnitude;
            var right=Valley.Cam!=null?Valley.Cam.transform.right:Vector3.right;
            float pan=far<.5f?0:Mathf.Clamp(Vector3.Dot(at/far,right),-1,1)*.8f;
            hornVoice.master=Valley.Muted?0:.9f;
            hornVoice.Honk(volume/(1+far/22),pan,taps,.9f+.2f*Valley.Hash01(c.uid,71));
        }
        // Held up by the player with nothing else to wait for: two taps.
        void SolidWaiting(Neighbor c,float signal,float dt){
            if(c.hornIn>0)c.hornIn-=dt;
            if(c.touchFor>0)c.touchFor-=dt;
            if(!c.playerAhead||c.speed>.4f||signal<1){c.blockedFor=0;return;}
            c.blockedFor+=dt;
            if(c.blockedFor>3.5f&&c.hornIn<=0&&!walking){Sound(c,2,.8f);c.hornIn=7+6*Valley.Hash01(c.uid,29);}
        }
        void SolidStep(float dt){
            if(!solidLive)return;
            SolidPlace();
            // The guided ride steers the car itself: hold it behind traffic.
            if(!cruise||walking||speed<=0)return;
            var dir=Direction(heading);
            for(int i=0;i<traffic.Count;i++){
                var c=traffic[i];
                if(c.deck!=floor)continue;
                var rel=c.lane-player;
                float ahead=Vector2.Dot(rel,dir);
                if(ahead<=0||ahead>36||Mathf.Abs(rel.x*dir.y-rel.y*dir.x)>1.9f)continue;
                float limit=QueueSpeed(ahead,Mathf.Max(0,c.speed*Vector2.Dot(c.forward,dir)));
                if(limit<speed){speed=Mathf.MoveTowards(speed,limit,(ahead<9?22:11)*dt);braking=true;}
            }
        }
        partial void TrafficLate(float dt){
            if(mannersLive22)try{LateManners22(dt);}catch(Exception e){MannersFault22(e);}
            if(hornVoice!=null)hornVoice.master=Valley.Muted?0:.9f;
        }
    }
}
