using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Amherst
{
    // Drive-in service uses the player's actual car and the normal Interact binding.
    // Attaching to the scene avoids a persistent singleton across game sessions.
    public sealed class WashDrive : MonoBehaviour
    {
        Homecoming game;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){
            var g=FindAnyObjectByType<Homecoming>();
            if(g&&!g.GetComponent<WashDrive>())g.gameObject.AddComponent<WashDrive>().game=g;
        }
        void LateUpdate(){if(game)game.WashTick(Time.deltaTime);}
        void OnDestroy(){if(game)game.WashDispose();}
    }

    public sealed partial class Homecoming
    {
        // Surveyed lane centres in east/south metres. The buildings, equipment
        // and wall collisions stream with the town. Only the jets live here.
        sealed class WashSite
        {
            internal readonly string name;
            internal readonly Vector2 point;
            internal readonly float yaw,halfLength;
            internal Transform root;
            internal ParticleSystem jets;
            internal WashSite(string name,float x,float y,float yaw,float halfLength){
                this.name=name;point=new Vector2(x,y);this.yaw=yaw;this.halfLength=halfLength;
            }
        }
        readonly WashSite[] washSites={
            new("Valley Wash",-1662.1326f,2646.5136f,147.4645f,6.35f),
            new("Riverbend Wash",-7152.1448f,5490.3786f,256.8215f,16.93f),
            new("Valley Tunnel",-1704.9125f,2676.3437f,171.7038f,14.23f),
            new("Valley Self Service",-1697.7696f,2621.3979f,171.7292f,4.88f),
            new("Valley Self Service",-1693.2273f,2620.7376f,171.7292f,4.88f),
            new("Valley Wash",-1658.4729f,2644.1806f,147.4641f,6.35f)
        };
        const float WashSeconds=6;
        WashSite washRunning;
        float washClock,washNextHint,washEmit;
        long washOwner;
        int washCar;
        bool washDone;
        readonly Dictionary<long,float> washDust=new();
        long washLastKey=long.MinValue;
        int washLastKind=int.MinValue,washLastLevel=-1;
        Material washMud;
        Texture2D washMask,washSprayMask;
        readonly DecalProjector[] washSpots=new DecalProjector[16];
        // Owned cars have stable slots. Borrowed cars can share a model AND paint.
        // Use their upgrade record when available. Forget unregistered street
        // cars on exit so a newly borrowed car cannot inherit their marks.
        const long WashBorrowed=long.MinValue+1;
        readonly Dictionary<Car20,long> washRecords=new();
        long WashIdentity{
            get{
                if(!street13Other)return Wreck31Active;
                if(upgrades20Taken==null)return WashBorrowed;
                if(!washRecords.TryGetValue(upgrades20Taken,out var id))
                    washRecords[upgrades20Taken]=id=WashBorrowed+1+washRecords.Count;
                return id;
            }
        }
        bool WashAvailable=>!walking&&motoring&&chassis&&UsingNativeWheels&&
            !Bike29Riding&&!TriumphRiding&&!aboard14&&!Lake27Mounted&&
            !openingOn&&!Switch30Flying&&!Board18Busy&&!Shops15LoanCar&&
            !RaceBusy23&&!Side15Host.Score17Racing&&!QuestOn84&&!Missions13OnJob&&
            !coop16On&&Shops15CanRepair;

        internal void WashTick(float dt){
            if(!ready||data==null||!chassis)return;
            foreach(var s in washSites){
                bool visible=(player-s.point).sqrMagnitude<=240*240;
                if(visible&&!s.root)WashBuild(s);
                if(s.root&&s.root.gameObject.activeSelf!=visible)s.root.gameObject.SetActive(visible);
            }
            if(!street13Other&&washLastKey==WashBorrowed){
                washDust.Remove(WashBorrowed);washScuffs.Remove(WashBorrowed);
            }
            if(!WashAvailable){
                if(washRunning!=null)WashStop();
                if(washLastLevel>0)WashLayer(0);
                if(washLastKey!=long.MinValue){
                    washLastKey=long.MinValue;
                    WashRub(washLastKey);
                }
                return;
            }
            if(dt<=0||page!=0||window16||Shops15PhoneUp||inspecting)return;
            long key=WashIdentity;
            if(key!=washLastKey||washLastKind!=Body21){
                washLastKey=key;washLastKind=Body21;washLastLevel=-1;washDone=false;
                washImpactCount=crash8Impacts;WashRub(key);
            }
            if(washImpactCount!=crash8Impacts){
                washImpactCount=crash8Impacts;
                if((FleetOwn78||street13Other)&&crash8LastDv>=1&&crash8LastDv<=7){
                    washScuffs[key]=chassis.transform.InverseTransformPoint(crash8Point);
                    WashRub(key);
                }
            }
            washDust.TryGetValue(key,out float soil);
            float velocity=chassis.linearVelocity.magnitude;
            if(velocity>1&&washRunning==null){
                float rate=0;
                for(int i=0;i<4;i++){
                    ref var w=ref drive10Wheels[i];
                    if(!w.grounded)continue;
                    rate+=w.surface==Drive10Surface.Asphalt?.00005f:w.surface==Drive10Surface.Mud?.004f:.0015f;
                }
                if(rate>0){
                    soil=Mathf.Min(1,soil+rate*velocity*dt*.25f);
                    washDust[key]=soil;
                }
            }
            WashLayer(washRunning!=null?soil*(1-Mathf.InverseLerp(2,5,washClock)):soil);
            WashSite near=null;
            bool inBay=false;
            float closest=float.MaxValue,remaining=0;
            foreach(var s in washSites){
                float d=(player-s.point).sqrMagnitude;
                if(d>closest||d>(s.halfLength+5)*(s.halfLength+5))continue;
                var p=s.root.InverseTransformPoint(chassis.position);
                if(Mathf.Abs(p.x)>2.1f)continue;
                near=s;closest=d;remaining=Mathf.Abs(p.z);
                inBay=Mathf.Abs(p.x)<.94f&&Mathf.Abs(p.z)<1.65f&&Mathf.Abs(p.y)<2.6f&&
                    Mathf.Abs(Vector3.Dot(chassis.transform.forward,s.root.forward))>.94f;
            }
            if(washRunning!=null){
                if(washRunning!=near||!inBay||washOwner!=key||Body21!=washCar||velocity>.85f){
                    WashStop();Tell("Wash stopped   /   Pull back into the bay",2);return;
                }
                washClock+=dt;
                WashSpray(near,dt);
                if(washClock<WashSeconds){
                    if(Time.time>=washNextHint){
                        washNextHint=Time.time+1;
                        Tell((washClock<2?"Foam":washClock<4?"Rinse":"Polish")+"   /   Stay stopped",1.2f);
                    }
                    return;
                }
                if(!WashPolish()){
                    if(washClock>WashSeconds+3){WashStop();Tell("Wash interrupted   /   Try again");}
                    return;
                }
                Clean80();
                washDust.Remove(key);washScuffs.Remove(key);WashRub(key);
                WashLayer(0);
                WashStop();washDone=true;
                Tell("Wash complete   /   Light scuffs polished   /   Drive out",3);
                return;
            }
            if(near==null){washDone=false;return;}
            if(washDone||!GameOwnsInput)return;
            bool stopped=inBay&&velocity<.45f;
            if(stopped&&I1Tap(Cmd.Interact)){
                washRunning=near;washOwner=key;washCar=Body21;
                washNextHint=washClock=washEmit=0;
                near.jets.Play();
                return;
            }
            if(Time.time<washNextHint||velocity>8)return;
            washNextHint=Time.time+2;
            Tell(stopped?Pad16Hints.Either("{Interact} Wash and polish   /   Free","{Interact} Wash and polish   /   Free"):
                near.name+(remaining>1.65f?"   /   "+Mathf.CeilToInt(remaining)+" m to center":"   /   Center the car and stop"),2.1f);
        }

        // A light side rub reaches .58 in Dent201Paint. Keep deeper gouges,
        // bent panels, glass, lamps, tire damage and the complete mechanical record.
        // Paint is double-buffered. Never race the deformation job or edit a stock mesh.
        bool WashPolish(){
            if(FleetOwn78||street13Other||missions13Lent)return true;
            var body=crash8Bodies[touring?1:0];
            if(body==null)return true;
            if(crash8Task!=null||dent177Scheduled||crash8Busy!=null||crash8ScrapeQueued||crash8Blows.Count!=0)return false;
            foreach(var p in body.parts){
                if(!p.paint||!p.moved||p.filter.sharedMesh!=p.copy)continue;
                bool changed=false;
                for(int i=0;i<p.dent201Shown.Length;i++){
                    var v=p.dent201Shown[i];
                    if(v.w<=0||v.w>.58f||v.z>0)continue;
                    p.dent201Shown[i].w=p.dent184UV[i].w=0;
                    changed=true;
                }
                if(changed)p.copy.SetVertexBufferData(p.dent201Shown,0,0,p.dent201Shown.Length,3,
                    MeshUpdateFlags.DontRecalculateBounds);
            }
            return true;
        }

        int washImpactCount;
        Material washRub;
        readonly DecalProjector[] washRubs=new DecalProjector[3];
        readonly Dictionary<long,Vector3> washScuffs=new();
        // Fleet bodies use instanced meshes. Use a projected rub at the game's
        // existing contact point instead of modifying any shared car material.
        void WashRub(long key){
            if(!washScuffs.TryGetValue(key,out var p)){
                foreach(var rub in washRubs)if(rub)rub.gameObject.SetActive(false);
                return;
            }
            if(!washRub){
                washRub=new Material(Resources.Load<Material>("Marks18/Marks18Look")){enableInstancing=true,name="Clearcoat scuff"};
                if(!washMask)washMask=MaskTexture80(true);
                washRub.SetTexture("_BaseMap",washMask);
                washRub.SetColor("_BaseColor",new Color(.83f,.82f,.76f));
                washRub.SetFloat("_Smoothness",.16f);
            }
            var b=Cars18.Body(street13Other?street13Type:OwnShape78);
            bool lateral=Mathf.Abs(p.x)/b.width>Mathf.Abs(p.z)/b.length;
            Vector3 normal=lateral?Vector3.right*Mathf.Sign(p.x):Vector3.forward*Mathf.Sign(p.z);
            if(lateral)p.x=normal.x*(b.width-.1f);else p.z=normal.z*(b.length-.12f);
            p.y=Mathf.Clamp(p.y,.36f,.83f);
            for(int i=0;i<3;i++){
                var rub=washRubs[i];
                if(!rub){
                    var go=new GameObject("Polishable rub");go.SetActive(false);go.transform.SetParent(chassis.transform,false);
                    rub=washRubs[i]=go.AddComponent<DecalProjector>();rub.material=washRub;
                    rub.pivot=Vector3.zero;rub.fadeFactor=.94f;rub.drawDistance=26;
                }
                rub.transform.localRotation=Quaternion.LookRotation(-normal)*Quaternion.Euler(0,0,6-i);
                rub.transform.localPosition=p+Vector3.up*(.024f*i);
                rub.size=new Vector3(.54f-i*.075f,.018f+i*.004f,.49f);
                rub.gameObject.SetActive(true);
            }
        }

        void WashLayer(float soil){
            int level=Mathf.RoundToInt(soil*16);
            if(level==washLastLevel)return;
            washLastLevel=level;
            if(level==0){
                foreach(var spot in washSpots)if(spot)spot.gameObject.SetActive(false);
                return;
            }
            if(!washMud){
                washMud=new Material(Resources.Load<Material>("Marks18/Marks18Look")){enableInstancing=true,name="Road grime"};
                // Soft overlap, fine droplets and irregular deposits around the sills.
                const int n=128;
                washSprayMask=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float u=(2*x+1f)/n-1,v=(2*y+1f)/n-1;
                    float scatter=Valley.Hash01(x,y);
                    float breakup=Mathf.PerlinNoise(10+u*5,4+v*4);
                    float edge=Mathf.Clamp01((1-u*u-v*v)*1.8f);
                    float film=Mathf.Clamp01(.34f+breakup*.85f-Mathf.Abs(v)*.92f);
                    float alpha=edge*(film*(.29f+.59f*scatter)+(scatter>.90f?.60f:0));
                    float shade=.48f+.33f*breakup+.19f*scatter;
                    pixels[y*n+x]=new Color(shade,shade,shade,Mathf.Clamp01(alpha));
                }
                washSprayMask.SetPixels32(pixels);washSprayMask.Apply(true,true);
                washMud.SetTexture("_BaseMap",washSprayMask);
                washMud.SetColor("_BaseColor",new Color(.47f,.348f,.225f));
                washMud.SetFloat("_Smoothness",.12f);
            }
            var shape=Cars18.Body(street13Other?street13Type:Cars18.Hatchback);
            float w=street13Other?shape.width:OwnWidth78*.5f;
            float l=street13Other?shape.length:OwnLength78*.5f;
            for(int i=0;i<washSpots.Length;i++){
                var spot=washSpots[i];
                if(!spot){
                    var go=new GameObject("Road spray");go.SetActive(false);
                    go.transform.SetParent(chassis.transform,false);
                    spot=washSpots[i]=go.AddComponent<DecalProjector>();spot.material=washMud;
                    spot.pivot=Vector3.zero;spot.drawDistance=36;
                }
                float side=i%2==0?-1:1;
                bool end=i>=10;
                spot.transform.localPosition=end?
                    new Vector3(w*(.58f*((i-10)/2)-.58f),.46f,side*(l-.1f)):
                    new Vector3(side*(w-.08f),.39f+.08f*(i%3),l*(.32f*(i/2)-.68f));
                spot.transform.localRotation=Quaternion.Euler(0,end?(side>0?180:0):-90*side,0);
                spot.size=new Vector3(end?w*1.25f:.68f*l,.68f+.08f*(i%3),.6f);
                spot.fadeFactor=level*.054f;
                spot.gameObject.SetActive(true);
            }
        }

        void WashStop(){
            var s=washRunning;
            if(s!=null){
                if(s.jets)s.jets.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);

            }
            washRunning=null;washClock=0;washNextHint=Time.time+2;
        }
        void WashSpray(WashSite s,float dt){
            float along=-3.7f*Mathf.Cos(Mathf.PI*Mathf.Min(3,washClock*.5f));
            washEmit+=dt*750;
            int n=Mathf.Min(128,(int)washEmit);washEmit-=Mathf.Floor(washEmit);
            for(int i=0;i<n;i++){
                float side=i%2==0?-1:1;
                bool top=i%3==0;
                float r=Valley.Hash01(i,Time.frameCount);
                var start=top?new Vector3(2.5f*r-1.25f,2.4f,along):new Vector3(side*1.27f,.39f+r*1.82f,along);
                float scatter=Valley.Hash01(i+71,Time.frameCount);
                start.z+=scatter*.53f-.265f;
                start+=(top?Vector3.down:Vector3.left*side)*(.24f*Valley.Hash01(i+193,Time.frameCount));
                var vel=top?Vector3.down*5:new Vector3(-side*4,-.55f-r*1.6f,.6f-r);
                s.jets.Emit(new ParticleSystem.EmitParams{
                    position=s.root.TransformPoint(start),velocity=s.root.TransformDirection(vel),
                    rotation=360*Valley.Hash01(i+493,Time.frameCount),
                    startSize=(washClock<2?.255f:.14f)*(.52f+scatter*.86f),startLifetime=top?.48f:.32f,
                    startColor=washClock<2?Color.white:new Color(.55f,.88f,1,.74f)
                },1);
            }
        }

        void WashBuild(WashSite s){
            s.root=new GameObject(s.name).transform;
            s.root.SetPositionAndRotation(data.World(s.point),Quaternion.Euler(0,s.yaw,0));
            var spray=Node78(s.root,"Foam and rinse",Vector3.zero);
            spray.gameObject.SetActive(false);
            s.jets=spray.gameObject.AddComponent<ParticleSystem>();
            var main=s.jets.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=460;main.gravityModifier=.34f;
            var emission=s.jets.emission;emission.enabled=false;
            var shape=s.jets.shape;shape.enabled=false;
            spray.GetComponent<ParticleSystemRenderer>().sharedMaterial=Resources.Load<Material>("Spray18/TyreSpray");
            spray.gameObject.SetActive(true);
        }

        internal void WashDispose(){
            foreach(var s in washSites){
                if(s.root)Destroy(s.root.gameObject);
            }
            foreach(var d in washSpots)if(d)Destroy(d.gameObject);
            foreach(var r in washRubs)if(r)Destroy(r.gameObject);
            if(washRub)Destroy(washRub);
            if(washMud)Destroy(washMud);
            if(washMask)Destroy(washMask);
            if(washSprayMask)Destroy(washSprayMask);
        }
    }
}
