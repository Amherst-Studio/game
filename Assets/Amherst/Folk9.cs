using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The people of the town: MetaHuman bodies in simple clothes, moved by Epic's
    // animations (People20Library, Folk9Clips.cs), shoes that stay where they land.
    public sealed partial class Homecoming
    {
        const int folk9Looks=3,folk9PerBody=3;
        int folk9Bodies;
        static Folk9Library people20;
        Folk9Library folk9Library=>people20;
        readonly Folk9Pose folk9Blend=new Folk9Pose();
        GameObject[] folk9Prefabs;
        int[] folk9Female;
        float[] folk9Stature;      // Stature27.Of each body, kept because reading a prefab's name allocates
        bool folk9On;

        sealed class Folk9State {
            public Folk9Body body;
            internal Move277Peer Move277Copy;
            internal Motion277 motion277;
            internal float edgeTime277;
            public Folk9Gait gait;
            public Folk9Soles soles;
            public Folk9Clip idle;
            public float clock;
            public int user=-1;
            public readonly Folk9Fade fade48=new Folk9Fade();
            internal Anim128Motion anim128Guest;
            public Vector3 at48;
            public Quaternion facing48;
            public int frame48=-2,key48;
            internal int fix132HeldFrame=-2;
            public Folk9Clip edge48;
            public float phase48,seat48,cheer59,brake48,aim48;
            public Vector3 target48;
            public bool moving48,visible48;
            internal float anim124Yaw,anim124YawRate,anim124Stride,anim124StrideRate;
            internal Folk9Clip anim124Limp;
            internal float eyes125Aim,eyes125Head,eyes125Focus;
            internal void Eyes125Clear(){
                eyes125Aim=eyes125Head=eyes125Focus=0;
            }
            public void Clear48(){
                motion277=default;
                Eyes125Clear();
                fade48.Reset();soles.Clear();edge48=idle=anim124Limp=null;
                anim128Guest?.Reset();
                anim124Yaw=anim124YawRate=anim124StrideRate=0;anim124Stride=1;
                fix132HeldFrame=frame48=-2;visible48=moving48=false;aim48=brake48=seat48=cheer59=phase48=0;
            }
        }
        Folk9State[] folk9States;

        // Called from CreateTravelers, before anything is posed.
        void Folk9Load(People20Library source){
            people20=Folk9Library.Load(source);
            if(people20==null)throw new System.IO.FileNotFoundException("The people are missing: Assets/Resources/People20 is not in Git. See PEOPLE.md.");
            var all=people20.source.people;
            folk9Bodies=all.Length;folk9Prefabs=new GameObject[all.Length];folk9Female=new int[all.Length];folk9Stature=new float[all.Length];
            for(int i=0;i<all.Length;i++){folk9Prefabs[i]=all[i].prefab;folk9Female[i]=all[i].female?1:0;folk9Stature[i]=Stature27.Of(all[i].prefab.name);}
            folk9On=true;
        }
        // The one the player is: the hero, or a townsperson (1 is a woman, as the seats and strides expect).
        static GameObject People20Traveler(int id){
            var source=people20.source;
            if(id==3)foreach(var one in source.people)if(one.prefab.name=="Omari")return one.prefab;   // Candido
            // In hoodie, jeans and sneakers where those private files are (Assets/PrivateClothes), in shirt and shorts elsewhere.
            if(id==0){var dressed=Resources.Load<GameObject>("People20Private/"+source.hero.name);return dressed?dressed:source.hero.prefab;}
            return source.people[People20Body(id*7+1,id==1)].prefab;
        }
        static int People20Body(int hash,bool female){
            var all=people20.source.people;
            for(int i=0;i<all.Length;i++){int k=(Mathf.Abs(hash)+i)%all.Length;if(all[k].female==female)return k;}
            return Mathf.Abs(hash)%all.Length;
        }
        // ---------------------------------------------------------- set up
        // Before the pool is made: switch the sizes over to twelve bodies.
        void Folk9Sizes(){
            FolkLooks.Rigs=folk9Bodies;
            FolkLooks.PerRig=folk9Looks;
            folkRigsPerPerson=folk9PerBody;
        }
        System.Collections.IEnumerable Folk9Pool(){
            folk9States=new Folk9State[folkPool.Length];
            for(int i=0;i<folkPool.Length;i++){
                int rig=i/folkRigsPerPerson;
                var person=folkPool[i]=new CastRig(folk9Prefabs[rig],folkRoot,i,true);
                folkSkins[i]=person.person.skin;
                folkPoolUser[i]=-1;folkPoolLook[i]=-1;
                folk9States[i]=person.steps48;
                person.steps48.body=new Folk9Body(folk9Library,folk9Female[rig],person.body,person.named);
                yield return null;
            }
        }
        // Who turns up: whichever body and colour are rarest around that spot.
        void Folk9Cast(Folk f){
            float best=float.MaxValue;
            int from=Valley.HashInt(f.id*7+3,folk9Bodies);
            for(int k=0;k<folk9Bodies;k++){
                int r=(from+k)%folk9Bodies;
                float seen=1;
                foreach(var g in folks){
                    if(g==f||!g.alive||g.rig!=r)continue;
                    float d=(g.map-f.map).sqrMagnitude;
                    if(d<40*40)seen+=d<10*10?3:1;
                }
                float score=seen;
                if(score<best){best=score;f.rig=r;}
            }
            best=float.MaxValue;
            int first=Valley.HashInt(f.id*31+5,folk9Looks);
            for(int k=0;k<folk9Looks;k++){
                int look=(first+k)%folk9Looks;
                float seen=0;
                foreach(var g in folks)if(g!=f&&g.alive&&g.rig==f.rig&&g.look==look&&(g.map-f.map).sqrMagnitude<60*60)seen++;
                if(seen<best){best=seen;f.look=look;}
            }
        }
        // Every look is another outfit on the same sheet.
        void Folk9Materials(){
            for(int rig=0;rig<folk9Bodies;rig++){
                var source=folkSkins[rig*folkRigsPerPerson].sharedMaterials;
                var looks=people20.source.people[rig].looks;
                for(int look=0;look<folk9Looks;look++){
                    var set=(Material[])source.Clone();
                    for(int s=0;s<set.Length;s++)if(looks.Length>0)set[s]=looks[Mathf.Min(look,looks.Length-1)];
                    foreach(var material in set)Blur129.MaterialPass(material);
                    folkLooks.materials[rig*folk9Looks+look]=set;
                }
            }
        }
        // The hurt (Rag10Folk.cs) have a walk of their own; for all others none, they use the common ones (Folk9Gait).
        Folk9Clip Folk9Limp(int rig,float pace)=>pace<.8f&&folk9Library.sets[folk9Female[rig]].clips.TryGetValue("walk_injured",out var limp)?limp:null;
        const float Folk9Pace=1.3f,Folk9Jog=3;       // metres a second in the ready-made poses of the mid and far meshes
        // The pose behind one frame of the mid and far meshes (same layout as before).
        void Folk9Frame(CastRig person,int slot,int rig,int frame){
            var set=folk9Library.sets[folk9Female[rig]];
            var pose=folk9Blend;pose.Begin();
            if(frame>=FolkLooks.FirstUmbrella){
                int k=frame-FolkLooks.FirstUmbrella;
                if(k<FolkLooks.WalkFrames)Folk9Gait.Steady(set,pose,Folk9Pace,k/(float)FolkLooks.WalkFrames,1);
                else pose.Add(set["idle_neutral_02"],.2f,1);
            }else if(frame>=FolkLooks.FirstSit)pose.Add(set[rig%2==0?"sit_chair_idle_neutral_01":"sit_chair_idle_relaxed_01"],.2f,1);
            else if(frame>=FolkLooks.FirstTalk)pose.Add(set[rig%2==0?"gestic_talk_neutral_01":"gestic_talk_relaxed_01"],.22f+.27f*(frame-FolkLooks.FirstTalk),1);
            else if(frame==FolkLooks.FirstPhone)pose.Add(set["cell_phone_textmessage"],.4f,1);
            else if(frame>=FolkLooks.FirstIdle){
                int k=frame-FolkLooks.FirstIdle;
                pose.Add(set[k==0?"idle_neutral_02":k==1?"idle_breathe_01":"idle_waiting_01"],.15f+.3f*k,1);
            }else if(frame>=FolkLooks.FirstRun)Folk9Gait.Steady(set,pose,Folk9Jog,(frame-FolkLooks.FirstRun)/(float)FolkLooks.RunFrames,1);
            else Folk9Gait.Steady(set,pose,Folk9Pace,frame/(float)FolkLooks.WalkFrames,1);
            pose.Apply(folk9States[slot].body);
            StreetPose(person,person.body,frame,1);
        }
        // Frames that share a mesh with the one before, to keep memory down.
        static int Folk9Share(int frame){
            if(frame>0&&frame<FolkLooks.WalkFrames)return (frame*12/16==(frame-1)*12/16)?frame-1:frame;
            if(frame>FolkLooks.FirstRun&&frame<FolkLooks.FirstIdle&&((frame-FolkLooks.FirstRun)&1)==1)return frame-1;
            int k=frame-FolkLooks.FirstUmbrella;
            if(k>0&&k<FolkLooks.WalkFrames&&(k&1)==1)return frame-1;
            return frame;
        }
        // A bag shortens the step. A startled walker takes quicker steps at the same speed.
        static float Anim124Stride(Folk f,out float lean){
            lean=0;
            if(f==null)return 1;
            bool carry=(f.wear&Parcel22)!=0||Has(f,StreetKit.Item.Backpack)||Has(f,StreetKit.Item.Tote)||Has(f,StreetKit.Item.Shoulder);
            bool hurry=f.flee>0||f.fleeWait>0;
            lean=(carry?2.4f:0)+(hurry?3:f.gawk>0?-1:0);
            return 1-((f.wear&Child22)!=0?.045f:0)-(carry?.035f:0)-(hurry?.045f:f.gawk>0?.02f:0);
        }
        // Metres per loop of the walk a person is using.
        float Folk9Stride(Folk f){
            // The regular walk has finished choosing and checking its path by the time it asks for the stride.
            float size=folk9States[f.rig*folkRigsPerPerson].body.ratio*f.wide,speed=f.speed*Mathf.Max(.5f,f.pace);
            // A ready-made pose has the stride it was made with.
            if(f.near<0)speed=f.jogger?Folk9Jog:Folk9Pace;
            else size*=folk9States[f.near].anim124Stride;
            var limp=f.near<0?null:Folk9Limp(f.rig,f.speed);
            return Mathf.Max(.5f,(limp!=null?limp.cycle:Folk9Gait.Cycle(folk9Library.sets[folk9Female[f.rig]],f.near<0?speed:speed/size))*size);
        }
        void Folk9Assign(int slot,Folk f){
            var s=folk9States[slot];
            s.user=f.id;s.clock=f.look2;
            s.Clear48();
            s.gait.Reset48(f.vel.magnitude,f.phase);
            s.gait.move=f.pace>.3f?1:0;
        }
        Folk9Clip Folk9Idle(Folk f,Folk9Library.Set set){
            if(memory22!=null)try{if(TalkClip22(f,set) is Folk9Clip clip22)return clip22;}catch(System.Exception e){TalkFault22(e);}
            if(Life21On&&Life21Clip(f) is string c21)return set[c21];
            bool odd=(f.id&1)==1;
            if(f.state==FolkState.Sitting)return set[((f.id+(int)(Valley.Time/17+f.id*.37f))%3) switch{0=>"sit_chair_idle_neutral_01",1=>"sit_chair_idle_relaxed_01",_=>"sit_chair_idle_look_around"}];
            if(f.state==FolkState.Waiting)return set[odd?"idle_waiting_01":"idle_look_around_01"];
            if(f.act==Doing.Phone)return set[(f.id%3)==0?"cell_phone_talk_01":"cell_phone_textmessage"];
            if(f.act==Doing.Talk)return Speaking(f)?set[odd?"gestic_talk_neutral_01":"gestic_talk_relaxed_01"]
                :set[odd?"gestic_listen_neutral_01":"gestic_listen_accept_02"];
            switch((f.id+(int)(Valley.Time/11+f.id*.37f))%6){
                // Not Epic's idle: on these bodies it stands with its feet far apart.
                case 0:return set["idle_waiting_01"];
                case 1:return set["idle_neutral_02"];
                case 2:return set["idle_look_around_01"];
                case 3:return set["idle_neutral_05"];
                case 4:return set["idle_breathe_01"];
                default:return set["idle_look_around_01"];
            }
        }
        // A near person, with the full skeleton.
        bool Folk9Near(Folk f,Vector3 at,float dt){
            int slot=f.near;
            var rig=folkPool[slot];
            var s=folk9States[slot];
            // Keep the finished pose, including the grip applied after the body pass.
            if(s.user==f.id&&s.frame48>=0&&(dt<=0||s.frame48==Time.frameCount)){
                if(dt<=0)s.fix132HeldFrame=Time.frameCount;
                if(f.life21Motion.rig==rig)f.life21Motion.frame=Time.frameCount;
                return false;
            }
            var set=folk9Library.sets[folk9Female[f.rig]];
            var body=rig.body;
            var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
            body.SetPositionAndRotation(at,facing);
            s.clock+=dt*Mathf.Lerp(.88f,1.12f,Valley.Hash01(f.id,61));     // no two breathe in step
            var idle=Folk9Idle(f,set);
            int before=rig.steps48.gait.contact;
            GangSteps48(f,rig,idle,dt);
            int down=rig.steps48.gait.contact&~before&3;
            if(down!=0&&f.vel.sqrMagnitude>.09f&&rig.steps48.visible48&&town.WaterNearby(f.map)){
                var foot=(down&1)!=0?rig.left:rig.right;
                WaterStep107(foot.ankle.position,at.y,f.vel.normalized,f.vel.magnitude,.65f);
            }
            return true;
        }
        void FolkHead48(Folk f,CastRig rig,float dt){
            // Heads: look both ways at the kerb, glance at a companion or the player.
            float yaw=f.state==FolkState.Waiting?Mathf.Sin(f.look2*1.7f)*42:0,weight=f.state==FolkState.Waiting?1:0;
            if(f.lead>=0&&folks[f.lead].alive&&Mathf.Sin(f.look2*.6f+f.id)>.1f){
                yaw=Mathf.Clamp(Angle(f.heading,Heading(folks[f.lead].map-f.map))*Mathf.Rad2Deg,-55,55);weight=1;}
            else if(f.lead<0&&f.state==FolkState.Walking&&!f.jogger){
                // Alone, people look at a window or across the street now and then.
                float glance=Mathf.Sin(f.look2*.55f+f.id*1.7f);
                yaw=Mathf.Sign(glance)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,.95f,Mathf.Abs(glance)))*Mathf.Lerp(18,40,Valley.Hash01(f.id,62));weight=1;
            }
            Vector2 you=player-f.map;
            if(walking&&you.sqrMagnitude<5*5&&f.state!=FolkState.Waiting&&f.act!=Doing.Phone){
                float to=Angle(f.heading,Heading(you))*Mathf.Rad2Deg;
                if(Mathf.Abs(to)<70){yaw=to*.7f;weight=1;}
            }
            float talk=0;
            if(memory22!=null)try{TalkLook22(f,ref yaw,ref talk,dt);}catch(System.Exception e){TalkFault22(e);}
            if(talk>0)weight=1;
            if(Life21On){Life21Head(f,ref yaw,ref weight,dt);f.life21Yaw=weight>0?yaw:0;}
            // Keep both attention records intact. An idle street scan can mask a conversation.
            bool street=Life21On&&(f.life21LookFor>0&&f.life21Attention.wait<=0||f.life21Attention.shake>0);
            bool focus=talk>0||street;
            var s=rig.steps48;
            bool ordinary=f.life21==0&&f.life21Motion.id==0&&f.faction28==0&&!f.pinned&&f.park100==null&&
                (f.wear&Child22)==0&&f.flee<=0&&f.bump<=0&&f.flinch<=0&&s.seat48==0;
            if(ordinary&&(focus||s.eyes125Focus>0)){
                float target=street||talk==0?(weight>0?yaw:0):f.glanceYaw22;
                Eyes125Pose(rig,target,focus,dt);
                // Whoever stops listening turns away from where the head is now.
                s.anim124Yaw=s.eyes125Head;s.anim124YawRate=0;
            }else{
                s.Eyes125Clear();
                if(dt>0)s.anim124Yaw=Mathf.SmoothDampAngle(s.anim124Yaw,weight>0?yaw:0,ref s.anim124YawRate,.14f,260,dt);
                if(ordinary)s.eyes125Aim=s.eyes125Head=s.anim124Yaw;
                if(Mathf.Abs(s.anim124Yaw)>.01f)rig.head.rotation=Quaternion.AngleAxis(s.anim124Yaw,Vector3.up)*rig.head.rotation;
            }
        }
        static float Eyes125Split(float aim,float head,float dt){
            // The neck catches up after the glance. Both eyes share the same world turn.
            float follow=Mathf.Lerp(head,aim*.8f,1-Mathf.Exp(-10*dt));
            return Mathf.Clamp(aim-follow,-9,9);
        }
        static float Eyes125Clip(CastRig rig){
            var face=rig.body.InverseTransformDirection(rig.head.rotation*rig.face61*Vector3.forward);
            return Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
        }
        static float Eyes125Step(Folk9State s,float target,bool focus,bool paired,float dt){
            s.eyes125Focus=Mathf.MoveTowards(s.eyes125Focus,focus?1:0,dt*(focus?6:3));
            s.eyes125Aim=Mathf.MoveTowards(s.eyes125Aim,target,dt*235);
            float eyes=0;
            if(paired){
                eyes=Eyes125Split(s.eyes125Aim,s.eyes125Head,dt);
                if(!focus&&dt>0)eyes=Mathf.Clamp(eyes,-9*s.eyes125Focus,9*s.eyes125Focus);
            }
            s.eyes125Head=s.eyes125Aim-eyes;
            return eyes;
        }
        static void Eyes125Pose(CastRig rig,float target,bool focus,float dt){
            var s=rig.steps48;
            float eyes=Eyes125Step(s,target,focus,rig.left.eye&&rig.right.eye,dt);
            // A speaking clip may already face the listener. Leave its nod and tilt alone.
            float clip=Mathf.Clamp(Eyes125Clip(rig),-20,20);
            float turn=s.eyes125Head-clip*Mathf.SmoothStep(0,1,s.eyes125Focus);
            rig.head.rotation=Quaternion.AngleAxis(turn,Vector3.up)*rig.head.rotation;
            if(eyes==0)return;
            var glance=Quaternion.AngleAxis(eyes,Vector3.up);
            rig.left.Look(glance);rig.right.Look(glance);
        }
        static bool InView48(Vector3 at)=>!Valley.Headless&&(at-Valley.CamPos).sqrMagnitude<=1600&&Valley.Visible(at+Vector3.up*.9f,1.2f);

        // Both starts open with the left ankle ahead. The run's first lift comes later.
        static Folk9Clip StartClip48(CastRig rig,Folk9Library.Set set,bool fast){
            bool leftBehind=Vector3.Dot(rig.left.ankle.position-rig.right.ankle.position,rig.body.forward)<0;
            if(fast)return set[leftBehind?"run_start_other":"run_start"];
            return set[leftBehind?"walk_start_other":"walk_start"];
        }
        // Only the mesh turns here. Sight, aim and hits use the simulation heading.
        void FolkSteps48(CastRig rig,float clock,float dt,float speed,Folk9Clip idle=null,Folk gang=null,
            float stride=0,bool brake=false,bool grounded=true,int action=0,float fraction=0,bool guest=false,bool boarding52=false,
            int cadence59=0,bool chair59=false){
            var s=rig.steps48;
            var root=rig.body;
            var at=root.position;
            var set=folk9Library.sets[rig.person.female?1:0];
            idle??=set["idle_neutral_01"];
            Folk9Clip special=action switch{9=>set["jump"],10=>set["vault"],11 when guest=>set["fall_loop"],28=>set["hit"],_=>null};
            bool seat=chair59||gang!=null&&gang.state==FolkState.Sitting;
            var limp=gang!=null&&gang.faction28==0?Folk9Limp(gang.rig,gang.speed):null;
            var delta=at-s.at48;float rise277=delta.y;delta.y=0;
            int frame=Time.frameCount;
            // Posed twice in one picture: the second look finds no way covered and would read it as a stop.
            if(dt>0?frame==s.frame48:(s.frame48>=0&&at==s.at48)){
                if(dt<=0)s.fix132HeldFrame=frame;
                root.rotation=s.facing48;return;
            }
            // Scheduled poses keep their anchors and fade across skipped pictures.
            bool near=boarding52||cadence59>0||InView48(at)||
                guest&&s.Move277Copy!=null&&(at-Valley.CamPos).sqrMagnitude<400;
            bool nearFeet277=guest||(at-Valley.CamPos).sqrMagnitude<144;
            bool fresh=frame-Mathf.Max(s.frame48,s.fix132HeldFrame)>Mathf.Max(1,cadence59)||delta.sqrMagnitude>1||near!=s.visible48;
            if(!nearFeet277&&s.motion277.known){s.soles.Clear();s.motion277=default;}
            float metres=fresh||seat?0:delta.magnitude;
            bool follow=guest&&s.Move277Copy!=null;
            if(follow)speed=s.Move277Copy.speed;
            else if(!fresh)speed=dt>0?metres/dt:s.gait.speed;
            if(seat)speed=0;
            // The officer's bone coordinates are centimeters. Heights were measured in root space.
            float scale=rig.pelvis.lossyScale.y/rig.boneScale48;
            float size=rig.stepSize48*scale;
            bool move=speed>(!fresh&&s.moving48?.055f:.12f);
            if(follow&&s.Move277Copy.stopping)move=false;
            if(fresh){
                s.Clear48();s.gait.Reset48(speed,stride);
                s.moving48=move;s.seat48=seat?1:0;
            }else if(near&&!follow)root.rotation=Quaternion.RotateTowards(s.facing48,root.rotation,450*dt);
            s.at48=at;s.facing48=root.rotation;s.frame48=frame;s.visible48=near;
            var pose=folk9Blend;
            // Walking replaces the idle clip. Keep the speaker's hands without its leg motion.
            bool speech59=near&&gang!=null&&gang.life21!=0&&Life21On&&
                gang.life21Pose is Life21Pose.Speak or Life21Pose.Listen or Life21Pose.Shake;
            Life21ArmPose left59=default,right59=default;
            if(speech59&&(move||s.gait.move>0)){
                pose.Begin();pose.Add(idle,clock/idle.length,1);rig.person.Play(pose,armsOnly66:true);
                left59.Capture(rig.left);right59.Capture(rig.right);
            }else speech59=false;
            pose.Begin(near&&grounded&&!seat);
            if(!near){
                s.moving48=move;s.seat48=seat?1:0;
                if(special!=null)pose.Add(special,Mathf.Min(.98f,fraction),1);
                else if(move){
                    var lead=Folk9Gait.Lead(set,speed/size);
                    s.gait.phase=Mathf.Repeat(s.gait.phase+metres/Mathf.Max(.3f,lead.cycle*size),60);
                    pose.Stride(lead,s.gait.phase,1);
                }else pose.Add(idle,clock/idle.length,1);
                pose.Apply(rig.person);
                return;
            }
            float strideScale=Anim124Stride(gang,out float lean);
            if(dt>0)s.anim124Stride=Mathf.SmoothDamp(s.anim124Stride,strideScale,ref s.anim124StrideRate,.16f,1,dt);
            size*=s.anim124Stride;
            if(s.anim124Limp!=limp){s.anim124Limp=limp;s.key48++;}
            // A chase stops at a fixed radius. Let the torso settle before the feet stop.
            s.brake48=Mathf.MoveTowards(s.brake48,brake&&move?1:0,dt*6);
            if(move!=s.moving48){
                bool fast=(move?speed:s.gait.speed)>2.3f||move&&follow&&s.Move277Copy.fast;
                s.edgeTime277=0;
                if(move){
                    s.edge48=StartClip48(rig,set,fast);
                    s.phase48=s.edge48.PhaseAt(.012f);
                    s.gait.Reset48(speed,s.edge48.StrideAt(s.phase48));
                }else{
                    var stop=set[fast?"run_stop":"walk_stop"];
                    var other=set[fast?"run_stop_other":"walk_stop_other"];
                    s.edge48=stop.Contact(.1f)==s.gait.contact?stop:other;
                    s.phase48=0;
                }
                s.moving48=move;s.key48++;
            }
            if(idle!=s.idle){s.idle=idle;if(!move)s.key48++;}
            float cycle277=s.motion277.Cycle277(this,root,speed,size,delta,follow?s.Move277Copy.low:0);
            s.gait.Step(set,limp,speed,follow?0:metres,size,dt,cycle277);
            var edge=s.edge48;
            if(edge!=null){
                s.edgeTime277+=dt;
                if(move){
                    s.phase48=Mathf.Min(edge.PhaseAt(edge.Travelled(s.phase48)+metres/size),s.phase48+Walk23Rush*dt/edge.length);
                    s.gait.Anim128Phase(edge.StrideAt(s.phase48));
                }else if(follow){
                    float duration=edge==set["run_stop"]||edge==set["run_stop_other"]?.5f:.25f;
                    float left=speed*Mathf.Max(0,duration-s.edgeTime277)*.5f/size;
                    s.phase48=Mathf.Max(s.phase48,edge.PhaseAt(Mathf.Max(0,edge.Travelled(1)-left)));
                }else s.phase48+=dt/edge.length;
                bool complete277=follow?s.edgeTime277>=(s.Move277Copy.fast?.32f:.25f):
                    s.gait.phase-edge.StrideAt(.01f)>(speed>2.3f?.32f:.65f);
                if(s.phase48>=.97f||move&&complete277){
                    s.edge48=edge=null;s.key48++;
                }
            }
            if(follow)s.gait.Anim128Phase(s.Move277Copy.phase);
            if(edge!=null){
                pose.Add(edge,s.phase48,1);
                s.gait.contact=edge.Contact(s.phase48);
            }else if(move)s.gait.Add(set,limp,pose,1);
            else{pose.Add(idle,clock/idle.length,1);s.gait.contact=3;}
            if(follow&&s.Move277Copy.low>0)pose.Over(set["crouch_idle"],0,s.Move277Copy.low*.84f);
            if(guest&&action==9){
                pose.Begin(true);
                float up277=.12f+fraction*.85f/special.length;
                float fall277=Move10Ease(.62f,.95f,up277);
                pose.Add(special,Mathf.Min(.98f,up277),1-fall277);
                pose.Add(set["fall_loop"],fraction*.85f/set["fall_loop"].length,fall277);
            }else if(special!=null){pose.Begin(true);pose.Add(special,Mathf.Min(.98f,fraction),1);}
            bool social59=cadence59>0||gang!=null&&gang.faction28==0;
            float fade59=special!=null?.15f:social59?.25f:move?.18f:.23f;
            bool stride128=nearFeet277&&grounded&&!seat&&special==null&&!boarding52;
            s.fade48.Blend(pose,special!=null?-action:stride128?0:s.key48,fade59,dt);
            s.gait.contact=s.fade48.Anim124Contact(pose,s.gait.contact);
            if(gang!=null&&Life21On)Life21Over(gang,set,pose);
            pose.Apply(rig.person);
            if(guest&&action is 9 or 10 or 11){
                bool fall277=Move277Air(rig,root,action==9?M10.Air:action==10?M10.Vault:M10.Mantle,fraction,fraction*.85f,true,speed,stride<.5f);
                s.body??=new Folk9Body(folk9Library,rig.person.female?1:0,root,rig.named);
                s.anim128Guest??=new Anim128Motion();
                if(action==11&&s.Move277Copy is Move277Peer climb)
                    Move10Climbing(rig,at,climb.forward277,Vector3.Cross(Vector3.up,climb.forward277),Vector3.up,
                        .94f*s.body.ratio,fraction,climb.edge277,climb.edge277.y-climb.height277,0);
                s.anim128Guest.Apply(s.body,fall277?-277:action,.14f,dt);
                if(action==11&&s.Move277Copy is Move277Peer grip){
                    Move277ClimbHands(rig,grip.edge277,grip.forward277,fraction,grip.height277);
                }
            }
            Fix132WristStep(rig,"clip");
            if(speech59){
                float under59=1-s.gait.Walking;
                left59.Blend(rig.left,under59);right59.Blend(rig.right,under59);
            }
            if(s.brake48>0)rig.spine.rotation=Quaternion.AngleAxis(-8*s.brake48,root.right)*rig.spine.rotation;
            if((!grounded||seat||special!=null)&&!(guest&&action is 9 or 10 or 11)||!guest&&(at-Valley.CamPos).sqrMagnitude>=144)s.anim128Guest?.Reset();
            if(!grounded||seat||special!=null){s.soles.Clear();}
            // Boarding blends the incoming pose before it plants the shoes.
            else if(boarding52)return;
            else{
#if AMHERST_TESTS
                long start277=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                if(lean!=0)rig.spine.rotation=Quaternion.AngleAxis(lean,root.right)*rig.spine.rotation;
                if(nearFeet277){
                    var step277=s.edge48!=null?(move?Step20.Start:Step20.Stop):move?Step20.Move:Step20.Rest;
                    int previous277=s.motion277.key;
                    s.motion277.Ground(this,rig,root,ref s.gait,step277,speed,dt,clock,follow?s.Move277Copy.low:0,
                        !speech59&&action==0&&limp==null,fresh?0:rise277,delta,speed>2.4f||follow&&s.Move277Copy.fast);
                    s.body??=new Folk9Body(folk9Library,rig.person.female?1:0,root,rig.named);
                    s.anim128Guest??=new Anim128Motion();
                    bool step131Settle=previous277!=s.motion277.key||(move?s.edge48!=null:s.edge48==null);
                    s.gait.contact=s.anim128Guest.Apply(s.body,100+s.key48+s.motion277.key,s.motion277.Fade300(fade59),dt,s.gait.contact,step131Settle,rig.idle133?.Move277Visible);
                    Fix132WristStep(rig,"Anim128Motion");
                }
                if(guest)PlantFeet(rig,dt,true);
                else if(nearFeet277)Folk9Stand(rig,ref s.soles,s.gait,at.y,scale,dt);
#if AMHERST_TESTS
                Move277PeopleCost+=System.Diagnostics.Stopwatch.GetTimestamp()-start277;
                Move277PeopleSteps++;
#endif
            }
        }

        void GangSteps48(Folk f,CastRig rig,Folk9Clip idle,float dt){
            var s=rig.steps48;
            if(f.rag!=null||f.coop29Down>0||Guns27Dead(f)||(uint)(f.faction28-1)<12&&factions28Members[f.faction28-1]?.dead==true){
                s.Clear48();return;
            }
            FolkSteps48(rig,s.clock,dt,f.vel.magnitude,idle,f,f.phase);
            bool seated=f.state==FolkState.Sitting;
            s.seat48=Mathf.MoveTowards(s.seat48,seated?1:0,4*dt);
            if(s.seat48>0)StreetPose(rig,rig.body,FolkLooks.FirstSit,f.scale,Mathf.SmoothStep(0,1,s.seat48));
            if(!s.visible48)return;
            if(seated){
                s.Eyes125Clear();
                if(s.seat48<1&&f.life21Motion.rig==rig)f.life21Motion.last.Blend(rig,Mathf.SmoothStep(0,1,s.seat48));
                if(Life21On)Life21Seat(f,rig,dt);
                return;
            }
            if(Has(f,StreetKit.Item.Umbrella))StreetPose(rig,rig.body,FolkLooks.FirstUmbrella,f.scale);
            if(f.flinch>0)rig.spine.rotation=Quaternion.AngleAxis(-17*Mathf.Sin(f.flinch*Mathf.PI),rig.body.right)*rig.spine.rotation;
            FolkHead48(f,rig,dt);
        }

        // Puts the shoes of a posed body on the ground where it stands and lets the hips follow.
        void Folk9Stand(CastRig rig,ref Folk9Soles s,in Folk9Gait gait,float height,float scale,float dt){
            Vector3 right=rig.body.right,forward=rig.body.forward,here=rig.body.position;
            if((here-s.was).sqrMagnitude>1)s.Clear();      // moved by a script, not on foot
            s.was=here;
            float limit=gait.move>.5f?.24f:.12f;
            byte down=gait.contact;float put=0;
            var a=Folk9Shoe(rig.left,ref s.left,(down&1)!=0,!s.right.Stepping,forward,limit,height,scale,dt,ref put,out var onA);
            var b=Folk9Shoe(rig.right,ref s.right,(down&2)!=0,!s.left.Stepping,forward,limit,height,scale,dt,ref put,out var onB);
            // At a ledge the hips go with the shoes, not with the ground under the middle of the body: with one shoe on a kerb
            // and the middle beside it people crouched for a whole step.
            float up=s.Floor(height,onA,onB,Vector3.Dot(a-rig.left.thigh.position,forward),Vector3.Dot(b-rig.right.thigh.position,forward),gait.Walking,dt)-height;
            s.sink=Folk9Foot.Sink(s.sink,ref s.sinkSpeed,put,dt);
            rig.pelvis.position+=Vector3.up*(up-s.sink);
            a+=Vector3.up*onA.Rise(up);
            b+=Vector3.up*onB.Rise(up);
            float drop=Mathf.Max(Folk9Drop(rig.left,a),Folk9Drop(rig.right,b));
            rig.pelvis.position-=Vector3.up*s.Anim124Drop(drop,dt);
            Fix132WristStep(rig,"Folk9Stand/Anim124Drop");
            Folk9Leg(rig.left,a,ref s.left,onA.near,right,forward,dt);
            Folk9Leg(rig.right,b,ref s.right,onB.near,right,forward,dt);
        }
        // Where the leg goes on level ground, and in 'on' how the real ground under the shoe differs from that.
        Vector3 Folk9Shoe(BodySide side,ref Folk9Foot foot,bool down,bool mayStep,Vector3 forward,float limit,float baseHeight,float scale,float dt,ref float put,out Folk9Step on){
            Vector3 ankle=side.ankle.position,toe=side.toe.position;
            float heelClear=ankle.y-side.heelHeight*scale-baseHeight,toeClear=toe.y-side.toeHeight*scale-baseHeight;
            toe=foot.Turn(ankle,toe,side.ankle.rotation*Quaternion.Inverse(side.restFoot),Mathf.Min(heelClear,toeClear),down,dt);
            var move=foot.Solve(ankle,toe,heelClear,toeClear,Vector3.Dot(ankle-side.thigh.position,forward),down,limit,mayStep,dt);
            var goal=ankle+move;
            var p=new Vector2(goal.x,-goal.z);
            float surface=folkWalks==null||folkWalks.Kind(p)==FolkWalks.None?baseHeight:data.Height(p)+folkWalks.Lift(p)+.004f;
            if(Mathf.Abs(surface-baseHeight)>.25f)surface=baseHeight;      // a porch or a floor above that walk
            float clear=Mathf.Min(heelClear,toeClear);
            float stance=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.13f,clear));
            on=new Folk9Step{ground=Mathf.Clamp(foot.Ground(surface,dt)-baseHeight,-.17f,.17f),near=stance,clear=clear,stands=foot.Planted};
            goal.y+=foot.lift;
            // Flat on the ground while the clip has it down.
            float settle=clear<0?0:Folk9Foot.Settle(clear,foot.Grip);
            put=Mathf.Max(put,settle);
            goal.y-=clear<0?clear:settle;
            return goal;
        }
        // How far the hips must come down for a leg to reach its spot.
        static float Folk9Drop(BodySide side,Vector3 goal,float room=.11f){
            Vector3 hip=side.thigh.position,knee=side.knee.position;
            float leg=(knee-hip).magnitude+(side.ankle.position-knee).magnitude;
            Vector3 line=hip-goal;
            float flat=line.x*line.x+line.z*line.z,far=Mathf.Sqrt(flat+line.y*line.y);
            // They give a little before the leg is straight: at full stretch the last centimetre snaps the knee by 20 degrees.
            float from=leg*.988f,give=leg*.0108f;
            if(far<=from)return 0;
            leg=from+give*(1-Mathf.Exp((from-far)/give));
            return Mathf.Clamp(line.y-Mathf.Sqrt(Mathf.Max(0,leg*leg-flat)),0,room);
        }
        // A leg too short for its spot lifts the heel and keeps the toe there: pushing off from below, or reaching down.
        void Folk9Leg(BodySide side,Vector3 goal,ref Folk9Foot foot,float near,Vector3 right,Vector3 forward,float dt){
            var hold=Quaternion.AngleAxis(foot.turn,Vector3.up);
            var rotation=hold*side.ankle.rotation;
            Vector3 hip=side.thigh.position,knee=side.knee.position,sole=hold*(side.ankle.position-side.toe.position),toe=goal-sole,line=hip-toe;
            float leg=((knee-hip).magnitude+(side.ankle.position-knee).magnitude)*.999f,want=0;
            if((hip-goal).sqrMagnitude>leg*leg){
                float far=line.magnitude,shoe=sole.magnitude;
                float reach=Mathf.Acos(Mathf.Clamp((far*far+shoe*shoe-leg*leg)/(2*far*shoe),-1,1))*Mathf.Rad2Deg;
                want=Mathf.Clamp(Vector3.Angle(sole,line)-reach,0,60)*near;
            }
            foot.tiptoe=Mathf.MoveTowards(foot.tiptoe,want,dt*600);
            if(foot.tiptoe>.01f){
                var turn=Quaternion.AngleAxis(foot.tiptoe,Vector3.Cross(sole,line));
                goal=toe+turn*sole;rotation=turn*rotation;
            }
            Reach(side.thigh,side.knee,side.ankle,goal,forward+right*(side.sign*.084f));
            side.ankle.rotation=rotation;
            foot.Anim124Solved(side.ankle.position,side.toe.position);
        }
    }
}
