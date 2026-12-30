using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Hit132Step=.23f,Hit132Catch=2*Hit132Step,Hit132Limp=4.2f;
        sealed partial class Folk {
            internal Hit132Motion hit132;
            internal int hit132Fall,hit132Packet;
            internal float hit132Until,hit132Speed;
            internal bool hit132Jog;
        }
        sealed partial class Street13Officer {
            internal Hit132Motion hit132;
            internal int hit132Fall,hit132Packet;
        }
        sealed class Hit132Motion {
            internal Folk folk;
            internal Street13Officer cop;
            internal Coop16Guest peer;
            internal CastRig rig;
            internal int id,frame,lead,step,side,code;
            internal float age,force,height,travel,curb,stamp;
            internal Vector3 way,wall,normal,left,right,from,to;
            internal bool active,mirror,local,blocked,back,Weight134Wound;
            internal readonly Vector3[] last=new Vector3[Rag10Parts],previous=new Vector3[Rag10Parts];
            internal float sample;
            internal bool Weight134Feet;
            internal bool Balancing=>age<Hit132Catch||Weight134Feet&&age<1.25f&&folk!=null&&
                (folk.Weight134Walk.body.Recovering||folk.Weight134Walk.body.Falling);
            internal void Clear(){
                if(folk!=null&&folk.hit132==this){folk.hit132=null;folk.bump=0;}
                if(cop!=null&&cop.hit132==this)cop.hit132=null;
                active=Weight134Feet=false;folk=null;cop=null;peer=null;rig=null;
            }
        }
        readonly Hit132Motion[] hit132Pool={
            new Hit132Motion(),new Hit132Motion(),new Hit132Motion(),
            new Hit132Motion(),new Hit132Motion(),new Hit132Motion()
        };
        Hit132Motion hit132Mine;
        int hit132ShotFrame=-1;
        Vector3 hit132Shot;

        static Vector3 Hit132World(Vector2 v)=>new Vector3(v.x,0,-v.y);
        static int Hit132Sector(Vector3 way)=>Mathf.RoundToInt(Mathf.Atan2(way.x,way.z)*8/Mathf.PI)&15;
        static Vector3 Hit132Way(int code)=>Hit132World(Direction((code&15)*Mathf.PI/8));
        static int Hit132FallCode(Vector3 push){
            float speed=new Vector2(push.x,push.z).magnitude;
            return speed<.01f?0:Hit132Sector(push)|(Mathf.Clamp(Mathf.RoundToInt(speed*2),1,15)<<4);
        }
        static Vector3 Hit132Push(int code)=>code==0?Vector3.zero:Hit132Way(code)*((code>>4)*.5f)+Vector3.up*.6f;
        static int Hit132Code(Vector3 way,float height,float force,int side)=>
            Hit132Sector(way)|(height<.86f?0:height<1.19f?16:height<1.51f?32:48)|(force>1.55f?64:0)|(side>0?128:0);
        static float Hit132Height(int code)=>((code>>4)&3) switch{0=>.69f,1=>1.04f,2=>1.33f,_=>1.58f};

        Hit132Motion Hit132Begin(Folk f,Street13Officer o,Vector3 way,float force,float height,
            int side=0,bool mirror=false,Coop16Guest peer=null){
            if(f!=null&&(!f.alive||(f.wear&Child22)!=0||f.rag!=null||f.coop29Down>0||Guns27Dead(f)||
                f.state==FolkState.Sitting||f.park100!=null))return null;
            if(o!=null&&(o.rag!=null||o.guns27Dead||o.coop29Down>0))return null;
            bool local=f==null&&o==null&&peer==null;
            way.y=0;
            if(way.sqrMagnitude<.0001f)return null;
            way.Normalize();
            Hit132Motion pick=null;
            foreach(var h in hit132Pool){
                if(h.active&&h.folk==f&&h.cop==o&&h.peer==peer){pick=h;break;}
                if(!h.active){pick=h;continue;}
                if(!h.local&&(local||!h.Balancing)&&(pick==null||pick.active&&h.age>pick.age))pick=h;
            }
            if(pick==null)return null;
            if(pick==hit132Mine)hit132Mine=null;
            pick.Clear();
            float yaw=f!=null?f.heading:o!=null?o.heading:peer!=null?peer.heading:bodyAngle;
            var forward=Hit132World(Direction(yaw));
            float across=Vector3.Dot(Vector3.Cross(Vector3.up,forward),way);
            pick.active=true;pick.folk=f;pick.cop=o;pick.peer=peer;pick.local=local;pick.mirror=mirror;
            pick.id=f!=null?f.id:o!=null?o.cop:traveler;
            pick.way=way;pick.force=Mathf.Clamp(force,.5f,3.8f);
            pick.back=Vector3.Dot(forward,way)>.45f;
            pick.side=side!=0?side:across>.05f?-1:1;
            pick.lead=Mathf.Abs(across)>.18f?(across>0?1:-1):-pick.side;
            pick.height=Mathf.Clamp(height,.56f,1.64f);
            pick.code=Hit132Code(way,height,force,pick.side);
            pick.Weight134Wound=!local&&(peer==null||height>=1.19f);
            pick.age=pick.curb=pick.sample=0;pick.frame=-1;pick.step=-1;pick.blocked=false;
            pick.normal=default;pick.stamp=-1;
            // A short catch for the player leaves the next stride under stick control.
            pick.travel=local||peer!=null?.13f:Mathf.Clamp(force*.27f,.16f,.79f);
            if(local)hit132Mine=pick;
            if(o!=null)o.hit132=pick;
            if(f!=null){
                f.hit132=pick;f.flinch=0;
                pick.Weight134Feet=Weight134Bump(f,pick);
                if(!mirror){f.bump=Hit132Catch;f.bumpWay=Move10Map(way);}
            }
            return pick;
        }

        // Walking phase never reaches 255. Park activities keep both of their own bytes.
        static int Hit132Phase(Folk f)=>f.rag!=null||f.coop29Down>0?f.hit132Fall:
            f.park100?.stamp??(f.hit132!=null&&f.hit132.Balancing?255:(int)(Mathf.Repeat(f.Weight134Walk.Live(f)?f.Weight134Walk.body.Cycle:f.phase,1)*255));
        static int Hit132Pace(Folk f)=>f.rag!=null||f.coop29Down>0?f.impact80:
            f.hit132!=null&&f.hit132.Balancing&&f.park100==null?f.hit132.code:(int)(Mathf.Clamp01(f.pace)*255);
        void Hit132Replay(Folk f,Street13Officer o,int code){
            Hit132Begin(f,o,Hit132Way(code),(code&64)!=0?2.18f:1.32f,Hit132Height(code),(code&128)!=0?1:-1,true);
        }
        bool Hit132Mirror(Folk f,in Coop16Person s){
            int packet=(s.flags&2)==0&&!s.dead&&f.act!=Doing.Park&&s.phase==1?1+Mathf.RoundToInt(s.pace*255):0;
            if(packet!=0&&packet!=f.hit132Packet)Hit132Replay(f,null,packet-1);
            f.hit132Packet=packet;
            return packet!=0;
        }

        // Stops use [-3,3) while upright. Downed officers have no walking yaw.
        static void Hit132PackOfficer(Street13Officer o,ref Coop29Unit q){
            if((q.cop&48)!=0){
                q.cop|=64;
                q.yaw=-(1+o.hit132Fall+256*Mathf.Clamp(o.impact80,0,111))*.0001f;
            }else if((q.cop&64)==0&&o.hit132!=null&&o.hit132.Balancing){
                int turn=Mathf.RoundToInt(o.heading*8/Mathf.PI)&15;
                q.cop|=64;
                q.yaw=3.0001f+((o.hit132.code&63)*16+turn)*.0001f;
            }
        }
        static int Hit132ReadOfficer(Street13Officer o,ref Coop29Unit q){
            o.hit132Fall=0;
            if((q.cop&64)==0)return 0;
            if((q.cop&48)!=0){
                if(q.yaw<0){
                    int word=Mathf.RoundToInt(-q.yaw*10000)-1;
                    o.hit132Fall=word&255;
                    q.yaw=((word>>8)&127)*.02f;
                }
                return 0;
            }
            int packet=Mathf.RoundToInt(q.yaw*10000)-30001;
            if((uint)packet>=1024)return 0;
            q.cop&=~64;q.yaw=Coop16Wrap((packet&15)*Mathf.PI/8);
            return 1+(packet>>4);
        }
        // Latch at packet acceptance. A lost release packet must not replay an old impact.
        struct Weight134HitEdge {
            int held,phase,pending;
            internal void Receive(in Coop29Pose pose){
                int code=pose.pose==28&&pose.aim is >=1 and <=64?pose.aim:0;
                if(code!=held||pose.phase<phase)pending=code;
                held=code;
                phase=pose.phase;
            }
            internal int Take(){int value=pending;pending=0;return value;}
        }

        void Hit132Peer(Coop16Guest g,CastRig rig){
            int code=g.Weight134Hit.Take()-1;
            Hit132Motion current=null;
            if(code>=0){
                current=Hit132Begin(null,null,Hit132Way(code),1.1f,Hit132Height(code),mirror:true,peer:g);
                if(current!=null)current.age=g.pose.phase*(.26f/255);
            }else foreach(var h in hit132Pool)if(h.active&&h.peer==g){current=h;break;}
            if(current!=null)Hit132Pose(current,rig,g.stride);
        }

        void Hit132Member(Faction28Member m,Vector2 dir,Faction28Hit how){
            var f=Factions28FightBody(m);
            if(f==null||m.down||m.dead||m.seated)return;
            float height=how switch{
                Faction28Hit.Bump=>.65f,Faction28Hit.Knife=>1.07f,
                Faction28Hit.Head or Faction28Hit.ThirdFist=>1.59f,_=>1.32f
            };
            Hit132Begin(f,null,Hit132World(dir),how==Faction28Hit.Fist?1.25f:1.9f,height);
        }
        // Members walk at 0..127. Keep the roster's hit counter and position intact.
        float Hit132MemberPace(Faction28Member m){
            var f=Factions28FightBody(m);
            if(f==null)return m.pace;
            if(m.down&&f.hit132Fall!=0)return (192.25f+(f.hit132Fall&15)+(f.hit132Fall>=128?16:0))/127;
            return f.hit132!=null&&f.hit132.Balancing?(128.25f+(f.hit132.code&63))/127:m.pace;
        }
        static void Hit132LimpStart(Folk f){
            if(f.hit132Until<=0){f.hit132Speed=f.speed;f.hit132Jog=f.jogger;}
            f.hit132Until=Valley.Time+Hit132Limp;
        }
        void Hit132Recover(Folk f){
            var h=Hit132Begin(f,null,Hit132Way(f.hit132Fall),1.4f,.73f,mirror:!Coop29OwnCrowd);
            if(h!=null){h.age=.69f;f.bump=0;}
        }
        void Hit132Release(Rag10Body r,Hit132Motion h,Vector3 push){
            // Queue the local impulse for the next solver step.
            if(push.sqrMagnitude<.04f)return;
            var d=r.doll;
            int bone=r.hitSpeed>3?0:2;
            Vector3 contact=d.body[bone].worldCenterOfMass-push.normalized*.075f;
            if(hit132ShotFrame==Time.frameCount){
                float best=.34f*.34f;
                for(int i=0;i<d.count;i++){
                    var center=d.body[i].worldCenterOfMass;
                    float gap=(hit132Shot-center).sqrMagnitude;
                    if(gap>=best)continue;
                    best=gap;bone=i;contact=center+Vector3.ClampMagnitude(hit132Shot-center,.12f);
                }
            }else if(h!=null&&h.age<.6f)contact+=d.root.right*(.055f*h.side);
            r.hit132Point=contact;r.hit132Bone=bone;
            r.hit132Impulse=Vector3.ClampMagnitude(push,3)*Mathf.Min(2.4f,d.body[bone].mass*.55f);
        }
        void Hit132Bullet(Folk f,Street13Officer o,Vector3 push,float harm){
            if(hit132ShotFrame!=Time.frameCount||push.sqrMagnitude<.0001f)return;
            Vector2 map=f!=null?f.map:o.map;
            var offset=hit132Shot-data.World(map,f!=null?f.lift:town.WalkLift(map));
            if(offset.x*offset.x+offset.z*offset.z>.64f)return;
            var right=Vector3.Cross(Vector3.up,Hit132World(Direction(f!=null?f.heading:o.heading)));
            float height=offset.y/Mathf.Max(.5f,f?.scale??1);
            int side=Vector3.Dot(offset,right)<0?-1:1;
            Hit132Begin(f,o,push,Mathf.Clamp(.8f+harm*.025f,1,2.75f),height,side);
        }
        void Hit132Late(float dt){
            if(dt<=0)return;
            if(hit132Mine!=null&&walking&&street13Outcome==0&&m10Doll==null&&
                (m10State==M10.Ground||Street13Hit36)&&walker&&walker.gameObject.activeSelf)
                Hit132Pose(hit132Mine,activePerson,stride/(Mathf.PI*2));
            foreach(var h in hit132Pool)if(h.active&&h.cop!=null&&h.cop.on&&h.cop.rag==null&&
                h.cop.rig.steps48.frame48==Time.frameCount)
                Hit132Pose(h,h.cop.rig,h.cop.phase);
        }
        void Hit132Clear(){
            foreach(var h in hit132Pool)h.Clear();
            hit132Mine=null;
        }
        static float Hit132Distance(float time){
            float t=Mathf.Clamp01(time/Hit132Catch);
            return t*(1.6f-.6f*t);
        }
        // The walk owns map coordinates. Never integrate a second position on a mirror.
        void Hit132Fixed(float dt){
#if AMHERST_TESTS
            long start=hit132Measure?System.Diagnostics.Stopwatch.GetTimestamp():0;
            long bytes=hit132Measure?System.GC.GetAllocatedBytesForCurrentThread():0;
#endif
            foreach(var h in hit132Pool){
                if(!h.active)continue;
                var f=h.folk;var o=h.cop;
                if(h.age>=Hit132Limp||f!=null&&(!f.alive||f.id!=h.id||f.hit132!=h||f.rag!=null||
                    f.coop29Down>0||(f.wear&Child22)!=0||Guns27Dead(f)||f.state==FolkState.Sitting)||
                    o!=null&&(!o.on||o.cop!=h.id||o.rag!=null||o.coop29Down>0||o.guns27Dead)||
                    h.local&&(!walking||h.id!=traveler||m10Doll!=null||street13Outcome!=0)||
                    h.peer!=null&&(!h.peer.here||(h.peer.flags&(F16Down|F16Walking))!=F16Walking)){
                    if(h==hit132Mine)hit132Mine=null;
                    h.Clear();continue;
                }
                float old=h.age;h.age+=dt;
                if(old>=Hit132Catch&&!h.Balancing)continue;
                if(old==0&&!h.local&&h.peer==null){
                    Vector3 at=f!=null?data.World(f.map,f.lift):o!=null?data.World(o.map,town.WalkLift(o.map)):
                        h.peer!=null?h.peer.at:walker.position;
                    Hit132Wall(h,at);
                }
                if(h.mirror||h.local)continue;
                if(h.Weight134Feet){Weight134CatchPerson(f,h,dt);continue;}
                var member=f!=null&&(uint)(f.faction28-1)<12?factions28Members[f.faction28-1]:null;
                if(member!=null&&(!Factions28Host||member.down||member.dead))continue;
                float distance=(Hit132Distance(h.age)-Hit132Distance(old))*h.travel;
                Vector2 map=f!=null?f.map:o.map,delta=Move10Map(h.way)*distance;
                if(!h.blocked&&town.InBuilding(map+delta)){
                    h.blocked=true;h.wall=data.World(map,1.24f)+h.way*.3f;h.normal=-h.way;
                }
                if(member!=null&&(Factions28Bars(map+delta,member.yard)||Factions28Road(map+delta,member.yard)))
                    h.blocked=true;
                if(h.blocked)delta=default;
                if(member!=null)member.map=map+delta;
                if(f!=null){
                    f.map+=delta;f.vel=delta/dt;f.pace=0;
                    f.bump=Mathf.Max(0,Hit132Catch-h.age);
                    if(f.bump==0)f.vel=default;
                    float lift=folkWalks.Kind(f.map)==FolkWalks.None?0:folkWalks.Lift(f.map);
                    f.lift=Mathf.MoveTowards(f.lift,lift,dt*1.4f);
                }else o.map+=delta;
            }
#if AMHERST_TESTS
            if(hit132Measure){
                hit132Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                hit132Bytes+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            }
#endif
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

        Vector3 Hit132Plant(CastRig rig,BodySide leg,Vector3 goal,float scale,bool mine){
            var toe=goal+rig.body.forward*(.14f*scale);
            float y=mine?FootSurface(goal):Rag10Ground(goal);
            float front=mine?FootSurface(toe):Rag10Ground(toe);
            if(Mathf.Abs(y-rig.body.position.y)>.42f)y=rig.body.position.y;
            if(Mathf.Abs(front-y)<.23f)y=Mathf.Max(y,front);
            goal.y=y+leg.heelHeight*scale+.005f;
            return goal;
        }
        void Hit132Feet(Hit132Motion h,CastRig rig,float weight){
            var body=rig.body;var right=body.right;var forward=body.forward;
            float size=rig.pelvis.lossyScale.y/rig.boneScale48;
            int step=h.age<Hit132Step?0:1;
            int sign=step==0?h.lead:-h.lead;
            if(h.step<0){
                h.left=Hit132Plant(rig,rig.left,rig.left.ankle.position,size,h.local);
                h.right=Hit132Plant(rig,rig.right,rig.right.ankle.position,size,h.local);
            }
            if(step!=h.step){
                // Finish the first landing even if a slow frame skipped touchdown.
                if(h.step==0){if(h.lead<0)h.left=h.to;else h.right=h.to;}
                h.step=step;
                h.from=sign<0?h.left:h.right;
                float ahead=step==0?.67f:1;
                var goal=body.position+right*(sign*.135f*size)+h.way*(h.travel*(ahead-Hit132Distance(h.age)));
                if(h.blocked||town.InBuilding(Move10Map(goal)))goal=body.position+right*(sign*.12f*size);
                h.to=Hit132Plant(rig,sign<0?rig.left:rig.right,goal,size,h.local);
                h.curb=Mathf.InverseLerp(.052f,.18f,Mathf.Abs(h.to.y-h.from.y));
            }
            float t=Mathf.Clamp01((h.age-step*Hit132Step)/Hit132Step);
            float arc=4*t*(1-t);
            var swing=Vector3.Lerp(h.from,h.to,Mathf.SmoothStep(0,1,t));
            // A toe that clips a curb stalls briefly, then clears its lip.
            if(h.curb>0){
                swing-=h.way*(.065f*arc*h.curb);
                swing.y=Mathf.Max(swing.y,Mathf.Lerp(swing.y,Mathf.Max(h.from.y,h.to.y),arc));
            }
            swing.y+=arc*((h.local||h.peer!=null?.024f:.075f)+h.curb*.095f);
            if(sign<0)h.left=swing;else h.right=swing;
            rig.pelvis.position+=weight*(right*(-sign*.038f*arc)-Vector3.up*((.042f+.06f*h.curb)*arc));
            float drop=Mathf.Max(Folk9Drop(rig.left,h.left,.19f),Folk9Drop(rig.right,h.right,.19f));
            rig.pelvis.position-=Vector3.up*(weight*drop);
            Hit132Leg(rig.left,h.left,body,forward,right,weight);
            Hit132Leg(rig.right,h.right,body,forward,right,weight);
        }
        static void Hit132Leg(BodySide leg,Vector3 goal,Transform body,Vector3 forward,Vector3 right,float w){
            var turn=leg.ankle.rotation;
            Reach(leg.thigh,leg.knee,leg.ankle,Vector3.Lerp(leg.ankle.position,goal,w),forward+right*(leg.sign*.14f));
            leg.ankle.rotation=Quaternion.Slerp(turn,body.rotation*leg.restFoot,w);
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
#if AMHERST_TESTS
            long start=hit132Measure?System.Diagnostics.Stopwatch.GetTimestamp():0;
            long bytes=hit132Measure?System.GC.GetAllocatedBytesForCurrentThread():0;
#endif
            h.frame=Time.frameCount;
            if(h.rig!=rig){h.rig=rig;h.step=-1;h.stamp=-1;}
            float t=h.age;
            var body=rig.body;var right=body.right;var forward=body.forward;
            bool playerBody=h.local||h.peer!=null;
            float light=playerBody?.62f:1;
            float blend=Mathf.SmoothStep(0,1,(t+.012f)/.075f);
            float recoil=blend*Mathf.SmoothStep(1,0,(t-.095f)/.42f)*light;
            float hold=Mathf.SmoothStep(0,1,(t-.34f)/.32f)*Mathf.SmoothStep(1,0,(t-1.22f)/.72f)*light;
            float limp=Mathf.SmoothStep(0,1,(t-.44f)/.22f)*Mathf.SmoothStep(1,0,(t-1.3f)/2.9f)*light;
            float plant=(playerBody?1:blend)*Mathf.SmoothStep(1,0,(t-(playerBody?.26f:Hit132Catch))/.13f);
            if(!playerBody&&!h.Weight134Feet&&plant>0)Hit132Feet(h,rig,plant);
            if(playerBody&&!h.Weight134Wound)limp=hold=0;
            var axis=Vector3.Cross(Vector3.up,h.way);
            float tilt=(7+5*h.force+8*h.curb)*recoil;
            float twist=(h.side*11+8*Vector3.Dot(right,h.way))*recoil;
            float favor=limp*(.5f+.5f*h.side*Mathf.Sin(phase*2*Mathf.PI));
            if(!playerBody&&favor>.001f){
                var left=rig.left;var leg=rig.right;
                var a=left.ankle.position;var b=leg.ankle.position;
                var l=left.ankle.rotation;var r=leg.ankle.rotation;
                rig.pelvis.position-=Vector3.up*(favor*.037f);
                Reach(left.thigh,left.knee,left.ankle,a,forward-right*.14f);
                Reach(leg.thigh,leg.knee,leg.ankle,b,forward+right*.14f);
                left.ankle.rotation=l;leg.ankle.rotation=r;
            }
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
            bool occupied=h.local&&(arms29Held!=0||guns27Aiming||street13Swing>=0||fight30Stomp>=0)||
                h.peer!=null&&h.peer.pose.held!=0;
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
            if(t<.7f)Hit132Sample(h,rig);
#if AMHERST_TESTS
            if(hit132Measure){
                hit132Draws++;
                hit132Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                hit132Bytes+=System.GC.GetAllocatedBytesForCurrentThread()-bytes;
            }
#endif
        }
        static void Hit132Sample(Hit132Motion h,CastRig rig){
            h.sample=h.stamp<0?0:Valley.Time-h.stamp;h.stamp=Valley.Time;
            // Keep the last two drawn poses without constructing a doll for a jab.
            for(int i=0;i<Rag10Parts;i++){
                var arm=(i&1)==0?rig.left:rig.right;
                Transform joint=i switch{0=>rig.pelvis,1 or 2=>rig.spine,3=>rig.head,4 or 5=>arm.thigh,
                    6 or 7=>arm.knee,8 or 9=>arm.ankle,10 or 11=>arm.upper,_=>arm.lower};
                h.previous[i]=h.last[i];h.last[i]=joint.position;
            }
        }
    }
}
