using System;

namespace Amherst.TownSound
{
    // What an engine is made of. Angles are parts of one full cycle (two turns of the crank).
    public sealed class EngineKind
    {
        public string Name;public float[] Fire;public float Rough=.012f;
        static float[] Even(int n){var a=new float[n];for(int i=0;i<n;i++)a[i]=(float)i/n;return a;}
        public static readonly EngineKind
            Four=new EngineKind{Name="four",Fire=Even(4)},
            Hybrid=new EngineKind{Name="hybrid",Fire=Even(4)},
            Six=new EngineKind{Name="six",Fire=Even(6)},
            Eight=new EngineKind{Name="eight",Fire=Even(8)},
            Diesel=new EngineKind{Name="diesel",Fire=Even(6),Rough=.006f},
            // Parallel twin with a 270 degree crank: fires at 0 and 270, then waits 450.
            Twin=new EngineKind{Name="twin",Fire=new[]{0f,.375f},Rough=.02f},
            Single=new EngineKind{Name="single",Fire=new[]{0f},Rough=.02f};
        static EngineKind Copy75(EngineKind src,string name){
            var k=(EngineKind)src.MemberwiseClone();k.Name=name;return k;
        }
        internal static readonly EngineKind Flat75=Copy75(Eight,"flat"),Rally75=Copy75(Four,"rally"),
            Pickup75=Copy75(Six,"pickup"),Old75=Copy75(Four,"old"),Tractor75=Copy75(Four,"tractor");
        public static readonly EngineKind[] All={Four,Six,Eight,Diesel,Twin,Single,Flat75,Rally75,Pickup75,Old75,Tractor75,Hybrid};
        // Names from town/vehicles/specs.json, and the two that are not in it yet.
        public static EngineKind For(string vehicle)=>vehicle switch{
            "hatchback"=>Four,"sedan"=>Four,"suv"=>Four,"taxi"=>Hybrid,"coupe"=>Flat75,"pickup"=>Pickup75,"box"=>Old75,"rally"=>Rally75,"van"=>Six,"police"=>Six,
            "roadster"=>Eight,"muscle"=>Eight,"ambulance"=>Diesel,"tractor"=>Tractor75,"truck"=>Diesel,"bus"=>Diesel,"fire_engine"=>Diesel,"motorcycle"=>Twin,"scooter"=>Single,_=>Four};
    }

    // Engine speed and load of somebody else's car, of which only speed and acceleration are known. One per vehicle; no memory taken.
    public struct Gears
    {
        static readonly float[] car={255,150,102,76,59,47},bus={330,205,140,100,78,64},bike={520,360,280,232,200,178};     // engine turns a minute for one metre a second
        float rpm;int gear;
        public void Step(EngineKind kind,float speed,float accel,float dt,out float turns,out float load){
            bool heavy=kind==EngineKind.Diesel||kind==EngineKind.Tractor75,two=kind==EngineKind.Twin||kind==EngineKind.Single;if(gear<1)gear=1;
            var g=heavy?bus:two?bike:car;float idle=heavy?600:kind==EngineKind.Twin?1200:two?1700:760,up=(heavy?1500:two?4200:1900)+1100*Dsp.Sat(accel/2);
            if(speed*g[gear-1]>up&&gear<g.Length)gear++;else if(gear>1&&speed*g[gear-2]<up*.62f)gear--;
            float to=MathF.Max(idle,speed*g[gear-1]);rpm=rpm<1?to:rpm+(to-rpm)*Dsp.Ease(.12f,dt);
            turns=rpm;load=accel<-.3f?0:Dsp.Sat(.12f+.42f*MathF.Max(0,accel)+speed*speed*.0007f);
        }
    }

