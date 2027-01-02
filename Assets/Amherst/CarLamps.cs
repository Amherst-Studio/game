using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst {
    // Runs after Homecoming.Update: by then the car is posed, the game has written its own lamp colours and
    // the camera is final. Everything the lamps show is set here, also while a menu is up.
    sealed class CarLampDriver:MonoBehaviour {
        public Homecoming game;
        void LateUpdate(){if(game)game.LampFrame();}
    }

    // The driven car has a native headlight beam and rear spill. Other vehicles use emissive lenses.
    public sealed partial class Homecoming {
        const int LampAuto=0,LampOn=1,LampOff=2;
        const int LampLensCap=384;
        static readonly string[] lampModeNames={"Headlights: auto","Headlights: on","Headlights: off"};
        static readonly Color lampWhite=new Color(1,.95f,.86f),lampRed=new Color(1,.012f,.004f),lampAmber=new Color(1,.28f,.012f);
        static readonly Vector3 lampHeadSize=new Vector3(.20f,.078f,.032f),lampTailSize=new Vector3(.19f,.070f,.032f);
        static readonly Vector3 lampReverseSize=new Vector3(.095f,.047f,.025f),lampTurnSize=new Vector3(.087f,.048f,.028f);

        // Lamp centres per fleet body, from its model: half spread, height, along.
        static Vector3[] lampFleetHead=>Cars18.Heads;
        static Vector3[] lampFleetTail=>Cars18.Tails;

        // A lamp lens of one of the player's cars: the material the game already uses, and its stock glow.
        struct LampLensState {public Material material;public Color stock;public bool held;}

        bool lampReady,lampFailed,lampHazards;
        int lampMode,lampTurn,lampFixtureCount;
        bool lampTurnArmed,lampHeadOn,lampAutoNight,lampTailOn,lampBrakeOn,lampReverseOn;
        float lampBlinkFrom,lampBeamIntensity,lampRearIntensity;
        GameObject lampRig;
        Light lampPlayerBeam,lampPlayerRear;
        Mesh lampFixtureMesh;
        Shown18 lampFixtures;
        Material lampHeadLens,lampHighLens,lampTailLens,lampBrakeLens,lampReverseLens,lampSignalLens;
        // 0 GT head, 1 GT running strip, 2 GT tail, 3 GT reverse, 4 coupe lens, 5 coupe strip, 6 coupe tail, 7 coupe reverse.
        readonly LampLensState[] lampLens=new LampLensState[8];

        // The first LightTick freezes the last requested nits, including any earlier wheel pose.
        // A lens without a request restores black without changing its template at creation.
        void StockLens(int slot,Material material,Color? nits=null){
            if(!lampReady)lampLens[slot]=new LampLensState{material=material,stock=nits??Color.black};
            if(nits.HasValue)LitGlow.Set(material,nits.Value);
        }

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

        bool BuildLamps(){
            var prefab=Resources.Load<GameObject>("TownLight/CarHeadlight");
            var template=Resources.Load<Material>("TownSurface");
            if(!prefab||!template){
                Debug.LogError("AMHERST lamps: CarHeadlight prefab or TownSurface material missing");
                return false;
            }
            lampRig=Instantiate(prefab,car,false);
            var rear=lampRig.transform.Find("Rear spill");
            lampPlayerBeam=lampRig.GetComponent<Light>();
            lampPlayerRear=rear?rear.GetComponent<Light>():null;
            if(!lampPlayerBeam||!lampPlayerBeam.cookie||!lampPlayerRear){
                Debug.LogError("AMHERST lamps: CarHeadlight requires a front light with a cookie and a Rear spill light");
                Destroy(lampRig);
                return false;
            }
            lampPlayerBeam.TownLight();
            lampPlayerRear.TownLight();
            lampBeamIntensity=lampPlayerBeam.intensity;
            lampRearIntensity=lampPlayerRear.intensity;
            Darken();

            // Small opaque lenses share one mesh. Shown18 pools their MeshRenderers.
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
            primitive.SetActive(false);
            lampFixtureMesh=primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);
            lampFixtures=Shown18.New("Vehicle lamp lenses",transform);
            Material Fixture(string name,Color color){
                var material=new Material(template){name=name};
                material.SetColor("_BaseColor",color*.35f);
                material.SetFloat("_Smoothness",.72f);
                return material;
            }
            lampHeadLens=Fixture("Headlamp lens",lampWhite);
            lampHighLens=Fixture("High beam lens",lampWhite);
            lampTailLens=Fixture("Tail lamp lens",lampRed);
            lampBrakeLens=Fixture("Brake lamp lens",lampRed);
            lampReverseLens=Fixture("Reverse lamp lens",lampWhite);
            lampSignalLens=Fixture("Indicator lens",lampAmber);

            gameObject.AddComponent<CarLampDriver>().game=this;
            lampReady=true;
            int lenses=0;
            foreach(var l in lampLens)if(l.material)lenses++;
            Debug.Log($"AMHERST light ready: player lenses {lenses}, fleet lamp shapes {lampFleetHead.Length}, native front and rear spots");
            return true;
        }

        void LampRelease(){
            lampReady=false;
            if(lampRig)Destroy(lampRig);
            if(lampFixtures)Destroy(lampFixtures.gameObject);
            Destroy(lampHeadLens);
            Destroy(lampHighLens);
            Destroy(lampTailLens);
            Destroy(lampBrakeLens);
            Destroy(lampReverseLens);
            Destroy(lampSignalLens);
        }

        internal void LampFrame(){
            if(!lampReady)return;
            if(Valley.Failed("light")){Darken();return;}
            try{
                DrawLamps();
            }catch(Exception e){
                Darken();
                Fault(Valley.Sys.Light,e);
            }
        }
        void Darken(){
            if(lampPlayerBeam)lampPlayerBeam.enabled=false;
            if(lampPlayerRear)lampPlayerRear.enabled=false;
        }
        void Lens(int slot,bool take,Color value){
            ref var lens_=ref lampLens[slot];
            if(!lens_.material)return;
            if(take){LitGlow.Set(lens_.material,value);lens_.held=true;}
            else if(lens_.held){LitGlow.Set(lens_.material,lens_.stock);lens_.held=false;}
        }
        void LampFixture(in Matrix4x4 pose,Quaternion facing,Vector3 at,Vector3 size,Material material){
            if(lampFixtureCount>=LampLensCap)return;
            lampFixtureCount++;
            // Place the face just above the body so the lens is depth-tested against the car.
            var position=pose.MultiplyPoint3x4(at)+facing*new Vector3(0,0,size.z*.5f);
            lampFixtures.Put(lampFixtureMesh,material,Matrix4x4.TRS(position,facing,size),shadows:ShadowCastingMode.Off);
        }
        void LampHeadFixture(in Matrix4x4 pose,Quaternion facing,Vector3 at,Material material){
#if AMHERST_TESTS
            if(glare173Subtract)return;
#endif
            LampFixture(pose,facing,at,lampHeadSize,material);
        }
        void LampSignals(in Matrix4x4 pose,Vector3 front,Vector3 rear,int side){
            var ahead=pose.rotation;
            LampFixture(pose,ahead*Quaternion.Euler(0,35*side,0),
                new Vector3(front.x*side,front.y,front.z),lampTurnSize,lampSignalLens);
            LampFixture(pose,ahead*Quaternion.Euler(0,180-35*side,0),
                new Vector3(rear.x*side,rear.y,rear.z),lampTurnSize,lampSignalLens);
        }
        void DrawLamps(){
            lampFixtureCount=0;
            float night=Mathf.SmoothStep(0,1,(Valley.Night-.06f)/.5f);
            bool foul=Valley.Rain>.3f||Valley.Weather==3;
            lampAutoNight=Valley.Night>(lampAutoNight?.14f:.22f);
            bool wanted=lampMode==LampOn||(lampMode==LampAuto&&!walking&&(lampAutoNight||foul));
            if(Wreck31Current is Wreck31Damage damage&&damage.Dead)wanted=Wreck31Flicker(damage);
            lampHeadOn=wanted;lampTailOn=wanted;
            lampBrakeOn=!walking&&braking;
            lampReverseOn=!walking&&speed<-.18f;

            // Lens glow is in nits. Brighter lens emission keeps signals legible in daylight.
            float lift=Mathf.Lerp(5,1,night),level=Mathf.Max(night,foul?.45f:0);
            LitGlow.Set(lampHeadLens,lampWhite*(2600*lift));
            LitGlow.Set(lampHighLens,lampWhite*(4200*lift));
            LitGlow.Set(lampTailLens,lampRed*(520*lift));
            LitGlow.Set(lampBrakeLens,lampRed*(2600*lift));
            LitGlow.Set(lampReverseLens,lampWhite*(1700*lift));
            LitGlow.Set(lampSignalLens,lampAmber*(2400*lift));

            Color headGlow=wanted?lampWhite*(2600*lift):Color.black;
            Color tail=lampBrakeOn?lampRed*(2600*lift):wanted?lampRed*(520*lift):Color.black;
            Color back=lampReverseOn?lampWhite*(1700*lift):Color.black;
            bool dark=lampMode==LampOff||walking&&!wanted&&Valley.Night>.1f;
            bool takeHead=wanted||dark,takeTail=wanted||lampBrakeOn||dark;
            Lens(0,takeHead,headGlow);Lens(4,takeHead,headGlow);Lens(5,takeHead,headGlow*.35f);
            Lens(1,takeTail,wanted?lampRed*(420*lift):Color.black);
            Lens(2,takeTail,tail);Lens(6,takeTail,tail);
            Lens(3,lampReverseOn,back);Lens(7,lampReverseOn,back);

            bool drawn=car.gameObject.activeInHierarchy;
            if(drawn)PlayerLampFixtures();

            bool shine=drawn&&lampHeadOn&&Valley.Night>.02f;
            lampPlayerBeam.enabled=shine;
            if(shine)lampPlayerBeam.intensity=lampBeamIntensity*Mathf.Lerp(.35f,1,night)*Crash8BeamShare*ServiceBeam();

            bool rearSpill=drawn&&(lampReverseOn||lampBrakeOn||lampTailOn)&&night>.01f;
            lampPlayerRear.enabled=rearSpill;
            if(rearSpill){
                lampPlayerRear.color=lampReverseOn?lampWhite:lampRed;
                lampPlayerRear.intensity=lampRearIntensity*night*(lampReverseOn?1.35f:lampBrakeOn?1:.25f);
            }

            if(coop16On)Coop29Lamps();
            Ride14Hazards();
            SpecialReverse79();
            if(lens)TrafficLamps(level,lens);

            // Keep the existing traffic lens budget independent of wreck hazards.
            lampFixtureCount=0;
            CrashHazardLamps();
        }
        void CrashHazardLamps(){
            if(!ready||!crash8Built||Valley.Headless||Mathf.Repeat(Valley.Time*1.5f,1)>.55f)return;
            foreach(var wreck in crash8Cars){
                if(wreck==null||!wreck.active||wreck.parked||!(wreck.waiting||wreck.wreck))continue;
                var pose=wreck.go.transform.localToWorldMatrix;
                var front=lampFleetHead[wreck.type]+new Vector3(.12f,0,-.02f);
                var rear=lampFleetTail[wreck.type]+new Vector3(.08f,-.05f,-.03f);
                LampSignals(pose,front,rear,-1);
                LampSignals(pose,front,rear,1);
            }
        }
        void PlayerLampFixtures(){
            var pose=car.localToWorldMatrix;
            var ahead=car.rotation;
            var behind=ahead*Quaternion.Euler(0,180,0);
            bool fleet=Taken18;
            var front=fleet?lampFleetHead[DrivenShape56]:
                touring?new Vector3(.677f,.610f,2.045f):new Vector3(.636f,.656f,2.27f);
            var rear=fleet?lampFleetTail[DrivenShape56]:
                touring?new Vector3(.765f,.870f,-1.91f):new Vector3(.66f,.718f,-1.93f);
            bool blink=Mathf.Repeat((Valley.Time-lampBlinkFrom)*1.5f,1)<.55f;
            for(int side=-1;side<=1;side+=2){
                // The two bespoke bodies already have dedicated head, tail and reverse meshes.
                if(fleet){
                    if(lampHeadOn&&!Crash8LampBroken(side))
                        LampHeadFixture(pose,ahead,new Vector3(front.x*side,front.y,front.z),lampHeadLens);
                    if(lampTailOn||lampBrakeOn)
                        LampFixture(pose,behind,new Vector3(rear.x*side,rear.y,rear.z),lampTailSize,lampBrakeOn?lampBrakeLens:lampTailLens);
                }
                if(blink&&(lampHazards||lampTurn==side))
                    LampSignals(pose,front+new Vector3(.14f,-.02f,-.08f),rear+new Vector3(.09f,-.06f,0),side);
            }
            if(fleet&&lampReverseOn)Reverse79(pose,rear);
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
                var pose=Matrix4x4.TRS(g.at,q,Vector3.one);
                var back=q*Quaternion.Euler(0,180,0);
                var rear=(g.flags&F16Braking)!=0?lampBrakeLens:(bits&1)!=0?lampTailLens:null;
                bool blink=Mathf.Repeat(Valley.Time*1.5f,1)<.55f;
                for(int side=-1;side<=1;side+=2){
                    if((bits&1)!=0)
                        LampHeadFixture(pose,q,new Vector3(side*h.x,h.y,h.z),(bits&2)!=0?lampHighLens:lampHeadLens);
                    if(rear)
                        LampFixture(pose,back,new Vector3(side*t.x,t.y,t.z),lampTailSize,rear);
                    if(blink&&(bits&(side<0?4:8))!=0)
                        LampSignals(pose,h+Vector3.right*.12f,t+Vector3.right*.10f,side);
                }
            }
        }
        void Reverse79(in Matrix4x4 pose,Vector3 tail){
            Vector3 at=pose.GetColumn(3);
            if(Valley.CamDistance2(at)>150*150||!Valley.Visible(at,8))return;
            var rear=pose.rotation*Quaternion.Euler(0,180,0);
            for(int side=-1;side<=1;side+=2)
                LampFixture(pose,rear,new Vector3((tail.x-.12f)*side,tail.y-.08f,tail.z-.04f),lampReverseSize,lampReverseLens);
        }
        // Buses and race cars draw outside the street fleet.
        void SpecialReverse79(){
            for(int i=0;i<traffic.Count&&!hiddenTraffic;i++){
                var c=traffic[i];
                if(!c.backing79||c.crash8!=0)continue;
                if(c.duty22==Duty22.Bus&&draw22!=null&&draw22.layers>0)
                    Reverse79(c.routePose22,new Vector3(1.03f,.95f,-5.67f));
                else if(!c.ride14&&mannersLive22&&c.manners22.Special&&vehicles22!=null){
                    var tail=lampFleetTail[c.type];
                    if(c.manners22.job==Job22.Tractor)tail.z=-2.49f;
                    Reverse79(c.pose22,tail);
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
                Reverse79(pose,lampFleetTail[shape]);
            }
        }
#if AMHERST_TESTS
        int lampTrafficDrawn;
#endif
        void TrafficLamps(float level,Camera camera){
#if AMHERST_TESTS
            lampTrafficDrawn=0;
#endif
            var cars=town.passing;
            var eye=camera.transform.position;
            for(int i=0;i<cars.Count&&lampFixtureCount<LampLensCap;i++){
                var item=cars[i];
                if(level<=.01f&&!item.reverse79)continue;
                if(item.paint>=11004&&item.paint<12000)continue;   // guests have their own network lamp state
                var pose=item.pose;
                if(Taken18&&(pose.GetPosition()-car.position).sqrMagnitude<.01f)continue;
                int type=Mathf.Clamp(item.type,0,lampFleetHead.Length-1);
                if(item.own&&town.model14==null)continue;
                var h=item.own?town.model14.head:lampFleetHead[type];
                var t=item.own?town.model14.tail:lampFleetTail[type];
                pose.m13+=item.lift;
                if(item.reverse79)Reverse79(pose,t);
                if(level<=.01f)continue;
                Vector3 pos=pose.GetColumn(3);
                if((pos-eye).sqrMagnitude>420*420||!Valley.Visible(pos,18))continue;
                if(Wreck31Finish(pos) is Wreck31Damage wreck&&wreck.Dead&&!Wreck31Flicker(wreck))continue;
#if AMHERST_TESTS
                lampTrafficDrawn++;
#endif
                var rotation=pose.rotation;
                var back=rotation*Quaternion.Euler(0,180,0);
                var rear=item.braking?lampBrakeLens:lampTailLens;
                for(int side=-1;side<=1;side+=2){
                    LampHeadFixture(pose,rotation,new Vector3(h.x*side,h.y,h.z),lampHeadLens);
                    LampFixture(pose,back,new Vector3(t.x*side,t.y,t.z),lampTailSize,rear);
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
