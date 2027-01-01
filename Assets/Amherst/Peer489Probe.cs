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
            static bool Ground489(BodySide side,float floor)=>
                Mathf.Min(side.ankle.position.y-side.heelHeight,side.toe.position.y-side.toeHeight)<=floor+.012f;

            internal void Frame489(Homecoming game,Coop16Guest g){
                var rig=g.rig;
                if(rig==null||!rig.body.gameObject.activeInHierarchy){complete489=false;return;}
                var fall=g.coop29Fall;
                if(fall!=null){
                    if(!fall.rising){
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
                    float floor=game.Rag10Ground(rig.pelvis.position);
                    support=(byte)((Ground489(rig.left,floor)?1:0)|(Ground489(rig.right,floor)?2:0));
                }else{
                    if(game.sampled489!=Time.frameCount){complete489=false;return;}
                    if(game.action489==9)support=0;
                    if(game.action489 is 10 or 11)height489=game.lip489;
                    if(rising489>0&&rig.head.position.y-g.at.y>1.25f)stood489=true;
                }
                Read(game,rig);
            }

            internal bool Expected489(string scene)=>scene switch{
                "walk"=>Saw("own_walk_start")&&Saw("own_walk"),
                "jog"=>Saw("own_jog"),"sprint"=>Saw("own_run")&&Saw("own_sprint"),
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
                measure.Expected489(scene)&&measure.Slide<=.03f&&measure.added<=25;
            Coop16Check(ok,"peer489 "+(coop16Client?"host-to-guest ":"guest-to-host ")+scene,
                Move10F($"clips={measure.List489()} frames={measure.frames} complete={measure.complete489} holds={measure.Holds} slide={100*measure.Slide:F2}cm jump={measure.jump:F2}deg extra={measure.added:F2}deg joint={measure.worst?.name} frame={measure.worstFrame} lip={measure.height489:F2} rise={measure.rising489}"));
        }

        IEnumerator PeerPair489(){
            while(!ready)yield return null;
            bool host=Valley.Has("-coop16Host");
            if(Valley.Headless||host==Valley.Has("-coop16Join")){Coop16Check(false,"peer489 needs graphics and host or join");yield break;}
            if(!host)yield return Coop29Connect();
            yield return Coop16Until(()=>coop16On&&coop16Client!=host&&coop16.Count==2&&coop16Guests[Coop16Other()].heard,180);
            if(!coop16Waited||!Move10On||!Rag10On){Coop16Check(false,"peer489 connection, movement or ragdolls unavailable");yield break;}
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
