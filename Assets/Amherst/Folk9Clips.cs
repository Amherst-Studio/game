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
        public bool Loops=>clip.isLooping;
        public float Phase(float strideCount)=>Mathf.Repeat(strideCount/strides+offset,1);
        public byte[] contact;           // bit 0 left foot down, bit 1 right
        public float close;              // degrees the legs and arms come in, below 0 the legs go out (People20Rig.cs)
        public float[] travel,turn,forward,up;
        public float height,exitPhase;
        public int shelf;
        public People20Library.Grip[] hands;
        public float Forward(float phase)=>At(forward,phase);
        public float Rise(float phase)=>At(up,phase);
        // Enter a shorter climb where the remaining vertical travel matches the ledge.
        public float ClimbPhase(float t,float rise){
            if(rise>=height)return t;
            int a=0,b=up.Length-1;
            float skip=height-Mathf.Max(0,rise);
            while(b-a>1){int m=(a+b)/2;if(up[m]<=skip)a=m;else b=m;}
            float start=(a+Mathf.InverseLerp(up[a],up[b],skip))/(up.Length-1);
            return Mathf.Lerp(start,1,t);
        }
        public float TurnPhase(float fraction){
            if(fraction<=0||fraction>=1)return Mathf.Clamp01(fraction);
            int a=0,b=turn.Length-1;
            float angle=Mathf.Abs(turn[b])*fraction;
            while(b-a>1){int m=(a+b)/2;if(Mathf.Abs(turn[m])<=angle)a=m;else b=m;}
            return (a+Mathf.InverseLerp(Mathf.Abs(turn[a]),Mathf.Abs(turn[b]),angle))/(turn.Length-1);
        }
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
        // The moment in a start clip when so many strides are taken.
        public float PhaseOfStride(float strides)=>PhaseAt(stride,strides);
        public float PhaseAt(float metres)=>PhaseAt(travel,metres);
        // At a pause take the last equal sample, so the next step starts after the pause.
        static float PhaseAt(float[] line,float value){
            int a=0,b=line.Length-1;
            if(b<1||value>=line[b])return 1;
            while(b-a>1){int m=(a+b)/2;if(line[m]<=value)a=m;else b=m;}
            return (a+Mathf.InverseLerp(line[a],line[b],value))/(line.Length-1);
        }
    }
    internal sealed class Folk9Library
    {
        public sealed class Set {
            public readonly Dictionary<string,Folk9Clip> clips=new Dictionary<string,Folk9Clip>();
            public Folk9Clip this[string name]=>clips.TryGetValue(name,out var c)?c:clips["idle_neutral_01"];
            // Every walk and run, slowest first (Folk9Gait).
            Folk9Clip[] gaits;
            internal void Player(Set source){
                clips["hit"]=source.clips["hit"];
                gaits=new[]{clips["own_walk"],clips["own_jog"],clips["own_run"],clips["own_sprint"]};
            }
            public Folk9Clip[] Gaits{get{
                if(gaits!=null)return gaits;
                var found=new List<Folk9Clip>();
                foreach(var n in new[]{"walk_slow","walk_easy","walk_neutral","run_easy","run_neutral","run_fast_01"})if(clips.TryGetValue(n,out var c)&&c.cycle>0)found.Add(c);
                found.Sort((a,b)=>a.Speed.CompareTo(b.Speed));
                return gaits=found.ToArray();
            }}
        }
        public readonly Set[] sets={new Set(),new Set()};   // 0 male, 1 female
        internal readonly Set[] players={new Set(),new Set()};
        public People20Library source;
        public static Folk9Library Load(People20Library source){
            if(!source||source.hero==null||!source.hero.prefab||source.people.Length==0)return null;
            var library=new Folk9Library{source=source};
            foreach(var c in source.clips){
                if(!c.clip)continue;
                var clip=new Folk9Clip{name=c.name,clip=c.clip,length=c.clip.length,cycle=c.cycle,contact=c.contact,travel=c.travel,strides=Mathf.Max(1,c.strides),offset=c.offset,stride=c.stride,close=People20Rig.CloseOf(c.name,c.gender==1)};
                if(c.name.StartsWith("own_",System.StringComparison.Ordinal)){
                    clip.turn=c.turn;clip.forward=c.forward;clip.up=c.up;clip.height=c.height;
                    clip.hands=c.hands;clip.shelf=c.shelf;clip.exitPhase=c.exitPhase;
                    foreach(var set in library.players)set.clips[c.name]=clip;
                    continue;
                }
                if(c.gender!=1)library.sets[0].clips[c.name]=clip;
                if(c.gender!=0)library.sets[1].clips[c.name]=clip;
            }
            for(int i=0;i<2;i++)library.players[i].Player(library.sets[i]);
            return library;
        }
    }
    // A weighted blend: Begin, Add each layer, then Apply to a body.
    internal sealed class Folk9Pose
    {
        public struct Layer { public Folk9Clip clip;public float phase,weight; }
        public readonly Layer[] layers=new Layer[20];
        public int count;
        internal bool player;
        public bool planted;            // the caller puts the shoes on the ground itself (Folk9Foot)
        public void Begin(bool planted=false,bool player=false){count=0;this.player=player;this.planted=planted;}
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
        internal byte Support(){
            float left=0,right=0;
            for(int i=0;i<count;i++){
                ref var layer=ref layers[i];
                byte feet=layer.clip.Contact(layer.phase);
                if((feet&1)!=0)left+=layer.weight;
                if((feet&2)!=0)right+=layer.weight;
            }
            return (byte)((left>.55f?1:0)|(right>.55f?2:0));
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
            // Include intermediate spine and neck joints lost by the short name map.
            var chain=new HashSet<Transform>();
            foreach(var bone in named.Values)
                for(var t=bone;t&&t!=body&&chain.Add(t);t=t.parent){}
            joints=new Transform[chain.Count];chain.CopyTo(joints);
            pelvis=named["Bip01 Pelvis"];
            ratio=Mathf.Clamp(rig.animator.avatar.isHuman?rig.animator.humanScale/library.source.humanScale:1,.8f,1.2f)*Stature27.Worn(rig);
        }
    }
    // Hands over from what a body did to what it does next, as Unity's own cross-fade does: the old
    // clips play on, slowing down, while the new ones come in. A change during a change starts from
    // the mix that is on the screen.
    internal sealed class Folk9Fade
    {
        struct Old { public Folk9Clip clip;public float phase,rate,weight; }
        readonly Old[] old=new Old[20],shown=new Old[20];
        int olds,showns,key;
        float time=1,length=1,entryPhase536;
        bool any;
        internal int Key=>key;
        public bool Blending48=>olds>0&&time<length;
#if AMHERST_TESTS
        internal float Step131Weight=>Blending48?Mathf.SmoothStep(0,1,time/length):1;
#endif
        public void Reset(){any=false;olds=showns=0;time=length=1;}
        // key: what the body is doing. A new one fades in over 'seconds'.
        public void Blend(Folk9Pose pose,int key,float seconds,float dt,float stride=-1){
            if(any&&key!=this.key){
                olds=0;
                for(int i=0;i<showns;i++)if(shown[i].weight>.001f)old[olds++]=shown[i];
                time=0;length=Mathf.Max(.01f,seconds);
                entryPhase536=pose.layers[0].phase;
            }
            this.key=key;any=true;
            float total=0;
            for(int i=0;i<pose.count;i++)total+=pose.layers[i].weight;
            if(total<=0)return;
            for(int i=0;i<pose.count;i++)pose.layers[i].weight/=total;
            time+=dt;
            if(time<length&&olds>0){
                float t=time/length;
                float k=Mathf.SmoothStep(0,1,t),sum=0;
                if(pose.player&&pose.layers[0].clip.name=="own_climb"){
                    // Start reaching early so the shoulders can slow down as the palms turn over.
                    const float rise=.14f,fall=.24f,cruise=1/(1-(rise+fall)*.5f);
                    float reach=t<rise?t*t/(2*rise)*cruise:t>1-fall?
                        1-(1-t)*(1-t)/(2*fall)*cruise:(t-rise*.5f)*cruise;
                    k=Mathf.Lerp(reach,t,.2f);
                    // A low ledge skips the windup. Release idle before the wall brace
                    // and keep the shoulder easing through the grip change.
                    float skip=Mathf.InverseLerp(.24f,.31f,entryPhase536);
                    k+=1.7f*skip*k*(1-k)*(1-k);
                }
                bool pivot=pose.player&&pose.layers[0].clip.name is "own_pivot_180" or "own_pivot_180_other";
                for(int i=0;i<olds;i++)sum+=old[i].weight;
                for(int i=0;i<pose.count;i++)pose.layers[i].weight*=k;
                for(int i=0;i<olds;i++){
                    ref var o=ref old[i];
                    // Keep outgoing strides in step with the two new speed samples.
                    if(stride>=0&&o.clip.Loops&&o.clip.cycle>0)o.phase=o.clip.Phase(stride);
                    // The trailing leg is still folding when the motor starts to turn.
                    else if(pivot&&o.clip.cycle>0)o.phase+=o.rate*dt*(1-k);
                    else if(pose.player&&o.clip.turn!=null&&o.clip.turn.Length>1&&o.rate>0&&o.phase<1){
                        // The last few degrees can consume the whole pivot tail in two frames.
                        float tail=1-o.phase;
                        float decay=Mathf.Exp(-o.rate*dt/tail);
                        o.phase+=tail*(1-decay);
                        o.rate*=decay;
                    }else o.phase+=o.rate*dt*(1-time/length);
                    o.phase=o.clip.Loops?Mathf.Repeat(o.phase,1):Mathf.Clamp(o.phase,0,.999f);
                    pose.Add(o.clip,o.phase,(1-k)*o.weight/sum);
                }
            }else olds=0;
            // What is shown now, and how fast each clip runs.
            for(int i=0;i<pose.count;i++){
                ref var layer=ref pose.layers[i];
                float rate=0,near=.2f;
                if(dt>1e-5f)for(int j=0;j<showns;j++){
                    if(shown[j].clip!=layer.clip)continue;
                    float step=Mathf.Repeat(layer.phase-shown[j].phase+.5f,1)-.5f;
                    if(Mathf.Abs(step)<near){near=Mathf.Abs(step);rate=step/dt;}
                }
                next[i]=new Old{clip=layer.clip,phase=layer.phase,rate=rate,weight=layer.weight};
            }
            showns=pose.count;
            System.Array.Copy(next,shown,showns);
        }
        // A start ends exactly in a frame of the loop it leads to. It fades out as that loop, not frozen in its last frame.
        internal void Continue(Folk9Clip ended,Folk9Clip loop,float strides){
            for(int i=0;i<showns;i++)if(shown[i].clip==ended){shown[i].clip=loop;shown[i].phase=loop.Phase(strides);}
        }
        // Contact follows the visible clip through a reversal, including interrupted fades.
        internal byte Anim124Contact(Folk9Pose pose,byte down){
            if(!Blending48||pose.count==0)return down;
            int lead=0;
            for(int i=1;i<pose.count;i++)if(pose.layers[i].weight>pose.layers[lead].weight)lead=i;
            ref var layer=ref pose.layers[lead];
            return layer.clip.Contact(layer.phase);
        }
        readonly Old[] next=new Old[20];
    }
    // Stroll to sprint for one person: Unity's one-dimensional blend tree, played by the distance
    // covered. Two neighbouring clips are mixed so that together they go as fast as the body does.
    // Steps then come as long and as often as they do in life: one clip for every speed made people
    // walk with the strides of a hurry in slow motion.
    internal struct Folk9Gait
    {
        public float phase,move;   // strides taken (0..60), idle-to-moving weight
        public float speed;        // smoothed, picks the clips
        public byte contact;
        internal float stairRun450,stairRise450;
        internal bool turn478,pivot496;
        Folk9Clip anim128Lead;
        internal void Anim128Phase(float feet){
            phase=feet;
            contact=anim128Lead.Contact(anim128Lead.Phase(feet));
        }
        float[] mix;               // weight of each of the set's Gaits
        bool refill48;
        public void Prepare48(Folk9Library.Set set){
            mix=new float[set.Gaits.Length];
            refill48=true;
        }
        public void Reset48(float initial,float stride){
            move=initial>.1f?1:0;speed=initial;phase=stride;contact=3;refill48=true;
            stairRun450=stairRise450=0;turn478=pivot496=false;
        }
        // Where a speed lies among the clips: 'high' of the way from clip 'low' to the next.
        static void Place(Folk9Clip[] gaits,float speed,out int low,out float high){
            for(low=0;low<gaits.Length-2&&speed>gaits[low+1].Speed;)low++;
            high=Mathf.InverseLerp(gaits[low].Speed,gaits[low+1].Speed,speed);
        }
        // Metres per stride at a steady speed.
        public static float Cycle(Folk9Library.Set set,float speed){
            Place(set.Gaits,speed,out int low,out float high);
            return Mathf.Lerp(set.Gaits[low].cycle,set.Gaits[low+1].cycle,high);
        }
        // The clip that leads at a steady speed: its contact marks tell which shoe is down.
        public static Folk9Clip Lead(Folk9Library.Set set,float speed){
            Place(set.Gaits,speed,out int low,out float high);
            return set.Gaits[high>.5f?low+1:low];
        }
        // One moment of a steady walk or run.
        public static void Steady(Folk9Library.Set set,Folk9Pose pose,float speed,float strides,float weight){
            Place(set.Gaits,speed,out int low,out float high);
            if(pose.player){
                // Round the change of slope at jog and run without delaying the stride.
                var clips=set.Gaits;
                int mid=high>.5f?low+1:low;
                if(mid>0&&mid<clips.Length-1){
                    float center=clips[mid].Speed;
                    float slower=center-clips[mid-1].Speed,faster=clips[mid+1].Speed-center;
                    float width=Mathf.Min(.45f,.5f*Mathf.Min(slower,faster));
                    float d=speed-center;
                    if(Mathf.Abs(d)<width){
                        float before=(width-d)*(width-d)/(4*width*slower);
                        float after=(width+d)*(width+d)/(4*width*faster);
                        pose.Stride(clips[mid-1],strides,weight*before);
                        pose.Stride(clips[mid],strides,weight*(1-before-after));
                        pose.Stride(clips[mid+1],strides,weight*after);
                        return;
                    }
                }
            }
            pose.Stride(set.Gaits[low],strides,weight*(1-high));pose.Stride(set.Gaits[low+1],strides,weight*high);
        }
        // metres: distance covered this frame; size: body hip ratio times scale; own: a clip of their own, for the hurt.
        // Returns the metres in a stride of this body now.
        public float Step(Folk9Library.Set set,Folk9Clip own,float actual,float metres,float size,float dt,float cycle277=0){
            speed=Mathf.MoveTowards(speed,actual,dt*7);
            // The body moves off at once, so the legs must be quick to follow.
            move=Mathf.MoveTowards(move,Mathf.Clamp01(actual/.45f),dt*(actual>.05f?9f:3.2f));
            var gaits=set.Gaits;
            bool fresh=mix==null||mix.Length!=gaits.Length;
            if(fresh)mix=new float[gaits.Length];
            fresh|=refill48;refill48=false;
            // Taller people take longer steps at the same speed.
            Place(gaits,speed/size,out int low,out float high);
            float sum=0,cycle=0;int lead=0;
            for(int i=0;i<gaits.Length;i++){
                float want=i==low?1-high:i==low+1?high:0;
                mix[i]=fresh||move<.05f?want:Mathf.MoveTowards(mix[i],want,dt*5);     // a walk turns into a run in a fifth of a second
                sum+=mix[i];cycle+=mix[i]*gaits[i].cycle;
                if(mix[i]>mix[lead])lead=i;
            }
            for(int i=0;i<gaits.Length;i++)mix[i]/=sum;
            cycle=own!=null?own.cycle:cycle/sum;
            cycle=Mathf.Max(.3f,own==null&&cycle277>0?cycle277:cycle*size);
            if(metres>0)phase=Mathf.Repeat(phase+metres/cycle,60);
            anim128Lead=own??gaits[lead];
            if(move<.35f&&actual<.3f)contact=3;
            else Anim128Phase(phase);
            return cycle;
        }
        public void Add(Folk9Library.Set set,Folk9Clip own,Folk9Pose pose,float weight){
            if(own!=null){pose.Stride(own,phase,weight);return;}
            for(int i=0;i<mix.Length;i++)pose.Stride(set.Gaits[i],phase,weight*mix[i]);
        }
        public float Walking=>Mathf.SmoothStep(0,1,move);
    }
    // The ground under one shoe, in metres above the ground under the body.
    internal struct Folk9Step
    {
        public float ground,near,clear;   // near: 1 on the ground, 0 swinging high; clear: how high the clip carries the shoe
        public bool stands;
        // How much higher than on level ground the shoe goes, when the hips are 'hips' higher. It never swings into a ledge.
        public float Rise(float hips)=>Mathf.Max(Mathf.Lerp(hips,ground,near),ground-.8f*Mathf.Max(0,clear));
    }
    // Both shoes of a body, and how far its hips have come down after them.
    internal struct Folk9Soles
    {
        public Folk9Foot left,right;
        public float sink,sinkSpeed;
        internal Vector3 shift443,shiftRate443;
        internal float stageTime443;
        internal float sink347=>-shift443.y;
        public Vector3 was;
        float floor,floorSpeed,anim124Drop,anim124DropRate;
        internal float Anim124Drop(float target,float dt,float slack=.009f){
            // Keep a little knee bend as the weight leaves the lower tread.
            if(dt<=0)return anim124Drop;
            anim124Drop=Mathf.SmoothDamp(anim124Drop,target,ref anim124DropRate,.055f,2,dt);
            // Recover from the height the hips actually reached.
            return anim124Drop=Mathf.Max(anim124Drop,target-slack);
        }
        bool stood;
        public void Clear(){
            left.Clear();right.Clear();
            sink=sinkSpeed=floorSpeed=anim124Drop=anim124DropRate=stageTime443=0;
            shift443=shiftRate443=default;stood=false;
        }
        // The height the hips stand over: on the line from the shoe behind to the one ahead, a little before the hips, so that
        // a slope stays a slope. Never more than 3.5 cm under the shoe that stands lowest. aheadA, aheadB: metres before the hip.
        public float Floor(float height,in Folk9Step a,in Folk9Step b,float aheadA,float aheadB,float walking,float dt){
            bool first=aheadA>aheadB;
            float back=first?aheadB:aheadA,front=first?aheadA:aheadB;
            float want=Mathf.Lerp(first?b.ground:a.ground,first?a.ground:b.ground,(.15f-back)/Mathf.Max(.05f,front-back));
            float low=Mathf.Min(a.stands?a.ground:9,b.stands?b.ground:9),high=Mathf.Max(a.stands?a.ground:-9,b.stands?b.ground:-9);
            if(low<9)want=Mathf.Clamp(want,low-.035f,high+.07f);
            // Someone who waits with one foot on the kerb stands on the lower one.
            want=height+Mathf.Lerp(Mathf.Min(a.ground,b.ground),want,walking);
            if(!stood){stood=true;floor=want;floorSpeed=0;}
            if(dt>0)floor=Mathf.SmoothDamp(floor,want,ref floorSpeed,.035f,.7f,dt);
            return floor=Mathf.Clamp(floor,height-.25f,height+.25f);
        }
    }
    // One shoe. While the clip has it on the ground its heel or toe is held to
    // the spot it landed on; when held too far behind it takes a small step.
    internal struct Folk9Foot
    {
        Vector3 anchor,offset,from,ankleWas,toeWas;   // the last two: where both were put last time
        float anim128Yaw,anim128Twist,anim128Lip;
        float swing308,level308,settle335,turnFade335;
        internal float rawFlex321,flex321,change347;
        internal float error443,rate443,shelfFlex443,entryRate443;
        internal bool flight450,down478;
        internal Vector3 lift450,tread450;
        internal Quaternion takeoff450,landing450;
        internal float progress450,roll450,pitch450;
        internal float liftPhase489,load536;
        internal bool pivot536;
        internal const float StairSwing536=.16f;
#if AMHERST_TESTS
        internal Vector3 target489;
#endif
        internal bool brace443;
        internal bool sampled321;
        internal Vector3 pole321,liftLine496;
        internal Vector3 liftRate536;
        internal float liftTime496;
        Quaternion rollDelta496;
        float rollTime496;
        bool missed308;
        Quaternion facing308,rawTurn328,turn328;
        Vector3 raw328,rawNow328,slip328;
        Quaternion rawTurnNow328;
        internal bool Swing308=>swing308>0;
        internal bool Missed308=>missed308;
        internal float Level308=>level308;
        internal float Settle335=>settle335;
        internal Vector3 Ankle364=>ankleWas;
        internal Quaternion Facing450=>facing308;
        internal float Raw370=>raw328.y;
        internal Vector3 Carry443(Vector3 hips,bool stage,Vector3 line,Quaternion facing){
            if(swing308<=0)return hips;
            if(pivot536&&!stage&&liftLine496!=default){
                // Move with the turning hips. A world-space offset sweeps the shoe across the other leg.
                if(liftTime496>=.12f)return hips;
                float t=liftTime496/.12f;
                var start=liftLine496+liftRate536*(liftTime496/(1+2*t));
                var direction=Vector3.Slerp(facing*start.normalized,line.normalized,Mathf.SmoothStep(0,1,t));
                return hips+direction*line.magnitude-line;
            }
            float w=Mathf.SmoothStep(0,1,swing308);
            return slip328*w+Vector3.up*(.035f*4*w*(1-w))+hips*(stage?1-w:1);
        }
        // Choose the contact point with the same rotation the ankle will use.
        internal Quaternion Facing478(Quaternion rotation,float dt){
            if(!locked)turnFade335=flight450?0:swing308;
            if(turnFade335<=0)return rotation;
            turnFade335=Mathf.Max(0,turnFade335-dt/.12f);
            return Quaternion.Slerp(Quaternion.identity,turn328,Mathf.SmoothStep(0,1,turnFade335))*rotation;
        }
        // Transfer to the last solved tip, never to the incoming clip's raw tip.
        internal Vector3 Hold(Vector3 ankle,Vector3 toe,bool onToe,float level,float sole,Vector3 hips,Vector3 carry,float dt,bool stage,Quaternion sample,Quaternion rotation){
            var point=onToe?toe:ankle;
            rawNow328=ankle;rawTurnNow328=sample;
            if(!locked){
                liftLine496=liftRate536=default;
                load536=0;
                if(flight450){
                    carry=tread450-ankle;
                    carry.y=level-sole;
                    flight450=false;
                    swing308=0;
                }
                anchor=point+carry;level308=level;settle335=sole+carry.y-level;swing308=0;
                ankleWas=ankle+carry;raw328=ankle;rawTurn328=sample;
            }else{
                if(heel==onToe)anchor=onToe?toeWas:ankleWas;
                float gap=sole+hips.y-level308;
                // Follow the clip when it is already bringing the shoe to the surface, then ease any remainder.
                // No faster than the clip itself moves the ankle: at the end of a climb the gap closes in one frame.
                if(settle335>0)settle335=Mathf.Max(Mathf.Min(settle335,Mathf.Max(0,gap)),settle335-Mathf.Max(0,raw328.y-ankle.y)-dt*.35f);
                else if(settle335<0)settle335=Mathf.Max(settle335,Mathf.Min(0,gap));
                // Out of the ground quickly, down onto it gently.
                settle335=Mathf.MoveTowards(settle335,0,dt*(settle335<0?.9f:.35f));
            }
            load536=Mathf.Min(1,load536+dt/.065f);
            if(!stage)settle335=Mathf.Max(0,settle335);
            if(!locked)facing308=rotation;
            locked=true;heel=!onToe;
            var goal=ankle+(anchor-point);
            goal.y=ankle.y+(level308+settle335)-sole;
            return goal;
        }
        internal Vector3 Release308(Vector3 ankle,ref Quaternion rotation,Vector3 hips,float dt,bool missed,bool stage,Vector3 line,Quaternion facing){
            missed308=missed;
            if(locked){
                locked=false;
                swing308=1;
                liftTime496=0;
                // Keep the swing relative to the hips as the other shoe takes the weight.
                slip328=ankleWas-raw328-(stage?Vector3.zero:hips);
                turn328=facing308*Quaternion.Inverse(rawTurn328);
            }
            if(swing308<=0)return ankle;
            liftTime496+=dt;
            swing308=Mathf.Max(0,swing308-dt/Mathf.Lerp(.12f,.24f,slip328.magnitude/.3f));
            if(flight450)return ankle;
            float w=Mathf.SmoothStep(0,1,swing308);
            // The clip already rolls the ankle. Release only the offset from the pin.
            rotation=Quaternion.Slerp(Quaternion.identity,turn328,w)*rotation;
            return ankle+Carry443(hips,stage,line,facing);
        }
        // The stair arc replaces the clip. Start it at the toe's last rolling speed.
        internal Quaternion StairRoll536(Quaternion land){
            float t=progress450;
            // Clear the nose before leveling the shoe on the way up.
            float flatten=down478?t:t*t*(2-t);
            var rotation=Quaternion.Slerp(takeoff450,land,Mathf.SmoothStep(0,1,flatten));
            if(heel||rollTime496<=0)return rotation;
            float tail=down478?Mathf.Max(0,1-2*t):1-t;
            // A held network sample must hold the toe as well.
            float seconds=StairSwing536*t*tail*tail;
            var delta=Quaternion.RotateTowards(Quaternion.identity,rollDelta496,540*rollTime496);
            return Quaternion.SlerpUnclamped(Quaternion.identity,delta,seconds/rollTime496)*rotation;
        }
        internal void Solved308(Vector3 ankle,Vector3 toe,Quaternion rotation,float dt){
            if(!locked)return;
            rollDelta496=rotation*Quaternion.Inverse(facing308);
            rollTime496=dt;
            Anim124Solved(ankle,toe);facing308=rotation;
            raw328=rawNow328;rawTurn328=rawTurnNow328;
        }
        bool pointed;
        internal void Anim124Solved(Vector3 ankle,Vector3 toe){
            // Hand the real contact to the other end after the ankle tilts.
            ankleWas=ankle;toeWas=toe;
        }
        public float turn;           // degrees round the ankle that keep it pointing there
        bool locked,heel;
        float step;       // 0 when not stepping
        float air;        // 1 while the shoe swings past
        public float lift;
        public float tiptoe;     // degrees the heel is lifted because the leg is too short
        public bool Planted=>locked&&step<=0;
        public bool Stepping=>step>0;
        public bool OnToe=>Planted&&!heel;
        // 1 on the ground, 0 in the air, and in between while it is set down or picked up.
        public float Grip=>1-Mathf.SmoothStep(0,1,step>0?Mathf.Min(step,1-step)*4:air);
        // How far down to put a shoe that the clip carries 'clear' above the ground: the soles of the people who
        // made the clips were other ones. Without a step in it, a shoe never drops or jumps.
        public static float Settle(float clear,float grip)=>clear*grip*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.09f,clear)));
        // The hips come down with the shoe that is put down, all but what stretches the leg a little.
        // Left up where the clip has them, the standing leg ran out of length: a stiff knee through half of every step.
        public static float Sink(float now,ref float speed,float settle,float dt)=>dt<=0?now:Mathf.SmoothDamp(now,Mathf.Max(0,settle-.014f),ref speed,.07f,1,dt);
        // The height of the ground under this shoe. One that stands keeps the ground it came down on: at a kerb the spot under
        // the ankle changes sides while the heel rolls up, and the hips fell 11 cm for three frames.
        public float Ground(float surface,float dt){
            if(!grounded||Mathf.Abs(surface-ground)>.5f){grounded=true;ground=under=surface;}
            if(!Planted||!anim124WasDown||Mathf.Abs(under-surface)>.26f)under=surface;
            anim124WasDown=Planted;
            return ground=Mathf.MoveTowards(ground,under,dt*2.5f);
        }
        float ground,under;
        bool grounded,anim124WasDown;
        public void Clear(){locked=grounded=anim124WasDown=missed308=sampled321=false;pole321=default;swing308=settle335=turnFade335=step=air=tiptoe=0;offset=default;lift=0;turn=0;pointed=false;
            error443=rate443=shelfFlex443=entryRate443=0;
            flight450=down478=pivot536=false;roll450=pitch450=load536=0;
            brace443=false;
            liftTime496=rollTime496=0;liftLine496=liftRate536=default;
        }
        // The clip twists a planted shoe round its ankle, which sweeps the toe over the ground: hold it still.
        // Call before Solve, and give Solve the turned toe.
        public Vector3 Turn(Vector3 ankle,Vector3 toe,Quaternion shoe,float clear,bool down,float dt){
            Vector3 line=toe-ankle;
            if(dt<=0)return ankle+Quaternion.AngleAxis(turn,Vector3.up)*line;
            // Twist about up stays defined when the toe points straight down.
            float way=2*Mathf.Atan2(shoe.y,shoe.w)*Mathf.Rad2Deg;
            // Follow the short arc each frame, even when a pivot crosses 180 degrees.
            float delta=Mathf.DeltaAngle(way,anim128Yaw);
            anim128Yaw=way;
            if(down&&step<=0){
                if(pointed)turn=Mathf.Clamp(turn+delta,-72,72);
                pointed=true;
            }else{
                pointed=false;
                if(step>0){
                    // Lift the sole before the shoe turns.
                    float swing=Mathf.InverseLerp(.1f,1,step);
                    float release=Mathf.Lerp(swing,Mathf.SmoothStep(0,1,swing),.8f);
                    anim128Twist=Mathf.Clamp(anim128Twist+delta,-72,72);
                    turn=anim128Twist*(1-release);
                }else if(clear+lift>.02f){
                    float unwind=Mathf.Min(400,20+12*Mathf.Abs(turn));
                    turn=Mathf.MoveTowards(turn,0,unwind*dt);
                }
            }
            return ankle+Quaternion.AngleAxis(turn,Vector3.up)*line;
        }
        // ankle and toe: where the animation puts them (world), clearance above
        // ground of each; ahead: metres the shoe is in front of the hip. Returns the flat correction to add to the leg target.
        public Vector3 Solve(Vector3 ankle,Vector3 toe,float heelClear,float toeClear,float ahead,bool down,float limit,bool mayStep,float dt){
            lift=0;
            if(step>0){
                step+=dt/.24f;
                if(step>=1){step=0;offset=default;locked=false;}
                else{
                    // Up first, across, then down: no scuffing.
                    float s=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.8f,step));
                    air=0;
                    offset=from*(1-s);offset.y=0;
                    float arc=Mathf.Sin(Mathf.PI*step);
                    lift=arc*arc*.075f;
                    return offset;
                }
            }
            float ground=Mathf.Min(heelClear,toeClear);
            // A clip marker can lead the blended sole by several frames after flight.
            if(!locked&&ground>.035f)down=false;
            // Epic's walk swings the shoe past only 2 cm up, which scrapes on real ground: carry it higher.
            // It stays up until the clip's own contact mark: landing it by height as well held and
            // released the shoe on alternate frames, so it shook and skimmed the ground before every step.
            air=Mathf.MoveTowards(air,down?0:1,dt/.07f);
            // Once past the other leg it comes down again, or the heel would land on a bent knee.
            lift=.03f*Mathf.SmoothStep(0,1,air)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.32f,ahead)));
            if(!down){
                locked=false;
                float free=Mathf.InverseLerp(.004f,.03f,ground+lift)*(1-Grip);
                offset=Vector3.MoveTowards(offset,Vector3.zero,dt*(.6f+offset.magnitude*9)*free);
                return offset;
            }
            bool lower=locked?(heel?heelClear<toeClear+.015f:heelClear<toeClear-.015f):heelClear<toeClear;
            Vector3 point=lower?ankle:toe;
            point.y=0;
            if(!locked){
                locked=true;heel=lower;anchor=point+offset;
            }
            // The heel hands over to the toe where the toe already is. Held from where the clip has it now,
            // the shoe slid by what the clip's own foot drifts in one frame.
            else if(lower!=heel){heel=lower;anchor=lower?ankleWas:toeWas;anchor.y=0;}
            offset=anchor-point;
            if(offset.sqrMagnitude>limit*limit){
                // Far behind means the body has run off: step even if the other shoe is up.
                // Otherwise it waits for the other one where it is: pulled along at the limit it slid.
                if(mayStep||offset.sqrMagnitude>limit*limit*2.6f){
                    step=.001f;anim128Twist=turn;
                    from=Vector3.ClampMagnitude(offset,.45f);offset=from;locked=false;
                }
            }
            return offset;
        }
    }
}
