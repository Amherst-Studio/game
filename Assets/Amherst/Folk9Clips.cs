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
        // The moment in a start clip when so many strides are taken.
        public float PhaseOfStride(float strides){
            int a=0,b=stride.Length-1;
            if(b<1||strides>=stride[b])return 1;
            while(b-a>1){int m=(a+b)/2;if(stride[m]<=strides)a=m;else b=m;}
            return (a+Mathf.InverseLerp(stride[a],stride[b],strides))/(stride.Length-1);
        }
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
            // Every walk and run, slowest first (Folk9Gait).
            Folk9Clip[] gaits;
            public Folk9Clip[] Gaits{get{
                if(gaits!=null)return gaits;
                var found=new List<Folk9Clip>();
                foreach(var n in new[]{"walk_slow","walk_easy","walk_neutral","run_easy","run_neutral","run_fast_01"})if(clips.TryGetValue(n,out var c)&&c.cycle>0)found.Add(c);
                found.Sort((a,b)=>a.Speed.CompareTo(b.Speed));
                return gaits=found.ToArray();
            }}
        }
        public readonly Set[] sets={new Set(),new Set()};   // 0 male, 1 female
        public People20Library source;
        public static Folk9Library Load(People20Library source){
            if(!source||source.hero==null||!source.hero.prefab||source.people.Length==0)return null;
            var library=new Folk9Library{source=source};
            foreach(var c in source.clips){
                if(!c.clip)continue;
                var clip=new Folk9Clip{name=c.name,clip=c.clip,length=c.clip.length,cycle=c.cycle,contact=c.contact,travel=c.travel,strides=Mathf.Max(1,c.strides),offset=c.offset,stride=c.stride,close=People20Rig.CloseOf(c.name,c.gender==1)};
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
        public readonly Layer[] layers=new Layer[20];
        public int count;
        public bool planted;            // the caller puts the shoes on the ground itself (Folk9Foot)
        public void Begin(bool planted=false){count=0;this.planted=planted;}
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
        float time=1,length=1;
        bool any;
        public bool Blending48=>olds>0&&time<length;
#if AMHERST_TESTS
        internal float Step131Weight=>Blending48?Mathf.SmoothStep(0,1,time/length):1;
#endif
        public void Reset(){any=false;olds=showns=0;time=length=1;}
        // key: what the body is doing. A new one fades in over 'seconds'.
        public void Blend(Folk9Pose pose,int key,float seconds,float dt){
            if(any&&key!=this.key){
                olds=0;
                for(int i=0;i<showns;i++)if(shown[i].weight>.001f)old[olds++]=shown[i];
                time=0;length=Mathf.Max(.01f,seconds);
            }
            this.key=key;any=true;
            float total=0;
            for(int i=0;i<pose.count;i++)total+=pose.layers[i].weight;
            if(total<=0)return;
            for(int i=0;i<pose.count;i++)pose.layers[i].weight/=total;
            time+=dt;
            if(time<length&&olds>0){
                float k=Mathf.SmoothStep(0,1,time/length),sum=0;
                for(int i=0;i<olds;i++)sum+=old[i].weight;
                for(int i=0;i<pose.count;i++)pose.layers[i].weight*=k;
                for(int i=0;i<olds;i++){
                    ref var o=ref old[i];
                    o.phase+=o.rate*dt*(1-time/length);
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
        public Vector3 was;
        float floor,floorSpeed,anim124Drop,anim124DropRate;
        // Smooth in world space so a curb under the root cannot kick both hips up.
        internal float Anim124Height(float height,float rise,float dt){
            float goal=height+rise;
            if(!stood||Mathf.Abs(floor-goal)>.48f){floor=goal;floorSpeed=0;stood=true;}
            if(dt>0)floor=Mathf.SmoothDamp(floor,goal,ref floorSpeed,.055f,4,dt);
            return Mathf.Clamp(floor-height,-.24f,.22f);
        }
        internal float Anim124Drop(float target,float dt,float slack=.009f){
            // Keep a little knee bend as the weight leaves the lower tread.
            if(dt<=0)return anim124Drop;
            anim124Drop=Mathf.SmoothDamp(anim124Drop,target,ref anim124DropRate,.055f,2,dt);
            // Recover from the height the hips actually reached.
            return anim124Drop=Mathf.Max(anim124Drop,target-slack);
        }
        internal float anim125HipY;
        bool stood;
        public void Clear(){left.Clear();right.Clear();sink=sinkSpeed=floorSpeed=anim124Drop=anim124DropRate=0;stood=false;}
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
        internal Vector3 Step131Ankle=>ankleWas;
        internal Quaternion move277Thigh,move277Knee;
        internal bool move277LegKnown;
        internal Quaternion Step131Rotation {get;set;}
        internal Quaternion Foot124Turn(Quaternion target,float dt,float degrees=690){
            // A pivot can unwind in the same direction as the incoming stride.
            if(anim124Placed&&dt>0)target=Quaternion.RotateTowards(Step131Rotation,target,degrees*dt);
            return target;
        }
        internal float Anim128Lip(float lip,float dt){
            // Load the next tread while the toe is still approaching it.
            return anim128Lip=Mathf.MoveTowards(anim128Lip,lip>.045f&&lip<=.22f?lip:0,dt*2.1f);
        }
        bool pointed;
        float anim124Slope,anim124Height,anim124Rate;
        bool anim124Placed,anim124Pivot,anim124Settling;
        bool anim128Loaded;
        Vector3 anim124From,approach277;
        internal void Anim124Pivot(){
            step=.001f;anim124Pivot=true;locked=false;
            anim124From=ankleWas;anim128Twist=turn;
        }
        internal float Anim124Slope(float grade,float dt){
            anim124Slope=Mathf.MoveTowards(anim124Slope,grade,dt*.85f);
            return anim124Slope;
        }
        float anim124HeelFloor,anim124ToeFloor;
        internal void Anim124Surface(ref float heelY,ref float toeY){
            // Keep both ends on their own tread through a heel roll.
            if(!anim124WasDown||!Planted){
                anim124HeelFloor=heelY;anim124ToeFloor=toeY;
            }
            anim124WasDown=Planted;
            heelY=anim124HeelFloor;toeY=anim124ToeFloor;
        }
        internal void Anim124Solved(Vector3 ankle,Vector3 toe){
            // Hand the real contact to the other end after the ankle tilts.
            ankleWas=ankle;toeWas=toe;
        }
        internal float Anim124Height(float goal,float dt,float climb=5.5f){
            if(dt<=0&&anim124Placed)return anim124Height;
            float delta=goal-anim124Height;
            anim128Loaded=anim124Placed&&Planted&&Mathf.Abs(delta)<.45f;
            // A braking foot needs the same landing speed as one coming off a tread.
            const float fall=3.2f;
            if(!anim124Placed||delta>=(anim124Settling?0:-fall*dt)&&delta<=climb*dt){
                anim124Height=goal;anim124Rate=0;anim124Placed=true;anim124Settling=false;
                return goal;
            }
            // Let a rising shoe clear the lip. Rate-limit the drop past the far edge.
            float smooth=Mathf.SmoothDamp(anim124Height,goal,ref anim124Rate,.035f,6,dt);
            anim124Height=Mathf.Clamp(smooth,anim124Height-fall*dt,anim124Height+climb*dt);
            anim124Settling=Mathf.Abs(goal-anim124Height)>.004f;
            return anim124Height;
        }
        internal float Anim125Reach(float rise,float dt){
            // On a high step the pelvis rises as the lead shoe settles. Limit their separation.
            if(anim128Loaded&&rise>0&&rise<.45f&&dt>0){
                float low=ankleWas.y+Mathf.Min(0,rise-4*dt);
                anim124Height=Mathf.Max(anim124Height,low);
            }
            return anim124Height;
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
        public void Clear(){locked=grounded=anim124WasDown=false;step=air=tiptoe=0;offset=default;lift=0;turn=0;pointed=false;
            move277LegKnown=anim124Placed=anim124Pivot=anim124Settling=anim128Loaded=false;anim124Rate=anim124Slope=anim128Lip=0;}
        // The clip twists a planted shoe round its ankle, which sweeps the toe over the ground: hold it still.
        // Call before Solve, and give Solve the turned toe.
        public Vector3 Turn(Vector3 ankle,Vector3 toe,Quaternion shoe,float clear,bool down,float dt){
            approach277=ankle;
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
                step+=dt/(anim124Pivot?.19f:.24f);
                if(step>=1){step=0;offset=default;locked=anim124Pivot=false;}
                else{
                    // Up first, across, then down: no scuffing.
                    float s=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.8f,step));
                    air=0;
                    offset=(anim124Pivot?anim124From-ankle:from)*(1-s);offset.y=0;
                    float arc=Mathf.Sin(Mathf.PI*step);
                    lift=arc*arc*(anim124Pivot?.069f:.075f);
                    return offset;
                }
            }
            float ground=Mathf.Min(heelClear,toeClear);
            // A clip marker can lead the blended sole by several frames after flight.
            bool tread277=(ankle-approach277).sqrMagnitude>.000001f;
            if(!locked&&!tread277&&(ground>.035f||anim124Placed&&anim124Height-ankle.y>.045f))down=false;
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
                // Centering on a tread can shift the target by half a step in one tick.
                // Land within reach of the previous ankle, then keep that world pin.
                if(anim124Placed&&tread277){
                    var previous=lower?ankleWas:toeWas;
                    previous.y=0;
                    offset=Vector3.MoveTowards(previous,point+offset,dt*2.1f)-point;
                }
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
