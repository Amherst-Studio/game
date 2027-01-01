using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Amherst {
    public sealed partial class Homecoming {
        // Unity supplies the overlap vectors and both IK solves. Only the wrist and pole
        // controls change here. Shape dimensions are in the fitted avatar's local metres.
        sealed class PatrolContact : PatrolRig.IContact {
            readonly Scene scene;
            readonly Transform space,ribs,hips,gear;
            readonly Matrix4x4 ribBind,hipBind,gearBind;
            readonly PatrolRig rig;
            readonly BodySide left,right;
            readonly bool bo;
            readonly Shape forearm,hand,elbow,palm,finger;
            readonly Volume[] body=new Volume[10];
            Matrix4x4 local,world;
            readonly struct Shape {
                internal readonly Collider collider;
                readonly float radius,line;
                internal Shape(GameObject host,float r,float halfLine=0){
                    radius=r;line=halfLine;
                    if(halfLine>0){
                        var c=host.AddComponent<CapsuleCollider>();
                        c.radius=r;c.height=2*(r+halfLine);collider=c;
                    }else{
                        var c=host.AddComponent<SphereCollider>();c.radius=r;collider=c;
                    }
                }
                internal Vector3 Extents(Quaternion rotation){
                    var axis=rotation*Vector3.up*line;
                    return new Vector3(radius+Mathf.Abs(axis.x),radius+Mathf.Abs(axis.y),radius+Mathf.Abs(axis.z));
                }
            }
            struct Volume {
                internal Shape shape;
                internal Vector3 offset,center,extent;
                internal Quaternion rotation;
                internal void Place(Matrix4x4 frame,Quaternion orientation){
                    center=frame.MultiplyPoint3x4(offset);
                    rotation=orientation;
                    extent=shape.Extents(orientation);
                }
            }
            internal PatrolContact(CastRig actor,bool isBo){
                bo=isBo;
                space=actor.person.animator.transform;
                rig=actor.person.patrol=space.GetComponent<PatrolRig>();
                if(!rig)throw new InvalidOperationException("Missing patrol rig");
                left=actor.left;right=actor.right;
                rig.left.limitTargetSpeed=rig.right.limitTargetSpeed=!bo;
                var parts=actor.body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var shirt=Array.Find(parts,s=>s.name.EndsWith("_uniform",StringComparison.Ordinal));
                var belt=Array.Find(parts,s=>s.name.Contains("_Belt_Webbing"));
                var bones=shirt.bones;var bind=shirt.sharedMesh.bindposes;
                int hi=Array.FindIndex(bones,b=>b.name=="spine_04");
                int lo=Array.FindIndex(bones,b=>b.name=="spine_01");
                if(lo<0)lo=Array.FindIndex(bones,b=>b.name=="pelvis");
                var mounts=belt.bones;
                int support=Array.FindIndex(mounts,b=>b.name=="spine_01"||b.name=="Equipment support");
                if(hi<0||lo<0||support<0)throw new InvalidOperationException("Missing patrol attachment");
                ribs=bones[hi];hips=bones[lo];gear=mounts[support];
                var fromBody=shirt.transform.worldToLocalMatrix*space.localToWorldMatrix;
                ribBind=bind[hi]*fromBody;hipBind=bind[lo]*fromBody;
                gearBind=belt.sharedMesh.bindposes[support]*belt.transform.worldToLocalMatrix*space.localToWorldMatrix;

                // These are query shapes only. Keep them out of the town's physics and raycasts.
                scene=SceneManager.CreateScene("Patrol contact "+Guid.NewGuid().ToString("N"),
                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                var host=new GameObject("Patrol query shapes");
                SceneManager.MoveGameObjectToScene(host,scene);
                forearm=new Shape(host,bo?.060f:.049f,bo?.083f:.078f);
                hand=new Shape(host,bo?.049f:.042f,bo?.054f:.050f);
                elbow=new Shape(host,bo?.066f:.051f);
                palm=new Shape(host,bo?.060f:.050f);
                finger=new Shape(host,bo?.045f:.040f);
                // Capsule pairs in order from chest to hips, followed by the two belt attachments.
                void Pair(int i,float radius,float halfLine,float x,float y,float z){
                    var shape=new Shape(host,radius,halfLine);
                    body[i]=new Volume{shape=shape,offset=new Vector3(-x,y,z)};
                    body[i+1]=new Volume{shape=shape,offset=new Vector3(x,y,z)};
                }
                if(bo){
                    Pair(0,.157f,.047f,.055f,1.255f,.042f);
                    Pair(2,.159f,.061f,.068f,1.122f,.051f);
                    Pair(4,.161f,.014f,.103f,1.015f,.024f);
                    Pair(6,.151f,.067f,.089f,.866f,.014f);
                }else{
                    // Include the extra 30 mm of lateral clearance needed for Vivian's medic pouch.
                    Pair(0,.112f,.061f,.076f,1.267f,.033f);
                    Pair(2,.123f,.064f,.083f,1.148f,.035f);
                    Pair(4,.148f,.022f,.124f,1.047f,.018f);
                    Pair(6,.135f,.078f,.100f,.881f,.013f);
                }
                body[8]=new Volume{shape=new Shape(host,.087f,.061f),offset=bo?
                    new Vector3(-.145f,1.091f,.144f):new Vector3(-.145f,1.116f,.142f)};
                body[9]=new Volume{shape=new Shape(host,.098f,.023f),offset=bo?
                    new Vector3(.145f,1.032f,.144f):new Vector3(.145f,1.045f,.139f)};
                rig.contact=this;
            }
            public void Dispose(){
                if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            }
            void Place(int start,int end,Matrix4x4 frame){
                var orientation=frame.rotation;
                for(int i=start;i<end;i++)body[i].Place(frame,orientation);
            }
            Vector3 Push(Shape probe,Vector3 center,Quaternion rotation,int side){
                var extent=probe.Extents(rotation);
                var correction=Vector3.zero;
                for(int i=side;i<body.Length;i+=2){
                    ref readonly var other=ref body[i];
                    var at=center+correction;
                    var gap=at-other.center;var reach=extent+other.extent;
                    // Conservative bounds reject only pairs that cannot overlap.
                    if(Mathf.Abs(gap.y)>reach.y||Mathf.Abs(gap.x)>reach.x||Mathf.Abs(gap.z)>reach.z)continue;
                    if(!Physics.ComputePenetration(probe.collider,at,rotation,other.shape.collider,
                        other.center,other.rotation,out var direction,out var distance))continue;
                    // Prefer sliding out around the belt to lifting the arm straight up.
                    direction.y*=.2f;
                    direction.x=(side==0?-1:1)*Mathf.Max(.32f,Mathf.Abs(direction.x));
                    correction+=direction.normalized*(distance+.0015f);
                }
                return correction;
            }
            static Vector3 Stronger(Vector3 a,Vector3 b)=>a.sqrMagnitude>b.sqrMagnitude?a:b;
            Vector3 Point(Transform t)=>local.MultiplyPoint3x4(t.position);
            bool Guide(BodySide limb,PatrolRig.Side controls,int side){
                var shoulder=Point(limb.upper);var bend=Point(limb.lower);var wrist=Point(limb.wrist);
                var knuckle=Point(limb.digits[2,0]);var tip=Point(limb.digits[2,2]);
                var pole=Push(elbow,bend,Quaternion.identity,side);
                var sleeve=Push(elbow,Vector3.Lerp(shoulder,bend,.77f),Quaternion.identity,side);
                pole=Stronger(pole,sleeve/.77f);
                var fore=Push(forearm,Vector3.Lerp(bend,wrist,.49f),Quaternion.FromToRotation(Vector3.up,wrist-bend),side);
                var end=Push(hand,(wrist+tip)*.5f,Quaternion.FromToRotation(Vector3.up,tip-wrist),side);
                end=Stronger(end,Push(palm,knuckle,Quaternion.identity,side));
                end=Stronger(end,Push(finger,tip,Quaternion.identity,side));
                if(pole.sqrMagnitude<1e-6f&&fore.sqrMagnitude<1e-6f&&end.sqrMagnitude<1e-6f)return false;
                var delta=Stronger(Stronger(end,fore*1.12f),pole*.67f);
                var lift=Stronger(pole,fore*.86f);
                var ik=controls.constraint;
                ik.data.target.position=world.MultiplyPoint3x4(wrist+Vector3.ClampMagnitude(delta,.105f));
                ik.data.hint.position=world.MultiplyPoint3x4(bend+Vector3.ClampMagnitude(lift,.090f));
                ik.data.hintWeight=1;ik.weight=1;
                return true;
            }
            public void Evaluate(PlayableGraph graph){
                local=space.worldToLocalMatrix;world=space.localToWorldMatrix;
                Place(0,2,local*ribs.localToWorldMatrix*ribBind);
                Place(2,8,local*hips.localToWorldMatrix*hipBind);
                Place(8,10,local*gear.localToWorldMatrix*gearBind);
                bool a=Guide(left,rig.left,0),b=Guide(right,rig.right,1);
                if(!a&&!b)return;
                try{
                    rig.builder.SyncLayers();
                    graph.Evaluate(0);
                }finally{rig.RestoreTargets();}
            }
        }
    }
}
