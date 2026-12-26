using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static Amherst.WorldData;
using Debug=UnityEngine.Debug;

namespace Amherst {
    // Runs after Homecoming.Update: by then the car is posed, the game has written its own lamp colours and
    // the camera is final. Everything the lamps show is set here, also while a menu is up.
    sealed class CarLampDriver:MonoBehaviour {
        public Homecoming game;
        void LateUpdate(){if(game)game.LampFrame();}
        void OnDestroy(){if(game)game.LampRelease();}
    }

    // Car lamps: the player's headlights (one shadowless spot with a low beam cookie), tail, brake, reverse and
    // indicator glows, and lamps with road pools on every moving car. -nolamps turns all of it off.
    public sealed partial class Homecoming {
        const int LampAuto=0,LampOn=1,LampOff=2;
        const int LampGlowCap=256,LampPoolCap=512,LampTrafficBeams=1;
        static readonly string[] lampModeNames={"Headlights: auto","Headlights: on","Headlights: off"};

        // Lamp centres per fleet shape, measured from the lamp vertices of Afterhours/Cars/Traffic: half spread, height, along.
        static readonly Vector3[] lampFleetHead={
            new Vector3(.712f,.672f,2.372f),new Vector3(.667f,.657f,2.098f),new Vector3(.705f,.663f,1.934f),
            new Vector3(.635f,.891f,2.167f),new Vector3(.736f,.667f,2.277f),new Vector3(.780f,.871f,2.347f)};
        static readonly Vector3[] lampFleetTail={
            new Vector3(.705f,.900f,-2.374f),new Vector3(.742f,.868f,-2.212f),new Vector3(.756f,.858f,-1.999f),
            new Vector3(.851f,1.008f,-2.097f),new Vector3(.714f,.822f,-2.361f),new Vector3(.853f,.996f,-2.384f)};

        sealed class LampBatch {
            public Material material;
            public readonly Matrix4x4[] poses;
            public bool shared;   // traffic pools, which give way to the player's beam
            public int count;
            public LampBatch(int cap){poses=new Matrix4x4[cap];}
            public void Add(in Matrix4x4 pose){if(count<poses.Length)poses[count++]=pose;}
            public void Draw(Mesh mesh,Camera camera){
                if(count==0||material==null)return;
                var rp=new RenderParams(material){camera=camera,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,
                    worldBounds=new Bounds(camera.transform.position,Vector3.one*1600)};
                Graphics.RenderMeshInstanced(rp,mesh,0,poses,count);
            }
        }
        sealed class LampBeam {
            public Light light;
            public int car=-1;
            public float weight;
        }
        // A lamp lens of one of the player's cars: the material the game already uses, and its stock glow.
        struct LampLensState {public Material material;public Color stock;public bool held;}

        bool lampReady,lampFailed,lampHazards,lampGlare,lampOncoming;
        int lampProbeCut;   // cost probe only: 0 everything, 1 no oncoming beam, 2 no beams at all, 3 nothing, 4 the player's beam plus an oncoming beam forced on
        int lampMode,lampTurn;
        bool lampTurnArmed,lampHeadOn,lampAutoNight,lampTailOn,lampBrakeOn,lampReverseOn;
        float lampBlinkFrom,lampBeamCandela,lampCookieMean=1;
        int lampTrafficDrawn,lampRealLights,lampPoolsDrawn,lampCulled;
        long lampTicks;
        int lampFrames;
        Mesh lampQuad,lampGround;
        Texture2D lampCookie;
        LampBeam lampPlayerBeam;
        readonly LampBeam[] lampBeams=new LampBeam[LampTrafficBeams];
        LampBatch lampGlowHead,lampGlowTail,lampGlowBrake,lampGlowReverse,lampGlowAmber,lampPoolAhead,lampPoolTail,lampPoolBrake,lampPoolReverse;
        // 0 GT head, 1 GT running strip, 2 GT tail, 3 GT reverse, 4 coupe lens, 5 coupe strip, 6 coupe tail, 7 coupe reverse.
        readonly LampLensState[] lampLens=new LampLensState[8];

