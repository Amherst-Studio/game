using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Ragdolls. A pooled set of rigid bodies and limited joints built from the
    // bind pose of whichever rig is hit, started in the pose and with the
    // velocities it had, stepped by the game's own 100 Hz clock, then drawn back
    // onto the skeleton (rotations and the hips only, so the skin cannot stretch).
    // Off switch -norag10. Townspeople: Rag10Folk.cs. Probe: Rag10Probe.cs.
    //
    // For the player later:
    //   var h=Rag10Start(rig,female,velocity,impulse,impulseAt);   // pose = the rig as it stands
    //   Rag10Resting(h); Rag10Rise(h); Rag10Risen(h); Rag10End(h);
    public sealed partial class Homecoming
    {
        const int Rag10Layer=14,Rag10Live=6,Rag10Parts=14;

        // name, end bone, mass (male), radius
        static readonly string[] rag10Bones={"Pelvis","Spine","Spine2","Head","L Thigh","R Thigh","L Calf","R Calf",
            "L Foot","R Foot","L UpperArm","R UpperArm","L Forearm","R Forearm"};
        static readonly string[] rag10Ends={"Spine","Spine2","Neck",null,"L Calf","R Calf","L Foot","R Foot",
            "L Toe0","R Toe0","L Forearm","R Forearm","L Hand","R Hand"};
        static readonly float[] rag10Mass={11,10,16,5,8,8,4,4,1.1f,1.1f,2.2f,2.2f,1.7f,1.7f};

        sealed class Rag10Doll{
            public Transform root;                 // the rig's own transform
            public Transform hips;
            internal Folk9Body hit132Skeleton;
            public int count;
            public readonly Transform[] bone=new Transform[Rag10Parts],end=new Transform[Rag10Parts];
            public readonly Quaternion[] rest=new Quaternion[Rag10Parts];   // bind rotation in body space
            public readonly Vector3[] dir=new Vector3[Rag10Parts];          // bind direction of the segment, body space
            public readonly Rigidbody[] body=new Rigidbody[Rag10Parts];
            public readonly Collider[] shape=new Collider[Rag10Parts];
            public readonly ConfigurableJoint[] joint=new ConfigurableJoint[Rag10Parts];
            public readonly int[] parent=new int[Rag10Parts],order=new int[Rag10Parts];
            public readonly Vector3[] axis=new Vector3[Rag10Parts];         // hinge axis, body space
            public readonly float[] low=new float[Rag10Parts],high=new float[Rag10Parts];
            public readonly Vector3[] was=new Vector3[Rag10Parts],now=new Vector3[Rag10Parts];
            public readonly Quaternion[] wasTurn=new Quaternion[Rag10Parts],nowTurn=new Quaternion[Rag10Parts];
            // bone positions at the last drawn frame, for the limbs' own speed
            public readonly Vector3[] seen=new Vector3[Rag10Parts];
            public float seenAt=-9,seenStep;
            public readonly Vector3[] swing=new Vector3[Rag10Parts];
            public GameObject holder;
        }
        sealed class Rag10Body{
            public bool used,loose,rising,risen,frozen,hard,thumped,landed76;
            public Rag10Doll doll;
            public Folk folk;
            public int folkId,female;
            public float age,still,down,rise,hitSpeed,restedAt;
            public Vector3 from;                   // where the hips started
            public float thrown;                   // furthest the hips have gone, flat
            // getting up: captured pose and the keys it passes through
            public readonly Quaternion[] q=new Quaternion[4*128];
            public readonly Vector3[] at=new Vector3[4];
            public readonly Quaternion[] turn=new Quaternion[4];
            public Folk9Body skeleton;
            public float yaw;
            public bool faceUp;
            internal int hit132Side,hit132Bone,hit132Launch;
            internal Vector3 hit132Impulse,hit132Point;
            public Transform head,leftHand,rightHand;
        }
        readonly Rag10Body[] rag10=new Rag10Body[Rag10Live];
        readonly Dictionary<CastRig,Rag10Doll> rag10Dolls=new Dictionary<CastRig,Rag10Doll>(32);
        PhysicsMaterial rag10Skin;
        float rag10Banked,rag10Alpha=1;
        // Unity's angular X limits turn the opposite way to AngleAxis about the joint axis
        // (the probe's knee and elbow numbers hold this).
        const int rag10JointSign=-1;
        bool rag10Ready;
        int rag10Hits,rag10Bumps,rag10Refused,rag10Cleared,rag10Recovered,rag10Built,rag10Nan,rag10Capped;

        bool Rag10On=>rag10Ready&&!Valley.Off("rag10");
        bool Rag10Loose{get{if(!rag10Ready)return false;for(int i=0;i<Rag10Live;i++)if(rag10[i].used&&rag10[i].loose)return true;return false;}}

        void Rag10Init(){
            if(rag10Ready||Valley.Off("rag10"))return;
            for(int i=0;i<Rag10Live;i++)rag10[i]=new Rag10Body();
            rag10Skin=new PhysicsMaterial("Person"){dynamicFriction=.62f,staticFriction=.75f,bounciness=.04f};
            Physics.IgnoreLayerCollision(Rag10Layer,11);   // wheels do not ride up on people
            Physics.IgnoreLayerCollision(Rag10Layer,13);
            if(!Valley.Headless&&!coop16ServerOn)Init80();
            rag10Ready=true;
        }
        void Rag10Dispose(){
            foreach(var d in rag10Dolls.Values)if(d.holder)Destroy(d.holder);
            Dispose80();
            rag10Dolls.Clear();
            if(rag10Skin)Destroy(rag10Skin);
            rag10Ready=false;
        }

        // ---------------------------------------------------------- building
        Rag10Doll Rag10DollFor(CastRig rig){
            if(rag10Dolls.TryGetValue(rig,out var have))return have;
            var skin=rig.person.skin;
            var toBody=Quaternion.Inverse(rig.body.rotation)*skin.transform.rotation;
            var bindAt=new Dictionary<Transform,Matrix4x4>();
            // The clothes and the hair are meshes of their own on the same skeleton.
            foreach(var part in rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var bones=part.bones;var binds=part.sharedMesh.bindposes;
                for(int i=0;i<bones.Length&&i<binds.Length;i++)if(bones[i])bindAt[bones[i]]=binds[i].inverse;
            }
            var d=new Rag10Doll{root=rig.body,hips=rig.pelvis,holder=new GameObject("Rag10 "+rig.body.name)};
            Transform Find(string n)=>n!=null&&rig.named.TryGetValue("Bip01 "+n,out var t)?t:null;
            for(int i=0;i<Rag10Parts;i++){
                var bone=Find(rag10Bones[i]);
                if(i==2&&!bone)bone=Find("Spine1");
                if(!bone||!bindAt.TryGetValue(bone,out var bind)){Debug.LogWarning("AMHERST rag10 no bone "+rag10Bones[i]);Destroy(d.holder);return null;}
                d.bone[i]=bone;
                d.end[i]=Find(rag10Ends[i]);
                d.rest[i]=toBody*bind.rotation;
                Vector3 dir=Vector3.up;
                if(d.end[i]&&bindAt.TryGetValue(d.end[i],out var tip))dir=toBody*(tip.GetColumn(3)-bind.GetColumn(3));
                d.dir[i]=dir.sqrMagnitude>1e-8f?dir.normalized:Vector3.up;
            }
            // Joined to the nearest part above it in this skeleton.
            d.parent[0]=-1;
            var depth=new int[Rag10Parts];
            for(int i=1;i<Rag10Parts;i++){
                d.parent[i]=0;
                for(var t=d.bone[i].parent;t!=null&&t!=rig.body;t=t.parent){
                    int k=System.Array.IndexOf(d.bone,t);
                    if(k>=0){d.parent[i]=k;break;}
                }
            }
            for(int i=0;i<Rag10Parts;i++){d.order[i]=i;for(var t=d.bone[i];t!=null;t=t.parent)depth[i]++;}
            System.Array.Sort(depth,d.order);
            d.count=Rag10Parts;
            var park=new Vector3(rag10Built%8*4,-900,rag10Built/8*4);
            for(int i=0;i<Rag10Parts;i++){
                var go=new GameObject(rag10Bones[i]){layer=Rag10Layer};
                go.transform.SetParent(d.holder.transform,false);
                go.transform.position=park+Vector3.up*i;
                var body=d.body[i]=go.AddComponent<Rigidbody>();
                body.isKinematic=true;body.detectCollisions=false;
                body.solverIterations=24;body.solverVelocityIterations=10;
                body.maxDepenetrationVelocity=3;body.maxAngularVelocity=22;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                if(i==0||i==1||i==2||i==8||i==9)d.shape[i]=go.AddComponent<BoxCollider>();
                else if(i==3)d.shape[i]=go.AddComponent<SphereCollider>();
                else d.shape[i]=go.AddComponent<CapsuleCollider>();
                d.shape[i].sharedMaterial=rag10Skin;
            }
            for(int i=1;i<Rag10Parts;i++){
                var j=d.joint[i]=d.body[i].gameObject.AddComponent<ConfigurableJoint>();
                j.autoConfigureConnectedAnchor=false;j.connectedBody=d.body[d.parent[i]];
                j.anchor=Vector3.zero;j.connectedAnchor=Vector3.zero;
                Vector3 axis=Vector3.right,second=Vector3.up;
                float lo=-20,hi=35,y=15,z=15;
                bool left=rag10Bones[i][0]=='L';
                switch(i){
                    case 2:lo=-10;hi=25;y=10;z=10;break;
                    case 3:lo=-35;hi=40;y=40;z=25;break;
                    case 4:case 5:lo=-95;hi=30;y=20;z=30;break;          // forward is negative about right
                    case 6:case 7:lo=0;hi=140;y=3;z=3;break;             // knees: one way only
                    case 8:case 9:lo=-25;hi=40;y=10;z=10;break;
                    case 10:case 11:axis=d.dir[i];second=Vector3.up;lo=-60;hi=60;y=85;z=100;break;
                    case 12:case 13:                                      // elbows: hand comes forward
                        axis=left?Vector3.up:Vector3.down;second=d.dir[i];lo=0;hi=140;y=4;z=4;break;
                }
                d.axis[i]=axis;d.low[i]=lo;d.high[i]=hi;
                j.axis=axis;j.secondaryAxis=second;
                j.xMotion=j.yMotion=j.zMotion=ConfigurableJointMotion.Locked;
                j.angularXMotion=j.angularYMotion=j.angularZMotion=ConfigurableJointMotion.Limited;
                j.lowAngularXLimit=new SoftJointLimit{limit=rag10JointSign>0?lo:-hi};
                j.highAngularXLimit=new SoftJointLimit{limit=rag10JointSign>0?hi:-lo};
                j.angularYLimit=new SoftJointLimit{limit=y};j.angularZLimit=new SoftJointLimit{limit=z};
                // A little muscle, so limbs do not whirl.
                j.angularXDrive=j.angularYZDrive=new JointDrive{positionSpring=0,positionDamper=i<4?4:1.1f,maximumForce=60};
                j.projectionMode=JointProjectionMode.PositionAndRotation;j.projectionDistance=.008f;j.projectionAngle=4;
                j.enablePreprocessing=false;
            }
            rag10Built++;
            rag10Dolls[rig]=d;
            return d;
        }
        // Sizes follow this person's build.
        void Rag10Size(Rag10Doll d,int female,float size){
            float slim=(female==1?.9f:1)*size,mass=female==1?.86f:1;
            for(int i=0;i<d.count;i++){
                float len=d.end[i]?Mathf.Max(.08f,(d.end[i].position-d.bone[i].position).magnitude):.2f;
                var dir=d.dir[i];
                if(d.shape[i] is BoxCollider box){
                    if(i==0){box.size=new Vector3(.29f,.17f,.18f)*slim;box.center=new Vector3(0,.015f,0)*size;}
                    else if(i==1){box.size=new Vector3(.25f*slim,len,.16f*slim);box.center=dir*(len*.5f);}
                    else if(i==2){box.size=new Vector3(.3f*slim,len,.18f*slim);box.center=dir*(len*.5f);}
                    else{box.size=new Vector3(.09f,.09f,.24f)*slim;box.center=new Vector3(0,-.045f,.065f)*size;}
                }else if(d.shape[i] is SphereCollider ball){ball.radius=.1f*slim;ball.center=new Vector3(0,.08f,.01f)*size;}
                else{
                    var cap=(CapsuleCollider)d.shape[i];
                    float radius=(i<6?.075f:i<8?.052f:i<12?.048f:.04f)*slim;
                    if(i>=12)len+=.15f*size;                       // the hand goes with the forearm
                    var a=new Vector3(Mathf.Abs(dir.x),Mathf.Abs(dir.y),Mathf.Abs(dir.z));
                    cap.direction=a.x>a.y&&a.x>a.z?0:a.y>a.z?1:2;
                    cap.radius=radius;cap.height=len+radius;cap.center=dir*(len*.5f);
                }
                var body=d.body[i];
                body.mass=rag10Mass[i]*mass;
            }
        }
        // ---------------------------------------------------------- start
        // Pose the bodies on the rig as it stands. velocity: the whole person's,
        // on top of what each limb was already doing.
        void Rag10Activate(Rag10Body r,Rag10Doll d,int female,Vector3 velocity,float size,Hit132Motion hit132=null){
            r.hit132Impulse=default;r.hit132Launch=Hit132FallCode(velocity);
            bool sampled=hit132!=null&&hit132.rig?.body==d.root&&hit132.sample>.001f&&hit132.sample<.15f&&
                Valley.Time-hit132.stamp<.12f;
            Rag10Size(d,female,size);
            var rigTurn=Quaternion.identity;
            for(int i=0;i<d.count;i++){
                d.now[i]=d.bone[i].position;
                d.nowTurn[i]=d.bone[i].rotation*Quaternion.Inverse(d.rest[i]);
            }
            // Joints remember the pose they were made in as their middle: lay the
            // bodies out unturned while the anchors are set, then turn them.
            for(int k=0;k<d.count;k++){
                int i=d.order[k],p=d.parent[i];
                var body=d.body[i];
                body.isKinematic=false;
                Vector3 at=p<0?d.now[i]:d.body[p].transform.position+Quaternion.Inverse(d.nowTurn[p])*(d.now[i]-d.now[p]);
                body.transform.SetPositionAndRotation(at,rigTurn);
                body.position=at;body.rotation=rigTurn;
            }
            Physics.SyncTransforms();
            for(int i=1;i<d.count;i++)d.joint[i].connectedAnchor=Quaternion.Inverse(d.nowTurn[d.parent[i]])*(d.now[i]-d.now[d.parent[i]]);
            float fresh=Valley.Time-d.seenAt;
            for(int i=0;i<d.count;i++){
                var body=d.body[i];
                body.transform.SetPositionAndRotation(d.now[i],d.nowTurn[i]);
                body.position=d.now[i];body.rotation=d.nowTurn[i];
                body.detectCollisions=true;
                body.linearDamping=.05f;body.angularDamping=.6f;
                var swing=sampled?((hit132.last[i]-hit132.previous[i])-(hit132.last[0]-hit132.previous[0]))/hit132.sample:
                    fresh<.2f?d.swing[i]:default;
                body.linearVelocity=velocity+Vector3.ClampMagnitude(swing,3);
                body.angularVelocity=Vector3.zero;
                d.was[i]=d.now[i];d.wasTurn[i]=d.nowTurn[i];
            }
            Physics.SyncTransforms();
            for(int i=0;i<d.count;i++){
                var body=d.body[i];
                body.ResetInertiaTensor();body.ResetCenterOfMass();
                var t=body.inertiaTensor;float least=body.mass*.004f;
                body.inertiaTensor=new Vector3(Mathf.Max(t.x,least),Mathf.Max(t.y,least),Mathf.Max(t.z,least));
                body.WakeUp();
            }
            // Parts that already sit inside one another are not to fight.
            for(int i=0;i<d.count;i++)for(int k=i+1;k<d.count;k++){
                if(d.parent[i]==k||d.parent[k]==i)continue;
                var a=d.shape[i];var b=d.shape[k];
                bool over=Physics.ComputePenetration(a,d.body[i].position,d.body[i].rotation,b,d.body[k].position,d.body[k].rotation,out _,out _);
                Physics.IgnoreCollision(a,b,over||(i>=4&&k>=4&&i<10&&k<10&&(i&1)==(k&1)));
            }
            r.doll=d;r.used=r.loose=true;r.rising=r.risen=r.frozen=r.thumped=r.landed76=false;r.female=female;
            r.age=r.still=r.down=r.rise=r.restedAt=0;r.from=d.now[0];r.thrown=0;
            r.head=d.bone[3];
            r.leftHand=d.end[12];r.rightHand=d.end[13];
        }
        // A free place, or the longest-lying person that can be given up.
        Rag10Body Rag10Free(){
            for(int i=0;i<Rag10Live;i++)if(!rag10[i].used)return rag10[i];
            Rag10Body best=null;float oldest=2;
            for(int i=0;i<Rag10Live;i++){
                var r=rag10[i];
                if(r.loose||r.rising||r.folk==null||Guns27Dead(r.folk))continue;
                if(Valley.Visible(r.doll.hips.position,1.2f)&&r.down<20)continue;
                if(r.down>oldest){oldest=r.down;best=r;}
            }
            if(best!=null){Rag10Drop(best);return best;}
            return null;
        }
        void Rag10Park(Rag10Body r){
            var d=r.doll;
            if(d==null||!d.holder)return;
            for(int i=0;i<d.count;i++){
                var body=d.body[i];
                if(!body.isKinematic){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
                body.isKinematic=true;body.detectCollisions=false;
                var at=new Vector3(body.position.x,-900-i,body.position.z);
                body.position=at;body.transform.position=at;
            }
            r.loose=r.frozen=false;
        }
        void Rag10End(Rag10Body r){
            if(r==null||!r.used)return;
            Restore80(r);
            Rag10Park(r);
            r.used=r.rising=r.risen=false;r.folk=null;r.doll=null;
        }
        // ---------------------------------------------------------- the player's entry
        Rag10Body Rag10Start(CastRig rig,int female,Vector3 velocity,Vector3 impulse,Vector3 impulseAt,Hit132Motion hit132=null){
            if(!Rag10On)return null;
            var r=Rag10Free();if(r==null)return null;
            var d=Rag10DollFor(rig);if(d==null)return null;
            r.folk=null;r.hitSpeed=velocity.magnitude;r.hard=false;
            r.skeleton=d.hit132Skeleton??=new Folk9Body(folk9Library,female,rig.body,rig.named);
            if(hit132==null&&rig==activePerson)hit132=hit132Mine;
            if(hit132?.cop!=null&&hit132.sample>.001f&&hit132.sample<.15f&&Valley.Time-hit132.stamp<.12f){
                var carried=(hit132.last[0]-hit132.previous[0])/hit132.sample;
                velocity+=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(carried,Vector3.up),4);
            }
            Rag10Activate(r,d,female,velocity,rig.WorldSize,hit132);
            if(impulse!=Vector3.zero){
                int near=0;float best=1e9f;
                for(int i=0;i<d.count;i++){float m=(d.body[i].worldCenterOfMass-impulseAt).sqrMagnitude;if(m<best){best=m;near=i;}}
                d.body[near].AddForceAtPosition(impulse,impulseAt,ForceMode.Impulse);
            }
            return r;
        }
        bool Rag10Resting(Rag10Body r)=>r!=null&&r.used&&r.frozen;
        bool Rag10Risen(Rag10Body r)=>r==null||r.risen;

        // ---------------------------------------------------------- the clock
        float Rag10Ground(Vector3 w){
            var p=new Vector2(w.x,-w.z);
            float h=data.Height(p);
            if(folkWalks!=null&&folkWalks.Kind(p)!=FolkWalks.None)h+=folkWalks.Lift(p);
            return h;
        }
        // Lowest point of one part.
        static float Rag10Lowest(Rigidbody body,Collider shape){
            var q=body.rotation;var at=body.position;
            if(shape is BoxCollider box){
                var h=box.size*.5f;
                return (at+q*box.center).y-Mathf.Abs((q*Vector3.right).y)*h.x-Mathf.Abs((q*Vector3.up).y)*h.y-Mathf.Abs((q*Vector3.forward).y)*h.z;
            }
            if(shape is SphereCollider ball)return (at+q*ball.center).y-ball.radius;
            var c=(CapsuleCollider)shape;
            var axis=c.direction==0?Vector3.right:c.direction==1?Vector3.up:Vector3.forward;
            return (at+q*c.center).y-Mathf.Abs((q*axis).y)*Mathf.Max(0,c.height*.5f-c.radius)-c.radius;
        }
        // Before a step: keep where everything was, for drawing between steps.
        void Rag10Keep(){
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used||!r.loose)continue;
                var d=r.doll;
                for(int i=0;i<d.count;i++){d.was[i]=d.now[i];d.wasTurn[i]=d.nowTurn[i];}
            }
        }
        void Rag10Settle(float dt){
            for(int k=0;k<Rag10Live;k++){
                var r=rag10[k];
                if(!r.used||!r.loose)continue;
                var d=r.doll;
                r.age+=dt;
                float fastest=0,spin=0;bool bad=false;
                // A wedged body can be thrown at any speed by the solver: no limb goes
                // much faster than whatever is hitting it.
                float cap=Mathf.Max(r.hitSpeed,Mathf.Abs(speed))*1.5f+3;
                for(int i=0;i<d.count;i++){
                    var body=d.body[i];
                    var p=body.position;var v=body.linearVelocity;
                    if(float.IsNaN(p.x+p.y+p.z+v.x+v.y+v.z)){bad=true;break;}
                    if(v.sqrMagnitude>cap*cap){v=v.normalized*cap;body.linearVelocity=v;rag10Capped++;}
                    float ground=Rag10Ground(p),low=Rag10Lowest(body,d.shape[i]);
                    // Feet often touch down before the body falls.
                    if(i<=2&&!r.landed76&&low<=ground+.025f&&dt>0){
                        r.landed76=true;
                        float speed76=Mathf.Max(-v.y,(d.now[i].y-p.y)/dt);
                        if(!Valley.Headless&&speed76>.7f)FallSound76(p,speed76);
                    }
                    if(low<ground-.022f){
                        // The streamed road may be missing, and kerbs are only paint here.
                        p.y+=ground-.018f-low;body.position=p;
                        if(v.y<0)v.y=0;
                        float grip=Mathf.Max(0,1-6*dt);v.x*=grip;v.z*=grip;
                        body.linearVelocity=v;
                    }
                    fastest=Mathf.Max(fastest,v.sqrMagnitude);
                    spin=Mathf.Max(spin,body.angularVelocity.sqrMagnitude);
                }
                if(bad){rag10Nan++;Rag10Drop(r);continue;}
                // The solver gives a little at a hard blow; bring the joints back together.
                for(int k2=1;k2<d.count;k2++){
                    int i=d.order[k2],up=d.parent[i];
                    var body=d.body[i];
                    if(i==6||i==7||i==12||i==13){
                        // Knees and elbows are hinges that never open past straight, whatever hit them.
                        var rel=Quaternion.Inverse(d.body[up].rotation)*body.rotation;
                        if(rel.w<0)rel=new Quaternion(-rel.x,-rel.y,-rel.z,-rel.w);
                        var a=d.axis[i];
                        float bend=2*Mathf.Atan2(rel.x*a.x+rel.y*a.y+rel.z*a.z,rel.w)*Mathf.Rad2Deg;
                        if(bend<-3){
                            var hinge=d.body[up].rotation*a;
                            body.rotation=Quaternion.AngleAxis(-3-bend,hinge)*body.rotation;
                            var turning=body.angularVelocity-d.body[up].angularVelocity;
                            float back=Vector3.Dot(turning,hinge);
                            if(back<0)body.angularVelocity-=hinge*back;
                        }
                    }
                    var want=d.body[up].position+d.body[up].rotation*d.joint[i].connectedAnchor;
                    var off=body.position-want;float gap=off.magnitude;
                    if(gap<=.012f)continue;
                    body.position=want+off*(.012f/gap);
                    var drift=body.linearVelocity-d.body[up].GetPointVelocity(want);
                    float apart=Vector3.Dot(drift,off)/gap;
                    if(apart>0)body.linearVelocity-=off*(apart/gap);
                }
                // Closing the joints can put a limb back under the road: raise the whole
                // person by what is left, so nothing is pulled apart again.
                float sunk=0;
                for(int i=0;i<d.count;i++)sunk=Mathf.Max(sunk,Rag10Ground(d.body[i].position)-.02f-Rag10Lowest(d.body[i],d.shape[i]));
                if(sunk>.005f)for(int i=0;i<d.count;i++)d.body[i].position+=Vector3.up*sunk;
                if(r.folk==null)Move10Fence(d.body,d.count);
                for(int i=0;i<d.count;i++){d.now[i]=d.body[i].position;d.nowTurn[i]=d.body[i].rotation;}
                var flat=d.now[0]-r.from;flat.y=0;
                r.thrown=Mathf.Max(r.thrown,flat.magnitude);
                // Once slow and on the ground, take the life out of it.
                if(r.age>2.8f||(r.age>1&&fastest<1)){
                    float drag=r.age>4?5:1.6f;
                    for(int i=0;i<d.count;i++){d.body[i].linearDamping=drag*.6f;d.body[i].angularDamping=drag*3;}
                }
                r.still=fastest<.09f&&spin<2.5f?r.still+dt:0;
                if((r.still>.4f&&r.age>.8f)||r.age>5.6f){
                    for(int i=0;i<d.count;i++){
                        var body=d.body[i];
                        body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;
                        d.was[i]=d.now[i];d.wasTurn[i]=d.nowTurn[i];
                    }
                    r.loose=false;r.frozen=true;r.down=0;r.restedAt=r.age;
                }
            }
        }
        // A car coming at someone lying still wakes them again.
        void Rag10Wake(Rag10Body r){
            if(!r.used||r.loose||r.rising||!r.frozen)return;
            var d=r.doll;
            for(int i=0;i<d.count;i++){d.body[i].isKinematic=false;d.body[i].linearDamping=.05f;d.body[i].angularDamping=.6f;d.body[i].WakeUp();}
            r.loose=true;r.frozen=false;r.age=1;r.still=0;
        }
        // Between two physics steps, onto the skeleton.
        void Rag10Pose(Rag10Body r){
            var d=r.doll;
            float a=r.loose?rag10Alpha:1;
            var hips=Vector3.LerpUnclamped(d.was[0],d.now[0],a);
            d.root.position=new Vector3(hips.x,Mathf.Min(hips.y-.1f,Rag10Ground(hips)),hips.z);
            for(int k=0;k<d.count;k++){
                int i=d.order[k];
                d.bone[i].rotation=Quaternion.SlerpUnclamped(d.wasTurn[i],d.nowTurn[i],a)*d.rest[i];
                if(i==0)d.hips.position=hips;
            }
        }
        // Limb speed of a standing or walking rig, from two drawn frames.
        void Rag10Watch(CastRig rig){
            var d=Rag10DollFor(rig);
            if(d==null)return;
            float dt=Valley.Time-d.seenAt;
            Vector3 whole=default;
            for(int i=0;i<d.count;i++){
                var p=d.bone[i].position;
                var v=dt>0&&dt<.2f?(p-d.seen[i])/dt:Vector3.zero;
                d.swing[i]=v;d.seen[i]=p;
            }
            whole=d.swing[0];
            for(int i=0;i<d.count;i++)d.swing[i]-=whole;
            d.seenAt=Valley.Time;
        }

        // ---------------------------------------------------------- getting up
        void Rag10Aim(Transform bone,Transform child,Vector3 want){
            if(!bone||!child)return;
            bone.rotation=Quaternion.FromToRotation(child.position-bone.position,want)*bone.rotation;
        }
        void Rag10KeepKey(Rag10Body r,int key){
            var joints=r.skeleton.joints;
            for(int i=0;i<joints.Length&&i<128;i++)if(joints[i])r.q[key*128+i]=joints[i].localRotation;
            var d=r.doll;
            r.at[key]=d.hips.position;r.turn[key]=d.hips.rotation;
        }
        // Roll off the low elbow, sit up, or push off both palms.
        void Rag10Rise(Rag10Body r){
            if(r==null||!r.used||r.rising)return;
            if(r.loose){r.age=99;Rag10Settle(0);}
            var d=r.doll;
            Rag10Pose(r);
            Rag10Park(r);                      // the bodies are not needed while they get up
            d.hips.SetPositionAndRotation(d.now[0],d.nowTurn[0]*d.rest[0]);
            Rag10KeepKey(r,0);
            var chest=d.nowTurn[2]*Vector3.forward;
            r.faceUp=chest.y>0;
            var shoulder=d.nowTurn[2]*Vector3.right;
            r.hit132Side=Mathf.Abs(shoulder.y)>.58f&&Mathf.Abs(chest.y)<.55f?(shoulder.y<0?1:-1):0;
            var along=r.head.position-d.now[0];along.y=0;
            if(along.sqrMagnitude<.04f)along=d.root.forward;
            along.Normalize();
            var forward=r.hit132Side!=0?Vector3.ProjectOnPlane(chest,Vector3.up).normalized:r.faceUp?-along:along;
            var side=Vector3.Cross(Vector3.up,forward);
            r.yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
            var spot=d.now[0];
            float ground=Rag10Ground(spot);
            var turn=Quaternion.Euler(0,r.yaw,0);
            bool playable=d.root==activePerson?.body;
            var set=playable?folk9Library.players[r.female]:folk9Library.sets[r.female];
            var idle=set[playable?"own_idle":"idle_neutral_01"];
            var pose=folk9Blend;
            // key 1
            d.root.SetPositionAndRotation(new Vector3(spot.x,ground,spot.z),turn);
            pose.Begin();pose.Add(idle,.1f,1);pose.Apply(r.skeleton);
            var up=Vector3.up;
            if(r.hit132Side!=0){
                var low=side*r.hit132Side;
                int hand=r.hit132Side<0?0:1;
                d.hips.position=new Vector3(spot.x,ground+.22f,spot.z);
                Rag10Limbs(r,up*.72f+low*.55f+forward*.27f,up,forward*.7f+up*.24f,-up-forward*.31f,
                    forward*.58f-up*.45f,-up+forward*.35f,side,.24f);
                Rag10Aim(d.bone[10+hand],d.bone[12+hand],low*.3f-up);
                Rag10Aim(d.bone[12+hand],d.end[12+hand],-up+forward*.42f);
                Rag10Aim(d.bone[4+hand],d.bone[6+hand],forward+low*.52f-up*.18f);
                Rag10Aim(d.bone[6+hand],d.bone[8+hand],-forward*.6f-low*.7f-up*.22f);
            }else if(r.faceUp){
                d.hips.position=new Vector3(spot.x,ground+.14f,spot.z);
                Rag10Limbs(r,(up-forward*.12f),(up+forward*.1f),forward*.72f+up*.7f,forward*.45f-up*.9f,
                    -forward*.45f-up*.9f,-forward*.15f-up,side,.22f);
            }else{
                d.hips.position=new Vector3(spot.x,ground+.5f,spot.z);
                Rag10Limbs(r,forward+up*.18f,forward+up*.5f,-up+forward*.1f,-forward-up*.04f,
                    -up+forward*.12f,-up+forward*.05f,side,.12f);
            }
            Rag10Fit(r);Rag10KeepKey(r,1);
            // key 2: down on the haunches. key 3: standing.
            for(int key=2;key<4;key++){
                d.root.SetPositionAndRotation(new Vector3(spot.x,ground,spot.z),turn);
                pose.Begin();pose.Add(key==2?set[playable?"own_crouch_idle":"crouch_idle"]:idle,key==2?0:.1f,1);pose.Apply(r.skeleton);
                if(!playable&&key==2&&!set.clips.ContainsKey("crouch_idle")){
                    d.hips.position+=Vector3.down*.42f;
                    Rag10Limbs(r,up+forward*.5f,up+forward*.2f,forward+up*.1f,-up-forward*.3f,-up+forward*.3f,-up+forward,side,.14f);
                }
                Rag10Fit(r);Rag10KeepKey(r,key);
            }
            r.rising=true;r.rise=0;r.frozen=false;r.loose=false;
        }
        void Rag10Limbs(Rag10Body r,Vector3 spine,Vector3 neck,Vector3 thigh,Vector3 shin,Vector3 upper,Vector3 fore,Vector3 side,float spread){
            var d=r.doll;
            Rag10Aim(d.bone[1],d.bone[2],spine);
            Rag10Aim(d.bone[2],d.end[2],spine+(neck-spine)*.3f);
            for(int s=0;s<2;s++){
                float out_=s==0?-spread:spread;
                Rag10Aim(d.bone[4+s],d.bone[6+s],thigh.normalized+side*out_*.6f);
                Rag10Aim(d.bone[6+s],d.bone[8+s],shin);
                Rag10Aim(d.bone[8+s],d.end[8+s],Vector3.ProjectOnPlane(d.root.forward,Vector3.up)-Vector3.up*.3f);
                Rag10Aim(d.bone[10+s],d.bone[12+s],upper.normalized+side*out_);
                Rag10Aim(d.bone[12+s],d.end[12+s],fore.normalized+side*out_*.5f);
            }
        }
        // Lowest joint clearance of the posed skeleton above the ground.
        float Rag10Clearance(Rag10Body r){
            var d=r.doll;float ground=Rag10Ground(d.hips.position);
            float low=d.hips.position.y-.09f;
            low=Mathf.Min(low,r.head.position.y-.06f);
            for(int s=0;s<2;s++){
                low=Mathf.Min(low,d.bone[6+s].position.y-.055f);        // knee
                low=Mathf.Min(low,d.bone[8+s].position.y-.075f);        // ankle
                if(d.end[8+s])low=Mathf.Min(low,d.end[8+s].position.y-.02f);
                low=Mathf.Min(low,d.bone[12+s].position.y-.04f);
                if(d.end[12+s])low=Mathf.Min(low,d.end[12+s].position.y-.035f);
            }
            return low-ground;
        }
        void Rag10Fit(Rag10Body r){
            float c=Rag10Clearance(r);
            if(c<0)r.doll.hips.position+=Vector3.up*(-c);
        }
        const float Rag10Rise1=1.15f,Rag10Rise2=.85f,Rag10Rise3=1f;
        // Returns true when they are on their feet.
        bool Rag10Rising(Rag10Body r,float dt){
            var d=r.doll;
            r.rise+=dt;
            int a;float t;
            if(r.rise<Rag10Rise1){a=0;t=r.rise/Rag10Rise1;}
            else if(r.rise<Rag10Rise1+Rag10Rise2){a=1;t=(r.rise-Rag10Rise1)/Rag10Rise2;}
            else{a=2;t=Mathf.Clamp01((r.rise-Rag10Rise1-Rag10Rise2)/Rag10Rise3);}
            t=Mathf.SmoothStep(0,1,t);
            var joints=r.skeleton.joints;
            for(int i=0;i<joints.Length&&i<128;i++)if(joints[i])joints[i].localRotation=Quaternion.Slerp(r.q[a*128+i],r.q[(a+1)*128+i],t);
            var hips=Vector3.Lerp(r.at[a],r.at[a+1],t);
            d.root.SetPositionAndRotation(new Vector3(hips.x,Rag10Ground(hips),hips.z),Quaternion.Euler(0,r.yaw,0));
            d.hips.SetPositionAndRotation(hips,Quaternion.Slerp(r.turn[a],r.turn[a+1],t));
            Rag10Fit(r);
            if(r.rise<Rag10Rise1+Rag10Rise2+Rag10Rise3)return false;
            r.risen=true;
            return true;
        }
    }
}
