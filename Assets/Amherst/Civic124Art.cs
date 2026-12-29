using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal struct Civic124Hands
        {
            internal Vector3 left,right,neck,waist;
            internal Quaternion turn;
        }
        internal readonly Civic124Hands[] Civic124Cast=new Civic124Hands[3];

        partial void PoseCivic124(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(folk>2)return;
            var scene=Events16Host.Live;
            int p=scene.Civic124Phase;
            var tr=rig.body;
            var f=tr.forward;var r=tr.right;var u=Vector3.up;
            float t=Valley.Time,sway=Mathf.Sin(t*4.7f),beat=Mathf.Sin(t*2.6f);
            bool a=p is 9 or 11,b=p is 10 or 12;
            var left=f*.35f-u*.24f;
            var right=left;
            float bow=0,tilt=0;
            if(kind==40&&folk==0){
                if(p==0){
                    var ewe=scene.Civic124Ewe;
                    var toward=new Vector3(ewe.x-tr.position.x,0,-ewe.y-tr.position.z);
                    if(toward.sqrMagnitude>.1f)tr.rotation=Quaternion.LookRotation(toward);
                    f=tr.forward;r=tr.right;
                }
                bow=a?12:b?-9:13+13*beat;
                tilt=b?13*sway:5;
                right=f*.4f+u*(.08f+.16f*sway);
                left=f*.36f-r*.13f+u*(beat*.09f-.12f);
                if(a){
                    right=f*.38f+r*.19f+u*.04f;
                    left=f*.36f+r*(.3f+.09f*beat)-u*.14f;
                }
            }else if(kind==40){
                left=f*.32f-r*.23f+u*(.08f+.16f*beat);
                right=f*.32f+r*.23f+u*(.08f-.16f*beat);
                tilt=8*beat;
            }else if(kind==41&&folk==0){
                bow=12+6*beat;tilt=p is 0 or 1 or 13?18*sway:6;
                right=f*.45f-u*.16f-r*.09f;
            }else if(kind==41&&folk==1){
                right=f*.41f+u*(p is 0 or 1 or 13?.13f*sway-.1f:-.25f);
                tilt=-7*beat;
            }else if(kind==41){
                if(!b)return;
                right=f*.4f-u*.19f;left=f*.4f-u*.14f;tilt=12;
            }else if(folk==0){
                right=f*.34f+r*.17f+u*(.19f+.18f*beat);
                left=f*.31f-r*.13f-u*.13f;
                bow=a?18:0;tilt=b?14:5*beat;
            }else{
                bow=8;tilt=17;
                left=f*.37f+r*.11f-u*.24f;
                right=f*(.34f+.032f*sway)-r*(.205f+.049f*Mathf.Sin(t*15))-u*.13f;
            }
            rig.spine.rotation=Quaternion.AngleAxis(bow,r)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(tilt,r)*rig.head.rotation;
            Grip77(rig.left,rig.left.upper.position+left,-r-u,f,u,.022f);
            Grip77(rig.right,rig.right.upper.position+right,r-u,f,u,.022f);
            Civic124Cast[folk]=new Civic124Hands{
                left=Center77(rig.left,.022f),right=Center77(rig.right,.022f),
                neck=(rig.left.upper.position+rig.right.upper.position)*.5f+u*.069f,
                waist=rig.pelvis.position-f*.164f,turn=tr.rotation
            };
        }
    }

    public sealed partial class Events16Host
    {
        internal int Civic124Phase=>events16Phase;
        internal Vector2 Civic124Ewe{
            get{
                var d=(events16Home-events16At).normalized;
                return events16At+2.38f*d+1.25f*new Vector2(d.y,-d.x);
            }
        }

        // Mesh names are the Blender pivots. Repeated chairs share the same meshes.
        sealed class Civic124Stage
        {
            const string Path="Civic124/";
            readonly int kind;
            readonly string[] names;
            readonly Transform root;
            readonly Transform[] part;
            readonly Renderer[][] lod;
            readonly AudioSource[] sources=new AudioSource[3];
            readonly ResourceRequest model,inks,sound,other;
            MeshFilter[] meshes;
            Material ink;
            AudioClip cue,low;
            int built,last=-1,chorus;
            float age,next;
            bool ready;
            readonly float[] ground=new float[5];
            internal bool Visible=>ready&&root&&root.gameObject.activeSelf;
#if AMHERST_TESTS
            internal bool Ending(bool second){
                if(!Visible||!cue||kind==40&&!low)return false;
                for(int i=0;i<part.Length;i++)
                    for(int j=0;j<2;j++)if(!lod[j][i].GetComponent<MeshFilter>().sharedMesh)return false;
                bool On(int i)=>part[i].gameObject.activeSelf;
                if(kind==40)return On(13)!=second&&(second?part[12].localScale.y<.2f:part[13].localScale.y>.9f);
                if(kind==41)return On(4)!=second&&On(5)!=second&&On(6)!=second&&On(8)==second&&On(9)==second;
                if(!On(2)||!On(12))return false;
                if(second)return On(8)&&On(16)&&part[6].localEulerAngles.x>75&&part[10].localEulerAngles.x>75&&part[14].localEulerAngles.x>75;
                return !On(8)&&!On(16)&&Quaternion.Angle(part[1].localRotation,Quaternion.identity)>35&&part[5].localPosition.z>.15f;
            }
#endif
            internal Civic124Stage(int kind){
                this.kind=kind;
                string file=kind==40?"Wool":kind==41?"Cake":"Quorum";
                names=kind switch{
                    40=>new[]{"Rail","Stand","Ewe","EweHead","EweJaw","Cow","CowHead","CowJaw","Fleece","Bass","Ears","Ears","Ruff","Scarf","Tails","Tripod","Tripod","Fleece","Bass"},
                    41=>new[]{"Table","Page","Clips","Platen","Box","Lid","Thumb","Slice","Wallet","Fold"},
                    _=>new[]{"Post","Vote","Chart","Notes","Pen","Legs","Seat","Back","Frog","Legs","Seat","Back","Frog","Legs","Seat","Back","Frog"}
                };
                root=new GameObject(file).transform;
                root.SetParent(Live.transform,false);
                root.gameObject.SetActive(false);
                part=new Transform[names.Length];
                lod=new[]{new Renderer[names.Length],new Renderer[names.Length]};
                model=Resources.LoadAsync<GameObject>(Path+file);
                inks=Resources.LoadAsync<Texture2D>(Path+"Inks");
                sound=Resources.LoadAsync<AudioClip>(Path+(kind==40?"Bleat":kind==41?"Print":"Croak"));
                if(kind==40)other=Resources.LoadAsync<AudioClip>(Path+"Low");
            }
            bool Prepare(){
                if(!model.isDone||!inks.isDone||!sound.isDone||other!=null&&!other.isDone)return false;
                if(meshes==null){
                    meshes=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    ink=Valley.NewMaterial("Lit");
                    ink.SetTexture("_BaseMap",inks.asset as Texture2D);
                    ink.SetFloat("_Smoothness",.21f);
                    cue=sound.asset as AudioClip;low=other?.asset as AudioClip;
                    return false;
                }
                if(built<part.Length){
                    int end=Mathf.Min(built+2,part.Length);
                    for(;built<end;built++){
                        var pivot=part[built]=new GameObject(names[built]).transform;
                        pivot.SetParent(root,false);
                        for(int j=0;j<2;j++){
                            string key=names[built]+(j==0?"Near":"Far");
                            var go=new GameObject(key);
                            go.transform.SetParent(pivot,false);
                            var filter=go.AddComponent<MeshFilter>();
                            foreach(var source in meshes)if(source.name==key){filter.sharedMesh=source.sharedMesh;break;}
                            if(!filter.sharedMesh)Debug.LogError("Civic124 missing "+key);
                            var renderer=go.AddComponent<MeshRenderer>();
                            renderer.sharedMaterial=ink;lod[j][built]=renderer;
                        }
                        if(built<sources.Length){
                            var go=new GameObject("Cue");
                            go.transform.SetParent(root,false);
                            var s=sources[built]=go.AddComponent<AudioSource>();
                            s.playOnAwake=false;s.spatialBlend=1;s.dopplerLevel=0;
                            s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=3;s.maxDistance=29;
                        }
                    }
                    return false;
                }
                var group=root.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.12f,lod[0]),new LOD(.005f,lod[1])});
                group.localReferencePoint=Vector3.up;group.size=4;
                ready=true;return true;
            }
            internal void Hide(){
                if(!root)return;
                foreach(var s in sources)if(s)s.Stop();
                root.gameObject.SetActive(false);
                last=-1;age=next=0;chorus=0;
            }
            void Play(int slot,float x,float pitch=1,bool bass=false){
                var s=sources[slot];
                s.transform.localPosition=new Vector3(x,1,0);
                s.clip=bass?low:cue;s.pitch=pitch;
                if(s.clip&&!Valley.Muted)s.Play();
            }
            void Put(int i,Vector3 pos,Quaternion turn,bool show=true){
                var obj=part[i];
                if(obj.gameObject.activeSelf!=show)obj.gameObject.SetActive(show);
                if(show)obj.SetLocalPositionAndRotation(pos,turn);
            }
            void Place(int i,float x,float y,float z,float pitch=0,float yaw=0,float roll=0,bool show=true)=>
                Put(i,new Vector3(x,y,z),Quaternion.Euler(pitch,yaw,roll),show);
            Vector3 Local(Vector3 world)=>root.InverseTransformPoint(world);
            static float Ease(float t)=>Mathf.SmoothStep(0,1,t);
            internal void Show(Homecoming g,WorldData data,Vector2 at,Vector2 inward,int phase,int sample){
                if(!ready&&!Prepare())return;
                var turn=Quaternion.LookRotation(new Vector3(inward.x,0,-inward.y));
                root.SetPositionAndRotation(data.World(at,g.TownView.WalkLift(at)),turn);
                if(!root.gameObject.activeSelf){
                    var side=new Vector2(-inward.y,inward.x);
                    for(int i=0;i<5;i++){
                        var p=at+(i<3?side*((i-1)*2.7f):inward*2.38f+side*((i-3.5f)*2.5f));
                        ground[i]=data.Height(p)+g.TownView.WalkLift(p)-root.position.y;
                    }
                    root.gameObject.SetActive(true);
                }
                float dt=Valley.Paused?0:Valley.Dt;
                bool changed=phase!=last;
                if(changed){age=sample*.2f;next=0;chorus=0;}
                else age=Mathf.Clamp(age+dt,sample*.2f,sample*.2f+.29f);
                foreach(var s in sources)s.volume=Valley.Muted?0:.56f*MixBus.AmbienceVolume;
                if(kind==40)Farm(g,phase,changed);
                else if(kind==41)Press(g,phase,changed);
                else Meeting(g,phase,changed,dt);
                last=phase;
            }
            void Farm(Homecoming g,int p,bool changed){
                bool a=p is 9 or 11,b=p is 10 or 12;
                float t=Valley.Time;
                if(changed&&p is 4 or 7 or 9 or 10)Play(0,0,a?1.17f:b?.84f:1,p is 7 or 10);
                Place(0,0,0,0);
                Place(1,0,0,-.48f,0,0,b?Mathf.Sin(t*31)*3:0);
                for(int i=0;i<2;i++){
                    bool cow=i==1;
                    int body=2+i*3;
                    float scale=cow?1:.72f,x=cow?1.25f:-1.25f;
                    var nod=Quaternion.Euler(5*Mathf.Sin(1.8f*t+i),9*Mathf.Sin(t*.84f+i),0);
                    var skull=new Vector3(x,ground[i+3]+1.19f*scale,2.38f-.85f*scale);
                    Place(body,x,ground[i+3],2.38f);
                    Put(body+1,skull,nod);
                    float chew=cow?.021f*Mathf.Sin(5*t):.008f*Mathf.Sin(3*t);
                    Put(body+2,skull+nod*new Vector3(chew*.42f,(-.279f+chew)*scale,-.23f*scale),nod);
                    bool up=cow?p==6||b:p==3||a;
                    float lift=up?Ease(age*4):p==0?.5f+.5f*Mathf.Sin(t*3+i*Mathf.PI):0;
                    float raise=(cow?p==7:p==4)?.21f*Mathf.Sin(Mathf.PI*Ease(age*.52f)):0;
                    float card=cow?2.7f:-2.7f;
                    float y=ground[2*i];
                    Place(15+i,card,y,0);
                    Place(8+i,card,y+raise,0);
                    Place(10+i,card,y+raise+1.77f,0,154*(1-lift));
                    var farm=g.Civic124Cast[1];
                    var hold=Quaternion.Inverse(root.rotation)*farm.turn*Quaternion.Euler(0,180,0);
                    part[17+i].localScale=Vector3.one*.54f;
                    Put(17+i,Local(i==0?farm.right:farm.left)-Vector3.up*.43f,hold);
                }
                var man=g.Civic124Cast[0];
                var q=Quaternion.Inverse(root.rotation)*man.turn;
                float flatten=b?(p==12?1:Ease(age*.64f)):0;
                part[12].localScale=new Vector3(1+flatten*.48f,1-.86f*flatten,1+flatten*.48f);
                Put(12,Local(man.neck),q*Quaternion.Euler(b?8*Mathf.Sin(t*35):0,0,0));
                part[13].localScale=new Vector3(1,p==11?1:Mathf.Max(.02f,Ease(age*.38f)),1);
                Put(13,Local(man.right),Quaternion.Euler(0,0,5*Mathf.Sin(t*3)),a);
                Put(14,Local(man.waist),q);
            }
            void Press(Homecoming g,int p,bool changed){
                bool fan=p is 0 or 1 or 2 or 13,a=p is 9 or 11,b=p is 10 or 12;
                float t=Valley.Time,finish=p is 11 or 12?4:age;
                if(changed&&p is 3 or 5 or 9 or 10)Play(0,p<8?-.63f:.87f,p==3?1.5f:1);
                Place(0,0,0,0);
                var center=new Vector3(-.63f,1.391f,0);
                float wave=Mathf.Sin(t*4.7f);
                var page=Quaternion.Euler(fan?54+21*wave:0,p==5?360*Ease(age/3.6f):0,fan?8*wave:0);
                var hand=Local(g.Civic124Cast[1].right);
                if(fan||p==3)center=Vector3.Lerp(hand+page*Vector3.right*.31f,center,fan?0:Ease(age*1.9f));
                Put(1,center,page);
                Put(2,center+page*Vector3.up*.202f,page,!fan);
                float stroke=a||b?Mathf.Sin(Mathf.PI*Ease(finish*1.36f)):0;
                Place(3,.875f,1.262f-.217f*stroke,0);
                float slide=Ease((finish-.48f)*1.24f),fold=Ease((finish-1.15f)*.9f);
                float z=-.42f*slide;
                part[4].localScale=new Vector3(1,.08f+.92f*slide,1);
                Place(4,.875f,.94f,z,show:a);
                var hinge=new Vector3(.875f,.95f+slide*.15f,z+.146f);
                var lid=Quaternion.Euler(-90+77*fold,0,0);
                Put(5,hinge,lid,a);
                Put(6,hinge+lid*new Vector3(.033f,.14f,-.02f),lid,a&&finish>2.52f);
                var buyer=g.Civic124Cast[2];
                var piece=new Vector3(.25f,.94f,-.25f);
                if(b)piece=Vector3.Lerp(piece,Local(buyer.right)+Vector3.up*.044f,Ease((finish-1.83f)*.91f));
                else if(a)piece=Vector3.Lerp(piece,new Vector3(.875f,.963f,z),fold)+Vector3.up*(.23f*Mathf.Sin(fold*Mathf.PI));
                Put(7,piece,Quaternion.identity);
                var wallet=Vector3.Lerp(new Vector3(.875f,.992f,z),Local(buyer.left),Ease((finish-1.3f)*.88f));
                Put(8,wallet,Quaternion.identity,b&&finish>.55f);
                Put(9,wallet+Vector3.up*.116f,Quaternion.Euler(174*fold,0,0),b&&finish>.55f);
            }
            void Meeting(Homecoming g,int p,bool changed,float dt){
                bool a=p is 9 or 11,b=p is 10 or 12,open=p>=7&&p<=12;
                float t=Valley.Time,finish=p is 11 or 12?4:age;
                if(changed&&p is 3 or 4 or 7 or 9)Play(0,p==3?-2.7f:p==4?2.7f:0,a?.51f:1);
                if((next-=dt)<=0&&(p is 0 or 2 or 5 or 6 or 13||b)){
                    int i=b?chorus%3:p==5?2:p==6?0:(chorus%2)*2;
                    Play(i,(i-1)*2.7f,.81f+i*.23f);
                    next=b?.61f:2.35f;chorus++;
                }
                Place(0,0,0,.78f);
                part[1].localScale=Vector3.one*1.18f;
                Place(1,0,1.76f,.67f,0,0,a?-39*Ease((finish-.7f)*.91f):0);
                Place(2,0,1.42f,.64f,p==7?92*(1-Ease(age*.81f)):0,show:open);
                var man=g.Civic124Cast[1];
                var turn=Quaternion.Inverse(root.rotation)*man.turn;
                var pad=Local(man.left)+turn*Vector3.right*.055f;
                Put(3,pad,turn);
                Put(4,pad+turn*new Vector3(.045f*Mathf.Sin(t*15),.049f,.04f*Mathf.Sin(t*3)),turn*Quaternion.Euler(-19,0,-14));
                for(int i=0;i<3;i++){
                    int j=5+i*4;
                    float x=(i-1)*2.7f;
                    float z=a?.16f*Ease((finish-1.4f-i*.29f)*1.3f):0;
                    bool calling=i==0&&p is 0 or 2 or 6 or 13||i==2&&p is 0 or 2 or 5 or 13;
                    // Rock the calling back in time with its croak, alternating across the lawn.
                    float call=calling&&(p is 5 or 6||i==((chorus+1)%2)*2)?Ease((next-1.15f)*.84f):0;
                    float shake=calling||b?Mathf.Sin(31*t+i)*(.55f+.45f*Mathf.Sin(4*t+i)):0;
                    float fold=b?Ease((finish-i*.46f)*1.5f):i==1&&!open?1:i==1&&p==7?1-Ease(age):0;
                    float y=ground[i];
                    part[j].localScale=new Vector3(1,1,1-.69f*fold);
                    float hinge=z+.22f*(1-.69f*fold);
                    Place(j,x,y,z);
                    Place(j+1,x,y+.481f,hinge,fold*83);
                    Place(j+2,x,y+.476f,hinge,5*shake+24*call,0,7*shake);
                    float hop=b?.065f*Mathf.Abs(Mathf.Sin(6*t+i)):i==1&&open?.16f*Mathf.Abs(Mathf.Sin(5*t)):0;
                    float perch=b?fold:0;
                    part[j+3].localScale=Vector3.one*1.24f;
                    Place(j+3,x,y+.519f+hop+.49f*perch,z+.13f*perch,0,0,shake*5,b||i==1&&open&&fold<.45f);
                }
            }
        }
    }
}
