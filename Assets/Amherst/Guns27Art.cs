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
            var lamp=new GameObject("Guns27 flash");
            guns27Light=lamp.AddComponent<Light>();
            CasesStart70();
            guns27Light.type=LightType.Point;guns27Light.color=new Color(1,.72f,.38f);
            guns27Light.range=7;guns27Light.intensity=900;guns27Light.shadows=LightShadows.None;guns27Light.enabled=false;
        }
        void Guns27ArtDispose(){
            DisposeTown84();guns27Props.Dispose();
            if(guns27Mesh)Destroy(guns27Mesh);
            if(guns27Holder)Destroy(guns27Holder);
            if(guns27Steel)Destroy(guns27Steel);
            if(guns27Grip)Destroy(guns27Grip);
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
        static void Report76(int row,Vector3 at,bool burst81=false){
            if(Valley.Headless)return;
            float distance76=(Valley.CamPos-at).sqrMagnitude,reach76=Arms29.Rows[row].heard;
            if(distance76>reach76*reach76)return;
            bool far76=distance76>35*35;
            string key76=row switch{
                _ when row==Arms29.SpecialTown84=>far76?"rifle_far":"rifle",
                8=>far76?"revolver_far":"revolver",
                9=>far76?"shotgun_far":"shotgun",
                10=>far76?"rifle_far":"rifle",
                11=>far76?"smg_far":"smg",
                Arms29.Carbine81=>far76?"carbine_far":burst81?"carbine.burst":"carbine.single",
                _=>far76?"pistol_far":"pistol"
            };
            Fx76(key76,at,row==Arms29.SpecialTown84?1.25f:1);
        }
        readonly float[] reloadPhase76=new float[Net16.Net16Session.MaxPeers+1+Street13CopCount];
        // Both the local grip and a friend's grip open at 20 percent and close at 90.
        void ReloadSound76(int seat,int row,float phase,Vector3 at){
            float before=reloadPhase76[seat];
            reloadPhase76[seat]=phase;
            if(row<Arms29.FirstGun||phase<=before)return;
            bool hinged=row==8||row==9;
            if(before<.2f&&phase>=.2f)Fx76(hinged?"slide":"magout",at,.65f);
            if(before<.9f&&phase>=.9f)Fx76(hinged?"slide":"magin",at,.78f);
            if(!hinged&&before<.97f&&phase>=.97f)Fx76("slide",at,.6f);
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
            var collision76=cases70.collision;
            collision76.enabled=true;collision76.type=ParticleSystemCollisionType.World;
            collision76.collidesWith=GroundSpray18;collision76.enableDynamicColliders=false;
            collision76.sendCollisionMessages=true;collision76.lifetimeLoss=1;collision76.colliderForce=0;
            cases70.gameObject.AddComponent<Cases76>();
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
                position=at,velocity=turn*new Vector3(1.55f*side,1.25f,-.65f),startLifetime=1.1f,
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
            float phase76=guns27Reload>0?1-guns27Reload/gun.reload:0;
            ReloadSound76(opened70.Length-1,row,phase76,pose.MultiplyPoint3x4(chamber70[row]));
            OpenCases70(opened70.Length-1,row,pose,phase76,gun.magazine-guns27Mag);
        }
        void Guns27Flash(Vector3 at,bool local70=false){
            flashRow70=local70?Arms29Gun:0;
            if(local70)caseRow70=flashRow70;
            if(guns27Light==null)return;
            guns27Light.transform.position=at;guns27Light.enabled=true;guns27FlashLeft=Guns27FlashTime;
        }
        void Guns27Mark(Vector3 at)=>guns27Mark[guns27MarkAt++%Guns27Marks]=new Vector4(at.x,at.y,at.z,Guns27MarkTime);

        // ------------------------------------------------------------ holding it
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
                o.draw77=Mathf.MoveTowards(o.draw77,o.guns27Drawn?1:0,dt*5);
                if(o.carbine81){
                    if(o.rag==null&&!o.guns27Dead&&o.coop29Down<=0)HoldCarbine81(o,forward);
                    continue;
                }
                if(o.rag==null&&!o.guns27Dead&&(o.guns27Drawn||o.draw77>0))
                    Guns27Put(Arms29HoldShort(o.rig,7,forward,0,Mathf.SmoothStep(0,1,o.draw77),0));
                var at=hips.position+(side*.175f-up*.06f)*o.rig.stature;
                var belt=Quaternion.LookRotation(forward,up);
                guns27Props.Put(guns27Holder,guns27Grip,Matrix4x4.TRS(at-up*.035f,belt,new Vector3(.05f,.15f,.075f)),cast:true);
                if(!o.guns27Drawn&&o.draw77==0&&!o.guns27Dead)Guns27Put(Matrix4x4.TRS(at+up*.035f+side*.008f,Quaternion.LookRotation(-up,forward),Vector3.one*1.1f));
            }
            // The armed townsperson, only once it is out.
            if(guns27Shooter.state==2||guns27Shooter.state==3){
                var f=folks[guns27Shooter.slot];
                if(f.alive&&f.id==guns27Shooter.id&&f.near>=0&&f.rag==null&&!HeldFolk81(f)){
                    var rig=folkPool[f.near];
                    var aim=rig.body.forward;
                    float draw=guns27Shooter.state==2?Mathf.SmoothStep(0,1,guns27Shooter.clock/Guns27DrawTime):1;
                    Guns27Put(Arms29HoldShort(rig,7,aim,0,draw,0));
                }
            }
            if(!Coop29OwnCrowd&&folkReady&&coop29Folk.stamp==coop16FolkStamp){
                for(int k=0;k<coop29Folk.n;k++){
                    var sample=coop29Folk.people[k];
                    if((sample.state&16)==0)continue;
                    var f=folks[sample.slot];
                    if(!f.alive||(f.id&65535)!=sample.id||f.near<0||f.rag!=null||Guns27Dead(f))continue;
                    var rig=folkPool[f.near];
                    var aim=rig.body.forward;
                    Guns27Put(Arms29HoldShort(rig,7,aim,0,1,0));
                }
            }
            // Lying on the ground, with the knife's glint.
            for(int i=0;i<guns27Drops.Length;i++){
                if(!guns27Drops[i].on||!Valley.Visible(guns27Drops[i].at,.4f))continue;
                var pose=Matrix4x4.TRS(guns27Drops[i].at,Quaternion.Euler(0,guns27Drops[i].yaw,90),Vector3.one);
                Arms29Put(guns27Props,guns27Drops[i].row81,pose,0,false);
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
