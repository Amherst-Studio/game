using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

// How the pistol looks and sounds, and the arms that hold it.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Guns27FlashTime=.06f,Guns27MarkTime=20,Guns27SeeFar=60;
        const int Guns27Marks=12;

        readonly Street20Props guns27Props=new();
        Mesh guns27Mesh,guns27Holder,guns27Dot;
        Material guns27Steel,guns27Grip;
        AudioSource guns27Audio;
        AudioClip guns27ShotClip,guns27ClickClip;
        Light guns27Light;
        float guns27FlashLeft;
        readonly Vector4[] guns27Mark=new Vector4[Guns27Marks];         // xyz place, w time left
        int guns27MarkAt;

        void Guns27ArtStart(){
            guns27Mesh=Guns27Model();
            var v=new List<Vector3>();var t=new List<int>();
            Knife20Box(v,t,new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,.5f,.5f));
            guns27Holder=new Mesh{name="Guns27 holster",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            guns27Holder.SetVertices(v);guns27Holder.SetTriangles(t,0);guns27Holder.RecalculateNormals();guns27Holder.RecalculateBounds();
            guns27Steel=Street13Paint(new Color(.045f,.047f,.052f),.62f);
            if(guns27Steel!=null)guns27Steel.SetFloat("_Metallic",.75f);
            guns27Grip=Street13Paint(new Color(.018f,.018f,.019f),.22f);
            var go=new GameObject("Guns27 audio");
            guns27Audio=go.AddComponent<AudioSource>();
            guns27Audio.playOnAwake=false;guns27Audio.spatialBlend=1;
            guns27Audio.minDistance=6;guns27Audio.maxDistance=Guns27Heard;
            guns27Audio.rolloffMode=AudioRolloffMode.Logarithmic;
            guns27ShotClip=Guns27MakeShot();
            guns27ClickClip=Knife20MakeClick();
            var lamp=new GameObject("Guns27 flash");
            guns27Light=lamp.AddComponent<Light>();
            CasesStart70();
            guns27Light.type=LightType.Point;guns27Light.color=new Color(1,.72f,.38f);
            guns27Light.range=7;guns27Light.intensity=900;guns27Light.shadows=LightShadows.None;guns27Light.enabled=false;
        }
        void Guns27ArtDispose(){
            guns27Props.Dispose();
            if(guns27Mesh)Destroy(guns27Mesh);
            if(guns27Holder)Destroy(guns27Holder);
            if(guns27Steel)Destroy(guns27Steel);
            if(guns27Grip)Destroy(guns27Grip);
            if(guns27ShotClip)Destroy(guns27ShotClip);
            if(guns27ClickClip)Destroy(guns27ClickClip);
            if(guns27Audio)Destroy(guns27Audio.gameObject);
            if(guns27Light)Destroy(guns27Light.gameObject);
            if(cases70)Destroy(cases70.gameObject);
        }

        // A plain compact pistol, barrel along +Z, the middle of the hand at the origin (under 200 triangles).
        // One function, so that a modelled one can take its place. Submesh 0: slide and frame. 1: grip.
        static Mesh Guns27Model(){
            var v=new List<Vector3>();var steel=new List<int>();var grip=new List<int>();
            void Box(List<int> into,float x,float y0,float y1,float z0,float z1)=>Knife20Box(v,into,new Vector3(-x,y0,z0),new Vector3(x,y1,z1));
            Box(steel,.0135f,.038f,.068f,-.045f,.125f);        // slide
            Box(steel,.006f,.046f,.060f,.125f,.133f);          // muzzle
            Box(steel,.012f,.022f,.038f,-.035f,.112f);         // frame and rail
            Box(steel,.003f,.068f,.075f,.108f,.118f);          // front sight
            Box(steel,.008f,.068f,.075f,-.042f,-.030f);        // rear sight
            Box(steel,.004f,-.016f,-.010f,.022f,.066f);        // trigger guard
            Box(steel,.004f,-.016f,.022f,.060f,.067f);
            Box(steel,.003f,-.002f,.022f,.032f,.038f);         // trigger
            // The grip, raked back: eight corners.
            int o=v.Count;
            v.Add(new Vector3(-.0125f,-.062f,-.058f));v.Add(new Vector3(.0125f,-.062f,-.058f));v.Add(new Vector3(.0125f,.030f,-.036f));v.Add(new Vector3(-.0125f,.030f,-.036f));
            v.Add(new Vector3(-.0125f,-.062f,-.014f));v.Add(new Vector3(.0125f,-.062f,-.014f));v.Add(new Vector3(.0125f,.030f,.020f));v.Add(new Vector3(-.0125f,.030f,.020f));
            int[] q={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,2,3,7,2,7,6,0,4,7,0,7,3,1,2,6,1,6,5};
            foreach(int i in q)grip.Add(o+i);
            var split=new List<Vector3>();var a=new List<int>();var b=new List<int>();
            void Flat(List<int> from,List<int> into){foreach(int i in from){into.Add(split.Count);split.Add(v[i]);}}
            Flat(steel,a);Flat(grip,b);
            var m=new Mesh{name="Guns27 pistol",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertices(split);m.subMeshCount=2;m.SetTriangles(a,0);m.SetTriangles(b,1);
            m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
        static AudioClip Guns27MakeShot(float pitch=1,float length=.45f,float snap=1){
            const int rate=22050;
            var s=new float[(int)(rate*length)];
            uint rng=0x1F2E3D4Cu;float low=0;
            for(int i=0;i<s.Length;i++){
                rng=rng*1664525u+1013904223u;
                float n=((rng>>9)&0xFFFF)/32768f-1f;
                float t=(float)i/rate;
                low+=(n-low)*.12f;
                float crack=n*Mathf.Exp(-t*75f);
                float boom=Mathf.Sin(t*2*Mathf.PI*pitch*(110f-t*120f*.45f/length))*Mathf.Exp(-t*18f*.45f/length);
                float tail=low*Mathf.Exp(-t*9f*.45f/length)*1.6f;
                s[i]=Mathf.Clamp(crack*.95f*snap+boom*.75f+tail*.5f,-1,1);
            }
            var c=AudioClip.Create("Guns27 shot",s.Length,1,rate,false);
            c.SetData(s,0);return c;
        }
        void Guns27Play(AudioClip clip,Vector3 at,float volume){
            if(clip==null||guns27Audio==null||Valley.Muted||mute)return;
            guns27Audio.transform.position=at;
            guns27Audio.PlayOneShot(clip,volume*Mathf.Max(.25f,MixBus.AmbienceVolume));
        }
        ParticleSystem cases70;
        int caseRow70,flashRow70;
        readonly bool[] opened70=new bool[Net16.Net16Session.MaxPeers+1];

        void CasesStart70(){
            if(Valley.Headless)return;
            cases70=new GameObject("Spent cases").AddComponent<ParticleSystem>();
            cases70.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=cases70.main;
            main.maxParticles=64;main.startSize3D=true;main.startRotation3D=true;
            main.gravityModifier=1;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=cases70.emission;emission.enabled=false;
            var shape=cases70.shape;shape.enabled=false;
            var draw=cases70.GetComponent<ParticleSystemRenderer>();
            draw.renderMode=ParticleSystemRenderMode.Mesh;draw.alignment=ParticleSystemRenderSpace.World;
            draw.mesh=guns27Holder;draw.sharedMaterial=knife20Brass;
            draw.shadowCastingMode=ShadowCastingMode.Off;
            cases70.Play();
        }
        void Case70(int row,Vector3 at,Quaternion turn,float side){
            if(!cases70)return;
            var size=row==9?new Vector3(.019f,.019f,.06f):new Vector3(.01f,.01f,row==10?.05f:.023f);
            cases70.Emit(new ParticleSystem.EmitParams{
                position=at,velocity=turn*new Vector3(1.55f*side,1.25f,-.65f),startLifetime=.67f,
                startSize3D=size,rotation3D=turn.eulerAngles,angularVelocity3D=new Vector3(500,210,0)
            },1);
        }
        // A break action and a cylinder keep spent cases until the breech opens.
        void OpenCases70(int seat,int row,Matrix4x4 pose,float reload,int count){
            bool open=(row==8||row==9)&&reload>=.2f&&reload<.8f;
            bool eject=open&&!opened70[seat];
            opened70[seat]=open;
            if(!eject)return;
            var opened=pose*Arms29Moved(row,row==9?"Barrels":"Cylinder",1);
            for(int i=0;i<count;i++){
                var port=chamber70[row];
                port.x=row==9?(i==0?-.015f:.015f):0;
                Case70(row,opened.MultiplyPoint3x4(port),opened.rotation,row==9?(i==0?-.45f:.45f):-.3f-.1f*i);
            }
        }
        void CasesLate70(int row){
            if(!cases70)return;
            var pose=poseRow70==row?arms29Pose:ShotPose70;
            if(flashRow70==row&&guns27Light&&guns27Light.enabled)guns27Light.transform.position=pose.MultiplyPoint3x4(muzzle70[row]);
            if(caseRow70==row&&row!=8&&row!=9)Case70(row,pose.MultiplyPoint3x4(chamber70[row]),pose.rotation,1);
            caseRow70=0;
            ref readonly var gun=ref Arms29.Rows[row];
            OpenCases70(opened70.Length-1,row,pose,1-guns27Reload/gun.reload,gun.magazine-guns27Mag);
        }
        void Guns27Flash(Vector3 at,bool local70=false){
            flashRow70=local70?Arms29Gun:0;
            if(local70)caseRow70=flashRow70;
            if(guns27Light==null)return;
            guns27Light.transform.position=at;guns27Light.enabled=true;guns27FlashLeft=Guns27FlashTime;
        }
        void Guns27Mark(Vector3 at)=>guns27Mark[guns27MarkAt++%Guns27Marks]=new Vector4(at.x,at.y,at.z,Guns27MarkTime);

        // ------------------------------------------------------------ holding it
        // Both arms out towards 'aim', on top of whatever the body is doing.
        static void Guns27Pose(CastRig rig,Vector3 aim){
            var body=rig.body;var right=body.right;
            float scale=rig.WorldSize;
            var goal=body.position+Vector3.up*(1.34f*scale)+aim*(.46f*scale)+right*(.07f*scale);
            Reach(rig.right.upper,rig.right.lower,rig.right.wrist,goal,right-Vector3.up*1.2f);
            Reach(rig.left.upper,rig.left.lower,rig.left.wrist,goal-right*.04f-aim*.025f-Vector3.up*.025f,-right-Vector3.up*1.2f);
        }
        void Guns27InHand(CastRig rig,Vector3 aim){
            var hand=rig.right;var wrist=hand.wrist.position;
            var knuckle=hand.digits[2,0];
            var palm=knuckle!=null?Vector3.Lerp(wrist,knuckle.position,.75f):wrist+aim*.06f;
            // Fingers round the grip.
            var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(index!=null&&little!=null&&(index.position-little.position).sqrMagnitude>1e-6f&&!Valley.Paused){
                var across=(index.position-little.position).normalized;
                for(int i=2;i<=4;i++){
                    var curl=Quaternion.AngleAxis(-48,across);
                    for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
                }
            }
            Guns27Put(Matrix4x4.TRS(palm-Vector3.up*.01f+aim*.015f,Quaternion.LookRotation(aim,Vector3.up),Vector3.one));
        }
        void Guns27Put(Matrix4x4 pose)=>guns27Props.Put(guns27Mesh,guns27Steel,pose,guns27Grip,cast:true);

        // ------------------------------------------------------------ each frame, after the bodies are posed
        void Guns27Draw(float dt){
            if(guns27Light!=null&&guns27Light.enabled&&(guns27FlashLeft-=dt)<=0)guns27Light.enabled=false;
            if(!Guns27Live){guns27Props.Finish();return;}
            for(int i=0;i<Guns27Marks;i++){
                if(guns27Mark[i].w<=0)continue;
                guns27Mark[i].w-=dt;
                guns27Props.Put(guns27Holder,guns27Grip,Matrix4x4.TRS(guns27Mark[i],Quaternion.identity,Vector3.one*.028f));
            }
            // Officers: the holster on the right hip, or the pistol in both hands.
            foreach(var o in street13Officers){
                if(o==null||!o.on)continue;
                var hips=o.rig.pelvis;
                if((o.map-player).sqrMagnitude>Guns27SeeFar*Guns27SeeFar||!Valley.Visible(hips.position,1.5f))continue;
                var body=o.rig.body;
                var forward=o.rag==null?body.forward:hips.up;
                var side=o.rag==null?body.right:hips.forward;
                var up=o.rag==null?Vector3.up:hips.right;
                if(o.guns27Drawn&&o.rag==null&&dt>0){Guns27Pose(o.rig,forward);Guns27InHand(o.rig,forward);}
                var at=hips.position+(side*.175f-up*.06f)*o.rig.stature;
                var belt=Quaternion.LookRotation(forward,up);
                guns27Props.Put(guns27Holder,guns27Grip,Matrix4x4.TRS(at-up*.035f,belt,new Vector3(.05f,.15f,.075f)),cast:true);
                if(!o.guns27Drawn&&!o.guns27Dead)Guns27Put(Matrix4x4.TRS(at+up*.035f+side*.008f,Quaternion.LookRotation(-up,forward),Vector3.one*1.1f));
            }
            // The armed townsperson, only once it is out.
            if((guns27Shooter.state==2||guns27Shooter.state==3)&&dt>0){
                var f=folks[guns27Shooter.slot];
                if(f.alive&&f.id==guns27Shooter.id&&f.near>=0&&f.rag==null){
                    var rig=folkPool[f.near];
                    var aim=rig.body.forward;
                    Guns27Pose(rig,aim);Guns27InHand(rig,aim);
                }
            }
            if(!Coop29OwnCrowd&&folkReady&&dt>0&&coop29Folk.stamp==coop16FolkStamp){
                for(int k=0;k<coop29Folk.n;k++){
                    var sample=coop29Folk.people[k];
                    if((sample.state&16)==0)continue;
                    var f=folks[sample.slot];
                    if(!f.alive||(f.id&65535)!=sample.id||f.near<0||f.rag!=null||Guns27Dead(f))continue;
                    var rig=folkPool[f.near];
                    var aim=rig.body.forward;
                    Guns27Pose(rig,aim);Guns27InHand(rig,aim);
                }
            }
            // Lying on the ground, with the knife's glint.
            for(int i=0;i<guns27Drops.Length;i++){
                if(!guns27Drops[i].on||!Valley.Visible(guns27Drops[i].at,.4f))continue;
                var pose=Matrix4x4.TRS(guns27Drops[i].at,Quaternion.Euler(0,guns27Drops[i].yaw,90),Vector3.one);
                Guns27Put(pose);
                if(knife20GlintMesh!=null&&knife20GlintMat!=null){
                    float pulse=.75f+.45f*Mathf.Sin(Valley.Time*9f);
                    guns27Props.Put(knife20GlintMesh,knife20GlintMat,Matrix4x4.TRS(pose.MultiplyPoint3x4(new Vector3(0,.055f,.12f)),
                        Quaternion.Euler(Valley.Time*120f,Valley.Time*180f,0),Vector3.one*(.03f*pulse)),receive:false);
                }
            }
            guns27Props.Finish();
        }

    }
}
