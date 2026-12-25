using System;
using System.Collections.Generic;
using Stopwatch=System.Diagnostics.Stopwatch;
using System.Threading;
using UnityEngine;

// One bounce of light and sky occlusion for everything the player is near. A 96 x 96 grid of 2 m columns with
// five heights each holds the light thrown up by the ground, the light thrown off walls and how much sky is seen.
// The main thread gathers the ground and the obstacles a few rows a frame, a worker thread does the light, and
// the shaders (Resources/Bounce/ValleyBounce.hlsl) read the result. -nobounce, -noskyocc and -nomatte turn
// the parts off.
namespace Amherst
{
    public struct BounceBlocker {
        public Vector2 center,half;    // world x,z
        public float cos,sin,low,high,density;  // density 0: solid
        public Vector2[] ring;         // map space, optional
        public Color albedo;
    }

    public sealed partial class Neighborhood {
        // Buildings and tree crowns of the resident cells that reach into the square lo..hi (map space).
        internal void BounceBlockers(WorldData data,Vector2 lo,Vector2 hi,List<BounceBlocker> into){
            var pale=new Color(.46f,.43f,.37f);var brick=new Color(.29f,.14f,.10f);
            foreach(var entry in active){
                var block=entry.Value;
                if(block.tile==null)continue;
                Vector2 origin=WorldData.Origin(entry.Key);
                if(origin.x>hi.x+12||origin.x+144<lo.x-12||origin.y>hi.y+12||origin.y+144<lo.y-12)continue;
                foreach(var house in block.tile.houses){
                    if(house.low||house.half.x*house.half.y<3)continue;
                    var c=house.center;
                    float reach=Mathf.Max(house.half.x,house.half.y)*1.42f;
                    if(c.x+reach<lo.x||c.x-reach>hi.x||c.y+reach<lo.y||c.y-reach>hi.y)continue;
                    float area=house.half.x*house.half.y*4,ground=data.Height(c);
                    into.Add(new BounceBlocker{center=new Vector2(c.x,c.y),half=house.half,cos=house.cos,sin=house.sin,
                        ring=house.poly!=null&&house.poly.Length>2?house.poly:null,
                        low=ground-1,high=ground+(area>320?10.5f:6.2f),albedo=area>320?brick:pale});
                }
                foreach(var batch in block.elements){
                    int id=batch.Key;
                    if(id<0||id>=24||localBoxes==null||id>=localBoxes.Length)continue;
                    var box=localBoxes[id];
                    foreach(var pose in batch.Value)BounceCrown(box,pose,lo,hi,into);
                }
                if(block.grove!=null)foreach(var tree in block.grove){
                    int id=tree.species;
                    if(id<0||id>=localBoxes.Length)continue;
                    BounceCrown(localBoxes[id],tree.pose,lo,hi,into);
                }
            }
        }
        static void BounceCrown(in Bounds box,in Matrix4x4 pose,Vector2 lo,Vector2 hi,List<BounceBlocker> into){
            float x=pose.m03,z=-pose.m23;
            if(x<lo.x-5||x>hi.x+5||z<lo.y-5||z>hi.y+5)return;
            float wide=new Vector2(pose.m00,pose.m20).magnitude,tall=new Vector3(pose.m01,pose.m11,pose.m21).magnitude;
            float height=box.max.y*tall;
            if(height<2.4f)return;
            float radius=Mathf.Clamp(Mathf.Min(box.extents.x,box.extents.z)*wide*.85f,.8f,7);
            into.Add(new BounceBlocker{center=new Vector2(x,z),half=new Vector2(radius,radius),
                low=pose.m13+height*.32f,high=pose.m13+height*.94f,density=.72f});
        }
    }

    public sealed partial class Homecoming {
        const int BounceSide=96,BounceLayers=5,BounceCells=BounceSide*BounceSide;
        const float BounceStep=2;
        static readonly float[] BounceHeights={.2f,1.6f,3.4f,6,11};

