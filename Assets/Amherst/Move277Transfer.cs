using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // A parent change can move a hand without rotating any of the arm bones.
        // Save the full chain, including the intermediate spine and finger joints.
        sealed class Move277Transfer
        {
            struct Joint
            {
                internal Transform bone;
                internal Vector3 old,goal;
                internal Quaternion from,to;
                internal bool lower,distal;
            }

            readonly Joint[] joints;
            readonly Transform[] ends;
            readonly Vector3[] previous;
            readonly Transform root;
            int count;
            Transform carrier;
            Vector3 origin,size,localAt;
            Quaternion facing;
            bool pending;

            internal Move277Transfer(CastRig rig){
                root=rig.body;
                ends=new[]{rig.left.wrist,rig.right.wrist,rig.left.toe,rig.right.toe,rig.left.ankle,rig.right.ankle,rig.head};
                previous=new Vector3[ends.Length];
                int capacity=0;
                foreach(var bone in rig.named.Values)
                    for(var at=bone;at&&at!=root;at=at.parent)capacity++;
                joints=new Joint[capacity];
                foreach(var bone in rig.named.Values)Add(rig,bone);
                if(count!=capacity)System.Array.Resize(ref joints,count);
                Apply(true,false,false,false,0);
            }

            void Add(CastRig rig,Transform bone){
                if(!bone||bone==root)return;
                for(int i=0;i<count;i++)if(joints[i].bone==bone)return;
                Add(rig,bone.parent);
                joints[count++]=new Joint{
                    bone=bone,lower=!bone.IsChildOf(rig.spine),
                    distal=bone!=rig.left.wrist&&bone!=rig.right.wrist&&
                        (bone.IsChildOf(rig.left.wrist)||bone.IsChildOf(rig.right.wrist))
                };
            }

            float Travel(Vector3 transport,int n){
                float distance=0;
                for(int i=0;i<n;i++)distance=Mathf.Max(distance,(ends[i].position-previous[i]-transport).sqrMagnitude);
                return Mathf.Sqrt(distance);
            }

            readonly Anim128Motion move221Motion=new();
            Folk9Body move221Body;
            Vector3 move221At;
            Quaternion move221Turn;
            float move221Time,move221Duration;
            int move221Frame;

            internal void Move221Cut()=>move221Body=null;
            internal bool Started489=>move221Body!=null&&move221Frame==Time.frameCount;

            // Save the solved pose before the walker takes back the root.
            internal void Move221Rise(Folk9Body body){
                move221Body=body;
                move221Motion.Reset();
                move221Motion.Apply(body,100,0,0);
                Apply(true,false,false,false,0);
                move221At=origin;move221Turn=facing;
                move221Time=0;move221Frame=Time.frameCount;
            }

            internal void Move221Stand(float dt){
                if(move221Body==null||dt<=0)return;
                var at=root.position;
                if(Time.frameCount-move221Frame>1||dt>.25f||(at-origin).sqrMagnitude>16){
                    Move221Cut();return;
                }
                move221Frame=Time.frameCount;
                if(move221Time==0)move221Duration=Mathf.Clamp(.48f+Vector3.Distance(at,move221At)*.32f,.5f,1.25f);
                move221Time+=dt;
                bool blend=move221Time<move221Duration;
                if(blend){
                    move221Motion.Apply(move221Body,101,move221Duration,dt);
                    // The standing clip and the last rise key can have different origins.
                    float t=move221Time/move221Duration;
                    float w=t*t*t*(10+t*(6*t-15));
                    var hip=move221Body.pelvis;
                    var turn=root.rotation;
                    var offset=Quaternion.Slerp(move221Turn,turn,w)*Quaternion.Inverse(turn);
                    hip.SetPositionAndRotation(Vector3.Lerp(move221At,at,w)+offset*(hip.position-at),offset*hip.rotation);
                }
                if(!Apply(false,blend,true,false,dt)&&!blend)Move221Cut();
            }

            internal bool Apply(bool cut,bool active,bool whole,bool attached,float dt,Vector3 stride=default){
                // Never restrain a moving vehicle or the player's normal stride.
                bool sweep=!cut&&(active||pending);
                bool full=whole||pending&&moveRoot;
                bool changed=false;
                var at=root.position;
                var turn=root.rotation;
                var scale=root.localScale;
                if(sweep){
                    int n=full?ends.Length:2;
                    // A moving mount or player carries the entire skeleton between samples.
                    // The first free pose can reset the rig origin by half a meter. Only actual
                    // locomotion or a moving parent may carry a planted hand through that change.
                    var transport=attached||!full?at-origin:
                        carrier&&carrier==root.parent?carrier.TransformPoint(localAt)-origin:Vector3.zero;
                    if(!attached&&full&&stride.sqrMagnitude>transport.sqrMagnitude)transport=stride;
                    float travel=3.39f*dt;
                    float angle=1040*dt;
                    float distance=Travel(transport,n);
                    float fraction=distance>travel?travel/distance:1;
                    float cosine=Mathf.Cos(Mathf.Min(90,.5f*angle)*Mathf.Deg2Rad);
                    for(int i=0;i<count;i++){
                        ref var j=ref joints[i];
                        if(j.lower&&!full)continue;
                        j.bone.GetLocalPositionAndRotation(out j.goal,out j.to);
                        if(Mathf.Abs(Quaternion.Dot(j.from,j.to))>=cosine)continue;
                        if(j.distal){
                            // Closing a finger cannot hold up the other arm.
                            j.bone.localRotation=j.to=Quaternion.RotateTowards(j.from,j.to,angle);
                            changed=true;
                        }else fraction=Mathf.Min(fraction,angle/Quaternion.Angle(j.from,j.to));
                    }
                    if(fraction<1){
                        // The hand follows an arc. Check the solved endpoints, not just the chord.
                        for(int pass=0;pass<4;pass++){
                            if(full){
                                root.SetPositionAndRotation(Vector3.Lerp(origin+transport,at,fraction),
                                    Quaternion.Slerp(facing,turn,fraction));
                                root.localScale=Vector3.Lerp(size,scale,fraction);
                            }
                            for(int i=0;i<count;i++){
                                ref var j=ref joints[i];
                                if(j.lower&&!full||j.distal)continue;
                                j.bone.SetLocalPositionAndRotation(Vector3.Lerp(j.old,j.goal,fraction),
                                    Quaternion.Slerp(j.from,j.to,fraction));
                            }
                            float actual=Travel(transport,n);
                            if(actual<=travel*1.02f)break;
                            fraction*=.9f*travel/actual;
                        }
                        changed=true;
                    }
                }
                pending=changed;
                moveRoot=full&&changed;
                root.GetPositionAndRotation(out origin,out facing);
                carrier=root.parent;
                localAt=root.localPosition;
                size=root.localScale;
                for(int i=0;i<ends.Length;i++)previous[i]=ends[i].position;
                for(int i=0;i<count;i++){
                    ref var j=ref joints[i];
                    j.bone.GetLocalPositionAndRotation(out j.old,out j.from);
                }
                return changed;
            }
            bool moveRoot;
        }
    }
}
