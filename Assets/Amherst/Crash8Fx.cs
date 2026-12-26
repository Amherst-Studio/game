using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Feel: camera shake by impulse, sparks on a scrape, dust and glass on a hard
    // hit, hazard lamps on a struck car. Small meshes, fixed pools.
    public sealed partial class Homecoming
    {
        const int Crash8Sparky=0,Crash8Dusty=1,Crash8Glassy=2,Crash8Steamy=3,Crash8Kinds=4,Crash8Warn=4,Crash8Pool=96;
        struct Crash8Bit { public Vector3 at,velocity,spin;public float life,span,size,floor; }
        readonly Crash8Bit[] crash8Bits=new Crash8Bit[Crash8Kinds*Crash8Pool];
        readonly int[] crash8Next=new int[Crash8Kinds];
        readonly Matrix4x4[] crash8Poses=new Matrix4x4[Crash8Pool];
        readonly Mesh[] crash8Meshes=new Mesh[5];
        readonly Material[] crash8Inks=new Material[5];
        readonly Collider[] crash8Near=new Collider[8];
        Texture2D crash8Soft;
        float crash8Steam,crash8SteamNext;
        Vector3 crash8SteamAt;
        float crash8Quake,crash8QuakeClock;
        int crash8Seed,crash8Alive;
        long crash8FrameTicks,crash8FrameWorst;int crash8FrameCount;

        static Mesh Crash8Tetra(string name,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            var mesh=new Mesh{name=name,vertices=new[]{a,b,c, a,d,b, a,c,d, b,d,c},triangles=new[]{0,1,2,3,4,5,6,7,8,9,10,11}};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void Crash8FxBuild(){
            crash8Meshes[Crash8Sparky]=Crash8Tetra("Spark",new Vector3(0,0,1),new Vector3(.09f,0,0),new Vector3(-.05f,.08f,0),new Vector3(-.05f,-.08f,0));
            crash8Meshes[Crash8Glassy]=Crash8Tetra("Shard",new Vector3(0,0,.7f),new Vector3(.6f,0,-.3f),new Vector3(-.5f,.15f,-.3f),new Vector3(0,-.2f,-.1f));
            // Dust and steam: a quad turned to the camera, soft ragged edge.
            var quad=new Mesh{name="Puff",vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,0,2,3},
                normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back}};
            quad.RecalculateTangents();quad.RecalculateBounds();
            crash8Meshes[Crash8Dusty]=crash8Meshes[Crash8Steamy]=quad;
            const int n=64;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=(x+.5f)/n*2-1,dy=(y+.5f)/n*2-1;
                float lump=Mathf.PerlinNoise(x*.11f+3,y*.11f+7)*.65f+Mathf.PerlinNoise(x*.27f,y*.27f)*.35f;
                float edge=Mathf.Clamp01((1-Mathf.Sqrt(dx*dx+dy*dy))*1.7f);
                pixels[y*n+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(edge*edge*(lump*.9f+.4f))));
            }
            crash8Soft=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name="Crash8 puff",wrapMode=TextureWrapMode.Clamp};
            crash8Soft.SetPixels32(pixels);crash8Soft.Apply(true,true);
            crash8Meshes[Crash8Warn]=Crash8Tetra("Hazard",new Vector3(0,.6f,0),new Vector3(.8f,-.3f,.25f),new Vector3(-.8f,-.3f,.25f),new Vector3(0,-.1f,-.6f));
            var spark=Valley.NewMaterial("Unlit");spark.SetColor("_BaseColor",new Color(9,4.2f,.9f));
            Material Puff(Color tint){
                var m=Valley.NewMaterial("LitTransparent");m.SetTexture("_BaseMap",crash8Soft);m.SetColor("_BaseColor",tint);
                m.SetFloat("_Smoothness",0);m.SetFloat("_Cull",0);
                return m;
            }
            Material glass;
            if(Valley.Off("shardfix")){
                glass=Valley.NewMaterial("Lit");glass.SetColor("_BaseColor",new Color(.5f,.66f,.7f));glass.SetFloat("_Smoothness",.95f);glass.SetFloat("_Metallic",.7f);
            }else{
                // Tempered glass: small clear chips of uneven outline, a few to a piece, that only glint.
                crash8ClearChips=true;
                crash8Meshes[Crash8Glassy]=Crash8Chips();
                glass=Valley.NewMaterial("LitTransparent");glass.SetColor("_BaseColor",new Color(.78f,.86f,.84f,.26f));
                glass.SetFloat("_Smoothness",.97f);glass.SetFloat("_Metallic",0);
                glass.SetFloat("_Cull",0);
            }
            var amber=Valley.NewMaterial("Unlit");amber.SetColor("_BaseColor",new Color(4.5f,1.7f,.04f));
            crash8Inks[Crash8Sparky]=spark;crash8Inks[Crash8Dusty]=Puff(new Color(.46f,.41f,.34f,.5f));crash8Inks[Crash8Glassy]=glass;
            crash8Inks[Crash8Steamy]=Puff(new Color(.8f,.82f,.85f,.36f));crash8Inks[Crash8Warn]=amber;
            foreach(var m in crash8Inks)m.enableInstancing=true;
        }
        bool crash8ClearChips;
        static Mesh Crash8Chips(){
            const int chips=6;
            var points=new Vector3[chips*5];var indices=new int[chips*9];var up=new Vector3[chips*5];
            for(int c=0;c<chips;c++){
                var at=c==0?Vector3.zero:new Vector3(Valley.Hash01(c,1,71)-.5f,0,Valley.Hash01(c,2,71)-.5f)*3.6f;
                float size=c==0?.62f:.18f+.32f*Valley.Hash01(c,3,71);
                for(int k=0;k<5;k++){
                    float a=(k+.7f*Valley.Hash01(c*5+k,4,71))*Mathf.PI*.4f,r=size*(.55f+.75f*Valley.Hash01(c*5+k,5,71));
                    points[c*5+k]=at+new Vector3(Mathf.Cos(a)*r,.02f+.14f*Valley.Hash01(c*5+k,6,71),Mathf.Sin(a)*r);
                    up[c*5+k]=Vector3.up;
                }
                for(int k=0;k<3;k++){indices[c*9+k*3]=c*5;indices[c*9+k*3+1]=c*5+k+2;indices[c*9+k*3+2]=c*5+k+1;}
            }
            var mesh=new Mesh{name="Glass chips",vertices=points,normals=up,triangles=indices};
            mesh.RecalculateBounds();return mesh;
        }
        float Crash8Random()=>Valley.Hash01(++crash8Seed,17);
        Vector3 Crash8Scatter()=>new Vector3(Crash8Random()-.5f,Crash8Random()-.5f,Crash8Random()-.5f)*2;
        void Crash8Emit(int kind,Vector3 at,Vector3 velocity,float size,float life){
            if(CrashSpray18(kind,at,velocity,size,life)&&ready)return;       // Spray18.cs; behind the opening card both ways are drawn once
            int i=kind*Crash8Pool+(crash8Next[kind]=(crash8Next[kind]+1)%Crash8Pool);
            float ground=data.Height(new Vector2(at.x,-at.z))+.02f;
            crash8Bits[i]=new Crash8Bit{at=at,velocity=velocity,spin=Crash8Scatter()*400,life=life,span=life,size=size,floor=ground};
        }
        // Wood gives no sparks: a thin static upright capsule is a trunk or a pole.
        bool Crash8Wood(Vector3 point){
            int found=Physics.OverlapSphereNonAlloc(point,.3f,crash8Near,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<found;i++)
                if(crash8Near[i].attachedRigidbody==null&&crash8Near[i] is CapsuleCollider trunk&&trunk.radius*trunk.transform.lossyScale.x<.7f)return true;
            return false;
        }
        void Crash8Sparks(Vector3 point,Vector3 slide,Vector3 normal){
            Crash8Scar(point,slide);
            if(Valley.Off("sparks")||Crash8Wood(point))return;
            float v=slide.magnitude;
            int count=Mathf.Clamp((int)(v*.7f),3,12);
            for(int i=0;i<count;i++)
                Crash8Emit(Crash8Sparky,point+normal*.1f,slide*(.35f+.6f*Crash8Random())+normal*(1.5f+3*Crash8Random())+Vector3.up*(Crash8Random()*3)+Crash8Scatter(),
                    .055f+.03f*Crash8Random(),.22f+.38f*Crash8Random());
        }
        void Crash8Burst(Vector3 point,Vector3 normal,float dv){
            if(Valley.Off("sparks"))return;
            var carried=chassis.linearVelocity*.35f;
            if(dv>4&&!Crash8Wood(point))for(int i=0;i<Mathf.Min(26,(int)(dv*1.2f));i++)
                Crash8Emit(Crash8Sparky,point+normal*.1f,carried+normal*(1+4*Crash8Random())+Crash8Scatter()*5+Vector3.up*2.5f,.04f+.025f*Crash8Random(),.25f+.35f*Crash8Random());
            if(dv>6)for(int i=0;i<Mathf.Min(44,(int)(dv*2));i++)
                Crash8Emit(Crash8Glassy,point+normal*.15f+Crash8Scatter()*.4f,carried+normal*(1+3*Crash8Random())+Crash8Scatter()*3.5f+Vector3.up*(1.5f+3*Crash8Random()),
                    .032f+.055f*Crash8Random(),1.8f+1.8f*Crash8Random());
            // A short puff of dust from the face that was hit.
            if(dv>5)for(int i=0;i<Mathf.Min(10,(int)(dv*.5f));i++){
                var side=Crash8Scatter();
                Crash8Emit(Crash8Dusty,point+normal*.25f+new Vector3(side.x*.8f,side.y*.3f,side.z*.8f),normal*(.8f+1.6f*Crash8Random())+Crash8Scatter()*1.2f+Vector3.up*.5f,
                    .35f+.35f*Crash8Random(),.6f+.7f*Crash8Random());
            }
            // Radiator steam after a hard blow to the nose.
            var local=chassis.transform.InverseTransformPoint(point);
            if(dv>13&&local.z>1.2f){crash8Steam=6;crash8SteamNext=0;crash8SteamAt=new Vector3(local.x*.4f,.82f,1.55f);}
        }
        // No hit-stop: holding the world for a moment read as a stutter to the owner (24 Dec).
        // What a player can feel instead is a slow frame, so the frames after a hit are watched.
        float crash8WatchLeft,crash8WatchWorst,crash8WatchDv,crash8FrameUsual=.0167f;
        int crash8WatchSlow,crash8WatchGC;
        void Crash8WatchFrames(){
            float now=Time.unscaledDeltaTime;
            if(crash8WatchLeft<=0){crash8FrameUsual=Mathf.Lerp(crash8FrameUsual,Mathf.Min(now,.05f),.05f);return;}
            crash8WatchWorst=Mathf.Max(crash8WatchWorst,now);
            if(now>crash8FrameUsual*1.6f)crash8WatchSlow++;
            crash8WatchLeft-=now;
            if(crash8WatchLeft<=0)UnityEngine.Debug.Log($"AMHERST crash frames: hit {crash8WatchDv:F1} m/s, usual {crash8FrameUsual*1000:F1} ms, worst {crash8WatchWorst*1000:F1} ms, slow {crash8WatchSlow}, collections {System.GC.CollectionCount(0)-crash8WatchGC}");
        }
        void Crash8Shake(float dv){
            if(dv>4&&crash8WatchLeft<=0){crash8WatchLeft=.7f;crash8WatchWorst=0;crash8WatchSlow=0;crash8WatchDv=dv;crash8WatchGC=System.GC.CollectionCount(0);}
            if(Valley.Off("shake"))return;
            crash8Quake=Mathf.Max(crash8Quake,Mathf.Clamp01((dv-.8f)/13));
        }
        // LateUpdate, after Update has posed the camera and submitted the town.
        internal void Crash8Frame(){
            if(!ready||!crash8Built||!Crash8On)return;
            Crash8WatchFrames();
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            bool paused=page!=0&&!Coop16Runs||World16Frozen;
            float dt=paused?0:Mathf.Min(.066f,Time.deltaTime);
            if(!paused){
                Crash8Idle(dt);
                Crash8CarsTick(dt);
                if(crash8Quake>.004f&&lens!=null){
                    crash8QuakeClock+=dt;
                    float a=crash8Quake,t=crash8QuakeClock*37;
                    var view=lens.transform;
                    view.position+=view.right*(Mathf.Sin(t*1.7f)*.11f*a)+view.up*(Mathf.Sin(t*2.3f+1)*.09f*a);
                    view.rotation*=Quaternion.Euler(Mathf.Sin(t*1.9f+2)*1.7f*a,Mathf.Sin(t*1.3f)*1.2f*a,Mathf.Sin(t*2.1f+4)*2.2f*a);
                    crash8Quake*=Mathf.Exp(-dt*4.5f);
                }
            }
            Crash8DamageTick();
            if(crash8Steam>0&&dt>0){
                crash8Steam-=dt;crash8SteamNext-=dt;
                while(crash8SteamNext<=0){
                    crash8SteamNext+=.09f;
                    var from=chassis.transform.TransformPoint(crash8SteamAt)+Crash8Scatter()*.18f;
                    Crash8Emit(Crash8Steamy,from,Vector3.up*(.9f+.8f*Crash8Random())+Crash8Scatter()*.25f,.17f+.12f*Crash8Random(),1.3f+.7f*Crash8Random());
                }
            }
            Crash8Particles(dt);
            Crash8Hazards();
            long spent=System.Diagnostics.Stopwatch.GetTimestamp()-began;
            crash8FrameTicks+=spent;crash8FrameCount++;if(spent>crash8FrameWorst)crash8FrameWorst=spent;
        }
        void Crash8Particles(float dt){
            crash8Alive=0;
            if(CrashFrameSpray18(dt)&&ready)return;
            var bounds=new Bounds(lens.transform.position,Vector3.one*800);
            for(int kind=0;kind<Crash8Kinds;kind++){
                int n=0;
                for(int k=0;k<Crash8Pool;k++){
                    ref var bit=ref crash8Bits[kind*Crash8Pool+k];
                    if(bit.life<=0)continue;
                    bit.life-=dt;
                    if(bit.life<=0)continue;
                    if(kind==Crash8Dusty||kind==Crash8Steamy){bit.velocity*=Mathf.Exp(-dt*(kind==Crash8Dusty?2.4f:.7f));bit.velocity.y+=(kind==Crash8Dusty?.3f:.6f)*dt;}
                    else bit.velocity.y-=9.81f*dt;
                    bit.at+=bit.velocity*dt;
                    if(bit.at.y<bit.floor){
                        bit.at.y=bit.floor;
                        bit.velocity=new Vector3(bit.velocity.x*.55f,Mathf.Abs(bit.velocity.y)*.3f,bit.velocity.z*.55f);
                        if(bit.velocity.sqrMagnitude<.3f){bit.velocity=default;bit.spin=default;}
                    }
                    float age=1-bit.life/bit.span;
                    Quaternion turn;Vector3 scale;
                    if(kind==Crash8Sparky){
                        float v=bit.velocity.magnitude;
                        turn=v>.01f?Quaternion.LookRotation(bit.velocity):Quaternion.identity;
                        scale=new Vector3(bit.size,bit.size,Mathf.Clamp(v*.06f,.08f,.85f))*(1-age*.5f);
                    }else if(kind==Crash8Dusty||kind==Crash8Steamy){
                        turn=lens.transform.rotation*Quaternion.Euler(0,0,bit.spin.z*.45f+age*30);
                        scale=Vector3.one*(bit.size*(1+age*2.2f)*Mathf.Clamp01(bit.life*2));
                    }else{
                        turn=Quaternion.Euler(bit.spin*(bit.span-bit.life));
                        scale=Vector3.one*(bit.size*Mathf.Clamp01(bit.life*3));
                        if(crash8ClearChips){
                            // No two alike: each slot has its own heading and proportions.
                            if(bit.spin==default)turn=Quaternion.Euler(0,k*137.5f,0);
                            scale=Vector3.Scale(scale,new Vector3(.3f+.05f*(k%7),.5f,.25f+.08f*(k%5)));
                        }
                    }
                    crash8Poses[n++]=Matrix4x4.TRS(bit.at,turn,scale);
                }
                if(n==0)continue;
                crash8Alive+=n;
                var rp=new RenderParams(crash8Inks[kind]){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=kind!=Crash8Sparky,worldBounds=bounds,layer=0};
                Graphics.RenderMeshInstanced(rp,crash8Meshes[kind],0,crash8Poses,n);
            }
        }
        // Struck cars flash their own amber lamps (the same glow the indicators use).
        // -nohazardfix brings the old solid markers back.
        EffectCards crash8Blinker;
        void Crash8Hazards(){
            if(Mathf.Repeat(Valley.Time*1.5f,1)>.55f)return;
            bool glow=!Valley.Off("hazardfix")&&lampReady;
            int n=0;
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.parked||!(s.waiting||s.wreck))continue;
                var pose=Matrix4x4.TRS(s.body.position,s.body.rotation,Vector3.one);
                var front=lampFleetHead[s.type%6];var rear=lampFleetTail[s.type%6];
                for(int side=-1;side<=1&&n+2<=Crash8Pool;side+=2){
                    var one=Vector3.one*(glow?1:.17f);
                    crash8Poses[n++]=pose*Matrix4x4.TRS(new Vector3((front.x+.12f)*side,front.y,front.z-.02f),Quaternion.Euler(0,glow?35*side:0,0),one);
                    crash8Poses[n++]=pose*Matrix4x4.TRS(new Vector3((rear.x+.08f)*side,rear.y-.05f,rear.z-.03f),Quaternion.Euler(0,180-(glow?35*side:0),0),one);
                }
            }
            if(n==0)return;
            if(glow){
                crash8Blinker??=new EffectCards(Valley.NewMaterial("CarLampGlow"),EffectCards.Shape.Lamp);
                crash8Blinker.Begin(lens);
                var tint=new Color(1,.42f,.01f)*Mathf.Lerp(2.6f,5,Valley.Night);
                for(int i=0;i<n;i++)crash8Blinker.Car(crash8Poses[i],.3f,tint);
                crash8Blinker.Draw(lens);
                return;
            }
            var rp=new RenderParams(crash8Inks[Crash8Warn]){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                worldBounds=new Bounds(lens.transform.position,Vector3.one*800)};
            Graphics.RenderMeshInstanced(rp,crash8Meshes[Crash8Warn],0,crash8Poses,n);
        }
        void Crash8Dispose(){
            Crash8CarsDispose();Crash8DamageDispose();DisposeSpray18();
            foreach(var m in crash8Meshes)if(m)Destroy(m);
            if(crash8Soft)Destroy(crash8Soft);
            foreach(var m in crash8Inks)if(m)Destroy(m);
            if(crash8Skin)Destroy(crash8Skin);
            crash8Blinker?.Release();crash8Blinker=null;
        }
    }
}