    // Keep exhaust phase continuous across changes of load and speed.
    public sealed class EngineVoice
    {
        // Targets, written by the game.
        public float Rpm=800,Load,Idle=800,Redline=6500,Inside,Gain=1;public bool On,Steady;   // Steady: no wander of the speed, for writing loops
        EngineKind kind;Rng noise;
        internal Cars75 Cars75;
        internal float Tune75;
        readonly Motor75 motor75=new Motor75();
        readonly float[] recorded75=new float[Dsp.Block];
        float volume75,filtered75;
        float rpm,load,on,inside,gain,wander;
        public EngineVoice(int seed){noise=new Rng(seed);Use(EngineKind.Four);}
        public EngineKind Kind=>kind;
        public void Use(EngineKind k){kind=k;}
        public void Jump(){rpm=Rpm;load=Load;on=On?1:0;inside=Inside;gain=Gain;}
        // Adds n samples, at most one block.
        public void Render(float[] left,float[] right,int n){
            var kind=this.kind;      // the game may put in another engine while this block is being made on the sound thread
            float dt=(float)n/Dsp.Rate;
            on+=((On?1:0)-on)*Dsp.Ease(On?.10f:.22f,dt);
            gain+=(Gain-gain)*Dsp.Ease(.05f,dt);
            if(on<.0005f||gain<1e-5f){volume75=filtered75=0;return;}
            // An engine that is switched off runs down instead of fading.
            float want=On?MathF.Max(Rpm,Idle*.6f):0;
            rpm+=(want-rpm)*Dsp.Ease(On?.035f:.25f,dt);
            load+=(Load-load)*Dsp.Ease(.05f,dt);inside+=(Inside-inside)*Dsp.Ease(.12f,dt);
            wander+=(noise.White()-wander)*.02f;if(Steady)wander=0;
            float speed=Dsp.Sat((rpm-Idle)/MathF.Max(1,Redline-Idle)),resting=1-Dsp.Smooth(rpm,Idle*1.05f,Idle*1.9f);
            float turn=MathF.Max(20,rpm)*(1+wander*(kind.Rough*8*resting+.004f))/120f/Dsp.Rate;
            var set75=Cars75?.For75(kind);
            bool sampled75=set75!=null&&set75.Count75>0;
            if(sampled75){
                motor75.Render75(set75,recorded75,n,turn*120*Dsp.Rate,load,false);
                float amount75=Dsp.Sat(.58f*load+.42f*MathF.Sqrt(speed));
                float to75=Dsp.Db(-31.8f+16.2f*amount75+inside*load+Tune75*.8f*load)*gain*on*.7071f;
                float slope75=(to75-volume75)/n,cut75=Dsp.Coef(Dsp.Lerp(17500,1300,inside));
                for(int i=0;i<n;i++){
                    filtered75+=(recorded75[i]-filtered75)*cut75;
                    volume75+=slope75;
                    float x75=filtered75*volume75;
                    left[i]+=x75;right[i]+=x75;
                }
            }
        }
    }
}

namespace Amherst.TownSound
{
    internal sealed class Set75
    {
        internal readonly Sound[] Layers75=new Sound[6];
        internal int Count75;
        internal void Add75(Sound s){
            int i=Count75++;
            while(i>0&&Layers75[i-1].Rpm75>s.Rpm75){Layers75[i]=Layers75[i-1];i--;}
            Layers75[i]=s;
        }
    }

    // Each cut starts on the same exhaust phase and spans a whole number of firings.
    internal sealed class Motor75
    {
        readonly float[] weight75=new float[6];
        double fires75;
        float rpm75,load75;
        Set75 last75;
        internal void Render75(Set75 set,float[] dst,int n,float rpm,float load,bool far){
            if(last75!=set){last75=set;Array.Clear(weight75,0,6);rpm75=rpm;load75=load;}
            float dt=(float)n/Dsp.Rate;
            rpm75+=(rpm-rpm75)*Dsp.Ease(.018f,dt);
            load75+=(load-load75)*Dsp.Ease(.035f,dt);
            int lo=-1,hi=-1,coast=-1;
            var a=set.Layers75;
            for(int i=0;i<set.Count75;i++){
                if(a[i].Coast75){coast=i;continue;}
                if(lo<0||a[i].Rpm75<=rpm75)lo=i;
                if(hi<0&&a[i].Rpm75>=rpm75)hi=i;
            }
            if(hi<0)hi=lo;
            if(lo<0)lo=hi=coast;
            float f=lo==hi?0:Dsp.Sat((rpm75-a[lo].Rpm75)/(a[hi].Rpm75-a[lo].Rpm75));
            float off=coast<0||coast==lo?0:(1-Dsp.Smooth(load75,.03f,.55f))*Dsp.Smooth(rpm75,a[coast].Rpm75*.31f,a[coast].Rpm75*.8f);
            if(far){f=f<.5f?0:1;off=off>.5f?1:0;}
            float pull=Dsp.Sin(.25f+.25f*off);
            double step=rpm75*a[0].Cylinders75/(120.0*Dsp.Rate);
            float ease=Dsp.Ease(.009f,dt);
            Array.Clear(dst,0,n);
            for(int k=0;k<set.Count75;k++){
                float to=k==lo?pull*Dsp.Sin(.25f+.25f*f):k==hi?pull*Dsp.Sin(.25f*f):k==coast?Dsp.Sin(.25f*off):0;
                float w=weight75[k];
                if(w==0&&to==0)continue;
                float next=w+(to-w)*ease;
                if(next<.0001f)next=0;
                weight75[k]=next;
                var s=a[k];var p=s.Pcm;
                double scale=(double)p.Length/s.Fires75,at=(fires75%s.Fires75)*scale,inc=step*scale;
                float delta=(next-w)/n,unit=s.Gain75/32768;
                // Most blocks never reach the seam.
                if(at+n*inc<p.Length-1){
                    for(int i=0;i<n;i++){
                        int j=(int)at;
                        float x=p[j]+(p[j+1]-p[j])*(float)(at-j);
                        w+=delta;dst[i]+=x*w*unit;at+=inc;
                    }
                }else{
                    for(int i=0;i<n;i++){
                        int j=(int)at;
                        float x=p[j]+(p[j+1==p.Length?0:j+1]-p[j])*(float)(at-j);
                        w+=delta;dst[i]+=x*w*unit;
                        at+=inc;if(at>=p.Length)at-=p.Length;
                    }
                }
            }
            fires75+=n*step;
        }
    }
}
