using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void PoseRoutes124(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(act==0)return;
            var r=rig.right;
            var f=rig.body.forward;
            var side=rig.body.right;
            float wave=Mathf.Sin(Valley.Time*4.6f);
            if(act is 1 or 3){
                var p=rig.head.position+side*.34f+f*.2f;
                Reach(r.upper,r.lower,r.wrist,p,side-Vector3.up);
                Palm64(r,f,Vector3.up);
                for(int i=0;i<5;i++){
                    if(i!=0&&i!=4&&!(act==3&&i==3))continue;
                    for(int j=0;j<3;j++)r.digits[i,j].localRotation*=Quaternion.Euler(0,-51,0);
                }
                rig.head.localRotation*=Quaternion.Euler(0,11,act==3?14:-5);
            }else if(act is 2 or 4){
                var p=r.upper.position+f*.47f+Vector3.up*(act==2?.07f+.14f*wave:-.22f);
                Reach(r.upper,r.lower,r.wrist,p,side-Vector3.up);
                Palm64(r,f,Vector3.up);
                rig.spine.localRotation*=Quaternion.Euler(act==2?0:14,0,5*wave);
            }else if(act is 5 or 6){
                if(act==5){
                    rig.left.thigh.localRotation*=Quaternion.Euler(23*wave,0,0);
                    rig.right.thigh.localRotation*=Quaternion.Euler(-23*wave,0,0);
                    rig.left.knee.localRotation*=Quaternion.Euler(-30*Mathf.Max(0,wave),0,0);
                    rig.right.knee.localRotation*=Quaternion.Euler(-30*Mathf.Max(0,-wave),0,0);
                }
                var ticket=rig.spine.position+f*.35f+Vector3.up*.16f;
                Reach(r.upper,r.lower,r.wrist,ticket+side*.08f+Vector3.up*(.06f+.06f*wave),side-Vector3.up);
                Reach(rig.left.upper,rig.left.lower,rig.left.wrist,ticket-side*.09f,-side-Vector3.up);
            }else if(act==7){
                rig.spine.localRotation*=Quaternion.Euler(26,0,7*wave);
                rig.head.localRotation*=Quaternion.Euler(21,0,0);
            }else if(act==8){
                var trainee=PerformerOdd84(0,-1);
                if(trainee==null)return;
                var target=trainee.head.position+trainee.body.right*.11f;
                rig.spine.localRotation*=Quaternion.Euler(9,0,5*wave);
                Reach(r.upper,r.lower,r.wrist,Vector3.Lerp(target,r.upper.position+f*.36f,.5f+.5f*wave),side-Vector3.up);
            }else if(kind==45&&act>=9){
                float u=Events16Host.Live.Routes124Dive;
                var pivot=rig.pelvis.position;
                f=Events16Host.Live.Routes124Forward;
                rig.body.rotation=Quaternion.LookRotation(f,Vector3.up)*Quaternion.Euler(89*Mathf.SmoothStep(0,1,u*2),0,0);
                rig.body.position+=pivot-rig.pelvis.position+Vector3.up*(1.73f*u*(1-u)-.61f*u*u);
                rig.left.upper.localRotation*=Quaternion.Euler(0,-68,67);
                r.upper.localRotation*=Quaternion.Euler(0,68,-67);
            }
        }

        internal bool Routes124Cap(int folk,out Vector3 crown,out Quaternion face){
            var rig=PerformerOdd84(folk,-1);
            crown=default;face=Quaternion.identity;
            if(rig==null)return false;
            face=rig.head.rotation*rig.face61;
            crown=rig.head.position+face*new Vector3(0,.108f,-.018f);
            return true;
        }
        internal bool Routes124Bones(int folk,out Transform left,out Transform right,out Vector3 ear){
            var rig=PerformerOdd84(folk,-1);
            left=right=null;ear=default;
            if(rig==null)return false;
            left=rig.left.ankle;right=rig.right.ankle;ear=rig.head.position+rig.body.right*.11f;
            return true;
        }
        internal void Routes124Voice(Voice76.Line76 take,int folk,Vector2 point){
            var head=PerformerOdd84(folk,-1)?.head;
            // A quick choice can start the reply before the last line ends.
            Voice76.Hush76(124043);
            Voice76.Play76(take,124043,2,head?head.position:data.World(point,1.55f),follow:head);
        }
    }

    public sealed partial class Events16Host
    {
        internal Vector3 Routes124Forward{
            get{var d=events16Goal-events16At;return new Vector3(d.x,0,-d.y).normalized;}
        }
        internal float Routes124Dive=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.5f,3.1f,events16Prop[0].speed));

        static void Scene124Letters(Transform pivot,string text,float width,float height,Material letters){
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            Props32Letters.Append(text,Vector3.zero,width,height,vertices,uv,faces);
            var mesh=new Mesh{name=text,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();
            pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=letters;
        }

        abstract partial class Routes124Story
        {
            static readonly string[] tails={
                "Board","Board","Paddle","Paddle","Counter","Page","Pass","Dial",
                "Spot0","Spot1","Spot2","Spot3","Spot4","Spot5",
                "#0","#1","#2","#3","#ANIMALS","#TRIPS","#TALLY","Raincap","Visor",
                "Spot0","Spot1","Spot2","Spot3","Spot4","Spot5"
            };
            static readonly string[] local={
                "Roller","Roller","Panel","Panel","Panel","Mitten","Cuff","Glove",
                "Depot","Signal","Punch","Ticket","Check","Check","Roller","Roller","#HADLEY","Mast","Cap"
            };
            static readonly string[] zero={
                "Door","Blind","Stand","Tray","Hat","Hoop","Coats","Shoe","Shoe","#0","#FREE",
                "Coin","Coin","Coin","Coin","Coin","Coin","Coin","Coin","Coin","Coin"
            };
            string[] Parts=>kind==43?tails:kind==44?local:zero;
            GameObject root;
            Transform[] bone;
            Material paint,letters;
            ResourceRequest model,swatch,type,cue;
            MeshFilter[] meshes;
            AudioSource source;
            int made,previous=-1;
            string spoken;
            Quaternion frame;
            Vector3 origin3;
            readonly float[] heights=new float[24];
            bool positioned;

            // The server never draws. Each client builds two pivots per frame on first sight.
            bool Prepare(){
                if(!root){
                    root=new GameObject(Title);
                    root.transform.SetParent(host.transform,false);
                    root.SetActive(false);
                    model=Resources.LoadAsync<GameObject>("Routes124/"+(kind==43?"Tails":kind==44?"Local":"Zero"));
                    swatch=Resources.LoadAsync<Texture2D>("Routes124/Enamel");
                    type=Resources.LoadAsync<Material>("Props32Races/Circuit");
                    cue=Resources.LoadAsync<AudioClip>("Routes124/"+(kind==43?"Ratchet":kind==44?"Punch":"Change"));
                    bone=new Transform[Parts.Length];made=0;positioned=false;
                    return false;
                }
                if(made==bone.Length)return true;
                if(!model.isDone||!swatch.isDone||!type.isDone||!cue.isDone)return false;
                if(made==0){
                    if(!model.asset||!swatch.asset||!type.asset||!cue.asset)return false;
                    meshes=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    paint=Valley.NewMaterial("Lit");
                    paint.SetTexture("_BaseMap",(Texture2D)swatch.asset);paint.SetFloat("_Smoothness",.27f);
                    letters=(Material)type.asset;
                    var audio=new GameObject("Mechanism");
                    audio.transform.SetParent(root.transform,false);
                    source=audio.AddComponent<AudioSource>();
                    source.playOnAwake=false;source.spatialBlend=1;source.minDistance=3;source.maxDistance=34;
                    source.clip=(AudioClip)cue.asset;
                }
                for(int i=0;i<2&&made<bone.Length;i++,made++)Build(made);
                if(made==bone.Length)meshes=null;
                return made==bone.Length;
            }
            void Build(int index){
                string name=Parts[index];
                var pivot=bone[index]=new GameObject(name).transform;
                pivot.SetParent(root.transform,false);
                if(name[0]=='#'){
                    float height=kind==45?.41f:kind==44?.079f:name.Length==2?.36f:.16f;
                    float width=kind==45?1.15f:kind==44?.414f:.88f;
                    Scene124Letters(pivot,name.Substring(1),width,height,letters);
                    return;
                }
                var levels=new LOD[2];
                for(int level=0;level<2;level++){
                    string key=name+(level==0?"Near":"Far");
                    var part=new GameObject(key);
                    part.transform.SetParent(pivot,false);
                    Mesh mesh=null;
                    foreach(var m in meshes)if(m.name==key){mesh=m.sharedMesh;break;}
                    if(!mesh)Debug.LogError("Routes124 missing "+key);
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=paint;
                    levels[level]=new LOD(level==0?.055f:.002f,new Renderer[]{renderer});
                }
                var group=pivot.gameObject.AddComponent<LODGroup>();
                group.SetLODs(levels);group.RecalculateBounds();
            }
            void Speech(Homecoming g){
                string now=host.events16SayLeft>0?host.events16Say:"";
                if(spoken==now)return;
                spoken=now;
                if(string.IsNullOrEmpty(now))return;
                var take=Voice76.Find76(now);
                if(take==null)return;
                for(int i=(kind-43)*8;i<(kind-42)*8;i++){
                    var row=Routes124Lines[i];
                    if(now==row.text){g.Routes124Voice(take,row.folk,Actor(row.folk).at);break;}
                }
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(g.Events16Server||Valley.Headless||!host.events16Prop[0].on)return;
                Speech(g);
                if(!Prepare())return;
                if(!positioned){
                    frame=Quaternion.Euler(0,WorldData.Heading(Along)*Mathf.Rad2Deg+90,0);
                    origin3=new Vector3(Start.x,0,-Start.y);
                    for(int i=0;i<heights.Length;i++){
                        var p=At(i-4);
                        heights[i]=data.Height(p)+g.TownView.WalkLift(p);
                    }
                    positioned=true;
                }
                if(kind==43)Tails(g);
                else if(kind==44)Local(g);
                else Zero(g);
                if(!root.activeSelf)root.SetActive(true);
                source.volume=Valley.Muted?0:.72f*MixBus.AmbienceVolume;
                if(previous!=Phase){
                    if(previous>=0&&Phase!=Choice&&Clock<.6f){
                        source.transform.position=data.World(host.events16Mark,1);
                        source.Play();
                    }
                    previous=Phase;
                }
            }
            internal override void Cleared(){
                if(root){
                    if(source)source.Stop();
                    root.SetActive(false);
                    for(int i=0;i<made;i++){
                        bone[i].SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        bone[i].localScale=Vector3.one;
                    }
                }
                if(spoken!=null)Voice76.Hush76(124043);
                spoken=null;positioned=false;previous=-1;
            }
            Vector3 Ground(float x,float front=0,float y=0){
                float h=Mathf.Clamp(x+4,0,heights.Length-1.001f);
                int i=(int)h;
                return origin3+frame*new Vector3(-x,Mathf.Lerp(heights[i],heights[i+1],h-i)+y,front);
            }
            void Show(int i,bool on){
                if(bone[i].gameObject.activeSelf!=on)bone[i].gameObject.SetActive(on);
            }
            void Set(int i,Vector3 p,Quaternion q){
                Show(i,true);bone[i].SetPositionAndRotation(p,q);
            }
            void Put(int i,float x,float front=0,float y=0,float roll=0,float pitch=0,float yaw=0)=>
                Set(i,Ground(x,front,y),frame*Quaternion.Euler(pitch,yaw,roll));
            void Label(int i,Vector3 p,Quaternion q)=>Set(i,p,q*Quaternion.Euler(0,180,0));
            static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

            void Cap(Homecoming g,int folk,int slot){
                if(g.Routes124Cap(folk,out var crown,out var face))Set(slot,crown,face);
                else Show(slot,false);
            }
            void Tails(Homecoming g){
                Cap(g,0,21);Cap(g,1,22);
                int p=Phase;
                float t=Clock;
                bool open=p is 2 or 5 or 8;
                int pass=p is 0 or 4?0:Mathf.Min(2,(p-1)/3);
                int board=pass==1?1:0;
                for(int i=0;i<2;i++){
                    float x=i*12;
                    Put(i,x);
                    float lift=p==0?.5f+.5f*Mathf.Sin(t*Mathf.PI)*(i==0?1:-1):open&&i==board?Ease(t,0,.38f):0;
                    Put(2+i,x,-.14f,1.48f,(i==0?1:-1)*(82-82*lift));
                }
                bool replay=p is 3 or 6 or 9;
                if(replay)Put(5,board*12,.34f,1.54f,0,180*Ease(t,0,2.8f));
                else Show(5,false);

                // Keep the magnified spot visible while the traveler turns back.
                bool returnTrip=p>=8;
                int stride=(int)(t*5)%3;
                int pose=(pass==1?0:3)+(open?stride:1);
                for(int i=0;i<6;i++)Show(8+i,i==pose&&p!=0);
                for(int i=0;i<6;i++)Show(23+i,i==pose&&open);
                if(p!=0){
                    float walk=open?Mathf.Lerp(-.28f,.28f,t/6):0;
                    float turn=returnTrip?1:p==4?Ease(t,.4f,2):0;
                    Put(8+pose,board*12+(returnTrip?-walk:walk),.227f,1.15f);
                    float across=1-2*turn;
                    bone[8+pose].localScale=new Vector3(across<0?Mathf.Min(-.04f,across):Mathf.Max(.04f,across),1,1);
                    if(open){
                        float u=Ease(t,0,5);
                        Put(23+pose,board*12,.08f+.83f*(returnTrip?1-u:u),.039f,0,-90,returnTrip?-90:90);
                        bone[23+pose].localScale=Vector3.one*.38f;
                    }
                }
                int score=p<4?0:p<7?1:p<10||p==A&&t>1.8f?2:3;
                Put(4,2.28f);
                float spin=p==A?360*Ease(t,1,2.55f):0;
                for(int i=0;i<4;i++)Show(14+i,i==score);
                Label(14+score,Ground(2.28f,.221f,1.22f),frame*Quaternion.Euler(spin,0,0));
                float flip=p>=A?360*Ease(t,0,1.6f):0;
                Put(7,2.28f,0,1.73f,0,flip);
                int label=p==B?19:p==A?18:20;
                for(int i=18;i<=20;i++)Show(i,i==label);
                Label(label,bone[7].position+bone[7].forward*.064f,bone[7].rotation);
                if(p==B){
                    var end=Ground(.12f,.345f,1.015f);
                    var start=g.Events20CastHand(1,false,0,out var hand,out _,out _)?hand:end;
                    float u=Ease(t,1,3.5f);
                    Set(6,Vector3.Lerp(start,end,u)+Vector3.up*(1.5f*u*(1-u)),frame*Quaternion.Euler(0,0,12));
                }else Show(6,false);
            }

            void Local(Homecoming g){
                int p=Phase;
                float t=Clock;
                float lead=Vector2.Dot(host.events16Prop[0].at-Start,Along);
                float span=p==0?1.8f-1.4f*Mathf.Cos(t*Mathf.PI/3):p==1?Mathf.Lerp(.4f,5.16f,Ease(t,0,8)):5.16f;
                Cap(g,0,18);
                Put(17,16,.12f);
                float align=p switch{5=>Ease(t,0,9),6 or 7 or 8=>1,9=>1-Ease(t,0,8),_=>0};
                float center=p==0?span*.5f:lead-span*.5f+.86f+align*1.72f;
                if(p==A){
                    // Each stop puts a different sleeve at the very same depot.
                    center+=1.72f*(Ease(t,2,3.2f)+Ease(t,5,6.2f));
                }else if(p==B){
                    float wind=Ease(t,.55f,2.25f);
                    center+=span*.5f*wind;span*=1-wind;
                }
                for(int i=0;i<2;i++){
                    Put(i,center+(i==0?-.5f:.5f)*span,-.18f,0,0,0,t*160);
                    Put(14+i,5+6*i,.28f);
                    bone[14+i].localScale=new Vector3(.68f,.54f,.68f);
                }
                for(int i=0;i<3;i++){
                    float x=center+(i-1)*span/3;
                    bool loose=i==2&&p<5||i==1&&p<9;
                    float flap=loose?10*Mathf.Sin(5*t+i):0;
                    if(span>.05f){
                        Put(2+i,x,-.24f,0,flap);
                        bone[2+i].localScale=new Vector3(span/5.16f,1,1);
                    }else Show(2+i,false);
                    if(p==A&&Mathf.Abs(x-15)<.16f)Put(5+i,x,.12f,1.02f,34*Mathf.Sin(t*7));
                    else Show(5+i,false);
                }
                Put(8,15,.31f);
                Label(16,Ground(15,.58f,.454f),frame);
                Put(9,16,.225f,1.76f,p==A?-60*Ease(t,0,.8f):p==B?60*Ease(t,0,.8f):0);
                bool grip=g.Events20CastHand(0,false,0,out var hand,out var turn,out _);
                if(grip&&p<Choice)Set(10,hand,turn*Quaternion.Euler(0,0,14*Mathf.Sin(t*5)));
                else Show(10,false);
                if(grip&&p==1&&t<2)Set(11,hand+turn*new Vector3(-.12f,0,.03f),turn);
                else Show(11,false);
                if(p==B&&t>2&&g.Routes124Bones(0,out var left,out var right,out _)){
                    for(int i=0;i<2;i++){
                        var foot=i==0?left:right;
                        var knee=foot.parent;
                        Set(12+i,Vector3.Lerp(knee.position,foot.position,.19f)+turn*Vector3.forward*.09f,turn);
                    }
                }else{Show(12,false);Show(13,false);}
            }

            void Zero(Homecoming g){
                int p=Phase;
                float t=Clock;
                float drop=p==B?Ease(t,0,1.05f):0;
                Put(0,0,0,0,0,0,56);
                if(drop>.01f){
                    Set(1,bone[0].TransformPoint(0,2.14f,.145f),bone[0].rotation);
                    bone[1].localScale=new Vector3(1,drop,1);
                    Label(10,bone[0].TransformPoint(0,2.14f-.248f*drop,.19f),bone[0].rotation);
                    bone[10].localScale=new Vector3(1,drop,1);
                }else{Show(1,false);Show(10,false);}
                Put(2,7);
                float reveal=p<4?0:p==4?Ease(t,0,2.2f):1;
                float tilt=p==A?Ease(t,0,2.1f):0;
                Put(3,7,0,1.03f,0,-24+24*reveal+64*tilt);
                Put(4,7,.73f);
                Put(5,9,0,0,0,0,-69);
                Put(6,10.08f,0,0,0,0,-90);
                var tray=bone[3];
                if(reveal>.6f)Label(9,tray.TransformPoint(0,0,.064f),tray.rotation);
                else Show(9,false);
                bool shoes=g.Routes124Bones(1,out var left,out var right,out _);
                for(int i=0;i<2;i++){
                    if(p==A&&shoes){
                        var foot=i==0?left:right;
                        Set(7+i,foot.position+frame*new Vector3(0,.015f,.132f),
                            frame*Quaternion.Euler(-64*Ease(t,2,3),0,0));
                    }else Show(7+i,false);
                }
                for(int i=0;i<10;i++){
                    int row=i/5,col=i%5;
                    float x=(col-2)*.21f;
                    var point=tray.TransformPoint(-Mathf.Lerp(x,row==0?.45f:-.45f,reveal),
                        Mathf.Lerp(.11f-row*.22f,(col-2)*.12f,reveal),.084f);
                    var turn=tray.rotation;
                    if(p<4&&i==9&&g.Routes124Bones(0,out _,out _,out var ear)&&
                        g.Events20CastHand(1,false,0,out var hand,out _,out _)){
                        float u=.5f+.5f*Mathf.Sin(Valley.Time*4.6f);
                        point=Vector3.Lerp(ear,hand,u);
                        turn=frame;
                    }else if(p==A){
                        float u=Ease(t,1+i*.084f,2.36f+i*.084f);
                        var hat=bone[4].position+Vector3.up*.29f;
                        point=Vector3.Lerp(point,hat,u);
                        float v=Ease(t,2.6f+i*.08f,3.64f+i*.08f);
                        if(v>0&&shoes){
                            var foot=row==0?left:right;
                            point=Vector3.Lerp(hat,foot.position+frame*new Vector3(x*.32f,.03f,.19f+col*.022f),v);
                        }
                        turn=frame*Quaternion.Euler(720*(u+v),0,0);
                    }
                    Set(11+i,point,turn);
                    bone[11+i].localScale=Vector3.one*Mathf.Lerp(1,.56f,reveal);
                }
            }
        }
    }
}
