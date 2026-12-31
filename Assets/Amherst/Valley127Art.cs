using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void PoseValley127(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            var h=Events16Host.Live;
            float t=h.Campus124Clock,wave=Mathf.Sin(t*3.4f);
            var tr=rig.body;
            var f=tr.forward;var r=tr.right;var up=Vector3.up;
            if(act==1){Wave31(rig,Mathf.Repeat(t,1.55f));return;}
            if((kind==57&&folk==1||kind==56&&(act is 4 or 5)&&t>=2.2f)&&Events16Host.Sit215Valley(kind)){
                float sit=kind==57?1:Mathf.SmoothStep(0,1,(t-2.2f)/1.3f);
                var hip=rig.pelvis.position;
                rig.seat.Apply(.3f,1,.32f);
                tr.position+=Vector3.Lerp(hip,tr.position+up*.555f-f*.025f,sit)-rig.pelvis.position;
                if(kind==57){
                    if(act==7){
                        float fold=Mathf.SmoothStep(0,1,(t-5.3f)/1.2f);
                        rig.spine.RotateAround(rig.spine.position,r,fold*42);
                    }else if(act==2){
                        var hold=rig.head.position+f*.36f-r*.26f+up*(.07f+.035f*wave);
                        Grip77(rig.left,hold-up*.17f,-r-up,f,up,.025f);
                        h.valley127Card=Center77(rig.left,.025f)+up*.17f;
                        h.valley127Turn=tr.rotation;
                        h.valley127Frame=Time.frameCount;
                    }
                }
                return;
            }
            if(kind==58&&folk==1){
                float lift=act==5?.97f:act==7?.76f:.45f+.25f*wave;
                rig.spine.RotateAround(rig.spine.position,r,-9*lift);
                for(int i=0;i<2;i++){
                    float sign=i==0?-1:1;
                    var arm=i==0?rig.left:rig.right;
                    Grip77(arm,arm.upper.position+r*(sign*.46f)+up*(lift*.54f-.26f)+f*.17f,r*sign-up,up,f,.033f);
                }
                return;
            }
            if(act==6&&kind==56){Wave31(rig,Mathf.Repeat(t,1.55f));return;}
            rig.spine.RotateAround(rig.spine.position,r,act==3?9:4+3*wave);
            var point=rig.right.upper.position+f*.48f+r*(.11f+.09f*wave)-up*.13f;
            if(kind==57&&act==4)point=rig.head.position+f*.18f;
            Grip77(rig.right,point,r-up,f,up,.025f);
        }
    }

    public sealed partial class Events16Host
    {
        internal Vector3 valley127Card;
        internal Quaternion valley127Turn;
        internal int valley127Frame=-2;

        internal static bool Sit215Valley(int kind)=>Quest84Of(kind) is ShowValley127 s&&s.Visible;
        abstract partial class ShowValley127
        {
            readonly Dictionary<string,Transform> parts=new();
            Transform root,sticker;
            ResourceRequest labelInk,model,paint,mask;
            readonly ResourceRequest[] effects=new ResourceRequest[3];
            AudioSource audio;
            Material surface;
            MeshFilter[] filters;
            Renderer[] near,far;
            int built,high,low,previous=-1;
            float previousTime;
            string heard;
            bool ready;
            internal bool Visible=>root&&root.gameObject.activeSelf;
            internal Transform Part(string name)=>parts[name];

            // FBX objects are authored at their rest positions. Only the mesh is shared.
            bool Prepare(){
                if(root&&ready)return true;
                if(!root){
                    root=new GameObject(Title).transform;
                    root.SetParent(host.transform,false);
                    root.gameObject.SetActive(false);
                    parts.Clear();built=high=low=0;ready=false;filters=null;
                    if(kind==58)labelInk=Resources.LoadAsync<Material>("Props32Races/Circuit");
                    model=Resources.LoadAsync<GameObject>("Valley127/"+Model);
                    paint=Resources.LoadAsync<Texture2D>("Valley127/Finish");
                    mask=Resources.LoadAsync<Texture2D>("Valley127/Wear");
                    effects[0]=Resources.LoadAsync<AudioClip>("Exhibits124/Bell");
                    effects[1]=Resources.LoadAsync<AudioClip>("Exhibits124/Ratchet");
                    effects[2]=Resources.LoadAsync<AudioClip>("Exhibits124/Stamp");
                    audio=root.gameObject.AddComponent<AudioSource>();
                    audio.playOnAwake=false;audio.spatialBlend=1;audio.minDistance=4;audio.maxDistance=34;
                    return false;
                }
                if(!model.isDone||!paint.isDone||!mask.isDone||!model.asset||!paint.asset||!mask.asset)return false;
                if(filters==null){
                    filters=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    near=new Renderer[filters.Length/2];far=new Renderer[near.Length];
                    surface=Valley.NewMaterial("Lit");
                    surface.SetTexture("_BaseMap",paint.asset as Texture2D);
                    surface.SetTexture("_MetallicGlossMap",mask.asset as Texture2D);
                    surface.SetFloat("_Smoothness",1);surface.EnableKeyword("_METALLICSPECGLOSSMAP");
                    return false;
                }
                for(int n=0;n<4&&built<filters.Length;n++,built++){
                    var src=filters[built];
                    string label=src.name;
                    bool close=label.EndsWith("Near",System.StringComparison.Ordinal);
                    string key=label.Substring(0,label.Length-(close?4:3));
                    if(!parts.TryGetValue(key,out var pivot)){
                        pivot=new GameObject(key).transform;
                        pivot.SetParent(root,false);parts.Add(key,pivot);
                    }
                    var child=new GameObject(label);
                    child.transform.SetParent(pivot,false);
                    child.AddComponent<MeshFilter>().sharedMesh=src.sharedMesh;
                    var renderer=child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=surface;
                    if(close)near[high++]=renderer;else far[low++]=renderer;
                }
                if(built<filters.Length)return false;
                var lod=root.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.155f,near),new LOD(.009f,far)});
                lod.localReferencePoint=new Vector3(0,1.15f,0);lod.size=7;
                ready=true;filters=null;return true;
            }

            protected Transform Put(string key,float x,float y,float z,float roll=0,float tilt=0,float turn=0,bool show=true){
                var part=parts[key];
                if(part.gameObject.activeSelf!=show)part.gameObject.SetActive(show);
                part.SetLocalPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(tilt,turn,roll));
                return part;
            }
            protected void Sound(int index,float when){
                if(previousTime<when&&T>=when&&T-when<.32f&&effects[index].isDone&&effects[index].asset)
                    audio.PlayOneShot((AudioClip)effects[index].asset,.6f);
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(Valley.Headless||g.Events16Server||host.events16PropN==0)return;
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(host.events16SayLeft>0&&heard!=host.events16Say){
                    heard=host.events16Say;
                    var take=Voice76.Find76(heard);
                    if(take!=null){
                        int i=host.events16Who==castValley127[(kind-56)*2].name?0:1;
                        var head=g.MouthRoad84(i);
                        Voice76.Hush76(127056);
                        Voice76.Play76(take,127056,2,head?head.position:data.World(Actor(i).at,1.57f),follow:head);
                    }
                }
                if(!Prepare())return;
                audio.volume=Valley.Muted?0:MixBus.AmbienceVolume;
                root.SetPositionAndRotation(data.World(Origin,g.TownView.WalkLift(Origin)),Quaternion.Euler(0,Yaw*Mathf.Rad2Deg,0));
                if(!Visible)root.gameObject.SetActive(true);
                if(kind==58&&!sticker&&labelInk.isDone&&labelInk.asset){
                    sticker=new GameObject("BLIND").transform;
                    Scene124Letters(sticker,"BLIND",.32f,.074f,(Material)labelInk.asset);
                    sticker.SetParent(root,false);
                    sticker.SetLocalPositionAndRotation(new Vector3(0,1.45f,-.074f),Quaternion.identity);
                }
                if(previous!=Phase||previousTime>T)previousTime=-1;
                Animate(g);
                previousTime=T;previous=Phase;
            }
            internal override void Cleared(){
                if(root){
                    audio.Stop();root.gameObject.SetActive(false);
                    foreach(var part in parts.Values){
                        part.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                        part.localScale=Vector3.one;part.gameObject.SetActive(true);
                    }
                }
                found=false;previous=-1;heard=null;Voice76.Hush76(127056);
            }
        }

        sealed partial class RidgeValley127
        {
            protected override void Animate(Homecoming g){
                float wave=Phase==0?Campus124Beat(Mathf.Repeat(T,6),0,4):0;
                float open=Phase==0?.24f+.58f*wave:Phase==1?Ease(0,3):1;
                float color=Phase==0?0:Phase==1?Ease(2,5):1;
                float ring=Phase==0?wave:Phase==1?1-Ease(0,2):0;
                Put("Bell",-2.1f,1.24f+.152f*ring,.02f,ring*24*Mathf.Sin(T*12));
                Put("Relief",0,.79f,-.27f,tilt:-82*(1-open));
                Put("Notes",0,.82f,.022f,tilt:83*color,show:color<1);
                Put("Canopy",0,.83f,.06f,tilt:-80*(1-color),show:color>0);
                Put("Oak",-.98f,.83f,.4f,Phase==5?22*Mathf.Sin(T*9)*(1-Ease(1,3)):0);
                Put("Mitten",1.77f,.83f,.4f,Phase==6?14*Campus124Beat(T,0,2):0);
                float run=Phase<6?0:Phase==6?Ease(0,6):End?1-Ease(.8f,6.1f):1;
                float x=-1.45f+3.22f*run,y=1.83f+.44f*(x+2.19f)/4.37f;
                Put("Basket",x,y,.24f,3*Mathf.Sin(T*4));
                float drop=Phase==A?Ease(.1f,1.35f):0;
                Put("Apple",Mathf.Lerp(x,1.31f,drop),Mathf.Lerp(y-.31f,.897f,drop)+.23f*Campus124Beat(drop,0,1),.24f);
                Put("Paper",x,y-.31f,.24f,show:drop>.35f&&T<6.2f);
                float reveal=Phase==A?Ease(5.8f,8.1f):0;
                Put("Panorama",-.93f,1.21f,-.42f,show:reveal>0).localScale=new Vector3(Mathf.Max(.01f,reveal),1,1);
                float haul=Phase==B?Ease(.8f,6.1f):0;
                Put("Pennants",-1.35f+3.22f*haul,1.91f+.33f*haul,.24f,4*Mathf.Sin(T*5),show:haul>0);
                if(Phase==0)for(int i=0;i<24;i+=6)Sound(0,i+1);
                if(Phase==1)Sound(0,.12f);
                if(Phase==6||End)Sound(1,1);
            }
        }

        sealed partial class InspectorValley127
        {
            protected override void Animate(Homecoming g){
                float show=Phase==0?Campus124Beat(Mathf.Repeat(T,6),0,5):0;
                float extend=Phase==0?.25f+.52f*show:Phase==1?Ease(1.3f,9.7f):Phase==2?1:
                    Phase==3?1-Ease(0,1.85f):End?Ease(.6f,4.8f):0;
                // The second hinge follows the end of the first beam.
                float a=68*(1-extend)+9*extend,b=-116*(1-extend)+6*extend;
                if(Phase==A){a+=18*Ease(4,5.4f);b-=24*Ease(4,5.4f);}
                var elbow=new Vector3(-1.34f,1.13f,.14f)+Quaternion.Euler(0,0,a)*Vector3.right*1.04f;
                var palm=elbow+Quaternion.Euler(0,0,b)*Vector3.right*.751f;
                Put("Boom",-1.34f,1.13f,.14f,a);
                Put("Wrist",elbow.x,elbow.y,.26f,b);
                Put("Paw",palm.x,palm.y,.37f,b*.48f);
                float lower=Phase<3?0:Phase==3?Ease(1.85f,6):1;
                float up=End?Ease(1.3f,4.65f):0;
                float unload=End?Ease(0,1.3f):0;
                Put("Feeder",.82f-.72f*unload,1.58f-1.35f*lower,0);
                Put("Cord",.82f,2.26f,0).localScale=new Vector3(1,.37f+1.35f*(lower-up)+(Phase==B?.11f*up:0),1);
                Put("Winch",1.28f,.93f,.134f,720*(up-lower));
                Put("Finch",.82f,.22f+1.35f*up,0,show:Phase==A&&up>0);
                float glass=Phase==A?Ease(4.8f,6):0;
                Put("Glasses",palm.x,palm.y+.19f*glass,.48f,tilt:-89*(1-glass),turn:127*glass,show:glass>0);
                float flip=Phase==B?Ease(4.75f,5.53f):0;
                float fold=Phase==B?Ease(5.3f,6.65f):0;
                Put("Chair",2.35f,0,0);
                Put("Back",2.35f,.448f,-.225f,tilt:49*fold);
                var card=Put("Card",2.09f-1.27f*up,1.32f+.25f*up+.39f*Mathf.Sin(up*Mathf.PI),.35f*(1-up),
                    turn:180*flip,show:Phase!=A);
                if(!End&&Time.frameCount-host.valley127Frame<=1)
                    card.SetPositionAndRotation(host.valley127Card,host.valley127Turn);
                if(Phase==1){Sound(1,1.3f);Sound(2,9.3f);}
                if(Phase==3)Sound(1,1.9f);
                if(End){Sound(1,1.3f);Sound(2,5.2f);}
            }
        }

        sealed partial class TomValley127
        {
            protected override void Animate(Homecoming g){
                bool left=host.events16Prop[0].kind==28;
                float fold=Phase<5?0:Phase==5?Ease(1.7f,4.65f):1;
                float open=Phase<1?0:Phase==1?Ease(.3f,2.6f):1;
                Put("Crank",0,1.1f,-.31f,720*open);
                float matte=Phase==A?Ease(0,2):0;
                for(int i=0;i<2;i++){
                    bool first=left==(i==0);
                    float pull=Phase<3?0:first?Phase==3?Ease(0,2):1:Phase<5?0:Phase==5?Ease(0,2):1;
                    Put(i==0?"Sample0":"Sample1",-1.28f+.895f*i,2.053f,.166f,show:matte<1)
                        .localScale=new Vector3(1,.035f+.965f*pull,1);
                }
                Put("Matte",-.83f,2.056f,.244f,show:matte>0).localScale=new Vector3(1,Mathf.Max(.01f,matte),1);
                float exit=End?Ease(1.35f,6):0;
                float swivel=End?Ease(.1f,1.85f):0;
                float strut=Mathf.Sin(T*3.14f)*(1-fold);
                float fan=1-.73f*fold+.09f*strut;
                var turn=Quaternion.Euler(0,-96*swivel,0);
                var center=new Vector3(-.83f-2.66f*exit,.023f*Mathf.Abs(Mathf.Sin(T*8))*Campus124Beat(exit,0,1),.947f);
                Put("Bird",center.x,center.y,center.z,3*strut+6*Mathf.Sin(T*8)*Campus124Beat(exit,0,1),turn:-96*swivel);
                var tail=center+turn*new Vector3(0,.452f,-.183f);
                Put("Tail",tail.x,tail.y,tail.z,4*strut,-52*fold,-96*swivel).localScale=new Vector3(fan,1,1);
                Put("Reflection",-.83f,.656f,.08f,3*strut,show:Phase<5||T<2&&Phase==5).localScale=new Vector3(fan,1,1);
                float silk=Phase==B?Ease(1.3f,3.4f):0;
                Put("Ties",.914f,1.21f,.36f,-7*strut).localScale=new Vector3(.92f+.15f*strut,1,1);
                Put("Pleats",.91f,.88f,.25f,show:silk>0).localScale=new Vector3(Mathf.Max(.01f,silk),1,1);
                if(Phase==1)Sound(1,.31f);
                if(Phase is 3 or 5||End)Sound(2,.12f);
            }
        }
    }
}
