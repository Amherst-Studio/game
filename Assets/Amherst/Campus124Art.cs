using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        readonly CastRig[] castRigCampus124=new CastRig[2];
        partial void PoseCampus124(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if((uint)folk>=2)return;
            castRigCampus124[folk]=rig;
            var h=Events16Host.Live;
            float t=h.Campus124Clock;
            var tr=rig.body;
            var f=tr.forward;var r=tr.right;var u=Vector3.up;
            float lean=0;
            switch(act){
                case 1:
                    var seal=h.Campus124Seal();
                    rig.spine.RotateAround(rig.spine.position,r,8);
                    Grip77(rig.right,seal+u*.11f,r-u,f,u,.026f);
                    break;
                case 2:
                    float sweep=Mathf.Sin(2*t);
                    Grip77(rig.right,rig.right.upper.position+f*.48f+r*.13f-u*(.16f+.1f*sweep),r-u,f,r,.024f);
                    lean=5;break;
                case 3:lean=21;break;
                case 4:
                    var pocket=rig.pelvis.position+r*.19f+f*.12f;
                    Grip77(rig.right,pocket,r-u,-u,r,.025f);
                    lean=14+3*Mathf.Sin(t*19);break;
                case 5:lean=56*Events16Host.Campus124Beat(t,1,3.8f);break;
                case 6:
                    rig.idle.Apply(0);
                    float fold=Events16Host.Campus124Beat(t,7.96f,9.32f);
                    lean=-11*Events16Host.Campus124Beat(t,7,8)+62*fold;
                    if(fold>.1f)Reach(rig.right.upper,rig.right.lower,rig.right.wrist,rig.head.position+f*.16f-u*.06f,r-u);
                    break;
                case 7:Wave31(rig,Mathf.Repeat(t,1.55f));break;
                case 8:
                    Grip77(rig.left,rig.left.upper.position+f*.34f-r*.19f+u*.25f,-r-u,u,f,.02f);
                    break;
                case 9:case 11:
                    float reach=act==11?Mathf.Clamp01(t*.22f):.25f;
                    Grip77(rig.left,rig.left.upper.position+f*.47f+u*(.46f*reach+.07f*Mathf.Sin(t*5)),-r-u,f,u,.03f);
                    if(act==11)tr.position+=u*(.074f*reach);
                    break;
                case 10 when Events16Host.Sit215Campus(kind):
                    var hip=rig.pelvis.position;
                    rig.seat.Apply(.3f,1,.32f);
                    tr.position+=hip-rig.pelvis.position-u*.41f;
                    lean=28;break;
            }
            if(lean!=0)rig.spine.RotateAround(rig.spine.position,r,lean);
        }

        internal bool Campus124Anchor(int actor,bool crown,out Vector3 pos,out Quaternion rot){
            var rig=castRigCampus124[actor];
            pos=default;rot=Quaternion.identity;
            if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy)return false;
            var tr=rig.body;
            rot=tr.rotation;
            if(crown){
                rot=rig.head.rotation*rig.face61;
                pos=rig.head.position+rot*new Vector3(0,.155f,.015f);
            }else pos=rig.pelvis.position;
            return true;
        }
    }

    public sealed partial class Events16Host
    {
        // One nonvehicle prop carries the assembly's bearing, track number and clip time.
        internal float Campus124Clock=>events16Prop[0].speed;
        internal static float Campus124Beat(float t,float a,float b){
            float x=Mathf.InverseLerp(a,b,t);
            return Mathf.Sin(x*Mathf.PI);
        }
        static float Campus124Press(float t)=>.18f*(1-Mathf.Pow(Mathf.Max(0,Mathf.Cos(t*Mathf.PI*2)),6));
        internal Vector3 Campus124Seal(){
            var p=events16At;
            return events16Game.TownData.World(p,events16Game.TownView.WalkLift(p))+
                Quaternion.Euler(0,events16Prop[0].face*Mathf.Rad2Deg,0)*new Vector3(-1.38f,1.41f+Campus124Press(Campus124Clock),-.119f);
        }

        internal static bool Sit215Campus(int kind)=>Quest84Of(kind) is StoryCampus124 s&&s.stage?.Visible==true;
        sealed class StageCampus124
        {
            static readonly string[] counter={"Counter","Receiver","Seal","Wheel","Ribbon","Tail","Bell","Pause"};
            static readonly string[] parade={"Dolly","Straw","Track","Round","Dolly","Straw","Track","Round",
                "Dolly","Straw","Track","Round","Square","Turnip","Bronze","Leaves","Crown"};
            static readonly string[] demo={"Booth","Highrise","Curtain","Lever","Link","Loop","Wedge","Belt","Sleeve",
                "Book","Book","Book","Book","Book","Book","Book","Book"};
            readonly GameObject root;
            readonly Transform[] parts;
            readonly Renderer[] near,far;
            readonly string[] names;
            readonly ResourceRequest model,atlas;
            readonly AudioSource source;
            readonly AudioClip[] sounds=new AudioClip[3];
            MeshFilter[] meshes;
            Material enamel;
            int built,prepared,lastPhase=-1;
            float lastTime=-1;
            bool ready,broken;
            internal StageCampus124(string id){
                root=new GameObject("Campus "+id);
                root.transform.SetParent(Live.transform,false);
                root.SetActive(false);
                model=Resources.LoadAsync<GameObject>("Campus124/"+id);
                atlas=Resources.LoadAsync<Texture2D>("Campus124/Enamel");
                names=id=="stamp"?counter:id=="hay"?parade:demo;
                parts=new Transform[names.Length];
                near=new Renderer[names.Length];far=new Renderer[names.Length];
                source=root.AddComponent<AudioSource>();
                source.playOnAwake=false;source.spatialBlend=1;source.dopplerLevel=0;
                source.minDistance=4;source.maxDistance=30;
            }
            internal bool Ready(){
                if(ready)return true;
                if(broken||!model.isDone||!atlas.isDone)return false;
                if(meshes==null){
                    if(!model.asset||!atlas.asset){broken=true;Debug.LogError("Missing campus art");return false;}
                    meshes=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    enamel=Valley.NewMaterial("Lit");
                    enamel.SetTexture("_BaseMap",(Texture2D)atlas.asset);
                    enamel.SetFloat("_Smoothness",.29f);
                    return false;
                }
                if(built<names.Length){
                    int i=built++;
                    parts[i]=new GameObject(names[i]).transform;
                    parts[i].SetParent(root.transform,false);
                    near[i]=Part(i,"Near");far[i]=Part(i,"Far");
                    return false;
                }
                if(prepared<sounds.Length){
                    sounds[prepared]=Cue(prepared);
                    prepared++;return false;
                }
                var lod=root.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.118f,near),new LOD(.005f,far)});
                lod.localReferencePoint=new Vector3(0,1.28f,0);
                lod.size=names==parade?6.8f:4.25f;
                ready=true;
                return true;
            }
            Renderer Part(int i,string suffix){
                string name=names[i]+suffix;
                foreach(var src in meshes)if(src.name==name){
                    var obj=new GameObject(name);
                    obj.transform.SetParent(parts[i],false);
                    obj.AddComponent<MeshFilter>().sharedMesh=src.sharedMesh;
                    var r=obj.AddComponent<MeshRenderer>();
                    r.sharedMaterial=enamel;return r;
                }
                broken=true;Debug.LogError("Missing campus part "+name);return null;
            }
            // Two brass bells, a paper ratchet and a damped wooden knock.
            static AudioClip Cue(int id){
                int count=id==0?15435:id==1?9702:4851;
                var samples=new float[count];
                uint seed=124;
                for(int i=0;i<count;i++){
                    float t=i/22050f;
                    seed=unchecked(seed*1664525+1013904223);
                    float noise=(seed>>8)/8388608f-1;
                    float pulse=Mathf.Repeat(t,id==0?.055f:.048f);
                    float a=2*Mathf.PI*t;
                    samples[i]=id switch {
                        0=>(.28f*Mathf.Sin(a*1290)+.19f*Mathf.Sin(a*1717)+.1f*Mathf.Sin(a*2920))*
                            Mathf.Exp(-14*pulse)*Mathf.Clamp01((.7f-t)*6),
                        1=>noise*.6f*Mathf.Exp(-106*pulse)*Mathf.Clamp01((.44f-t)*24),
                        _=>(.49f*Mathf.Sin(192*a)+.32f*noise+.14f*Mathf.Sin(510*a))*Mathf.Exp(-29*t)
                    };
                }
                var clip=AudioClip.Create("Campus "+id,count,1,22050,false);
                clip.SetData(samples,0);return clip;
            }
            internal void Place(Vector3 at,float face,int phase,float t){
                root.transform.SetPositionAndRotation(at,Quaternion.Euler(0,face*Mathf.Rad2Deg,0));
                if(!root.activeSelf)root.SetActive(true);
                source.volume=Valley.Muted?0:.55f*MixBus.AmbienceVolume;
                bool changed=lastPhase!=phase;
                if(changed||lastTime>t){
                    lastTime=-.01f;
                    if(changed)source.Stop();
                }
                if(names==counter){
                    if(phase==0||phase==5){
                        for(int i=phase==0?0:3;i<(phase==0?24:10);i+=3)Sound(0,i,t);
                    }else if(phase==3||phase==6)Sound(1,0,t);
                    else if(phase==1)Sound(2,0,t);
                }else if(names==parade){
                    if(phase<=1)for(int i=0;i<24;i+=2)Sound(2,i+.4f,t);
                    if(phase>=5&&phase<=9)Sound(2,.2f,t);
                    if(phase==6)Sound(1,8,t);
                }else{
                    if(phase==3)Sound(1,0,t);
                    if(phase==1)Sound(2,.92f,t);
                    if(phase==0)for(int i=0;i<24;i+=6)Sound(2,i+1,t);
                    if(phase==5||phase==6)for(int i=0;i<6;i++)Sound(2,1.45f+i*.74f,t);
                }
                lastPhase=phase;lastTime=t;
            }
            void Sound(int i,float cue,float t){
                if(lastTime<cue&&t>=cue&&t-cue<.28f)source.PlayOneShot(sounds[i]);
            }
            internal void Put(int i,Vector3 p,float tilt=0,float turn=0,float roll=0,float height=1){
                var part=parts[i];
                part.SetLocalPositionAndRotation(p,Quaternion.Euler(tilt,turn,roll));
                part.localScale=new Vector3(1,height,1);
            }
            internal void Show(int i,bool visible){
                if(parts[i].gameObject.activeSelf!=visible)parts[i].gameObject.SetActive(visible);
            }
            internal void Wear(int i,Homecoming g,int actor,Vector3 offset,bool crown=false){
                bool seen=g.Campus124Anchor(actor,crown,out var p,out var q);
                Show(i,seen);
                if(seen)parts[i].SetPositionAndRotation(p+q*offset,q);
            }
            internal void Hide(){
                if(!root)return;
                source.Stop();root.SetActive(false);lastPhase=-1;lastTime=-1;
                for(int i=0;i<built;i++){
                    parts[i].SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    parts[i].localScale=Vector3.one;Show(i,true);
                }
            }
            internal bool Visible=>root&&root.activeSelf&&ready;
