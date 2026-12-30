using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool Selfie132Face(Transform head)=>Selfie132Filming&&activePerson!=null&&head==activePerson.head;
        bool Selfie132Arm=>Selfie132Filming&&walking&&!Board18Busy&&!aboard14&&!Coop16Riding&&
            !Bike29Riding&&!TriumphRiding&&!Lake27Mounted&&!Move10Busy&&!Move10Limp&&!Swim21Swimming&&
            !heat21Gave&&street13Outcome==0&&street13Swing<0&&fight30Stomp<0&&arms29Held==0&&
            !Knife20Drawn&&!street13Bat&&!Shelter28Hands&&!Guns27HandsFull;

        float selfie132Extension=1;

        bool Selfie132Hand(CastRig rig,float dt){
            if(!Selfie132Filming){selfie132Weight=0;return false;}
            hold14=0;
            if(slab14&&slab14.gameObject.activeSelf)slab14.gameObject.SetActive(false);
            if(!Selfie132Arm){selfie132Weight=0;return true;}
            selfie132Weight=Mathf.MoveTowards(selfie132Weight,1,dt*4.5f);
            Selfie132Reach(rig,selfie132Weight,selfie132Extension);
            return true;
        }

        static void Selfie132Reach(CastRig rig,float weight,float extension){
            float w=Mathf.SmoothStep(0,1,weight);
            var f=rig.body.forward;
            var r=rig.body.right;
            var u=Vector3.up;
            var hand=rig.right;
            // A little elbow flex keeps the hand steady through the walk cycle.
            var toward=(f+u*.22f+r*.04f).normalized;
            Arms29Collar(rig,hand,toward,14*w);
            var goal=hand.upper.position+toward*(ArmLength79(hand)*Mathf.Lerp(.42f,.96f,extension));
            Grip77(hand,goal,r*.65f-u,f,u,.014f,w);
        }

        void Selfie132Look(CastRig rig){
            if(!Selfie132Filming||Board18Busy||Move10Limp||guns27Aiming||heat21Gave)return;
            Vector3 forward=rig.head.rotation*rig.face61*Vector3.forward;
            Vector3 toward=walking?(selfie132Tracked?selfie132Eye-EyesTalk32(rig):rig.body.forward+Vector3.up*.1f)
                :car.TransformDirection(new Vector3(.16f,-.055f,.56f));
            if(Vector3.Dot(forward,toward)<.15f)return;
            var turn=Quaternion.FromToRotation(forward,toward);
            var head=Quaternion.RotateTowards(Quaternion.identity,turn,walking?18:6);
            rig.head.rotation=head*rig.head.rotation;
            var eyes=Quaternion.RotateTowards(Quaternion.identity,turn*Quaternion.Inverse(head),11);
            rig.left.Look(eyes);rig.right.Look(eyes);
        }

        RaycastHit[] selfie132Hits;
        float Selfie132Clearance(Vector3 origin,Vector3 ray,float range){
            var p=Move10Map(origin);
            var step=Move10Map(ray);
            float scale=step.magnitude;
            if(scale>.01f&&rooms19Room==null){
                var d=step/scale;
                float plane=range*scale;
                float left=town.CameraRange(p,d,plane,true);
                left=GalleryRange(p,d,plane,left);
                left=Neighborhood.RidgeRange(p,d,plane,left);
                left=Neighborhood.EastRange(p,d,plane,left);
                range=Store30.CameraRange(p,d,left)/scale;
            }
            float best=range;
            if(rooms19Room!=null){
                var room=rooms19Room.room;
                for(float t=.06f;t<=range+.06f;t+=.06f){
                    var v=origin+ray*t;
                    var local=room.Local(Move10Map(v));
                    if(!room.Airy(local.x,local.y,v.y-walker.position.y)){best=t-.06f;break;}
                }
            }else{
                best=town.Guns27Built(origin,ray,0,range);
                var hit=new Guns27Hit();
                Guns27Cars(origin-Vector3.up*.42f,ray,0,range,ref best,ref hit);
            }
            // The parked player car may have no active physics body.
            if(!Summon124Moving&&rooms19Room==null){
                var f=WorldData.Direction(parkedHeading);
                Guns27Box(origin,ray,car.position+car.forward*OwnOffset78,f,
                    OwnLength78+.12f,OwnWidth78+.12f,0,ref best,2.1f);
            }
            return Selfie138Sweep(origin,ray,best,range);
        }

        float Selfie138Sweep(Vector3 origin,Vector3 ray,float best,float range){
            selfie132Hits??=new RaycastHit[12];
            int count=Physics.SphereCastNonAlloc(origin,.086f,ray,selfie132Hits,best,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count==selfie132Hits.Length)return 0;
            for(int i=0;i<count;i++){
                ref var h=ref selfie132Hits[i];
                if(!h.collider.transform.IsChildOf(walker))best=Mathf.Min(best,h.distance);
            }
            return best<range?Mathf.Max(0,best-.065f):range;
        }

        bool Selfie132Aim(){
            var rig=activePerson;
            if(rig==null||!rig.body.gameObject.activeInHierarchy||Move10Limp||Board18Busy||
               street13Outcome!=0||heat21Gave||Swim21Swimming&&swim21Dive>.35f){
                selfie132Tracked=false;return false;
            }
            bool mounted=!walking||Coop16Riding;
            var frame=!walking?car:rig.body;
            var up=mounted?frame.up:Vector3.up;
            var eyes=EyesTalk32(rig);
            var front=Vector3.ProjectOnPlane(frame.forward,up).normalized;
            if(front.sqrMagnitude<.9f)return false;
            var side=Vector3.Cross(up,front);
            // Stay inside the seat bay even when the car has only a solid hull collider.
            int seat=Coop16Riding?Coop29SeatNumber(coop16Seat):1;
            float inward=seat==1?.09f:-.09f;
            var arm=mounted?front*.38f+side*inward-up*.025f:front*1.21f+side*.22f+up*.135f;
            // Smooth the head in body space so a moving car never leaves the camera behind.
            var local=frame.InverseTransformPoint(eyes);
            float ease=1-Mathf.Exp(-12*Mathf.Clamp(Time.unscaledDeltaTime,.08f,.2f));
            if(!selfie132Tracked||mounted!=selfie132Mounted)selfie132Focus=local;
            else selfie132Focus=Vector3.Lerp(selfie132Focus,local,ease);
            selfie132Mounted=mounted;
            var focus=eyes+Vector3.ClampMagnitude(frame.TransformPoint(selfie132Focus)-eyes,.07f);
            var desired=focus+arm;
            if(selfie132Tracked&&!mounted)desired+=Vector3.ClampMagnitude((selfie132Eye-desired)*.18f,.09f);
            var ray=(desired-eyes).normalized;
            float distance=(desired-eyes).magnitude;
            if(mounted){
                // The map's car boxes include the seat. Sweep actual cabin obstacles instead.
                distance=Mathf.Min(distance,.41f);
                distance=Selfie138Sweep(eyes,ray,distance,distance);
            }else distance=Selfie132Clearance(eyes,ray,distance);
            for(int i=0;i<face127Live.Count;i++){
                var head=face127Live[i].head;
                if(!head||head==rig.head)continue;
                var at=head.position;
                if((eyes-at).sqrMagnitude>5)continue;
                if((eyes-at).sqrMagnitude<.095f){distance=0;break;}
                Guns27Post(eyes,ray,at-Vector3.up*.65f,.32f,1.05f,0,ref distance);
            }
            selfie132Extension=Mathf.InverseLerp(.26f,.69f,distance);
            if(distance<.24f){selfie132Tracked=false;return false;}
            selfie132Eye=eyes+ray*distance;
            selfie132Tracked=true;
            float drop=Mathf.Min(mounted?.105f:.19f,distance*.16f);
            var direction=Vector3.Lerp(eyes,focus,Mathf.Clamp01(distance)) - up*drop - selfie132Eye;
            selfie132Camera.transform.SetPositionAndRotation(selfie132Eye,Quaternion.LookRotation(direction,up));
            selfie132Camera.fieldOfView=mounted?82:Mathf.Lerp(80,60,Mathf.InverseLerp(.3f,1,distance));
            return true;
        }
    }
}