        partial void LightTick(float dt){
            if(!lampReady){
                if(lampFailed||Valley.Off("lamps"))return;
                lampFailed=true;
                BuildLamps();
                lampFailed=false;
            }
            bool drive=!walking;
            if(Tap(Key.L)){
                lampMode=(lampMode+1)%3;
                Tell(lampModeNames[lampMode],2);
            }
            if(drive){
                if(Tap(Key.Comma))Indicate(lampTurn==-1&&!lampHazards?0:-1);
                if(Tap(Key.Period))Indicate(lampTurn==1&&!lampHazards?0:1);
                if(Tap(Key.Slash)){lampHazards=!lampHazards;lampTurn=0;lampBlinkFrom=Valley.Time;}
                // Self cancel: the wheel was wound into the turn and has come back.
                if(lampTurn!=0){
                    float into=steering*lampTurn;
                    if(into>.4f)lampTurnArmed=true;
                    else if(lampTurnArmed&&into<.08f)Indicate(0);
                }
            }
        }
        void Indicate(int side){
            lampTurn=side;lampTurnArmed=false;lampHazards=false;lampBlinkFrom=Valley.Time;
        }
        partial void LightReset(){
            lampTurn=0;lampTurnArmed=false;lampHazards=false;
            for(int i=0;i<lampBeams.Length;i++)if(lampBeams[i]!=null){lampBeams[i].car=-1;lampBeams[i].weight=0;}
        }