#if AMHERST_TESTS
            internal Vector3 Position(int i)=>parts[i].localPosition;
            internal bool Shown(int i)=>parts[i].gameObject.activeSelf;
#endif
        }

        abstract partial class StoryCampus124
        {
            protected float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,T));
        }

        sealed partial class StampCampus124
        {
            protected override void Animate(StageCampus124 s,Homecoming g){
                float shake=Phase==0?Mathf.Sin(T*46)*.016f:0;
                float lift=Phase==0?0:Phase==1?Ease(0,.8f):1;
                s.Put(1,new Vector3(-1.38f+.61f*lift,1.33f-.29f*lift+.47f*Mathf.Sin(lift*Mathf.PI)+shake,-.119f+.26f*lift),
                    0,35*lift,shake*280);
                s.Show(2,Phase==0);
                s.Put(2,new Vector3(-1.38f,1.41f+Campus124Press(T),-.119f));
                float feed=Phase<3?0:Phase==3?Ease(0,4):1;
                float take=Finale?Ease(0,2):0;
                s.Put(3,new Vector3(1.34f,1.38f,.02f),-720*feed+360*take);
                s.Put(4,new Vector3(1.34f,1.242f,.281f),0,0,2*Mathf.Sin(T*6)*feed,.16f+.84f*feed-.83f*take);
                s.Show(4,take<1);
                s.Wear(5,g,1,new Vector3(-.17f,.07f,.09f));
                if(Phase==5&&T>=3)s.Wear(6,g,1,new Vector3(.17f,.032f,.14f+.023f*Mathf.Sin(T*39)));
                else s.Show(6,false);
                s.Show(7,Phase>=3&&feed>.75f&&(Phase!=5||T<2));
                s.Put(7,new Vector3(Mathf.Lerp(1.34f,.48f,take),1.15f+.37f*Mathf.Sin(take*Mathf.PI),.56f-.23f*take));
            }
        }

        sealed partial class HayCampus124
        {
            readonly float[] levels=new float[3],slopes=new float[3];
            bool fitted;
            float Ground(Homecoming g,Vector2 p)=>g.TownData.Height(p)+g.TownView.WalkLift(p);
            internal override void Cleared(){
                fitted=false;
                base.Cleared();
            }
            protected override void Animate(StageCampus124 s,Homecoming g){
                // Fit stationary rails once, including when a spectator first arrives.
                if(!fitted){
                    float origin=Ground(g,At);
                    for(int i=0;i<3;i++){
                        float x=(i-1)*1.85f;
                        levels[i]=Ground(g,Point(x,0))-origin+.012f;
                        slopes[i]=(Ground(g,Point(x,.6f))-Ground(g,Point(x,-2.3f)))/2.9f;
                    }
                    fitted=true;
                }
                float chosenX=(Bale-1)*1.85f;
                bool reveal=Phase is >=3 and <=6;
                float show=reveal?(Phase==3?Ease(0,2):1):0;
                float up=Phase==5?Ease(0,2.2f):0;
                float march=0;
                for(int i=0;i<3;i++){
                    float x=(i-1)*1.85f;
                    float solo=Phase==7+i?Campus124Beat(T,0,4.4f):0;
                    float wave=Phase<=1?Campus124Beat(Mathf.Repeat(T-2*i,6),0,1.95f):0;
                    float step=Searching?.32f*Mathf.Sin(T*(Phase==10?1.31f:2.62f)+i*2):0;
                    if(Phase==6)step=-1.43f*Campus124Beat(T,1+1.52f*i,5+1.52f*i);
                    float ground=levels[i]+step*slopes[i];
                    float pitch=-Mathf.Atan(slopes[i])*Mathf.Rad2Deg;
                    if(i==Bale)march=step;
                    int n=4*i;
                    s.Put(n,new Vector3(x,.026f+ground,step));
                    float lift=i==Bale?.09f*show+1.49f*up:0;
                    s.Put(n+1,new Vector3(x,.34f+ground+lift+.17f*wave+.31f*solo,step),
                        20*wave+34*solo,0,solo*9*Mathf.Sin(T*6));
                    s.Put(n+2,new Vector3(x,levels[i],0),pitch);
                    s.Show(n+3,Phase!=0&&i!=Bale);
                    s.Put(n+3,new Vector3(x,levels[i]+.035f-1.745f*slopes[i],-1.745f),pitch);
                }
                s.Show(12,Phase!=0);
                float plinth=levels[Bale]+slopes[Bale]*march;
                s.Put(12,new Vector3(chosenX,levels[Bale]+.03f-1.745f*slopes[Bale],-1.745f),
                    -Mathf.Atan(slopes[Bale])*Mathf.Rad2Deg);
                float bow=Phase==5?39*Campus124Beat(T,3.6f,6.4f):0;
                var baseAt=new Vector3(chosenX,plinth+.36f,march);
                s.Put(13,baseAt);
                var pivot=baseAt+Vector3.up*.178f;
                s.Put(14,pivot,bow);
                s.Show(15,reveal);
                s.Put(15,pivot+Quaternion.Euler(bow,0,0)*Vector3.up*(.77f+.22f*(1-up)),bow);
                if(Phase==6)s.Wear(16,g,1,Vector3.up*((1-Ease(0,1))*.5f),true);
                else{
                    s.Show(16,Phase==5);
                    s.Put(16,pivot+Quaternion.Euler(bow,0,0)*Vector3.up*(.93f+.36f*(1-up)),bow);
                }
            }
        }

        sealed partial class TowerCampus124
        {
            protected override void Animate(StageCampus124 s,Homecoming g){
                float loop=Mathf.Repeat(T,6);
                float first=Phase==0?Mathf.SmoothStep(0,1,Mathf.Clamp01(loop))-Mathf.SmoothStep(0,1,Mathf.Clamp01(loop-4)):1;
                float second=Phase==0?0:Phase==1?Ease(0,.92f):1;
                float drop=Phase==0?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.95f,1.55f,loop))-
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,4.6f,loop)):1;
                float lift=0;
                if(Phase==6)for(int i=0;i<6;i++)lift+=.112f*Ease(1.45f+i*.74f,1.89f+i*.74f);
                float baseY=.95f-.306f*drop-.157f*second+lift;
                s.Put(1,new Vector3(0,baseY,0));
                s.Put(8,new Vector3(0,Mathf.Max(.93f,baseY),0));
                float open=Phase<3?0:Phase==3?Ease(0,1.4f):1;
                s.Put(2,new Vector3(0,.825f,-.45f),height:1-.96f*open);
                s.Show(3,open>.18f);s.Show(4,open>.18f);
                float pedal=Phase==6?-12*Mathf.Sin(Mathf.PI*2*Mathf.Min(6,Mathf.Max(0,(T-1)/.74f))):0;
                s.Put(3,new Vector3(0,.269f,-.694f),roll:pedal);
                s.Put(4,new Vector3(0,.269f,-.64f),roll:Phase==6?-80*Ease(0,1)+pedal:0);
                s.Put(5,new Vector3(.695f,.303f+.01f*pedal,-.72f-.24f*Campus124Beat(T,0,1)*(Phase==3?1:0)),roll:-10*(1-open));
                s.Show(6,Phase==5);
                s.Put(6,new Vector3(.59f,.109f,-.709f-.62f*(1-Ease(0,1))));
                s.Wear(7,g,0,new Vector3(0,.059f,0));
                for(int i=0;i<8;i++){
                    float u=i==0?first:i==1?second:Finale?Ease(.81f+.74f*(i-2),1.45f+.74f*(i-2)):0;
                    s.Show(9+i,i==0||u>0);
                    float y=baseY+1.277f+i*.091f;
                    s.Put(9+i,new Vector3((i==1?-.926f:.89f)*(1-u),Mathf.Lerp(1.012f,y,u)+.44f*Mathf.Sin(Mathf.PI*u),0),
                        0,6*Mathf.Sin(i*14),-8*Mathf.Sin(Mathf.PI*u));
                }
            }
        }
    }
}
