using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// What stands round the circuit and who: the arch with its lamps, tape and straw bales, the paddock sign and results
// board, the start marshal, the spectators, and the drivers while their cars stand. All of it is made when the player
// comes near and taken away again. The people are made one a frame and posed a few at a time.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        void RaceSteps59(CastRig rig,Vector3 at,float yaw,float clock,float dt,Folk9Clip rest,float cheer){
            rig.body.SetPositionAndRotation(at,Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0));
            FolkSteps48(rig,clock,dt,0,rest,cadence59:6);
            var state=rig.steps48;
            state.cheer59=Mathf.MoveTowards(state.cheer59,cheer>0?1:0,dt*4);
            if(state.cheer59<=0)return;
            Life21Upper under=default;
            under.Capture(rig);
            bool clap=Mathf.Repeat(at.x*3.1f+at.z*5.7f,3)<1;
            Cheer64(rig,rig.left,clock,clap);
            Cheer64(rig,rig.right,clock,clap);
            under.Blend(rig,Mathf.SmoothStep(0,1,state.cheer59));
        }

        static void Cheer64(CastRig rig,BodySide arm,float clock,bool clap){
            var outwards=rig.body.right*arm.sign;var f=rig.body.forward;
            float beat=Mathf.Sin(clock*4+arm.sign*.84f);
            float reach=Reach64(arm,clap?54:40+15*beat);
            var up=Vector3.up;
            Vector3 goal;
            if(clap){
                float gap=(.022f+.076f*(1+Mathf.Cos(clock*8)))*rig.WorldSize;
                var middle=(rig.left.upper.position+rig.right.upper.position)*.5f;
                var offset=middle+gap*outwards-arm.upper.position;
                goal=middle+gap*outwards+(up+f*.47f).normalized*Mathf.Sqrt(Mathf.Max(0,reach*reach-offset.sqrMagnitude));
            }else goal=arm.upper.position+reach*(up+outwards*(.22f+.12f*beat)+f*(.23f-.11f*beat)).normalized;
            ArmTo(arm,goal,outwards-f*.65f-up*.25f);
            Palm64(arm,up+f*.16f,clap?-outwards:f);
        }

        sealed partial class Live23
        {
            internal enum Ink { White,Black,Red,Yellow,Straw,Wood,Green,Blue,Grey }
            const int PerGroup=5,Watchers=5*PerGroup,Marge30=Watchers+1+Race23.Most,Folk=Marge30+1,Marshal=Watchers,FirstDriver=Watchers+1;
            sealed class Person {
                public Transform root;public CastRig rig;public Folk9Library.Set clips;
                public Vector2 home,at;public float face,yaw,clock,cheer,back,since,talked;public int group=-1,driver=-1;
                public bool shown,danny;
                internal Rag10Body fall80;
                public int lastTick59;
            }
            readonly Person[] people=new Person[Folk];
            int made;
            GameObject dress;
            Material ink,lampDark,lampRed,lampGreen;
            Mesh helmetShape,board;
            readonly List<Mesh> shapes=new List<Mesh>();
            readonly MeshRenderer[] lamps=new MeshRenderer[10];
            Transform flag;float waving,cheering;int cheerAt=-1;
            AudioSource voice,hooter;
            AudioClip beep,go,horn;
            readonly Rally21Section[] sections_=Circuit23.Sections();
            readonly Vector2[] groups=new Vector2[5];
            int hornedFor=int.MinValue;

            Mesh Keep(Mesh m){shapes.Add(m);return m;}
            void DropShapes(){
                foreach(var m in shapes)if(m)Object.Destroy(m);
                shapes.Clear();
            }

            // ---- desk, race numbers and flag share the circuit atlas
            internal sealed class Shape
            {
                readonly List<Vector3> v=new List<Vector3>();
                readonly List<Vector2> uv=new List<Vector2>();
                readonly List<int> t=new List<int>();
                // Corners clockwise as seen from the front.
                public void Flat(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Ink ink){
                    int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                    var at=new Vector2((1200+96*(int)ink)/2048f,1504/2048f);
                    for(int i=0;i<4;i++)uv.Add(at);
                    t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
                }
                // A box round 'mid', turned.
                public void Box(Vector3 mid,Vector3 size,Ink ink,Quaternion turn){
                    Vector3 h=size*.5f;
                    Vector3 P(int x,int y,int z)=>mid+turn*new Vector3(x==0?-h.x:h.x,y==0?-h.y:h.y,z==0?-h.z:h.z);
                    Flat(P(0,0,0),P(0,1,0),P(1,1,0),P(1,0,0),ink);Flat(P(1,0,1),P(1,1,1),P(0,1,1),P(0,0,1),ink);
                    Flat(P(0,0,1),P(0,1,1),P(0,1,0),P(0,0,0),ink);Flat(P(1,0,0),P(1,1,0),P(1,1,1),P(1,0,1),ink);
                    Flat(P(0,1,0),P(0,1,1),P(1,1,1),P(1,1,0),ink);Flat(P(0,0,1),P(0,0,0),P(1,0,0),P(1,0,1),ink);
                }
                public void Box(Vector3 mid,Vector3 size,Ink ink)=>Box(mid,size,ink,Quaternion.identity);
                // An egg of 'radii' about 'mid'.
                public void Ball(Vector3 mid,Vector3 radii,Ink ink){
                    const int around=12,up=8;
                    Vector3 P(int i,int j){
                        float a=i*Mathf.PI*2/around,b=(j/(float)up-.5f)*Mathf.PI;
                        return mid+Vector3.Scale(radii,new Vector3(Mathf.Cos(b)*Mathf.Sin(a),Mathf.Sin(b),Mathf.Cos(b)*Mathf.Cos(a)));
                    }
                    for(int j=0;j<up;j++)for(int i=0;i<around;i++)Flat(P(i+1,j),P(i+1,j+1),P(i,j+1),P(i,j),ink);
                }
                public int Count=>v.Count;
                // What was added since 'from', once more on the far side: a board is read from both.
                public void Back(int from){
                    for(int i=from,end=v.Count;i<end;i+=4){
                        int n=v.Count;
                        for(int k=0;k<4;k++){var p=v[i+k];v.Add(new Vector3(-p.x,p.y,-p.z));uv.Add(uv[i+k]);}
                        t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
                    }
                }
                public void Words(string text,Vector3 mid,float wide,float tall,Ink ink){
                    Props32Letters.Append(text,mid,wide,tall,v,uv,t);
                }
                public Mesh Mesh(string name){
                    var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
                    m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);
                    m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
                    return m;
                }
            }
            // Everything is put where the ground is; a shape's own origin is at the map point 'at'.
            GameObject Stand(string name,Mesh mesh,Vector2 at,float bearing){
                var go=new GameObject(name);go.transform.SetParent(dress.transform,false);
                go.transform.SetPositionAndRotation(g.GroundPoint(at),Quaternion.Euler(0,bearing*Mathf.Rad2Deg,0));
                if(mesh){
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial=ink;
                }
                return go;
            }

            void DressBuild(){
                dress=new GameObject("Circuit 23");
                if(!Valley.Headless){
                    ink=Resources.Load<Material>(Props32Path+"Circuit");
                    if(!ink)Debug.LogError("Missing Props32Races/Circuit");
                    var helmet=g.Props32Load("Helmet");
                    helmetShape=helmet.near;distantHelmet32=helmet.far;
                }
                Arch();
                Straw();
                Signs();
                Sounds();
                Places();
                Organizer30Desk();
                made=0;hornedFor=int.MinValue;
            }
            void DressDrop(){
                foreach(var p in people)if(p?.fall80!=null)g.Rag10End(p.fall80);
                if(dress)Object.Destroy(dress);
                Organizer30Drop();
                for(int i=0;i<Folk;i++)people[i]=null;
                foreach(var o in new Object[]{lampDark,lampRed,lampGreen,beep,go,horn})if(o)Object.Destroy(o);
                if(voice)Object.Destroy(voice);
                if(board)Object.Destroy(board);
                DropShapes();
                dress=null;ink=lampDark=lampRed=lampGreen=null;board=null;
                tape32=bales32=null;helmetShape=distantHelmet32=null;helmetsFound=false;
                System.Array.Clear(helmet32,0,helmet32.Length);
                voice=hooter=null;flag=null;made=0;
            }

            // Add both detail levels to the existing ground anchor. The colliders stay on the anchor.
            void CircuitModel(GameObject anchor,string name,MeshRenderer[] lenses=null){
                if(Valley.Headless)return;
                var model=g.Props32Load(name);
                if(!ink||!model.near||!model.far){
                    return;
                }
                var lens=lenses==null?null:g.Props32Load("BayArch_Lens","BayArch");
                var group=anchor.AddComponent<LODGroup>();
                var levels=new LOD[2];
                for(int level=0;level<2;level++){
                    var renderers=new Renderer[lenses==null?1:6];
                    MeshRenderer Part(string title,Mesh mesh,Vector3 at,Material surface){
                        var go=new GameObject(title);
                        go.transform.SetParent(anchor.transform,false);
                        go.transform.localPosition=at;
                        go.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var r=go.AddComponent<MeshRenderer>();
                        r.sharedMaterial=surface;
                        return r;
                    }
                    renderers[0]=Part(name,level==0?model.near:model.far,Vector3.zero,ink);
                    if(lenses!=null)for(int i=0;i<5;i++){
                        var lamp=Part("Start lamp",level==0?lens.near:lens.far,
                            new Vector3((i-2)*.55f,3.45f,-.05f),lampDark);
                        lamp.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        renderers[i+1]=lenses[level*5+i]=lamp;
                    }
                    levels[level]=new LOD(level==0?Mathf.Clamp(model.near.bounds.size.magnitude/28f,.05f,.55f):0,renderers);
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
            }

            void Arch(){
                Vector2 mid=Circuit23.Arch;
                float bearing=Circuit23.ArchBearing,post=Vector2.Distance(Circuit23.Posts[0],Circuit23.Posts[1])*.5f;
                var arch=Stand("Arch",null,mid,bearing);
                foreach(int side in new[]{-1,1}){
                    var c=arch.AddComponent<BoxCollider>();c.center=new Vector3(side*post,1.5f,0);c.size=new Vector3(.3f,3,.3f);
                }
                if(Valley.Headless)return;
                lampDark=Glow(new Color(.05f,.05f,.05f),0);lampRed=Glow(new Color(1,.1f,.05f),90);lampGreen=Glow(new Color(.15f,.9f,.3f),60);
                CircuitModel(arch,"BayArch",lamps);
            }

            // Project the two authored templates onto the same course samples as the solids.
            // One filter for each entire run. The temporary arrays are only used at build time.
            sealed class CourseRun
            {
                readonly MeshFilter filter;
                readonly Mesh near,far;
                readonly Vector3[] points;
                public CourseRun(Live23 race,GameObject root,string name,List<Matrix4x4> poses){
                    var pair=race.g.Props32Load(name,"Circuit");
                    if(!pair.near||!pair.far||poses.Count==0)return;
                    var instances=new CombineInstance[poses.Count];
                    points=new Vector3[poses.Count];
                    for(int i=0;i<instances.Length;i++){
                        instances[i].transform=poses[i];
                        points[i]=root.transform.TransformPoint(poses[i].GetColumn(3));
                    }
                    Mesh Merge(Mesh source){
                        for(int i=0;i<instances.Length;i++)instances[i].mesh=source;
                        var mesh=new Mesh{name=name+" row",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                        if((long)source.vertexCount*poses.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                        mesh.CombineMeshes(instances,true,true);
                        mesh.UploadMeshData(true);
                        return race.Keep(mesh);
                    }
                    near=Merge(pair.near);far=Merge(pair.far);
                    filter=root.AddComponent<MeshFilter>();
                    root.AddComponent<MeshRenderer>().sharedMaterial=race.ink;
                    Update(race.g.player);
                }
                public void Update(Vector2 player){
                    if(!filter)return;
                    Mesh mesh=far;
                    foreach(var p in points){
                        float x=p.x-player.x,z=p.z+player.y;
                        if(x*x+z*z<24*24){mesh=near;break;}
                    }
                    if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
                }
#if AMHERST_TESTS
                public int Triangles=>near&&far?(int)near.GetIndexCount(0)/3:0;
#endif
            }
            CourseRun tape32,bales32;

            // Live23Cars seats each driver as the car is built. Attach the far level once.
            readonly MeshFilter[] helmet32=new MeshFilter[Cars];
            Mesh distantHelmet32;
            bool helmetsFound;
            void HelmetLevels(){
                if(helmetsFound||!Built||!helmetShape||!distantHelmet32)return;
                helmetsFound=true;
                for(int i=0;i<cars.Length;i++){
                    if(cars[i]==null||!cars[i].shell||helmet32[i])continue;
                    var shell=cars[i].shell;
                    var child=shell.Find(helmetShape.name);
                    if(!child)continue;
                    helmet32[i]=child.GetComponent<MeshFilter>();
                }
            }
            static Material Glow(Color c,float nits){
                var m=Valley.NewMaterial("LitEmissive");
                if(!m)return null;
                // Temporary lamps need no entry in the permanent material table.
                m.SetColor("_BaseColor",c*.6f);LitGlow.Shown(m,c*nits/1060f);
                return m;
            }

            // Tape and bales outside the two hairpins, tape before every group that watches.
            void Straw(){
                var tape=new List<Matrix4x4>();var bales=new List<Matrix4x4>();
                Vector2 origin=Circuit23.Arch;
                Vector3 o=g.GroundPoint(origin);
                var solids=new List<(Vector3 at,Quaternion turn)>();
                Vector3 Local(Vector2 p,float lift)=>g.GroundPoint(p,lift)-o;
                void Tape(float from,float to,float across){
                    for(float d=from;d+3<=to;d+=3){
                        Vector2 a=Beside(d,across),b=Beside(d+3,across);
                        Vector3 p=Local(a,.85f),q=Local(b,.85f),way=q-p;
                        if(way.sqrMagnitude<.1f)continue;
                        var turn=Quaternion.LookRotation(-way);
                        tape.Add(Matrix4x4.TRS(p-Vector3.up*.85f,turn,new Vector3(1,1,way.magnitude/3)));
                    }
                }
                foreach(var hairpin in new[]{new Vector2(566,654),new Vector2(736,826)}){
                    int out_=track.bend[(int)((hairpin.x+hairpin.y)*.25f)]>0?-1:1;
                    for(float d=hairpin.x+6;d<hairpin.y-4;d+=2.6f){
                        Vector2 p=Beside(d,out_*(Circuit23.Half+1));
                        var turn=Quaternion.LookRotation(new Vector3(Way(d).x,0,-Way(d).y));
                        Vector3 at=Local(p,.28f);
                        bales.Add(Matrix4x4.TRS(at,turn*Quaternion.Euler(90,0,0),Vector3.one));
                        solids.Add((at,turn));
                    }
                    Tape(hairpin.x-10,hairpin.y+10,out_*(Circuit23.Half+3.4f));
                }
                for(int i=0;i<groups.Length;i++){
                    var s=Circuit23.Stands[i];groups[i]=new Vector2(s.x,s.y);
                    float at=Project(groups[i],Nearest(groups[i]),12,out float across);
                    Tape(at-7,at+8,Mathf.Sign(across)*(Circuit23.Half+4.5f));
                }
                var heap=Stand("Bales",null,origin,0);
                if(!Valley.Headless&&ink){
                    tape32=new CourseRun(this,Stand("Tape",null,origin,0),"Tape",tape);
                    bales32=new CourseRun(this,heap,"Wrapped",bales);
                }
                foreach(var s in solids){
                    var go=new GameObject("Bale");go.transform.SetParent(heap.transform,false);
                    go.transform.localPosition=s.at;go.transform.localRotation=s.turn;
                    go.AddComponent<BoxCollider>().size=new Vector3(.6f,.6f,1.2f);
                }
            }

            Vector2 BoardAt=>Circuit23.Paddock+WorldData.Direction(Circuit23.ArchBearing)*18;
            void Signs(){
                Entrance();
                var sign=Stand("Paddock sign",null,Circuit23.Paddock-WorldData.Direction(Circuit23.ArchBearing)*17,Circuit23.ArchBearing+Mathf.PI);
                CircuitModel(sign,"Paddock");
                var go=Stand("Results board",null,BoardAt,Circuit23.ArchBearing+Mathf.PI);
                CircuitModel(go,"Results");
                board=null;
                go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=ink;
                boardAt=go.GetComponent<MeshFilter>();
                BoardWrite();
            }
            MeshFilter boardAt;
            // A hand-painted board at the mouth of the lane, read from both ways along the road.
            void Entrance(){
                var go=Stand("Entrance sign",null,Circuit23.GateSign,WorldData.Heading(Circuit23.GateAlong));
                CircuitModel(go,"Entrance");
                var c=go.AddComponent<BoxCollider>();c.center=new Vector3(0,1.3f,0);c.size=new Vector3(2.9f,2.2f,.15f);
            }
            void BoardWrite(){
                if(!boardAt)return;
                var m=new Shape();
                bool result=race!=null&&raceOwn;
                int words=m.Count;
                m.Words(result?"RESULTS":"STANDINGS",new Vector3(0,3.55f,-.076f),3.4f,.3f,Ink.Yellow);
                var order=new int[Cars+1];for(int i=0;i<order.Length;i++)order[i]=i;
                System.Array.Sort(order,(a,b)=>Points[b]-Points[a]);
                for(int i=0;i<6;i++){
                    string row;
                    if(result){
                        int k=race.Order[i],id=race.Cars[k].driver;
                        row=(i+1)+" "+(id<0?Coop29Name(k):Short(id));
                    }else row=Short(order[i]==Cars?-1:order[i])+" "+Points[order[i]];
                    m.Words(row,new Vector3(0,3.15f-i*.32f,-.076f),3.4f,.22f,Ink.White);
                }
                m.Back(words);
                if(board)Object.Destroy(board);
                board=m.Mesh("results");
                boardAt.sharedMesh=board;
            }
            public static string Short(int driver){
                if(driver<0)return "YOU";
                var name=Race23.Drivers[driver].name;int space=name.IndexOf(' ');
                return space<0?name:name.Substring(0,space);
            }

            void Sounds(){
                voice=g.gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;
                beep=Tone("circuit beep",520,.14f,0);go=Tone("circuit go",1040,.4f,0);horn=Tone("circuit horn",370,1.1f,466);
                var at=Stand("Hooter",null,Circuit23.Arch,0);
                hooter=at.AddComponent<AudioSource>();hooter.playOnAwake=false;hooter.spatialBlend=1;hooter.minDistance=20;hooter.maxDistance=400;
                hooter.clip=horn;
            }
            static AudioClip Tone(string name,float hz,float seconds,float second){
                const int rate=22050;int n=(int)(seconds*rate);
                var x=new float[n];
                for(int i=0;i<n;i++){
                    float t=(float)i/rate,env=Mathf.Clamp01(t/.03f)*Mathf.Clamp01((seconds-t)/.08f);
                    float s=Mathf.Sin(t*hz*Mathf.PI*2);
                    if(second>0)s=(s+.5f*Mathf.Sin(2*t*hz*Mathf.PI*2)+Mathf.Sin(t*second*Mathf.PI*2))*.5f;
                    x[i]=s*env*.4f;
                }
                var clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(x,0);
                return clip;
            }
            void Play(AudioClip clip){if(voice&&clip&&!Valley.Muted)voice.PlayOneShot(clip,.3f);}
            public int Horns;
            void Horn(){if(hooter&&!Valley.Muted){hooter.Play();Horns++;}}
            void Wave(){waving=4;if(flag)Fx76("canvas",flag.position,.4f);}
            void Cheer(int who,bool finish=false,bool spin=false){
                if(who<0||who>=Cars||race==null)return;
                int id=race.Cars[who].driver;
                if(id<0||cars[id]==null)return;
                float best=30*30;
                int closest=-1;
                for(int i=0;i<groups.Length;i++){
                    float d=(groups[i]-cars[id].map).sqrMagnitude;
                    if(d<best){best=d;closest=i;}
                }
                if(closest<0)return;
                if(cheering<=0){
                    string cue=spin?"fx.groan82":!finish?"fx.three82":race.Cars[who].place==1?"fx.many82":"fx.ten82";
                    LifeFx82(cue,g.TownData.World(groups[closest],1.5f),.42f);
                }
                if(!spin){cheerAt=closest;cheering=2.5f;}
            }

            // ---- people
            void Places(){
                for(int i=0;i<Folk;i++){
                    var p=new Person();people[i]=p;
                    if(i<Watchers){
                        p.group=i/PerGroup;
                        p.home=Circuit23.Spots[p.group*6+i%PerGroup];
                        p.face=Circuit23.Stands[p.group].z;
                    }else if(i==Marge30){
                        p.home=Organizer30At;p.face=Circuit23.BayBearing+Mathf.PI;
                    }else if(i==Marshal){
                        p.home=Beside(1,-(Circuit23.Half+1.4f));
                        p.face=WorldData.Heading(Way(0))+Mathf.PI*.5f;
                    }else{
                        p.driver=i-FirstDriver;
                        var bay=Circuit23.Bays[p.driver];
                        // Beside the door, two by two so that they talk.
                        var along=WorldData.Direction(Circuit23.ArchBearing);
                        p.home=bay+along*(p.driver%2==0?1.25f:-1.25f);
                        p.face=Circuit23.ArchBearing+(p.driver%2==0?0:Mathf.PI);
                    }
                    p.at=p.home;p.yaw=p.face;
                }
            }
            void MakePerson(int i){
                var p=people[i];
                if(!g.folk9On||g.folk9Library==null)return;
                int hash=i*37+11,rigged=People20Body(hash,i==Marge30||(i&1)==1);
                p.root=new GameObject(i==Marge30?"Marge":i<Watchers?"Spectator":i==Marshal?"Start marshal":"Driver "+Race23.Drivers[p.driver].name).transform;
                p.root.SetParent(dress.transform,false);
                p.danny=p.driver==Danny27Race&&g.Danny27Prefab();
                p.rig=new CastRig(p.danny?g.danny27Model:g.folk9Prefabs[rigged],p.root,rigged);
                int gender=p.danny?0:g.folk9Female[rigged];
                p.rig.body.gameObject.SetActive(true);
                p.clips=g.folk9Library.sets[gender];
                p.rig.person.Wear(hash%People20Rig.Outfits);
                p.clock=i*.73f;p.shown=true;
                Put(p,0);
                if(i==Marshal)Flag(p);
                if(i==Marge30)Organizer30Vest(p);
            }
            void Flag(Person p){
                var pivot=new GameObject("Flag").transform;pivot.SetParent(p.rig.body,false);pivot.localPosition=new Vector3(.42f,1.15f,.1f);
                var m=new Shape();
                m.Box(new Vector3(0,.45f,0),new Vector3(.04f,.9f,.04f),Ink.Wood);
                for(int x=0;x<4;x++)for(int y=0;y<3;y++)
                    m.Box(new Vector3(.08f+x*.13f,.6f+y*.12f,0),new Vector3(.13f,.12f,.012f),(x+y&1)==0?Ink.White:Ink.Black);
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=Keep(m.Mesh("marshal flag"));
                pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ink;
                flag=pivot;
            }

            void Put(Person p,float dt){
                p.clock+=dt*(1+p.cheer*.6f);
                var at=g.GroundPoint(p.at);
                if(dt>0&&(p.at-g.player).sqrMagnitude>625&&!Valley.Visible(at+Vector3.up,2))return;
                var talk=p.cheer>0||p.talked>0||p.driver>=0&&Standing(p.driver^1);
                var rest=p.clips[talk?(p.driver>=0&&((int)(p.clock/6)&1)!=(p.driver&1)?"gestic_listen_neutral_01":"gestic_talk_relaxed_01"):
                    (p.group+p.driver&1)==0?"idle_neutral_01":"idle_neutral_02"];
                g.RaceSteps59(p.rig,at,p.yaw,p.clock,dt,rest,p.cheer);
#if AMHERST_TESTS
                if(dt>0&&p!=people[Marge30])crowdPoses59++;
#endif
            }
            public bool Standing(int driver){
                var c=cars[driver];
                return c!=null&&(c.mode==(int)Mode.Bay||c.mode==(int)Mode.Out&&c.delay>0);
            }

            void DressTick(float dt){
                if(!dress)return;
                if(made<Folk){MakePerson(made==0?Marge30:made-1);made++;}
                Organizer30Pose(dt);
                tape32?.Update(g.player);bales32?.Update(g.player);
                HelmetLevels();
                foreach(var filter in helmet32)if(filter){
                    var pos=filter.transform.position;
                    float dx=pos.x-g.player.x,dz=pos.z+g.player.y;
                    var mesh=dx*dx+dz*dz>18*18?distantHelmet32:helmetShape;
                    if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
                }
                for(int i=0;i<5;i++){
                    bool red=(Now==State.Count&&i<Lamps)||(Now==State.Idle||Now==State.Card)&&phase==Meet23.Phase.Grid&&i<(int)(into-10)+1;
                    bool green=Now==State.Run&&Clock<3||(Now==State.Idle||Now==State.Card)&&phase==Meet23.Phase.Race&&into<3;
                    var want=green?lampGreen:red?lampRed:lampDark;
                    if(lamps[i]&&lamps[i].sharedMaterial!=want)lamps[i].sharedMaterial=lamps[i+5].sharedMaterial=want;
                }
                if(dt<=0)return;
                // The horn sounds before every start.
                if(phase==Meet23.Phase.Grid&&into>=7&&hornedFor!=meet&&Now==State.Idle){hornedFor=meet;Horn();}
                if(waving>0)waving-=dt;
                if(cheering>0)cheering-=dt;
                if(flag)flag.localRotation=Quaternion.Euler(0,0,waving>0?-35+55*Mathf.Sin(Time.time*11):phase==Meet23.Phase.Grid?0:-150);
                if(cars[0]==null)return;
#if AMHERST_TESTS
                long start59=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                // Cars in the paddock: the driver stands beside theirs, then walks to the door and gets in.
                for(int k=0;k<Cars;k++){
                    var p=people[FirstDriver+k];
                    if(p.rig==null)continue;
                    bool out_=Standing(k);
                    p.rig.Face315Activity=!out_?Face315Reason.Driving:p.fall80!=null?Face315Reason.Hurt:Face315Reason.Address;
                    if(p.fall80!=null){
                        if(out_&&p.fall80.used&&p.fall80.age+p.fall80.down<60)continue;
                        g.Rag10End(p.fall80);p.fall80=null;
                    }
                    if(out_&&p.shown&&!g.walking&&g.chassis&&g.gore80!=2&&
                        (p.at-g.player).sqrMagnitude<12){
                        var hit80=g.chassis.transform.InverseTransformPoint(p.rig.pelvis.position);
                        var v80=g.chassis.GetPointVelocity(p.rig.pelvis.position);
                        float speed80=Vector3.Dot(v80,(p.rig.pelvis.position-g.chassis.position).normalized);
                        if(Mathf.Abs(hit80.x)<1.18f&&Mathf.Abs(hit80.z)<2.52f&&Mathf.Abs(hit80.y)<1.8f&&speed80>=11){
                            p.fall80=g.Rag10Start(p.rig,p.rig.person.female?1:0,v80*.45f,default,default);
                            if(k!=Danny27Race&&!p.danny)g.Hit80(p.fall80,k,Code80(speed80,v80,p.rig.body.right),true);
                            if(p.fall80!=null){p.rig.Face315Activity=Face315Reason.Hurt;continue;}
                        }
                    }
                    if(out_!=p.shown){
                        p.shown=out_;
                        bool seated=Danny27Place(p,cars[k],out_);
                        p.root.gameObject.SetActive(out_||seated);
                        if(out_){p.at=p.home;p.yaw=p.face;p.since=0;p.rig.steps48.Clear48();Put(p,0);}
                    }
                    var helmet=cars[k].shell.Find("race helmet");
                    bool helmetOn=!out_&&!p.root.gameObject.activeSelf;
                    if(helmet&&helmet.gameObject.activeSelf!=helmetOn)helmet.gameObject.SetActive(helmetOn);
                    if(!out_)continue;
                    if(cars[k].mode==(int)Mode.Out){
                        Vector2 door=cars[k].map+(p.home-cars[k].map)*.55f,step=door-p.at;
                        if(step.sqrMagnitude>.01f){p.at+=Vector2.ClampMagnitude(step,1.2f*dt);p.yaw=WorldData.Heading(step);}
                    }else{p.yaw=p.face;}
                    if(p.talked>0)p.talked-=dt;
                    if(g.walking&&Now==State.Idle&&talkWait<=0&&(g.player-p.at).sqrMagnitude<3*3&&cars[k].mode==(int)Mode.Bay){
                        var d=Race23.Drivers[k];
                        // After a race against the player they speak of it; Danny also remembers older ones.
                        string[] from=k==0&&DannyLost>0?DannyLines:d.before;
                        if(joinedMeet==meet&&race!=null&&raceOwn){
                            int slot=cars[k].slot;
                            if(slot>=0)from=race.Cars[slot].place<race.Cars[Coop29Me].place?d.won:d.lost;
                        }
                        Aside(p,d.name,from[lineStep++%from.Length]);
                        p.talked=4;talkWait=12;
                    }
                }
                Watch(dt);
#if AMHERST_TESTS
                crowdTicks59+=System.Diagnostics.Stopwatch.GetTimestamp()-start59;
                crowdFrames59++;
#endif
            }
#if AMHERST_TESTS
            internal long crowdTicks59,crowdPoses59,crowdFrames59;
#endif
            public int Bubbles;                 // lines said in the town's own speech bubbles, for the probe
            void Aside(Person p,string name,string text){
                var talk=Talk16Host.Instance;
                if(talk&&talk.Talk23(p.rig.body.position+Vector3.up*(p.danny?Danny27Bubble:1.85f*p.rig.stature),text,Racer76(name),p.rig.head)){Bubbles++;return;}
                Say(name,text);
            }
            static readonly string[] DannyLines={"Yo. You took one off me. I've been practicing.","There's the one who beat me. Once. Enjoy it, bro.",
                "I told everybody my tire was soft. Just go with it.","Rematch? Bet. I brought the late brakes."};

            // Shorten the interval before reaching the player so no six-frame catch-up lands at 25 m.
            internal static int RacePeriod59(float d)=>d<=625?1:d<=900?2:d<=1225?3:d<=1600?4:d<=2025?5:6;

            // Who watches the leader, cheers a pass and steps back from a car that runs wide.
            void Watch(float dt){
                int first=-1;
                if(race!=null&&race.Time>0&&!race.Over){int id=race.Cars[race.Order[0]].driver;first=id;}
                Vector2 eye=new Vector2(g.lens.transform.position.x,-g.lens.transform.position.z);
                for(int i=0;i<FirstDriver+Cars;i++){
                    var p=people[i];
                    if(p.rig==null||!p.shown||p.fall80!=null)continue;
                    float d=(p.at-g.player).sqrMagnitude;
                    int period=RacePeriod59(d);
                    p.since=Mathf.Min(.3f,p.since+dt);
                    if((Time.frameCount+i)%period!=0&&Time.frameCount-p.lastTick59<period)continue;
                    p.lastTick59=Time.frameCount;
                    if(d>625&&(p.at-eye).sqrMagnitude>170*170)continue;
                    float step=p.since;p.since=0;
                    if(i>=FirstDriver){Put(p,step);continue;}
                    if(p.group>=0){
                        p.cheer=cheering>0&&cheerAt==p.group?1:Mathf.Max(0,p.cheer-step*2);
                        bool wide=false;
                        for(int k=0;k<Cars;k++){
                            var c=cars[k];
                            if(c!=null&&c.speed>6&&Mathf.Abs(c.across)>Circuit23.Half-.3f&&(c.map-p.home).sqrMagnitude<15*15)wide=true;
                        }
                        p.back=wide?1.5f:Mathf.Max(0,p.back-step);
                        var away=-WorldData.Direction(Circuit23.Stands[p.group].z);
                        Vector2 goal=p.home+away*(p.back>0?1.4f:0),go_=goal-p.at;
                        p.at+=Vector2.ClampMagnitude(go_,1.6f*step);
                    }
                    float want=p.face;
                    if(first>=0&&cars[first]!=null&&p.group>=0)want=WorldData.Heading(cars[first].map-p.at);
                    p.yaw+=Mathf.Clamp(Mathf.DeltaAngle(p.yaw*Mathf.Rad2Deg,want*Mathf.Rad2Deg)*Mathf.Deg2Rad,-3*step,3*step);
                    Put(p,step);
                }
            }
        }
    }
}
