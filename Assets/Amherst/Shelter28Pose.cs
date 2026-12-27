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
        static Vector3 Shelter28Palm(BodySide hand){
            var knuckle=hand.digits[2,0];
            return knuckle!=null?Vector3.Lerp(hand.wrist.position,knuckle.position,.75f):hand.wrist.position;
        }
        // The palm to 'goal': the wrist stops a palm's length short of it.
        static void Shelter28Reach(BodySide arm,Vector3 goal,Vector3 bend){
            var short_=(goal-arm.upper.position).normalized*.065f;
            Reach(arm.upper,arm.lower,arm.wrist,goal-short_,bend);
        }
        static void Shelter28Curl(BodySide hand,float dt){
            var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(dt<=0||index==null||little==null||(index.position-little.position).sqrMagnitude<1e-6f)return;
            var curl=Quaternion.AngleAxis(-48,(index.position-little.position).normalized);
            for(int i=1;i<=4;i++)for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
        }
        // Puts the point 'along' the handle of a tool (0 the butt, 1 the head's end) at 'grip', the handle towards
        // 'up' and the head's working side towards 'edge'. The handle is the model's longest side.
        void Shelter28Hold(GameObject tool,Vector3 grip,float along,Vector3 up,Vector3 edge){
            var b=Shelter28Size(tool);
            var scale=tool.transform.localScale;
            var size=Vector3.Scale(b.size,scale);var mid=Vector3.Scale(b.center,scale);
            int l=size.x>=size.y&&size.x>=size.z?0:size.y>=size.z?1:2;
            int a=(l+1)%3,c=(l+2)%3,w=size[a]>=size[c]?a:c;
            var handle=Vector3.zero;handle[l]=1;
            var wide=Vector3.zero;wide[w]=mid[w]<0?-1:1;
            var across=Vector3.ProjectOnPlane(edge,up).normalized;
            if(across.sqrMagnitude<.5f)across=Vector3.ProjectOnPlane(Vector3.up,up).normalized;
            var turn=Quaternion.LookRotation(Vector3.Cross(across,up),up)*Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(wide,handle),handle));
            var point=handle*(mid[l]+(along-.5f)*size[l]);
            tool.transform.SetPositionAndRotation(grip-turn*point,turn);
        }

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
        void Shelter28ChopPose(float dt){
            var rig=activePerson;var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up,hips=rig.pelvis.position;
            bool flat=shelter28Flat;
            (Vector3 at,Vector3 way) ready=(hips+u*.2f+f*.3f,(r*.55f+u*.75f+f*.3f).normalized);
            (Vector3 at,Vector3 way) wind=flat?(hips+u*.3f+r*.2f+f*.18f,(r*.75f-f*.45f+u*.4f).normalized):(hips+u*.55f+f*.18f+r*.04f,(u-f*.3f+r*.12f).normalized);
            (Vector3 at,Vector3 way) hit=flat?(hips+u*.08f+f*.42f,(f*.9f-r*.35f-u*.12f).normalized):(hips+u*.02f+f*.4f,(f*.75f-u*.65f).normalized);
            float p=shelter28Chopped/.5f;
            (Vector3 at,Vector3 way) Mix((Vector3 at,Vector3 way) a,(Vector3 at,Vector3 way) b,float t){
                t=Mathf.Clamp01(t);
                return (Vector3.Lerp(a.at,b.at,t),Vector3.Slerp(a.way,b.way,t));
            }
            var now=p<.22f?Mix(ready,wind,p/.22f):p<.4f?Mix(wind,hit,(p-.22f)/.18f):p<.65f?hit:Mix(hit,ready,(p-.65f)/.35f);
            float lean=(flat?8:22)*Mathf.Clamp01(1-Mathf.Abs(p-.5f)*2.5f);
            if(dt>0&&lean>0&&rig.spine)rig.spine.rotation=Quaternion.AngleAxis(lean,r)*rig.spine.rotation;
            Shelter28Reach(rig.right,now.at+now.way*.1f,r*.8f-u);
            Shelter28Reach(rig.left,now.at-now.way*.1f,-r*.8f-u);
            Shelter28Curl(rig.right,dt);Shelter28Curl(rig.left,dt);
            // The haft lies through both palms, wherever the arms got to.
            Vector3 right=Shelter28Palm(rig.right),left=Shelter28Palm(rig.left);
            var line=(right-left).magnitude>.07f?(right-left).normalized:now.way;
            Shelter28Hold(shelter28AxeHeld,(right+left)*.5f,.2f,line,flat?-r:-u);
        }
        // Between trees: in the right hand, head down.
        void Shelter28AxeAtSide(float dt){
            var rig=activePerson;var f=rig.body.forward;
            Shelter28Curl(rig.right,dt);
            Shelter28Hold(shelter28AxeHeld,Shelter28Palm(rig.right),.32f,(f*.55f-Vector3.up*.83f).normalized,f);
        }

        // ------------------------------------------------------------ the saw
        Vector2 Shelter28SawSpot=>shelter28Site.Map(Shelter28Site.Half+1.95f,1.2f);
        // The right hand works the saw across the log, the left one holds the log down.
        void Shelter28SawPose(float dt,GameObject log){
            var rig=activePerson;var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            var along=shelter28Site.turn*Vector3.forward;                  // the way the log lies on the horse
            var horse=Shelter28Ground(Shelter28Horse)+u*.97f;
            float thick=log?Shelter28Thick(log)*.5f:.12f;
            if(dt>0&&rig.spine)rig.spine.rotation=Quaternion.AngleAxis(20,r)*rig.spine.rotation;
            shelter28SawAt=Mathf.MoveTowards(shelter28SawAt,shelter28Side,dt*9);
            var blade=(f-u*.5f).normalized;
            var cut=horse+along*.14f+u*(thick*.8f);
            Shelter28Reach(rig.right,cut-blade*(.3f-shelter28SawAt*.11f),r*.8f-u*.3f-f*.4f);
            Shelter28Reach(rig.left,horse-along*.3f+u*(thick+.02f)-f*.03f,-r-u*.4f);
            Shelter28Curl(rig.right,dt);
            var palm=Shelter28Palm(rig.right);
            shelter28SawHeld.transform.SetPositionAndRotation(palm,Quaternion.LookRotation(blade,u));
        }

        // ------------------------------------------------------------ the hammer
        void Shelter28HammerPose(float dt){
            var rig=activePerson;var body=rig.body;
            Vector3 f=body.forward,r=body.right,u=Vector3.up;
            var nail=shelter28View.root.transform.TransformPoint(shelter28View.Box(shelter28Tasks[shelter28Task28].parts[0]).center);
            Vector3 Toward(Vector3 from){
                var to=nail-from;
                var flat=new Vector3(to.x,0,to.z);
                flat=flat.sqrMagnitude>.01f&&Vector3.Dot(flat.normalized,f)>.3f?flat.normalized:f;
                return (flat+u*Mathf.Clamp(to.y/Mathf.Max(.4f,new Vector2(to.x,to.z).magnitude),-.6f,.8f)).normalized;
            }
            var dir=Toward(rig.right.upper.position);
            float p=shelter28Since/Shelter28Swing;
            float back=p<.35f?p/.35f:p<.55f?1-(p-.35f)/.2f:0;
            var hand=rig.right.upper.position+dir*(.4f-.14f*back)+u*(.16f*back-.04f)+r*.03f;
            Shelter28Reach(rig.right,hand,r*.8f-u);
            Shelter28Reach(rig.left,rig.left.upper.position+Toward(rig.left.upper.position)*.42f,-r*.8f-u);
            Shelter28Curl(rig.right,dt);
            var head=Vector3.Slerp((u*.6f+dir*.8f).normalized,(u-dir*.55f).normalized,Mathf.Clamp01(back));
            Shelter28Hold(shelter28HammerHeld,Shelter28Palm(rig.right),.2f,head,dir);
        }

        // ------------------------------------------------------------ the player, after the camera
        void Shelter28Late(float dt){
            if(shelter28View==null||!shelter28Near)return;
            var s=shelter28State;
            if(dt>0)shelter28Chopped+=dt;
            bool shown=Shelter28Afoot&&walker&&walker.gameObject.activeSelf&&!Move10Limp&&activePerson!=null;
            bool sit=shelter28Doing==Shelter28Job.Sit;
            if(shown&&sit&&folk9Library!=null&&folk9Travelers[traveler]!=null){
                var seat=shelter28Site.World(shelter28Seats[shelter28Seat],0,-Shelter28Site.Deep+.42f);
                walker.SetPositionAndRotation(seat,shelter28Site.turn);
                var body=folk9Travelers[traveler];
                var clip=folk9Library.sets[body.gender]["sit_chair_idle_look_around"];
                folk9Me.Begin();folk9Me.Add(clip,Mathf.Repeat(shelter28Clock/clip.length,1),1);folk9Me.Apply(body);
            }
            bool carrying=shelter28Carry>=0;
            bool sawing=shelter28Doing==Shelter28Job.Saw,hammering=shelter28Doing==Shelter28Job.Hammer;
            bool holdAxe=shown&&s.axe&&!carrying&&!sit&&!sawing&&!hammering&&!Guns27Out&&!Knife20Drawn&&
                Shelter28NextTask()>=0&&(shelter28Busy||shelter28Chopped<3);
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
                if(holdAxe){if(shelter28Chopped<1.6f)Shelter28ChopPose(dt);else Shelter28AxeAtSide(dt);}
                if(hammering)Shelter28HammerPose(dt);
                if(sawing&&shelter28SawHeld)Shelter28SawPose(dt,log);
            }
            if(sit&&lens&&!walker.gameObject.activeSelf)lens.transform.position+=Vector3.down*.45f;
        }
        // Another player, after their walk has been laid on: a log they carry is on their shoulder. rig null: not shown.
        void Shelter28Guest(Coop16Guest guest,CastRig rig){
            if(shelter28View==null||!coop16On)return;
            int id=Array.IndexOf(coop16Guests,guest);
            foreach(var log in shelter28State.logs){
                if(log.by!=id||log.id==shelter28Carry||!shelter28LogViews.TryGetValue(log.id,out var view))continue;
                view.SetActive(rig!=null);
                if(rig!=null)Shelter28CarryPose(rig,view);
                return;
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
