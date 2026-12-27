using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const string Danny27Id="highlander",Danny27Resource="People20/Danny",Danny27Portrait="People20/DannyPortrait";
        const int Danny27Driver=-2,Danny27Race=0;
        // From head pivot to the highest waves, with room for the idle and a glance.
        const float Danny27Crown=.246f,Danny27Bubble=2.03f,Danny27Recline=-10f;
        // The imported SUV has no roof18. Its fabric lining starts at 1.564 m above the road.
        // Foot points in its seat table are relative to the driver position.
        const float Danny27Lining=1.56f,Danny27FootSide=.11f,Danny27FootDrop=.295f,Danny27FootAhead=.66f;
        const float Danny27Hip=.11f,Danny27Rail=-.04f,Danny27Ankle=.09f,Danny27Pedal=.60f,Danny27Toe=-32;
        const float Danny27Bend=.1f,Danny27Splay=4,Danny27Nod=7;
        bool danny27Loaded,danny27PictureLoaded;
        GameObject danny27Model;
        Texture2D danny27Picture;

        GameObject Danny27Prefab(){
            if(!danny27Loaded){
                danny27Model=Resources.Load<GameObject>(Danny27Resource);
                danny27Loaded=true;
            }
            return danny27Model;
        }
        bool Danny27Friend(Friends14.Friend14 f)=>f.drives.driver==-1&&f.id==Danny27Id&&Danny27Prefab();
        bool Danny27Face(ScreenLayer layer,Friends14.Friend14 f,float x,float y,float size){
            if(f.picture!=Danny27Portrait||!Danny27Friend(f))return false;
            if(!danny27PictureLoaded){
                danny27Picture=Resources.Load<Texture2D>(Danny27Portrait);
                danny27PictureLoaded=true;
            }
            if(!danny27Picture)return false;
            layer.Block(x,y,size,size,size*.5f,Color.white,danny27Picture);
            return true;
        }
        float Danny27Roof=>body14.roof18>0?body14.roof18:Danny27Lining;
        Vector3 Danny27Foot(int side)=>body14.driverSeat+new Vector3(side*Danny27FootSide,-Danny27FootDrop,Danny27FootAhead);

        // Use the same person in both places. A seated rally pose is sampled once when he gets in,
        // then travels with the chassis. No animator tick or second driver in the moving car.
        sealed partial class Live23
        {
            bool Danny27Place(Person p,Car c,bool standing){
                if(!p.danny)return false;
                var rig=p.rig;
                if(standing){
                    p.root.SetParent(dress.transform,false);
                    p.root.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    return false;
                }
                var body=Cars18.Body(c.shown);
                if(body?.seat==null||body.wheel==null||body.wheelAxis==null)return false;
                var shell=c.shell;
                p.root.SetParent(shell,false);
                p.root.SetLocalPositionAndRotation(body.Seat+new Vector3(0,Danny27Hip,Danny27Rail),Quaternion.Euler(Danny27Recline,0,0));
                rig.body.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                rig.seat.Apply(0);
                rig.body.position+=p.root.position-rig.pelvis.position;
                rig.head.rotation=Quaternion.AngleAxis(Danny27Nod,shell.right)*rig.head.rotation;
                p.root.position-=shell.up*Over18(rig,shell.position,shell.up,Danny27Crown,body.roofInside);
                var hub=shell.TransformPoint(body.Wheel);
                var frame=shell.rotation*Quaternion.LookRotation(-Cars18.V(body.wheelAxis));
                g.HoldWheel27(rig,hub,frame,shell.right,shell.up,shell.forward,body.wheelSize);
                for(int s=-1;s<=1;s+=2){
                    var side=s<0?rig.left:rig.right;
                    var foot=new Vector3(body.Seat.x+s*Danny27FootSide,body.floor+Danny27Ankle,body.Seat.z+Danny27Pedal);
                    Reach(side.thigh,side.knee,side.ankle,shell.TransformPoint(foot),shell.up+Danny27Bend*s*shell.right);
                    side.ankle.rotation=shell.rotation*Quaternion.Euler(Danny27Toe,s*Danny27Splay,0)*side.restFoot;
                }
                return true;
            }
        }
    }
}
