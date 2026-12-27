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
        bool folk9On;

        sealed class Folk9State {
            public Folk9Body body;
            public Folk9Gait gait;
            public Folk9Soles soles;
            public Folk9Clip idle,was;
            public float blend=1,clock;
            public int user=-1;
        }
        Folk9State[] folk9States;

        // Called from CreateTravelers, before anything is posed.
        void Folk9Load(){
            people20=Folk9Library.Load();
            if(people20==null)throw new System.IO.FileNotFoundException("The people are missing: Assets/Resources/People20 is not in Git. See PEOPLE.md.");
            var all=people20.source.people;
            folk9Bodies=all.Length;folk9Prefabs=new GameObject[all.Length];folk9Female=new int[all.Length];
            for(int i=0;i<all.Length;i++){folk9Prefabs[i]=all[i].prefab;folk9Female[i]=all[i].female?1:0;}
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
        void Folk9Pool(){
            folk9States=new Folk9State[folkPool.Length];
            for(int i=0;i<folkPool.Length;i++){
                int rig=i/folkRigsPerPerson;
                var person=folkPool[i]=new CastRig(folk9Prefabs[rig],folkRoot,i);
                folkSkins[i]=person.person.skin;
                folkPoolUser[i]=-1;folkPoolLook[i]=-1;
                folk9States[i]=new Folk9State{body=new Folk9Body(folk9Library,folk9Female[rig],person.body,person.named)};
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
                    folkLooks.materials[rig*folk9Looks+look]=set;
                }
            }
        }
        // The hurt (Rag10Folk.cs) have a walk of their own; for all others none, they use the common ones (Folk9Gait).
        Folk9Clip Folk9Limp(int rig,float pace)=>pace<.8f&&folk9Library.sets[folk9Female[rig]].clips.TryGetValue("walk_injured",out var limp)?limp:null;
        const float Folk9Pace=1.3f,Folk9Jog=3;       // metres a second in the ready-made poses of the mid and far meshes
        // Everybody keeps one walk of their own for life, in the place of the common slow one (Folk9Library.Set.Walks).
        static string Folk9Style(Folk f)=>(f.id%3) switch{0=>"walk_stroll_01",1=>"walk_neutral_01",_=>"walk_neutral_02"};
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
        // Metres per loop of the walk a person is using.
        float Folk9Stride(Folk f){
            float size=folk9States[f.rig*folkRigsPerPerson].body.ratio*f.wide,speed=f.speed*Mathf.Max(.5f,f.pace);
            // A ready-made pose has the stride it was made with.
            if(f.near<0)speed=f.jogger?Folk9Jog:Folk9Pace;
            var limp=f.near<0?null:Folk9Limp(f.rig,f.speed);
            return Mathf.Max(.5f,(limp!=null?limp.cycle:Folk9Gait.Cycle(folk9Library.sets[folk9Female[f.rig]],f.near<0?speed:speed/size,f.near<0?null:Folk9Style(f)))*size);
        }
        void Folk9Assign(int slot,Folk f){
            var s=folk9States[slot];
            s.user=f.id;s.blend=1;s.idle=s.was=null;s.clock=f.look2;
            s.gait=new Folk9Gait{style=Folk9Style(f),move=f.pace>.3f?1:0,speed=f.vel.magnitude,phase=f.phase};
            s.soles.Clear();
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
                default:return set[f.act==Doing.Bus?"idle_waiting_01":"idle_look_around_01"];
            }
        }
        // A near person, with the full skeleton.
        void Folk9Near(Folk f,Vector3 at,float dt){
            int slot=f.near;
            var rig=folkPool[slot];
            var s=folk9States[slot];
            var set=folk9Library.sets[folk9Female[f.rig]];
            var body=rig.body;
            var facing=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
            body.SetPositionAndRotation(at,facing);
            s.clock+=dt*Mathf.Lerp(.88f,1.12f,Valley.Hash01(f.id,61));     // no two breathe in step
            var pose=folk9Blend;pose.Begin(true);
            var idle=Folk9Idle(f,set);
            if(s.idle==null)s.idle=s.was=idle;
            if(idle!=s.idle&&s.blend>=1){s.was=s.idle;s.idle=idle;s.blend=0;}
            s.blend=Mathf.Min(1,s.blend+dt*1.6f);
            if(f.state==FolkState.Sitting){
                float ease=Mathf.SmoothStep(0,1,s.blend);
                pose.Add(s.was,s.clock/s.was.length+f.id*.37f,1-ease);
                pose.Add(s.idle,s.clock/s.idle.length+f.id*.37f,ease);
                pose.Apply(s.body);
                StreetPose(rig,body,StreetFrame(f),f.scale);
                if(Life21On)Life21Seat(f,rig,dt);
                return;
            }
            float speed=f.vel.magnitude;
            // The crowd counts one stride at a time; the clip holds several different ones.
            float whole=Mathf.Floor(s.gait.phase);
            if(f.phase<s.gait.phase-whole-.5f)whole=(whole+1)%60;
            s.gait.phase=whole+f.phase;
            var limp=Folk9Limp(f.rig,f.speed);
            s.gait.Step(set,limp,speed,0,s.body.ratio*f.wide,dt);
            float walking9=s.gait.Walking,rest=1-walking9;
            // Two idles crossfading, then the walk and run over them.
            float t=Mathf.SmoothStep(0,1,s.blend),own=f.id*.37f;
            if(t<1)pose.Add(s.was,s.clock/s.was.length+own,rest*(1-t));
            pose.Add(s.idle,s.clock/s.idle.length+own,rest*t);
            s.gait.Add(set,limp,pose,walking9);
            if(Life21On)Life21Over(f,set,pose);
            pose.Apply(s.body);
            Vector3 right=body.right,forward=body.forward;
            // Knocked but not down: thrown back from the waist, then recovering.
            if(f.flinch>0){
                float jolt=Mathf.Sin(f.flinch*Mathf.PI);
                rig.spine.rotation=Quaternion.AngleAxis(-17*jolt,right)*rig.spine.rotation;
            }
            if(Has(f,StreetKit.Item.Umbrella))StreetPose(rig,body,FolkLooks.FirstUmbrella,f.scale);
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
            if(memory22!=null)try{TalkLook22(f,ref yaw,ref weight,dt);}catch(System.Exception e){TalkFault22(e);}
            if(Life21On){Life21Head(f,ref yaw,ref weight,dt);f.life21Yaw=weight>0?yaw:0;}
            if(weight>0)rig.head.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*rig.head.rotation;
            Folk9Stand(rig,ref s.soles,s.gait,at.y,f.scale,dt);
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
            // They come down for a long step, but not for a low spot: that leg reaches with its toe.
            Vector3 rise=Vector3.up*up;
            rig.pelvis.position+=Vector3.down*Mathf.Max(Folk9Drop(rig.left,a+rise),Folk9Drop(rig.right,b+rise));
            Folk9Leg(rig.left,a+Vector3.up*onA.Rise(up),ref s.left,onA.near,right,forward,dt);
            Folk9Leg(rig.right,b+Vector3.up*onB.Rise(up),ref s.right,onB.near,right,forward,dt);
        }
        // Where the leg goes on level ground, and in 'on' how the real ground under the shoe differs from that.
        Vector3 Folk9Shoe(BodySide side,ref Folk9Foot foot,bool down,bool mayStep,Vector3 forward,float limit,float baseHeight,float scale,float dt,ref float put,out Folk9Step on){
            Vector3 ankle=side.ankle.position,toe=side.toe.position;
            float heelClear=ankle.y-side.heelHeight*scale-baseHeight,toeClear=toe.y-side.toeHeight*scale-baseHeight;
            toe=foot.Turn(ankle,toe,Mathf.Min(heelClear,toeClear),down,dt);
            var move=foot.Solve(ankle,toe,heelClear,toeClear,Vector3.Dot(ankle-side.thigh.position,forward),down,limit,mayStep,dt);
            var goal=ankle+move;
            var p=new Vector2(goal.x,-goal.z);
            float surface=folkWalks.Kind(p)==FolkWalks.None?baseHeight:data.Height(p)+folkWalks.Lift(p)+.004f;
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
        static float Folk9Drop(BodySide side,Vector3 goal){
            Vector3 hip=side.thigh.position,knee=side.knee.position;
            float leg=(knee-hip).magnitude+(side.ankle.position-knee).magnitude;
            Vector3 line=hip-goal;
            float flat=line.x*line.x+line.z*line.z,far=Mathf.Sqrt(flat+line.y*line.y);
            // They give a little before the leg is straight: at full stretch the last centimetre snaps the knee by 20 degrees.
            float from=leg*.988f,give=leg*.0108f;
            if(far<=from)return 0;
            leg=from+give*(1-Mathf.Exp((from-far)/give));
            return Mathf.Clamp(line.y-Mathf.Sqrt(Mathf.Max(0,leg*leg-flat)),0,.11f);
        }
        // A leg too short for its spot lifts the heel and keeps the toe there: pushing off from below, or reaching down.
        void Folk9Leg(BodySide side,Vector3 goal,ref Folk9Foot foot,float near,Vector3 right,Vector3 forward,float dt){
            // The shoe points the way it landed (Folk9Foot.Turn): turned round its toe here, before the heel is lifted.
            var yaw=Quaternion.AngleAxis(foot.turn,Vector3.up);
            var rotation=yaw*side.ankle.rotation;
            Vector3 hip=side.thigh.position,knee=side.knee.position,sole=yaw*(side.ankle.position-side.toe.position),toe=goal-sole,line=hip-toe;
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
        }
    }
}
