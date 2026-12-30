#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool idle133Complete;
        int idle133Failures;

        // Read the final rig, including fingers. Count a slide only while the test expects a planted shoe.
        sealed class Idle133Meter {
            readonly Transform[] bones;
            readonly Quaternion[] old;
            readonly Vector3[] prior=new Vector3[4];
            readonly Transform[] ends;
            readonly Vector3[] plants=new Vector3[2];
            bool sampled,pinned;
            int count,index,handAt,footAt;
            float degrees,hand,foot,slide,miss;
            internal Idle133Meter(CastRig rig){
                bones=new Transform[rig.named.Count];rig.named.Values.CopyTo(bones,0);
                old=new Quaternion[bones.Length];
                ends=new[]{rig.left.wrist,rig.right.wrist,rig.left.toe,rig.right.toe};
            }
            internal void Read(bool planted,float gap){
                for(int i=0;i<bones.Length;i++){
                    var q=bones[i].localRotation;
                    if(sampled){
                        float angle=Quaternion.Angle(old[i],q);
                        if(angle>degrees){degrees=angle;index=i;}
                    }
                    old[i]=q;
                }
                for(int i=0;i<4;i++){
                    var at=ends[i].position;
                    if(sampled){
                        float step=Vector3.Distance(at,prior[i]);
                        if(i<2){if(step>hand){hand=step;handAt=count;}}
                        else if(step>foot){foot=step;footAt=count;}
                    }
                    if(i>=2&&planted){
                        if(!pinned)plants[i-2]=at;
                        slide=Mathf.Max(slide,Vector3.ProjectOnPlane(at-plants[i-2],Vector3.up).magnitude);
                    }
                    prior[i]=at;
                }
                if(sampled)count++;
                sampled=true;pinned=planted;miss=Mathf.Max(miss,gap);
            }
            internal bool Report(StreamWriter csv,string name,string part){
                bool ok=count>0&&degrees<=25&&hand<=.06f&&foot<=.06f;
                var line=System.FormattableString.Invariant($"{name},{part},{count},{bones[index].name},{degrees:F3},{degrees*60:F1},{hand*100:F2},{foot*100:F2},{slide*100:F2},{miss*100:F2}");
                csv.WriteLine(line);
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} idle133 {line} handFrame={handAt} footFrame={footAt}");
                count=index=0;degrees=hand=foot=slide=0;miss=-1;pinned=false;
                return ok;
            }
            internal void Reset(){sampled=pinned=false;miss=-1;count=0;degrees=hand=foot=slide=0;}
        }

        // One strip for each action. No world lights, cameras or character layers are changed.
        sealed class Idle133Stage {
            internal readonly Transform root;
            internal CastRig rig;
            readonly CastRig[] actors=new CastRig[4];
            internal readonly GameObject phone,log,axe;
            internal readonly Bike29Model cycle;
            internal readonly Break61Set smoke;
            internal readonly Street20Props prop=new();
            internal readonly Boarding52 board=new();
            internal readonly Swim30State swim=new();
            internal readonly Folk9Pose clips=new();
            internal readonly Folk9Fade fade=new();
            internal readonly Anim128Motion placed=new();
            internal Idle133Meter meter;
            internal Rag10Body rise;
            internal Vector3 at;
            internal Quaternion facing;
            readonly Camera camera;
            readonly RenderTexture rt;
            readonly Texture2D sheet;
            const int Tile=320;
            internal Idle133Stage(Homecoming game){
                root=new GameObject("Idle133 stage").transform;
                Traveler(game,0);
                phone=game.slab14?Instantiate(game.slab14.gameObject,root):null;
                var kit=game.shelter28Kit??Shelter28Kit.Load();
                if(kit?.log)log=Instantiate(kit.log,root);
                if(kit?.axe)axe=Instantiate(kit.axe,root);
                var prefab=game.Bike29Prefab?game.Bike29Prefab:Resources.Load<GameObject>("Bike29/TownBike");
                if(prefab)cycle=new Bike29Model(prefab,root);
                if(game.shelter28Root){
                    smoke=game.Break61Make();smoke.struck=true;smoke.root.SetParent(root,false);
                }
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                foreach(var part in root.GetComponentsInChildren<Renderer>(true))part.gameObject.layer=30;
                camera=new GameObject("Idle133 camera").AddComponent<Camera>();
                camera.enabled=false;camera.cullingMask=1<<30;
                camera.orthographic=true;camera.orthographicSize=1.38f;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.3f,.34f,.4f);
                camera.nearClipPlane=.05f;camera.farClipPlane=10;
                rt=RenderTexture.GetTemporary(Tile,Tile,24);camera.targetTexture=rt;
                sheet=new Texture2D(Tile*4,Tile,TextureFormat.RGB24,false);
            }
            internal void Traveler(Homecoming game,int id){
                if(rig!=null)rig.body.gameObject.SetActive(false);
                rig=actors[id]??=new CastRig(id,root);
                rig.body.gameObject.SetActive(true);
                game.Idle133Track(rig);meter=new Idle133Meter(rig);
                foreach(var part in rig.body.GetComponentsInChildren<Renderer>(true)){
                    part.gameObject.layer=30;
                    if(part is SkinnedMeshRenderer skin)skin.forceMatrixRecalculationPerRender=true;
                }
            }
            internal void Picture(int col,string directory,string name){
                var was=RenderTexture.active;
                var dir=facing*new Vector3(.78f,.14f,.72f).normalized;
                var center=rig.pelvis.position+Vector3.up*.14f;
                camera.transform.SetPositionAndRotation(center+dir*5,Quaternion.LookRotation(-dir));
                camera.Render();RenderTexture.active=rt;
                sheet.ReadPixels(new Rect(0,0,Tile,Tile),Tile*col,0,false);
                RenderTexture.active=was;
                if(col==3){
                    sheet.Apply();
                    File.WriteAllBytes(Path.Combine(directory,name+".png"),sheet.EncodeToPNG());
                }
            }
            internal void Dispose(Homecoming game){
                if(rise!=null)game.Rag10End(rise);
                if(game.rag10Dolls.TryGetValue(actors[0],out var doll)){
                    if(doll?.holder)Destroy(doll.holder);
                    game.rag10Dolls.Remove(actors[0]);
                }
                if(log)game.shelter28Sizes.Remove(log);
                prop.Dispose();camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
                Destroy(camera.gameObject);Destroy(sheet);Destroy(root.gameObject);
            }
        }

        const float Idle133Dt=1f/60;
        IEnumerator Idle133Probe(){
            testThrottle=false;
            for(int i=0;i<600&&(!ready||!folk9On||activePerson==null||!folkReady);i++)yield return null;
            if(!ready||!folk9On||activePerson==null){Debug.LogError("idle133 missing traveler");yield break;}
            int rate=Time.captureFramerate;Time.captureFramerate=60;
            var stage=new Idle133Stage(this);
            string path=Path.Combine(TestFolder,"idle133");Directory.CreateDirectory(path);
            try{
                using var csv=new StreamWriter(Path.Combine(path,"poses.csv"));
                csv.WriteLine("action,part,intervals,joint,deg_per_frame,deg_per_s,hand_cm,foot_cm,plant_drift_cm,contact_gap_cm");
                foreach(var name in new[]{"car-enter","car-exit","cycle","motorcycle","boat","bus","door",
                    "phone","call","camera","sit","smoke","lean","talk","pay","pickup","pocket","log",
                    "chop","stone","basketball","vault","climb","swim","arrest","get-up"}){
                    yield return Idle133Trial(stage,csv,path,name,0,0);
                }
                for(int row=1;row<Arms29.Count;row++){
                    yield return Idle133Trial(stage,csv,path,"draw-"+row,row,0);
                    yield return Idle133Trial(stage,csv,path,"swap-"+row,row,row==1?Arms29.Count-1:row-1);
                    if(row>=Arms29.FirstGun)yield return Idle133Trial(stage,csv,path,"reload-"+row,row,row);
                }
                for(int i=1;i<(int)Idle133Gesture.Check;i++){
                    int actor=i<=8?(i-1)/2:0;
                    if(actor>=travelers.Length)continue;
                    if((i&1)!=0&&i<=9)stage.Traveler(this,actor);
                    yield return Idle133Trial(stage,csv,path,"idle-"+(Idle133Gesture)i,0,0,(Idle133Gesture)i);
                }
                yield return Idle133Trial(stage,csv,path,"check-gun",7,7,Idle133Gesture.Check);
                idle133Complete=true;
                Debug.Log($"AMHERST idle133 finished, {idle133Failures} failed, {path}");
            }finally{stage.Dispose(this);Time.captureFramerate=rate;}
        }

        IEnumerator Idle133Trial(Idle133Stage s,StreamWriter csv,string path,string name,int row,int from,Idle133Gesture gesture=0){
            var rig=s.rig;
            bool carCase=name=="car-enter"||name=="car-exit",enter=name=="car-enter";
            bool reload=row>0&&from==row&&gesture==0;
            bool bench=name=="sit"||name=="smoke";
            bool planted=!carCase&&!bench&&name is not ("boat" or "bus" or "cycle" or "motorcycle" or "swim" or "climb" or "vault" or "get-up");
            if(bench&&!shelter28Sited||name=="cycle"&&s.cycle==null||name=="smoke"&&s.smoke==null||name=="log"&&!s.log||
                name=="chop"&&!s.axe||name is "phone" or "call" or "camera"&&!s.phone){
                Debug.LogError($"PROBE FAIL idle133 missing prop for {name}");idle133Failures++;yield break;
            }
            s.at=car.position;s.facing=Quaternion.Euler(0,car.eulerAngles.y,0);
            if(bench){
                s.at=shelter28Site.World(shelter28Seats[0],0,-Shelter28Site.Deep+.42f);s.facing=shelter28Site.turn;
            }
            if(name is "get-up" or "climb"){s.at.y=Rag10Ground(s.at);s.facing=walker.rotation;}
            var at=s.at;var q=s.facing;
            var f=q*Vector3.forward;var r=q*Vector3.right;var u=Vector3.up;
            var outside=at-r*1.48f+f*.12f;
            int length=reload?Mathf.CeilToInt(Arms29.Rows[row].reload*60):name switch{
                "get-up"=>181,"smoke"=>250,"swim"=>115,"climb"=>85,"vault"=>60,"stone"=>68,"chop"=>100,
                "door"=>19,"pay"=>69,"pickup"=>52,_=>gesture!=0?148:62};
            for(int pass=0;pass<2;pass++){
                bool cut=pass!=0;
                s.meter.Reset();rig.idle133.Cut();s.fade.Reset();s.placed.Reset();s.swim.Start();
                rig.idle133.draw=from!=0?1:0;
                rig.holdFrame116=rig.left.frame79=rig.right.frame79=-2;rig.bat132=default;
                if(s.phone)s.phone.SetActive(false);
                if(s.log)s.log.SetActive(false);
                if(s.axe)s.axe.SetActive(false);
                if(s.smoke!=null)s.smoke.root.gameObject.SetActive(false);
                if(s.cycle!=null)s.cycle.Bike29Root.gameObject.SetActive(false);
                rig.body.localScale=Vector3.one;
                rig.body.SetPositionAndRotation(carCase?outside:at,q);
                rig.idle.Apply(0);
                if(carCase){
                    if(!enter)Idle133Seat(s);
                    s.board.Capture(rig,true);
                    s.board.Begin(enter,null,touring,touring?coupe:concept,at,q,outside);
                    length=Mathf.CeilToInt(60*(s.board.walk+Open18Long+Climb18Long+Shut18Long));
                }
                if(name=="get-up"){
                    rig.pelvis.position=at+u*.21f;
                    rig.pelvis.rotation=Quaternion.AngleAxis(-86,r)*rig.pelvis.rotation;
                    s.rise=Rag10Start(rig,rig.person.female?1:0,default,default,default);
                    if(s.rise==null){Debug.LogError("PROBE FAIL idle133 rag unavailable");idle133Failures++;yield break;}
                    Rag10Park(s.rise);Rag10Rise(s.rise);Rag10Rising(s.rise,0);
                }
                int end=cut?(name=="chop"?9:carCase?length/2:Mathf.Max(5,length/3)):length;
                int tail=planted?42:76;
                for(int i=-2;i<=end+tail;i++){
                    bool before=i<0,after=i>=end;
                    float t=Mathf.Clamp01(i/(float)length),seconds=Mathf.Max(0,i)*Idle133Dt;
                    float gap=-1;
                    var action=Idle133Action.Free;
                    Transform prop=null;
                    rig.body.localScale=Vector3.one;
                    rig.body.SetPositionAndRotation(at,q);rig.idle.Apply(.08f);
                    if((before||after)&&name=="vault"){
                        s.clips.Begin();s.clips.Add(people20.sets[rig.person.female?1:0]["idle_neutral_01"],.08f,1);
                        s.fade.Blend(s.clips,100,.22f,Idle133Dt);s.clips.Apply(rig.person);
                    }
                    if(before&&name is "swim" or "climb")s.placed.Apply(rig.steps48.body,100,.2f,Idle133Dt);
                    int held=before?from:after?(reload&&!cut?row:0):row;
                    if(row>0){
                        rig.idle133.draw=Idle133Draw(rig.idle133.draw,i==0&&from!=row,held!=0,Idle133Dt);
                        if(after&&!cut&&rig.idle133.draw>0)held=row;
                    }
                    if(held>0){
                        float work=reload&&!before&&!after?t:0;
                        rig.idle133.gunCheck=gesture==Idle133Gesture.Check?t:0;
                        var pose=held>=Arms29.FirstGun?Gun77(rig,held,f,0,0,work,0):Arms29HoldTool(rig,held,-1);
                        Idle133Weapon(rig,held,Idle133Dt,ref pose,-1,work);
                        Arms29Put(s.prop,held,pose,work,false);s.prop.Idle133CameraLayer();
                        var grip=WeaponGrip81(held);
                        gap=Vector3.Distance(Center77(rig.right,grip.radius77*rig.WorldSize),pose.MultiplyPoint3x4(grip.right77));
                        if(work==0&&grip.leftRadius77>0&&t>.5f&&held!=2&&rig.idle133.draw>=1)
                            gap=Mathf.Max(gap,Vector3.Distance(Center77(rig.left,grip.leftRadius77*rig.WorldSize),pose.MultiplyPoint3x4(grip.left77)));
                    }else if(after&&!cut&&name is "phone" or "camera" or "call"&&i-end<17){
                        float weight=Mathf.Max(0,1-(i-end+1)*Idle133Dt*3.4f);
                        action=Idle133Action.Phone;prop=s.phone.transform;
                        s.phone.SetActive(weight>.35f);
                        Coop29HoldPhone(rig,rig.body,prop,weight,weight>.35f);
                    }else if(carCase){
                        if(before?!enter:enter&&!cut)Idle133Seat(s);
                        else rig.body.position=outside;
                        if(!before&&!after){
                            s.board.Pose(this,at,q,seconds,Idle133Dt);
                            float a=seconds-s.board.walk;
                            if(a>=Boarding52.Take55&&a<=Open18Long)
                                gap=Vector3.Distance(Arms29Palm(enter?s.board.inner:s.board.outer),s.board.Handle(enter,s.board.Swing(a)));
                        }
                    }else if(name=="get-up"&&!after){
                        Rag10Rising(s.rise,before?0:Idle133Dt);action=Idle133Action.Rise;
                    }else if(name=="smoke"&&(!cut||!after)){
                        Shelter28Sit(rig,0,0);action=Idle133Action.Seat;
                        s.smoke.root.gameObject.SetActive(!before&&!after);
                        if(!before&&!after){
                            action=Idle133Action.Smoke;s.smoke.time=s.smoke.age=seconds;
                            Break61Pose(s.smoke,rig,0);
                            if(seconds>1.7f&&seconds<3.1f)gap=Vector3.Distance(s.smoke.mouthEnd,Break61Mouth(rig,out _));
                        }
                    }else if(!before&&!after){
                        if(gesture!=0){action=Idle133Action.Gesture;Idle133Act(rig,gesture,t);}
                        else action=Idle133Sample(s,name,t,seconds,out prop,out gap);
                    }else if(name=="climb"&&after){
                        s.placed.Apply(rig.steps48.body,100,.32f,Idle133Dt);
                    }else if(name=="swim"&&after){
                        if(i==end)s.swim.leaving=1;
                        Swim30Settle(s.swim,rig,q,Idle133Dt);
                    }
                    if(cut&&after){
                        if(name=="talk"){action=Idle133Action.HandsUp;Idle133Surrender(rig);}
                        else{action=Idle133Action.Talk;Idle133Speak(rig,seconds);}
                    }
                    if(held==0){
                        bool direct=carCase&&!after||name is "climb" or "vault" or "swim"&&!after||action==Idle133Action.Rise;
                        Idle133Shown(rig,action,Idle133Dt,prop,direct);
                        if(!before&&!after)gap=Idle133Gap(s,name,t,gap);
                    }
                    if(after){
                        if(s.phone&&prop!=s.phone.transform)s.phone.SetActive(false);
                        if(s.cycle!=null)s.cycle.Bike29Root.gameObject.SetActive(false);
                        if(s.log)s.log.SetActive(false);
                        if(s.axe)s.axe.SetActive(false);
                        if(s.smoke!=null)s.smoke.root.gameObject.SetActive(false);
                    }
                    s.prop.Finish();
                    if(cut&&i==end-1)s.meter.Reset();
                    if(i>=-1)s.meter.Read(planted,gap);
                    if(!cut&&i==Mathf.Min(8,end/3))s.Picture(0,path,name);
                    if(!cut&&i==(name=="chop"?12:end/2))s.Picture(1,path,name);
                    if(!cut&&i==end+tail)s.Picture(2,path,name);
                    if(cut&&i==end+4)s.Picture(3,path,name);
                    if(!cut&&(i==Mathf.Min(14,end-2)||i==end-1||i==end+tail)||cut&&i==end+tail){
                        if(!s.meter.Report(csv,name,cut?"interrupt":i>=end?"end":i==end-1?"active":"start"))idle133Failures++;
                    }
                    yield return null;
                }
                if(s.rise!=null){Rag10End(s.rise);s.rise=null;}
            }
            csv.Flush();
        }

        float Idle133Gap(Idle133Stage s,string name,float t,float gap){
            var rig=s.rig;
            if(t>.8f){
                if(name=="cycle")gap=Vector3.Distance(Arms29Palm(rig.right),s.cycle.Bike29Fork.TransformPoint(.281f,.3281f,-.1806f));
                if(name=="motorcycle")gap=Vector3.Distance(Arms29Palm(rig.right),s.at+s.facing*new Vector3(.3027f,1.0689f,.2125f));
                if(name=="boat")gap=Vector3.Distance(Arms29Palm(rig.left),s.at+s.facing*new Vector3(.035f,.725f,-1.84f));
            }
            if(name=="chop"){
                var grip=grips77[12];
                var axe=s.axe.transform;
                gap=Vector3.Distance(Center77(rig.right,grip.radius77),axe.TransformPoint(grip.right77));
                if(t<.96f)gap=Mathf.Max(gap,Vector3.Distance(Center77(rig.left,grip.leftRadius77),axe.TransformPoint(grip.left77)));
            }
            if(name=="log"&&t>.65f){
                var bounds=Shelter28Size(s.log);
                var local=s.log.transform.InverseTransformPoint(Arms29Palm(rig.right));
                gap=Vector3.Distance(local,bounds.ClosestPoint(local));
            }
            if(name is "phone" or "call" or "camera"&&t>.5f){
                for(int j=0;j<5;j++){
                    var pad=s.phone.transform.InverseTransformPoint(Pad77(rig.right,j));
                    gap=Mathf.Max(gap,Vector3.Distance(pad,slabMesh14.bounds.ClosestPoint(pad))-Skin77(rig.right,j));
                }
            }
            if(name=="basketball"&&t>.32f&&t<.58f){
                float lift=Mathf.SmoothStep(0,1,t*62*Idle133Dt/Hoops21Host.Hoops21Top);
                var ball=s.at+s.facing*Vector3.forward*Mathf.Lerp(.34f,.22f,lift)+Vector3.up*Mathf.Lerp(1.15f,2.05f,lift);
                gap=Mathf.Abs(Vector3.Distance(Arms29Palm(rig.right),ball)-Hoops21Host.Hoops21Radius);
            }
            if(name=="climb"&&t>.25f&&t<.55f)
                gap=Vector3.Distance(rig.right.wrist.position,s.at+s.facing*new Vector3(.23f,1.285f,.35f));
            if(name is "pickup" or "door" or "pay" or "pocket"){
                bool contact=name switch{"door"=>t>.73f,"pickup"=>t>.34f&&t<.41f,_=>t>.61f&&t<.69f};
                if(contact){
                    var target=s.at+s.facing*new Vector3(.17f,name=="pickup"?.92f:1.09f,.44f);
                    gap=Vector3.Distance(Arms29Palm(rig.right),name=="pocket"?Idle133Pocket(rig):target);
                }
            }
            return gap;
        }

        void Idle133Seat(Idle133Stage s){
            var rig=s.rig;rig.seat.Apply(0);
            TravelerCabin(out var seat,out var column,out float radius,out float scale);
            rig.body.localScale=Vector3.one*scale;
            rig.pelvis.position=s.at+s.facing*seat;
            var turn=s.facing*Quaternion.Euler(20,0,0);
            var hub=s.at+s.facing*column;
            PlaceArm(rig.left,hub-turn*Vector3.right*radius,turn,s.facing);
            PlaceArm(rig.right,hub+turn*Vector3.right*radius,turn,s.facing);
        }

        Idle133Action Idle133Sample(Idle133Stage s,string name,float t,float seconds,out Transform prop,out float gap){
            var rig=s.rig;var at=s.at;var q=s.facing;
            var f=q*Vector3.forward;var r=q*Vector3.right;var u=Vector3.up;
            var set=people20.sets[rig.person.female?1:0];
            gap=-1;prop=null;
            switch(name){
                case "cycle":
                    s.cycle.Bike29Root.gameObject.SetActive(true);
                    s.cycle.Bike29Root.SetPositionAndRotation(at,q);
                    s.cycle.Bike29Pose(0,0,0,0,false);s.cycle.Bike29Seat(rig,true,0);
                    return Idle133Action.Cycle;
                case "motorcycle":
                    Idle133Saddle(rig,rig.body,q,0);
                    return Idle133Action.Ride;
                case "boat":
                    rig.seat.Apply(0);rig.pelvis.position=at+q*(Lake27Table.Seat+new Vector3(0,.1f,.02f));
                    Coop29BoatPose(rig,rig.body,0,at);
                    return Idle133Action.Boat;
                case "bus":
                    rig.seat.Apply(0);rig.pelvis.position=at+q*Bus30Place(0);return Idle133Action.Bus;
                case "sit":Shelter28Sit(rig,0,t);return Idle133Action.Seat;
                case "lean":
                    s.clips.Begin();s.clips.Add(set[Switch30Clips[9]],t,1);s.clips.Apply(rig.person);
                    rig.spine.rotation=Quaternion.AngleAxis(-14,r)*rig.spine.rotation;return Idle133Action.Lean;
                case "phone":case "call":case "camera":
                    int mode=name=="phone"?0:name=="call"?1:2;
                    prop=s.phone.transform;
                    float weight=Mathf.Clamp01(seconds*3.4f);
                    s.phone.SetActive(weight>.35f);Coop29HoldPhone(rig,rig.body,prop,weight,weight>.35f,mode);
                    return mode==0?Idle133Action.Phone:mode==1?Idle133Action.Call:Idle133Action.Camera;
                case "talk":Idle133Speak(rig,seconds);return Idle133Action.Talk;
                case "log":
                    s.log.SetActive(true);prop=s.log.transform;Shelter28CarryPose(rig,s.log);
                    return Idle133Action.Carry;
                case "chop":
                    s.axe.SetActive(true);prop=s.axe.transform;
                    if(seconds<1.6f)Shelter28ChopPose(Idle133Dt,rig,s.axe,seconds/.5f,false,default);
                    else Shelter28AxeAtSide(Idle133Dt,rig,s.axe);
                    return seconds<1.6f?Idle133Action.Chop:Idle133Action.Axe;
                case "stone":
                    float time=seconds-.32f;
                    Idle133Throw(rig,f,time<0,Mathf.Max(0,time),Mathf.SmoothStep(0,1,seconds/.29f)*
                        (1-Mathf.SmoothStep(0,1,(time-.31f)/.49f)));return Idle133Action.Stone;
                case "basketball":
                    float lift=Mathf.SmoothStep(0,1,seconds/Hoops21Host.Hoops21Top);
                    var ball=at+f*Mathf.Lerp(.34f,.22f,lift)+u*Mathf.Lerp(1.15f,2.05f,lift);
                    float hold=1-Mathf.SmoothStep(0,1,(seconds-Hoops21Host.Hoops21Top)/.4f);
                    Hoops21Arm(rig,ball-f*.134f-u*.09f+r*.03f,hold,ball-r*.139f-f*.06f-u*.05f,hold);
                    return Idle133Action.Ball;
                case "vault":
                    s.clips.Begin();s.clips.Add(set["vault"],Mathf.Lerp(M10VaultFrom,M10VaultTo,t),1);
                    s.fade.Blend(s.clips,0,.16f,Idle133Dt);s.clips.Apply(rig.person);return Idle133Action.Free;
                case "climb":
                    var edge=m10Edge;float top=m10TopY,ground=m10FromY,err=m10HandError,worst=m10HandWorst;
                    try{
                        m10Edge=at+u*1.24f+f*.4f;m10TopY=m10Edge.y;m10FromY=at.y;
                        Move10Climbing(rig,at,f,r,u,.94f*rig.WorldSize,t);
                    }finally{m10Edge=edge;m10TopY=top;m10FromY=ground;m10HandError=err;m10HandWorst=worst;}
                    s.placed.Apply(rig.steps48.body,(int)M10.Mantle,.16f,Idle133Dt);return Idle133Action.Free;
                case "swim":
                    Swim30Shape(s.swim,rig,f,r,1.4f,true,at.y+1.38f,at.y,0,0,Idle133Dt,true);
                    s.placed.Apply(rig.steps48.body,(int)M10.Swim,Swim30Blend,Idle133Dt);
                    Swim30Keep(s.swim,rig,q);return Idle133Action.Free;
                case "arrest":Idle133Surrender(rig);return Idle133Action.HandsUp;
                case "pickup":case "door":case "pay":case "pocket":
                    var kind=name=="pay"?Idle133Action.Pay:name=="door"?Idle133Action.Door:
                        name=="pickup"?Idle133Action.Pickup:Idle133Action.Pocket;
                    var point=at+f*.44f+r*.17f+u*(name=="pickup"?.92f:1.09f);
                    Idle133Reach(rig,kind,point,t);
                    return kind;
                default:throw new System.ArgumentException(name);
            }
        }
    }
}
#endif
