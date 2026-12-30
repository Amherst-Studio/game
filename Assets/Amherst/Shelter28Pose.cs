using System;
using System.Collections.Generic;
using UnityEngine;

// The woods shelter and the body: the log on the shoulder, axe, saw and hammer in the hands (the game's arm IK
// on top of the walk), and what stops the walker and the camera.
namespace Amherst {
    public sealed partial class Homecoming {
        GameObject shelter28SawHeld;
        readonly List<UnityEngine.Object> shelter28SawMade=new List<UnityEngine.Object>(6);
        float shelter28Chopped=9,shelter28SawAt,shelter28EyeShare=1;
        bool shelter28Flat=true;                      // the axe swings level at a tree, down at a trunk

        // ------------------------------------------------------------ a hand saw, in the flat colours of the props
        Material Shelter28Paint28(Color colour,float metal,float smooth){
            var m=Valley.NewMaterial("Lit");
            if(!m)return null;
            m.SetColor("_BaseColor",colour);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",0);
            shelter28SawMade.Add(m);
            return m;
        }
        // Flat pieces: each face of each box has its own corners, so the edges stay sharp.
        static void Shelter28Box(List<Vector3> v,List<int> t,Vector3 lo,Vector3 hi){
            var c=new Vector3[8];
            for(int i=0;i<8;i++)c[i]=new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z);
            foreach(var face in new[]{new[]{0,2,3,1},new[]{5,7,6,4},new[]{4,6,2,0},new[]{1,3,7,5},new[]{2,6,7,3},new[]{4,0,1,5}}){
                int n=v.Count;
                foreach(int i in face)v.Add(c[i]);
                t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
        }
        void Shelter28Piece(string name,List<Vector3> v,List<int> t,Material paint){
            var mesh=new Mesh{name=name};
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            shelter28SawMade.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(shelter28SawHeld.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=paint;
        }
        // The grip is the origin, the blade runs along +Z, the teeth point down.
        void Shelter28MakeSaw(){
            shelter28SawHeld=new GameObject("Saw in hand");shelter28SawHeld.transform.SetParent(shelter28Root.transform,false);
            var v=new List<Vector3>();var t=new List<int>();
            const float thick=.0016f,from=.055f,to=.6f;
            float Back(float z)=>Mathf.Lerp(.05f,.02f,(z-from)/(to-from));
            float Edge(float z)=>Mathf.Lerp(-.07f,-.035f,(z-from)/(to-from));
            // Blade: a tapering strip, both sides, with its teeth.
            int teeth=34;
            for(int i=0;i<teeth;i++){
                float a=Mathf.Lerp(from,to,i/(float)teeth),b=Mathf.Lerp(from,to,(i+1f)/teeth);
                foreach(float x in new[]{-thick,thick}){
                    int n=v.Count;
                    v.Add(new Vector3(x,Edge(a),a));v.Add(new Vector3(x,Back(a),a));v.Add(new Vector3(x,Back(b),b));v.Add(new Vector3(x,Edge(b),b));
                    v.Add(new Vector3(x,Edge(a)-.012f,a+.002f));
                    t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3,n,n+3,n+4});
                }
            }
            Shelter28Piece("Saw blade",v,t,Shelter28Paint28(new Color(.6f,.62f,.65f),.85f,.55f));
            v=new List<Vector3>();t=new List<int>();
            const float w=.014f;
            Shelter28Box(v,t,new Vector3(-w,-.075f,-.055f),new Vector3(w,.065f,-.03f));      // back of the grip
            Shelter28Box(v,t,new Vector3(-w,.04f,-.03f),new Vector3(w,.072f,.06f));          // over the hand
            Shelter28Box(v,t,new Vector3(-w,-.078f,-.03f),new Vector3(w,-.052f,.06f));       // under it
            Shelter28Box(v,t,new Vector3(-w,-.078f,.035f),new Vector3(w,.055f,.075f));       // holds the blade
            Shelter28Piece("Saw handle",v,t,Shelter28Paint28(new Color(.42f,.25f,.12f),0,.25f));
            shelter28SawHeld.SetActive(false);
        }
        void Shelter28DropSaw(){
            foreach(var made in shelter28SawMade)if(made)Destroy(made);
            shelter28SawMade.Clear();shelter28SawHeld=null;
        }

