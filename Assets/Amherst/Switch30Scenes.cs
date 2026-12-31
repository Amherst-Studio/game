using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        // The old peer rig walks off locally. Only its temporary URP materials
        // change alpha, never the wardrobe shared with another player.
        sealed class Switch30Departure {
            readonly CastRig rig;
            readonly List<Material> fading=new List<Material>();
            float time;
            internal Switch30Departure(CastRig old,Vector3 at,float yaw){
                rig=old;
                rig.body.localScale=Vector3.one;
                rig.body.SetPositionAndRotation(at,Quaternion.Euler(0,yaw*Mathf.Rad2Deg,0));
                foreach(var renderer in rig.body.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++){
                        var source=slots[i];if(!source)continue;
                        var copy=Valley.NewMaterial("LitTransparent");
                        copy.mainTexture=source.mainTexture;copy.color=source.color;
                        fading.Add(copy);slots[i]=copy;
                    }
                    renderer.sharedMaterials=slots;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            internal bool Tick(float dt){
                time+=dt;
                if(time>=.8f){Dispose();return true;}
                rig.body.position+=rig.body.forward*(dt*1.25f);
                rig.walk.Apply(time*1.25f/rig.walk.stride);
                foreach(var m in fading){var c=m.color;c.a=1-Mathf.SmoothStep(0,1,time/.8f);m.color=c;}
                return false;
            }
            internal void Dispose(){
                foreach(var m in fading)Destroy(m);
                Destroy(rig.body.gameObject);
            }
        }

        // All of these are in both sets of the shipped People20 library.
        static readonly string[] Switch30Clips={
            "cell_phone_textmessage","cell_phone_talk_01","gestic_talk_relaxed_01","gestic_listen_accept_02",
            "idle_breathe_01","idle_waiting_01","idle_look_around_01","gestic_talk_neutral_01",
            "sit_chair_idle_look_around","idle_neutral_05","idle_look_around_01","crouch_idle"
        };
        static readonly string[] Switch30Titles={
            "Sending a text","On a call","Telling a story","Nodding hello",
            "Catching a breath","Waiting for a ride","Watching the street","Waving hello",
            "On a bench","Leaning on the car","Watching the pond","Checking a shoe"
        };
        readonly List<KerbsideProps.Placed> Switch30Seats=new List<KerbsideProps.Placed>(8);
        readonly Transform[] Switch30Phones=new Transform[4];
        readonly Folk9Pose Switch30Pose=new Folk9Pose();
        readonly Vector3[] Switch30Seat=new Vector3[4];
        readonly float[] sit215Rise=new float[4];
        readonly float[] Switch30Turn=new float[4];
        readonly bool[] Switch30Visible=new bool[4];
        float Switch30ResumeLeft,Switch30Weight;
        bool Switch30Pending;
        // Intro30 supplies the optional partial implementation and sets playing=Intro30Playing.
        partial void Switch30ReadIntro(ref bool playing);
        bool Switch30Intro {get{bool playing=false;Switch30ReadIntro(ref playing);return playing;}}
        bool Switch30Night=>Valley.Hour<6||Valley.Hour>=22;
        string Switch30Doing(int id){
            if(Switch30Night)return "At home";
            var s=Switch30Lives[id];
            // Two cards never tell the same story: the later one takes another.
            if((uint)s.scene>=Switch30Clips.Length||Switch30Taken(id,s.scene,id))Switch30ChooseScene(id);
            return Switch30Titles[s.scene];
        }
        // Is one of the first `upto` characters, not this one and not the one played, already doing this?
        bool Switch30Taken(int id,int scene,int upto){
            for(int i=0;i<upto;i++)if(i!=id&&i!=traveler&&Switch30Lives[i].scene==scene)return true;
            return false;
        }
        bool Switch30Occupied(Vector2 p){
            if(folkReady)foreach(var f in folks)if(f.alive&&(f.map-p).sqrMagnitude<.31f)return true;
            return false;
        }
        bool Switch30Bench(int id){
            var s=Switch30Lives[id];
            Switch30Seats.Clear();
            KerbsideProps.Benches(s.map,1.65f,Switch30Seats);
            foreach(var b in Switch30Seats){
                if(!b.seat215.Ready)continue;
                var p=b.position+new Vector2(-b.forward.y,b.forward.x)*.45f;
                if(Switch30Occupied(p)||Vector2.Dot(s.map-p,b.forward)<.15f)continue;
                sit215Switch[id]=b.seat215;
                Switch30Seat[id]=new Vector3(p.x,b.seat215.Base.y+.578f,-p.y);
                Switch30Turn[id]=Heading(b.forward);
                return true;
            }
            return false;
        }
        bool Switch30Context(int id,int scene){
            var s=Switch30Lives[id];
            if(scene==8)return !Switch30Night&&Valley.Rain<.2f&&Switch30Bench(id);
            if(scene==9){
                var delta=s.map-s.car;
                if(delta.sqrMagnitude>2.2f*2.2f||delta.sqrMagnitude<1)return false;
                Switch30Turn[id]=Heading(delta);return true;
            }
            if(scene==10){
                var water=new Vector2(-313,-2930)-s.map;
                Switch30Turn[id]=Heading(water);return water.sqrMagnitude<280*280;
            }
            return true;
        }
        void Switch30ChooseScene(int id){
            var s=Switch30Lives[id];
            int seed=id*3+Mathf.FloorToInt(Valley.Hour/2)+Valley.Weather*5+Mathf.Abs(Mathf.RoundToInt(s.map.x*.04f));
            int next=Valley.Rain>.25f?1:Switch30Night?0:seed%8;
            if(!Switch30Night){
                if(s.last!=8&&Switch30Context(id,8))next=8;
                else if(s.last!=10&&Switch30Context(id,10))next=10;
                else if(s.last!=9&&Switch30Context(id,9))next=9;
                else if(seed%5==0)next=11;
            }
            if(next==s.last)next=(next+1+id)%8;
            for(int k=0;k<8&&(next==s.last||Switch30Taken(id,next,travelers.Length));k++)next=(next+1)%8;
            s.scene=next;
        }
        void Switch30Prepare(int id){
            var s=Switch30Lives[id];
            if(s.first&&town.Tile(s.map)!=null){
                var p=s.map;
                for(int i=0;i<49;i++){
                    var q=p+Direction(i*2.4f)*(.55f*Mathf.Sqrt(i));
                    if(town.Tile(q)==null||town.InBuilding(q)||town.Blocked(q,.36f)||Swim21Holds(q)||ParkedAt(q,.45f))continue;
                    s.map=q;s.first=false;break;
                }
            }
            if((uint)s.scene>=Switch30Clips.Length||s.last==s.scene||!Switch30Context(id,s.scene))Switch30ChooseScene(id);
        }
        internal void Switch30Resume(bool afterLoad){
            if(coop16ServerOn)return;
            if(afterLoad){Switch30Pending=true;return;}
            if(Switch30Lives==null)return;
            if(Events16MissionBusy&&missions13.Now?.Switch30Allowed!=true||aboard14||Coop16Riding||rooms19Room!=null||Lake27Mounted)return;
            var s=Switch30Lives[traveler];
            Switch30Remember(s);
            if((uint)s.scene>=Switch30Clips.Length||s.scene==s.last)Switch30ChooseScene(traveler);
            s.last=s.scene;
            Switch30ResumeLeft=1.45f+.27f*((traveler+s.scene)%4);
            Switch30Weight=1;
        }
        void Switch30ResumeTick(float dt){
            if(Switch30Pending&&!Switch30Flying&&!Switch30Intro&&page==0&&!cleanFrame&&!shotCamera){
                Switch30Pending=false;
                if((!testing||Valley.Probe("-switch30Probe"))&&!Coop16Runs){
                    Switch30Prepare(traveler);
                    Switch30Resume(false);
                }
            }
            if(Switch30Flying||Switch30ResumeLeft<=0&&Switch30Weight<=0)return;
            if(Switch30Intro||Move10Limp){Switch30ResumeLeft=Switch30Weight=0;return;}
            bool move=Switch30Stick.sqrMagnitude>.08f||Switch30Held(Cmd.Forward)||Switch30Held(Cmd.ReverseDrop)
                ||Switch30Held(Cmd.Left)||Switch30Held(Cmd.Right)||Switch30Tap(Cmd.Traveler)||Actions.Axis(Cmd.Gas)>.2f;
            if(Switch30Lives[traveler].scene==8&&sit215Switch[traveler]?.Ready!=true)move=true;
            Switch30ResumeLeft=move?0:Mathf.Max(0,Switch30ResumeLeft-dt);
            Switch30Weight=Mathf.MoveTowards(Switch30Weight,Mathf.Clamp01(Switch30ResumeLeft/.38f),dt*4.5f);
        }
        // The controller and the ambient body use the same clock and mixer.
        void Switch30Layer(Folk9Pose pose,int id,float weight){
            var rig=travelers[id];
            int scene=Switch30Lives[id].scene;
            int gender=rig.person.female?1:0;
            var clip=Switch30Clips[scene]=="crouch_idle"?people20.players[gender].clips["own_crouch_idle"]:
                people20.sets[gender][Switch30Clips[scene]];
            pose.Over(clip,Valley.Time/clip.length+id*.23f,weight);
        }
        void Switch30PhoneProp(int id,bool show){
            var phone=Switch30Phones[id];
            if(!phone&&show&&slab14)Switch30Phones[id]=phone=Instantiate(slab14,travelers[id].body);
            if(!phone)return;
            if(phone.gameObject.activeSelf!=show)phone.gameObject.SetActive(show);
            if(!show)return;
            var pose=PhonePose77(travelers[id].right,.0042f);
            phone.SetPositionAndRotation(pose.position,pose.rotation);
        }
        void Switch30Act(int id,float weight){
            int scene=Switch30Lives[id].scene;
            var rig=travelers[id];
            Switch30PhoneProp(id,weight>.4f&&scene<=1&&!up14);
            if(weight<=0)return;
            if(scene>=8&&scene<=10){
                rig.body.rotation=Quaternion.Slerp(rig.body.rotation,Quaternion.Euler(0,Switch30Turn[id]*Mathf.Rad2Deg,0),weight);
                if(scene==8)rig.body.position+=(Switch30Seat[id]-rig.pelvis.position)*weight;
                if(scene==9)rig.spine.rotation=Quaternion.AngleAxis(-14*weight,rig.body.right)*rig.spine.rotation;
            }else if(scene==7){
                var arm=rig.right;
                var point=rig.head.position+rig.body.right*(.32f+.1f*Mathf.Sin(Valley.Time*8))+Vector3.up*.22f;
                Reach(arm.upper,arm.lower,arm.wrist,Vector3.Lerp(arm.wrist.position,point,weight),rig.body.right-rig.body.forward);
            }
            rig.head.rotation=Quaternion.AngleAxis(18*weight*Mathf.Sin(Valley.Time*1.4f+id),Vector3.up)*rig.head.rotation;
        }
        void Switch30Avoid(Switch30Life s,Vector2 at,Vector2 forward,float velocity,float dt){
            if(Mathf.Abs(velocity)<.7f)return;
            var d=s.map-at;
            if(d.sqrMagnitude>144)return;
            var right=new Vector2(-forward.y,forward.x);
            float side=Vector2.Dot(d,right),along=Vector2.Dot(d,forward)*Mathf.Sign(velocity);
            if(Mathf.Abs(side)<1.15f&&Mathf.Abs(along)<2.1f&&Mathf.Abs(velocity)>3){s.away=Valley.Time+45;return;}
            if(Mathf.Abs(side)>2||along<0||along>3+Mathf.Abs(velocity)*.8f)return;
            var q=s.map+right*(Mathf.Sign(side)*dt*3.5f);
            if(!town.Blocked(q,.32f)&&!Swim21Holds(q))s.map=q;
        }
        // Each purchased car can be left with only one character.
        readonly Transform[] stored78=new Transform[2];
        void PrepareStored78(){
            for(int i=0;i<2;i++){
                if(!Owned78(i)||stored78[i])continue;
                var body=stored78[i]=Instantiate(i==0?parkedModel:parkedGT,transform,false);
                foreach(var r in body.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=false;
                body.gameObject.SetActive(false);
            }
        }
        void ClaimModel78(int model){
            if(model<0||Switch30Lives==null)return;
            for(int i=0;i<Switch30Lives.Length;i++){
                var s=Switch30Lives[i];
                if(i==traveler||s==null||s.selection78!=model+1)continue;
                s.selection78=0;s.paint=3;
            }
        }
        bool Switch30CarsDrawn;
        static readonly System.Predicate<Neighborhood.PassingCar> Switch30CarSlot=c=>c.parked&&c.paint>=10800&&c.paint<10806;
        void Switch30ParkedCars(){
            if(Switch30CarsDrawn)town.passing.RemoveAll(Switch30CarSlot);
            Switch30CarsDrawn=false;
            int shown78=0;
            for(int i=0;i<CandidoRoster;i++){
                if(i==traveler)continue;
                var s=Switch30Lives[i];
                if((s.car-player).sqrMagnitude>100*100||town.Tile(s.car)==null)continue;
                var deck=s.deck>0?data.spans.At(s.car):null;
                int model=s.selection78-1;
                // Only purchased cars are shared across travelers.
                if(model>=0&&Summon124Moving&&model==summon124Model)continue;
                if((uint)model<2&&stored78[model]){
                    var body=stored78[model];
                    body.SetPositionAndRotation(data.spans.Position(s.car,deck,-.012f),data.spans.Rotation(s.car,s.bearing,deck));
                    shown78|=1<<model;
                    continue;
                }
                Switch30CarsDrawn=true;
                town.passing.Add(new Neighborhood.PassingCar{type=Owned78(model)?ShapeOf78(model):Cars18.Hatchback,paint=10800+s.paint,parked=true,
                    pose=Matrix4x4.TRS(data.spans.Position(s.car,deck,-.012f),data.spans.Rotation(s.car,s.bearing,deck),Vector3.one)});
            }
            for(int i=0;i<stored78.Length;i++)if(stored78[i]){
                bool show=(shown78&(1<<i))!=0;
                if(stored78[i].gameObject.activeSelf!=show)stored78[i].gameObject.SetActive(show);
            }
        }
        void Switch30Neighbors(float dt){
            for(int i=0;i<travelers.Length;i++){
                if(i==traveler){Switch30Visible[i]=false;continue;}
                var s=Switch30Lives[i];var rig=travelers[i];
                bool near=(s.map-player).sqrMagnitude<72*72;
                if(near&&i<CandidoRoster&&s.first)Switch30Prepare(i);
                bool show=near&&i<CandidoRoster&&!Switch30Night&&s.away<=Valley.Time&&town.Tile(s.map)!=null;
                if(show!=Switch30Visible[i]){
                    Switch30Visible[i]=show;
                    if(show)Switch30Prepare(i);
                    rig.body.SetParent(show?transform:castStore,false);
                    rig.body.gameObject.SetActive(show);
                }
                if(!show)continue;
                if(s.scene==8&&sit215Switch[i]?.Ready!=true){
                    sit215Rise[i]=Mathf.MoveTowards(sit215Rise[i],1,dt*4);
                    if(sit215Rise[i]>=1)s.scene=5;
                }else sit215Rise[i]=0;
                var before=s.map;
                if(!walking)Switch30Avoid(s,player,Direction(heading),speed,dt);
                for(int k=0;k<Valley.CarCount;k++){
                    ref var c=ref Valley.Cars[k];
                    if(c.upper==(s.layer>0))Switch30Avoid(s,c.map,Direction(c.heading),c.speed,dt);
                }
                if(s.map!=before){
                    s.yaw=Heading(s.map-before);
                    if(s.scene==8||s.scene==9)s.scene=5;
                }
                var deck=s.layer>0?data.spans.At(s.map):null;
                rig.body.SetPositionAndRotation(data.spans.Position(s.map,deck,town.WalkLift(s.map)+.01f),Quaternion.Euler(0,s.yaw*Mathf.Rad2Deg,0));
                if(before!=s.map){
                    rig.walk.Apply(Valley.Time*2/rig.walk.stride);
                    Switch30PhoneProp(i,false);
                }else{
                    Switch30Pose.Begin();Switch30Layer(Switch30Pose,i,1);
                    float rise=s.scene==8?sit215Rise[i]:0;
                    if(rise>0){
                        var idle=people20.sets[rig.person.female?1:0][Switch30Clips[5]];
                        Switch30Pose.Over(idle,Valley.Time/idle.length,rise);
                    }
                    Switch30Pose.Apply(rig.person);
                    Switch30Act(i,1-rise);
                }
            }
        }
        bool Switch30Hit(Vector3 from,Vector3 dir,float least,float range){
            if(Switch30Lives==null)return false;
            int hit=-1;
            for(int i=0;i<travelers.Length;i++)if(i!=traveler&&Switch30Visible[i]&&
                Guns27Post(from,dir,travelers[i].body.position,.44f,1.85f,least,ref range))hit=i;
            if(hit<0)return false;
            Switch30Lives[hit].away=Valley.Time+45;return true;
        }
    }
}
