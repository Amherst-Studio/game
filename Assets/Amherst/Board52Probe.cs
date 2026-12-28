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
            bool loaded,toe;
            Vector3 anchor,heelWas,toeWas;
            internal float slip;
            internal int steps;
            internal void Read(BodySide leg,bool down,bool tip){
                var heel=leg.ankle.position;var front=leg.toe.position;
                var p=tip?front:heel;
                if(down){
                    if(!loaded){anchor=p;steps++;}
                    else if(toe!=tip)anchor=tip?toeWas:heelWas;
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
            internal Measure52(CastRig rig){
                bones=new Transform[rig.named.Count];rig.named.Values.CopyTo(bones,0);
                before=new Quaternion[bones.Length];
                for(int i=0;i<bones.Length;i++)before[i]=bones[i].localRotation;
            }
            void Shoe(Boarding52 m,BodySide leg,bool planted,ref Contact52 contact){
                var soles=m.rig.steps48.soles;
                var foot=leg.sign<0?soles.left:soles.right;
                contact.Read(leg,planted,m.approaching&&foot.OnToe);
                var a=m.Local(leg.ankle.position);var b=m.Local(leg.toe.position);
                float scale=m.rig.body.lossyScale.y;
                if(Mathf.Abs(a.x*m.side-m.width)<.085f)sill=Mathf.Min(sill,100*(a.y-leg.heelHeight*scale-m.sill));
                if(Mathf.Abs(b.x*m.side-m.width)<.085f)sill=Mathf.Min(sill,100*(b.y-leg.toeHeight*scale-m.sill));
            }
            internal void Sample(Homecoming game){
                var m=game.motion52;var rig=game.activePerson;
                for(int i=0;i<bones.Length;i++){
                    var b=bones[i];var rotation=b.localRotation;
                    float delta=Quaternion.Angle(before[i],rotation);
                    if(b==rig.left.knee||b==rig.right.knee)knee=Mathf.Max(knee,delta);
                    else jump=Mathf.Max(jump,delta);
                    before[i]=rotation;
                }
                if(!game.Board18Busy)return;
                frames++;bytes+=game.bytes52;
                var head=m.Local(rig.head.position);
                float crown=game.TravelerCrown/game.driver.localScale.y*rig.body.lossyScale.y;
                if(Mathf.Abs(head.x*m.side-m.width)<.16f)roof=Mathf.Min(roof,100*(m.roof-head.y-crown));
                Shoe(m,m.outer,m.outerDown,ref outer);Shoe(m,m.inner,m.innerDown,ref inner);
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
                    var point=panel?panel.TransformPoint(m.GripPoint(outside)):m.Handle(outside,0);
                    hand=Mathf.Max(hand,100*Vector3.Distance(point,Arms29Palm(outside?m.inner:m.outer)));
                }
                lastSwing=swing;
            }
            internal bool Report(string label,float walk,bool valid){
                float slip=Mathf.Max(inner.slip,outer.slip),seconds=frames/60f;
                bool ok=valid&&!missing&&opening>0&&closing>0&&lastSwing==0&&inner.steps>0&&outer.steps>0&&
                    hand<3&&slip<=3&&jump<=15&&knee<=20&&roof>=0&&roof<999&&sill>=0&&sill<999&&
                    seconds<=walk+Open18Long+Climb18Long+Shut18Long+1f/60&&bytes==0;
                Debug.Log($"board52 {label} 60 Hz hand_cm={hand:F2} slip_cm={slip:F2} joint_deg={Mathf.Max(jump,knee):F2} nonknee_deg={jump:F2} knee_deg={knee:F2} roof_cm={roof:F2} sill_cm={sill:F2} seconds={seconds:F3} bytes/frame={bytes/(double)Math.Max(1,frames):F2} swing_frames={opening}/{closing} missing_panel={missing} contacts={inner.steps}/{outer.steps} PROBE {(ok?"PASS":"FAIL")}");
                return ok;
            }
        }
        IEnumerator BoardProbe52(){
            double until=Time.realtimeSinceStartupAsDouble+190;
            while(!ready&&Time.realtimeSinceStartupAsDouble<until)yield return null;
            if(!ready||Valley.Headless||Life21Dedicated){Debug.LogError("board52 PROBE FAIL needs a rendered game");yield break;}
            testing=mute=trafficNone=board18Shown=move10Scripted=true;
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
            bool all=true;
            foreach(int id in new[]{Cars18.Sedan,Cars18.Muscle,Cars18.Van,-2})
            foreach(int side in new[]{-1,1})
            foreach(bool running in new[]{false,true}){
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
                    bool runSeen=into&&m10Vel.magnitude>2.3f;
                    var stats=new Measure52(activePerson);
                    var sheet=new Texture2D(768,768,TextureFormat.RGB24,false);
                    Board18Ask();
                    if(!into){
                        ToggleCar();
                        if(walking)player=center+away*1.94f;
                    }else if(id>=0)Street13Take();
                    else ToggleCar();
                    m10InDir=default;m10InRun=false;
                    yield return null;
                    yield return end;
                    bool valid=Board18Busy&&board18In==into&&motion52.side==side&&
                        (id<0?board18Door<0:board18Door>=0&&street13Type==id);
                    int cell=0;
                    for(int frame=0;frame<185;frame++){
                        if(Time.realtimeSinceStartupAsDouble>=until){
                            Debug.LogError($"board52 {label} PROBE FAIL timeout");yield break;
                        }
                        stats.Sample(this);
                        if(!into&&m10Vel.magnitude>2.3f)runSeen=true;
                        if(!Board18Busy)break;
                        if(!into&&running&&board18Time>.98f){m10InDir=away;m10InRun=true;}
                        float t=board18Time-board18Walk;
                        if(cell<12&&(cell==0||t>=(cell-1)*.13f)){
                            Picture48(sheet,cell++);
                        }
                        yield return end;
                    }
                    m10InDir=default;m10InRun=false;
                    all&=stats.Report(label,board18Walk,valid&&cell==12&&!Board18Busy&&(!running||runSeen));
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
