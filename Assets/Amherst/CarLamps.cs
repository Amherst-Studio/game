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
    // indicator glows, and lamps with road pools on every moving car.
    public sealed partial class Homecoming {
        const int LampAuto=0,LampOn=1,LampOff=2;
        const int LampGlowCap=256,LampPoolCap=512;
        const float Glare173Radius=.31f;
        static readonly string[] lampModeNames={"Headlights: auto","Headlights: on","Headlights: off"};

        // Lamp centres per fleet body, from its model: half spread, height, along.
        static Vector3[] lampFleetHead=>Cars18.Heads;
        static Vector3[] lampFleetTail=>Cars18.Tails;

        sealed class LampBatch {
            readonly EffectCards cards;
            readonly float size;
            public Color tint;
            public readonly Matrix4x4[] poses;
            public bool shared;   // traffic pools, which give way to the player's beam
            public int count;
            public LampBatch(int cap,float size,Material source,EffectCards.Shape shape){
                poses=new Matrix4x4[cap];this.size=size;
                cards=new EffectCards(source,shape);
            }
            public void Release()=>cards.Release();
            public void Add(in Matrix4x4 pose){if(count<poses.Length)poses[count++]=pose;}
            public void Draw(Camera camera){
                if(count==0)return;
                cards.Begin(camera);
                for(int i=0;i<count;i++){
                    if(size>0)cards.Car(poses[i],size,tint);
                    else cards.Slice(poses[i],tint);
                }
                cards.Draw(camera);
            }
        }
        // A lamp lens of one of the player's cars: the material the game already uses, and its stock glow.
        struct LampLensState {public Material material;public Color stock;public bool held;}

        bool lampReady,lampFailed,lampHazards,lampGlare;
        int lampMode,lampTurn;
        bool lampTurnArmed,lampHeadOn,lampAutoNight,lampTailOn,lampBrakeOn,lampReverseOn;
        float lampBlinkFrom,lampBeamCandela,lampCookieMean=1;
        int lampTrafficDrawn,lampPoolsDrawn,lampCulled;
        long lampTicks;
        int lampFrames;
        Texture2D lampCookie;
        Light lampPlayerBeam;
        LampBatch lampGlowHead,lampGlowTail,lampGlowBrake,lampGlowReverse,lampGlowAmber,lampPoolAhead,lampPoolTail,lampPoolBrake,lampPoolReverse;
        // 0 GT head, 1 GT running strip, 2 GT tail, 3 GT reverse, 4 coupe lens, 5 coupe strip, 6 coupe tail, 7 coupe reverse.
        readonly LampLensState[] lampLens=new LampLensState[8];

        partial void LightTick(float dt){
            if(!lampReady){
                if(lampFailed)return;
                lampFailed=true;
                if(!BuildLamps())return;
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
        }

        // ---- build ----
        bool BuildLamps(){
            var glow=Resources.Load<Material>("Fx/CarLampGlow");var pool=Resources.Load<Shader>("Fx/RoadMultiply");
            if(!glow||!pool||!glow.shader.isSupported||!pool.isSupported){
                Debug.LogError("AMHERST lamps: CarLampGlow material or RoadMultiply shader missing or unsupported");return false;
            }
            LampBatch Glow(int cap,float size)=>new LampBatch(cap,size,new Material(glow){enableInstancing=true},EffectCards.Shape.Lamp);
            LampBatch Pool(int cap,int shape)=>new LampBatch(cap,0,new Material(pool),shape==0?EffectCards.Shape.Beam:EffectCards.Shape.Tail);
            lampGlowHead=new LampBatch(LampGlowCap,Glare173Radius,new Material(glow),EffectCards.Shape.Head);
            lampGlowTail=Glow(LampGlowCap,.30f);lampGlowBrake=Glow(LampGlowCap,.44f);
            lampGlowReverse=Glow(LampGlowCap,.19f);lampGlowAmber=Glow(24,.32f);
            lampPoolAhead=Pool(LampPoolCap,0);lampPoolAhead.shared=true;lampPoolTail=Pool(LampPoolCap,1);lampPoolBrake=Pool(LampPoolCap,1);lampPoolReverse=Pool(LampPoolCap,1);
            // A lamp at bumper height needs r/h times more light on whatever faces it than on the road: mailboxes,
            // posts and banks burnt out. Raised and capped, the road gets the same light and they get a few times less.
            lampCookie=LowBeamCookie(out lampBeamCandela);
            lampPlayerBeam=MakeBeam("Player headlights",car,new Vector3(0,LampHeight,2.3f),60);
            void Lens(int slot,System.Collections.Generic.Dictionary<int,Material> from,int key){
                if(from.TryGetValue(key,out var m)&&m)lampLens[slot]=new LampLensState{material=m,stock=LitGlow.Get(m)};
            }
            Lens(0,finish,14);Lens(2,finish,13);
            if(running)lampLens[1]=new LampLensState{material=running,stock=LitGlow.Get(running)};
            if(reverse)lampLens[3]=new LampLensState{material=reverse,stock=Color.black};
            Lens(4,coachwork,4);Lens(5,coachwork,5);Lens(6,coachwork,20);Lens(7,coachwork,21);
            var host=gameObject.AddComponent<CarLampDriver>();host.game=this;
            lampReady=true;
            int lenses=0;
            foreach(var l in lampLens)if(l.material)lenses++;
            Debug.Log($"AMHERST light ready: player lenses {lenses}, fleet lamp shapes {lampFleetHead.Length}, player beam 1, cookie {lampCookie.width}px peak {lampBeamCandela:F0} cd");
            return true;
        }
        const float LampPitch=6,LampCone=84,LampFacingCap=3;   // at 6 people and animals in the beam burned out to white
        const float LampHeight=2.6f;
        Light MakeBeam(string name,Transform parent,Vector3 local,float range){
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
            return light;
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
                // Beyond the reach of the peak the same ray keeps lighting farther road. From 42 m up to the cutoff the beam
                // stays the same: it ended there before, and every wall showed a black stripe with a bright wedge above it.
                float meets=dir.y<-.001f?Mathf.Min(LampHeight/-dir.y,42):42;
                float along=flat.y*meets,across=flat.x*meets;
                float wide=2.4f+along*.17f;
                float off=(across-.4f)/wide;
                float road=Mathf.SmoothStep(0,1,(along-2)/7)*(along<12?1:Mathf.Pow(12/along,.9f))*Mathf.Exp(-off*off*1.1f);
                float candela=road*r*r*r/LampHeight;
                candela*=Mathf.Min(1,LampFacingCap*LampHeight/Mathf.Max(r,.1f));
                // Soft low beam cutoff, kicked up a little toward the right kerb.
                float edge=-.35f+Mathf.SmoothStep(0,1,(side-1)/7)*1.7f;
                float below=1-Mathf.SmoothStep(0,1,(up-edge+.5f)/1.1f);
                float spill=420*(.68f/LampHeight)*Mathf.Exp(-side*side/900)*(1-Mathf.SmoothStep(0,1,(up-1)/9));
                candela=Mathf.Max(candela*below,spill);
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
                batch?.Release();
            if(lampCookie)Destroy(lampCookie);
        }

        // ---- every frame ----
        internal void LampFrame(){
            if(!lampReady)return;
            if(Valley.Failed("light")){Darken();return;}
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
            if(lampPlayerBeam)lampPlayerBeam.enabled=false;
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
            if(Wreck31Current is Wreck31Damage damage&&damage.Dead)wanted=Wreck31Flicker(damage);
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
            // A street car: its own lamps. After dark TrafficLamps lights it with the others.
            bool street=Taken18&&!walking,lit=street&&Mathf.Max(night,foul?.45f:0)>.01f;
            if(street){front=lampFleetHead[DrivenShape56];rear=lampFleetTail[DrivenShape56];white=rear-new Vector3(.12f,.08f,0);}
            var ahead=rotation;var behind=rotation*Quaternion.Euler(0,180,0);
            bool drawn=car.gameObject.activeInHierarchy;
            for(int s=-1;s<=1&&drawn;s+=2){
                if(lampHeadOn&&!lit&&!Crash8LampBroken(s))lampGlowHead.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(front.x*s,front.y,front.z)),ahead,Vector3.one*.9f));
                var at=pose.MultiplyPoint3x4(new Vector3(rear.x*s,rear.y,rear.z));
                if(lit){}
                else if(lampBrakeOn)lampGlowBrake.Add(Matrix4x4.TRS(at,behind,Vector3.one*.9f));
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
            var beam=lampPlayerBeam;
            bool shine=lampHeadOn&&Valley.Night>.02f&&drawn;
            beam.enabled=shine;
            if(shine)beam.intensity=LampLight(LampRoadLux*lampBeamCandela)*Mathf.Lerp(.35f,1,night)*Crash8BeamShare;

            lampGlare=shine;
            if(coop16On)Coop29Lamps();
            TrafficLamps(night,foul,camera);
            SpecialReverse79(night);
            Ride14Hazards();

            float level=Mathf.Max(night,foul?.45f:0);
            var lampTint=new Color(1,.93f,.8f);
            lampGlowHead.tint=lampTint*(4.8f*Mathf.Max(level,.2f));
            lampGlowTail.tint=new Color(1,.035f,.012f)*(2.4f*tailLevel);
            lampGlowBrake.tint=new Color(1,.05f,.015f)*(6.5f*Mathf.Lerp(.35f,1,night));
            lampGlowReverse.tint=lampTint*(2.2f*Mathf.Lerp(.3f,1,night));
            lampGlowAmber.tint=new Color(1,.42f,.01f)*(5*Mathf.Lerp(.45f,1,night));
            lampPoolAhead.tint=new Color(1,.86f,.62f)*(6.5f*night);
            lampPoolTail.tint=new Color(1,.05f,.025f)*(3.5f*night);
            lampPoolBrake.tint=new Color(1,.05f,.025f)*(8*night);
            lampPoolReverse.tint=new Color(.9f,.92f,1)*(3.5f*night);
            lampPoolsDrawn=lampPoolAhead.count+lampPoolTail.count+lampPoolBrake.count+lampPoolReverse.count;

#if AMHERST_TESTS
            if(glare173Subtract)lampGlowHead.count=0;
#endif
            lampGlowHead.Draw(camera);lampGlowTail.Draw(camera);lampGlowBrake.Draw(camera);
            lampGlowReverse.Draw(camera);lampGlowAmber.Draw(camera);
            if(night>.01f){
                lampPoolAhead.Draw(camera);lampPoolTail.Draw(camera);
                lampPoolBrake.Draw(camera);lampPoolReverse.Draw(camera);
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
        void Coop29Lamps(){
            foreach(var g in coop16Guests){
                if(!g.here||!g.heard||(g.map-player).sqrMagnitude>300*300||
                    (g.flags&(F16Walking|F16Triumph|F16Riding))!=0&&!Coop29Phone(g)||g.pose.pose==Lake27BoatPose)continue;
                int bits=g.pose.lamps;
                bool fleet=(g.flags&F16Other)!=0||g.shape78>=0||Coop29Phone(g);
                var h=fleet?lampFleetHead[g.type]:new Vector3(.72f,.58f,2.09f);
                var t=fleet?lampFleetTail[g.type]:new Vector3(.72f,.66f,-2.04f);
                var q=Quaternion.Euler(g.pitch,g.yaw*Mathf.Rad2Deg,g.roll);
                var back=q*Quaternion.Euler(0,180,0);
                for(int side=-1;side<=1;side+=2){
                    var front=g.at+q*new Vector3(side*h.x,h.y,h.z);
                    var rear=g.at+q*new Vector3(side*t.x,t.y,t.z);
                    if((bits&1)!=0)lampGlowHead.Add(Matrix4x4.TRS(front,q,Vector3.one*((bits&2)!=0?1.3f:1)));
                    if((g.flags&F16Braking)!=0)lampGlowBrake.Add(Matrix4x4.TRS(rear,back,Vector3.one));
                    else if((bits&1)!=0)lampGlowTail.Add(Matrix4x4.TRS(rear,back,Vector3.one));
                    if((bits&(side<0?4:8))!=0&&Mathf.Repeat(Valley.Time*1.5f,1)<.55f){
                        lampGlowAmber.Add(Matrix4x4.TRS(front+q*Vector3.right*(side*.12f),q,Vector3.one));
                        lampGlowAmber.Add(Matrix4x4.TRS(rear+q*Vector3.right*(side*.1f),back,Vector3.one));
                    }
                }
                if((bits&1)!=0)LampPoolAt(lampPoolAhead,g.at,q*Vector3.forward,h.z+.2f,h.z+((bits&2)!=0?32:17),6.2f,1,false,4);
            }
        }
        void Reverse79(in Matrix4x4 pose,Vector3 tail,float night){
            Vector3 at=pose.GetColumn(3);
            if(Valley.CamDistance2(at)>150*150||!Valley.Visible(at,8))return;
            var rear=pose.rotation*Quaternion.Euler(0,180,0);
            for(int side=-1;side<=1;side+=2){
                var lens=pose.MultiplyPoint3x4(new Vector3((tail.x-.12f)*side,tail.y-.08f,tail.z-.04f));
                lampGlowReverse.Add(Matrix4x4.TRS(lens,rear,Vector3.one));
            }
            if(night>.01f&&Valley.CamDistance2(at)<70*70){
                var map=new Vector2(at.x,-at.z);
                bool deck=data.spans.At(map)!=null&&at.y>data.Height(map)+1;
                LampPoolAt(lampPoolReverse,at,pose.GetColumn(2),tail.z,tail.z-6,4.6f,1,deck,3);
            }
        }
        // Buses and race cars draw outside the street fleet.
        void SpecialReverse79(float night){
            for(int i=0;i<traffic.Count&&!hiddenTraffic;i++){
                var c=traffic[i];
                if(!c.backing79||c.crash8!=0)continue;
                if(c.duty22==Duty22.Bus&&draw22!=null&&draw22.layers>0)
                    Reverse79(c.routePose22,new Vector3(1.03f,.95f,-5.67f),night);
                else if(!c.ride14&&mannersLive22&&c.manners22.Special&&vehicles22!=null){
                    var tail=lampFleetTail[c.type];
                    if(c.manners22.job==Job22.Tractor)tail.z=-2.49f;
                    Reverse79(c.pose22,tail,night);
                }
            }
            var side=Side15Host.Market15Live;
            for(int m=6;m<Collide16Movers;m++){
                if(collide16Slot[m]!=0)continue;
                Vector2 map,forward;
                float pace;
                int shape;
                if(m>=9){
                    if(!Live23Rival(m-9,out map,out forward,out pace,out shape))continue;
                }else if(side==null||!side.Collide16Rival(m-6,out map,out forward,out pace,out shape))continue;
                if(pace>=0)continue;
                var pose=m>=9?live23.cars[m-9].root.localToWorldMatrix:
                    Matrix4x4.TRS(data.World(map,.02f),data.Orientation(map,Heading(forward)),Vector3.one);
                Reverse79(pose,lampFleetTail[shape],night);
            }
        }
        void TrafficLamps(float night,bool foul,Camera camera){
            lampTrafficDrawn=0;lampCulled=0;
            float level=Mathf.Max(night,foul?.45f:0);
            var cars=town.passing;
            var eye=camera.transform.position;
            for(int i=0;i<cars.Count;i++){
                var item=cars[i];
                if(level<=.01f&&!item.reverse79)continue;
                int type=Mathf.Clamp(item.type,0,lampFleetHead.Length-1);
                if(item.reverse79)Reverse79(item.pose,item.own?town.model14.tail:lampFleetTail[type],night);
                if(level>.01f){
                    if(item.paint>=11004&&item.paint<12000)continue;
                    var pose=item.pose;
                    var wreck=Wreck31Finish(pose.GetPosition());
                    if(wreck!=null&&wreck.Dead&&!Wreck31Flicker(wreck))continue;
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
                        if(!Deform124Dark(wreck,s))lampGlowHead.Add(Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(h.x*s,h.y,h.z)),rotation,Vector3.one));
                        var rear=Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(t.x*s,t.y,t.z)),back,Vector3.one);
                        if(item.braking)lampGlowBrake.Add(rear);else lampGlowTail.Add(rear);
                    }
                    if(night>.01f&&d2<170*170){
                        // Far pools need fewer slices, and a low quality setting fewer still.
                        bool close=d2<60*60&&Valley.Quality>.6f;
                        var deck=data.spans.At(new Vector2(pos.x,-pos.z));
                        bool upper=deck!=null&&pos.y>data.Height(new Vector2(pos.x,-pos.z))+1;
                        if(!Deform124Dark(wreck,-1)||!Deform124Dark(wreck,1))
                            LampPoolAt(lampPoolAhead,pos,forward,h.z+.2f,h.z+17,6.2f,1,upper,close?6:3);
                        LampPoolAt(item.braking?lampPoolBrake:lampPoolTail,pos,forward,t.z+.1f,t.z-(item.braking?5.4f:4.2f),item.braking?4:3.2f,1,upper,close?3:2);
                    }
                }
            }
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
