using UnityEngine;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        internal int LeaderRoad84=>coop29Mirror;
        internal Vector2 BedRoad84=>events16Prop[1].at;
    }

    public sealed partial class Homecoming
    {
        readonly Boarding52[] boardRoad84={new(),new()};
        readonly byte[] lastRoad84=new byte[2];

        partial void PoseRoad84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(folk>=2||kind is 32 or 33)return;
            byte previous=lastRoad84[folk];lastRoad84[folk]=act;
            if(act==0)return;
            var scene=Events16Host.Live;
            int leader=scene.LeaderRoad84;
            Vector3 origin;
            Quaternion frame;
            Cars18Body shape;
            if(leader>=0){
                var peer=coop16Guests[leader];
                origin=peer.at;frame=Quaternion.Euler(peer.pitch,peer.yaw*Mathf.Rad2Deg,peer.roll);
                shape=(peer.flags&F16Other)!=0?Cars18.Body(peer.type):null;
            }else{
                origin=Valley.CarPos;frame=Valley.CarRot;
                shape=street13Other?Cars18.Body(street13Type):FleetOwn78?Body18:null;
            }
            var tr=rig.body;
            var outside=tr.position;
            if(kind==34){
                var home=origin+frame*new Vector3(0,(shape?.height??1.4f)*.56f+.14f,(shape?.length??2.15f)*.69f);
                var turn=frame*Quaternion.Euler(0,0,-90);
                float climb=Mathf.SmoothStep(0,1,act/10f);
                if(act>=12){
                    float u=(act-12)/17f;
                    home=Vector3.Lerp(home,data.World(scene.BedRoad84,.69f),u)+Vector3.up*(1.6f*u*(1-u));
                    turn=frame*Quaternion.Euler(360*u,0,-90);
                }
                tr.rotation=Quaternion.Slerp(tr.rotation,turn,climb);
                tr.position+=climb*(home-rig.pelvis.position);
                return;
            }

            var boarding=boardRoad84[folk];
            int side=folk==0?1:-1;
            Vector3 seat=Coop29Passenger(side>0?2:1,false);
            if(act<10&&(previous==0||previous>act||boarding.rig!=rig)){
                boarding.Capture(rig,true);
                boarding.Begin(true,shape,touring,shape==null&&leader<0?(touring?coupe:concept):null,origin,frame,outside);
                if(shape!=null)for(int i=0;i<shape.pieces.Length;i++){
                    var panel=shape.pieces[i];
                    if(panel.part!=(side>0?"door_rr":"door_rl"))continue;
                    boarding.door=i;boarding.piece=panel;boarding.panel=panel.panel52;
                    boarding.stand.z=seat.z;break;
                }
            }
            rig.seat.Apply(0,1,.32f);
            tr.rotation=frame;
            tr.position+=origin+frame*seat-rig.pelvis.position;
            if(act==11){
                rig.spine.localRotation*=Quaternion.Euler(35,0,22);
                rig.head.localRotation*=Quaternion.Euler(26,0,15);
            }
            if(act>=10)return;
            float time=(act-1)*.18f;
            if(boarding.door>=0){
                var open=leader<0?Neighborhood.Player18:coop16Guests[leader].open52;
                open.door[boarding.door]=boarding.Swing(time);
                boarding.ReadPanel(open);
            }else if(leader<0){
                doors18Side=side>0?1:0;doors18Open=boarding.Swing(time);
                boarding.ReadPanel(doors18);
            }
            boarding.Pose(this,origin,frame,boarding.walk+time,dt);
        }
    }
}
