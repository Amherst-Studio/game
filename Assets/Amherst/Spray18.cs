using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Amherst
{
    // Rain, splashes, sparks, glass bits, smoke, dust and steam with Unity's Particle System and URP's own particle
    // shaders (workspace issue 119). All systems are made once behind the opening card and used again and again.
    // Every module is set here, on or off: nothing depends on Unity's default values.
    //   -gfxTune spray18=0      the old rain and the old bits
    //   -gfxTune sprayRain18=.3 lighter rain (1 is normal, 2 the most)
    internal sealed class Spray18
    {
        const float RainLife=.6f,RainWide=28,RainHigh=11,RainMost=2460;     // as many drops to the cubic metre as before
        const int RainRoom=(int)RainMost*2;
        const float SplashCasts=300,SplashReach=9;
        const int SplashEach=3;
        static readonly int BaseColor=Shader.PropertyToID("_BaseColor"),SoftFade=Shader.PropertyToID("_SoftParticleFadeParams"),
            NearFade=Shader.PropertyToID("_CameraFadeParams");
        // 1.6 m/s of wind and a fall of about ten: the slant the old rain had.
        static readonly Vector3 Falling=new Vector3(1.6f,-9.8f,.47f);

        readonly GameObject root;
        readonly List<Material> inks=new List<Material>();
        readonly List<Material> softInks=new List<Material>();
        readonly Mesh shard;
        readonly ParticleSystem rain,splash;
        readonly ParticleSystem[] crash=new ParticleSystem[4],tyre=new ParticleSystem[3];   // in the order of Crash8Emit and Drive10Emit
        readonly Material rainInk,splashInk;
        readonly ParticleSystem.Particle[] drops=new ParticleSystem.Particle[RainRoom];
        Vector3 lastEye,drive;
        BoxCollider hull,cabin;
        bool started,inCar,soft=true,inside;
        float owed;
        int seed;

        internal static Spray18 Make(Mesh shard){
            foreach(string name in new[]{"Rain","Splash","Sparks","Glass","CrashDust","Steam","TyreSmoke","TyreDust","TyreSpray"}){
                var ink=Resources.Load<Material>("Spray18/"+name);
                if(ink&&ink.shader&&ink.shader.isSupported)continue;
                Debug.LogWarning("AMHERST spray18 has no material "+name+", the old effects stay");
                Object.Destroy(shard);
                return null;
            }
            return new Spray18(shard);
        }
        Spray18(Mesh chips){
            shard=chips;
            root=new GameObject("Spray 18");
            rain=Rain(out rainInk);
            splash=Splash(out splashInk);
            crash[0]=Sparks();
            crash[1]=Puffs("Crash dust","CrashDust",64,.95f,2.4f,.3f,3.2f,.1f,CrashFade);
            crash[2]=Glass();
            crash[3]=Puffs("Radiator steam","Steam",48,1.65f,.7f,.6f,3.2f,.25f,CrashFade);
            tyre[0]=Puffs("Tyre smoke","TyreSmoke",360,1.6f,2.2f,1.8f,4.2f,.25f,TyreFade);
            tyre[1]=Puffs("Tyre dust","TyreDust",160,1.2f,2.2f,.5f,4.2f,.15f,TyreFade);
            tyre[2]=Puffs("Tyre spray","TyreSpray",96,.55f,1.2f,-5,2.6f,0,TyreFade);
        }
        internal void Dispose(){
            if(root)Object.Destroy(root);
            foreach(var ink in inks)if(ink)Object.Destroy(ink);
            if(shard)Object.Destroy(shard);
        }

        // ---- how the systems are made ----

        static ParticleSystem.MinMaxCurve Between(float a,float b)=>new ParticleSystem.MinMaxCurve(a,b);
        // A curve over the life of a particle, from a formula. The curve itself stays between 0 and 1.
        static ParticleSystem.MinMaxCurve Over(Func<float,float> f){
            const int n=8;
            float most=1e-4f;
            for(int i=0;i<=n;i++)most=Mathf.Max(most,f(i/(float)n));
            var keys=new Keyframe[n+1];
            for(int i=0;i<=n;i++){
                float t=i/(float)n,a=Mathf.Max(0,t-.02f),b=Mathf.Min(1,t+.02f),slope=(f(b)-f(a))/(b-a)/most;
                keys[i]=new Keyframe(t,f(t)/most,slope,slope);
            }
            return new ParticleSystem.MinMaxCurve(most,new AnimationCurve(keys));
        }
        // How clear a particle is over its life. A gradient holds eight keys.
        static ParticleSystem.MinMaxGradient Fade(params float[] timeAndAlpha){
            var alpha=new GradientAlphaKey[timeAndAlpha.Length/2];
            for(int i=0;i<alpha.Length;i++)alpha[i]=new GradientAlphaKey(timeAndAlpha[i*2+1],timeAndAlpha[i*2]);
            var g=new Gradient{mode=GradientMode.Blend};
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},alpha);
            return new ParticleSystem.MinMaxGradient(g);
        }
        static ParticleSystem.MinMaxGradient TyreFade()=>Fade(0,0, .07f,.45f, .143f,.82f, .3f,.64f, .5f,.43f, .7f,.24f, .85f,.11f, 1,0);
        static ParticleSystem.MinMaxGradient CrashFade()=>Fade(0,0, .06f,.9f, .2f,1, .5f,.75f, .8f,.35f, 1,0);

        ParticleSystem New(string name,string material,int room,out ParticleSystemRenderer look,out Material ink){
            var go=new GameObject(name);
            go.SetActive(false);                    // a system must stand still while its seed and length are set
            go.transform.SetParent(root.transform,false);
            var ps=go.AddComponent<ParticleSystem>();
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(1819+root.transform.childCount*97);   // test pictures repeat
            var main=ps.main;
            main.duration=5;main.loop=true;main.prewarm=false;main.playOnAwake=false;
            main.startDelay=0;main.startLifetime=1;main.startSpeed=0;
            main.startSize3D=false;main.startSize=.1f;
            main.startRotation3D=false;main.startRotation=0;main.flipRotation=0;
            main.startColor=Color.white;
            main.gravitySource=ParticleSystemGravitySource.Physics3D;main.gravityModifier=0;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.simulationSpeed=1;main.useUnscaledTime=false;
            main.scalingMode=ParticleSystemScalingMode.Local;main.emitterVelocityMode=ParticleSystemEmitterVelocityMode.Transform;
            main.maxParticles=room;main.ringBufferMode=ParticleSystemRingBufferMode.Disabled;
            main.stopAction=ParticleSystemStopAction.None;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=ps.emission;emission.enabled=false;emission.rateOverTime=0;emission.rateOverDistance=0;emission.burstCount=0;
            var shape=ps.shape;shape.enabled=false;
            var velocity=ps.velocityOverLifetime;velocity.enabled=false;
            var limit=ps.limitVelocityOverLifetime;limit.enabled=false;
            var inherit=ps.inheritVelocity;inherit.enabled=false;
            var byEmitter=ps.lifetimeByEmitterSpeed;byEmitter.enabled=false;
            var force=ps.forceOverLifetime;force.enabled=false;
            var colour=ps.colorOverLifetime;colour.enabled=false;
            var colourSpeed=ps.colorBySpeed;colourSpeed.enabled=false;
            var size=ps.sizeOverLifetime;size.enabled=false;
            var sizeSpeed=ps.sizeBySpeed;sizeSpeed.enabled=false;
            var turn=ps.rotationOverLifetime;turn.enabled=false;
            var turnSpeed=ps.rotationBySpeed;turnSpeed.enabled=false;
            var wind=ps.externalForces;wind.enabled=false;
            var noise=ps.noise;noise.enabled=false;
            var hit=ps.collision;hit.enabled=false;
            var trigger=ps.trigger;trigger.enabled=false;
            var children=ps.subEmitters;children.enabled=false;
            var sheet=ps.textureSheetAnimation;sheet.enabled=false;
            var lights=ps.lights;lights.enabled=false;
            var trails=ps.trails;trails.enabled=false;
            var custom=ps.customData;custom.enabled=false;

            ink=new Material(Resources.Load<Material>("Spray18/"+material)){name="Spray18 "+name};
            inks.Add(ink);
            look=go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial=ink;look.trailMaterial=null;
            look.renderMode=ParticleSystemRenderMode.Billboard;look.alignment=ParticleSystemRenderSpace.View;
            look.sortMode=ParticleSystemSortMode.None;look.sortingFudge=0;look.sortingLayerID=0;look.sortingOrder=0;
            look.normalDirection=1;look.minParticleSize=0;look.maxParticleSize=1;
            look.lengthScale=1;look.velocityScale=0;look.cameraVelocityScale=0;look.freeformStretching=false;look.rotateWithStretchDirection=true;
            look.pivot=Vector3.zero;look.flip=Vector3.zero;look.allowRoll=true;look.maskInteraction=SpriteMaskInteraction.None;
            look.enableGPUInstancing=false;look.applyActiveColorSpace=true;
            look.shadowCastingMode=ShadowCastingMode.Off;look.receiveShadows=false;look.shadowBias=0;
            look.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;look.allowOcclusionWhenDynamic=false;
            look.lightProbeUsage=LightProbeUsage.BlendProbes;look.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            look.renderingLayerMask=LitMesh.Receives;      // moving things only receive bounced light
            look.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
            return ps;
        }
        static ParticleSystem Begin(ParticleSystem ps){ps.gameObject.SetActive(true);return ps;}

        ParticleSystem Rain(out Material ink){
            var ps=New("Rain","Rain",RainRoom,out var look,out ink);
            // The box looks along the fall, so a drop needs nothing but its first speed.
            ps.transform.rotation=Quaternion.LookRotation(Falling,Vector3.forward);
            var main=ps.main;
            main.startLifetime=RainLife;main.startSpeed=Between(8.4f,11.5f);main.startSize=Between(.018f,.032f);
            var emission=ps.emission;emission.enabled=true;
            var shape=ps.shape;
            shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;
            shape.position=Vector3.zero;shape.rotation=Vector3.zero;shape.scale=new Vector3(RainWide,RainWide,RainHigh);
            shape.boxThickness=Vector3.zero;shape.alignToDirection=false;
            shape.randomDirectionAmount=0;shape.sphericalDirectionAmount=0;shape.randomPositionAmount=0;shape.texture=null;
            // Clear for its first moment: a drop that starts under a roof is gone before it shows.
            var colour=ps.colorOverLifetime;colour.enabled=true;colour.color=Fade(0,0, .06f,0, .2f,1, .85f,1, 1,0);
            // The player's car keeps the rain out by the same two boxes it crashes with (RainCar).
            var trigger=ps.trigger;
            trigger.inside=ParticleSystemOverlapAction.Kill;trigger.outside=trigger.enter=trigger.exit=ParticleSystemOverlapAction.Ignore;
            trigger.colliderQueryMode=ParticleSystemColliderQueryMode.Disabled;trigger.radiusScale=.1f;
            look.renderMode=ParticleSystemRenderMode.Stretch;look.velocityScale=.019f;look.maxParticleSize=.5f;
            return Begin(ps);
        }
        ParticleSystem Splash(out Material ink){
            var ps=New("Rain splashes","Splash",512,out var look,out ink);
            var main=ps.main;main.startLifetime=Between(.15f,.25f);main.startSize=Between(.05f,.1f);
            var size=ps.sizeOverLifetime;size.enabled=true;size.separateAxes=false;size.size=Over(t=>.45f+.55f*Mathf.Sqrt(t));
            var colour=ps.colorOverLifetime;colour.enabled=true;colour.color=Fade(0,.9f, .3f,.8f, 1,0);
            look.renderMode=ParticleSystemRenderMode.VerticalBillboard;look.pivot=new Vector3(0,.46f,0);look.maxParticleSize=.2f;
            return Begin(ps);
        }
        // Off the ground, kerbs, walls and bridges. Cars move and are left out.
        static void Bounce(ParticleSystem ps,float bounce,float dampen,float radius){
            var hit=ps.collision;
            hit.enabled=true;hit.type=ParticleSystemCollisionType.World;hit.mode=ParticleSystemCollisionMode.Collision3D;
            hit.bounce=bounce;hit.dampen=dampen;hit.lifetimeLoss=0;hit.minKillSpeed=0;hit.maxKillSpeed=10000;hit.radiusScale=radius;
            hit.collidesWith=Homecoming.GroundSpray18;hit.enableDynamicColliders=false;hit.maxCollisionShapes=256;
            hit.quality=ParticleSystemCollisionQuality.High;hit.voxelSize=.5f;
            hit.sendCollisionMessages=false;hit.colliderForce=0;
            hit.multiplyColliderForceByCollisionAngle=hit.multiplyColliderForceByParticleSize=hit.multiplyColliderForceByParticleSpeed=false;
        }
        ParticleSystem Sparks(){
            var ps=New("Sparks","Sparks",256,out var look,out _);
            var main=ps.main;main.gravityModifier=1;
            var colour=ps.colorOverLifetime;colour.enabled=true;
            var cooling=new Gradient{mode=GradientMode.Blend};
            cooling.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.8f,.6f),.4f),new GradientColorKey(new Color(.8f,.45f,.3f),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.55f),new GradientAlphaKey(0,1)});
            colour.color=new ParticleSystem.MinMaxGradient(cooling);
            Bounce(ps,.4f,.4f,.5f);
            look.renderMode=ParticleSystemRenderMode.Stretch;look.velocityScale=.045f;
            return Begin(ps);
        }
        ParticleSystem Glass(){
            var ps=New("Glass bits","Glass",160,out var look,out _);
            var main=ps.main;main.startSize3D=true;main.startRotation3D=true;main.gravityModifier=1;
            var size=ps.sizeOverLifetime;size.enabled=true;size.separateAxes=false;size.size=Over(t=>Mathf.Clamp01((1-t)*8));
            // Spins with its speed, so it lies still when it has come to rest. Little about the flat axes: most chips end up lying.
            var turn=ps.rotationBySpeed;
            turn.enabled=true;turn.separateAxes=true;turn.range=new Vector2(.35f,5);
            turn.x=turn.z=Spin(1.6f);turn.y=Spin(7);
            Bounce(ps,.4f,.45f,.2f);
            look.renderMode=ParticleSystemRenderMode.Mesh;look.alignment=ParticleSystemRenderSpace.World;
            look.mesh=shard;look.meshDistribution=ParticleSystemMeshDistribution.UniformRandom;look.receiveShadows=true;
            return Begin(ps);
        }
        static ParticleSystem.MinMaxCurve Spin(float most)=>new ParticleSystem.MinMaxCurve(most,AnimationCurve.Linear(0,0,1,-1),AnimationCurve.Linear(0,0,1,1));
        // Smoke, dust, steam and spray: lit by the sun, the sky, street lamps and headlights (Particles/Simple Lit).
        ParticleSystem Puffs(string name,string material,int room,float usualLife,float drag,float rise,float grow,float curl,Func<ParticleSystem.MinMaxGradient> fade){
            var ps=New(name,material,room,out var look,out var ink);
            softInks.Add(ink);
            var main=ps.main;
            main.startRotation=Between(0,Mathf.PI*2);main.flipRotation=.5f;main.gravityModifier=-rise/9.81f;
            // Air drag. The speed is scaled over the life, and never to nothing, so smoke keeps drifting up.
            var velocity=ps.velocityOverLifetime;
            velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=velocity.y=velocity.z=0;velocity.orbitalX=velocity.orbitalY=velocity.orbitalZ=0;
            velocity.orbitalOffsetX=velocity.orbitalOffsetY=velocity.orbitalOffsetZ=0;velocity.radial=0;
            velocity.speedModifier=Over(t=>.2f+.8f*Mathf.Exp(-drag*usualLife*t));
            var size=ps.sizeOverLifetime;size.enabled=true;size.separateAxes=false;size.size=Over(t=>1+(grow-1)*t);
            var turn=ps.rotationOverLifetime;turn.enabled=true;turn.separateAxes=false;turn.z=Between(.15f,.55f);
            var colour=ps.colorOverLifetime;colour.enabled=true;colour.color=fade();
            var sheet=ps.textureSheetAnimation;         // one of four clouds, and it stays that one
            sheet.enabled=true;sheet.mode=ParticleSystemAnimationMode.Grid;sheet.numTilesX=1;sheet.numTilesY=4;
            sheet.animation=ParticleSystemAnimationType.SingleRow;sheet.rowMode=ParticleSystemAnimationRowMode.Random;
            sheet.timeMode=ParticleSystemAnimationTimeMode.Lifetime;sheet.frameOverTime=0;sheet.startFrame=0;sheet.cycleCount=1;
            sheet.uvChannelMask=UVChannelFlags.UV0;
            if(Store22.Puff(ink,material,out int across,out int down)){
                // One puff over its whole life. The first frames are a hard little ball, so it starts a little later.
                bool smoke=across==5;
                sheet.numTilesX=across;sheet.numTilesY=down;sheet.animation=ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,smoke?.24f:0,1,smoke?.86f:.99f));
                // It dissolves by itself: only soften the start and the end. A frame leaves room around the puff.
                colour.color=smoke?Fade(0,0, .08f,1, .6f,1, 1,0):Fade(0,0, .08f,1, .5f,.8f, 1,0);
                size.size=Over(t=>1.5f*(1+(grow-1)*Mathf.Sqrt(t)));
            }
            if(curl>0){
                var noise=ps.noise;
                noise.enabled=true;noise.separateAxes=false;noise.strength=curl;noise.frequency=.6f;noise.scrollSpeed=.2f;noise.damping=true;
                noise.octaveCount=1;noise.octaveMultiplier=.5f;noise.octaveScale=2;noise.quality=ParticleSystemNoiseQuality.Medium;
                noise.remapEnabled=false;noise.positionAmount=1;noise.rotationAmount=0;noise.sizeAmount=0;
            }
            look.sortMode=ParticleSystemSortMode.Distance;look.normalDirection=.6f;look.receiveShadows=true;look.flip=new Vector3(.5f,0,0);
            return Begin(ps);
        }

        // ---- while playing. Nothing below allocates ----

        float Chance()=>Valley.Hash01(++seed,1819);
        static void Hold(ParticleSystem ps,bool still){
            if(still){if(!ps.isPaused)ps.Pause(false);}
            else if(!ps.isPlaying)ps.Play(false);
        }
        static void Quiet(ParticleSystem ps){
            if(!ps.isStopped||ps.particleCount>0)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        static void Quiet(ParticleSystem[] all){foreach(var ps in all)Quiet(ps);}
        static int Alive(ParticleSystem[] all){int n=0;foreach(var ps in all)n+=ps.particleCount;return n;}
        internal int CrashAlive=>Alive(crash);
        internal int TyreAlive=>Alive(tyre);
        internal void CrashOff()=>Quiet(crash);
        internal void TyreOff()=>Quiet(tyre);
        internal void RainOff(){Quiet(rain);Quiet(splash);started=false;owed=0;}
        internal void AllOff(){RainOff();CrashOff();TyreOff();}

        // Soft edges read the depth picture. URP has it in time only while bounced light or mirrors ask for it.
        internal void Soft(bool depth){
            if(soft==depth)return;
            soft=depth;
            foreach(var ink in softInks)ink.SetVector(SoftFade,depth?new Vector4(0,1/.45f,0,0):Vector4.zero);
        }
        // One of everything that a crash does not show by itself, drawn once behind the opening card.
        internal void Warm(Vector3 at){
            var one=new ParticleSystem.EmitParams{position=at,velocity=Vector3.down*.05f,startLifetime=5,startSize=.02f};
            Hold(rain,false);rain.Emit(one,1);
            Hold(splash,false);splash.Emit(one,1);
            foreach(var ps in tyre){Hold(ps,false);ps.Emit(one,1);}
        }

        internal void HoldCrash(bool still){foreach(var ps in crash)Hold(ps,still);}
        internal void HoldTyre(bool still){foreach(var ps in tyre)Hold(ps,still);}
        internal void Crash(int kind,Vector3 at,Vector3 velocity,float size,float life){
            var one=new ParticleSystem.EmitParams{position=at,velocity=velocity,startLifetime=life};
            if(kind==0)one.startSize=size*.22f;
            else if(kind==2){
                // No two alike: each has its own heading and proportions.
                one.startSize3D=new Vector3(size*(.3f+.3f*Chance()),size*.5f,size*(.25f+.32f*Chance()));
                one.rotation3D=new Vector3(Chance()*50-25,Chance()*360,Chance()*50-25);
            }else one.startSize=size;
            crash[kind].Emit(one,1);
        }
        // The old puffs gave half their width.
        internal void Tyre(int kind,Vector3 at,Vector3 velocity,float half,float life,float alpha){
            var one=new ParticleSystem.EmitParams{position=at,velocity=velocity,startLifetime=life,startSize=half*2,startColor=new Color(1,1,1,Mathf.Clamp01(alpha))};
            tyre[kind].Emit(one,1);
        }

        internal void RainCar(Rigidbody car,BoxCollider room){
            if(car&&(!hull||cabin!=room)){
                var trigger=rain.trigger;
                while(trigger.colliderCount>0)trigger.RemoveCollider(0);
                hull=car.GetComponent<BoxCollider>();cabin=room;
                if(hull)trigger.AddCollider(hull);
                if(cabin)trigger.AddCollider(cabin);
            }
            bool on=car&&hull&&car.gameObject.activeInHierarchy;
            if(on==inCar)return;
            inCar=on;
            var module=rain.trigger;module.enabled=on;
        }
        internal void Rain(Camera lens,float wet,float dt,bool seated,SolarShelter shelter){
            float strength=wet*Mathf.Clamp(G15.Get("sprayRain18",1),0,2);
            if(wet<=0&&rain.particleCount==0&&splash.particleCount==0){RainOff();return;}
            bool still=dt<=0;
            Hold(rain,still);Hold(splash,still);
            var eye=lens.transform.position;
            if(seated!=inside){
                // From a seat the glass and the roof are close: the first drops to be seen fall outside them.
                inside=seated;
                rainInk.SetVector(NearFade,seated?new Vector4(1.5f,1/1.7f,0,0):new Vector4(.85f,1/2.15f,0,0));
            }
            // Drops and splashes are not lit, so they follow the hour as the old rain did.
            bool boost=!Valley.Off("wetstreets");
            float night=Valley.Night;
            var colour=new Color(.61f,.73f,.88f)*Mathf.Lerp(1,boost?.3f:.13f,night);
            colour.a=Mathf.Lerp(.65f,.42f,night)*(boost?1.7f:1);
            rainInk.SetColor(BaseColor,colour.gamma);
            colour.a*=.6f;
            splashInk.SetColor(BaseColor,colour.gamma);
            if(still)return;

            var step=eye-lastEye;lastEye=eye;
            bool jump=!started||step.sqrMagnitude>400;
            started=true;
            if(jump)drive=Vector3.zero;
            else drive=Vector3.Lerp(drive,step/dt,1-Mathf.Exp(-6*dt));
            // A drop lives .6 s. In a fast car the box runs ahead, so that the drops are round the camera halfway through their life.
            var lead=Vector3.ClampMagnitude(new Vector3(drive.x,0,drive.z)*(RainLife*.5f),RainWide*.45f);
            rain.transform.position=eye+lead+Vector3.up*4.5f;
            var emission=rain.emission;emission.rateOverTimeMultiplier=RainMost/RainLife*strength;
            if(jump&&wet>.2f){rain.Simulate(RainLife,false,true,true);rain.Play(false);}   // a new place starts with rain in the air

            shelter.Near(eye);
            KeepDry(eye+lead,shelter);
            Splashes(lens.transform,eye,strength,dt,shelter);
        }
        // Solar roofs: the surveyed planes of SolarShelter say what is dry, as before. The drops are read back
        // only while one of those roofs is near.
        void KeepDry(Vector3 middle,SolarShelter shelter){
            const float reach=RainWide*.5f+6,gap=2.5f;
            bool roof=false;
            for(float x=-reach;x<=reach&&!roof;x+=gap)for(float z=-reach;z<=reach;z+=gap)
                if(shelter.Dry(new Vector3(middle.x+x,middle.y-6,middle.z+z))){roof=true;break;}
            if(!roof)return;
            int n=rain.GetParticles(drops),gone=0;
            for(int i=0;i<n;i++)if(shelter.Dry(drops[i].position)){drops[i].remainingLifetime=0;gone++;}
            if(gone>0)rain.SetParticles(drops,n);
        }
        // Splashes stand on what a drop would really hit. The Collision module could make them, but it asks the physics for
        // every drop in the air; a few rays a frame give the same picture. What a house, a tree or a bridge covers stays dry.
        void Splashes(Transform view,Vector3 eye,float strength,float dt,SolarShelter shelter){
            owed=Mathf.Min(owed+SplashCasts*strength*dt,12);
            var ahead=view.forward;ahead.y=0;
            var middle=eye+ahead.normalized*6;
            while(owed>=1){
                owed--;
                float turn=Chance()*Mathf.PI*2,far=SplashReach*Mathf.Sqrt(Chance());
                var from=new Vector3(middle.x+Mathf.Cos(turn)*far,eye.y+25,middle.z+Mathf.Sin(turn)*far);
                if(!Physics.Raycast(from,Vector3.down,out var hit,45,Homecoming.GroundSpray18,QueryTriggerInteraction.Ignore))continue;
                if(hit.rigidbody||hit.collider.gameObject.layer!=0||hit.collider is CharacterController||shelter.Dry(hit.point))continue;
                for(int k=0;k<SplashEach;k++){
                    var beside=Vector3.ProjectOnPlane(new Vector3(Chance()-.5f,0,Chance()-.5f)*(k*.35f),hit.normal);
                    splash.Emit(new ParticleSystem.EmitParams{position=hit.point+beside+hit.normal*.005f,velocity=Vector3.zero},1);
                }
            }
        }
    }

    public sealed partial class Homecoming
    {
        // What a particle can land on: the ground and roads, and what stands on them.
        internal const int GroundSpray18=1|1<<Solid8Layer;
        Spray18 kitSpray18;
        bool warmSpray18,crashWasSpray18,tyreWasSpray18;
        bool OnSpray18=>kitSpray18!=null&&New18.On(New18.Spray);

        void InitSpray18(){
            if(Valley.Headless)return;
            try{kitSpray18=Spray18.Make(Crash8Chips());}
            catch(Exception e){Debug.LogWarning("AMHERST spray18 failed, the old effects stay: "+e);}
        }
        void DisposeSpray18(){kitSpray18?.Dispose();kitSpray18=null;}
        // What was drawn behind the opening card is taken away again.
        void CoolSpray18(){
            if(!warmSpray18||!ready)return;
            warmSpray18=false;kitSpray18.AllOff();
        }
        // Each of these answers whether the new way draws. If not, it has put its particles away.
        bool RainSpray18(float dt){
            if(kitSpray18==null)return false;
            CoolSpray18();
            if(!OnSpray18){kitSpray18.RainOff();return false;}
            kitSpray18.RainCar(chassis,crash8CabinBox);
            kitSpray18.Rain(lens,rain,dt,SeatView||aboard14&&!chase14,data.shelter);
            return true;
        }
        bool CrashFrameSpray18(float dt){
            if(kitSpray18==null)return false;
            CoolSpray18();
            bool on=OnSpray18;
            if(on&&!crashWasSpray18&&ready)Array.Clear(crash8Bits,0,crash8Bits.Length);
            crashWasSpray18=on;
            if(!on){kitSpray18.CrashOff();return false;}
            kitSpray18.Soft(DepthSpray18);
            kitSpray18.HoldCrash(dt<=0);
            crash8Alive=kitSpray18.CrashAlive;
            return true;
        }
        bool CrashSpray18(int kind,Vector3 at,Vector3 velocity,float size,float life){
            if(!OnSpray18)return false;
            if(!ready&&!warmSpray18){warmSpray18=true;kitSpray18.Warm(at);}
            kitSpray18.Crash(kind,at,velocity,size,life);
            return true;
        }
        bool TyreFrameSpray18(float dt){
            if(kitSpray18==null)return false;
            CoolSpray18();
            bool on=OnSpray18;
            if(on&&!tyreWasSpray18)Array.Clear(drive10Bits,0,drive10Bits.Length);
            tyreWasSpray18=on;
            if(!on){kitSpray18.TyreOff();return false;}
            kitSpray18.Soft(DepthSpray18);
            kitSpray18.HoldTyre(dt<=0);
            drive10Alive=kitSpray18.TyreAlive;
            return true;
        }
        bool DepthSpray18=>bounceLight&&bounceLight.enabled.value||
            gfx15Mirror&&gfx15Mirror.mode.value!=ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled;
    }
}
