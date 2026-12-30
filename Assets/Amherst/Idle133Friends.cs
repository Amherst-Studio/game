using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Door149Handle=115,Door149Pickup=116;
        static bool Door149Reach(in Coop29Pose p)=>p.pose==0&&p.held==0&&p.aim is Door149Handle or Door149Pickup;

        // Only the unused aim of a resting, empty hand carries a gesture. Keep gun
        // pitch intact and stay below the first running value for a lowered weapon.
        void Idle133Send(ref Coop29Pose p){
            if(p.pose==8&&p.held!=0)p.aim=90+Idle133PhoneMode;
            else if(p.pose==0&&p.held==0&&idle133Gesture!=Idle133Gesture.None&&idle133Gesture!=Idle133Gesture.Check){
                p.aim=100+(int)idle133Gesture;p.phase=Coop29Phase(idle133Phase);
            }else if(p.pose==5&&p.phase==0&&idle133Gesture==Idle133Gesture.Check)
                p.phase=Mathf.RoundToInt(63*idle133Phase);
        }

        void Idle133Peer(Coop16Guest guest,float dt){
            var rig=guest.rig;
            if(rig==null||!rig.body||!rig.body.gameObject.activeInHierarchy||dt<=0||
                rig.idle133?.frame==Time.frameCount||!folk9On||coop16ServerOn)return;
            var p=guest.pose;
            if(guest.elapsed52>=0||(guest.flags&F16Down)!=0||p.pose is 1 or 2 or 3 or 4 or 28 or 32){
                rig.idle133?.Cut();return;
            }
            Idle133Action action=p.pose switch{
                Bus30PassengerPose=>Idle133Action.Bus,
                Lake27BoatPose=>Idle133Action.Boat,
                8=>p.held!=0&&p.aim==91?Idle133Action.Call:p.held==0||p.aim==92?Idle133Action.Camera:Idle133Action.Phone,
                16=>p.held==Break61Held?Idle133Action.Smoke:Idle133Action.Seat,
                17 or 18=>Idle133Action.Ball,
                19=>Idle133Action.Stone,
                23=>Idle133Action.Carry,
                24=>Idle133Action.Chop,
                27=>Idle133Action.HandsUp,
                _ when (guest.flags&F16Triumph)!=0=>Bike29Peer(guest)?Idle133Action.Cycle:Idle133Action.Ride,
                _ when p.held==11=>Idle133Action.Axe,
                _=>Idle133Action.Free
            };
            if(Door149Reach(p)&&action==Idle133Action.Free){
                action=p.aim==Door149Handle?Idle133Action.Door:Idle133Action.Pickup;
                Idle133Reach(rig,action,guest.Door149Goal,p.phase/255f);
            }else if(p.pose==0&&p.held==0&&p.aim>100&&p.aim<100+(int)Idle133Gesture.Check){
                action=Idle133Action.Gesture;
                Idle133Act(rig,(Idle133Gesture)(p.aim-100),p.phase/255f);
            }
            if(action==Idle133Action.Free&&((guest.flags&F16Walking)==0||p.pose!=0)){
                rig.idle133?.Cut();return;
            }
            Transform prop=p.pose==8?guest.coop29Phone:null;
            if(p.held==11)prop=shelter28Tools[guest.coop29Id,0]?.transform;
            if(action==Idle133Action.Carry&&shelter28View!=null){
                foreach(var log in shelter28State.logs)
                    if(log.by==guest.coop29Id&&shelter28LogViews.TryGetValue(log.id,out var view)){
                        prop=view.transform;break;
                    }
            }
            if(action==Idle133Action.Ride){
                rig.body.position=guest.at;
                Idle133Saddle(rig,rig.body,rig.body.rotation,guest.steer*Mathf.Deg2Rad);
            }
            Idle133Shown(rig,action,dt,prop,smoker:guest.coop29Id);
        }

        static float Idle133Draw(float previous,bool changed,bool held,float dt)=>
            Mathf.MoveTowards(changed?0:previous,held?1:0,dt*5);

        // Submit the weapon only after the handoff so the grip travels with the palm.
        void Idle133Weapon(CastRig rig,int row,float dt,ref Matrix4x4 pose,float swing,float reload){
            bool mine=rig==activePerson;
            if(dt<=0||swing>=0||!folk9On||mine&&(onFootView||hit132Mine!=null||fight30Stomp>=0||bat132Active)){
                rig.idle133?.Cut();return;
            }
            ref readonly var grip=ref WeaponGrip81(row);
            float radius=grip.radius77*rig.WorldSize;
            var palm=Center77(rig.right,radius);
            var wrist=rig.right.wrist.rotation;
            var track=Idle133Track(rig);
            var action=(Idle133Action)((int)Idle133Action.Weapon+row+(reload>0?Arms29.Count:0));
            bool blending=track.Apply(rig,action,dt);
            if(!blending)return;
            var turn=rig.right.wrist.rotation*Quaternion.Inverse(wrist);
            var now=Center77(rig.right,radius);
            pose=Matrix4x4.TRS(now,turn,Vector3.one)*Matrix4x4.Translate(-palm)*pose;
        }
    }
}
