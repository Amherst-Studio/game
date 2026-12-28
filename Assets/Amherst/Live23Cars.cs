using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The six race cars as things in the world: shell, glass, four wheels, numbers, a driver's helmet, dust, mud, tracks
// and the engine. A car is where (along, across) on the circuit or a short curve of the paddock says, its wheels on the
// ground; it only ever drives from one place to another, never jumps.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Live23
        {
            enum Mode { Bay, Out, Slot, Run, Home, In }
            // Car index is the driver: 0 Danny .. 5 Otis.
            public sealed class Car
            {
                public int driver,body,shown,slot=-1;               // slot: index in Race23.Cars, -1 not in this race
                internal int mode;
                public float along,across,speed,slew,yaw,travel,delay;
                public float offAlong,offAcross;                    // what is left of the way to the race's own place
                internal Vector2 p0,p1,p2,p3;internal float t,long_;internal int part;internal bool back;
                public Vector2 map;public bool braking,loose,retired,lit;
                public float lean,pitch,lastSpeed,steer;
                public Transform root,shell;public Transform[] wheels=new Transform[4];
                public MeshRenderer paint;public Material[] normal,brake;
                public Vector4 axles;
                public TrailRenderer[] trails=new TrailRenderer[2];
                public AudioSource engine;
                public float dust,mud,cloud;
                public Light lamps;
            }
            public readonly Car[] cars=new Car[Cars];
            GameObject carRoot;
            public int Dusted;                  // puffs of dust and mud so far, for the probe
            Material skid;
            AudioClip hum;

            void CarsStart(){
                carRoot=new GameObject("Race cars");carRoot.SetActive(false);
                skid=Valley.NewMaterial("LitTransparent");
                if(skid)skid.SetColor("_BaseColor",new Color(.09f,.06f,.035f,.42f));
                hum=Engine();
                // Loud beside the course, still there on Bay Road, gone at 350 m.
                carry=new AnimationCurve(new Keyframe(0,1),new Keyframe(8/350f,1),new Keyframe(30/350f,.62f),new Keyframe(60/350f,.42f),
                    new Keyframe(120/350f,.22f),new Keyframe(220/350f,.09f),new Keyframe(1,0));
            }
            AnimationCurve carry;
            void CarsDrop(){
                for(int i=0;i<Cars;i++)if(cars[i]!=null)Recall(cars[i]);
                if(carRoot)Object.Destroy(carRoot);
                if(skid)Object.Destroy(skid);
                if(hum)Object.Destroy(hum);
                for(int i=0;i<Cars;i++)cars[i]=null;
                carRoot=null;skid=null;hum=null;
            }

            Car MakeCar(int i){
                var d=Race23.Drivers[i];
                var c=new Car{driver=i,body=d.body};
                c.shown=Rally21.Shown(d.body);
                var town=g.town;
                var mesh=town.Street13Shell(c.shown);
                town.Rival18(c.shown,out var pane,out var tyre);
                c.axles=town.Axles18(c.shown);
                c.root=new GameObject("Race car "+d.name).transform;c.root.SetParent(carRoot.transform,false);
                c.shell=new GameObject("Shell").transform;c.shell.SetParent(c.root,false);
                c.paint=Part(c.shell,mesh);
                int subs=mesh?mesh.subMeshCount:1;
                c.normal=new Material[subs];c.brake=new Material[subs];
                for(int k=0;k<subs;k++){
                    c.normal[k]=k==0?town.Rally21Coat(c.shown,i,false):town.Rival18Trim(false);
                    c.brake[k]=k==0?town.Rally21Coat(c.shown,i,true):town.Rival18Trim(true);
                }
                c.paint.sharedMaterials=c.normal;
                if(pane)Part(c.shell,pane).sharedMaterial=town.Rival18Glass;
                var alloy=town.Rival18Sheet(c.shown)?town.Rival18Trim(false):town.Rally21Coat(c.shown,0,false);
                for(int w=0;w<4;w++){
                    var wheel=new GameObject("Wheel").transform;wheel.SetParent(c.root,false);
                    wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=tyre;
                    wheel.gameObject.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=alloy;
                    c.wheels[w]=wheel;
                }
                var body=c.shown<Cars18.Count?Cars18.Body(c.shown):null;
                if(body!=null&&body.seat!=null){
                    var helmet=Part(c.shell,helmetShape);helmet.sharedMaterial=ink;
                    helmet.transform.localPosition=new Vector3(body.seat[0],Mathf.Min(body.seat[1]+.62f,body.roofInside-.2f),body.seat[2]+.02f);
                }
                Number(c,mesh);
                c.lamps=new GameObject("Headlamps").AddComponent<Light>();
                c.lamps.transform.SetParent(c.shell,false);
                c.lamps.transform.localPosition=new Vector3(0,.72f,c.axles.z+.75f);c.lamps.transform.localRotation=Quaternion.Euler(5,0,0);
                c.lamps.type=LightType.Spot;c.lamps.spotAngle=76;c.lamps.innerSpotAngle=40;c.lamps.range=38;
                c.lamps.color=new Color(1,.93f,.82f);c.lamps.shadows=LightShadows.None;c.lamps.enabled=false;
                for(int k=0;k<2;k++){
                    var t=new GameObject("Track");t.transform.SetParent(c.root,false);
                    t.transform.localRotation=Quaternion.Euler(90,0,0);
                    var trail=t.AddComponent<TrailRenderer>();
                    trail.sharedMaterial=skid;trail.alignment=LineAlignment.TransformZ;trail.time=14;trail.minVertexDistance=.6f;
                    trail.widthMultiplier=.22f;trail.shadowCastingMode=ShadowCastingMode.Off;trail.emitting=false;
                    c.trails[k]=trail;
                }
                var a=c.root.gameObject.AddComponent<AudioSource>();
                a.clip=hum;a.loop=true;a.playOnAwake=false;a.spatialBlend=1;a.dopplerLevel=.4f;a.minDistance=8;a.maxDistance=350;
                a.rolloffMode=AudioRolloffMode.Custom;a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,carry);a.volume=0;
                c.engine=a;
                return c;
            }
            static MeshRenderer Part(Transform parent,Mesh mesh){
                var go=new GameObject(mesh?mesh.name:"part");go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                return go.AddComponent<MeshRenderer>().Unbounced();
            }
            // Every driver's own number, over the one the body was painted with: two of the same model are told apart.
            static readonly string[] numbers={"7","11","4","16","18","33"};
            void Number(Car c,Mesh shell){
                if(!shell||!shell.isReadable)return;
                // Where the painted number sits on each rally body, measured on its mesh: how far forward, how high, half the
                // width and height of what has to be covered. The first body has a disc, the others a rectangle.
                float z,y,w,h;bool round_=c.shown!=14&&c.shown!=15;
                if(c.shown==13){z=-.182f;y=.667f;w=.192f;h=.192f;}
                else if(c.shown==14){z=.142f;y=.633f;w=.24f;h=.19f;}
                else if(c.shown==15){z=.531f;y=.885f;w=.218f;h=.163f;}
                else{z=0;y=.66f;w=.17f;h=.15f;}
                var v=shell.vertices;var all=shell.triangles;
                var near=new List<int>(512);
                for(int i=0;i<all.Length;i+=3){
                    Vector3 a=v[all[i]],b=v[all[i+1]],d=v[all[i+2]];
                    if(Mathf.Max(a.z,b.z,d.z)<z-w||Mathf.Min(a.z,b.z,d.z)>z+w||Mathf.Max(a.y,b.y,d.y)<y-h||Mathf.Min(a.y,b.y,d.y)>y+h)continue;
                    if(Mathf.Abs(a.x)<.5f)continue;
                    near.Add(all[i]);near.Add(all[i+1]);near.Add(all[i+2]);
                }
                var m=new Shape();
                foreach(int side in new[]{-1,1}){
                    // The door's surface at a point of its side view.
                    float Skin(float pz,float py){
                        float far=0;
                        for(int i=0;i<near.Count;i+=3){
                            Vector3 a=v[near[i]],b=v[near[i+1]],d=v[near[i+2]];
                            if(a.x*side<0)continue;
                            float det=(b.y-d.y)*(a.z-d.z)+(d.z-b.z)*(a.y-d.y);
                            if(Mathf.Abs(det)<1e-9f)continue;
                            float s=((b.y-d.y)*(pz-d.z)+(d.z-b.z)*(py-d.y))/det,t=((d.y-a.y)*(pz-d.z)+(a.z-d.z)*(py-d.y))/det;
                            if(s<-.001f||t<-.001f||s+t>1.001f)continue;
                            far=Mathf.Max(far,side*(s*a.x+t*b.x+(1-s-t)*d.x));
                        }
                        return far;
                    }
                    // How far out the door and its paint reach at each height: the plate stays above all of the old figures.
                    const int heights=9,across_=13;
                    var out_=new float[heights];
                    for(int j=0;j<heights;j++)for(int i=0;i<across_;i++)
                        out_[j]=Mathf.Max(out_[j],Skin(z+(w-.012f)*(2f*i/(across_-1)-1),y-h+2*h*j/(heights-1)));
                    if(out_[heights/2]<=0)continue;
                    // u runs to the reader's right.
                    Vector3 On(float u,float up,float lift){
                        float f=Mathf.Clamp01((up+h)/(2*h))*(heights-1);int j=Mathf.Min((int)f,heights-2);
                        return new Vector3(side*(Mathf.Lerp(out_[j],out_[j+1],f-j)+lift),y+up,z+side*u);
                    }
                    void Quad(Vector2 a,Vector2 b,Vector2 d,Vector2 e,float lift,Ink ink)=>
                        m.Flat(On(a.x,a.y,lift),On(b.x,b.y,lift),On(d.x,d.y,lift),On(e.x,e.y,lift),ink);
                    // The white roundel, in strips so that it follows the door.
                    const int strips=10;
                    for(int k=0;k<strips;k++){
                        float u0=-w+2*w*k/strips,u1=-w+2*w*(k+1)/strips;
                        float h0=round_?h*Mathf.Sqrt(Mathf.Max(.12f,1-u0*u0/(w*w))):h,h1=round_?h*Mathf.Sqrt(Mathf.Max(.12f,1-u1*u1/(w*w))):h;
                        for(int r=0;r<4;r++){
                            float f0=r*.5f-1,f1=(r+1)*.5f-1;
                            Quad(new Vector2(u0,f0*h0),new Vector2(u0,f1*h0),new Vector2(u1,f1*h1),new Vector2(u1,f0*h1),.008f,Ink.White);
                        }
                    }
                    // The figures, as strokes of a brush.
                    string n=numbers[c.driver];
                    float tall=h*1.3f,wide=Mathf.Min(tall*.55f,w*1.5f/n.Length-.02f),thick=tall*.085f,gap=wide*.4f;
                    float left=-(n.Length*wide+(n.Length-1)*gap)*.5f;
                    foreach(char ch in n){
                        var line=Strokes(ch);
                        for(int k=1;k<line.Length;k++){
                            if(line[k].x<0||line[k-1].x<0)continue;
                            Vector2 a=new Vector2(left+line[k-1].x*wide,(line[k-1].y-1)*tall*.5f),b=new Vector2(left+line[k].x*wide,(line[k].y-1)*tall*.5f);
                            var way=(b-a).normalized;var across=new Vector2(-way.y,way.x)*thick;a-=way*thick;b+=way*thick;
                            Quad(a-across,a+across,b+across,b-across,.011f,Ink.Black);
                        }
                        left+=wide+gap;
                    }
                }
                if(m.Count==0)return;
                Part(c.shell,Keep(m.Mesh("race number "+numbers[c.driver]))).sharedMaterial=ink;
            }
            // A figure as lines in a box one wide and two high; a point left of the box lifts the brush.
            static Vector2[] Strokes(char figure){
                Vector2 P(float x,float y)=>new Vector2(x,y);
                var up=P(-1,0);
                return figure switch{
                    '1'=>new[]{P(.1f,1.55f),P(.6f,2),P(.6f,0)},
                    '3'=>new[]{P(0,2),P(1,2),P(.45f,1.15f),P(1,.85f),P(1,.25f),P(.7f,0),P(0,0)},
                    '4'=>new[]{P(.75f,0),P(.75f,2),P(0,.65f),P(1,.65f)},
                    '6'=>new[]{P(.9f,2),P(.3f,1.6f),P(0,.9f),P(0,.25f),P(.3f,0),P(.7f,0),P(1,.3f),P(1,.8f),P(.7f,1.1f),P(0,.95f)},
                    '7'=>new[]{P(0,2),P(1,2),P(.35f,0)},
                    '8'=>new[]{P(.5f,1.05f),P(.05f,1.35f),P(.1f,1.8f),P(.4f,2),P(.6f,2),P(.9f,1.8f),P(.95f,1.35f),P(.5f,1.05f),P(0,.75f),P(0,.25f),P(.3f,0),P(.7f,0),P(1,.25f),P(1,.75f),P(.5f,1.05f)},
                    _=>new[]{up}};
            }

            // One second of a rough four-cylinder at 70 Hz: the pitch gives the revs.
            static AudioClip Engine(){
                const int rate=22050;var x=new float[rate];var noise=new System.Random(23);
                float low=0;
                for(int i=0;i<rate;i++){
                    float t=(float)i/rate,a=t*70*Mathf.PI*2;
                    low=Mathf.Lerp(low,(float)noise.NextDouble()*2-1,.14f);
                    float pulse=Mathf.Sin(a)+.6f*Mathf.Sin(2*a+.7f)+.35f*Mathf.Sin(3*a)+.22f*Mathf.Sin(4*a+1.3f)+.3f*Mathf.Sin(a*.5f);
                    x[i]=pulse*(.82f+.18f*Mathf.Sin(a*.5f))*.14f+low*.12f;
                }
                var clip=AudioClip.Create("race engine",rate,1,rate,false);clip.SetData(x,0);
                return clip;
            }

            // Out of the bay: nose first into the paddock, so it backs out and then drives to the line.
            float Join=>L-36;

            // A car that is still a loose body is taken back from it.
            void Recall(Car c){
                if(g.collide16Slot[9+c.driver]!=0)g.Collide16Drop(9+c.driver);
                c.loose=false;if(c.root)c.root.gameObject.SetActive(true);
            }
            void CarsNewRace(){
                if(!Built)return;
                for(int i=0;i<Cars;i++){
                    var c=cars[i];if(c==null)continue;
                    c.slot=-1;c.retired=false;Recall(c);
                }
                if(race==null)return;
                for(int k=0;k<Cars;k++){
                    int id=race.Cars[k].driver;
                    if(id>=0&&cars[id]!=null)cars[id].slot=k;
                }
            }
            int Wanted(Car c){
                if(Coop29Remote&&race!=null&&race==coop29Copy)
                    return c.slot<0?(int)Mode.Bay:race.Over?(int)Mode.Home:race.Time<0?(int)Mode.Slot:(int)Mode.Run;
                if(Now==State.Count)return c.slot>=0?(int)Mode.Slot:(int)Mode.Bay;
                if(Now==State.Run||Now==State.Results)return Timed?(int)Mode.Bay:c.slot>=0&&!race.Over?(int)Mode.Run:(int)Mode.Home;
                if(alone)return c.slot<0?(int)Mode.Bay:race.Over?(int)Mode.Home:(int)Mode.Run;
                if(phase==Meet23.Phase.Closed)return (int)Mode.Bay;
                if(phase==Meet23.Phase.Gather&&into<30)return (int)Mode.Bay;
                if(c.slot<0)return (int)Mode.Bay;
                if(phase==Meet23.Phase.Race&&race!=null&&!race.Over&&!raceOwn)return (int)Mode.Run;
                if(phase==Meet23.Phase.Grid||phase==Meet23.Phase.Gather)return (int)Mode.Slot;
                return (int)Mode.Home;
            }
            float SlotAlong(int slot)=>L-6-slot*3.5f;
            static float SlotAcross(int slot)=>slot%2==0?-1.6f:1.6f;

            // Straight to where they belong: when they are made, and behind the fade.
            void CarsPlace(){
                if(!Built)return;
                for(int i=0;i<Cars;i++){
                    var c=cars[i];if(c==null)continue;
                    c.mode=Wanted(c);c.delay=0;c.offAlong=c.offAcross=c.speed=c.slew=0;c.loose=c.retired=false;
                    if(c.mode==(int)Mode.Slot){c.along=SlotAlong(c.slot);c.across=SlotAcross(c.slot);}
                    else if(c.mode==(int)Mode.Run||c.mode==(int)Mode.Home&&race!=null&&c.slot>=0){
                        Between(c.slot,out c.along,out c.across,out c.speed,out c.slew,out _);
                        if(race.Over&&c.mode==(int)Mode.Home)c.mode=(int)Mode.Bay;
                    }else c.mode=(int)Mode.Bay;
                    if(c.mode==(int)Mode.Bay){
                        c.map=Circuit23.Bays[i];c.yaw=Circuit23.BayBearing;
                    }else{c.map=Beside(c.along,c.across);c.yaw=WorldData.Heading(Way(c.along));}
                    Draw(c,0);
                    foreach(var t in c.trails)t.Clear();
                }
            }

            void CarsTick(float dt){
                for(int i=0;i<Cars;i++){
                    var c=cars[i];if(c==null)continue;
                    if(c.loose){
                        if(g.collide16Slot[9+i]!=0)continue;
                        c.loose=false;c.root.gameObject.SetActive(true);foreach(var t in c.trails)t.Clear();
                    }
                    Drive(c,dt);
                }
            }

            void Drive(Car c,float dt){
                int want=Wanted(c);
                var mode=(Mode)c.mode;
                Vector2 before=c.map;float slew=0;c.braking=false;
                switch(mode){
                    case Mode.Bay:
                        c.speed=0;
                        // Only for a start: after its race a car stays.
                        if(want==(int)Mode.Slot||want==(int)Mode.Run){Leave(c);c.delay=1.6f+Mathf.Max(0,c.slot)*1.3f;}
                        break;
                    case Mode.Out:
                        if((c.delay-=dt)>0||Walker(c.map,WorldData.Direction(c.yaw)*(c.back?-1:1),5)){c.speed=0;break;}
                        Curve(c,dt,c.part==0?2.6f:6);
                        if(c.t>=1){
                            if(c.part==0){
                                Vector2 way=Way(Join),to=Point(Join);
                                c.part=1;c.back=false;Set(c,c.p3,c.p3+way*6,to-way*7,to);
                            }else{c.mode=(int)Mode.Slot;c.along=Join;c.across=0;}
                        }
                        break;
                    case Mode.In:
                        if(Walker(c.map,WorldData.Direction(c.yaw),5)){c.speed=0;break;}
                        Curve(c,dt,Mathf.Max(1.2f,5*(1-c.t)+1));
                        if(c.t>=1){c.mode=(int)Mode.Bay;c.speed=0;}
                        break;
                    case Mode.Run:
                        if(want!=(int)Mode.Run){c.mode=want==(int)Mode.Slot?(int)Mode.Slot:(int)Mode.Home;break;}
                        {
                            Between(c.slot,out float a,out float x,out float v,out float s,out bool braking);
                            c.offAlong=Mathf.MoveTowards(c.offAlong,0,9*dt);c.offAcross=Mathf.MoveTowards(c.offAcross,0,2*dt);
                            c.along=a+c.offAlong;c.across=x+c.offAcross;c.speed=v;slew=s;c.braking=braking&&v>1;
                        }
                        break;
                    case Mode.Slot:
                    case Mode.Home:
                        if(want==(int)Mode.Run){
                            c.mode=want;
                            Between(c.slot,out float a,out float x,out _,out _,out _);
                            c.offAlong=Apart(c.along-a);c.offAcross=c.across-x;c.along=a+c.offAlong;
                            break;
                        }
                        {
                            bool slot=want==(int)Mode.Slot&&c.slot>=0;
                            c.mode=slot?(int)Mode.Slot:(int)Mode.Home;
                            float target=slot?SlotAlong(c.slot):Join,aside=slot?SlotAcross(c.slot):0;
                            float left=Wrap(target-c.along);
                            if(left>L-2)left=0;
                            // The lights must not wait, so a car that is far from its place hurries.
                            float most=slot?(left>60?18:6):13;
                            float goal=Mathf.Min(most,Mathf.Sqrt(5*left)+(slot?0:1));
                            goal=Mathf.Min(goal,Room(c));
                            c.braking=goal<c.speed-.5f;
                            c.speed=Mathf.MoveTowards(c.speed,goal,(goal<c.speed?7:3)*dt);
                            float step=Mathf.Min(left,c.speed*dt);
                            c.along+=step;
                            c.across=Mathf.MoveTowards(c.across,aside,Mathf.Min(1.5f,c.speed*.3f+(slot?.1f:0))*dt);
                            if(!slot&&left<=.3f){
                                Vector2 way=Way(c.along),bay=Circuit23.Bays[c.driver],outward=-WorldData.Direction(Circuit23.BayBearing);
                                c.mode=(int)Mode.In;c.part=0;c.back=false;
                                Set(c,c.map,c.map+way*9,bay+outward*9,bay);
                            }else if(slot&&left<.04f)c.speed=0;
                        }
                        break;
                }
                if((Mode)c.mode==Mode.Run||(Mode)c.mode==Mode.Slot||(Mode)c.mode==Mode.Home){
                    c.map=Beside(c.along,c.across);
                    var moved=c.map-before;
                    float heading=WorldData.Heading(Way(c.along));
                    // The nose points where the car goes, and in a slide beside it.
                    if(c.speed>1.5f&&moved.sqrMagnitude>1e-6f){
                        float off=Mathf.DeltaAngle(heading*Mathf.Rad2Deg,WorldData.Heading(moved)*Mathf.Rad2Deg);
                        heading+=Mathf.Clamp(off,-14,14)*Mathf.Deg2Rad;
                    }
                    float yaw=heading+slew;
                    float turn=Mathf.DeltaAngle(c.yaw*Mathf.Rad2Deg,yaw*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                    c.yaw+=Mathf.Clamp(turn,-8*dt,8*dt);
                }
                c.slew=slew;
                c.travel+=c.speed*(c.back&&((Mode)c.mode==Mode.Out)?-dt:dt);
            }

            void Leave(Car c){
                Vector2 bay=Circuit23.Bays[c.driver],outward=-WorldData.Direction(Circuit23.BayBearing),way=Way(Join);
                var turned=bay+outward*6-way*5;
                c.mode=(int)Mode.Out;c.part=0;c.back=true;
                Set(c,bay,bay+outward*4,turned+way*4,turned);
            }
            void Set(Car c,Vector2 a,Vector2 b,Vector2 d,Vector2 e){
                c.p0=a;c.p1=b;c.p2=d;c.p3=e;c.t=0;
                float sum=0;Vector2 last=a;
                for(int k=1;k<=16;k++){var q=Bezier(c,k/16f);sum+=Vector2.Distance(last,q);last=q;}
                c.long_=Mathf.Max(.5f,sum);
            }
            static Vector2 Bezier(Car c,float t){
                float u=1-t;
                return c.p0*(u*u*u)+c.p1*(3*u*u*t)+c.p2*(3*u*t*t)+c.p3*(t*t*t);
            }
            void Curve(Car c,float dt,float speed){
                float u=1-c.t;
                Vector2 slope=(c.p1-c.p0)*(3*u*u)+(c.p2-c.p1)*(6*u*c.t)+(c.p3-c.p2)*(3*c.t*c.t);
                c.speed=speed;
                c.t=Mathf.Min(1,c.t+speed*dt/Mathf.Max(c.long_*.4f,Mathf.Lerp(c.long_,slope.magnitude,.8f)));
                c.map=Bezier(c,c.t);
                if(slope.sqrMagnitude>.01f){
                    float yaw=WorldData.Heading(c.back?-slope:slope);
                    float turn=Mathf.DeltaAngle(c.yaw*Mathf.Rad2Deg,yaw*Mathf.Rad2Deg)*Mathf.Deg2Rad;
                    c.yaw+=Mathf.Clamp(turn,-3*dt,3*dt);
                }
            }
            // ---- a player on foot: the race cars steer round them, and brake when there is no room yet
            // Is the walker just ahead of a car that stands or creeps off the course?
            bool Walker(Vector2 at,Vector2 way,float far){
                if(!g.walking)return false;
                var to=g.player-at;
                float ahead=Vector2.Dot(to,way);
                return ahead>0&&ahead<far&&Mathf.Abs(to.x*way.y-to.y*way.x)<2;
            }
            // Race23 knows nothing of a walker, so its cars are moved aside and slowed here, tick by tick.
            void Yield(){
                if(!g.walking||(g.player-middle).sqrMagnitude>(reach+30)*(reach+30))return;
                float at=Project(g.player,walkerAt,12,out float side);
                if(Mathf.Abs(Apart(at-walkerAt))>8||Mathf.Abs(side)>12){at=Nearest(g.player);at=Project(g.player,at,6,out side);}
                walkerAt=at;
                if(Mathf.Abs(side)>Circuit23.Half+2){for(int i=0;i<Cars;i++)round[i]=false;return;}
                float room=Circuit23.Half-.9f;
                float aim=Mathf.Clamp(side>0?side-2.8f:side+2.8f,-room,room);
                for(int i=0;i<Cars;i++){
                    if(race.Cars[i].driver<0)continue;
                    ref var c=ref race.Cars[i];
                    float ahead=Apart(at-c.along);
                    if(ahead<-4||ahead>18+c.speed*c.speed/10||!round[i]&&Mathf.Abs(c.across-side)>=2.8f){round[i]=false;continue;}
                    if(!round[i]){round[i]=true;held[i]=c.across;}
                    held[i]=Mathf.MoveTowards(held[i],aim,Mathf.Clamp(.5f*c.speed,1.5f,4)*Tick_);
                    c.across=held[i];
                    if(Mathf.Abs(c.across-side)<2.2f){
                        float safe=Mathf.Sqrt(12*Mathf.Max(0,ahead-6));
                        if(c.speed>safe){c.speed=Mathf.Max(safe,c.speed-10*Tick_);c.braking=true;}
                    }
                }
            }
            float walkerAt;readonly float[] held=new float[Cars];readonly bool[] round=new bool[Cars];

            // How fast a car may go behind the one in front of it off the race.
            float Room(Car c){
                float most=99;
                for(int i=0;i<Cars;i++){
                    var o=cars[i];
                    if(o==null||o==c||o.mode!=(int)Mode.Slot&&o.mode!=(int)Mode.Home||Mathf.Abs(o.across-c.across)>2)continue;
                    float gap=Wrap(o.along-c.along);
                    if(gap<9&&gap>.01f)most=Mathf.Min(most,Mathf.Max(0,(gap-4.8f)*1.6f));
                }
                if(Walker(c.map,Way(c.along),9))most=0;
                return most;
            }

            // ---- on screen and in the ears
            void CarsDraw(float dt){
                int near0=-1,near1=-1,near2=-1,near3=-1;float d0=1e18f,d1=1e18f,d2=1e18f,d3=1e18f;
                Vector3 ear=g.lens.transform.position;
                for(int i=0;i<Cars;i++){
                    var c=cars[i];if(c==null)continue;
                    float d=(g.GroundPoint(c.map)-ear).sqrMagnitude;
                    if(d<d0){d3=d2;near3=near2;d2=d1;near2=near1;d1=d0;near1=near0;d0=d;near0=i;}
                    else if(d<d1){d3=d2;near3=near2;d2=d1;near2=near1;d1=d;near1=i;}
                    else if(d<d2){d3=d2;near3=near2;d2=d;near2=i;}
                    else if(d<d3){d3=d;near3=i;}
                    if(!c.loose)Draw(c,dt);
                    Shine(c);
                }
                g.kitSpray18?.HoldCloud23(dt<=0);
                for(int i=0;i<Cars;i++){
                    var c=cars[i];if(c==null)continue;
                    Sound(c,dt,!Valley.Muted&&dt>0&&(i==near0||i==near1||i==near2||i==near3));
                }
            }

            // Headlamps from dusk on, on every car that is out.
            void Shine(Car c){
                float on=Mathf.Max(NightRig.Lamps,.85f*NightRig.Ramp(.78f,.96f,Valley.Dusk));
                bool lit=on>.01f&&!c.loose&&c.mode!=(int)Mode.Bay;
                if(c.lamps.enabled!=lit)c.lamps.enabled=lit;
                if(lit)c.lamps.intensity=LampLight(60000)*on;
            }

            void Draw(Car c,float dt){
                var turn=Quaternion.Euler(0,c.yaw*Mathf.Rad2Deg,0);
                Vector2 ahead=WorldData.Direction(c.yaw),right=new Vector2(-ahead.y,ahead.x);
                float radius=c.axles.x,half=c.axles.y,front=c.axles.z,rear=c.axles.w;
                Vector3 w0=Foot(c.map+ahead*front+right*half),w1=Foot(c.map+ahead*front-right*half),
                    w2=Foot(c.map+ahead*rear+right*half),w3=Foot(c.map+ahead*rear-right*half);
                float high=(w0.y+w1.y+w2.y+w3.y)*.25f,
                    pitch=Mathf.Atan2((w0.y+w1.y-w2.y-w3.y)*.5f,Mathf.Max(.5f,front-rear)),
                    roll=Mathf.Atan2((w0.y+w2.y-w1.y-w3.y)*.5f,Mathf.Max(.5f,half*2));
                var tilt=turn*Quaternion.Euler(-pitch*Mathf.Rad2Deg,0,roll*Mathf.Rad2Deg);
                var at=new Vector3(c.map.x,high,-c.map.y);
                c.root.SetPositionAndRotation(at,tilt);
                // The body leans out of a bend and dips under the brakes; the wheels stay on the ground.
                bool track_=c.mode==(int)Mode.Run||c.mode==(int)Mode.Slot||c.mode==(int)Mode.Home;
                float bend=track_?track.bend[(int)(Wrap(c.along)/2)%track.bend.Length]:0;
                if(dt>0){
                    float ease=1-Mathf.Exp(-dt*6);
                    float side=Mathf.Clamp(c.speed*c.speed*bend*.28f,-4.5f,4.5f);
                    float dip=Mathf.Clamp(-(c.speed-c.lastSpeed)/dt*.28f,-2,2.4f);
                    c.lean=Mathf.Lerp(c.lean,side,ease);c.pitch=Mathf.Lerp(c.pitch,dip,ease);
                    // Opposite lock in a slide.
                    float lock_=Mathf.Atan(bend*2.6f)*Mathf.Rad2Deg-c.slew*Mathf.Rad2Deg*.8f;
                    c.steer=Mathf.MoveTowards(c.steer,Mathf.Clamp(lock_,-32,32),110*dt);
                    c.lastSpeed=c.speed;
                }
                c.shell.localRotation=Quaternion.Euler(c.pitch,0,c.lean);
                var spin=Quaternion.AngleAxis(c.travel/Mathf.Max(.2f,radius)*Mathf.Rad2Deg,Vector3.right);
                for(int w=0;w<4;w++){
                    var foot=w==0?w0:w==1?w1:w==2?w2:w3;
                    var lead=(w<2?Quaternion.Euler(0,c.steer,0):Quaternion.identity)*spin;
                    if((w&1)==1)lead*=Quaternion.Euler(0,180,0);
                    c.wheels[w].SetPositionAndRotation(foot+new Vector3(0,radius,0),tilt*lead);
                }
                bool lit=c.braking;
                if(lit!=c.lit){c.lit=lit;c.paint.sharedMaterials=lit?c.brake:c.normal;}
                if(dt>0)Dirt(c,dt,w2,w3,tilt);
            }
            Vector3 Foot(Vector2 map)=>new Vector3(map.x,g.GroundHeight(map),-map.y);

            void Dirt(Car c,float dt,Vector3 right,Vector3 left,Quaternion tilt){
                float along=Wrap(c.along);
                var soil=Rally21Soil.Gravel;
                var sections=sections_;
                for(int k=sections.Length-1;k>=0;k--)if(along>=sections[k].from){soil=sections[k].soil;break;}
                bool track_=c.mode==(int)Mode.Run||c.mode==(int)Mode.Slot||c.mode==(int)Mode.Home;
                float slide=Mathf.Abs(c.slew),stir=track_?Mathf.Clamp01((c.speed-4)/16)+slide*1.6f:0;
                bool mud=soil==Rally21Soil.Mud;
                c.trails[0].transform.position=right+new Vector3(0,.03f,0);c.trails[1].transform.position=left+new Vector3(0,.03f,0);
                bool mark=track_&&c.speed>3&&(slide>.1f||c.braking||mud);
                c.trails[0].emitting=mark;c.trails[1].emitting=mark;
                var kit=g.kitSpray18;
                float apart=(c.map-g.player).sqrMagnitude;
                if(kit==null||stir<=.05f||apart>500*500)return;
                var back=-(tilt*Vector3.forward);
                // The tall cloud over a fast car, for whoever looks from Bay Road; not in the face of one who stands close.
                if(!mud&&c.speed>6&&apart>28*28){
                    c.cloud=Mathf.Min(2,c.cloud+3.2f*dt);
                    if(c.cloud>=1){
                        c.cloud-=1;Dusted++;
                        kit.Cloud23((right+left)*.5f+back*1.2f+new Vector3(0,1.2f,0),back*(c.speed*.06f)+new Vector3(0,1.5f,0));
                    }
                }
                if(apart>260*260)return;
                c.dust=Mathf.Min(3,c.dust+stir*(mud?14:11)*dt);
                while(c.dust>=1){
                    c.dust-=1;Dusted++;
                    var wheel=((c.mud+=.618f)%1)>.5f?right:left;
                    var from=wheel+back*.4f+new Vector3(0,.25f,0);
                    var thrown=back*(c.speed*.12f)+new Vector3(0,.5f+slide,0);
                    if(mud){
                        kit.Tyre(2,from,thrown,.35f,.5f,.3f);
                        kit.Stone21(true,from,back*(c.speed*.3f)+new Vector3(0,1.8f,0),.06f,.6f);
                    }else kit.Plume21(from+new Vector3(0,.15f,0),thrown,.7f,2.6f,.26f);
                }
            }

            void Sound(Car c,float dt,bool heard){
                var a=c.engine;
                if(c.loose){a.transform.position=g.GroundPoint(c.map,.6f);}
                // Gears of 9 m/s each: the revs climb and drop.
                float v=Mathf.Abs(c.speed);int gear=Mathf.Min(3,(int)(v/9));
                float revs=v<.5f?0:Mathf.Clamp01((v-gear*9)/9);
                float pitch=v<.5f?.6f:(.95f+gear*.08f+revs*.85f);
                if(phase==Meet23.Phase.Grid&&c.mode==(int)Mode.Slot&&v<.5f)pitch=.75f+.5f*Mathf.PingPong(Time.time*1.7f+c.driver*.31f,1);
                bool asleep=c.mode==(int)Mode.Bay;
                float want=heard&&!asleep?(v<.5f?.22f:.45f+.25f*revs+(c.braking?-.12f:0)):0;
                want*=MixBus.EngineVolume;
                if(dt>0){
                    a.pitch=Mathf.Lerp(a.pitch,pitch,1-Mathf.Exp(-dt*14));
                    a.volume=Mathf.MoveTowards(a.volume,want,dt*2);
                }
                if(a.volume>.005f){if(!a.isPlaying&&a.gameObject.activeInHierarchy)a.Play();}
                else if(a.isPlaying)a.Stop();
            }

            // ---- hit by the player: the body has it (Collide16.cs), Race23 is told where it is
            public bool Rival(int i,out Vector2 map,out Vector2 forward,out float pace,out int shape){
                var c=Built?cars[i]:null;
                if(c==null||c.mode==(int)Mode.Bay){map=default;forward=Vector2.up;pace=0;shape=0;return false;}
                map=c.map;forward=WorldData.Direction(c.yaw);pace=c.speed;shape=c.shown;
                return true;
            }
            // The body takes over: this car hides, the crash fleet draws it in the same paint.
            public int Loose(int i){
                var c=cars[i];c.loose=true;c.engine.Stop();c.root.gameObject.SetActive(false);
                foreach(var t in c.trails)t.Clear();
                return c.driver;
            }
            public void RivalShove(int i,Vector2 by){
                var c=Built?cars[i]:null;if(c==null)return;
                c.map+=by;
                float a=Project(c.map,c.along,12,out float x);
                if(c.mode==(int)Mode.Run){c.offAlong+=a-c.along;c.offAcross+=x-c.across;}
                c.along=a;c.across=x;
            }
            public void RivalPlace(int i,Vector2 map,Vector2 forward,float pace,bool wreck){
                var c=Built?cars[i]:null;if(c==null)return;
                c.map=map;c.yaw=WorldData.Heading(forward);c.speed=pace;c.offAlong=c.offAcross=0;
                c.along=Project(map,c.along,20,out c.across);
                c.across=Mathf.Clamp(c.across,-Circuit23.Half-2,Circuit23.Half+2);
                if(c.mode!=(int)Mode.Run&&c.mode!=(int)Mode.Slot)c.mode=(int)Mode.Home;
                // A wreck is out: it stands where it lies until the race is over.
                if(wreck)c.retired=true;
            }
            // Race23's state of a car that was hit: where the body is, or standing for good.
            void HoldLoose(){
                for(int i=0;i<Cars;i++){
                    var c=cars[i];
                    if(c==null||c.slot<0||!c.loose&&!c.retired)continue;
                    ref var r=ref race.Cars[c.slot];
                    r.along+=Apart(c.along-r.along);
                    r.across=c.across;r.speed=c.retired?0:c.speed;r.slew=0;
                    // Race23 steers the others round a car that stands spun.
                    if(c.retired)r.mood=RaceMood23.Spin;
                }
            }
        }
    }

    // The race cars' tall dust: its own system beside the rally's low plume.
    internal sealed partial class Spray18
    {
        ParticleSystem cloud23;
        internal void Cloud23(Vector3 at,Vector3 velocity){
            if(!cloud23)cloud23=Puffs("Circuit dust","TyreDust",150,6,.3f,.35f,3.2f,.3f,()=>Fade(0,0, .05f,.7f, .2f,1, .5f,.7f, .75f,.35f, 1,0));
            cloud23.Emit(new ParticleSystem.EmitParams{position=at,velocity=velocity,startLifetime=6,startSize=2.4f,startColor=new Color(1,1,1,.36f)},1);
        }
        internal void HoldCloud23(bool still){if(cloud23)Hold(cloud23,still);}
    }
}
