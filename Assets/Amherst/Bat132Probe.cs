#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // One render target for the entire strip. Only the playing character and the bat are visible.
        sealed class Bat132Sheet {
            const int Tile=480;
            readonly Camera camera;
            readonly Texture2D sheet;
            readonly RenderTexture target;
            readonly Dictionary<GameObject,int> layers=new();
            readonly CastRig rig;
            internal readonly bool visible;
            internal Bat132Sheet(Homecoming game){
                rig=game.activePerson;
                void Include(GameObject go){
                    if(!layers.ContainsKey(go))layers.Add(go,go.layer);
                    go.layer=30;
                }
                foreach(var part in rig.body.GetComponentsInChildren<Renderer>())Include(part.gameObject);
                var pieces=game.Parts116(2);
                if(pieces!=null)foreach(var filter in Object.FindObjectsByType<MeshFilter>()){
                    if(!filter.TryGetComponent<MeshRenderer>(out var renderer)||!renderer.enabled)continue;
                    foreach(var part in pieces){
                        if(part.mesh!=filter.sharedMesh)continue;
                        Vector3 expected=(game.arms29Pose*part.local).GetColumn(3);
                        if((filter.transform.position-expected).sqrMagnitude>.0001f)continue;
                        Include(filter.gameObject);visible=true;break;
                    }
                }
                camera=new GameObject("Bat swing sheet").AddComponent<Camera>();
                camera.enabled=false;camera.cullingMask=1<<30;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.37f,.41f,.46f);
                camera.orthographic=true;camera.orthographicSize=1.51f*rig.WorldSize;
                camera.nearClipPlane=.05f;camera.farClipPlane=10;
                target=RenderTexture.GetTemporary(Tile,Tile,24);
                camera.targetTexture=target;
                sheet=new Texture2D(Tile*6,Tile*3,TextureFormat.RGB24,false);
            }
            internal void Column(int col){
                var was=RenderTexture.active;
                var root=rig.body;
                var center=root.position+(Vector3.up*1.07f+root.forward*.13f)*rig.WorldSize;
                for(int row=0;row<3;row++){
                    var toward=row==0?root.right:row==1?root.forward:(root.right+root.forward).normalized;
                    camera.transform.SetPositionAndRotation(center+toward*5,Quaternion.LookRotation(-toward));
                    camera.Render();RenderTexture.active=target;
                    sheet.ReadPixels(new Rect(0,0,Tile,Tile),col*Tile,(2-row)*Tile,false);
                }
                RenderTexture.active=was;
            }
            internal void Save(string path){
                foreach(var pair in layers)if(pair.Key)pair.Key.layer=pair.Value;
                camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);
                Object.Destroy(camera.gameObject);
                sheet.Apply();
                Directory.CreateDirectory(path);
                File.WriteAllBytes(Path.Combine(path,"bat132.png"),sheet.EncodeToPNG());
                Object.Destroy(sheet);
            }
        }

        struct Bat132Audit {
            internal float gap,other,slide,bend,turn,pop,tipChange,heel,lift,advance,reach,miss,extension,level,side;
            internal int contacts;
            internal bool held,first;
            Vector3 rear,lead,axis,tip,delta,hip;
            float lastAngle,lastTime;
            bool down,previous;
            internal void Read(CastRig rig,Matrix4x4 pose,Transform space,float barrel,bool feet){
                var s=rig.bat132;
                float time=s.elapsed;
                if(time<0)return;
                var grip=WeaponGrip81(2);
                float scale=rig.WorldSize;
                Vector3 right=pose.MultiplyPoint3x4(grip.right77),left=pose.MultiplyPoint3x4(grip.left77);
                gap=Mathf.Max(gap,Vector3.Distance(right,Center77(rig.right,grip.radius77*scale)));
                if(time>=Bat132Ready){
                    held|=s.join<.999f;
                    other=Mathf.Max(other,Vector3.Distance(left,Center77(rig.left,grip.leftRadius77*scale)));
                }
                var dir=space.InverseTransformDirection(pose.MultiplyVector(Vector3.forward).normalized);
                var head=space.InverseTransformPoint(pose.MultiplyPoint3x4(Vector3.forward*barrel));
                if(previous&&time>lastTime){
                    float angle=Vector3.Angle(axis,dir);
                    turn=Mathf.Max(turn,angle);
                    if(lastAngle>0){
                        pop=Mathf.Max(pop,Mathf.Abs(angle-lastAngle));
                        tipChange=Mathf.Max(tipChange,(head-tip-delta).magnitude);
                    }
                    lastAngle=angle;
                }else lastAngle=0;
                delta=head-tip;tip=head;axis=dir;previous=true;
                if(time<lastTime)down=first=false;
                if(feet&&time>=Bat132Ready&&time<.45f){
                    var l=rig.left;var r=rig.right;
                    if(!first){first=true;rear=r.toe.position;hip=rig.pelvis.position;}
                    slide=Mathf.Max(slide,Vector3.Distance(rear,r.toe.position));
                    if(time<Bat132Drive)lift=Mathf.Max(lift,l.ankle.position.y-s.left.start.y);
                    else{
                        if(!down){down=true;lead=l.toe.position;}
                        slide=Mathf.Max(slide,Vector3.Distance(lead,l.toe.position));
                    }
                    static float Knee(BodySide leg)=>Vector3.Angle(leg.knee.position-leg.thigh.position,
                        leg.ankle.position-leg.knee.position);
                    bend=Mathf.Max(bend,Mathf.Max(Knee(l),Knee(r)));
                }
                if(time>=Arms29.Rows[2].lands&&lastTime<Arms29.Rows[2].lands){
                    contacts++;
                    miss=Mathf.Max(miss,Vector3.Angle(dir,Vector3.forward));
                    reach=head.z;
                    side=Mathf.Max(side,Mathf.Abs(head.x));
                    if(feet){
                        static float Extension(BodySide arm)=>Vector3.Distance(arm.upper.position,arm.wrist.position)/ArmLength79(arm);
                        extension=Mathf.Min(Extension(rig.left),Extension(rig.right));
                        level=Vector3.Dot(right-rig.pelvis.position,Vector3.up)/scale;
                    }
                    if(feet){
                        heel=rig.right.ankle.position.y-s.right.goal.y;
                        advance=Vector3.Dot(rig.pelvis.position-hip,space.forward);
                    }
                }
                lastTime=time;
            }
        }

        void Bat132Check(bool pass,string name,string numbers){
            if(!pass)arms30Fails++;
            Debug.Log($"PROBE {(pass?"PASS":"FAIL")} bat132 {name} {numbers}");
        }
        void Bat132Report(string name,in Bat132Audit a,int count,bool feet,bool eyes=false){
            Bat132Check(!a.held&&a.gap<.008f&&a.other<.015f&&a.contacts==count&&a.miss<1&&a.reach>.8f,name,
                $"contact={a.contacts} right_mm={a.gap*1000:F1} left_mm={a.other*1000:F1} aim_deg={a.miss:F1} tip_m={a.reach:F3}");
            if(feet&&!eyes)Bat132Check(a.extension>.70f&&a.level>.04f&&a.level<.55f&&a.side<.08f,
                name+" impact",$"extension={a.extension:F2} above_hip={a.level:F2} off_axis={a.side:F3}");
            Bat132Check(a.turn<40&&a.pop<17&&a.tipChange<.26f,name+" arc",
                $"turn_deg={a.turn:F2} change_deg={a.pop:F2} tip_change_m={a.tipChange:F3}");
            if(feet)Bat132Check(a.slide<=.01f&&a.bend<=140.01f&&a.lift>.045f&&a.heel>.025f&&a.advance>.05f,name+" stance",
                $"slide_mm={1000*a.slide:F1} bend_deg={a.bend:F1} lift_mm={1000*a.lift:F1} heel_mm={1000*a.heel:F1} shift_mm={1000*a.advance:F1}");
        }


        IEnumerator Bat132Run(string name,float barrel,int gait=0,bool eyes=false,bool chain=false,bool picture=false){
            var end=new WaitForEndOfFrame();
            onFootView=eyes;
            Arms29Draw(2);
            m10InDir=gait==0?default:guns27Along;m10InRun=gait==2;
            for(int i=0;i<55;i++)yield return end;
            var rig=activePerson;
            var space=eyes?lens.transform:rig.body;
            var sheet=picture?new Bat132Sheet(this):null;
            float speed=m10Vel.magnitude;
            bool moving=gait==0?speed<.16f:gait==1?speed>.3f&&speed<2.8f:speed>2.8f;
            var start=space.InverseTransformPoint(arms29Pose.MultiplyPoint3x4(Vector3.forward*barrel));
            var audit=new Bat132Audit();
            bool tapped=false,pressed=false,through=true;
            float timer=0,hit=-1,from=0,to=0;
            int column=0;
            castTaps.Add(Key.Z);
            for(int i=0;i<170;i++){
                yield return end;
                castTaps.Remove(Key.Z);
                timer+=Time.deltaTime;
                if(i==0){
                    var tip=space.InverseTransformPoint(arms29Pose.MultiplyPoint3x4(Vector3.forward*barrel));
                    pressed=street13Swing>=0&&(tip-start).sqrMagnitude>.000001f;
                }
                if(street13Swing<0)break;
                if(street13Landed&&hit<0)hit=timer;
                if(chain&&!tapped&&street13Swing>=.31f){castTaps.Add(Key.Z);tapped=true;}
                if(tapped&&rig.bat132.join<.999f)through=false;
                audit.Read(rig,arms29Pose,space,barrel,gait==0);
                float t=rig.bat132.elapsed;
                if(t>=.08f&&t<=.14f)from=space.InverseTransformPoint(rig.right.wrist.position).x;
                if(t>=.32f&&t<=.38f)to=space.InverseTransformPoint(rig.right.wrist.position).x;
                float wanted=column switch{0=>Bat132Ready,1=>Bat132Step,2=>.18f,3=>.22f,4=>Bat132Wrap,_=>10};
                if(sheet!=null&&t>=wanted)sheet.Column(column++);
            }
            Bat132Check(pressed&&moving&&through&&Mathf.Abs(hit-.22f)<.012f&&Mathf.Abs(timer-(chain?1.4f:.7f))<.012f&&
                (!eyes||from>.04f&&to<-.04f),name+" timing",
                $"start={pressed} contact={hit:F3} end={timer:F3} mps={speed:F2} across={from:F3}/{to:F3} joined={through}");
            Bat132Report(name,audit,chain?2:1,gait==0,eyes);
            if(sheet!=null){
                bool released=false;
                for(int i=0;i<306;i++){
                    yield return end;
                    released|=rig.bat132.join>0&&rig.bat132.join<1;
                }
                sheet.Column(5);
                sheet.Save(guns27Shots_??Application.persistentDataPath);
                var direction=space.InverseTransformDirection(arms29Pose.MultiplyVector(Vector3.forward));
                Bat132Check(sheet.visible&&column==5&&released&&rig.bat132.join==0&&direction.y<0&&direction.z>0&&
                    rig.right.wrist.position.y<rig.pelvis.position.y+.12f,"carry and sheet",$"columns={column+1} axis={direction}");
            }
            m10InRun=false;m10InDir=default;onFootView=false;
        }

        IEnumerator Bat132Actors(float barrel){
            var end=new WaitForEndOfFrame();
            var member=Factions28Rig(4);
            var gang=new CastRig(folk9Prefabs[member],null,4,true);
            gang.body.localScale=Vector3.one*factions28Scale[4];
            var peer=new CastRig(1,null);
            var guest=new Coop16Guest{at=walker.position+walker.right*2,flags=F16Walking};
            var a=new Bat132Audit();var b=new Bat132Audit();
            gang.body.SetPositionAndRotation(walker.position-walker.right*2,walker.rotation);
            peer.body.SetPositionAndRotation(guest.at,walker.rotation);
            gang.body.gameObject.SetActive(true);peer.body.gameObject.SetActive(true);
            var props=new Street20Props();
            var packet=new Coop29Pose{pose=3,held=Arms29.Rows[2].wire,aim=90};
            long allocated=0;
            for(int i=0;i<=70;i++){
                yield return end;
                float time=i*.01f;
                gang.idle.Apply(time);
                peer.idle.Apply(time);
                if(i%5==0)packet.phase=Coop29Phase(time/Arms29.Rows[2].swing);
                long before=System.GC.GetAllocatedBytesForCurrentThread();
                var pose=Bat132Fighter(gang,time,0);
                if(i>1)allocated+=System.GC.GetAllocatedBytesForCurrentThread()-before;
                Arms29Put(props,2,pose,0,false);props.Finish();
                Coop29WeaponPeer(packet,peer,1,guest,.01f);coop16KnifeProps.Finish();
                a.Read(gang,pose,gang.body,barrel,true);
                b.Read(peer,peer.bat132.pose,peer.body,barrel,true);
            }
            Bat132Report("gang",a,1,true);
            Bat132Report("peer 20 Hz",b,1,true);
            Bat132Check(allocated==0,"warmed pose",$"bytes={allocated}");
            props.Dispose();Destroy(gang.body.gameObject);Destroy(peer.body.gameObject);
        }

        IEnumerator Bat132Probe(){
            int rate=Time.captureFramerate,original=traveler;
            Time.captureFramerate=100;
            var end=new WaitForEndOfFrame();
            Arms30Clear();Guns27Stand();Guns27NoCars();
            move10Scripted=true;
            Move10Put(guns27Spot,Heading(guns27Along));
            Arms29Give(2,0);
            var bat=Arms29.Rows[2];
            Bat132Check(bat.swing==.70f&&bat.lands==.22f&&bat.harm==34&&bat.range==2.1f&&bat.falls==1&&
                bat.gangHarm==30&&bat.interrupt==.36f,"row",$"s={bat.swing} land={bat.lands} harm={bat.harm} range={bat.range}");
            if(Parts116(2)==null){Bat132Check(false,"bat mesh","missing");yield break;}
            float barrel=0;
            foreach(var vertex in Surface77(2,Matrix4x4.identity,null))barrel=Mathf.Max(barrel,vertex.z);
            yield return Bat132Run("standing",barrel,picture:true);
            yield return Bat132Run("chain",barrel,chain:true);
            yield return Bat132Run("first person",barrel,eyes:true);
            yield return Bat132Run("walk",barrel,1);
            yield return Bat132Run("run",barrel,2);
            Move10Put(guns27Spot,Heading(guns27Along));
            for(int n=0;n<25;n++)yield return end;
            int phase=0;
            var down=new Rag10Body();
            foreach(float time in new[]{Bat132Ready,Bat132Step,.18f,.22f,Bat132Wrap,.62f}){
                Arms29Draw(2);
                for(int i=0;i<22;i++)yield return end;
                castTaps.Add(Key.Z);
                for(int i=0;i<75;i++){
                    yield return end;castTaps.Remove(Key.Z);
                    if(street13Swing>=time)break;
                }
                bool reached=street13Swing>=time;
                if(time==.18f||time==.62f){
                    bool queued=time>.22f;
                    bat132Queued=street13Landed=bat132Surface=queued;
                    swingCarry38=.01f;
                    cine132Body=new Missions13Body();
                    bool blocked=!Bat132Allowed(true);
                    cine132Body=null;
                    Bat132Check(blocked&&!bat132Active&&!bat132Queued&&!street13Landed&&!bat132Surface&&
                        street13Swing<0&&swingCarry38==0&&!activePerson.bat132.live&&Bat132Allowed(true),
                        "04 scene interrupts bat",$"queued={queued} at={time:F2}");
                }
                // Exercise the actual gate, restoring the fixture before the next physics tick.
                bool canceled=true;
                for(int reason=0;reason<7;reason++){
                    var old=m10State;var doll=m10Doll;float door=door127Local.elapsed52;bool phone=up14;
                    var outcome=street13Outcome;
                    bat132Active=bat132Queued=true;street13Swing=time;
                    if(reason==0)m10Doll=down;
                    if(reason==1)door127Local.elapsed52=0;
                    if(reason==2)m10State=M10.Swim;
                    if(reason==3)up14=true;
                    if(reason==4)m10State=M10.Stagger;
                    if(reason==5)street13Outcome=2;
                    if(reason==6)Arms29Draw(0);
                    else Bat132Allowed(true);
                    canceled&=!bat132Active&&!bat132Queued&&street13Swing<0;
                    m10State=old;m10Doll=doll;door127Local.elapsed52=door;up14=phone;street13Outcome=outcome;
                }
                for(int i=0;i<24;i++)yield return end;
                Bat132Check(reached&&canceled&&street13Swing<0&&poseRow70==0,
                    "interrupt",$"phase={++phase} at={time:F3} held={arms29Held} swing={street13Swing:F3}");
            }
            int shortest=0,tallest=0;float low=float.MaxValue,high=0;
            for(int i=0;i<travelers.Length;i++){
                ChooseTraveler(i);
                for(int n=0;n<8;n++)yield return end;
                Height27Span(activePerson.body,out var top,out var bottom);
                float height=top.y-bottom.y;
                if(height<=0)continue;
                if(height<low){low=height;shortest=i;}
                if(height>high){high=height;tallest=i;}
            }
            Bat132Check(shortest!=tallest,"heights",$"short={shortest}/{low:F3} tall={tallest}/{high:F3}");
            ChooseTraveler(shortest);yield return Bat132Run("shortest",barrel);
            ChooseTraveler(tallest);yield return Bat132Run("tallest",barrel);
            Arms29Draw(0);ChooseTraveler(original);
            yield return Bat132Actors(barrel);
            bool slope=false;
            foreach(var area in move10Areas){
                yield return Move10Visit(area);
                if(!Walk23Rise(area,60,false,out var at,out var up,out float grade))continue;
                Move10Put(at+up*4,Heading(up));slope=true;
                yield return Bat132Run($"slope {grade:F3}",barrel);
                break;
            }
            Bat132Check(slope,"slope","located="+slope);
            move10Scripted=false;Time.captureFramerate=rate;
        }
    }
}
#endif
