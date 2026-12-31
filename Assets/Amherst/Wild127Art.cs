using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void PoseWild127(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if((uint)folk>=2)return;
            var h=Events16Host.Live;
            ref var pose=ref h.exhibits124Pose[folk];
            var b=rig.body;
            Vector3 u=Vector3.up,f=b.forward,r=b.right;
            float t=h.Wild127Time,w=Mathf.Sin(t*4);
            bool second=act is 10 or 12,final=act is >=9 and <=12;
            bool sitting=kind==61&&folk==1&&(!second||t<.55f);
            float sit215=rig.steps48.seat48=Mathf.MoveTowards(rig.steps48.seat48,
                sitting&&Events16Host.Sit215Chair?1:0,4*dt);
            if(sit215>0){
                var hip=rig.pelvis.position;
                rig.seat.Apply(.3f,sit215,.32f);
                b.position+=hip-rig.pelvis.position-u*(.408f*sit215);
            }
            if(folk==0&&act==0&&kind!=61)Wave31(rig,Mathf.Repeat(t,2.4f));
            else{
                var arm=rig.right;
                var target=arm.upper.position+f*.45f-u*.21f;
                if(kind==61&&folk==0&&act<=1){
                    target+=r*.07f*w;
                    Grip77(rig.left,target-r*.08f-u*.09f,-r-u,f,u,.024f);
                }else if(kind==61&&folk==1&&second){
                    rig.spine.RotateAround(rig.spine.position,r,17);
                    target=h.Wild127World(Events16Host.HandleWild127(t));
                }else if(kind==59&&second){
                    target=h.Wild127World(folk==0?new Vector3(-2.25f,1.04f,1.57f):new Vector3(2.25f,1.1f,.4f));
                    rig.spine.RotateAround(rig.spine.position,r,9+4*w);
                }else if(kind==60&&folk==0&&final){
                    target=h.Wild127World(Events16Host.CrankWild127(t));
                }else if(final){
                    target+=u*(.39f+.15f*w)+r*.19f;
                    rig.spine.RotateAround(rig.spine.position,r,kind==59?22:7);
                }else{
                    target+=r*.17f*w+u*(.125f+.134f*w);
                    if(act is 2 or 3 or 4)target=arm.upper.position+(h.Exhibits124Target-arm.upper.position).normalized*.65f;
                }
                Grip77(arm,target,r-u,f,u,.024f);
            }
            pose.hand=Center77(rig.right,.026f);pose.left=Center77(rig.left,.025f);
            pose.face=rig.head.rotation*rig.face61;pose.head=Break61Mouth(rig,out _);
            pose.turn=b.rotation;pose.chest=Vector3.Lerp(rig.pelvis.position,rig.head.position,.49f);
            pose.frame=Time.frameCount;
        }
    }

    public sealed partial class Events16Host
    {
        internal static bool Sit215Chair=>Quest84Of(61) is ShowWild127 show&&show.Sit215Ready;
        internal float Wild127Time=>events16Prop[0].speed+(events16Phase is 11 or 12?4.6f:0);
        internal Vector3 Wild127World(Vector3 point)=>events16Game.TownData.World(events16At,events16Game.TownView.WalkLift(events16At))+
            events16Game.TownData.Orientation(events16At,events16Prop[0].face)*point;
        static float SmoothWild127(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static Quaternion SpinWild127(float t)=>Quaternion.Euler(0,0,720*SmoothWild127(t,0,3.7f));
        internal static Vector3 CrankWild127(float t)=>new Vector3(-1.31f,1.14f,.342f)+SpinWild127(t)*new Vector3(.156f,0,.122f);
        static Vector3 ScrewWild127(float t)=>new(1.29f,1.238f-.218f*SmoothWild127(t,.65f,3),-.153f);
        static Quaternion TurnWild127(float t)=>Quaternion.Euler(0,720*SmoothWild127(t,.65f,3),0);
        internal static Vector3 HandleWild127(float t)=>ScrewWild127(t)+TurnWild127(t)*new Vector3(.32f,.645f,0);

        abstract partial class ShowWild127
        {
            Transform root;
            Transform[] parts;
            MeshFilter[] filters;
            Renderer[] close,far;
            ResourceRequest model,atlas,audio;
            Material cloth;
            AudioSource source;
            string heard;
            int made,cue=-1;
            bool ready;
            Transform chair;
            internal bool Sit215Ready=>Showing&&chair&&chair.gameObject.activeInHierarchy;
            protected abstract string[] Names{get;}
            protected abstract void Animate(Homecoming g);
            internal bool Showing=>ready&&root&&root.gameObject.activeSelf;
            internal Transform Part(int i)=>parts[i];
            protected ref Exhibits124Pose Judge=>ref host.exhibits124Pose[0];
            protected Vector3 StagePoint(Vector3 point)=>root.TransformPoint(point);
            protected void Held(Transform part,Vector3 p,Quaternion q,bool visible){
                if(part.gameObject.activeSelf!=visible)part.gameObject.SetActive(visible);
                if(visible)part.SetPositionAndRotation(p,q);
            }
            protected Transform Put(int i,Vector3 p,Quaternion q=default,bool show=true){
                var part=parts[i];
                if(part.gameObject.activeSelf!=show)part.gameObject.SetActive(show);
                if(show)part.SetLocalPositionAndRotation(p,q.Equals(default(Quaternion))?Quaternion.identity:q);
                return part;
            }
            bool Prepare(){
                if(ready&&root)return true;
                if(ready){ready=false;model=null;made=0;}
                if(model==null){
                    model=Resources.LoadAsync<GameObject>(Moose?"Wild127/moose":Tenant?"Wild127/birds":"Wild127/apples");
                    atlas=Resources.LoadAsync<Texture2D>("Wild127/Swatches");
                    audio=Resources.LoadAsync<AudioClip>(Moose?"Wild127/Caster":Tenant?"Wild127/Knock":"Wild127/Roll");
                    return false;
                }
                if(!model.isDone||!atlas.isDone||!audio.isDone||!model.asset||!atlas.asset)return false;
                if(!root){
                    root=new GameObject(Title).transform;
                    root.SetParent(host.transform,false);root.gameObject.SetActive(false);
                    filters=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    cloth=Valley.NewMaterial("Lit");
                    cloth.SetTexture("_BaseMap",(Texture2D)atlas.asset);
                    cloth.SetFloat("_Smoothness",Moose?.16f:.31f);
                    parts=new Transform[Names.Length];
                    close=new Renderer[parts.Length];far=new Renderer[parts.Length];
                    source=root.gameObject.AddComponent<AudioSource>();
                    source.clip=audio.asset as AudioClip;source.playOnAwake=false;
                    source.spatialBlend=1;source.dopplerLevel=0;
                    source.minDistance=3;source.maxDistance=28;
                    return false;
                }
                if(made<parts.Length){
                    int i=made++;
                    var joint=parts[i]=new GameObject(Names[i]).transform;
                    joint.SetParent(root,false);
                    close[i]=Bind(joint,Names[i]+"Near");
                    far[i]=Bind(joint,Names[i]+"Far");
                    return false;
                }
                var group=root.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.15f,close),new LOD(.006f,far)});
                group.localReferencePoint=Vector3.up;group.size=Moose?9:4.6f;
                filters=null;ready=true;return true;
            }
            Renderer Bind(Transform joint,string name){
                foreach(var m in filters)if(m.name==name){
                    var o=new GameObject(name);
                    o.transform.SetParent(joint,false);
                    o.AddComponent<MeshFilter>().sharedMesh=m.sharedMesh;
                    var r=o.AddComponent<MeshRenderer>();
                    r.sharedMaterial=cloth;return r;
                }
                Debug.LogError("Missing Wild127 mesh "+name);return null;
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(Valley.Headless||g.Events16Server||host.events16PropN==0)return;
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(host.events16SayLeft>0&&heard!=host.events16Say){
                    heard=host.events16Say;
                    var take=Voice76.Find76(heard);
                    if(take!=null)foreach(var row in Lines)if(row.text==heard){
                        g.Routes124Voice(take,row.folk,host.events16Folk[row.folk].at);break;
                    }
                }
                if(!Prepare())return;
                source.volume=Valley.Muted?0:.5f*MixBus.AmbienceVolume;
                root.SetPositionAndRotation(data.World(At,g.TownView.WalkLift(At)),data.Orientation(At,host.events16Prop[0].face));
                if(Apple&&g.kerbside!=null){
                    if(!chair){
                        var field=g.kerbside.field;
                        const int type=(int)KerbsideKit.Kind.LawnChair;
                        chair=new GameObject("Lawn chair").transform;
                        chair.SetParent(root,false);
                        chair.gameObject.AddComponent<MeshFilter>().sharedMesh=field.Near(type);
                        chair.gameObject.AddComponent<MeshRenderer>().sharedMaterial=field.Look(type);
                    }
                    var seat=Station(1.47f,-.91f);
                    chair.SetPositionAndRotation(data.World(seat,g.TownView.WalkLift(seat)),data.Orientation(seat,WorldData.Heading(Station(1.29f,0)-seat)));
                }
                Animate(g);
                if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
                int next=Phase==0?(int)(Clock/(Tenant?2:4)):20+Phase;
                if(cue!=next){
                    cue=next;
                    if(source.clip&&(Phase==0||Phase is 1 or 3 or 4 or 5 or First or Second)){
                        source.pitch=Phase==5?.8f:1;
                        source.Play();
                    }
                }
            }
            void HideWild127(){
                if(source)source.Stop();
                if(root)root.gameObject.SetActive(false);
                heard=null;cue=-1;
                Voice76.Hush76(124043);
            }
        }

        sealed partial class MooseWild127
        {
            static readonly string[] pieces={"Coat","Head","Palms","Trolley","Hedge","Pole","Reel","Press","Jaw","Peg0","Peg1"};
            protected override string[] Names=>pieces;
            protected override void Animate(Homecoming g){
                float t=ShowTime;
                float roll=Final&&!Other?SmoothWild127(t,.1f,2.7f):0;
                float fold=Final&&!Other?SmoothWild127(t,.35f,2.45f):0;
                float press=Other?SmoothWild127(t,.3f,3.25f):0;
                float glide=Phase==0?.49f*Mathf.Sin(t*Mathf.PI*.5f):0;
                Vector3 origin=new(glide-3.63f*roll,0,2.23f*SmoothWild127(roll,.86f,1));
                var size=new Vector3(1-.77f*fold,1-.79f*fold,1-.6f*fold+.76f*press);
                var neck=origin+Vector3.Scale(new Vector3(1.08f,1.8f,0),size);
                float nod=3*Mathf.Sin(t*2)+12*Campus124Beat(t,.3f,2.5f)*(Final?1:0);
                Put(0,origin).localScale=size;
                Put(1,neck,Quaternion.Euler(0,0,-nod)).localScale=size;
                Put(2,neck+Vector3.down*(.175f*fold),Quaternion.Euler(0,-14*press,-nod+11*fold));
                Put(3,origin).localScale=new Vector3(size.x,size.y,1-.5f*fold+press);
                Put(4,Vector3.zero);
                Put(5,new Vector3(-2.25f,0,1.37f));
                Put(6,new Vector3(-2.25f,1.04f,1.37f),Quaternion.Euler(0,0,Phase==1||Final?t*165:0));
                Put(7,new Vector3(2.25f,0,.26f));
                Put(8,new Vector3(2.25f,.225f,.04f),Quaternion.Euler(32*(1-press),0,0));
                for(int i=0;i<2;i++){
                    bool done=Phase==3+i||Phase>=5;
                    Put(9+i,i==0?new Vector3(0,0,4):new Vector3(-3.9f,0,-1.5f),Quaternion.Euler(0,i==0?0:110,0))
                        .localScale=new Vector3(1,done?.58f:1,1);
                }
            }
        }

        sealed partial class TenantWild127
        {
            static readonly string[] pieces={"Lodge","Board","Shelf","Beaver","Paddle","Twig","Pin0","Pin1","Branch",
                "Thigh0","Shin0","Thigh1","Shin1","Heron","Bill","Pencil","Stand","Crank","Hat","Rail","Clip"};
            protected override string[] Names=>pieces;
            void Bone(int i,Vector3 a,Vector3 b){
                var d=b-a;
                Put(i,a,Quaternion.FromToRotation(Vector3.up,d)).localScale=new Vector3(1,d.magnitude,1);
            }
            protected override void Animate(Homecoming g){
                float t=ShowTime,up=Final&&!Other?SmoothWild127(t,.4f,3.85f):0;
                float outwards=Other?SmoothWild127(t,.1f,2.4f):0;
                float steal=Other?SmoothWild127(t,2.65f,4.15f):0;
                float open=Phase==0?0:Phase==1?SmoothWild127(t,0,3):1;
                float tap=Phase==0?Mathf.Pow(Mathf.Max(0,Mathf.Cos(Mathf.PI*t)),8):0;
                Put(0,Vector3.zero);Put(1,new Vector3(0,.81f,-.423f),Quaternion.Euler(-78*(1-open),0,0));
                Vector3 tray=new(-.225f*outwards,0,.156f*outwards);
                Put(2,new Vector3(-.641f,0,0)+tray);
                Put(3,new Vector3(-.69f,.909f,.04f)+tray,Quaternion.Euler(0,0,6*tap));
                Put(4,new Vector3(-.89f,1.029f,.04f)+tray,Quaternion.Euler(0,0,16*Mathf.Sin(t*4)));
                Put(5,new Vector3(-.47f+.087f*tap,.97f,.2f)+tray);
                // Each pin extends half the perch. The prop tag identifies the last pin.
                float extension=0;
                for(int i=0;i<2;i++){
                    bool last=host.events16Prop[0].kind==27+i;
                    float amount=Phase==3+i||Phase==5&&last?SmoothWild127(t,0,1.18f):Phase>=5?1:0;
                    extension+=amount*.5f;
                    Put(6+i,new Vector3(i==0?-1.22f:1.22f,1.46f,-.29f+.22f*amount));
                }
                var perch=new Vector3(-.48f,1.324f+.602f*up,.193f+.196f*outwards);
                Put(8,perch).localScale=new Vector3(.255f+.732f*extension,1,1);
                Put(19,new Vector3(-.48f,1.33f,.193f)).localScale=new Vector3(1,.01f+up,1);
                var body=perch+new Vector3(.014f+.73f*up+.064f*outwards,.266f+.27f*up-.26f*outwards,.026f);
                for(int j=0;j<2;j++){
                    var hip=body+new Vector3(0,0,j==0?-.05f:.05f);
                    var foot=hip-Vector3.up*(.25f+.27f*up-.125f*outwards);
                    var knee=(hip+foot)*.5f+Vector3.right*Mathf.Sqrt(Mathf.Max(0,.27f*.27f-(hip-foot).sqrMagnitude*.25f));
                    Bone(9+j*2,hip,knee);Bone(10+j*2,knee,foot);
                }
                Put(13,body);
                var pivot=body+new Vector3(-.09f,.097f,0);
                var turn=Quaternion.Euler(0,0,-27*tap-4*outwards+29*steal+4*up*Mathf.Sin(3*t));
                Put(14,pivot,turn);
                var clip=new Vector3(.096f,1.685f,.234f);
                var tip=pivot+turn*new Vector3(.584f,.32f,0);
                Put(15,Vector3.Lerp(clip,tip,Other?SmoothWild127(t,1.9f,2.45f):0),Quaternion.Euler(0,0,-72*steal));
                Put(16,Vector3.zero);
                Put(17,new Vector3(-1.31f,1.14f,.342f),Final?SpinWild127(t):Quaternion.identity);
                bool cap=g.Routes124Cap(1,out var crown,out var face);
                Held(Part(18),crown,face,cap);
                Put(20,clip);
            }
        }

        sealed partial class AppleWild127
        {
            static readonly string[] pieces={"Grader","PressFrame","Screw","Odd","Round","Lift","Post","Glass","Cider","Ribbon","Seal","Pour"};
            protected override string[] Names=>pieces;
            static Vector3 Track(float k){
                float a=k*Mathf.PI*2;
                return new Vector3(-.38f-.83f*Mathf.Cos(a),1.224f+.126f*Mathf.Cos(a),.054f+.296f*Mathf.Sin(a));
            }
            protected override void Animate(Homecoming g){
                float t=ShowTime;
                float first=Phase==3?SmoothWild127(t,0,1.45f):Phase>=5?1:0;
                float settle=Phase==3?Mathf.Max(0,t-1.45f):Phase==5?t:2;
                float lap=Phase==5?SmoothWild127(t,.1f,4.24f):Phase>=Choose?1:0;
                float win=Final&&!Other?SmoothWild127(t,.3f,2.75f):0;
                float fill=Other?SmoothWild127(t,.85f,2.92f):0;
                float lift=Other?SmoothWild127(t,3.15f,6):0;
                Put(0,Vector3.zero);Put(1,new Vector3(1.29f,.81f,-.153f));
                Put(2,ScrewWild127(Other?t:0),TurnWild127(Other?t:0));
                var odd=Vector3.Lerp(Track(lap),new Vector3(.64f,1.54f,.475f),win)+Vector3.up*(.47f*Mathf.Sin(win*Mathf.PI));
                Put(3,odd,Quaternion.Euler(14*Mathf.Sin(lap*37),0,-2160*lap-360*win));
                Vector3 start=new(-1.21f,1.35f,-.26f);
                bool polish=Phase<=1&&Judge.Seen;
                var round=Put(4,Vector3.Lerp(start,Track(-.5f*first),Mathf.Clamp01(first*6)),Quaternion.Euler(0,0,-1080*first+17*Mathf.Sin(18*settle)*Mathf.Max(0,1-settle)));
                if(polish)round.position=Vector3.Lerp((Judge.hand+Judge.left)*.5f,StagePoint(start),Phase==0?0:SmoothWild127(t,1.8f,3.6f));
                var rise=Vector3.up*(.784f*lift);
                Put(5,new Vector3(1.283f,.815f,.456f)+rise);
                Put(6,new Vector3(1.283f,.83f,.456f),Quaternion.identity,lift>0).localScale=new Vector3(1,lift*.79f,1);
                Put(7,new Vector3(1.283f,1.091f,.456f)+rise);
                Put(8,new Vector3(1.283f,1.098f,.456f)+rise,Quaternion.identity,fill>0).localScale=new Vector3(1,fill,1);
                Put(11,new Vector3(1.29f,1.272f,.379f),Quaternion.identity,fill>0&&fill<1).localScale=new Vector3(1,.8f*(1-fill),1);
                var rosette=Put(9,new Vector3(.64f,1.54f,.688f));
                var seal=Put(10,new Vector3(.64f,1.54f,.709f),Quaternion.identity,win<1||t<3.9f);
                if(Judge.Seen){
                    var chest=Judge.chest+Judge.turn*new Vector3(-.101f,.098f,.191f);
                    rosette.position=Vector3.Lerp(chest,rosette.position,win);
                    rosette.rotation=Quaternion.Slerp(Judge.turn,rosette.rotation,win);
                    seal.SetPositionAndRotation(rosette.position+rosette.forward*.021f,rosette.rotation);
                }
            }
        }
    }
}
