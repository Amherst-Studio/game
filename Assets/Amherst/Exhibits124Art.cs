using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal Vector3 CarryExhibits124(){
            if(activePerson==null||!walker||!Events16Afoot)return data.World(player,1.1f+town.WalkLift(player));
            var h=activePerson.right;
            var target=h.upper.position+walker.forward*.39f+walker.right*.08f-Vector3.up*.23f;
            Grip77(h,target,walker.right-Vector3.up,walker.forward,Vector3.up,.072f);
            return Center77(h,.072f);
        }
        partial void PoseExhibits124(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            var host=Events16Host.Live;
            ref var pose=ref host.exhibits124Pose[folk];
            var body=rig.body;
            var f=body.forward;var r=body.right;var u=Vector3.up;
            float beat=host.Exhibits124Beat;
            float wave=Mathf.Sin(Valley.Time*3.8f);
            bool first=folk==0;
            var mouth=Break61Mouth(rig,out _);
            var hand=rig.right;
            Vector3 target=hand.upper.position+f*.38f-u*.22f;
            if(kind==49){
                if(first){
                    float hint=act==7?1:act==6?.68f:.32f;
                    target+=r*.14f*wave+u*(hint*(.36f+.2f*wave));
                    rig.spine.localRotation*=Quaternion.Euler(0,9*wave,7*hint*wave);
                }else if(act==2||act==4){
                    float bite=act==4?Mathf.Clamp01(1-Mathf.Abs(beat-7)*1.3f):Mathf.Clamp01(1-Mathf.Abs(beat-1.4f));
                    target=Vector3.Lerp(target,mouth+f*.085f-u*.07f,bite);
                }else if(act==5&&beat>4)target+=u*.13f*wave;
                else target=mouth+f*.14f-u*.06f;
            }else if(kind==50){
                if(first){
                    target+=u*(.25f+.18f*wave);
                    if(act==6)target=mouth+u*.24f+f*.06f+r*.14f+(u*.12f+r*.16f)*Mathf.Sin(beat*.68f);
                }else if(act==5){
                    target=Vector3.Lerp(hand.upper.position-u*.24f+f*.16f,mouth+f*.07f-u*.076f,Mathf.SmoothStep(0,1,(beat-2)*.37f));
                }else target+=r*.13f*wave;
            }else if(!first){
                rig.spine.localRotation*=Quaternion.Euler(8,act==6?24:12*wave,6*wave);
                target=act==6?hand.upper.position+(host.Exhibits124Target-hand.upper.position).normalized*.67f:
                    hand.upper.position+r*.44f+u*(.1f+.15f*wave)+f*.21f;
                Reach(rig.left.upper,rig.left.lower,rig.left.wrist,rig.left.upper.position-r*.48f-u*.09f+f*.16f,-r-u);
            }else target+=r*.14f*wave+u*(act>=4?.2f:.08f)*wave;
            Grip77(hand,target,r-u,f,u,kind==49&&first?.034f:.024f);
            pose.hand=Center77(hand,.026f);pose.left=Center77(rig.left,.025f);
            pose.head=mouth;pose.face=rig.head.rotation*rig.face61;pose.turn=body.rotation;
            pose.chest=Vector3.Lerp(rig.pelvis.position,rig.head.position,.46f);
            pose.boot=rig.right.ankle.position-u*rig.right.heelHeight;
            pose.frame=Time.frameCount;
        }
    }

    public sealed partial class Events16Host
    {
        internal struct Exhibits124Pose
        {
            internal Vector3 hand,left,head,chest,boot;
            internal Quaternion turn,face;
            internal int frame;
            internal bool Seen=>frame==Time.frameCount;
        }
        internal readonly Exhibits124Pose[] exhibits124Pose=new Exhibits124Pose[2];
        internal float Exhibits124Beat=>events16Prop[0].speed;
        internal Vector3 Exhibits124Target=>events16Game.TownData.World(events16Mark);

        internal static bool Sit215Verse=>Quest84Of(62) is ShowExhibits124 s&&s.Sit215Ready;
        abstract partial class ShowExhibits124
        {
            protected abstract string File{get;}
            protected virtual string Folder=>"Exhibits124/";
            protected abstract void Animate(Homecoming g,WorldData data);
            protected ref Exhibits124Pose First=>ref host.exhibits124Pose[0];
            protected ref Exhibits124Pose Second=>ref host.exhibits124Pose[1];
            protected bool Ending=>Phase>=21;
            protected bool Other=>Phase is 22 or 24;
            protected static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            protected static readonly Vector3 Up=Vector3.up;
            protected static readonly Quaternion Straight=Quaternion.identity;
            readonly Dictionary<string,Transform> pivots=new();
            Transform root;
            internal bool Sit215Ready=>root&&root.gameObject.activeInHierarchy;
            MeshFilter[] meshes;
            Material finish;
            Renderer[] near,far;
            int built;
            ResourceRequest model,atlas;
            readonly ResourceRequest[] clips=new ResourceRequest[3];
            readonly Voice76.Line76[] sounds=new Voice76.Line76[3];
            static readonly string[] names={"Ratchet","Bell","Stamp"};
            int last=-1;
            string heard;
            protected Transform Part(string name)=>pivots[name];
            protected Transform Set(string name,Vector3 point,Quaternion rotation,bool show=true){
                var t=pivots[name];
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                // The shutter can hide the block on the tick it reaches its destination.
                t.SetLocalPositionAndRotation(point,rotation);
                return t;
            }
            protected void Wear(string name,Vector3 point,Quaternion rotation,bool show){
                var t=pivots[name];
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                if(show)t.SetPositionAndRotation(point,rotation);
            }
            // Build at most four moving parts per frame. Neither input nor settlement waits for art.
            bool Prepare(){
                if(root&&meshes==null)return true;
                if(!root&&built>0){
                    // A scene unload also releases the pooled hierarchy.
                    built=nHigh=nLow=0;pivots.Clear();model=null;
                }
                if(model==null){
                    model=Resources.LoadAsync<GameObject>(Folder+File);
                    atlas=Resources.LoadAsync<Texture2D>(Folder+"Enamel");
                    for(int i=0;i<3;i++)clips[i]=Resources.LoadAsync<AudioClip>("Exhibits124/"+names[i]);
                    return false;
                }
                if(!model.isDone||!atlas.isDone||!model.asset||!atlas.asset)return false;
                if(!root){
                    meshes=((GameObject)model.asset).GetComponentsInChildren<MeshFilter>(true);
                    root=new GameObject(Title).transform;
                    root.gameObject.SetActive(false);
                    finish=Valley.NewMaterial("Lit");
                    finish.SetTexture("_BaseMap",(Texture2D)atlas.asset);
                    finish.SetFloat("_Smoothness",.29f);
                    near=new Renderer[meshes.Length/2];far=new Renderer[near.Length];
                    for(int i=0;i<3;i++)sounds[i]=new Voice76.Line76{voice=820,group=names[i],near=3,gain=.56f};
                    return false;
                }
                for(int i=0;i<8&&built<meshes.Length;i++,built++){
                    var filter=meshes[built];string label=filter.name;
                    bool high=label.EndsWith("Near",System.StringComparison.Ordinal);
                    string key=label.Substring(0,label.Length-(high?4:3));
                    if(!pivots.TryGetValue(key,out var pivot)){
                        pivot=new GameObject(key).transform;
                        pivot.SetParent(root,false);pivots.Add(key,pivot);
                    }
                    var go=new GameObject(label);
                    go.transform.SetParent(pivot,false);
                    go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                    var renderer=go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=finish;
                    if(high)near[nHigh++]=renderer;else far[nLow++]=renderer;
                }
                if(built<meshes.Length)return false;
                var group=root.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[]{new LOD(.21f,near),new LOD(.013f,far)});
                group.localReferencePoint=new Vector3(0,1,0);group.size=9;
                meshes=null;return true;
            }
            int nHigh,nLow;
            protected virtual int Cue=>-1;
            void Listen(WorldData data){
                if(heard!=host.events16Say&&host.events16SayLeft>0){
                    heard=host.events16Say;
                    var voice=Voice76.Find76(heard);
                    int i=host.events16Who==CallerName?0:1;
                    Voice76.Hush76(124490);
                    if(voice!=null)Voice76.Play76(voice,124490,2,data.World(host.events16Folk[i].at,1.6f));
                }
                int cue=Cue;
                if(cue<0||cue==last||!clips[cue].isDone){if(cue<0)last=-1;return;}
                last=cue;
                var sound=sounds[cue];sound.clip=(AudioClip)clips[cue].asset;
                Voice76.Hush76(124491);
                Voice76.Play76(sound,124491,1,root.position+Up);
            }
            internal sealed override void Draw(Homecoming g,WorldData data){
                if(host.coop29Mirror>=0)host.events16Near=host.Events16KeyTaken(g)?"":Prompt(g);
                if(Valley.Headless||g.Events16Server||!Prepare())return;
                var at=host.events16At;
                root.SetPositionAndRotation(data.World(at,g.TownView.WalkLift(at)),data.Orientation(at,Stage.face));
                Animate(g,data);
                if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
                Listen(data);
            }
            void ResetArt(){
                if(root){
                    root.gameObject.SetActive(false);
                    foreach(var p in pivots.Values){
                        p.SetLocalPositionAndRotation(Vector3.zero,Straight);
                        p.localScale=Vector3.one;p.gameObject.SetActive(true);
                    }
                }
                last=-1;heard=null;
                Voice76.Hush76(124490);Voice76.Hush76(124491);
            }
        }

        sealed partial class GrassExhibits124
        {
            protected override string File=>"Grass";
            protected override int Cue=>Phase switch{3 or 21=>0,9=>2,22=>Beat<2?2:0,_=>-1};
            protected override void Animate(Homecoming g,WorldData data){
                float t=Beat;
                float reveal=Ending?Ease(Other?2:0,Other?3.6f:1.6f,t):0;
                float ten=Ending?Ease(Other?0:2,Other?1.2f:3.3f,t):0;
                float high=Phase<9?0:Phase==9?.5f*Ease(0,2,t):.5f+.5f*reveal;
                Set("Crank",new Vector3(-1.76f,1.38f,.335f),Quaternion.Euler(0,0,Phase==3?720*Ease(0,3,t):0));
                Set("Flag",new Vector3(1.34f,.45f+2.31f*high,.52f),Quaternion.Euler(0,6*Mathf.Sin(Valley.Time*3),0),Phase>=9);
                Wear("Baton",First.hand,First.turn*Quaternion.Euler(12,0,Mathf.Sin(Valley.Time*3.8f)*(CallerFolk.act84==7?53:21)),First.Seen);
                Wear("Visor",Second.head+Second.face*(Up*.071f+Vector3.forward*.008f+Up*(.123f*reveal)),Second.face,Second.Seen);
                Wear("Sash",Second.chest,Second.turn,Second.Seen&&Other&&t>=3.5f);
                var card=Second.hand+Second.turn*new Vector3(-.124f,.064f,.055f);
                float bite=Ending&&!Other?Ease(6.2f,7,t)*(1-Ease(7.2f,8,t)):0;
                var corner=Second.turn*new Vector3(.157f,.115f,0);
                card=Vector3.Lerp(card,Second.head-corner+Second.turn*Vector3.forward*.02f,bite);
                Wear("Wafer",card,Second.turn,Second.Seen&&ten>0);
                Wear("Bite",card,Second.turn,Second.Seen&&ten>0&&(Other||t<7.1f));
                float droop=0;
                Vector3 cup;
                if(Phase is >=4 and <=8){
                    ref var sample=ref host.events16Prop[1];
                    droop=Phase==8?1:Ease(9,14,sample.speed);
                    cup=host.coop29Mirror<0?g.CarryExhibits124():
                        data.World(sample.at,1.21f+g.TownView.WalkLift(sample.at))+
                        Quaternion.Euler(0,sample.face*Mathf.Rad2Deg,0)*new Vector3(.25f,0,.39f);
                }else if(Phase==9)cup=Second.hand;
                else cup=Part("Stand").TransformPoint(-1.76f,.95f,.49f);
                Wear("Cup",cup,Straight,Phase is >=2 and <=9);
                var curl=Part("Curl");
                float size=Phase==3?Ease(.2f,3.6f,t):Phase==9?1-Ease(.9f,2,t):1;
                curl.localScale=new Vector3(1,Mathf.Max(.001f,size*(1-.54f*droop)),1);
                Wear("Curl",cup+Up*.068f,Quaternion.Euler(0,0,64*droop),Phase is >=3 and <=9&&size>0);
            }
        }

        sealed partial class IceExhibits124
        {
            protected override string File=>"Ice";
            protected override int Cue=>Phase switch{3 or 5=>0,4 when Catch!=0=>1,6 or 7 or 21 or 22=>1,_=>-1};
            protected override void Animate(Homecoming g,WorldData data){
                float t=Beat;
                float raised=Phase switch{
                    4=>Mathf.Clamp01(t/10),
                    5=>Mathf.Clamp01((host.events16Home-At(-2.65f,0)).magnitude/3.3f)*(1-Ease(0,3.9f,t)),
                    6 or 7=>Mathf.Lerp(Phase==6?.39f:.79f,1,Ease(1.4f,5.8f,t)),
                    >=20=>1,_=>0};
                float spin=Phase==0?28*Mathf.Sin(Valley.Time*2):0;
                var cog=Quaternion.Euler(0,0,spin-raised*1080);
                Set("Cog0",new Vector3(-2.65f,.37f,.41f),cog);
                Set("Cog1",new Vector3(.65f,1.426f,.41f),cog);
                Set("Brake",new Vector3(-.88f,.8f,.8f),Quaternion.Euler(0,0,Phase is 6 or 7?-53:Phase==4&&Catch!=0?12*Mathf.Sin(12*t):0));
                var sled=new Vector3(-2.65f+raised*3.3f,.61f+raised*1.056f,0);
                Set("Sled",sled,Straight);
                float slide=Ending?Ease(.6f,3.4f,t):0;
                float tip=Other?Ease(2.4f,3.55f,t):0;
                var block=sled+Up*.225f;
                if(Phase<4){
                    float load=Phase==3?Ease(0,2,t):0;
                    block=Vector3.Lerp(new Vector3(-2.65f,.18f,.86f),block,load)+Up*(.56f*Mathf.Sin(Mathf.PI*load));
                }
                if(Ending)block=Vector3.Lerp(block,Other?new Vector3(.96f,1.27f,1.18f):new Vector3(2.45f,1.22f,.18f),slide);
                Set("Block",block,Quaternion.Euler(90*tip,0,0),Other||slide<1||!Ending);
                Set("Shutter",new Vector3(2.43f,2.025f,.49f),Quaternion.Euler(!Other&&Ending?-104*Ease(.5f,2.55f,t):0,0,0));
                Set("Tray",new Vector3(.96f,.97f-.045f*Mathf.Sin(Mathf.PI*Ease(3.3f,3.8f,t))*tip,1.18f),Straight);
                float doff=Phase==5?Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/4.6f)):0;
                Wear("Hat",Vector3.Lerp(First.head+First.face*new Vector3(0,.163f,-.112f),First.hand,doff),
                    First.face*Quaternion.Euler(-20*doff,0,0),First.Seen);
                Wear("Drink",Second.hand-Up*.048f,Second.turn,Second.Seen&&Other&&t>1.8f);
                Wear("Glove0",Second.left,Second.turn,Second.Seen);
                Wear("Glove1",Second.hand,Second.turn,Second.Seen);
            }
        }

        sealed partial class StrideExhibits124
        {
            protected override string File=>"Stride";
            protected override int Cue=>Phase==3||Phase is 21 or 22?0:Phase is >=5 and <=15&&(Phase&1)==1?2:-1;
            static readonly string[] prints={"Print0","Print1","Print2","Print3","Print4","Print5"};
            static Vector3 Heel(int i)=>new Vector3(i-2.5f,.057f,(i&1)==0?-.4f:.4f);
            protected override void Animate(Homecoming g,WorldData data){
                float t=Beat;
                int step=Phase<3?-1:Mathf.Min(5,(Phase-3)/2);
                float feed=Feed||Phase>=15?1:Ease(.15f,Phase==3?3.9f:2.1f,t);
                float roll=step<0?-3.02f:Mathf.Lerp(step==0?-3.02f:step-2.85f,step-1.85f,feed);
                if(Phase>=15)roll=3.15f;
                Set("Roll",new Vector3(roll,.206f,0),Quaternion.Euler(0,0,-roll*360));
                for(int i=0;i<6;i++){
                    var point=Heel(i);
                    bool active=i==step&&Feed;
                    point.y=active?.078f+.028f*Mathf.Sin(Valley.Time*5):.046f;
                    Set(prints[i],point,Quaternion.Euler(0,90,0),point.x<roll-.12f);
                }
                var boot=Second.boot;var turn=Second.turn;
                float split=0;
                if(Ending&&!Other){
                    split=Ease(0,1,t);
                    boot=data.World(Partner,g.TownView.WalkLift(Partner));turn=Part("Track").rotation;
                }
                Wear("Clog0",boot+turn*Vector3.right*(split*.12f),turn,Second.Seen);
                Wear("Clog1",boot-turn*Vector3.right*(split*.12f),turn,Second.Seen);
                Set("Handle",new Vector3(2.99f,1,-1.3f),Quaternion.Euler(0,0,Ending?t*200:feed*360));
                float stride=Ending?Mathf.Clamp((t-.55f)/1.13f,0,6):0;
                float bow=Other?Ease(7.4f,8.6f,t)*(1-Ease(9.1f,10.3f,t)):0;
                float bob=Mathf.Abs(Mathf.Sin(stride*Mathf.PI));
                var body=new Vector3(Mathf.Lerp(-2.98f,2,stride/6),.66f+.103f*bob,0);
                bool bird=Ending&&!Other;
                Set("Bird",body,Quaternion.Euler(0,0,9*bob),bird);
                for(int j=0;j<2;j++){
                    float side=j==0?-1:1;
                    // The two oversized footprints demonstrate the left-right rhythm before play.
                    float flap=Feed&&(step&1)==j?32*Mathf.Sin(t*5):Phase==0?side*38*Mathf.Sin(Valley.Time*3):0;
                    Set(j==0?"Paddle0":"Paddle1",new Vector3(side*2.88f,1.94f,-1.38f),
                        Quaternion.Euler(-90,0,flap)).localScale=Vector3.one*1.45f;
                    int index=j;
                    while(index<j+4&&stride>index+2)index+=2;
                    var from=index<2?new Vector3(-3.03f,.057f,side*.4f):Heel(index-2);
                    float k=Ease(index,index+.89f,stride);
                    float lift=.32f*Mathf.Sin(k*Mathf.PI);
                    var foot=Vector3.Lerp(from,Heel(index),k)+Up*lift;
                    var toe=Quaternion.Euler(0,90+side*(21*bow),lift*48);
                    // The cuffs dip while the soles stay on the prints.
                    var shoe=Set(j==0?"Shoe0":"Shoe1",foot,Quaternion.Euler(0,90+side*26*bow,0),Other);
                    if(Other)shoe.localScale=new Vector3(1,1-.24f*bow,1);
                    Set(j==0?"Toe0":"Toe1",foot,toe,bird);
                    var hub=body+new Vector3(.04f*Mathf.Sin(stride*Mathf.PI),-.04f,side*.324f);
                    Set(j==0?"Hub0":"Hub1",hub,Quaternion.Euler(0,j==0?180:0,side*stride*300),bird);
                    var axis=hub-foot;
                    var leg=Set(j==0?"Leg0":"Leg1",foot,Quaternion.FromToRotation(Up,axis),bird);
                    leg.localScale=new Vector3(1,axis.magnitude,1);
                }
            }
        }
    }
}
