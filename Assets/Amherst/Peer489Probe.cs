#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Run -amherstTest -detail -peer489Pair with -coop16Host or -coop16Join.
        bool peerDone489;
        Film308 film489;
        Coop16Guest watched489;
        int sampled489,action489;
        float lip489;
        static readonly string[] scenes489={
            "walk","jog","sprint","walk-stop","sprint-stop","turn90","turn180","reverse","back","side","crouch",
            "jump","leap","fall-hard","vault","low-vault","climb","low-climb","front","back-up","stairs","down"
        };

        // Keep the offline and pair probes on the same commands and timings.
        void Input489(string scene,Vector2 way,float bearing,int n){
            bool turn=scene is "turn90" or "turn180",climb=scene is "climb" or "low-climb";
            bool going=n>=12&&!turn&&!climb&&scene is not ("jump" or "fall-hard" or "idle")&&
                (scene!="sprint-stop"||n<144)&&(scene!="walk-stop"||n<96)&&(scene!="crouch"||n>=55);
            if(scene is "back" or "side")street13SinceSwing=0;
            if(scene=="crouch"&&n==12)Move277Crouched=true;
            if(turn&&n>=24){
                Move277TurnGoal=heading=bearing-(scene=="turn90"?Mathf.PI*.5f:Mathf.PI);
                Move277Look=true;
            }
            m10InDir=going?(scene=="reverse"&&n>=126?-way:way):default;
            m10InRun=going&&(scene is "sprint" or "sprint-stop" or "reverse" or "leap" or "vault" or "low-vault"||
                scene=="walk-sprint"&&n>=108);
            m10InJog=going&&(scene=="jog"||scene=="walk-sprint"&&n>=66&&n<108);
            if(n==24&&(scene=="jump"||climb)||n==78&&scene=="leap")m10InJump=true;
            if(scene=="fall-hard"&&n==24){m10State=M10.Air;m10Time=m10Vy=0;m10Peak=m10Y+=2.1f;}
        }

        sealed partial class Film308 {
            readonly Folk9Clip[] clips489=new Folk9Clip[64];
            int count489;
            internal int rising489;
            internal bool back489,stood489;
            internal float height489,top489;
            internal bool complete489=true;
            Vector3 lying489,body489,root489;
            float bodyTravel489,riseStep489,runWeight489,phaseWas489;
            float slideBody489,slideRoot489,slidePhase489,slideTarget489;
            string slideFrom489,slideTo489;
            Folk9Clip slideOld489,slideNew489;
            static string State489(in Folk9Foot foot)=>foot.Missed308?"missed":foot.flight450?"stair":
                foot.Planted?foot.brace443?"brace":foot.OnToe?"toe":"heel":foot.Swing308?"swing":"free";
            internal string Detail489(){
                bool l=left.worst>=right.worst;
                var hold=l?left:right;
                return Move10F($"slideFrame={hold.end} foot={(l?"left":"right")} plantFrom={hold.begin} rootStep={100*slideRoot489:F2}cm pelvisStep={100*slideBody489:F2}cm phaseStep={slidePhase489:F3} ({slideOld489?.name}>{slideNew489?.name}) targetStep={100*slideTarget489:F2}cm ({slideFrom489}>{slideTo489}) riseXZ={100*bodyTravel489:F2}cm riseMaxStepXZ={100*riseStep489:F2}cm own_runWeight={runWeight489:F3}");
            }

            internal void Layers489(Folk9Pose pose){
                // In a fast launch the run contributes between jog and sprint without ever leading.
                for(int i=0;i<pose.count;i++){
                    ref var layer=ref pose.layers[i];
                    if(layer.clip.name=="own_run")runWeight489=Mathf.Max(runWeight489,layer.weight);
                }
            }
            void Note489(Folk9Clip clip){
                if(count489<clips489.Length&&(count489==0||clip!=clips489[count489-1]))clips489[count489++]=clip;
            }
            internal string List489(){
                var list=new System.Text.StringBuilder();
                for(int i=0;i<count489;i++){
                    if(i>0)list.Append('>');
                    list.Append(clips489[i].name);
                }
                return list.ToString();
            }
            internal void Frame489(Homecoming game,Coop16Guest g){
                var rig=g.rig;
                if(rig==null||!rig.body.gameObject.activeInHierarchy){complete489=false;return;}
                var fall=g.coop29Fall;
                var hips=rig.pelvis.position;
                bool standing=stood489;
                if(fall!=null){
                    if(!fall.rising){
                        lying489=body489=hips;
                        // Seed the first recovery delta from the last frame under physics.
                        for(int i=0;i<joints.Length;i++)previous[i]=joints[i]==rig.pelvis?joints[i].rotation:joints[i].localRotation;
                        left.Read(rig.left,false,frames,null);right.Read(rig.right,false,frames,null);
                        return;
                    }
                    back489=fall.faceUp;rising489++;
                    // Static recovery keys have no source motion to subtract.
                    System.Array.Clear(natural,0,natural.Length);
                    float clock=fall.rise;
                    key=clock<Rag10Rise1?1:clock<Rag10Rise1+Rag10Rise2?2:3;
                    lead=key==2?fall.crouch489:fall.idle489;
                    leadPhase=clock/RiseLength489;
                    // A trailing toe skims the floor as the legs fold. Both feet bear weight from crouch.
                    support=(byte)(key==3?3:0);
                }else{
                    if(game.sampled489!=Time.frameCount){complete489=false;return;}
                    if(game.action489==9)support=0;
                    if(game.action489 is 10 or 11)height489=game.lip489;
                    if(rising489>0&&rig.head.position.y-g.at.y>1.25f)stood489=true;
                }
                if(rising489>0&&!standing){
                    bodyTravel489=Mathf.Max(bodyTravel489,Move10Map(hips-lying489).magnitude);
                    riseStep489=Mathf.Max(riseStep489,Move10Map(hips-body489).magnitude);
                }
                var old=last;
                float before=Slide;
                Read(game,rig);
                var soles=rig.steps48.soles;
                if(Slide>before){
                    bool l=left.worst>=right.worst;
                    var was=l?soles348.left:soles348.right;
                    var now=l?soles.left:soles.right;
                    slideOld489=old;slideNew489=lead;
                    slideRoot489=Vector3.Distance(rig.body.position,root489);
                    slideBody489=Vector3.Distance(hips,body489);
                    slidePhase489=leadPhase-phaseWas489;
                    if(old==lead&&lead.Loops)slidePhase489-=Mathf.Round(slidePhase489);
                    slideTarget489=Vector3.Distance(was.target489,now.target489);
                    slideFrom489=State489(was);slideTo489=State489(now);
                }
                body489=hips;root489=rig.body.position;phaseWas489=leadPhase;soles348=soles;
            }

            internal bool Expected489(string scene)=>scene switch{
                "walk"=>Saw("own_walk_start")&&Saw("own_walk"),
                "jog"=>Saw("own_jog"),"sprint"=>runWeight489>0&&Saw("own_sprint"),
                "walk-stop"=>Saw("own_walk_stop"),"sprint-stop"=>Saw("own_run_start")&&Saw("own_run_stop"),
                "turn90"=>Saw("own_turn_90_l")&&!Saw("own_pivot_180"),
                "turn180"=>Saw("own_turn_180_l")&&!Saw("own_pivot_180"),
                "reverse"=>Saw("own_pivot_180"),"back"=>Saw("own_back"),"side"=>Saw("own_side_l"),
                "crouch"=>Saw("own_crouch_idle")&&Saw("own_crouch_walk"),
                "jump"=>Saw("own_jump")&&Saw("own_land")&&!Saw("own_land_hard"),
                "leap"=>Saw("own_leap")&&!Saw("own_land_hard")&&!Saw("own_fall"),
                "fall-hard"=>Saw("own_fall")&&Saw("own_land_hard")&&!Saw("own_jump"),
                "vault"=>Saw("own_vault")&&height489 is >.75f and <1.2f,
                "low-vault"=>Saw("own_vault")&&height489 is >.35f and <.65f,
                "climb"=>Saw("own_climb")&&height489>1.9f,
                "low-climb"=>Saw("own_climb")&&height489 is >1.15f and <1.7f,
                "stairs"=>Saw("own_stairs_up")&&top489>.9f,"down"=>Saw("own_stairs_down")&&top489<-.9f,
                "front" or "back-up"=>rising489>=60&&back489==(scene=="back-up")&&stood489&&
                    Saw("own_crouch_idle")&&Saw("own_idle")&&(scene=="front"||Saw("own_walk")),
                _=>false
            };
        }

        void SamplePeer489(Coop16Guest g,Folk9Pose pose,int key,int action,float height){
            if(film489==null||g!=watched489)return;
            sampled489=Time.frameCount;action489=action;lip489=height;
            film489.Layers489(pose);
            film489.Sample(pose,key);
        }

        IEnumerator Fall489(bool back,Vector2 way){
            // Drop from horizontal so both sides are exercised without choosing the recovery key.
            var root=activePerson.body;
            var old=root.localRotation;
            root.RotateAround(activePerson.pelvis.position,root.right,back?-90:90);
            bool fell=Move10Knock(Vector3.down,default,default,"fall");
            m10RigTurn=old;
            if(!fell){root.SetLocalPositionAndRotation(Vector3.zero,old);Coop16Check(false,"peer489 knock");yield break;}
            yield return Coop16Until(()=>m10Doll==null||m10Doll.rising,12);
            bool correct=m10Doll!=null&&m10Doll.rising&&m10Doll.faceUp==back;
            yield return Coop16Until(()=>m10Doll==null,6);
            if(!correct||!coop16Waited)Coop16Check(false,"peer489 recovery side",back?"back":"front");
            if(back)m10InDir=way;
            yield return Move10Frames(80);
        }

        IEnumerator Act489(string scene,Vector2 way){
            float since=street13SinceSwing;
            int resets=m10Resets;
            try{
                if(scene is "front" or "back-up")yield return Fall489(scene=="back-up",way);
                else{
                    int frames=scene is "reverse" or "sprint-stop"?240:180;
                    float bearing=Heading(way);
                    for(int n=0;n<frames;n++){
                        Input489(scene,way,bearing,n);
                        yield return null;
                    }
                }
                if(m10Resets!=resets||m10State!=M10.Ground)Coop16Check(false,"peer489 actor "+scene,m10State.ToString());
            }finally{
                m10InDir=default;m10InJump=m10InRun=m10InJog=false;
                Move277Look=Move277Crouched=false;street13SinceSwing=since;
            }
        }

        IEnumerator Watch489(string scene,int done,Folk9Body reference,WaitForEndOfFrame end){
            var g=watched489;
            var rig=g.rig;
            float y=g.at.y;
            if(rig==null||g.person!=0){Coop16Check(false,"peer489 missing rig "+scene);yield break;}
            var source=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
            var measure=film489=new Film308(source,reference);
            sampled489=-1;
            // Coop16Frame has already posed this frame. Start on the next complete sample.
            yield return null;
            double timeout=Coop16Now+90,drain=double.MaxValue;
            while(coop16On&&Coop16Now<timeout&&Coop16Now<drain){
                yield return end;
                if(g.rig!=rig||!g.here){measure.complete489=false;break;}
                if(Mathf.Abs(Time.deltaTime-1f/60)>.0001f)measure.complete489=false;
                measure.Frame489(this,g);
                if(coop16PeerStage>=done&&drain==double.MaxValue)drain=Coop16Now+.25;
                yield return null;
            }
            film489=null;
            measure.top489=g.at.y-y;
            bool ok=coop16On&&coop16PeerStage>=done&&measure.complete489&&measure.samples>=60&&measure.Holds>0&&
                measure.Expected489(scene)&&measure.Slide<=.03f&&measure.added<=25&&measure.faceStep536<=Film308.FaceLimit536;
            Coop16Check(ok,"peer489 "+(coop16Client?"host-to-guest ":"guest-to-host ")+scene,
                Move10F($"clips={measure.List489()} frames={measure.frames} complete={measure.complete489} holds={measure.Holds} slide={100*measure.Slide:F2}cm jump={measure.jump:F2}deg extra={measure.added:F2}deg joint={measure.worst?.name} frame={measure.worstFrame} lip={measure.height489:F2} rise={measure.rising489} {measure.Detail489()} {measure.FaceReport536}"));
        }

        // At 20 Hz the missing sample straddles the end of a start or the first airborne frame.
        void Gap489(bool late){
            var g=new Coop16Guest();
            var writer=new Net16.Net16Writer(128);
            var reader=new Net16.Net16Reader();
            bool ok=true;
            int received=0,bytes=0;
            double previous=0;
            for(int frame=0;frame<66;frame++){
                double now=frame/60.0;
                while(received<20){
                    int n=received;
                    if(!late&&n==7){received++;continue;}
                    // Hold the following packet too so the late one is accepted after the buffer drains.
                    double arrival=n*.05+(late&&n==7?.12:late&&n==8?.075:.03);
                    if(arrival>now)break;
                    received++;
                    float age=n*.05f-.325f;
                    var p=new Coop29Player{seat=1,flags=F16Walking,stamp=n*50,speed=6,run=150,z=n*.3f,
                        stride=Mathf.FloorToInt(Mathf.Repeat(.5f+2*age,1)*256),pitch=100*Mathf.Max(0,age),steer=50,
                        pose=new Coop29Pose{aim=90,phase=128|(age<0?3:1)}};
                    if(late&&age>=0)p.pose=new Coop29Pose{pose=9,aim=2,phase=Coop29Phase(age/.85f)};
                    p.Write(writer.Reset());
                    bytes=writer.Length;
                    if(!writer.Ok||!p.Read(reader.Set(writer.Data,0,bytes))){ok=false;break;}
                    if(g.heard&&!Coop16Newer(p.stamp,g.stamp))continue;
                    g.heard=true;g.stamp=p.stamp;
                    var at=new Vector3(p.x,p.y,p.z);
                    g.track.Add(p.stamp,arrival,at,p.yaw,p.seat,reset536:p.pose.reset536);
                    g.Move277Track.Read(p,g,at);g.pose=p.pose;
                }
                if(!g.track.Sample(now,out var point,out _,true))continue;
                double shown=g.track.Shown;
                ok&=shown>=previous&&shown-previous<=1.04/60+.000001&&System.Math.Abs(point.z-shown*6)<.003;
                previous=shown;
            }
            // Query inside the gap after the buffer refills.
            var before=g.Move277Track.Sample(.31);
            var after=g.Move277Track.Sample(.34);
            ok&=previous>.9&&before.action==0&&(before.flags&15)==3;
            ok&=late?after.action==9&&Mathf.Abs(after.progress*.85f-.015f)<.002f:
                after.action==0&&(after.flags&15)==1&&Mathf.Abs(after.phase-.53f)<1f/256&&Mathf.Abs(after.blend489-6)<.001f;
            // A short teleport must move the shoes and the body on the same sample.
            var reset=new Coop29Player{seat=1,flags=F16Walking,stamp=1000,z=5,
                pose=new Coop29Pose{aim=90,phase=128,lamps=15,crouch511=true,reset536=7}};
            reset.Write(writer.Reset());
            ok&=writer.Ok&&writer.Length==bytes&&reset.Read(reader.Set(writer.Data,0,writer.Length))&&
                reset.pose.lamps==15&&reset.pose.crouch511&&reset.pose.reset536==7;
            var spot=new Vector3(0,0,reset.z);
            g.track.Add(reset.stamp,1.03,spot,0,reset.seat,reset536:reset.pose.reset536);
            g.Move277Track.Read(reset,g,spot);
            ok&=g.track.At(.999,out var prior)&&Mathf.Abs(prior.z-5.7f)<.001f&&g.Move277Track.Sample(.999).reset536==0&&
                g.track.At(1,out var nowAt)&&nowAt==spot&&g.Move277Track.Sample(1).reset536==7;
            Coop16Check(ok,late?"peer489 late takeoff":"peer489 dropped stride",
                Move10F($"bytes={bytes} phase={after.phase:F3} air={after.progress*.85f:F3}s"));
        }

        IEnumerator PeerPair489(){
            while(!ready)yield return null;
            bool host=Valley.Has("-coop16Host");
            if(Valley.Headless||host==Valley.Has("-coop16Join")){Coop16Check(false,"peer489 needs graphics and host or join");yield break;}
            if(!host)yield return Coop29Connect();
            yield return Coop16Until(()=>coop16On&&coop16Client!=host&&coop16.Count==2&&coop16Guests[Coop16Other()].heard,180);
            if(!coop16Waited||!Move10On||!Rag10On){Coop16Check(false,"peer489 connection, movement or ragdolls unavailable");yield break;}
            Gap489(false);Gap489(true);
            mute=true;page=0;testThrottle=false;cleanFrame=showStats=onFootView=false;
            ReleaseCamera();Navigate(-1);ChooseTraveler(0);
            trafficNone=crash8NoParked=true;Valley.TrafficCap=0;
            ResetTraffic();SolidClear();FolkClear();folkCheck=anchorClock=1e9f;folkTarget=0;
            var old=Time.captureDeltaTime;
            int rate=Application.targetFrameRate,sync=QualitySettings.vSyncCount;
            Time.captureFramerate=60;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            var root=new GameObject("Peer clip reference");
            root.transform.position=Vector3.down*500;
            try{
                var rig=new CastRig(0,root.transform);
                rig.body.gameObject.SetActive(true);
                var reference=new Folk9Body(folk9Library,rig.person.female?1:0,rig.body,rig.named);
                var end=new WaitForEndOfFrame();
                watched489=coop16Guests[Coop16Other()];
                int stage=1;
                for(int pass=0;pass<2;pass++){
                    bool act=host==(pass==0);
                    yield return Move10Visit(move10Areas[0]);
                    Vector2 lane=default,way=default;
                    if(act&&!Move277Lane(move10Areas[0],27,out lane,out way)){
                        Coop16Check(false,"peer489 clear lane");yield break;
                    }
                    if(act)yield return Move10Visit(lane);
                    foreach(string scene in scenes489){
                        if(!coop16On||!watched489.here){Coop16Check(false,"peer489 disconnected");yield break;}
                        if(scene=="stairs"){
                            yield return Move10Visit(new Vector2(733,-1130));
                            if(!town.Move277Flight(out lane,out way,out _)){Coop16Check(false,"peer489 stairs missing");yield break;}
                            if(!act)Move10Put(lane-way*5,Heading(way));
                        }
                        if(act){
                            if(scene=="down"){lane=player;way=-way;}
                            float bearing=Heading(way);
                            Move10Put(lane,bearing+(scene=="back"?Mathf.PI:scene=="side"?Mathf.PI*.5f:0));
                            folk9Traveler=-1;
                            bool climb=scene is "climb" or "low-climb";
                            if(climb||scene is "vault" or "low-vault"){
                                m10Block=Move277Box(lane+way*(climb?1.55f:4.75f),way,climb?1:.15f,
                                    scene=="low-climb"?1.44f:climb?2.2f:scene=="low-vault"?.52f:.95f);
                                m10HasBlock=true;
                            }
                        }
                        yield return Move10Frames(30);
                        yield return Coop16Stage(stage++,90);
                        if(!coop16On||coop16PeerStage<stage-1)yield break;
                        if(act)yield return Act489(scene,way);
                        else yield return Watch489(scene,stage,reference,end);
                        yield return Coop16Stage(stage++,90);
                        // Keep the shelf under the mover until the watcher has seen the landing.
                        m10HasBlock=false;
                        if(!coop16On||coop16PeerStage<stage-1)yield break;
                    }
                }
                yield return Coop16Wait(.5f);
                peerDone489=true;
                Debug.Log($"PROBE peer489 done failures={coop16Fails}");
            }finally{
                m10HasBlock=false;film489=null;watched489=null;Destroy(root);
                Time.captureDeltaTime=old;QualitySettings.vSyncCount=sync;Application.targetFrameRate=rate;
            }
        }
    }
}
#endif
