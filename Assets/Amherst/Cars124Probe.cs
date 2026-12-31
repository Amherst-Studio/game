#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Use the course's real boarding sequence after checking each hinge separately.
        IEnumerator Cars124Probe(){
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            yield return Settle(10);
            if(!ProbeRoad()){Debug.LogError("CARS124 FAIL no straight road");yield break;}
            Valley.RequestHour(13,true);
            Crash8Straight();ResetTraffic();SolidClear();
            var spot=Crash8At(20,0);
            town.Stream(spot,true);
            string folder=Path.Combine(TestFolder,"cars124");
            Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            for(int id=Cars18.Juniper124;id<Cars18.Count;id++){
                var b=Cars18.Body(id);
                Street13CarsDispose();Course18Take(id);
                Place(spot,Heading(crash8Along));
                street13OwnMap=spot+crash8Along*30;street13OwnHeading=heading;street13OwnDeck=null;
                speed=0;hood=cockpit=false;
                yield return Settle(20);
                Engage();
                for(int n=0;n<90;n++){Motor(Step,0,0,false);if(n%2==1)yield return null;}
                var row=Tune18Row(id);
                Course18Want(Mathf.Abs(row.Sockets[0].X-b.track)<.001f&&Mathf.Abs(row.Sockets[0].Z-b.front)<.001f&&
                    Mathf.Abs(row.Sockets[2].Z-b.back)<.001f&&Mathf.Abs(row.Radius[0]-b.radius)<.001f,"axles");
                Course18Want(b.pieces.Length==5&&b.price124>0,"body data");
                for(int paint=0;paint<12;paint++)
                    Course18Want(Cars124Appearance(Coop29CarCode(id,paint,heading))==Coop29Paint(id,paint),"co-op appearance");
                float range=b.length*2.13f;
                yield return Course18Look(folder,b.name+"-front",new Vector3(-range,1.64f,range),Vector3.up*b.height*.47f);
                yield return Course18Look(folder,b.name+"-rear",new Vector3(range,2.3f,-range),Vector3.up*b.height*.47f);
                for(int door=0;door<4;door++){
                    probeDoor64=door;
                    yield return Course18Look(folder,b.name+"-"+b.pieces[door].part,
                        new Vector3((door%2==0?-1:1)*range,1.6f,-2.4f),Vector3.up*b.height*.46f);
                    var open=Neighborhood.Player18;
                    Course18Want(open.shown38>.95f&&open.shown52!=null&&
                        Quaternion.Angle(Quaternion.identity,open.shown52[door].localRotation)>55,"hinge "+door);
                }
                probeDoor64=-1;cockpit=seatFresh=true;
                yield return Course18Draw(12);
                Course18Save(folder,b.name+"-inside");
                cockpit=false;
                var start=chassis.position;
                for(int n=0;n<240;n++){Motor(Step,.74f,0,false);if(n%2==1)yield return null;}
                float moved=Vector3.Distance(start,chassis.position);
                Course18Want(moved>2&&Vector3.Dot(chassis.position-start,chassis.transform.forward)>1,"forward drive");
                Course18Verdict(b.name,$"{row.Mass:F0} kg, {moved:F2} m");
            }
            yield return Course18Doors(false,Cars18.Juniper124);
            Debug.Log($"CARS124 done: {course18Pass} pass, {course18Fail} fail");
        }
    }
}
#endif
