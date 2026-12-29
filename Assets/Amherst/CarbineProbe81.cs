#if AMHERST_TESTS
using System.Collections;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator RifleProbe81(){
            const int row=Arms29.Carbine81;
            float longest=0;
            foreach(var road in data.roads){
                if(road.type<2)continue;
                for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float length=Vector2.Distance(a,b);
                    if(length<=longest||length>600||(a-new Vector2(0,500)).sqrMagnitude>2500*2500||
                        data.spans.At((a+b)*.5f)!=null||Guns27NoDraw(a)||Guns27NoDraw((a+b)*.5f))continue;
                    longest=length;guns27From=a;guns27Along=(b-a)/length;
                }
            }
            Check81(longest>40,"straight road meters",longest);
            if(longest<=40)yield break;
            var right=new Vector2(-guns27Along.y,guns27Along.x);
            guns27Spot=guns27From+guns27Along*20+right*1.6f;
            Arms30Clear();
            yield return Arms30Range();
            float end=0;
            var model=Wheels32Load(Arms29.Rows[row].art);
            if(model!=null)foreach(var part in model[0]){
                if(part.part!="Body")continue;
                var b=part.mesh.bounds;
                var m=part.local;
                end=m.MultiplyPoint3x4(b.center).z+Mathf.Abs(m.m20)*b.extents.x+
                    Mathf.Abs(m.m21)*b.extents.y+Mathf.Abs(m.m22)*b.extents.z;
            }
            Check81(Mathf.Abs(end-muzzle70[row].z)<.005f,"imported barrel +Z meters",end);

            // Isolate each deployment from pursuit. The stopped-car dog test follows separately.
            void Exit81(int index,int stars){
                var c=street13Cops[index];
                c.map=player+guns27Along*12+right*(index*1.6f-2.4f-1.7f);
                c.forward=-guns27Along;c.speed=2;
                street13Stars=stars;
                Street13Deploy(c,index);
                street13Stars=0;c.speed=0;
            }
            for(int stars=3;stars<=4;stars++){
                Exit81(0,stars);
                var o=street13Officers[0];
                street13Stars=5;
                Check81(o.on&&!o.carbine81,"pistol retained from stars",stars);
                Street13Dismiss(o);
                street13Stars=0;
            }
            for(int i=0;i<Street13OfficerCount;i++)Exit81(i,5);
            var focus=Guns27Chest(player+guns27Along*12,1);
            HoldCamera(Guns27Chest(player+guns27Along*6,1),focus,48);
            for(float t=0;t<.45f;t+=Time.deltaTime){
                foreach(var o in street13Officers){
                    o.clock+=Time.deltaTime;
                    FireCarbine81(o,Time.deltaTime,player,PlayerSize,null);
                }
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            int visible=0;
            foreach(var o in street13Officers){
                var filter=Prop77(o.rig,row,out var local);
                if(!filter||!o.on||!o.carbine81)continue;
                var pose=filter.transform.localToWorldMatrix*local.inverse;
                var muzzle=pose.MultiplyPoint3x4(muzzle70[row]);
                var viewport=lens.WorldToViewportPoint(muzzle);
                if(viewport.z>0&&viewport.x>0&&viewport.x<1&&viewport.y>0&&viewport.y<1)visible++;
                float angle=Vector3.Angle(pose.MultiplyVector(Vector3.forward),Guns27Chest(player,PlayerSize)-muzzle);
                Check81(angle<5,"officer "+o.cop+" bore degrees",angle);
                var grip=WeaponGrip81(row);
                float gap=Mathf.Max(Vector3.Distance(Center77(o.rig.right,grip.radius77*o.rig.WorldSize),pose.MultiplyPoint3x4(grip.right77)),
                    Vector3.Distance(Center77(o.rig.left,grip.leftRadius77*o.rig.WorldSize),pose.MultiplyPoint3x4(grip.left77)));
                Check81(gap<.04f,"officer "+o.cop+" both hands gap mm",gap*1000);
            }
            Check81(visible==Street13OfficerCount,"five stars visible carbines",visible);
            yield return Picture81("officer-aiming");
            ReleaseCamera();
            Guns27HarmOfficer(street13Officers[0],100,false,default);
            foreach(var d in guns27Drops)if(d.on&&d.row81==row){player=lastPose=d.map;break;}
            Guns27DropTick(.016f);
            Check81(Arms29Owns(row)&&arms29Mag[row]==30&&WheelSlot70(row)==WheelSlot70(10)&&
                Arms29.OfWire(Arms29.Rows[row].wire)==row,"dropped rifle wheel and rounds",arms29Mag[row]);
            Guns27Empty();Guns27Stand();Arms29Draw(row);
            yield return Guns27Wait(.8f);
            var center=arms29Pose.MultiplyPoint3x4(new Vector3(0,.04f,.1f));
            var side=arms29Pose.rotation*Vector3.right;
            var nose=arms29Pose.rotation*Vector3.forward;
            HoldCamera(center+side*1.2f,center,32);
            yield return Guns27Wait(.2f);
            yield return Picture81("carbine-side");
            HoldCamera(center+nose*1.25f+side*.12f,center,30);
            yield return Guns27Wait(.2f);
            yield return Picture81("carbine-front");
            HoldCamera(center+(nose+side)*1.35f,center,46);
            yield return Guns27Wait(.2f);
            yield return Picture81("carbine-hands");
            ReleaseCamera();
            Arms30Clear();

            // Compare full-hit ceilings at identical distance and speed over 60 seconds.
            var test=new Street13Officer();
            test.Equip81(5);
            int shots=0;
            float first=0;
            for(int i=0;i<3600;i++){
                test.clock+=1f/60;test.guns27Cool-=1f/60;
                if(!test.Ready81(-1,1f/60))continue;
                if(shots++==0)first=test.clock;
            }
            float old=Guns27CopHarm/Guns27CopEvery,now=shots*CarbineHarm81/60;
            Check81(first>=.5f&&first<.55f,"first shot seconds",first);
            Check81(now>0&&now<=old*1.25f,"carbine vs pistol damage per second ratio",now/old);
        }
    }
}
#endif
