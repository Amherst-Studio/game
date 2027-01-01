#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool passed52;
        long bytes52;
        struct Contact52 {
            static float Horizontal53(Vector3 d)=>100*Mathf.Sqrt(d.x*d.x+d.z*d.z);
            bool loaded,toe;
            Vector3 anchor,heelWas,toeWas;
            internal float slip,before53,after53;
            internal int steps;
            internal void Read(BodySide leg,bool down,bool tip,Vector3 pre,Vector3 post){
                var heel=leg.ankle.position;var front=leg.toe.position;
                var p=tip?front:heel;
                if(down){
                    if(!loaded){anchor=p;steps++;}
                    else if(toe!=tip)anchor=tip?toeWas:heelWas;
                    before53=Mathf.Max(before53,Horizontal53(pre-anchor));
                    after53=Mathf.Max(after53,Horizontal53(post-anchor));
                    var drift=p-anchor;drift.y=0;
                    slip=Mathf.Max(slip,drift.magnitude*100);
                }
                heelWas=heel;toeWas=front;toe=tip;loaded=down;
            }
        }
        sealed class Measure52 {
            readonly Transform[] bones;
            readonly Quaternion[] before;
            Contact52 outer,inner;
            float hand,jump,knee,roof=999,sill=999,lastSwing;
            long bytes;
            int opening,closing,frames;
            bool missing;
            int limited53;
            float sillTime59;
            Transform sillPoint59;
            float pre53,post53,cross53=999;
            struct Peak55 {
                internal Transform bone55;
                internal float angle55,time55;
                internal string phase55;
                internal string Describe55() => bone55?$"{bone55.name}@{time55:F3}/{phase55}/{angle55:F2}":"none";
            }
            Peak55 worst55,other55;
            void Record55(Transform bone,float delta,float t,string phase){
                var peak=new Peak55{bone55=bone,angle55=delta,time55=t,phase55=phase};
                if(delta>worst55.angle55){
                    if(phase!=worst55.phase55)other55=worst55;
                    worst55=peak;
                }else if(phase!=worst55.phase55&&delta>other55.angle55)other55=peak;
            }
            internal Measure52(CastRig rig){
                bones=new Transform[rig.named.Count];rig.named.Values.CopyTo(bones,0);
                before=new Quaternion[bones.Length];
                for(int i=0;i<bones.Length;i++)before[i]=bones[i].localRotation;
            }
            void Shoe(Boarding52 m,BodySide leg,bool planted,ref Contact52 contact,float time59){
                var soles=m.rig.steps48.soles;
                var foot=leg.sign<0?soles.left:soles.right;
                bool near=leg==m.inner;
                contact.Read(leg,planted,m.approaching&&foot.OnToe,near?m.nearBefore53:m.farBefore53,
                    near?m.nearAfter53:m.farAfter53);
                var a=m.Local(leg.ankle.position);var b=m.Local(leg.toe.position);
                float scale=m.rig.body.lossyScale.y;
                float clearance53=999;
                if(Mathf.Abs(a.x*m.side-m.width)<.085f)clearance53=Mathf.Min(clearance53,100*(a.y-leg.heelHeight*scale-m.sill));
                if(Mathf.Abs(b.x*m.side-m.width)<.085f)clearance53=Mathf.Min(clearance53,100*(b.y-leg.toeHeight*scale-m.sill));
                if(clearance53<sill){
                    sill=clearance53;sillTime59=time59;
                    sillPoint59=Mathf.Abs(a.x*m.side-m.width)<.085f&&clearance53==100*(a.y-leg.heelHeight*scale-m.sill)?leg.ankle:leg.toe;
                }
                if(near?m.crossingNear53:m.crossingFar53)cross53=Mathf.Min(cross53,clearance53);
            }
            float door55=999;
            // In panel space the rear edge is fixed. Clamp height at the lower corner
            // so a shoe passing underneath it keeps its vertical clearance.
            void Edge55(Vector3 a,Vector3 b,Bounds box,float radius,float scale){
                // Distance to the rear face is convex along each limb.
                var delta=b-a;
                float low=0,high=1;
                for(int i=0;i<13;i++){
                    float mid=(low+high)*.5f;
                    var p=a+delta*mid;
                    if(Vector3.Dot(p-box.ClosestPoint(p),delta)<0)low=mid;
                    else high=mid;
                }
                var nearest=a+delta*((low+high)*.5f);
                door55=Mathf.Min(door55,100*(Vector3.Distance(nearest,box.ClosestPoint(nearest))*scale-radius));
            }
            static Vector3 DoorLocal55(Transform panel,Boarding52 m,Vector3 p)=>
                panel?panel.InverseTransformPoint(p):m.Local(p);
            void Clearance55(Transform panel,Boarding52 m,BodySide leg){
                var hip=DoorLocal55(panel,m,leg.thigh.position);
                var knee=DoorLocal55(panel,m,leg.knee.position);
                var heel=DoorLocal55(panel,m,leg.ankle.position);
                var toe=DoorLocal55(panel,m,leg.toe.position);
                float size=m.rig.WorldSize,scale=panel?panel.lossyScale.y:1;
                var box=m.panel.box;
                box.max=new Vector3(box.max.x,box.max.y,box.min.z);
                Edge55(DoorLocal55(panel,m,m.rig.pelvis.position),hip,box,.115f*size,scale);
                Edge55(hip,knee,box,.085f*size,scale);
                Edge55(knee,heel,box,.071f*size,scale);
                Edge55(heel,toe,box,.065f*size,scale);
            }
            internal float Door94(Homecoming game,CastRig officer){
                var m=game.motion52;
                var drawn=Neighborhood.Player18.shown52;
                var panel=m.door<0?game.doors18.Door52(game.doors18Side):
                    drawn!=null&&m.door<drawn.Length?drawn[m.door]:null;
                if(!panel||m.panel.box.size.z<=0)return float.NegativeInfinity;
                Clearance55(panel,m,m.inner);
                Clearance55(panel,m,m.outer);
                Body94(panel,m.panel.box,m.rig);
                Body94(panel,m.panel.box,officer);
                return door55;
            }
            void Body94(Transform panel,Bounds box,CastRig rig){
                var hip=panel.InverseTransformPoint(rig.pelvis.position);
                var neck=panel.InverseTransformPoint(rig.head.position);
                Edge55(hip,neck,box,.135f,panel.lossyScale.y);
                for(int i=0;i<2;i++){
                    var arm=i==0?rig.left:rig.right;
                    var elbow=panel.InverseTransformPoint(arm.lower.position);
                    Edge55(panel.InverseTransformPoint(arm.upper.position),elbow,box,.055f,panel.lossyScale.y);
                    Edge55(elbow,panel.InverseTransformPoint(arm.wrist.position),box,.04f,panel.lossyScale.y);
                }
            }
            internal void Sample(Homecoming game){
                var m=game.motion52;var rig=game.activePerson;
                float t=game.Playing55?game.board18Time-game.board18Walk:Open18Long+Climb18Long+Shut18Long;
                string phase=!game.Playing55?"handoff":t<0?"walk":t<Boarding52.Take55?"reach":
                    t<Open18Long?"open":t<Open18Long+Climb18Long?"climb":
                    t<Open18Long+Climb18Long+Shut18Long-Boarding52.Release55?"shut":"release";
                for(int i=0;i<bones.Length;i++){
                    var b=bones[i];var rotation=b.localRotation;
                    float delta=Quaternion.Angle(before[i],rotation);
                    if(b==rig.left.knee||b==rig.right.knee)knee=Mathf.Max(knee,delta);
                    else {jump=Mathf.Max(jump,delta);Record55(b,delta,t,phase);}
                    before[i]=rotation;
                }
                if(!game.Playing55)return;
                if(m.limited53)limited53++;
                frames++;bytes+=game.bytes52;
                var head=m.Local(rig.head.position);
                float crown=game.TravelerCrown/game.driver.localScale.y*rig.body.lossyScale.y;
                // A standing head beside the car has not started passing under the roof.
                if(t>=Open18Long&&t<=Open18Long+Climb18Long&&Mathf.Abs(head.x*m.side-m.width)<.16f)
                    roof=Mathf.Min(roof,100*(m.roof-head.y-crown));
                Shoe(m,m.outer,m.outerDown,ref outer,t);Shoe(m,m.inner,m.innerDown,ref inner,t);
                float swing=game.Board18Swing;
                if(swing!=lastSwing){
                    bool opens=swing>lastSwing;
                    if(opens)opening++;else closing++;
                    bool outside=opens==m.entering;
                    var drawn=Neighborhood.Player18.shown52;
                    var panel=m.door<0?game.doors18.Door52(game.doors18Side):
                        drawn!=null&&m.door<drawn.Length?drawn[m.door]:null;
                    // The shut frame uses the intact shell again.
                    if(!panel&&swing>0)missing=true;
                    var doorFrame55=panel?panel:m.model;
                    if(panel||swing==0){
                        Clearance55(doorFrame55,m,m.inner);
                        Clearance55(doorFrame55,m,m.outer);
                    }
                    var point=panel?panel.TransformPoint(m.GripPoint(outside)):m.Handle(outside,0);
                    pre53=Mathf.Max(pre53,100*Vector3.Distance(point,m.palmBefore53));
                    post53=Mathf.Max(post53,100*Vector3.Distance(point,m.palmAfter53));
                    hand=Mathf.Max(hand,100*Vector3.Distance(point,Arms29Palm(outside?m.inner:m.outer)));
                }
                lastSwing=swing;
            }
            internal bool Report(string label,float walk,bool valid){
                float slip=Mathf.Max(inner.slip,outer.slip),seconds=frames/60f;
                bool ok=valid&&!missing&&opening>0&&closing>0&&lastSwing==0&&inner.steps>0&&outer.steps>0&&
                    door55>0&&door55<999&&hand<3&&slip<=3&&jump<=15&&knee<=20&&roof>=0&&roof<999&&sill>=0&&sill<999&&
                    seconds<=walk+Open18Long+Climb18Long+Shut18Long+1f/60&&bytes==0;
                Debug.Log($"board52 {label} 60 Hz hand_cm={hand:F2} slip_cm={slip:F2} joint_deg={Mathf.Max(jump,knee):F2} nonknee_deg={jump:F2} knee_deg={knee:F2} roof_cm={roof:F2} sill_cm={sill:F2} seconds={seconds:F3} bytes/frame={bytes/(double)Math.Max(1,frames):F2} swing_frames={opening}/{closing} missing_panel={missing} limited_frames={limited53}/{frames} hand_before_cm={pre53:F2} hand_after_cm={post53:F2} foot_before_cm={Mathf.Max(inner.before53,outer.before53):F2} foot_after_cm={Mathf.Max(inner.after53,outer.after53):F2} crossing_sill_cm={cross53:F2} door_cm={door55:F2} worst={worst55.Describe55()} other={other55.Describe55()} sill_point={sillPoint59?.name}@{sillTime59:F3} contacts={inner.steps}/{outer.steps} PROBE {(ok?"PASS":"FAIL")}");
                return ok;
            }
        }
        IEnumerator BoardProbe52(){
            double until=Time.realtimeSinceStartupAsDouble+190;
            while(!ready&&Time.realtimeSinceStartupAsDouble<until)yield return null;
            if(!ready||Valley.Headless||Life21Dedicated){Debug.LogError("board52 PROBE FAIL needs a rendered game");yield break;}
            testing=mute=trafficNone=board18Shown=move10Scripted=true;
            // Testing normally disables Move10, leaving scripted runners at the start.
            move10Known=move10On=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            Valley.RequestHour(13,true);Valley.RequestWeather(0,true);
            string folder=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrEmpty(folder))folder=TestFolder;
            Directory.CreateDirectory(folder);
            if(!ProbeRoad()){Debug.LogError("board52 PROBE FAIL no road");yield break;}
            Crash8Straight();
            var spot=Crash8At(20,0);
            var end=new WaitForEndOfFrame();
            Time.captureFramerate=60;
            static bool At53(float t,float x)=>Mathf.Abs(Boarding52.Sweep53(t)-x)<1e-6f&&Mathf.Abs(Boarding52.Sweep53(1-t)-(1-x))<1e-6f;
            bool all=At53(-1,0)&&At53(.09f,.0225f/.82f)&&At53(.18f,.09f/.82f)&&At53(.295f,.25f);
            if(!all)Debug.LogError("board52 PROBE FAIL door sweep");
            foreach(int id in new[]{Cars18.Sedan,Cars18.Muscle,Cars18.Van,-2})
            foreach(int side in new[]{-1,1})
            foreach(bool running in new[]{false,true}){
                // A failed return must not leave a second car over the next subject.
                Street13CarsDispose();
                Course18Take(id);Place(spot,Heading(crash8Along));
                if(id>=0){street13OwnMap=spot+crash8Along*30;street13OwnHeading=heading;street13OwnDeck=null;}
                speed=0;cockpit=hood=false;crash8Scripted=true;
                for(int n=0;n<6;n++)yield return null;
                var at=car.position;var turn=car.rotation;
                var away=Direction(heading+Mathf.PI*.5f)*side;
                float z=id>=0?Cars18.Body(id).Stand.z:.12f;
                var center=spot+Direction(heading)*z;
                var aim=at+turn*new Vector3(side*.89f,.92f,z);
                HoldCamera(aim+turn*new Vector3(side*4.3f,.22f,-1.65f),aim,34);
                foreach(bool into in new[]{false,true}){
                    string label=(id<0?"touring":id==Cars18.Muscle?"coupe":Cars18.Body(id).name)+
                        (side<0?"-left":"-right")+(into?"-in":"-out")+(running?"-run":"-stand");
                    if(into){
                        Move10Put(center+away*(running?3.25f:2.02f),Heading(-away));
                        if(running){
                            m10InDir=-away;m10InRun=true;
                            for(int n=0;n<55&&Vector2.Dot(player-center,away)>2.02f;n++)yield return null;
                        }else for(int n=0;n<12;n++)yield return null;
                    }
                    if(into&&running)Debug.Log($"board52 {label} approach_m={Vector2.Dot(player-center,away):F2} speed={m10Vel.magnitude:F2} nearby={Street13Nearby().kind}");
                    bool runSeen=into&&m10Vel.magnitude>2.3f;
                    var stats=new Measure52(activePerson);
                    var sheet=new Texture2D(768,768,TextureFormat.RGB24,false);
                    Board18Ask();
                    if(!into){
                        ToggleCar();
                        if(walking)player=center+away*1.94f;
                    }else if(id>=0){
                        if(!Street13Take())Debug.LogError($"board52 {label} out of reach");
                    }
                    else ToggleCar();
                    m10InDir=default;m10InRun=false;
                    yield return null;
                    yield return end;
                    bool valid=Playing55&&board18In==into&&motion52.side==side&&
                        (id<0?board18Door<0:board18Door>=0&&street13Type==id);
                    int cell=0;
                    for(int frame=0;frame<185;frame++){
                        if(Time.realtimeSinceStartupAsDouble>=until){
                            Debug.LogError($"board52 {label} PROBE FAIL timeout");yield break;
                        }
                        stats.Sample(this);
                        if(!into&&m10Vel.magnitude>2.3f)runSeen=true;
                        if(!Playing55)break;
                        if(!into&&running&&board18Time>.98f){m10InDir=away;m10InRun=true;}
                        float t=board18Time-board18Walk;
                        // Keep the fourth and eleventh pictures in the middle of each swing.
                        float shot55=cell switch{
                            1=>0,2=>Boarding52.Take55,3=>(Boarding52.Take55+Open18Long)*.5f,
                            10=>Open18Long+Climb18Long+(Shut18Long-Boarding52.Release55)*.5f,
                            11=>Open18Long+Climb18Long+Shut18Long-.035f,
                            _=>Open18Long+(cell-4)*Climb18Long/5
                        };
                        if(cell<12&&(cell==0||t>=shot55)){
                            Picture48(sheet,cell++);
                        }
                        yield return end;
                    }
                    m10InDir=default;m10InRun=false;
                    all&=stats.Report(label,board18Walk,valid&&cell==12&&!Playing55&&(!running||runSeen));
                    sheet.Apply();File.WriteAllBytes(Path.Combine(folder,"board52-"+label+".png"),sheet.EncodeToPNG());
                    Destroy(sheet);
                    yield return null;
                }
                ReleaseCamera();
            }
            passed52=all;
        }
    }
}
#endif