        // ------------------------------------------------------------ hands
        static Vector3 Shelter28Palm(BodySide hand)=>Center77(hand,grips77[13].radius77);
        // The palm to 'goal': the wrist stops a palm's length short of it.
        static void Shelter28Reach(BodySide arm,Vector3 goal,Vector3 bend){
            var short_=(goal-arm.upper.position).normalized*.065f;
            Reach(arm.upper,arm.lower,arm.wrist,goal-short_,bend);
        }
        // The exported tools stand along +Y. Unity reverses FBX X, so the cutting edge
        // is on -X. The centre of the grip is off the centre of the head (props.py).
        static readonly Vector3 Shelter28Blade=new Vector3(-.124f,.31147f,0);
        static Vector3 Shelter28HammerGrip=>grips77[13].right77;
        static Quaternion Shelter28Turn(Vector3 up,Vector3 edge)=>Quaternion.LookRotation(Vector3.Cross(up,edge),up);
        static void ShelterHold77(CastRig rig,GameObject tool,int row,Vector3 target,Quaternion turn,bool both=false){
            ref readonly var grip=ref grips77[row];
            var axis=turn*grip.axis77;
            var r=rig.body.right;
            var u=Vector3.up;
            var f=rig.body.forward;
            // Keep the knuckles ahead of the wrist, even when the shaft crosses horizontal.
            var along=row==14?turn*Vector3.forward:Vector3.Cross(r,axis);
            if(along.sqrMagnitude<.05f)along=Vector3.ProjectOnPlane(f-u,axis);
            // Roll the fists toward each other as the handle tips below horizontal.
            float roll=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,-.6f,Vector3.Dot(axis,u)));
            var across=Vector3.ProjectOnPlane(r,axis).normalized;
            var lead=row==14?along:Vector3.Slerp(along,-across,roll*.52f);
            Grip77(rig.right,target,r*.8f-u,lead,axis,grip.radius77,flare:row==14?.009f:grip.flare77);
            var palm=Center77(rig.right,grip.radius77);
            tool.transform.SetPositionAndRotation(palm-turn*grip.right77,turn);
            if(!both)return;
            var support=palm+turn*(grip.left77-grip.right77);
            var under=Vector3.Slerp(along,across,roll);
            Grip77(rig.left,support,-r*.8f-u,under,axis,grip.leftRadius77,flare:.004f,thumbClearance:.003f);
        }
        Vector3 shelter28Contact;

        // ------------------------------------------------------------ the log on the shoulder
        // Beside the neck on the right shoulder, the right hand under it; the left arm goes on swinging.
        void Shelter28CarryPose(CastRig rig,GameObject log){
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            float thick=Shelter28Thick(log)*.5f;
            var shoulder=rig.right.upper.position;
            float out_=Vector3.Dot(shoulder-rig.head.position,r);
            var centre=shoulder+r*(Mathf.Max(out_,thick+.11f)-out_)+u*(thick+.055f)-f*.03f;
            Shelter28Lay(log,centre,f);
            Shelter28Reach(rig.right,centre+f*.29f-u*(thick+.015f)+r*.02f,r*.8f-u+f*.15f);
        }

        // ------------------------------------------------------------ the axe
        void Shelter28ChopPose(float dt,CastRig rig,GameObject axe,float p,bool flat,Vector3 contact){
            if(flat&&rig.idle133!=null)rig.idle133.Axe146TreeFrame=Time.frameCount;
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up,hips=rig.pelvis.position;

            (Vector3 at,Vector3 way) ready=(hips+u*.2f+f*.3f,(r*.55f+u*.75f+f*.3f).normalized);
            (Vector3 at,Vector3 way) wind=flat?(hips+u*.3f+r*.2f+f*.18f,(r*.75f-f*.45f+u*.4f).normalized):(hips+u*.55f+f*.18f+r*.04f,(u-f*.3f+r*.12f).normalized);
            var way=(f+r*.09f-u*.13f).normalized;
            var grip=contact-Shelter28Turn(way,-r)*(Shelter28Blade-grips77[12].right77);
            (Vector3 at,Vector3 way) hit=flat?(grip,way):(hips+u*.02f+f*.43f,(f*.75f-u*.65f).normalized);
            (Vector3 at,Vector3 way) Mix((Vector3 at,Vector3 way) a,(Vector3 at,Vector3 way) b,float t){
                t=Mathf.Clamp01(t);
                return (Vector3.Lerp(a.at,b.at,t),Vector3.Slerp(a.way,b.way,t));
            }
            var now=p<.22f?Mix(ready,wind,p/.22f):p<.4f?Mix(wind,hit,(p-.22f)/.18f):p<.65f?hit:Mix(hit,ready,(p-.65f)/.35f);
            float lean=(flat?22:28)*Mathf.SmoothStep(0,1,Mathf.Min(p/.4f,(1-p)/.35f));
            if(dt>0&&lean>0&&rig.spine)rig.spine.rotation=Quaternion.AngleAxis(lean,r)*rig.spine.rotation;
            ShelterHold77(rig,axe,12,now.at,Shelter28Turn(now.way,flat?-r:-u),true);
        }
        void Shelter28AxeAtSide(float dt,CastRig rig,GameObject axe){
            var f=rig.body.forward;
            var goal=rig.right.thigh.position+rig.body.right*.19f+f*.15f;
            ShelterHold77(rig,axe,12,goal,Shelter28Turn((f*.86f-Vector3.up*.4f).normalized,f));
        }

        // ------------------------------------------------------------ the saw
        Vector2 Shelter28SawSpot=>shelter28Site.Map(Shelter28Site.Half+1.95f,1.2f);
        // The right hand works the saw across the log, the left one holds the log down.
        void Shelter28SawPose(float dt,CastRig rig,GameObject saw,GameObject log,float stroke){
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            var along=shelter28Site.turn*Vector3.forward;                  // the way the log lies on the horse
            var horse=Shelter28Ground(Shelter28Horse)+u*.97f;
            float thick=log?Shelter28Thick(log)*.5f:.12f;
            if(dt>0&&rig.spine)rig.spine.rotation=Quaternion.AngleAxis(20,r)*rig.spine.rotation;

            var blade=(f-u*.5f).normalized;
            var cut=horse+along*.14f+u*(thick*.8f);
            Shelter28Reach(rig.left,horse-along*.3f+u*(thick+.02f)-f*.03f,-r-u*.4f);
            var turn=Quaternion.LookRotation(blade,u);
            ShelterHold77(rig,saw,14,cut-blade*(.3f-stroke*.11f)+turn*grips77[14].right77,turn);
        }

        // ------------------------------------------------------------ the hammer
        void Shelter28HammerPose(float dt,CastRig rig,GameObject hammer,float p,int task){
            var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            var nail=shelter28View.root.transform.TransformPoint(shelter28View.Box(shelter28Tasks[task].parts[0]).center);
            Vector3 Toward(Vector3 from){
                var to=nail-from;
                var flat=new Vector3(to.x,0,to.z);
                flat=flat.sqrMagnitude>.01f&&Vector3.Dot(flat.normalized,f)>.3f?flat.normalized:f;
                return (flat+u*Mathf.Clamp(to.y/Mathf.Max(.4f,new Vector2(to.x,to.z).magnitude),-.6f,.8f)).normalized;
            }
            var dir=Toward(rig.right.upper.position);
            float back=p<.35f?p/.35f:p<.55f?1-(p-.35f)/.2f:0;
            var hand=rig.right.upper.position+dir*(.4f-.14f*back)+u*(.16f*back-.04f)+r*.03f;
            Shelter28Reach(rig.left,rig.left.upper.position+Toward(rig.left.upper.position)*.42f,-r*.8f-u);
            var head=Vector3.Slerp((u*.6f+dir*.8f).normalized,(u-dir*.55f).normalized,Mathf.Clamp01(back));
            ShelterHold77(rig,hammer,13,hand,Shelter28Turn(head,dir));
        }

        // Same landmarks as the seated townspeople in StreetPose. Anchor the pelvis
        // above the .46 m bench, then solve each leg to its own shoe's standing height.
        void Shelter28Sit(CastRig rig,int index,float phase){
            var seat=shelter28Site.World(shelter28Seats[index],0,-Shelter28Site.Deep+.42f);
            var turn=shelter28Site.turn;
            rig.body.SetPositionAndRotation(seat,turn);
            rig.seat.Apply(phase);
            var forward=turn*Vector3.forward;
            rig.pelvis.position=seat+Vector3.up*(.46f+.11f*rig.WorldSize)-forward*.05f;
            void Foot(BodySide side){
                var at=seat+forward*.4f+turn*Vector3.right*(side.sign*.12f);
                Reach(side.thigh,side.knee,side.ankle,at+Vector3.up*side.heelHeight,forward+Vector3.up);
                side.ankle.rotation=turn*side.restFoot;
            }
            Foot(rig.left);Foot(rig.right);
        }
        // It stays in the hand all over the site. Out of sight until the first tree, it looked lost.
        bool Shelter28AxeUp=>arms29Held==0&&shelter28State.axe&&shelter28Carry<0&&shelter28Doing==Shelter28Job.None&&
            Shelter28NextTask()>=0&&(shelter28Busy||shelter28Chopped<3||street13Swing<0&&fight30Stomp<0&&!QuestOn84&&
            (player-shelter28Site.centre).sqrMagnitude<Shelter28Woods*Shelter28Woods);
        // ------------------------------------------------------------ the player, after the camera
        void Shelter28Late(float dt){
            Break61Clear();
            if(shelter28View==null||!shelter28Near)return;
            bool shown=arms29Held==0&&Shelter28Afoot&&walker&&walker.gameObject.activeSelf&&!Move10Limp&&activePerson!=null;
            bool sit=shelter28Doing==Shelter28Job.Sit;
            if(shown&&sit)Shelter28Sit(activePerson,shelter28Seat,Mathf.Repeat(shelter28Clock/activePerson.seat.duration,1));
            if(shown&&Break61Smoking)Break61Frame(break61Sets.Length-1,activePerson,dt);
            bool carrying=shelter28Carry>=0;
            bool sawing=shelter28Doing==Shelter28Job.Saw,hammering=shelter28Doing==Shelter28Job.Hammer;
            bool holdAxe=shown&&Shelter28AxeUp;
            shelter28AxeHeld.SetActive(holdAxe);
            shelter28HammerHeld.SetActive(shown&&hammering);
            if(shelter28SawHeld)shelter28SawHeld.SetActive(shown&&sawing);
            // The log on the shoulder, or on the sawhorse.
            GameObject log=null;
            if(carrying&&shelter28LogViews.TryGetValue(shelter28Carry,out log)){
                log.SetActive(true);
                if(sawing){
                    var horse=Shelter28Ground(Shelter28Horse);
                    Shelter28Lay(log,horse+Vector3.up*.97f+shelter28Site.turn*Vector3.forward*(shelter28Side*.015f),shelter28Site.turn*Vector3.forward);
                }else if(shown)Shelter28CarryPose(activePerson,log);
                else log.SetActive(false);
            }
            if(shown){
                if(holdAxe){
                    if(shelter28Chopped<1.6f)Shelter28ChopPose(dt,activePerson,shelter28AxeHeld,shelter28Chopped/.5f,shelter28Flat,shelter28Contact);
                    else Shelter28AxeAtSide(dt,activePerson,shelter28AxeHeld);
                }
                if(hammering)Shelter28HammerPose(dt,activePerson,shelter28HammerHeld,shelter28Since/Shelter28Swing,shelter28Task28);
                if(sawing&&shelter28SawHeld){
                    shelter28SawAt=Mathf.MoveTowards(shelter28SawAt,shelter28Side,dt*9);
                    Shelter28SawPose(dt,activePerson,shelter28SawHeld,log,shelter28SawAt);
                }
            }
            if(sit&&lens&&!walker.gameObject.activeSelf)lens.transform.position+=Vector3.down*.45f;
        }
        // Player message 1, as reserved by coop29. Progress and the cut itself travel in C16Shelter.
        void Shelter28SendPose(ref Coop29Pose p){
            if(shelter28View==null||!shelter28Near||arms29Held!=0)return;
            switch(shelter28Doing){
                case Shelter28Job.Sit:p.pose=16;if(Break61Smoking){p.held=Break61Held;p.aim=Break61Clock;}p.phase=Coop29Phase(Mathf.Repeat(shelter28Clock/activePerson.seat.duration,1));return;
                case Shelter28Job.Saw:p.pose=25;p.held=12;p.phase=Coop29Phase((shelter28SawAt+1)*.5f);return;
                case Shelter28Job.Hammer:p.pose=26;p.held=13;p.phase=Coop29Phase(shelter28Since/Shelter28Swing);return;
            }
            if(shelter28Carry>=0){p.pose=23;p.held=10;}
            else if(Shelter28AxeUp){
                p.held=11;
                if(shelter28Chopped<1.6f){p.pose=24;p.phase=Coop29Phase(shelter28Chopped/.5f);}
            }
        }
        bool Shelter28GuestSeat(Coop16Guest g,CastRig rig,float phase){
            if(!Shelter28Built)return false;
            for(int i=0;i<shelter28Seats.Length;i++)if((g.map-Shelter28SeatMap(i)).sqrMagnitude<.25f){
                Shelter28Sit(rig,i,phase);
                if(g.pose.held==Break61Held)Break61Frame(g.coop29Id,rig,Time.deltaTime,g.pose.aim);
                return true;
            }
            return false;
        }
        int Shed133HammerTask(Vector2 at){
            // A repair takes priority even when every part has been placed.
            if(shelter28State.crooked.Count>0)for(int t=0;t<shelter28Tasks.Count;t++){
                if(!Shelter28Done(t))continue;
                foreach(int i in shelter28Tasks[t].parts){
                    if(!shelter28State.crooked.Contains(shelter28Kit.parts[i].name))continue;
                    var w=shelter28View.root.transform.TransformPoint(shelter28View.Box(i).center);
                    if((new Vector2(w.x,-w.z)-at).sqrMagnitude<1.6f*1.6f)return t;
                }
            }
            return Shelter28NextTask();
        }
        readonly GameObject[,] shelter28Tools=new GameObject[Net16.Net16Session.MaxPeers,3];
        void Shelter28Guest(Coop16Guest guest,CastRig rig,float dt=0){
            if(shelter28View==null)return;
            int id=guest.coop29Id;
            var p=guest.pose;float phase=p.phase/255f;
            if(rig==null||p.held!=Break61Held)Break61Hide(id);
            int tool=rig!=null&&coop16On&&shelter28Near?p.held-11:-1;
            GameObject held=null;
            for(int i=0;i<3;i++){
                var copy=shelter28Tools[id,i];
                if(i==tool){
                    if(!copy){
                        var original=i==0?shelter28AxeHeld:i==1?shelter28SawHeld:shelter28HammerHeld;
                        shelter28Tools[id,i]=copy=Instantiate(original,shelter28Root.transform,false);
                    }
                    held=copy;
                }
                if(copy&&copy.activeSelf!=(tool==i))copy.SetActive(tool==i);
            }
            GameObject logView=null;
            foreach(var log in shelter28State.logs){
                if(log.by!=id||log.id==shelter28Carry||!shelter28LogViews.TryGetValue(log.id,out logView))continue;
                logView.SetActive(rig!=null&&shelter28Near);
                if(!logView.activeSelf)break;
                if(tool==1)Shelter28Lay(logView,Shelter28Ground(Shelter28Horse,.97f),shelter28Site.turn*Vector3.forward);
                else Shelter28CarryPose(rig,logView);
                break;
            }
            if(!held)return;
            if(tool==0){
                if(p.pose!=24){Shelter28AxeAtSide(dt,rig,held);return;}
                var goal=rig.body.position+rig.body.forward*.91f;
                float best=.45f*.45f;bool flat=false;var expected=goal;
                foreach(var mark in shelter28Marks){
                    if(!mark.go.activeSelf)continue;
                    var d=mark.bark-expected;d.y=0;
                    if(d.sqrMagnitude>=best)continue;
                    flat=true;best=d.sqrMagnitude;goal=mark.bark;
                }
                Shelter28ChopPose(dt,rig,held,phase,flat,goal);
            }else if(tool==1)Shelter28SawPose(dt,rig,held,logView,phase*2-1);
            else{
                int next=p.pose==26?Shed133HammerTask(guest.map):Shelter28NextTask();
                if(next>=0)Shelter28HammerPose(dt,rig,held,phase,next);
                else held.SetActive(false);
            }
        }

        // ------------------------------------------------------------ what is in the way
        readonly List<(int part,Solid8Shape shape)> shelter28Walls=new List<(int,Solid8Shape)>(64);
        bool Shelter28Up(int i)=>shelter28View.Done(i).activeSelf||shelter28View.Old(i)&&shelter28View.Old(i).activeSelf;
        // Posts, half walls and the back wall, for the walker (Move10.cs, with the map's own shapes).
        void Shelter28Gather(Vector2 p,float reach){
            if(shelter28View==null||(p-shelter28Site.centre).sqrMagnitude>(reach+6)*(reach+6))return;
            if(shelter28Walls.Count==0){
                var side=shelter28Site.turn*Vector3.right;
                for(int i=0;i<shelter28Kit.parts.Length;i++){
                    var kind=shelter28Kit.parts[i].kind;
                    if(kind!="siding"&&kind!="postf"&&kind!="postb")continue;
                    var box=shelter28View.Box(i);
                    if(box.min.y>1.3f)continue;
                    var w=shelter28Site.World(box.center.x,box.center.y,box.center.z);
                    shelter28Walls.Add((i,new Solid8Shape{source=Solid8Source.Building,walk=M10Radius,c=new Vector2(w.x,-w.z),
                        axis=new Vector2(side.x,-side.z).normalized,hx=box.extents.x,hz=box.extents.z,
                        y0=shelter28Site.origin.y+box.min.y,y1=shelter28Site.origin.y+box.max.y}));
                }
            }
            foreach(var (part,shape) in shelter28Walls)if(m10Count<m10Near.Length&&Shelter28Up(part))m10Near[m10Count++]=shape;
        }
        // The camera stays on this side of the posts, beams, walls and roof between it and the head.
        Vector3 Shelter28Eye(float dt,Vector3 eye){
            if(shelter28View==null||!walker||(player-shelter28Site.centre).sqrMagnitude>144){shelter28EyeShare=1;return eye;}
            var head=walker.position+Vector3.up*1.55f;
            var root=shelter28View.root.transform;
            Vector3 a=root.InverseTransformPoint(head),b=root.InverseTransformPoint(eye),line=b-a;
            float length=line.magnitude,share=1;
            if(length<.1f)return eye;
            var ray=new Ray(a,line/length);
            bool roof=false;
            for(int i=0;i<shelter28Kit.parts.Length;i++){
                var kind=shelter28Kit.parts[i].kind;
                if(kind=="roof"||kind=="rafter"){roof|=Shelter28Up(i);continue;}
                if(kind!="siding"&&kind!="postf"&&kind!="postb"&&kind!="beam"&&kind!="fascia"||!Shelter28Up(i))continue;
                var box=shelter28View.Box(i);box.Expand(.22f);
                if(!box.Contains(a)&&box.IntersectRay(ray,out float far)&&far<length)share=Mathf.Min(share,far/length);
            }
            if(roof){
                // One pitch: 3.1 m over the floor at the front, 2.1 at the back.
                float Over(Vector3 p)=>p.y-(2.1f+(p.z+Shelter28Site.Deep)/Shelter28Site.Deep-.18f);
                float low=Over(a),high=Over(b);
                if(low<0&&high>0){
                    float t=low/(low-high);
                    var at=a+line*t;
                    if(Mathf.Abs(at.x)<Shelter28Site.Half+.5f&&at.z<.5f&&at.z>-Shelter28Site.Deep-.5f)share=Mathf.Min(share,t);
                }
            }
            share=Mathf.Min(1,Mathf.Max(share,.6f/length));
            // In at once, out gently.
            shelter28EyeShare=share<shelter28EyeShare?share:Mathf.MoveTowards(shelter28EyeShare,share,Mathf.Max(0,dt)*1.4f);
            return Vector3.Lerp(head,eye,shelter28EyeShare);
        }
    }
}
