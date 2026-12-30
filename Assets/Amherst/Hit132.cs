using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Hit132Step=.23f,Hit132Catch=2*Hit132Step,Hit132Limp=4.2f;
        sealed partial class Folk {
            internal Hit132Motion hit132;
        }
        sealed class Hit132Motion {
            internal Folk folk;
            internal int id,frame,side;
            internal float age,force,height,travel;
            internal Vector3 way,wall,normal;
            internal bool active,local,blocked,back,Weight134Wound;
            internal bool Weight134Feet;
            internal bool Balancing=>age<Hit132Catch||Weight134Feet&&age<1.25f&&folk!=null&&
                (folk.Weight134Walk.body.Recovering||folk.Weight134Walk.body.Falling);
            internal void Clear(){
                if(folk!=null&&folk.hit132==this){folk.hit132=null;folk.bump=0;}
                active=Weight134Feet=false;folk=null;
            }
        }
        readonly Hit132Motion[] hit132Pool={
            new Hit132Motion(),new Hit132Motion(),new Hit132Motion(),
            new Hit132Motion(),new Hit132Motion(),new Hit132Motion()
        };
        Hit132Motion hit132Mine;
        static Vector3 Hit132World(Vector2 v)=>new Vector3(v.x,0,-v.y);

        Hit132Motion Hit132Begin(Folk f,Vector3 way,float force,float height){
            if(f!=null&&(!f.alive||(f.wear&Child22)!=0||f.rag!=null||f.coop29Down>0||Guns27Dead(f)||
                f.state==FolkState.Sitting||f.park100!=null))return null;
            bool local=f==null;
            way.y=0;
            if(way.sqrMagnitude<.0001f)return null;
            way.Normalize();
            Hit132Motion pick=null;
            foreach(var h in hit132Pool){
                if(h.active&&h.folk==f){pick=h;break;}
                if(!h.active)pick=h;
            }
            if(pick==null)return null;
            pick.Clear();
            var forward=Hit132World(Direction(local?bodyAngle:f.heading));
            pick.active=true;pick.local=local;pick.folk=f;
            pick.id=local?traveler:f.id;
            pick.way=way;pick.force=Mathf.Clamp(force,.5f,3.8f);
            pick.height=height;
            pick.side=Vector3.Dot(Vector3.Cross(Vector3.up,forward),way)>.05f?-1:1;
            pick.back=Vector3.Dot(forward,way)>.45f;
            pick.age=0;pick.frame=-1;pick.blocked=false;
            pick.normal=default;pick.Weight134Wound=false;
            if(local)hit132Mine=pick;
            else{
                f.hit132=pick;
                pick.travel=Mathf.Clamp(force*.27f,.16f,.79f);
                pick.Weight134Feet=Weight134Bump(f,pick);
                f.bump=Hit132Catch;f.bumpWay=Move10Map(way);
            }
            return pick;
        }

        void Hit132Clear(){
            foreach(var h in hit132Pool)h.Clear();
            hit132Mine=null;
        }

        void Hit132Advance(float dt){
            if(dt<=0)return;
            foreach(var h in hit132Pool){
                if(!h.active)continue;
                var f=h.folk;
                if(h.age>=Hit132Limp||f!=null&&(!f.alive||f.id!=h.id||f.hit132!=h||f.rag!=null||
                    f.coop29Down>0||(f.wear&Child22)!=0||Guns27Dead(f)||!Coop29OwnCrowd)||
                    h.local&&(!walking||h.id!=traveler||m10Doll!=null||street13Outcome!=0)){
                    if(h==hit132Mine)hit132Mine=null;
                    h.Clear();continue;
                }
                if(f!=null&&h.age==0)Hit132Wall(h,data.World(f.map,f.lift));
                bool catchStep=h.Balancing;
                h.age+=dt;
                if(f!=null&&catchStep&&h.Weight134Feet)Weight134CatchPerson(f,h,dt);
            }
        }
        void Hit132Wall(Hit132Motion h,Vector3 at){
            var chest=at+Vector3.up*1.24f;
            float reach=h.travel+.48f;
            if(Physics.Raycast(chest,h.way,out var hit,reach,Physics.DefaultRaycastLayers&~(1<<Rag10Layer),
                QueryTriggerInteraction.Ignore)&&Mathf.Abs(hit.normal.y)<.45f){
                h.wall=hit.point;h.normal=hit.normal;
                h.travel=Mathf.Min(h.travel,Mathf.Max(0,hit.distance-.32f));
            }else if(town.InBuilding(Move10Map(at+h.way*reach))){
                // Distant streamed facades can have a footprint before a collider.
                float lo=0,hi=reach;
                for(int i=0;i<5;i++){
                    float mid=(lo+hi)*.5f;
                    if(town.InBuilding(Move10Map(at+h.way*mid)))hi=mid;else lo=mid;
                }
                h.wall=chest+h.way*hi;h.normal=-h.way;
                h.travel=Mathf.Min(h.travel,Mathf.Max(0,lo-.32f));
            }
        }

        static void Hit132Arm(BodySide arm,Vector3 goal,Vector3 pole,float w){
            if(w<=0)return;
            Reach(arm.upper,arm.lower,arm.wrist,Vector3.Lerp(arm.wrist.position,goal,w),pole);
        }
        static void Hit132Brace(Hit132Motion h,CastRig rig,BodySide arm,float w){
            var at=arm.upper.position;
            var outwards=rig.body.right*arm.sign;
            var pole=outwards*.54f-Vector3.up-rig.body.forward*.3f;
            var goal=at+outwards*.33f-Vector3.up*.28f-h.way*.22f;
            float contact=0;
            if(h.normal!=default){
                float gap=Vector3.Dot(at-h.wall,h.normal);
                if(gap<.65f&&gap>0){
                    var palm=at-h.normal*(gap-.065f)+Vector3.ProjectOnPlane(outwards,h.normal)*.08f;
                    contact=Mathf.Clamp01((.65f-gap)*6)*Mathf.SmoothStep(0,1,h.age/.08f)*Mathf.SmoothStep(1,0,(h.age-.34f)/.15f);
                    goal=Vector3.Lerp(goal,palm,contact);
                }
            }
            Hit132Arm(arm,goal,pole,Mathf.Max(w,contact));
            if(contact<=0)return;
            var fingers=arm.digits;
            var palmFrame=Quaternion.LookRotation(fingers[2,0].position-arm.wrist.position,
                fingers[1,0].position-fingers[4,0].position);
            var up=Vector3.ProjectOnPlane(Vector3.up,h.normal);
            var want=Quaternion.LookRotation(up,Vector3.Cross(h.normal,up)*arm.sign);
            arm.wrist.rotation=Quaternion.Slerp(arm.wrist.rotation,want*Quaternion.Inverse(palmFrame)*arm.wrist.rotation,contact);
        }
        void Hit132Pose(Hit132Motion h,CastRig rig,float phase){
            if(h==null||!h.active||h.frame==Time.frameCount||rig==null)return;
            h.frame=Time.frameCount;
            float t=h.age;
            var body=rig.body;var right=body.right;var forward=body.forward;
            bool playerBody=h.local;
            float light=playerBody?.62f:1;
            float blend=Mathf.SmoothStep(0,1,(t+.012f)/.075f);
            float recoil=blend*Mathf.SmoothStep(1,0,(t-.095f)/.42f)*light;
            float hold=Mathf.SmoothStep(0,1,(t-.34f)/.32f)*Mathf.SmoothStep(1,0,(t-1.22f)/.72f)*light;
            float limp=Mathf.SmoothStep(0,1,(t-.44f)/.22f)*Mathf.SmoothStep(1,0,(t-1.3f)/2.9f)*light;
            if(playerBody&&!h.Weight134Wound)limp=hold=0;
            var axis=Vector3.Cross(Vector3.up,h.way);
            float tilt=(7+5*h.force)*recoil;
            float twist=(h.side*11+8*Vector3.Dot(right,h.way))*recoil;
            float favor=limp*(.5f+.5f*h.side*Mathf.Sin(phase*2*Mathf.PI));
            rig.spine.rotation=Quaternion.AngleAxis(tilt,axis)*Quaternion.AngleAxis(twist,Vector3.up)*
                Quaternion.AngleAxis((h.height<1.2f?18:7)*hold,right)*
                Quaternion.AngleAxis(h.side*6*favor,forward)*rig.spine.rotation;
            if(recoil>0){
                rig.head.rotation=Quaternion.AngleAxis((h.height>1.5f?11:-6)*recoil,axis)*rig.head.rotation;
                if(h.local&&Weight134Brace>0)Weight134Hands(rig,walker,Weight134Self);
                else if(!playerBody){
                    Hit132Brace(h,rig,rig.left,recoil);
                    Hit132Brace(h,rig,rig.right,recoil);
                }
            }
            bool occupied=h.local&&(arms29Held!=0||guns27Aiming||street13Swing>=0||fight30Stomp>=0);
            if(hold>0&&!occupied){
                var arm=h.side<0?rig.left:rig.right;
                var face=h.back?-forward:forward;
                var goal=h.height>1.5f?rig.head.position+right*(h.side*.085f)+face*.085f:
                    h.height<.86f?Vector3.Lerp(arm.thigh.position,arm.knee.position,.34f)+forward*.1f:
                    Vector3.Lerp(rig.pelvis.position,(rig.left.upper.position+rig.right.upper.position)*.5f,
                        Mathf.InverseLerp(.92f,1.46f,h.height))+face*.15f+right*(h.side*(h.back?.15f:.075f));
                Hit132Arm(arm,goal,right*(h.side*.55f)-Vector3.up-forward*.35f,hold);
            }
            if(h.local&&Weight134Lost>0)Weight134Protect(rig,walker);
        }
    }
}
