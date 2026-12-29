#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool cars128Passed;
        void Cars128Check(bool ok,string label){
            if(!ok){cars128Passed=false;Debug.LogError("CARS128 FAIL "+label);}
        }
        void Cars128Records(){
            var ids=new HashSet<uint>();
            for(int i=0;i<65536;i++)ids.Add(Cars128Kit.Style(Cars128Traffic(i)));
            Cars128Check(ids.Count==65536,"traffic numbers");
            int key=Cars128Park(new Vector2(-247.21f,1410.35f));
            var w=new Net16Writer(1024);
            var r=new Net16Reader();
            var batch=new Coop29Thing{op=2,n=39,items=new Coop29Item[39]};
            for(int i=0;i<39;i++)batch.items[i]=new Coop29Item{kind=1,number=i+1,data=2,cars128Id=key+i};
            batch.Write(w);
            var seen=new Coop29Thing{items=new Coop29Item[39]};
            Cars128Check(w.Ok&&seen.Read(r.Set(w.Data,0,w.Length))&&seen.items[38].cars128Id==key+38,"late join");
            Cars128Check(!seen.Read(r.Set(w.Data,0,w.Length-1)),"short plate record");
            var p=new Coop29Player{type=2,flags=F16Other,cars128Id=key,generation124=1};
            p.Write(w.Reset());
            p=default;
            Cars128Check(w.Ok&&p.Read(r.Set(w.Data,0,w.Length))&&p.cars128Id==key,"guest car");
        }
        void Cars128Shifts(){
            float gas=0;
            Manual20Input(ref gas);
            var set=Manual20Gears;
            for(int g=2;g<=set.top.Length;g++){
                float limit=Cars128Limit(set,g);
                Cars128Check(Cars128Ready(set,g,limit-.5f)&&Cars128Ready(set,g,limit)&&
                    !Cars128Ready(set,g,limit+.01f)&&!Cars128Ready(set,g,limit-.1f),"cue hysteresis "+g);
                for(int path=0;path<2;path++)for(int side=-1;side<=1;side++){
                    gear=g;speed=limit+side*.5f;
                    bool safe=Cars128Ready(set,g,speed);
                    if(path==0)Manual20Shift(-1);
                    else{
                        bool lb=true,rb=false;
                        Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,true,false,Vector2.zero);
                        Pad16.Host.Pad20Shoulders(this,ref lb,ref rb,false,false,Vector2.zero);
                        Manual20Input(ref gas);
                    }
                    Cars128Check((gear==g-1)==(side<=0)&&(!safe||gear==g-1),"lower gear "+g+" input "+path);
                }
            }
            speed=0;gear=1;manual20Grind=0;
        }
        IEnumerator Cars128Probe(){
            testing=mute=trafficNone=crash8Scripted=true;
            page=0;Navigate(-1);missions13?.Still(1e6f);
            yield return Settle(10);
            if(!ProbeRoad()){Debug.LogError("CARS128 FAIL no road");yield break;}
            Crash8Straight();ResetTraffic();SolidClear();
            string folder=Path.Combine(TestFolder,"cars128");
            Directory.CreateDirectory(folder);
            if(auditTarget==null){auditTarget=TestPicture(1920,1080);lens.targetTexture=auditTarget;}
            bool auto=Pad16.Host.pad20ShiftForMe;
            try{
                cars128Passed=true;
                Cars128Records();
                Pad16.Host.pad20ShiftForMe=false;
                Cars20Take(Cars18.Hatchback,new Car20{manual=1});
                cars128Taken=Cars128Traffic(95);
                Place(Crash8At(20,0),Heading(crash8Along));
                ParkPhysics();
                Cars128Shifts();
                town.car10Feed=new List<Neighborhood.PassingCar>(2);
                for(int site=0;site<2;site++){
                    var at=Crash8At(site==0?20:65,0);
                    float yaw=Heading(crash8Along);
                    Place(at,yaw);town.Stream(at,true);
                    var origin=data.World(at,.012f);var turn=data.Orientation(at,yaw);
                    town.car10Feed.Clear();
                    for(int j=0;j<2;j++){
                        var pos=at+crash8Side*(j==0?-1.35f:1.35f);
                        town.car10Feed.Add(new Neighborhood.PassingCar{
                            type=site==0?Cars18.Hatchback:Cars18.Suv,paint=2,parked=j==0,
                            cars128Id=Cars128Traffic(j==0?95:150),
                            pose=Matrix4x4.TRS(data.World(pos,.012f),data.Orientation(pos,yaw),Vector3.one)});
                    }
                    for(int pass=0;pass<2;pass++){
                        Valley.RequestHour(pass==0?13:22,true);
                        yield return Settle(25);
                        var eye=site==0?new Vector3(0,1.35f,-5.9f):new Vector3(4.3f,2.55f,5.1f);
                        HoldCamera(origin+turn*eye,origin+turn*new Vector3(0,.8f,site==0?-1.3f:0),44);
                        yield return Course18Draw(14);
                        Course18Save(folder,(site==0?"rear":"front")+(pass==0?"-day":"-night"));
                        ReleaseCamera();
                    }
                }
                Debug.Log("CARS128 "+(cars128Passed?"PASS":"FAIL")+" "+town.Car10Stats);
            }finally{
                town.car10Feed=null;ReleaseCamera();Pad16.Host.pad20ShiftForMe=auto;
                upgrades20Forced=null;
            }
        }
    }
}
#endif
