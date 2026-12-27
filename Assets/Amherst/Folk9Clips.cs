using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Amherst
{
    // Epic's animations on MetaHuman bodies through Unity's Humanoid system. A pose is a
    // weighted set of clips; a body plays it with an Animator and an animation mixer.
    internal sealed class Folk9Clip
    {
        public string name;
        public AnimationClip clip;
        public float length,cycle;       // cycle: metres per stride (two steps), 0 for clips that stay put
        public int strides=1;            // how many strides one pass of a loop holds
        public float offset;             // where in the clip the left foot first lands
        public float[] stride;           // which stride the feet are in, at the same moments as travel
        public float Speed=>cycle*strides/length;
        public float Phase(float strideCount)=>Mathf.Repeat(strideCount/strides+offset,1);
        public byte[] contact;           // bit 0 left foot down, bit 1 right
        public float close;              // degrees the legs and arms come in (People20Rig.cs)
        public float[] travel;
        public byte Contact(float phase)=>contact.Length==0?(byte)3:contact[Mathf.Min(contact.Length-1,(int)(Mathf.Repeat(phase,1)*contact.Length))];
        static float At(float[] line,float phase){
            if(line==null||line.Length<2)return 0;
            float at=Mathf.Clamp01(phase)*(line.Length-1);
            int a=Mathf.Min(line.Length-2,(int)at);
            return Mathf.Lerp(line[a],line[a+1],at-a);
        }
        // Metres covered from the start of the clip to a moment in it (0..1), and the reverse.
        public float Travelled(float phase)=>At(travel,phase);
        public float StrideAt(float phase)=>At(stride,phase);
        public float PhaseAt(float metres){
            int a=0,b=travel.Length-1;
            if(b<1||metres>=travel[b])return 1;
            while(b-a>1){int m=(a+b)/2;if(travel[m]<=metres)a=m;else b=m;}
            return (a+Mathf.InverseLerp(travel[a],travel[b],metres))/(travel.Length-1);
        }
    }
    internal sealed class Folk9Library
    {
        public sealed class Set {
            public readonly Dictionary<string,Folk9Clip> clips=new Dictionary<string,Folk9Clip>();
            public Folk9Clip this[string name]=>clips.TryGetValue(name,out var c)?c:clips["idle_neutral_01"];
        }
        public readonly Set[] sets={new Set(),new Set()};   // 0 male, 1 female
        public People20Library source;
        public static Folk9Library Load(){
            var source=Resources.Load<People20Library>("People20/library");
            if(!source||source.hero==null||!source.hero.prefab||source.people.Length==0)return null;
            var library=new Folk9Library{source=source};
            foreach(var c in source.clips){
                if(!c.clip)continue;
                var clip=new Folk9Clip{name=c.name,clip=c.clip,length=c.clip.length,cycle=c.cycle,contact=c.contact,travel=c.travel,strides=Mathf.Max(1,c.strides),offset=c.offset,stride=c.stride,close=People20Rig.CloseOf(c.name)};
                if(c.gender!=1)library.sets[0].clips[c.name]=clip;
                if(c.gender!=0)library.sets[1].clips[c.name]=clip;
            }
            return library;
        }
    }
    // A weighted blend: Begin, Add each layer, then Apply to a body.
    internal sealed class Folk9Pose
    {
        public struct Layer { public Folk9Clip clip;public float phase,weight; }
        public readonly Layer[] layers=new Layer[12];
        public int count;
        public void Begin()=>count=0;
        public bool Empty=>count==0;
        // phase is 0..1 round the clip.
        public void Add(Folk9Clip clip,float phase,float weight){
            if(weight<=.001f||clip==null||count==layers.Length)return;
            layers[count++]=new Layer{clip=clip,phase=Mathf.Repeat(phase,1),weight=weight};
        }
        // A walk or run, by the number of strides taken.
        public void Stride(Folk9Clip clip,float strides,float weight)=>Add(clip,clip.Phase(strides),weight);
        // Lay one more clip over what is there: the rest keeps 1-weight.
        public void Over(Folk9Clip clip,float phase,float weight){
            if(weight>=1)count=0;
            if(weight<=.001f)return;
            float total=0;
            for(int i=0;i<count;i++)total+=layers[i].weight;
            if(total>0)for(int i=0;i<count;i++)layers[i].weight*=(1-weight)/total;
            Add(clip,phase,weight);
        }
        public void Apply(Folk9Body body)=>body.rig.Play(this);
        public void Apply(People20Rig rig)=>rig.Play(this);
    }
    // One person's skeleton as the pose and the rag doll use it.
    internal sealed class Folk9Body
    {
        public readonly People20Rig rig;
        public readonly Transform[] joints;
        public readonly Transform pelvis;
        public readonly float ratio;    // size against the body the clips were measured on
        public readonly int gender;
        public Folk9Body(Folk9Library library,int gender,Transform body,Dictionary<string,Transform> named){
            this.gender=gender;
            rig=body.GetComponentInChildren<People20Rig>(true);
            joints=new Transform[named.Count];named.Values.CopyTo(joints,0);
            pelvis=named["Bip01 Pelvis"];
            ratio=Mathf.Clamp(rig.animator.avatar.isHuman?rig.animator.humanScale/library.source.humanScale:1,.8f,1.2f);
        }
    }
    // Walk-to-sprint blending for one person, driven by the distance covered,
    // so the planted foot keeps pace with the ground at any speed.
    internal struct Folk9Gait
    {
        public float phase,move;   // strides taken (0..60), idle-to-moving weight
        public float speed;        // smoothed, picks the clips
        public byte contact;
        public struct Mix { public Folk9Clip walk,jog,sprint;public float w,j,s,cycle; }
        public static Mix Choose(Folk9Library.Set set,Folk9Clip walk,float speed){
            var m=new Mix{walk=walk,jog=set["run_neutral"],sprint=set["run_fast_01"]};
            float run=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.9f,2.9f,speed));
            float fast=Mathf.InverseLerp(m.jog.Speed,m.sprint.Speed,speed);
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
            if(metres>0)phase=Mathf.Repeat(phase+metres/Mathf.Max(.3f,m.cycle*size),60);
            var lead=m.w>=m.j&&m.w>=m.s?m.walk:m.j>=m.s?m.jog:m.sprint;
            contact=move<.35f&&actual<.3f?(byte)3:lead.Contact(lead.Phase(phase));
            return m;
        }
        public void Add(Folk9Pose pose,in Mix m,Folk9Clip idle,float idlePhase){
            float w=Mathf.SmoothStep(0,1,move);
            pose.Add(idle,idlePhase,1-w);
            pose.Stride(m.walk,phase,w*m.w);pose.Stride(m.jog,phase,w*m.j);pose.Stride(m.sprint,phase,w*m.s);
        }
    }
    // One shoe. While the clip has it on the ground its heel or toe is held to
    // the spot it landed on; when held too far behind it takes a small step.
    internal struct Folk9Foot
    {
        Vector3 anchor,offset,from;
        Vector3 lastAnkle,lastToe;   // where the shoe was put last frame
        float held;                  // the way it pointed when it landed
        bool pointed;
        public float turn;           // degrees round the ankle that keep it pointing there
        bool locked,heel;
        float step;       // 0 when not stepping
        float air;        // 1 while the shoe swings past
        public float lift;
        public bool Planted=>locked&&step<=0;
        public bool Stepping=>step>0;
        public void Clear(){locked=false;step=air=0;offset=default;lift=0;turn=0;pointed=false;}
        // The clip twists a planted shoe round its ankle, which sweeps the toe over the ground: hold it still.
        // Call before Solve, and give Solve the turned toe.
        public Vector3 Turn(Vector3 ankle,Vector3 toe,float clear,bool down,float dt){
            Vector3 line=toe-ankle;
            float way=Mathf.Atan2(line.x,line.z)*Mathf.Rad2Deg;
            if(down&&step<=0){
                if(!pointed){pointed=true;held=way+turn;}
                turn=Mathf.Clamp(Mathf.DeltaAngle(way,held),-20,20);held=way+turn;
            }else{
                pointed=false;
                if(clear+lift>.02f)turn=Mathf.MoveTowards(turn,0,200*dt);
            }
            return ankle+Quaternion.AngleAxis(turn,Vector3.up)*line;
        }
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
                    air=0;offset=from*(1-s);lift=Mathf.Sin(Mathf.PI*step)*.075f;
                    return offset;
                }
            }
            float ground=Mathf.Min(heelClear,toeClear);
            // Epic's walk swings the shoe past only 2 cm up, which scrapes on real ground: carry it higher.
            // It stays up until the clip's own contact mark: landing it by height as well held and
            // released the shoe on alternate frames, so it shook and skimmed the ground before every step.
            air=Mathf.MoveTowards(air,down?0:1,dt/.07f);
            lift=.03f*Mathf.SmoothStep(0,1,air);
            if(!down){
                locked=false;
                float free=Mathf.InverseLerp(.004f,.03f,ground+lift);
                offset=Vector3.MoveTowards(offset,Vector3.zero,dt*(.6f+offset.magnitude*9)*free);
                return offset;
            }
            bool lower=locked?(heel?heelClear<toeClear+.015f:heelClear<toeClear-.015f):heelClear<toeClear;
            Vector3 point=lower?ankle:toe;
            point.y=0;
            if(!locked){locked=true;heel=lower;anchor=point+offset;}
            // Heel to toe: hold the toe where it was last frame, or the shoe jumps by a frame of the clip's own drift.
            else if(lower!=heel){heel=lower;anchor=lower?lastAnkle:lastToe;}
            offset=anchor-point;
            if(offset.sqrMagnitude>limit*limit){
                // Far behind means the body has run off: step even if the other shoe is up.
                if(mayStep||offset.sqrMagnitude>limit*limit*2.6f){step=.001f;from=Vector3.ClampMagnitude(offset,.45f);offset=from;locked=false;}
                else{offset=Vector3.ClampMagnitude(offset,limit);anchor=point+offset;}
            }
            lastAnkle=ankle+offset;lastToe=toe+offset;lastAnkle.y=lastToe.y=0;
            return offset;
        }
    }
}
