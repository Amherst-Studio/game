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
        sealed partial class Live23
        {
            enum Ink { White,Black,Red,Yellow,Straw,Wood,Green,Blue,Grey }
            const int Inks=9,PerGroup=5,Watchers=5*PerGroup,Marge30=Watchers+1+Race23.Most,Folk=Marge30+1,Marshal=Watchers,FirstDriver=Watchers+1;
            const int PosedAFrame=6;
            sealed class Person {
                public Transform root;public CastRig rig;public Folk9Body body;public Folk9Library.Set clips;
                public Vector2 home,at;public float face,yaw,clock,move,cheer,back,since,talked;public int group=-1,driver=-1;
                public bool shown,danny;
            }
            readonly Person[] people=new Person[Folk];
            int made,posed;
            GameObject dress;
            Material ink,lampDark,lampRed,lampGreen;
            Texture2D inks;
            Mesh helmetShape,board;
            readonly List<Mesh> shapes=new List<Mesh>();
            readonly MeshRenderer[] lamps=new MeshRenderer[5];
            Transform flag;float waving,cheering;int cheerAt=-1;
            AudioSource voice,hooter;
            AudioClip beep,go,horn;
            readonly Rally21Section[] sections_=Circuit23.Sections();
            readonly Vector2[] groups=new Vector2[5];
            int hornedFor=int.MinValue;
            readonly Folk9Pose pose=new Folk9Pose();

            Mesh Keep(Mesh m){shapes.Add(m);return m;}
            void DropShapes(){
                foreach(var m in shapes)if(m)Object.Destroy(m);
                shapes.Clear();
            }

            // ---- shapes: boxes coloured from a palette of one row, one material
            sealed class Shape
            {
                readonly List<Vector3> v=new List<Vector3>();
                readonly List<Vector2> uv=new List<Vector2>();
                readonly List<int> t=new List<int>();
                // Corners clockwise as seen from the front.
                public void Flat(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Ink ink){
                    int n=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                    var at=new Vector2(((int)ink+.5f)/Inks,.5f);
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
                // Letters of 3 by 5 dots centred at 'mid' and read from -z, no wider than 'wide'.
                public void Words(string text,Vector3 mid,float wide,float tall,Ink ink,bool byHand=false){
                    int letter=0;
                    float dot=Mathf.Min(tall/5,wide/Mathf.Max(3,text.Length*4-1));
                    float x=-(text.Length*4-1)*dot*.5f;
                    foreach(char ch in text){
                        int bits=Glyph(char.ToUpperInvariant(ch));
                        // Painted by hand, each letter sits a little high or low.
                        float shift=byHand?Mathf.Sin(++letter*2.4f)*dot*.35f:0;
                        for(int row=0;row<5;row++)for(int col=0;col<3;col++){
                            if((bits>>(14-row*3-col)&1)==0)continue;
                            float x0=mid.x+x+col*dot,x1=x0+dot,y1=mid.y+shift+(2.5f-row)*dot,y0=y1-dot,z=mid.z-.004f;
                            Flat(new Vector3(x0,y0,z),new Vector3(x0,y1,z),new Vector3(x1,y1,z),new Vector3(x1,y0,z),ink);
                        }
                        x+=4*dot;
                    }
                }
                static int Glyph(char c){
                    const string letters="ABCDEFGHIJKLMNOPQRSTUVWXYZ";
                    if(c>='0'&&c<='9')return digits[c-'0'];
                    int i=letters.IndexOf(c);
                    if(i>=0)return alphabet[i];
                    return c==':'?0x0410:c=='.'?0x0002:c=='$'?0x3C9E:c=='-'?0x01C0:0;
                }
                static readonly int[] digits={0x7B6F,0x2C97,0x73E7,0x73CF,0x5BC9,0x79CF,0x79EF,0x7249,0x7BEF,0x7BCF};
                static readonly int[] alphabet={0x2BED,0x6BAE,0x3923,0x6B6E,0x79A7,0x79A4,0x396B,0x5BED,0x7497,0x126A,0x5BAD,0x4927,0x5FED,
                    0x6B6D,0x2B6A,0x6BA4,0x2B73,0x6BAD,0x388E,0x7492,0x5B6F,0x5B6A,0x5BFD,0x5AAD,0x5A92,0x72A7};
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
                ink=Valley.NewMaterial("Lit");
                inks=new Texture2D(Inks,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                inks.SetPixels32(new[]{
                    new Color32(225,225,218,255),new Color32(24,24,26,255),new Color32(184,36,30,255),new Color32(238,190,26,255),
                    new Color32(196,160,82,255),new Color32(112,82,52,255),new Color32(34,84,58,255),new Color32(28,66,128,255),new Color32(120,122,126,255)});
                inks.Apply(false,true);
                if(ink){ink.SetTexture("_BaseMap",inks);ink.SetColor("_BaseColor",Color.white);ink.SetFloat("_Smoothness",.12f);}
                var h=new Shape();
                h.Ball(Vector3.zero,new Vector3(.14f,.145f,.155f),Ink.White);
                h.Ball(new Vector3(0,-.005f,.07f),new Vector3(.115f,.055f,.1f),Ink.Black);        // the visor
                h.Ball(new Vector3(0,-.3f,-.04f),new Vector3(.24f,.21f,.14f),Ink.Black);          // chest and shoulders
                helmetShape=Keep(h.Mesh("race helmet"));
                Arch();
                Straw();
                Signs();
                Sounds();
                Places();
                Organizer30Desk();
                made=posed=0;hornedFor=int.MinValue;
            }
            void DressDrop(){
                if(dress)Object.Destroy(dress);
                Organizer30Drop();
                for(int i=0;i<Folk;i++)people[i]=null;
                foreach(var o in new Object[]{ink,inks,lampDark,lampRed,lampGreen,beep,go,horn})if(o)Object.Destroy(o);
                if(voice)Object.Destroy(voice);
                if(board)Object.Destroy(board);
                DropShapes();
                dress=null;ink=lampDark=lampRed=lampGreen=null;inks=null;board=null;voice=hooter=null;flag=null;made=0;
            }

            void Arch(){
                Vector2 mid=Circuit23.Arch;
                float bearing=Circuit23.ArchBearing,post=Vector2.Distance(Circuit23.Posts[0],Circuit23.Posts[1])*.5f;
                var m=new Shape();
                foreach(int side in new[]{-1,1}){
                    m.Box(new Vector3(side*post,2.2f,0),new Vector3(.3f,5.2f,.3f),Ink.White);
                    for(int k=0;k<4;k++)m.Box(new Vector3(side*post,.55f+k*1.1f,0),new Vector3(.32f,.55f,.32f),Ink.Red);
                }
                m.Box(new Vector3(0,4.25f,0),new Vector3(post*2,1.1f,.18f),Ink.Blue);
                m.Words("BAY ROAD CIRCUIT",new Vector3(0,4.45f,-.1f),post*2-.6f,.42f,Ink.White);
                m.Words("START - FINISH",new Vector3(0,3.95f,-.1f),post*2-.6f,.34f,Ink.Yellow);
                var arch=Stand("Arch",Keep(m.Mesh("circuit arch")),mid,bearing);
                foreach(int side in new[]{-1,1}){
                    var c=arch.AddComponent<BoxCollider>();c.center=new Vector3(side*post,1.5f,0);c.size=new Vector3(.3f,3,.3f);
                }
                lampDark=Glow(new Color(.05f,.05f,.05f),0);lampRed=Glow(new Color(1,.1f,.05f),90);lampGreen=Glow(new Color(.15f,.9f,.3f),60);
                var l=new Shape();l.Box(Vector3.zero,new Vector3(.3f,.3f,.12f),Ink.White);
                var box=Keep(l.Mesh("start lamp"));
                for(int i=0;i<5;i++){
                    var lamp=new GameObject("Start lamp");lamp.transform.SetParent(arch.transform,false);
                    lamp.transform.localPosition=new Vector3((i-2)*.55f,3.45f,-.05f);
                    lamp.AddComponent<MeshFilter>().sharedMesh=box;
                    lamps[i]=lamp.AddComponent<MeshRenderer>();lamps[i].sharedMaterial=lampDark;
                }
            }
            static Material Glow(Color c,float nits){
                var m=Valley.NewMaterial("LitEmissive");
                if(!m)return null;
                m.SetColor("_BaseColor",c*.6f);LitGlow.Set(m,c*nits);
                return m;
            }

            // Tape and bales outside the two hairpins, tape before every group that watches.
            void Straw(){
                var tape=new Shape();var bales=new Shape();
                Vector2 origin=Circuit23.Arch;
                Vector3 o=g.GroundPoint(origin);
                var solids=new List<(Vector3 at,Quaternion turn)>();
                Vector3 Local(Vector2 p,float lift)=>g.GroundPoint(p,lift)-o;
                void Tape(float from,float to,float across){
                    for(float d=from;d+3<=to;d+=3){
                        Vector2 a=Beside(d,across),b=Beside(d+3,across);
                        Vector3 p=Local(a,.85f),q=Local(b,.85f),way=q-p;
                        if(way.sqrMagnitude<.1f)continue;
                        tape.Box((p+q)*.5f,new Vector3(.02f,.1f,way.magnitude),((int)(d/3)&1)==0?Ink.Red:Ink.White,Quaternion.LookRotation(way));
                        tape.Box(Local(a,.4f),new Vector3(.07f,1.1f,.07f),Ink.Wood);
                    }
                }
                foreach(var hairpin in new[]{new Vector2(566,654),new Vector2(736,826)}){
                    int out_=track.bend[(int)((hairpin.x+hairpin.y)*.25f)]>0?-1:1;
                    for(float d=hairpin.x+6;d<hairpin.y-4;d+=2.6f){
                        Vector2 p=Beside(d,out_*(Circuit23.Half+1));
                        var turn=Quaternion.LookRotation(new Vector3(Way(d).x,0,-Way(d).y));
                        Vector3 at=Local(p,.28f);
                        bales.Box(at,new Vector3(.6f,.6f,1.2f),Ink.Straw,turn);
                        bales.Box(at,new Vector3(.62f,.62f,.05f),Ink.Wood,turn);
                        solids.Add((at,turn));
                    }
                    Tape(hairpin.x-10,hairpin.y+10,out_*(Circuit23.Half+3.4f));
                }
                for(int i=0;i<groups.Length;i++){
                    var s=Circuit23.Stands[i];groups[i]=new Vector2(s.x,s.y);
                    float at=Project(groups[i],Nearest(groups[i]),12,out float across);
                    Tape(at-7,at+8,Mathf.Sign(across)*(Circuit23.Half+4.5f));
                }
                Stand("Tape",Keep(tape.Mesh("circuit tape")),origin,0);
                var heap=Stand("Bales",Keep(bales.Mesh("circuit bales")),origin,0);
                foreach(var s in solids){
                    var go=new GameObject("Bale");go.transform.SetParent(heap.transform,false);
                    go.transform.localPosition=s.at;go.transform.localRotation=s.turn;
                    go.AddComponent<BoxCollider>().size=new Vector3(.6f,.6f,1.2f);
                }
            }

            Vector2 BoardAt=>Circuit23.Paddock+WorldData.Direction(Circuit23.ArchBearing)*18;
            void Signs(){
                var m=new Shape();
                foreach(float x in new[]{-.9f,.9f})m.Box(new Vector3(x,.7f,0),new Vector3(.1f,1.6f,.1f),Ink.Wood);
                m.Box(new Vector3(0,1.75f,0),new Vector3(2.1f,.6f,.06f),Ink.Green);
                m.Words("PADDOCK",new Vector3(0,1.75f,-.04f),1.9f,.34f,Ink.White);
                Entrance();
                Stand("Paddock sign",Keep(m.Mesh("paddock sign")),Circuit23.Paddock-WorldData.Direction(Circuit23.ArchBearing)*17,Circuit23.ArchBearing+Mathf.PI);
                var go=Stand("Results board",null,BoardAt,Circuit23.ArchBearing+Mathf.PI);
                board=null;
                go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>().sharedMaterial=ink;
                boardAt=go.GetComponent<MeshFilter>();
                BoardWrite();
            }
            MeshFilter boardAt;
            // A hand-painted board at the mouth of the lane, read from both ways along the road.
            void Entrance(){
                var m=new Shape();
                foreach(float x in new[]{-1.25f,1.25f})m.Box(new Vector3(x,.9f,.03f),new Vector3(.12f,2.2f,.12f),Ink.Wood);
                int painted=m.Count;
                // Three planks, not quite true. The words stay between the posts, which stand in front of the planks' ends.
                for(int k=0;k<3;k++)m.Box(new Vector3((k-1)*.03f,1.22f+k*.43f,0),new Vector3(2.9f-k*.04f,.42f,.05f),Ink.White,Quaternion.Euler(0,0,(k-1)*.7f));
                m.Words("BAY ROAD",new Vector3(-.03f,2.08f,-.035f),2.25f,.34f,Ink.Red,true);
                m.Words("RACES TODAY",new Vector3(0,1.65f,-.035f),2.25f,.34f,Ink.Black,true);
                m.Words("9:30 - 19:30",new Vector3(.02f,1.22f,-.035f),2.25f,.26f,Ink.Blue,true);
                m.Back(painted);
                var go=Stand("Entrance sign",Keep(m.Mesh("entrance sign")),Circuit23.GateSign,WorldData.Heading(Circuit23.GateAlong));
                var c=go.AddComponent<BoxCollider>();c.center=new Vector3(0,1.3f,0);c.size=new Vector3(2.9f,2.2f,.15f);
            }
            void BoardWrite(){
                if(!boardAt)return;
                var m=new Shape();
                foreach(float x in new[]{-1.7f,1.7f})m.Box(new Vector3(x,.8f,0),new Vector3(.14f,1.8f,.14f),Ink.Wood);
                m.Box(new Vector3(0,2.6f,0),new Vector3(3.8f,2.4f,.08f),Ink.Black);
                bool result=race!=null&&raceOwn;
                int words=m.Count;
                m.Words(result?"RESULTS":"STANDINGS",new Vector3(0,3.55f,-.05f),3.4f,.3f,Ink.Yellow);
                var order=new int[Cars+1];for(int i=0;i<order.Length;i++)order[i]=i;
                System.Array.Sort(order,(a,b)=>Points[b]-Points[a]);
                for(int i=0;i<6;i++){
                    string row;
                    if(result){
                        int k=race.Order[i],id=race.Cars[k].driver;
                        row=(i+1)+" "+(id<0?Coop29Name(k):Short(id));
                    }else row=Short(order[i]==Cars?-1:order[i])+" "+Points[order[i]];
                    m.Words(row,new Vector3(0,3.15f-i*.32f,-.05f),3.4f,.22f,Ink.White);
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
            void Wave(){waving=4;}
            void Cheer(int who){
                if(who<0||who>=Cars||race==null)return;
                int id=race.Cars[who].driver;
                if(id<0||cars[id]==null)return;
                float best=30*30;cheerAt=-1;
                for(int i=0;i<groups.Length;i++){float d=(groups[i]-cars[id].map).sqrMagnitude;if(d<best){best=d;cheerAt=i;}}
                if(cheerAt>=0)cheering=2.5f;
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
                p.body=new Folk9Body(g.folk9Library,gender,p.rig.body,p.rig.named);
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
                p.clock+=dt;
                float side=p.cheer>0?1:0;
                var talk=p.cheer>0||p.talked>0||p.driver>=0&&Standing(p.driver^1);
                var rest=p.clips[talk?(p.driver>=0&&((int)(p.clock/6)&1)!=(p.driver&1)?"gestic_listen_neutral_01":"gestic_talk_relaxed_01"):
                    (p.group+p.driver&1)==0?"idle_neutral_01":"idle_neutral_02"];
                pose.Begin();
                pose.Add(rest,p.clock*(1+side*.6f)/rest.length,1-p.move);
                Folk9Gait.Steady(p.clips,pose,Folk9Pace,p.clock*Folk9Pace/(Folk9Gait.Cycle(p.clips,Folk9Pace)*p.body.ratio),p.move);
                pose.Apply(p.body);
                p.rig.body.SetPositionAndRotation(g.GroundPoint(p.at),Quaternion.Euler(0,p.yaw*Mathf.Rad2Deg,0));
            }
            public bool Standing(int driver){
                var c=cars[driver];
                return c!=null&&(c.mode==(int)Mode.Bay||c.mode==(int)Mode.Out&&c.delay>0);
            }

            void DressTick(float dt){
                if(!dress)return;
                if(made<Folk){MakePerson(made==0?Marge30:made-1);made++;}
                Organizer30Pose(dt);
                for(int i=0;i<5;i++){
                    bool red=(Now==State.Count&&i<Lamps)||(Now==State.Idle||Now==State.Card)&&phase==Meet23.Phase.Grid&&i<(int)(into-10)+1;
                    bool green=Now==State.Run&&Clock<3||(Now==State.Idle||Now==State.Card)&&phase==Meet23.Phase.Race&&into<3;
                    var want=green?lampGreen:red?lampRed:lampDark;
                    if(lamps[i]&&lamps[i].sharedMaterial!=want)lamps[i].sharedMaterial=want;
                }
                if(dt<=0)return;
                // The horn sounds before every start.
                if(phase==Meet23.Phase.Grid&&into>=7&&hornedFor!=meet&&Now==State.Idle){hornedFor=meet;Horn();}
                if(waving>0)waving-=dt;
                if(cheering>0)cheering-=dt;
                if(flag)flag.localRotation=Quaternion.Euler(0,0,waving>0?-35+55*Mathf.Sin(Time.time*11):phase==Meet23.Phase.Grid?0:-150);
                if(cars[0]==null)return;
                // Cars in the paddock: the driver stands beside theirs, then walks to the door and gets in.
                for(int k=0;k<Cars;k++){
                    var p=people[FirstDriver+k];
                    if(p.body==null)continue;
                    bool out_=Standing(k);
                    if(out_!=p.shown){
                        p.shown=out_;
                        bool seated=Danny27Place(p,cars[k],out_);
                        p.root.gameObject.SetActive(out_||seated);
                        if(out_){p.at=p.home;p.yaw=p.face;p.move=0;Put(p,0);}
                    }
                    var helmet=cars[k].shell.Find("race helmet");
                    bool helmetOn=!out_&&!p.root.gameObject.activeSelf;
                    if(helmet&&helmet.gameObject.activeSelf!=helmetOn)helmet.gameObject.SetActive(helmetOn);
                    if(!out_)continue;
                    if(cars[k].mode==(int)Mode.Out){
                        Vector2 door=cars[k].map+(p.home-cars[k].map)*.55f,step=door-p.at;
                        p.move=Mathf.MoveTowards(p.move,step.sqrMagnitude>.04f?1:0,dt*4);
                        if(step.sqrMagnitude>.01f){p.at+=Vector2.ClampMagnitude(step,1.2f*dt);p.yaw=WorldData.Heading(step);}
                    }else{p.move=Mathf.MoveTowards(p.move,0,dt*4);p.yaw=p.face;}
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
            }
            public int Bubbles;                 // lines said in the town's own speech bubbles, for the probe
            void Aside(Person p,string name,string text){
                var talk=Talk16Host.Instance;
                if(talk&&talk.Talk23(p.rig.body.position+Vector3.up*(p.danny?Danny27Bubble:1.85f*p.rig.stature),text)){Bubbles++;return;}
                Say(name,text);
            }
            static readonly string[] DannyLines={"Yo. You took one off me. I've been practicing.","There's the one who beat me. Once. Enjoy it, bro.",
                "I told everybody my tire was soft. Just go with it.","Rematch? Bet. I brought the late brakes."};

            // Who watches the leader, cheers a pass and steps back from a car that runs wide.
            void Watch(float dt){
                int first=-1;
                if(race!=null&&race.Time>0&&!race.Over){int id=race.Cars[race.Order[0]].driver;first=id;}
                Vector2 eye=new Vector2(g.lens.transform.position.x,-g.lens.transform.position.z);
                for(int n=0;n<PosedAFrame;n++){
                    int i=posed;posed=(posed+1)%(Marshal+1);
                    var p=people[i];
                    if(p.body==null)continue;
                    // Each is posed every few frames, with the time that has gone by since.
                    float step=Mathf.Min(.3f,Time.time-p.since);p.since=Time.time;
                    if((p.at-eye).sqrMagnitude>170*170)continue;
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
                        p.move=Mathf.MoveTowards(p.move,go_.sqrMagnitude>.03f?1:0,step*5);
                        p.at+=Vector2.ClampMagnitude(go_,1.6f*step);
                    }
                    float want=p.face;
                    if(first>=0&&cars[first]!=null&&p.group>=0)want=WorldData.Heading(cars[first].map-p.at);
                    p.yaw+=Mathf.Clamp(Mathf.DeltaAngle(p.yaw*Mathf.Rad2Deg,want*Mathf.Rad2Deg)*Mathf.Deg2Rad,-3*step,3*step);
                    Put(p,step);
                }
                // The standing drivers are few: every third frame each.
                for(int k=0;k<Cars;k++){
                    var p=people[FirstDriver+k];
                    if(p.body==null||!p.shown||(Time.frameCount+k)%3!=0||(p.at-eye).sqrMagnitude>170*170)continue;
                    float step=Mathf.Min(.3f,Time.time-p.since);p.since=Time.time;
                    Put(p,step);
                }
            }
        }
    }
}
