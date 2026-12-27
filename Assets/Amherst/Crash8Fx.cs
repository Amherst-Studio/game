using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Feel: sparks on a scrape, dust and glass on a hard
    // hit, hazard lamps on a struck car. Small meshes, fixed pools.
    public sealed partial class Homecoming
    {
        const int Crash8Sparky=0,Crash8Dusty=1,Crash8Glassy=2,Crash8Steamy=3,Crash8Kinds=4,Crash8Pool=96;
        readonly Matrix4x4[] crash8Poses=new Matrix4x4[Crash8Pool];
        Mesh s4HazardMesh;
        Material s4HazardInk;
        readonly Collider[] crash8Near=new Collider[8];
        float crash8Steam,crash8SteamNext;
        Vector3 crash8SteamAt;
        int crash8Seed;
        long crash8FrameTicks,crash8FrameWorst;int crash8FrameCount;

        static Mesh Crash8Tetra(string name,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            var mesh=new Mesh{name=name,vertices=new[]{a,b,c, a,d,b, a,c,d, b,d,c},triangles=new[]{0,1,2,3,4,5,6,7,8,9,10,11}};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void Crash8FxBuild(){
            if(Valley.Headless)return;
            s4HazardMesh=Crash8Tetra("Hazard",new Vector3(0,.6f,0),new Vector3(.8f,-.3f,.25f),new Vector3(-.8f,-.3f,.25f),new Vector3(0,-.1f,-.6f));
            s4HazardInk=Valley.NewMaterial("Unlit");
            if(!s4HazardInk){Debug.LogError("AMHERST missing Unlit hazard material");return;}
            s4HazardInk.SetColor("_BaseColor",new Color(4.5f,1.7f,.04f));
            s4HazardInk.enableInstancing=true;
        }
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
        // Wood gives no sparks: a thin static upright capsule is a trunk or a pole.
        bool Crash8Wood(Vector3 point){
            int found=Physics.OverlapSphereNonAlloc(point,.3f,crash8Near,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<found;i++)
                if(crash8Near[i].attachedRigidbody==null&&crash8Near[i] is CapsuleCollider trunk&&trunk.radius*trunk.transform.lossyScale.x<.7f)return true;
            return false;
        }
        void Crash8Sparks(Vector3 point,Vector3 slide,Vector3 normal){
            if(Valley.Headless)return;
            Crash8Scar(point,slide);
            if(!OnSpray18)return;
            if(Crash8Wood(point))return;
            float v=slide.magnitude;
            int count=Mathf.Clamp((int)(v*.7f),3,12);
            for(int i=0;i<count;i++)
                Crash8Emit(Crash8Sparky,point+normal*.1f,slide*(.35f+.6f*Crash8Random())+normal*(1.5f+3*Crash8Random())+Vector3.up*(Crash8Random()*3)+Crash8Scatter(),
                    .055f+.03f*Crash8Random(),.22f+.38f*Crash8Random());
        }
        void Crash8Burst(Vector3 point,Vector3 normal,float dv){
            if(!OnSpray18)return;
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
        void Crash8Watch(float dv){
            if(dv>4&&crash8WatchLeft<=0){crash8WatchLeft=.7f;crash8WatchWorst=0;crash8WatchSlow=0;crash8WatchDv=dv;crash8WatchGC=System.GC.CollectionCount(0);}
        }
        // LateUpdate, after Update has posed the camera and submitted the town.
        internal void Crash8Frame(){
            if(!ready||!crash8Built)return;
            Crash8WatchFrames();
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            bool paused=page!=0&&!Coop16Runs||World16Frozen;
            float dt=paused?0:Mathf.Min(.066f,Time.deltaTime);
            if(!paused){
                Crash8Idle(dt);
                Crash8CarsTick(dt);
            }
            if(Valley.Headless)return;
            Crash8DamageTick();
            if(OnSpray18){
                if(crash8Steam>0&&dt>0){
                    crash8Steam-=dt;crash8SteamNext-=dt;
                    while(crash8SteamNext<=0){
                        crash8SteamNext+=.09f;
                        var from=chassis.transform.TransformPoint(crash8SteamAt)+Crash8Scatter()*.18f;
                        Crash8Emit(Crash8Steamy,from,Vector3.up*(.9f+.8f*Crash8Random())+Crash8Scatter()*.25f,.17f+.12f*Crash8Random(),1.3f+.7f*Crash8Random());
                    }
                }
                CrashFrameSpray18(dt);
            }
            Crash8Hazards();
            long spent=System.Diagnostics.Stopwatch.GetTimestamp()-began;
            crash8FrameTicks+=spent;crash8FrameCount++;if(spent>crash8FrameWorst)crash8FrameWorst=spent;
        }
        // Struck cars flash their own amber lamps (the same glow the indicators use).
        EffectCards crash8Blinker;
        void Crash8Hazards(){
            if(Valley.Headless||Mathf.Repeat(Valley.Time*1.5f,1)>.55f)return;
            bool glow=lampReady;
            int n=0;
            for(int i=0;i<Crash8Slots;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||s.parked||!(s.waiting||s.wreck))continue;
                var pose=Matrix4x4.TRS(s.body.position,s.body.rotation,Vector3.one);
                var front=lampFleetHead[s.type];var rear=lampFleetTail[s.type];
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
            if(!s4HazardInk)return;
            var rp=new RenderParams(s4HazardInk){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                worldBounds=new Bounds(lens.transform.position,Vector3.one*800)};
            Graphics.RenderMeshInstanced(rp,s4HazardMesh,0,crash8Poses,n);
        }
        void Crash8Dispose(){
            Crash8CarsDispose();Crash8DamageDispose();DisposeSpray18();
            if(s4HazardMesh)Destroy(s4HazardMesh);
            if(s4HazardInk)Destroy(s4HazardInk);
            if(crash8Skin)Destroy(crash8Skin);
            crash8Blinker?.Release();crash8Blinker=null;
        }
    }
}