        sealed class BounceJob {
            public Vector2 corner;             // map space of the grid's lowest x and y (south is +y)
            public Vector2 sunFlat;public float sunRise,sunE,skyE;public Color sunColor;
            public readonly float[] ground=new float[BounceCells];
            public readonly Color[] albedo=new Color[BounceCells];
            public readonly List<BounceBlocker> blockers=new List<BounceBlocker>(4096);
            // worker
            public readonly float[] solid=new float[BounceCells],crownLow=new float[BounceCells],crownHigh=new float[BounceCells],
                crown=new float[BounceCells],sunSeen=new float[BounceCells],skySeen=new float[BounceCells];
            readonly Color[] wall=new Color[BounceCells],lit=new Color[BounceCells],near=new Color[BounceCells],wide=new Color[BounceCells],
                swap=new Color[BounceCells],swapOpen=new Color[BounceCells];
            public readonly ushort[] up=new ushort[BounceCells*BounceLayers*4],side=new ushort[BounceCells*BounceLayers*4];
            public readonly Color[] baseData=new Color[BounceCells];
            public double milliseconds;

            // Grid rows run towards world +z, which is map -y: row 0 is the southern edge (largest map y).
            public void Run(){
                var watch=Stopwatch.StartNew();
                Raster();
                Sunlight();
                Field();
                milliseconds=watch.Elapsed.TotalMilliseconds;
            }
            void Raster(){
                for(int i=0;i<BounceCells;i++){solid[i]=-1e6f;crownLow[i]=1e6f;crownHigh[i]=-1e6f;crown[i]=0;wall[i]=default;}
                for(int n=0;n<blockers.Count;n++){
                    var b=blockers[n];
                    float reach=b.density>0?b.half.x:Mathf.Max(b.half.x,b.half.y)*1.42f;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((b.center.x-reach-corner.x)/BounceStep)),
                        x1=Mathf.Min(BounceSide-1,Mathf.CeilToInt((b.center.x+reach-corner.x)/BounceStep));
                    int z0=Mathf.Max(0,Mathf.FloorToInt((corner.y-b.center.y-reach)/BounceStep)),
                        z1=Mathf.Min(BounceSide-1,Mathf.CeilToInt((corner.y-b.center.y+reach)/BounceStep));
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                        var p=new Vector2(corner.x+(x+.5f)*BounceStep,corner.y-(z+.5f)*BounceStep);
                        var d=p-b.center;
                        int i=z*BounceSide+x;
                        if(b.density>0){
                            if(d.sqrMagnitude>b.half.x*b.half.x)continue;
                            crownLow[i]=Mathf.Min(crownLow[i],b.low);crownHigh[i]=Mathf.Max(crownHigh[i],b.high);
                            crown[i]=Mathf.Max(crown[i],b.density);
                        }else{
                            if(b.ring!=null){if(!Inside(b.ring,p))continue;}
                            else if(Mathf.Abs(d.x*b.cos+d.y*b.sin)>b.half.x||Mathf.Abs(d.y*b.cos-d.x*b.sin)>b.half.y)continue;
                            if(b.high>solid[i]){solid[i]=b.high;wall[i]=b.albedo;}
                        }
                    }
                }
            }
            static bool Inside(Vector2[] ring,Vector2 p){
                bool inside=false;
                for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                    Vector2 a=ring[i],b=ring[j];
                    if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
                }
                return inside;
            }
            void Sunlight(){
                // Grid direction of the sun: x east, z (row) north.
                float sx=sunFlat.x,sz=sunFlat.y;
                for(int z=0;z<BounceSide;z++)for(int x=0;x<BounceSide;x++){
                    int i=z*BounceSide+x;
                    float seen=1,y=ground[i]+.3f;
                    for(int s=1;s<=22;s++){
                        float d=s*2.2f;
                        int u=(int)(x+.5f+sx*d/BounceStep),v=(int)(z+.5f+sz*d/BounceStep);
                        if((uint)u>=BounceSide||(uint)v>=BounceSide)break;
                        int j=v*BounceSide+u;float ray=y+d*sunRise;
                        if(solid[j]>ray){seen=0;break;}
                        if(ray>crownLow[j]&&ray<crownHigh[j])seen*=.82f;
                    }
                    sunSeen[i]=seen;
                }
            }
            static readonly int[] Ax={1,1,0,-1,-1,-1,0,1},Az={0,1,1,1,0,-1,-1,-1};
            static readonly float[] Along={1,.7071f,1,.7071f,1,.7071f,1,.7071f};
            void Field(){
                // Sky seen by the ground itself, then the light it throws up.
                float flatSun=sunE*Mathf.Clamp01(sunRise/Mathf.Sqrt(1+sunRise*sunRise));
                for(int z=0;z<BounceSide;z++)for(int x=0;x<BounceSide;x++){
                    int i=z*BounceSide+x;
                    float open=Sky(x,z,ground[i]+.2f);
                    skySeen[i]=open;
                    bool inside=solid[i]>ground[i]+1;
                    Color e=sunColor*(flatSun*sunSeen[i])+new Color(.86f,.93f,1.06f)*(skyE*open);
                    Color l=albedo[i]*e*(inside?0:1/Mathf.PI);
                    l.a=inside?0:1;
                    lit[i]=l;
                }
                Blur(lit,near,2);Blur(lit,wide,5);
                for(int z=0;z<BounceSide;z++)for(int x=0;x<BounceSide;x++){
                    int i=z*BounceSide+x;
                    float dirX=0,dirZ=0,total=0;
                    for(int layer=0;layer<BounceLayers;layer++){
                        float y=ground[i]+BounceHeights[layer];
                        float open=layer==0?skySeen[i]:Sky(x,z,y);
                        Color up=Color.Lerp(near[i],wide[i],layer*.3f);
                        up*=1f/(1+Mathf.Max(0,BounceHeights[layer]-2)*.07f);
                        Color thrown=default;
                        for(int a=0;a<8;a++){
                            int u=x,v=z,pu=x,pv=z;
                            for(int s=1;s<=4;s++){
                                u+=Ax[a];v+=Az[a];
                                if((uint)u>=BounceSide||(uint)v>=BounceSide)break;
                                int j=v*BounceSide+u;
                                if(solid[j]<y-1){pu=u;pv=v;continue;}
                                int front=pv*BounceSide+pu;
                                float nx=-Ax[a]*Along[a],nz=-Az[a]*Along[a];
                                float facing=Mathf.Max(0,nx*sunFlat.x+nz*sunFlat.y)/Mathf.Sqrt(1+sunRise*sunRise);
                                // High on a wall the ground shadow no longer applies.
                                float seen=Mathf.Lerp(sunSeen[front],1,Mathf.Clamp01((layer-1)*.3f));
                                Color g=lit[front];
                                Color e=sunColor*(sunE*facing*seen)+new Color(.86f,.93f,1.06f)*(skyE*.45f)+g*(Mathf.PI*.4f);
                                Color l=wall[j]*e*(1/Mathf.PI);
                                float weight=.24f/(1+(s-1)*BounceStep/Along[a]*.3f);
                                thrown+=l*weight;
                                float lum=(l.r*.25f+l.g*.6f+l.b*.15f)*weight;
                                dirX+=Ax[a]*Along[a]*lum;dirZ+=Az[a]*Along[a]*lum;total+=lum;
                                break;
                            }
                        }
                        int at=(layer*BounceCells+i)*4;
                        this.up[at]=Mathf.FloatToHalf(Mathf.Min(up.r,60000));this.up[at+1]=Mathf.FloatToHalf(Mathf.Min(up.g,60000));
                        this.up[at+2]=Mathf.FloatToHalf(Mathf.Min(up.b,60000));this.up[at+3]=Mathf.FloatToHalf(open);
                        side[at]=Mathf.FloatToHalf(Mathf.Min(thrown.r,60000));side[at+1]=Mathf.FloatToHalf(Mathf.Min(thrown.g,60000));
                        side[at+2]=Mathf.FloatToHalf(Mathf.Min(thrown.b,60000));side[at+3]=0;
                    }
                    float k=total>0?1/total:0;
                    baseData[i]=new Color(ground[i],dirX*k,dirZ*k,0);
                }
            }
            // Cosine-weighted share of the sky seen from a point: eight horizons, then whatever hangs overhead.
            float Sky(int x,int z,float y){
                float sum=0;
                for(int a=0;a<8;a++){
                    float tangent=0,through=1;
                    int u=x,v=z;
                    for(int s=1;s<=6;s++){
                        u+=Ax[a];v+=Az[a];
                        if((uint)u>=BounceSide||(uint)v>=BounceSide)break;
                        int j=v*BounceSide+u;
                        float d=s*BounceStep/Along[a];
                        if(solid[j]>y){float t=(solid[j]-y)/d;if(t>tangent)tangent=t;}
                        if(crown[j]>0&&crownHigh[j]>y&&s<5)through*=1-crown[j]*.09f;
                    }
                    sum+=through/(1+tangent*tangent*.8f);
                }
                sum*=.125f;
                int i=z*BounceSide+x;
                if(crown[i]>0&&crownHigh[i]>y)sum*=1-crown[i]*(crownLow[i]>y?.5f:.25f);
                return Mathf.Max(sum,.12f);
            }
            // Mean of the lit ground around each column, ignoring columns under a roof.
            void Blur(Color[] from,Color[] to,int radius){
                for(int z=0;z<BounceSide;z++)for(int x=0;x<BounceSide;x++){
                    Color sum=default;
                    for(int d=-radius;d<=radius;d++)sum+=from[z*BounceSide+Mathf.Clamp(x+d,0,BounceSide-1)];
                    swap[z*BounceSide+x]=sum;
                }
                for(int z=0;z<BounceSide;z++)for(int x=0;x<BounceSide;x++){
                    Color sum=default;
                    for(int d=-radius;d<=radius;d++)sum+=swap[Mathf.Clamp(z+d,0,BounceSide-1)*BounceSide+x];
                    float k=sum.a>.5f?1/sum.a:0;
                    to[z*BounceSide+x]=new Color(sum.r*k,sum.g*k,sum.b*k,1);
                }
            }
        }

        bool bounceReady,bounceOccupied,bounceHave;
        BounceJob bounceJob;
        Thread bounceThread;
        AutoResetEvent bounceGo;
        volatile bool bounceDone,bounceQuit;
        Texture3D bounceUp,bounceSide;
        Texture2D bounceBase;
        int bounceRow=-1,bounceCellsSeen,bounceBuilds;
        float bounceWait,bounceSunE,bounceSkyE;
        bool bounceHidden;
        Vector4 bounceFrame;
        Vector3 bounceSunAt;
        Vector2 bounceCentre;
        readonly Stopwatch bounceClock=new Stopwatch();
        double bounceMain,bounceMainWorst,bounceWorkWorst,bounceWorkSum;
        long bounceTicks;
        readonly List<Valley.Cell> bounceCellList=new List<Valley.Cell>(32);
        static readonly int BounceFrameId=Shader.PropertyToID("_BounceFrame"),BounceGainId=Shader.PropertyToID("_BounceGain");

        void BounceRig(){
            BounceGains();
            Shader.SetGlobalVector(BounceFrameId,Vector4.zero);
            if(Valley.Off("bounce")&&Valley.Off("skyocc"))return;
            bounceUp=BounceVolume("Valley bounce up");bounceSide=BounceVolume("Valley bounce side");
            bounceBase=new Texture2D(BounceSide,BounceSide,TextureFormat.RGBAFloat,false,true){
                name="Valley bounce base",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            Shader.SetGlobalTexture("_BounceUp",bounceUp);Shader.SetGlobalTexture("_BounceSide",bounceSide);
            Shader.SetGlobalTexture("_BounceBase",bounceBase);
            bounceJob=new BounceJob();bounceGo=new AutoResetEvent(false);
            bounceThread=new Thread(()=>{
                while(true){
                    bounceGo.WaitOne();
                    if(bounceQuit)return;
                    try{bounceJob.Run();if(plainLight)PlainBounceOut(bounceJob);}catch(Exception e){Debug.LogException(e);}
                    bounceDone=true;
                }
            }){IsBackground=true,Name="valley bounce",Priority=System.Threading.ThreadPriority.BelowNormal};
            bounceThread.Start();
            bounceReady=true;
        }
        static Texture3D BounceVolume(string name)=>new Texture3D(BounceSide,BounceSide,BounceLayers,TextureFormat.RGBAHalf,false){
            name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        void BounceGains(){
            float ground=1.7f,wall=1.6f,sky=.85f,matte=1;
            if(Valley.Off("bounce"))ground=wall=0;
            if(Valley.Off("skyocc"))sky=0;
            if(Valley.Off("matte"))matte=0;
            Shader.SetGlobalVector(BounceGainId,new Vector4(ground,wall,sky,matte));
        }
        // The bench: hidden is the same as -nobounce -noskyocc -nomatte (the shaders return at once).
        void BounceShow(bool on){
            bounceHidden=!on;
            if(on)BounceGains();else Shader.SetGlobalVector(BounceGainId,Vector4.zero);
            Shader.SetGlobalVector(BounceFrameId,on?bounceFrame:Vector4.zero);
        }
        void BounceDispose(){
            Shader.SetGlobalVector(BounceFrameId,Vector4.zero);Shader.SetGlobalVector(BounceGainId,Vector4.zero);
            if(!bounceReady)return;
            bounceReady=false;bounceQuit=true;bounceGo.Set();bounceThread.Join(500);
            Destroy(bounceUp);Destroy(bounceSide);Destroy(bounceBase);
            if(bounceBuilds>0)Debug.Log(FormattableString.Invariant(
                $"AMHERST bounce cost: builds {bounceBuilds}, main thread mean {bounceMain/Math.Max(1,bounceTicks):F3} ms worst {bounceMainWorst:F2} ms, worker mean {bounceWorkSum/bounceBuilds:F1} ms worst {bounceWorkWorst:F1} ms"));
        }
        void BounceTick(){
            if(!bounceReady||town==null||data==null)return;
            bounceClock.Restart();
            BounceStepWork();
            double ms=bounceClock.Elapsed.TotalMilliseconds;
            bounceMain+=ms;bounceTicks++;
            if(ms>bounceMainWorst&&bounceBuilds>0)bounceMainWorst=ms;
        }
        void BounceStepWork(){
            var job=bounceJob;
            if(bounceOccupied){
                if(!bounceDone)return;
                bounceOccupied=false;bounceDone=false;
                bounceUp.SetPixelData(job.up,0);bounceUp.Apply(false);
                bounceSide.SetPixelData(job.side,0);bounceSide.Apply(false);
                bounceBase.SetPixelData(job.baseData,0);bounceBase.Apply(false);
                // World corner: x as the map, z = -map y.
                bounceFrame=new Vector4(job.corner.x,-job.corner.y,1f/(BounceSide*BounceStep),1);
                Shader.SetGlobalVector(BounceFrameId,bounceHidden?Vector4.zero:bounceFrame);
                bounceHave=true;bounceBuilds++;Light14Meters(job.sunSeen,job.skySeen,bounceFrame);
                bounceWorkSum+=job.milliseconds;bounceWorkWorst=Math.Max(bounceWorkWorst,job.milliseconds);
                if(bounceBuilds==1)Debug.Log(FormattableString.Invariant($"AMHERST bounce ready: {BounceSide}x{BounceSide}x{BounceLayers} field, {job.blockers.Count} blockers, {job.milliseconds:F0} ms on the worker"));
                return;
            }
            Vector3 eye=lens.transform.position;
            var here=new Vector2(eye.x,-eye.z);
            if(bounceRow<0){
                bounceWait-=Time.unscaledDeltaTime;
                Vector3 toSun=-sun.transform.forward;
                float sunE=sun.intensity*Mathf.Lerp(1,.35f,1-sun.shadowStrength);
                float skyE=Mathf.Pow(2,Light14Meter())*2;
                bool moved=(here-bounceCentre).sqrMagnitude>144;
                bool lit=Vector3.Angle(toSun,bounceSunAt)>3||Mathf.Abs(sunE-bounceSunE)>.1f*bounceSunE+20||Mathf.Abs(skyE-bounceSkyE)>.15f*bounceSkyE;
                if(!moved&&!lit&&bounceWait>0)return;
                if(!moved&&!lit){
                    // Cells that streamed in since the last build change what stands around.
                    bounceWait=1;
                    bounceCellList.Clear();
                    int cells=town.ResidentCells(bounceCellList)+town.Queued*1000;
                    if(cells==bounceCellsSeen&&bounceHave)return;
                }
                bounceCellList.Clear();
                bounceCellsSeen=town.ResidentCells(bounceCellList)+town.Queued*1000;
                bounceWait=1;bounceCentre=here;bounceSunAt=toSun;bounceSunE=sunE;bounceSkyE=skyE;
                float half=BounceSide*BounceStep*.5f;
                job.corner=new Vector2(Mathf.Round((here.x-half)/BounceStep)*BounceStep,Mathf.Round((here.y+half)/BounceStep)*BounceStep);
                var flat=new Vector2(toSun.x,toSun.z);
                float level=flat.magnitude;
                job.sunFlat=level>.001f?flat/level:Vector2.up;
                job.sunRise=Mathf.Max(.05f,toSun.y/Mathf.Max(level,.05f));
                job.sunE=sunE;job.skyE=skyE;job.sunColor=sun.color.linear;
                if(plainLight)PlainBounceIn(job);
                bounceRow=0;
                return;
            }
            if(bounceRow<BounceSide){
                // Six rows of ground a frame.
                for(int n=0;n<6&&bounceRow<BounceSide;n++,bounceRow++)
                    for(int x=0;x<BounceSide;x++){
                        var p=new Vector2(job.corner.x+(x+.5f)*BounceStep,job.corner.y-(bounceRow+.5f)*BounceStep);
                        int i=bounceRow*BounceSide+x;
                        job.ground[i]=GroundHeight(p);
                        job.albedo[i]=BounceAlbedo(p);
                    }
                return;
            }
            job.blockers.Clear();
            town.BounceBlockers(data,new Vector2(job.corner.x,job.corner.y-BounceSide*BounceStep),
                new Vector2(job.corner.x+BounceSide*BounceStep,job.corner.y),job.blockers);
            bounceRow=-1;bounceOccupied=true;bounceGo.Set();
        }
        // Linear reflectance of the ground: paving from the walk field, the rest from the ground page.
        Color BounceAlbedo(Vector2 p){
            int paving=town.Paving(p);
            if(paving==2)return new Color(.34f,.33f,.30f);
            if(paving==1)return new Color(.075f,.075f,.08f);
            var tile=town.Tile(p);
            if(tile==null)return new Color(.12f,.13f,.06f);
            Color32 c=tile.At(p);
            if(c.a==2)return new Color(.075f,.075f,.08f);
            var l=((Color)c).linear;
            // Turf reads greener than its page: the blades soak up more red and blue than the flat tint.
            if(c.g>c.b*1.35f&&c.g>=c.r){
                // Blades shade each other and mix with straw and soil, so the light
                // leaving a lawn is far less green than a close look at one.
                var lawn=new Color(l.r*.5f,l.g*.72f,l.b*.45f);
                float grey=lawn.r*.2126f+lawn.g*.7152f+lawn.b*.0722f;
                return Color.Lerp(new Color(grey*1.04f,grey,grey*.86f),lawn,.4f);
            }
            return new Color(l.r*.65f,l.g*.65f,l.b*.65f);
        }
    }
}
