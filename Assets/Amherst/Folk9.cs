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
            public Folk9Foot left,right;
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
                var person=folkPool[i]=new CastRig(folk9Prefabs[rig],folkRoot,i,true);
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
        Folk9Clip Folk9Walk(Folk f){
            var set=folk9Library.sets[folk9Female[f.rig]];float pace=f.speed;
            if(pace<.8f&&set.clips.TryGetValue("walk_injured",out var limp))return limp;   // hurt (Rag10Folk.cs)
            // Each keeps one pace for life, so nobody changes style under way.
            return set[pace<1.1f?"walk_stroll_01":pace<1.45f?(f.id%2==0?"walk_neutral_01":"walk_neutral_02"):pace<2?"walk_fast_01":"walk_neutral"];
        }
        // The pose behind one frame of the mid and far meshes (same layout as before).
        void Folk9Frame(CastRig person,int slot,int rig,int frame){
            var set=folk9Library.sets[folk9Female[rig]];
            var walk=set["walk_neutral"];
            var pose=folk9Blend;pose.Begin();
            if(frame>=FolkLooks.FirstUmbrella){
                int k=frame-FolkLooks.FirstUmbrella;
                if(k<FolkLooks.WalkFrames)pose.Stride(walk,k/(float)FolkLooks.WalkFrames,1);
                else pose.Add(set["idle_neutral_02"],.2f,1);
            }else if(frame>=FolkLooks.FirstSit)pose.Add(set[rig%2==0?"sit_chair_idle_neutral_01":"sit_chair_idle_relaxed_01"],.2f,1);
            else if(frame>=FolkLooks.FirstTalk)pose.Add(set[rig%2==0?"gestic_talk_neutral_01":"gestic_talk_relaxed_01"],.22f+.27f*(frame-FolkLooks.FirstTalk),1);
            else if(frame==FolkLooks.FirstPhone)pose.Add(set["cell_phone_textmessage"],.4f,1);
            else if(frame>=FolkLooks.FirstIdle){
                int k=frame-FolkLooks.FirstIdle;
                pose.Add(set[k==0?"idle_neutral_02":k==1?"idle_breathe_01":"idle_waiting_01"],.15f+.3f*k,1);
            }else if(frame>=FolkLooks.FirstRun)pose.Stride(set["run_neutral"],(frame-FolkLooks.FirstRun)/(float)FolkLooks.RunFrames,1);
            else pose.Stride(walk,frame/(float)FolkLooks.WalkFrames,1);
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
            var walk=Folk9Walk(f);
            var mix=Folk9Gait.Choose(folk9Library.sets[folk9Female[f.rig]],walk,f.speed*Mathf.Max(.5f,f.pace));
            return Mathf.Max(.5f,mix.cycle*folk9States[f.rig*folkRigsPerPerson].body.ratio*f.wide);
        }
        void Folk9Assign(int slot,Folk f){
            var s=folk9States[slot];
            s.user=f.id;s.blend=1;s.idle=s.was=null;s.clock=f.look2;
            s.gait=new Folk9Gait{move=f.pace>.3f?1:0,speed=f.vel.magnitude,phase=f.phase};
            s.left.Clear();s.right.Clear();
        }
        Folk9Clip Folk9Idle(Folk f,Folk9Library.Set set){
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
            var pose=folk9Blend;pose.Begin();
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
                return;
            }
            float speed=f.vel.magnitude;
            // The crowd counts one stride at a time; the clip holds several different ones.
            float whole=Mathf.Floor(s.gait.phase);
            if(f.phase<s.gait.phase-whole-.5f)whole=(whole+1)%60;
            s.gait.phase=whole+f.phase;
            var mix=s.gait.Step(set,Folk9Walk(f),speed,0,s.body.ratio*f.wide,dt);
            var walking9=Mathf.SmoothStep(0,1,s.gait.move);
            float rest=1-walking9;
            // Two idles crossfading, then the walk and run over them.
            float t=Mathf.SmoothStep(0,1,s.blend),own=f.id*.37f;
            if(t<1)pose.Add(s.was,s.clock/s.was.length+own,rest*(1-t));
            pose.Add(s.idle,s.clock/s.idle.length+own,rest*t);
            pose.Stride(mix.walk,s.gait.phase,walking9*mix.w);pose.Stride(mix.jog,s.gait.phase,walking9*mix.j);pose.Stride(mix.sprint,s.gait.phase,walking9*mix.s);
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
            if(weight>0)rig.head.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*rig.head.rotation;
            float limit=s.gait.move>.5f?.24f:.12f;
            byte down=s.gait.contact;
            var a=Folk9Shoe(rig.left,ref s.left,(down&1)!=0,!s.right.Stepping,limit,at.y,f.scale,dt);
            var b=Folk9Shoe(rig.right,ref s.right,(down&2)!=0,!s.left.Stepping,limit,at.y,f.scale,dt);
            rig.pelvis.position+=Vector3.down*Mathf.Max(Folk9Drop(rig.left,a),Folk9Drop(rig.right,b));
            Folk9Leg(rig.left,a,right,forward,s.left.turn);Folk9Leg(rig.right,b,right,forward,s.right.turn);
        }
        Vector3 Folk9Shoe(BodySide side,ref Folk9Foot foot,bool down,bool mayStep,float limit,float baseHeight,float scale,float dt){
            Vector3 ankle=side.ankle.position,toe=side.toe.position;
            float heelClear=ankle.y-side.heelHeight*scale-baseHeight,toeClear=toe.y-side.toeHeight*scale-baseHeight;
            toe=foot.Turn(ankle,toe,Mathf.Min(heelClear,toeClear),down,dt);
            var move=foot.Solve(ankle,toe,heelClear,toeClear,down,limit,mayStep,dt);
            var goal=ankle+move;
            var p=new Vector2(goal.x,-goal.z);
            float surface=folkWalks.Kind(p)==FolkWalks.None?baseHeight:data.Height(p)+folkWalks.Lift(p)+.004f;
            float clear=Mathf.Min(heelClear,toeClear);
            float stance=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.13f,clear));
            goal.y+=Mathf.Clamp(surface-baseHeight,-.17f,.17f)*stance+foot.lift;
            // Flat on the ground while the clip has it down.
            if(down&&!foot.Stepping&&clear<.035f)goal.y-=clear*stance;
            else if(clear<0)goal.y-=clear;
            return goal;
        }
        // How far the hips must come down for a leg to reach its spot.
        static float Folk9Drop(BodySide side,Vector3 goal){
            Vector3 hip=side.thigh.position,knee=side.knee.position;
            float leg=((knee-hip).magnitude+(side.ankle.position-knee).magnitude)*.997f;
            Vector3 line=hip-goal;
            float flat=line.x*line.x+line.z*line.z;
            if(flat+line.y*line.y<=leg*leg)return 0;
            return Mathf.Clamp(line.y-Mathf.Sqrt(Mathf.Max(0,leg*leg-flat)),0,.11f);
        }
        void Folk9Leg(BodySide side,Vector3 goal,Vector3 right,Vector3 forward,float turn){
            var rotation=Quaternion.AngleAxis(turn,Vector3.up)*side.ankle.rotation;
            Reach(side.thigh,side.knee,side.ankle,goal,forward+right*(side.sign*.084f));
            side.ankle.rotation=rotation;
        }
    }
}
