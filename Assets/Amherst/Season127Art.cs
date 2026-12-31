using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void PoseSeason127(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if((uint)folk>=2)return;
            var host=Events16Host.Live;
            int p=host.Civic124Phase;
            float t=host.Season127Time;
            float sway=Mathf.Sin(Valley.Time*3.7f);
            bool a=p is 9 or 11,b=p is 10 or 12;
            var tr=rig.body;
            if(kind==55&&folk==0||kind==53&&folk==0&&!a||kind==53&&folk==1&&b)
                tr.rotation=host.Season127Turn;
            var f=tr.forward;var r=tr.right;var u=Vector3.up;
            Vector3 left=f*.35f-u*.22f,right=left;
            float lean=4,nod=0;
            if(kind==53){
                if(folk==0){
                    if(a){
                        right=r*.18f-u*.49f+f*.1f;
                        left=f*.35f+u*(.15f+.11f*sway);
                        lean=-7;
                    }else{
                        float lift=p==0?1:p==1?1-Mathf.SmoothStep(0,1,t*.4f):0;
                        right=f*.4f+u*(-.32f+lift*.58f);
                        left=f*.38f+u*(-.37f+lift*.31f);
                        lean=b?24*Events16Host.Campus124Beat(t,4.6f,7.2f):13*(1-lift);
                    }
                }else{
                    left=-r*.14f+f*.14f-u*.49f;
                    right=r*.19f+f*.32f+u*(.14f+.15f*sway);
                    if(b){left=-r*.46f+u*.08f;right=r*.46f+u*.08f;lean=9;}
                }
            }else if(kind==54){
                if(folk==0){
                    right+=u*(.11f+.115f*sway);
                    if(p==1)lean=25*Events16Host.Campus124Beat(t,0,3.7f);
                    if(b)nod=24;
                }else if(p==0||p==1&&t<1){
                    var lip=Break61Mouth(rig,out _)+f*.17f-u*.076f;
                    right=lip-rig.right.upper.position;
                    left=lip+f*.22f-u*.087f-rig.left.upper.position;
                    nod=-8;
                }else if(a){
                    lean=53*Events16Host.Campus124Beat(t,1.6f,6.9f);
                    right=-r*.13f+f*.25f-u*.18f;
                    left=-r*.16f-u*.52f;
                }else{
                    right=rig.head.position-rig.right.upper.position+r*.132f;
                    nod=10*sway;
                }
            }else if(folk==0){
                if(a&&Events16Host.Sit215Season(kind)){
                    float sit=Mathf.SmoothStep(0,1,(t-1.6f)*.74f);
                    var hips=rig.pelvis.position;
                    rig.seat.Apply(.3f,sit,.32f);
                    tr.position+=Vector3.Lerp(hips,host.Season127Seat,sit)-rig.pelvis.position;
                    lean=7+6*sway;right=f*.29f-u*.3f;
                }else{
                    right=r*.33f+f*.35f+u*(.14f+sway*.11f);
                    left=-r*.36f+f*.24f+u*(b?.17f:-.1f);
                    lean=-8;nod=b?19:-11;
                }
            }else{
                right=f*.46f-u*.19f-r*.1f;
                lean=b?21:9+5*sway;
                if(b)right=host.Season127Handle-rig.right.upper.position;
            }
            rig.spine.rotation=Quaternion.AngleAxis(lean,r)*rig.spine.rotation;
            rig.head.rotation=Quaternion.AngleAxis(nod,r)*rig.head.rotation;
            Grip77(rig.left,rig.left.upper.position+left,-r-u,f,u,.023f);
            Grip77(rig.right,rig.right.upper.position+right,r-u,f,u,.023f);
            Civic124Cast[folk]=new Civic124Hands{
                left=Center77(rig.left,.023f),right=Center77(rig.right,.023f),
                neck=Vector3.Lerp(rig.pelvis.position,rig.head.position,.46f)-f*.185f,turn=tr.rotation
            };
        }
    }

    public sealed partial class Events16Host
    {
        // Picture zero travels with the scene, including to observers who missed the first tap.
        internal float Season127Time=>events16Prop[0].speed+(events16Phase is 11 or 12?4.6f:0);
        internal Quaternion Season127Turn=>Quaternion.Euler(0,events16Prop[0].face*Mathf.Rad2Deg,0);
        internal float Season127Roll=>Mathf.SmoothStep(0,1,(Season127Time-1.19f)*.32f);
        Vector3 Season127Point(Vector3 local)=>events16Game.TownData.World(events16At,events16Game.TownView.WalkLift(events16At))+
            events16Game.TownData.Orientation(events16At,events16Prop[0].face)*local;
        internal Vector3 Season127Seat=>Season127Point(new Vector3(0,.566f,-.862f));
        internal Vector3 Season127Handle=>Season127Point(new Vector3(.804f+2.07f*Season127Roll,.756f,-.952f));

        internal static bool Sit215Season(int kind)=>Quest84Of(kind) is Season127Story s&&s.Sit215Ready;
        abstract partial class Season127Story
        {
            readonly Dictionary<string,Transform> parts=new();
            readonly ResourceRequest[] cues=new ResourceRequest[4];
            ResourceRequest labelInk,prefab,grain,finish;
            Transform root,tag;
            AudioSource source;
            Material paint;
            Renderer[] imported,near,far;
            int index,high,low,previous=-1;
            bool ready;
            internal bool Sit215Ready=>ready&&root&&root.gameObject.activeInHierarchy;
            string spoken;
            float T=>host.Season127Time;
            bool A=>Phase is First or ReplyA;
            bool B=>Phase is Second or ReplyB;
            static float Ease(float t)=>Mathf.SmoothStep(0,1,t);

            // Keep the imported meshes. Pair four renderers per frame and share one material.
            bool Prepare(){
                if(ready&&root)return true;
                if(prefab==null){
                    if(kind==54)labelInk=Resources.LoadAsync<Material>("Props32Races/Circuit");
                    prefab=Resources.LoadAsync<GameObject>("Season127/"+Model);
                    grain=Resources.LoadAsync<Texture2D>("Season127/Grain");
                    finish=Resources.LoadAsync<Texture2D>("Season127/Finish");
                    cues[0]=Resources.LoadAsync<AudioClip>("Exhibits124/Ratchet");
                    cues[1]=Resources.LoadAsync<AudioClip>("Exhibits124/Stamp");
                    cues[2]=Resources.LoadAsync<AudioClip>("Exhibits124/Bell");
                    if(kind==54)cues[3]=Resources.LoadAsync<AudioClip>("Season127/Page");
                    return false;
                }
                if(!prefab.isDone||!grain.isDone||!finish.isDone||!prefab.asset||!grain.asset||!finish.asset)return false;
                if(!root){
                    ready=false;parts.Clear();index=high=low=0;
                    root=Object.Instantiate((GameObject)prefab.asset,host.transform,false).transform;
                    root.gameObject.SetActive(false);
                    root.localScale=Vector3.one;
                    imported=root.GetComponentsInChildren<MeshRenderer>(true);
                    near=new Renderer[imported.Length/2];far=new Renderer[near.Length];
                    if(!paint){
                        paint=Valley.NewMaterial("Lit");
                        paint.SetTexture("_BaseMap",grain.asset as Texture);
                        paint.SetTexture("_MetallicGlossMap",finish.asset as Texture);
                        paint.EnableKeyword("_METALLICSPECGLOSSMAP");
                        paint.SetFloat("_Smoothness",1);
                    }
                    source=root.gameObject.AddComponent<AudioSource>();
                    source.playOnAwake=false;source.spatialBlend=1;source.dopplerLevel=0;
                    source.minDistance=2.8f;source.maxDistance=28;
                    return false;
                }
                for(int i=0;i<4&&index<imported.Length;i++,index++){
                    Renderer renderer=imported[index];
                    string name=renderer.name;
                    bool detail=name.EndsWith("Near",System.StringComparison.Ordinal);
                    string key=name.Substring(0,name.Length-(detail?4:3));
                    if(!parts.TryGetValue(key,out var pivot)){
                        pivot=new GameObject(key).transform;
                        pivot.SetParent(root,false);parts.Add(key,pivot);
                    }
                    var tr=renderer.transform;
                    tr.SetParent(pivot,false);tr.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    tr.localScale=Vector3.one;
                    renderer.sharedMaterial=paint;
                    if(detail)near[high++]=renderer;else far[low++]=renderer;
                }
                if(index<imported.Length)return false;
                var lod=root.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.17f,near),new LOD(.009f,far)});
                lod.localReferencePoint=Vector3.up;lod.size=7;
                ready=true;return true;
            }
            void Cue(int i){
                if(cues[i].isDone&&cues[i].asset is AudioClip clip)source.PlayOneShot(clip);
            }
            internal override void Draw(Homecoming g,WorldData data){
                if(Valley.Headless||g.Events16Server)return;
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(host.events16SayLeft>0&&spoken!=host.events16Say){
                    spoken=host.events16Say;
                    var take=Voice76.Find76(spoken);
                    if(take!=null)foreach(var line in Lines)if(line.text==spoken){
                        g.Routes124Voice(take,line.folk,host.events16Folk[line.folk].at);break;
                    }
                }
                if(!Prepare())return;
                source.volume=Valley.Muted?0:.46f*MixBus.AmbienceVolume;
                root.SetPositionAndRotation(data.World(At,g.TownView.WalkLift(At)),data.Orientation(At,host.events16Prop[0].face));
                if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
                if(Phase!=previous){
                    previous=Phase;
                    if(T<.65f){
                        if(Phase is 1 or 3 or 4 or 7)Cue(kind==55?1:0);
                        if(Phase is First or Second)Cue(kind==54&&A?3:B?0:2);
                    }
                }
                if(kind==53)Sleigh(g);
                else if(kind==54)Library(g);
                else Exhibit();
            }
            internal override void Cleared(){
                if(source)source.Stop();
                if(root)root.gameObject.SetActive(false);
                previous=-1;spoken=null;
                Voice76.Hush76(124043);
                base.Cleared();
            }

            Transform Put(string name,Vector3 at,Quaternion turn,bool visible=true){
                var tr=parts[name];
                if(visible)tr.SetLocalPositionAndRotation(at,turn);
                if(tr.gameObject.activeSelf!=visible)tr.gameObject.SetActive(visible);
                return tr;
            }
            float Travel(int sign){
                if(Phase is 0 or 1 or 2 or Listening)return 0;
                if(Phase is 3 or 4 or 5 or 6){
                    if((sign<0)!=(Phase is 3 or 5))return 0;
                    return Phase<5?Ease(T*.8f):1;
                }
                if(Phase==7&&Vector2.Dot(host.events16Goal-At,End(sign)-At)>0)return Ease(T*.8f);
                return 1;
            }
            void Sleigh(Homecoming g){
                var captain=g.Civic124Cast[0];var tailor=g.Civic124Cast[1];
                var inv=Quaternion.Inverse(root.rotation);
                var turn=inv*tailor.turn;
                float up=Phase==0?1:Phase==1?1-Ease(T*.38f):0;
                float fold=A?Ease(T*.69f):0;
                float wings=B?Ease(T*.48f):0;
                float flap=12*Mathf.Sin(T*4)*wings;
                var level=Quaternion.Euler(0,0,(-78+3*Mathf.Sin(Valley.Time*2))*up);
                var pivot=new Vector3(-1.05f*up,.994f+1.05f*up+.62f*Mathf.Sin(up*Mathf.PI),-.175f*up);
                var back=root.InverseTransformPoint(tailor.neck);
                var hand=root.InverseTransformPoint(captain.right);
                var grip=inv*captain.turn*Quaternion.Euler(0,90,0);
                Put("Bag",root.InverseTransformPoint(tailor.left),turn,!B||wings<.65f);
                Put("Fan",root.InverseTransformPoint(tailor.right),turn*Quaternion.Euler(0,0,24*Mathf.Sin(Valley.Time*4)),!B||wings<.65f);
                Put("Harness",back,turn,wings>.55f);
                Put("Case",hand,grip,fold>=.98f);
                for(int sign=-1;sign<=1;sign+=2){
                    bool left=sign<0;
                    float released=Travel(sign);
                    var hub=Vector3.Lerp(pivot,back,wings)+Vector3.up*(.68f*Mathf.Sin(wings*Mathf.PI));
                    var rot=Quaternion.Slerp(level,turn*Quaternion.Euler(0,0,sign*(27+flap))*Quaternion.Euler(76,0,0),wings);
                    if(A){
                        hub=Vector3.Lerp(hub,hand-grip*Vector3.up*.36f,fold);
                        rot=Quaternion.Slerp(level,grip*Quaternion.Euler(0,0,sign*82)*Quaternion.Euler(90,0,0),fold);
                    }
                    float size=1-.74f*fold;
                    var deck=Put(left?"DeckL":"DeckR",hub,rot,fold<.98f);
                    deck.localScale=Vector3.one*size;
                    var runner=Put(left?"SkiL":"SkiR",hub+rot*Vector3.up*(released*.192f*size),rot,fold<.98f);
                    runner.localScale=deck.localScale;
                    Put(left?"ClipL":"ClipR",hub+rot*new Vector3(1.56f*sign,.007f,.34f)*size,
                        rot*Quaternion.Euler(0,0,sign*102*released),fold<.7f);
                }
            }
            void Library(Homecoming g){
                float extend=Phase==0?0:Phase==1?Ease(T*.46f):1;
                Vector3 slide=Vector3.back*(.61f*(1-extend));
                var shelf=Put("Shelf",slide,Quaternion.identity);
                if(!tag&&labelInk.isDone&&labelInk.asset){
                    tag=new GameObject("REUNION").transform;
                    Scene124Letters(tag,"REUNION",.32f,.074f,(Material)labelInk.asset);
                    tag.SetParent(shelf,false);
                    tag.SetLocalPositionAndRotation(new Vector3(.852f,1.862f,.206f),Quaternion.Euler(0,180,0));
                }
                for(int sign=-1;sign<=1;sign+=2){
                    float lockIn=Travel(sign);
                    float yaw=sign*(1-lockIn)*(64-18*extend+3*Mathf.Sin(Valley.Time*3));
                    Put(sign<0?"WallL":"WallR",slide+new Vector3(sign*1.256f,.911f,.154f),Quaternion.Euler(0,yaw,0));
                }
                var roadie=g.Civic124Cast[1];
                float mount=Phase==0?0:Phase==1?Ease((T-1)*.48f):1;
                float aim=A||B?Ease(T*.87f):0;
                var horn=Vector3.Lerp(root.InverseTransformPoint(roadie.right),slide+new Vector3(0,1.22f,.292f),mount);
                var turn=Quaternion.Slerp(Quaternion.Inverse(root.rotation)*roadie.turn,
                    Quaternion.Euler((B?32:12)*aim,A?-59*aim:0,0),mount);
                Put("Horn",horn,turn);
                float page=A?Ease((T-.62f)*2):0;
                Put("Page",slide+new Vector3(-.46f,1.028f,.35f),Quaternion.Euler(0,0,87-174*page));
                float push=B?Ease((T-1)*.9f):0;
                Put("Book",slide+new Vector3(0,.69f,.555f-.48f*push),Quaternion.identity,B&&push<.85f);
                Put("Flap",slide+new Vector3(0,.751f,.355f),Quaternion.Euler(B?82*Campus124Beat(T,.95f,2.29f):0,0,0));
                float feed=B?Ease((T-2.12f)*1.33f):0;
                var paper=Put("Ribbon",new Vector3(0,.612f,.381f),Quaternion.Euler(-68-7*Campus124Beat(T,2.1f,3),0,0),feed>0);
                paper.localScale=new Vector3(1,feed,1);
            }
            void Exhibit(){
                float open=Phase==0?0:Phase==1?Ease(T*.71f):1;
                float fold=A||B?Ease(T*.72f):0;
                float roll=B?host.Season127Roll:0;
                float flip=B?Ease((T-2.4f)*.47f):0;
                float angle=-9*(1-open)+180*flip;
                var tilt=Quaternion.Euler(angle,0,0);
                var hinge=Vector3.up*.974f;
                Put("Board",hinge,tilt);
                float hide=B?Ease(T*.56f):0;
                var book=Put("Accounts",hinge+tilt*new Vector3(0,.096f,-.167f),tilt,hide<1);
                book.localScale=new Vector3(1,1-hide,1);
                Put("Cover",hinge+tilt*new Vector3(0,.178f-.08f*hide,-.36f),
                    tilt*Quaternion.Euler(-99*open*(1-hide),0,0),hide<1);
                for(int i=0;i<4;i++){
                    int sign=i%2==0?-1:1;
                    float lockIn=i<2?Travel(sign):1;
                    float x=sign*(i<2?1.16f-.18f*lockIn:.318f);
                    float lift=.084f*Mathf.Sin(lockIn*Mathf.PI);
                    var stool=Put(i switch{0=>"StoolL",1=>"StoolR",2=>"StoolA",_=>"StoolB"},
                        hinge+tilt*new Vector3(x,.104f+lift,.308f),tilt*Quaternion.Euler(0,26*sign*(1-lockIn),0),hide<1);
                    stool.localScale=new Vector3(1,1-hide,1);
                }
                var cart=new Vector3(2.07f*roll,0,-.862f);
                Put("Cart",cart,Quaternion.identity);
                var pillar=Put("Column",cart+Vector3.up*.472f,Quaternion.identity,fold<1);
                pillar.localScale=new Vector3(1,1-fold,1);
                float reading=Phase==0?44*Mathf.Sin(Valley.Time*2):Phase==7?Mathf.Lerp(-65,71,Ease(T*.41f)):Phase==Choose||A||B?71:-65;
                Put("Needle",cart+new Vector3(0,.472f+.743f*(1-fold),.225f),Quaternion.Euler(0,0,reading),fold<.55f);
                var tea=Put("Tea",cart+Vector3.up*.473f,Quaternion.identity,B&&roll>.36f);
                tea.localScale=Vector3.one*Ease((roll-.36f)*3);
            }
        }
    }
}