        // ---- build ----
        void BuildLamps(){
            lampQuad=new Mesh{name="Lamp glow",vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0)},
                triangles=new[]{0,1,2,0,2,3},bounds=new Bounds(Vector3.zero,Vector3.one*4)};
            lampGround=new Mesh{name="Lamp pool",vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(0,0,-.5f),
                new Vector3(0,0,.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f)},
                triangles=new[]{0,1,2,2,1,3,2,3,4,4,3,5},bounds=new Bounds(Vector3.zero,Vector3.one*2)};
            LampBatch Glow(int cap,float size){
                var batch=new LampBatch(cap){material=Valley.NewMaterial("CarLampGlow")};
                batch.material.SetFloat("_Size",size);
                return batch;
            }
            LampBatch Pool(int cap,float shape){
                var batch=new LampBatch(cap){material=Valley.NewMaterial("CarLampPool")};
                batch.material.SetFloat("_Shape",shape);
                return batch;
            }
            lampGlowHead=Glow(LampGlowCap,.31f);lampGlowTail=Glow(LampGlowCap,.30f);lampGlowBrake=Glow(LampGlowCap,.44f);
            lampGlowReverse=Glow(8,.19f);lampGlowAmber=Glow(Valley.Off("phone14")?8:16,.32f);
            lampPoolAhead=Pool(LampPoolCap,0);lampPoolAhead.shared=true;lampPoolTail=Pool(LampPoolCap,1);lampPoolBrake=Pool(LampPoolCap,1);lampPoolReverse=Pool(16,1);
            // A lamp at bumper height needs r/h times more light on whatever faces it than on the road: mailboxes,
            // posts and banks burnt out. Raised and capped, the road gets the same light and they get a few times less.
            softBeam=!Valley.Off("softbeam");
            if(softBeam)LampHeight=2.6f;
            lampCookie=LowBeamCookie(out lampBeamCandela);
            lampPlayerBeam=MakeBeam("Player headlights",car,new Vector3(0,LampHeight,2.3f),60);
            for(int i=0;i<lampBeams.Length;i++)lampBeams[i]=MakeBeam("Oncoming headlights "+i,null,Vector3.zero,32);
            void Lens(int slot,System.Collections.Generic.Dictionary<int,Material> from,int key){
                if(from.TryGetValue(key,out var m)&&m)lampLens[slot]=new LampLensState{material=m,stock=LitGlow.Get(m)};
            }
            Lens(0,finish,14);Lens(2,finish,13);
            if(running)lampLens[1]=new LampLensState{material=running,stock=LitGlow.Get(running)};
            if(reverse)lampLens[3]=new LampLensState{material=reverse,stock=Color.black};
            Lens(4,coachwork,4);Lens(5,coachwork,5);Lens(6,coachwork,20);Lens(7,coachwork,21);
            var host=gameObject.AddComponent<CarLampDriver>();host.game=this;
            lampReady=true;
            // The oncoming car's real light costs about a millisecond when it is close, more than the budget has, so it is asked for.
            lampOncoming=Valley.Has("-lampOncoming");
            int lenses=0;
            foreach(var l in lampLens)if(l.material)lenses++;
            Debug.Log($"AMHERST light ready: player lenses {lenses}, fleet lamp shapes {lampFleetHead.Length}, player beam 1, oncoming beams {(lampOncoming?lampBeams.Length:0)}, cookie {lampCookie.width}px peak {lampBeamCandela:F0} cd");
        }
        const float LampPitch=6,LampCone=84,LampFacingCap=6;
        float LampHeight=.68f;
        bool softBeam;
        LampBeam MakeBeam(string name,Transform parent,Vector3 local,float range){
            var go=new GameObject(name);
            if(parent)go.transform.SetParent(parent,false);
            go.transform.localPosition=local;
            go.transform.localRotation=Quaternion.Euler(LampPitch,0,0);
            var light=go.AddComponent<Light>();light.type=LightType.Spot;
            light.shadows=LightShadows.None;light.useColorTemperature=false;
            light.spotAngle=LampCone;light.innerSpotAngle=LampCone*.86f;
            light.range=range;
            light.color=new Color(1,.93f,.82f);
            light.cookie=lampCookie;light.bounceIntensity=lampCookieMean;     // the bounced light does not see cookies
            light.intensity=0;light.enabled=false;
            return new LampBeam{light=light};
        }
        // The beam is designed on the road: for every direction of the cone, find where it meets flat ground,
        // decide how bright the road should be there, and store the candela that does it.
        Texture2D LowBeamCookie(out float peak){
            const int size=256;
            const float reach=26;
            var values=new float[size*size];
            float t=Mathf.Tan(LampCone*.5f*Mathf.Deg2Rad),cos=Mathf.Cos(LampPitch*Mathf.Deg2Rad),sin=Mathf.Sin(LampPitch*Mathf.Deg2Rad);
            peak=0;
            for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                float u=((i+.5f)/size*2-1)*t,v=((j+.5f)/size*2-1)*t;
                var dir=new Vector3(u,v*cos-sin,v*sin+cos).normalized;
                float up=Mathf.Asin(Mathf.Clamp(dir.y,-1,1))*Mathf.Rad2Deg;
                float side=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                float r=Mathf.Min(reach,dir.y<-.001f?LampHeight/-dir.y:reach);
                var flat=new Vector2(dir.x,dir.z);
                flat=flat.sqrMagnitude>1e-8f?flat.normalized:Vector2.up;
                float along=flat.y*r,across=flat.x*r;
                if(dir.y<-.001f&&LampHeight/-dir.y>reach){
                    // Beyond the reach of the peak the same ray keeps lighting farther road.
                    along=flat.y*LampHeight/-dir.y;across=flat.x*LampHeight/-dir.y;
                }
                float wide=2.4f+along*.17f;
                float off=(across-.4f)/wide;
                float road=Mathf.SmoothStep(0,1,(along-2)/7)*(along<12?1:Mathf.Pow(12/along,.9f))*(1-Mathf.SmoothStep(0,1,(along-42)/28))*Mathf.Exp(-off*off*1.1f);
                float candela=road*r*r*r/LampHeight;
                if(softBeam)candela*=Mathf.Min(1,LampFacingCap*LampHeight/Mathf.Max(r,.1f));
                // Soft low beam cutoff, kicked up a little toward the right kerb.
                float edge=-.35f+Mathf.SmoothStep(0,1,(side-1)/7)*1.7f;
                float below=1-Mathf.SmoothStep(0,1,(up-edge+.5f)/1.1f);
                float spill=420*(.68f/LampHeight)*Mathf.Exp(-side*side/900)*(1-Mathf.SmoothStep(0,1,(up-1)/9));
                candela=candela*below+spill*(1-below);
                values[j*size+i]=candela;
                if(candela>peak)peak=candela;
            }
            // What the whole cone gives, as a share of the peak.
            float sum=0,all=0;
            for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                float u=((i+.5f)/size*2-1)*t,v=((j+.5f)/size*2-1)*t,q=u*u+v*v;
                if(q>t*t)continue;
                float w=Mathf.Pow(1+q,-1.5f);sum+=values[j*size+i]*w;all+=w;
            }
            lampCookieMean=sum/all/peak;
            var pixels=new Color[size*size];
            for(int i=0;i<pixels.Length;i++){
                int x=i%size,y=i/size;
                float a=x==0||y==0||x==size-1||y==size-1?0:values[i]/peak;
                pixels[i]=new Color(a,a,a,1);
            }
            var map=new Texture2D(size,size,TextureFormat.RGBAHalf,false,true){name="Low beam",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            map.SetPixels(pixels);map.Apply(false,true);
            return map;
        }
        // Road illuminance of the brightest part of the beam, in lux of this game's night (its moon is 450).
        const float LampRoadLux=2300;

        internal void LampRelease(){
            if(!lampReady)return;
            lampReady=false;
            foreach(var batch in new[]{lampGlowHead,lampGlowTail,lampGlowBrake,lampGlowReverse,lampGlowAmber,lampPoolAhead,lampPoolTail,lampPoolBrake,lampPoolReverse})
                if(batch!=null&&batch.material)Destroy(batch.material);
            if(lampQuad)Destroy(lampQuad);
            if(lampGround)Destroy(lampGround);
            if(lampCookie)Destroy(lampCookie);
        }

        // ---- every frame ----
        internal void LampFrame(){
            if(!lampReady)return;
            if(Valley.Off(Valley.Sys.Light)||lampProbeCut==3){Darken();return;}
            try{
                long began=Stopwatch.GetTimestamp();
                DrawLamps();
                lampTicks+=Stopwatch.GetTimestamp()-began;lampFrames++;
            }catch(Exception e){
                Darken();
                Fault(Valley.Sys.Light,e);
            }
        }
        void Darken(){
            if(lampPlayerBeam?.light)lampPlayerBeam.light.enabled=false;
            foreach(var beam in lampBeams)if(beam?.light)beam.light.enabled=false;
        }
        void Lens(int slot,bool take,Color value){
            ref var lens_=ref lampLens[slot];
            if(!lens_.material)return;
            if(take){LitGlow.Set(lens_.material,value);lens_.held=true;}
            else if(lens_.held){LitGlow.Set(lens_.material,lens_.stock);lens_.held=false;}
        }
        void DrawLamps(){
            lampGlowHead.count=lampGlowTail.count=lampGlowBrake.count=lampGlowReverse.count=lampGlowAmber.count=0;
            lampPoolAhead.count=lampPoolTail.count=lampPoolBrake.count=lampPoolReverse.count=0;
            float night=Mathf.SmoothStep(0,1,(Valley.Night-.06f)/.5f);
            bool foul=Valley.Rain>.3f||Valley.Weather==3;
            lampAutoNight=Valley.Night>(lampAutoNight?.14f:.22f);
            bool wanted=lampMode==LampOn||(lampMode==LampAuto&&!walking&&(lampAutoNight||foul));
            lampHeadOn=wanted;lampTailOn=wanted;
            lampBrakeOn=!walking&&braking;
            lampReverseOn=!walking&&speed<-.18f;

            // Lens glow is in nits; by day the exposure is some eight times higher than at night.
            float lift=Mathf.Lerp(5,1,night);
            bool off=lampMode==LampOff;
            var head=new Color(1,.95f,.86f);var red=new Color(1,.012f,.004f);
            Color headGlow=wanted?head*(2600*lift):Color.black;
            Color tail=lampBrakeOn?red*(2600*lift):wanted?red*(520*lift):Color.black;
            Color back=lampReverseOn?head*(1700*lift):Color.black;
            bool dark=off||walking&&!wanted&&Valley.Night>.1f;
            bool takeHead=wanted||dark,takeTail=wanted||lampBrakeOn||dark;
            Lens(0,takeHead,headGlow);Lens(4,takeHead,headGlow);Lens(5,takeHead,headGlow*.35f);
            Lens(1,takeTail,wanted?red*(420*lift):Color.black);
            Lens(2,takeTail,tail);Lens(6,takeTail,tail);
            if(lampReverseOn){Lens(3,true,back);Lens(7,true,back);}

            var camera=lens;
            if(!camera)return;
            var pose=car.localToWorldMatrix;
            var rotation=car.rotation;
            var forward=rotation*Vector3.forward;
            float tailLevel=Mathf.Lerp(.25f,1,night);

            // The player's lamps.
            Vector3 front=touring?new Vector3(.677f,.610f,2.045f):new Vector3(.636f,.656f,2.27f);
            Vector3 rear=touring?new Vector3(.765f,.870f,-1.91f):new Vector3(.66f,.718f,-1.93f);
            Vector3 white=touring?new Vector3(.325f,.560f,-2.09f):new Vector3(.32f,.705f,-1.99f);
            var ahead=rotation;var behind=rotation*Quaternion.Euler(0,180,0);
            bool drawn=car.gameObject.activeInHierarchy;
            for(int s=-1;s<=1&&drawn;s+=2){
                if(lampHeadOn&&!Crash8LampBroken(s))lampGlowHead.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(front.x*s,front.y,front.z)),ahead,Vector3.one*.9f));
                var at=pose.MultiplyPoint3x4(new Vector3(rear.x*s,rear.y,rear.z));
                if(lampBrakeOn)lampGlowBrake.Add(Matrix4x4.TRS(at,behind,Vector3.one*.9f));
                else if(lampTailOn)lampGlowTail.Add(Matrix4x4.TRS(at,behind,Vector3.one*.9f));
                if(lampReverseOn)lampGlowReverse.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(white.x*s,white.y,white.z)),behind,Vector3.one));
                bool blink=(lampHazards||lampTurn==s)&&Mathf.Repeat((Valley.Time-lampBlinkFrom)*1.5f,1)<.55f;
                if(blink){
                    lampGlowAmber.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3((front.x+.14f)*s,front.y-.02f,front.z-.08f)),ahead*Quaternion.Euler(0,35*s,0),Vector3.one));
                    lampGlowAmber.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3((rear.x+.09f)*s,rear.y-.06f,rear.z)),behind*Quaternion.Euler(0,-35*s,0),Vector3.one));
                }
            }
            if(drawn&&night>.01f){
                var origin=car.position;
                bool deck=floor!=null;
                if(lampBrakeOn)LampPoolAt(lampPoolBrake,origin,forward,-2.05f,-7.6f,4.4f,1,deck,3);
                else if(lampTailOn)LampPoolAt(lampPoolTail,origin,forward,-2.05f,-6.2f,3.6f,1,deck,3);
                if(lampReverseOn)LampPoolAt(lampPoolReverse,origin,forward,-2.1f,-9.5f,4.6f,1,deck,4);
            }

            // Player headlight beam. It costs nothing by day: the light is simply off.
            var beam=lampPlayerBeam.light;
            bool shine=lampHeadOn&&Valley.Night>.02f&&drawn&&(lampProbeCut<2||lampProbeCut==4);
            beam.enabled=shine;
            if(shine)beam.intensity=LampLight(LampRoadLux*lampBeamCandela)*Mathf.Lerp(.35f,1,night)*Crash8BeamShare;

            lampGlare=shine;
            TrafficLamps(night,foul,camera);
            Ride14Hazards();

            float level=Mathf.Max(night,foul?.45f:0);
            var lampTint=new Color(1,.93f,.8f);
            lampGlowHead.material.SetColor("_Tint",lampTint*(4.8f*Mathf.Max(level,.2f)));
            lampGlowTail.material.SetColor("_Tint",new Color(1,.035f,.012f)*(2.4f*tailLevel));
            lampGlowBrake.material.SetColor("_Tint",new Color(1,.05f,.015f)*(6.5f*Mathf.Lerp(.35f,1,night)));
            lampGlowReverse.material.SetColor("_Tint",lampTint*(2.2f*Mathf.Lerp(.3f,1,night)));
            lampGlowAmber.material.SetColor("_Tint",new Color(1,.42f,.01f)*(5*Mathf.Lerp(.45f,1,night)));
            lampPoolAhead.material.SetColor("_Tint",new Color(1,.86f,.62f)*(6.5f*night));
            lampPoolTail.material.SetColor("_Tint",new Color(1,.05f,.025f)*(3.5f*night));
            lampPoolBrake.material.SetColor("_Tint",new Color(1,.05f,.025f)*(8*night));
            lampPoolReverse.material.SetColor("_Tint",new Color(.9f,.92f,1)*(3.5f*night));
            lampPoolsDrawn=lampPoolAhead.count+lampPoolTail.count+lampPoolBrake.count+lampPoolReverse.count;

            lampGlowHead.Draw(lampQuad,camera);lampGlowTail.Draw(lampQuad,camera);lampGlowBrake.Draw(lampQuad,camera);
            lampGlowReverse.Draw(lampQuad,camera);lampGlowAmber.Draw(lampQuad,camera);
            if(night>.01f){
                lampPoolAhead.Draw(lampGround,camera);lampPoolTail.Draw(lampGround,camera);
                lampPoolBrake.Draw(lampGround,camera);lampPoolReverse.Draw(lampGround,camera);
            }
        }
        // A pool from 'from' to 'to' metres along the car, laid on the road in short slices that follow the ground.
        // On a bridge the ground height is wrong, so the car's own slope is used.
        void LampPoolAt(LampBatch batch,Vector3 origin,Vector3 forward,float from,float to,float width,float strength,bool deck,int slices){
            var flat=new Vector3(forward.x,0,forward.z).normalized;
            float slope=forward.y;
            Vector3 Point(float metres){
                var p=origin+flat*metres;
                p.y=deck?origin.y+slope*metres:data.Height(new Vector2(p.x,-p.z));
                p.y+=.05f;
                return p;
            }
            var last=Point(from);
            var right=new Vector3(flat.z,0,-flat.x)*width;
            for(int i=0;i<slices;i++){
                float v0=(float)i/slices,v1=(float)(i+1)/slices;
                var next=Point(Mathf.Lerp(from,to,v1));
                var along=next-last;
                var mid=(next+last)*.5f;
                float shade=strength;
                if(lampGlare&&batch.shared){
                    // The pool multiplies the road's light: on road the player's beam already lights it must stay faint.
                    var rel=mid-car.position;var nose=car.forward;
                    float reachAlong=rel.x*nose.x+rel.z*nose.z,reachAcross=Mathf.Abs(rel.x*nose.z-rel.z*nose.x);
                    float inBeam=Mathf.Clamp01((reachAlong+10)/5)*(1-Mathf.Clamp01((reachAlong-30)/18))*(1-Mathf.Clamp01((reachAcross-3-reachAlong*.2f)/3));
                    shade*=1-.88f*inBeam;
                }
                batch.Add(new Matrix4x4(new Vector4(right.x,0,right.z,0),new Vector4(v0,v1,shade,0),
                    new Vector4(along.x,along.y,along.z,0),new Vector4(mid.x,mid.y,mid.z,1)));
                last=next;
            }
        }
        void TrafficLamps(float night,bool foul,Camera camera){
            lampTrafficDrawn=0;lampCulled=0;lampRealLights=lampPlayerBeam.light.enabled?1:0;
            float level=Mathf.Max(night,foul?.45f:0);
            var cars=town.passing;
            var eye=camera.transform.position;
            if(level>.01f){
                for(int i=0;i<cars.Count;i++){
                    var item=cars[i];
                    int type=Mathf.Clamp(item.type,0,lampFleetHead.Length-1);
                    var pose=item.pose;
                    Vector3 pos=pose.GetColumn(3);
                    float d2=(pos-eye).sqrMagnitude;
                    if(d2>420*420||!Valley.Visible(pos,18)){lampCulled++;continue;}
                    lampTrafficDrawn++;
                    Vector3 forward=pose.GetColumn(2);
                    var rotation=pose.rotation;
                    var back=rotation*Quaternion.Euler(0,180,0);
                    var h=lampFleetHead[type];var t=lampFleetTail[type];
                    if(item.own){h=town.model14.head;t=town.model14.tail;}
                    for(int s=-1;s<=1;s+=2){
                        lampGlowHead.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(h.x*s,h.y,h.z)),rotation,Vector3.one));
                        var rear=Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(t.x*s,t.y,t.z)),back,Vector3.one);
                        if(item.braking)lampGlowBrake.Add(rear);else lampGlowTail.Add(rear);
                    }
                    if(night>.01f&&d2<170*170){
                        // Far pools need fewer slices, and a low quality setting fewer still.
                        bool close=d2<60*60&&Valley.Quality>.6f;
                        var deck=data.spans.At(new Vector2(pos.x,-pos.z));
                        bool upper=deck!=null&&pos.y>data.Height(new Vector2(pos.x,-pos.z))+1;
                        float own=1;
                        for(int k=0;k<lampBeams.Length;k++)if(i<Valley.CarCount&&lampBeams[k].car==Valley.Cars[i].id)own=1-.85f*lampBeams[k].weight;
                        LampPoolAt(lampPoolAhead,pos,forward,h.z+.2f,h.z+17,6.2f,own,upper,close?6:3);
                        LampPoolAt(item.braking?lampPoolBrake:lampPoolTail,pos,forward,t.z+.1f,t.z-(item.braking?5.4f:4.2f),item.braking?4:3.2f,1,upper,close?3:2);
                    }
                }
            }
            OncomingBeams(night,camera);
        }
        // With -lampOncoming, real light for the nearest car coming toward the player. A slot only changes car once it has faded out.
        void OncomingBeams(float night,Camera camera){
            var cars=town.passing;
            var eye=walking?camera.transform.position:car.position;
            var look=walking?camera.transform.forward:car.forward;
            look.y=0;look.Normalize();
            // The first thing to go when the frame governor lowers the quality.
            int live=lampOncoming&&Valley.Quality>.8f?lampBeams.Length:0;
            float step=Valley.Dt*1.8f;
            // passing and Valley.Cars are filled from the same list in the same order: the latter gives stable ids.
            int n=Mathf.Min(cars.Count,Valley.CarCount);
            int Score(int skipA,int skipB){
                int best=-1;float nearest=48*48;
                for(int i=0;i<n;i++){
                    int id=Valley.Cars[i].id;
                    if(id==skipA||id==skipB)continue;
                    if(!Oncoming(i,eye,look,out float d2)||d2>=nearest)continue;
                    nearest=d2;best=i;
                }
                return best;
            }
            int first=night>.05f?Score(int.MinValue,int.MinValue):-1;
            int second=first>=0&&live>1?Score(Valley.Cars[first].id,int.MinValue):-1;
            int idA=first>=0?Valley.Cars[first].id:-1,idB=second>=0?Valley.Cars[second].id:-1;
            for(int k=0;k<lampBeams.Length;k++){
                var beam=lampBeams[k];
                bool keep=beam.car>=0&&(beam.car==idA||beam.car==idB)&&k<live;
                if(!keep&&beam.weight<=0){
                    int other=lampBeams.Length>1?lampBeams[1-k].car:-1;
                    beam.car=k<live?idA>=0&&idA!=other?idA:idB>=0&&idB!=other?idB:-1:-1;
                    keep=beam.car>=0;
                }
                beam.weight=Mathf.MoveTowards(beam.weight,keep?1:0,step);
                int at=-1;
                for(int i=0;i<n&&beam.car>=0;i++)if(Valley.Cars[i].id==beam.car){at=i;break;}
                if(at<0){beam.weight=0;beam.car=-1;}
                bool on=at>=0&&beam.weight>0&&night>.05f&&lampProbeCut==0;
                beam.light.enabled=on;
                if(!on)continue;
                var pose=cars[at].pose;
                var h=lampFleetHead[Mathf.Clamp(cars[at].type,0,lampFleetHead.Length-1)];
                beam.light.transform.SetPositionAndRotation(pose.MultiplyPoint3x4(new Vector3(0,LampHeight,h.z+.1f)),pose.rotation*Quaternion.Euler(LampPitch,0,0));
                beam.light.intensity=LampLight(LampRoadLux*lampBeamCandela)*.35f*night*beam.weight;
                lampRealLights++;
            }
            if(lampProbeCut!=4)return;
            // Worst case for the frame budget: every slot lit, a few car lengths ahead, facing the player.
            lampRealLights=lampPlayerBeam.light.enabled?1:0;   // on top of the player's own
            for(int k=0;k<lampBeams.Length;k++){
                var at=car.TransformPoint(new Vector3(k==0?-3.2f:-6.4f,LampHeight,k==0?16:27));
                lampBeams[k].light.enabled=true;
                lampBeams[k].light.transform.SetPositionAndRotation(at,car.rotation*Quaternion.Euler(LampPitch,180,0));
                lampBeams[k].light.intensity=LampLight(LampRoadLux*lampBeamCandela)*.35f;
                lampRealLights++;
            }
        }
        bool Oncoming(int i,Vector3 eye,Vector3 look,out float d2){
            var rel=Valley.Cars[i].pos-eye;
            d2=rel.x*rel.x+rel.z*rel.z;
            return Vector3.Dot(rel,look)>2&&Vector3.Dot(Valley.Cars[i].forward,look)<-.5f;
        }

        partial void LightHud(){
            if(!lampReady||walking)return;
            float x=W-144,y=H-168;
            if(lampHeadOn)Right(lampMode==LampAuto?"LIGHTS  AUTO":"LIGHTS  ON",x+15,y,100,13,10,Mint,bold);
            else if(lampMode==LampOff)Right("LIGHTS  OFF",x+15,y,100,13,10,Muted,bold);
            bool blink=Mathf.Repeat((Valley.Time-lampBlinkFrom)*1.5f,1)<.55f;
            if(blink&&(lampTurn<0||lampHazards))Text("<",x-4,y-6,24,24,22,Gold,bold);
            if(blink&&(lampTurn>0||lampHazards))Text(">",x+14,y-6,24,24,22,Gold,bold);
        }
    }
}
