using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // The Rocketbox motion library cooked by Editor/Folk9Bake.cs, a pose buffer
    // that blends clips without touching transforms, and the body it drives.
    internal sealed class Folk9Clip
    {
        public string name;
        public float fps,length,cycle;   // cycle: metres travelled per loop, 0 for in-place clips
        public int count;
        public short[] turn;             // count * bones * 4
        public Vector3[] root,hips;
        public byte[] contact;           // bit 0 left foot down, bit 1 right
        public byte Contact(float phase)=>contact[Mathf.Min(count-1,(int)(Mathf.Repeat(phase,1)*count))];
    }
    internal sealed class Folk9Library
    {
        public sealed class Set {
            public string[] bones;
            public float hip;
            public readonly Dictionary<string,Folk9Clip> clips=new Dictionary<string,Folk9Clip>();
            public Folk9Clip this[string name]=>clips.TryGetValue(name,out var c)?c:clips["idle_neutral_01"];
        }
        public readonly Set[] sets=new Set[2];   // 0 male, 1 female
        public long Bytes;
        public static Folk9Library Load(){
            var asset=Resources.Load<TextAsset>("Folk9/clips");
            if(!asset)return null;
            var library=new Folk9Library();
            using(var r=new BinaryReader(new MemoryStream(asset.bytes,false)))
                for(int g=0;g<2;g++){
                    var set=library.sets[g]=new Set();
                    set.bones=new string[r.ReadInt32()];
                    for(int i=0;i<set.bones.Length;i++)set.bones[i]=r.ReadString();
                    set.hip=r.ReadSingle();
                    int clips=r.ReadInt32();
                    for(int c=0;c<clips;c++){
                        var clip=new Folk9Clip{name=r.ReadString(),fps=r.ReadSingle(),length=r.ReadSingle(),cycle=r.ReadSingle(),count=r.ReadInt32()};
                        int n=set.bones.Length;
                        clip.turn=new short[clip.count*n*4];clip.root=new Vector3[clip.count];clip.hips=new Vector3[clip.count];clip.contact=new byte[clip.count];
                        for(int k=0;k<clip.count;k++){
                            for(int i=0;i<n*4;i++)clip.turn[k*n*4+i]=r.ReadInt16();
                            clip.root[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                            clip.hips[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                            clip.contact[k]=r.ReadByte();
                        }
                        library.Bytes+=clip.turn.Length*2+clip.count*25;
                        set.clips[clip.name]=clip;
                    }
                }
            Resources.UnloadAsset(asset);
            return library;
        }
    }
    // A running weighted blend: Begin, Add each layer, then Apply to a body.
    internal sealed class Folk9Pose
    {
        readonly Quaternion[] q=new Quaternion[128];
        Vector3 root,hips;
        float total;
        int bones;
        public void Begin(){total=0;bones=0;root=hips=default;}
        public bool Empty=>total<=0;
        // phase is 0..1 round the clip.
        public void Add(Folk9Clip clip,float phase,float weight){
            if(weight<=.001f)return;
            int n=clip.turn.Length/(clip.count*4);
            float at=Mathf.Repeat(phase,1)*clip.count;
            int a=Mathf.Min(clip.count-1,(int)at),b=(a+1)%clip.count;
            float t=at-a;
            total+=weight;
            float mix=weight/total;
            const float k=1f/32767;
            var data=clip.turn;
            for(int i=0,x=a*n*4,y=b*n*4;i<n;i++,x+=4,y+=4){
                float ax=data[x],ay=data[x+1],az=data[x+2],aw=data[x+3];
                float bx=data[y],by=data[y+1],bz=data[y+2],bw=data[y+3];
                float s=ax*bx+ay*by+az*bz+aw*bw<0?-t:t,u=1-t;
                var v=new Quaternion((ax*u+bx*s)*k,(ay*u+by*s)*k,(az*u+bz*s)*k,(aw*u+bw*s)*k);
                if(bones==0){q[i]=v;continue;}
                var o=q[i];
                float m=o.x*v.x+o.y*v.y+o.z*v.z+o.w*v.w<0?-mix:mix,l=1-mix;
                q[i]=new Quaternion(o.x*l+v.x*m,o.y*l+v.y*m,o.z*l+v.z*m,o.w*l+v.w*m);
            }
            bones=n;
            root=Vector3.LerpUnclamped(root,Vector3.LerpUnclamped(clip.root[a],clip.root[b],t),mix);
            hips=Vector3.LerpUnclamped(hips,Vector3.LerpUnclamped(clip.hips[a],clip.hips[b],t),mix);
        }
        public void Apply(Folk9Body body){
            if(bones==0)return;
            var joint=body.joints;
            for(int i=0;i<bones&&i<joint.Length;i++){
                if(joint[i]==null)continue;
                var v=q[i];
                float d=1/Mathf.Sqrt(v.x*v.x+v.y*v.y+v.z*v.z+v.w*v.w);
                joint[i].localRotation=new Quaternion(v.x*d,v.y*d,v.z*d,v.w*d);
            }
            if(body.root!=null)body.root.localPosition=body.toRootParent.MultiplyPoint3x4(root*body.ratio);
            if(body.pelvis!=null)body.pelvis.localPosition=hips*body.ratio;
        }
    }
    // The joints of one skeleton in the library's order.
    internal sealed class Folk9Body
    {
        public readonly Transform[] joints;
        public readonly Transform root,pelvis;
        public readonly Matrix4x4 toRootParent;
        public readonly float ratio;    // hip height against the clip's own body
        public readonly int gender;
        public Folk9Body(Folk9Library library,int gender,Transform body,Dictionary<string,Transform> named){
            this.gender=gender;
            var set=library.sets[gender];
            joints=new Transform[set.bones.Length];
            for(int i=0;i<joints.Length;i++)named.TryGetValue(set.bones[i],out joints[i]);
            named.TryGetValue("Bip01",out root);named.TryGetValue("Bip01 Pelvis",out pelvis);
            toRootParent=root.parent.worldToLocalMatrix*body.localToWorldMatrix;
            ratio=Mathf.Clamp(body.InverseTransformPoint(pelvis.position).y/set.hip,.8f,1.2f);
        }
    }
    // Walk-to-sprint blending for one person, driven by the distance covered,
    // so the planted foot keeps pace with the ground at any speed.
    internal struct Folk9Gait
    {
        public float phase,move;   // cycle position 0..1, idle-to-moving weight
        public float speed;        // smoothed, picks the clips
        public byte contact;
        public struct Mix { public Folk9Clip walk,jog,sprint;public float w,j,s,cycle; }
        public static Mix Choose(Folk9Library.Set set,Folk9Clip walk,float speed){
            var m=new Mix{walk=walk,jog=set["run_neutral"],sprint=set["run_fast_01"]};
            float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,2.9f,speed));
            float fast=Mathf.InverseLerp(m.jog.cycle/m.jog.length,m.sprint.cycle/m.sprint.length,speed);
            m.w=1-run;m.j=run*(1-fast);m.s=run*fast;
            m.cycle=m.w*walk.cycle+m.j*m.jog.cycle+m.s*m.sprint.cycle;
            return m;
        }
        // metres: distance covered this frame; size: body hip ratio times scale.
        public Mix Step(Folk9Library.Set set,Folk9Clip walk,float actual,float metres,float size,float dt){
            speed=Mathf.MoveTowards(speed,actual,dt*7);
            // The body moves off at once, so the legs must be quick to follow.
            move=Mathf.MoveTowards(move,Mathf.Clamp01(actual/.45f),dt*(actual>.05f?9f:3.2f));
            var m=Choose(set,walk,speed);
            if(metres>0)phase=Mathf.Repeat(phase+metres/Mathf.Max(.3f,m.cycle*size),1);
            var lead=m.w>=m.j&&m.w>=m.s?m.walk:m.j>=m.s?m.jog:m.sprint;
            contact=move<.35f&&actual<.3f?(byte)3:lead.Contact(phase);
            return m;
        }
        public void Add(Folk9Pose pose,in Mix m,Folk9Clip idle,float idlePhase){
            float w=Mathf.SmoothStep(0,1,move);
            pose.Add(idle,idlePhase,1-w);
            pose.Add(m.walk,phase,w*m.w);pose.Add(m.jog,phase,w*m.j);pose.Add(m.sprint,phase,w*m.s);
        }
    }
    // One shoe. While the clip has it on the ground its heel or toe is held to
    // the spot it landed on; when held too far behind it takes a small step.
    internal struct Folk9Foot
    {
        Vector3 anchor,offset,from;
        bool locked,heel;
        float step;       // 0 when not stepping
        public float lift;
        public bool Planted=>locked&&step<=0;
        public bool Stepping=>step>0;
        public void Clear(){locked=false;step=0;offset=default;lift=0;}
        // ankle and toe: where the animation puts them (world), clearance above
        // ground of each. Returns the flat correction to add to the leg target.
        public Vector3 Solve(Vector3 ankle,Vector3 toe,float heelClear,float toeClear,bool down,float limit,bool mayStep,float dt){
            lift=0;
            if(step>0){
                step+=dt/.24f;
                if(step>=1){step=0;offset=default;locked=false;}
                else{
                    // Up first, across, then down: no scuffing.
                    float s=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.8f,step));
                    offset=from*(1-s);lift=Mathf.Sin(Mathf.PI*step)*.075f;
                    return offset;
                }
            }
            float ground=Mathf.Min(heelClear,toeClear);
            // Held until the shoe has really left the ground.
            if(!down&&locked&&ground<.022f)down=true;
            // Coming in to land: hold it from the moment it is nearly down.
            if(!down&&!locked&&ground<.018f)down=true;
            if(!down){
                locked=false;
                float free=Mathf.InverseLerp(.012f,.045f,ground);
                offset=Vector3.MoveTowards(offset,Vector3.zero,dt*(.6f+offset.magnitude*9)*free);
                return offset;
            }
            bool lower=locked?(heel?heelClear<toeClear+.015f:heelClear<toeClear-.015f):heelClear<toeClear;
            Vector3 point=lower?ankle:toe;
            point.y=0;
            if(!locked){locked=true;heel=lower;anchor=point+offset;}
            else if(lower!=heel){heel=lower;anchor=point+offset;}
            offset=anchor-point;
            if(offset.sqrMagnitude>limit*limit){
                // Far behind means the body has run off: step even if the other shoe is up.
                if(mayStep||offset.sqrMagnitude>limit*limit*2.6f){step=.001f;from=Vector3.ClampMagnitude(offset,.45f);offset=from;locked=false;}
                else{offset=Vector3.ClampMagnitude(offset,limit);anchor=point+offset;}
            }
            return offset;
        }
    }
}
