#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Amherst.Net16;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal Cars128Kit Cars128ProbeKit=>fleet?.cars128Kit;
    }

    internal sealed partial class Cars128Kit
    {
        internal Cars128Bend cars128Watch;
        internal bool cars128Front;
        int cars128First;
        Matrix4x4 cars128Local;
        internal bool Cars128Crowd(){
            Begin(Vector3.zero);
            // Two plates, dirty sills, six rack boxes and four wheel faces.
            for(int i=105;i>0;i--){
                var pose=Matrix4x4.Translate(Vector3.forward*(i*.4f));
                int slot=Body(Cars18.Suv,pose,280,1);
                for(int k=0;k<4;k++)Wheel(slot,k,pose);
            }
            Cars128Emit();
            bool ok=count==39*104*4&&vertices[0].point.z<0;
            Begin(Vector3.zero);
            return ok;
        }
        static float Cars128Edge(Vector3 a,Vector3 b){
            var d=b-a;
            return (a+d*Mathf.Clamp01(-Vector3.Dot(a,d)/Mathf.Max(1e-15f,d.sqrMagnitude))).sqrMagnitude;
        }
        static float Cars128Gap(Vector3 a,Vector3 b,Vector3 c){
            var n=Vector3.Cross(b-a,c-a);
            if(n.sqrMagnitude>1e-15f&&Vector3.Dot(Vector3.Cross(a,b),n)>=0&&
                Vector3.Dot(Vector3.Cross(b,c),n)>=0&&Vector3.Dot(Vector3.Cross(c,a),n)>=0){
                float h=Vector3.Dot(a,n);
                return h*h/n.sqrMagnitude;
            }
            return Mathf.Min(Cars128Edge(a,b),Mathf.Min(Cars128Edge(b,c),Cars128Edge(c,a)));
        }
        // Read the emitted lettering and only the triangles left after the cut.
        internal float Cars128Distance(Deform124Skin skin){
            if(cars128First<0||cars128First+56>count)return float.PositiveInfinity;
            var ix=skin.Shown126;
            var p=skin.Work;
            float worst=0;
            for(int i=0;i<24;i++){
                int col=i%8,row=i/8;
                int offset=8*Mathf.Min(col,6)+(row==0?4:row==1?0:1);
                if(col==7)offset+=row==2?1:3;
                var q=cars128Local.MultiplyPoint3x4(vertices[cars128First+offset].point);
                float best=float.PositiveInfinity;
                for(int j=0;j<ix.Length;j+=3){
                    if(ix[j]==ix[j+1])continue;
                    var a=p[ix[j]]-q;var b=p[ix[j+1]]-q;var c=p[ix[j+2]]-q;
                    if(a.z>.1f&&b.z>.1f&&c.z>.1f||a.z<-.1f&&b.z<-.1f&&c.z<-.1f)continue;
                    best=Mathf.Min(best,Cars128Gap(a,b,c));
                }
                worst=Mathf.Max(worst,best);
            }
            return Mathf.Sqrt(worst);
        }
    }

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
        IEnumerator Cars128Crashes(string folder){
            var kit=town.Cars128ProbeKit;
            Cars128Check(kit!=null&&kit.Cars128Crowd(),"nearest 39 complete cars in a full lot");
            if(kit==null)yield break;
            var at=Crash8At(78,0);
            var pose=Matrix4x4.TRS(data.World(at,.012f),data.Orientation(at,Heading(crash8Along)),Vector3.one);
            var target=Wreck31Standing(pose,Cars18.Van);
            var box=Deform124Bounds(target);
            town.car10Feed.Clear();
            town.car10Feed.Add(new Neighborhood.PassingCar{type=target.type,paint=2,parked=true,
                cars128Id=Cars128Traffic(95),pose=pose});
            Valley.RequestHour(13,true);
            yield return Settle(20);
            for(int sign=1;sign>=-1;sign-=2){
                string label=sign==1?"head-on":"rear";
                try{
                    var hit=new Vector3(0,box.min.y+box.size.y*.34f,sign*box.extents.z);
                    const float dv=60/3.6f;
                    Deform124Impact(target,Deform124Patch.Single(hit,Vector3.back*sign,dv),Wreck31Damage.Energy(dv),-1);
                    yield return Deform124Wait();
                    if(Deform124Busy||!wreck31.TryGetValue(target.key,out var r)||r.deform124?.ready!=true||
                        r.deform124.cars128Bend==null){
                        Cars128Check(false,label+" damage upload");continue;
                    }
                    var state=r.deform124;
                    kit.cars128Watch=state.cars128Bend;
                    kit.cars128Front=sign>0;
                    var aim=target.at+target.turn*new Vector3(0,.41f,sign*(box.extents.z-.2f));
                    HoldCamera(aim+target.turn*new Vector3(sign*1.32f,.34f,sign*1.16f),aim,23);
                    CutHistory();
                    yield return Course18Draw(14);
                    float gap=kit.Cars128Distance(state.shape.parts[0].skin);
                    float crush=sign>0?state.result.front:state.result.rear;
                    string message=$"{label} 60 km/h, crush {crush:F3} m, max plate gap {gap*1000:F2} mm";
                    Cars128Check(crush>.1f&&gap<=.02f,message);
                    Debug.Log("CARS128 "+message);
                    Course18Save(folder,"crash-"+label);
                }finally{
                    kit.cars128Watch=null;
                    ReleaseCamera();
                    Wreck31Forget(target.key);
                }
            }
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
                yield return Cars128Crashes(folder);
                Debug.Log("CARS128 "+(cars128Passed?"PASS":"FAIL")+" "+town.Car10Stats);
            }finally{
                town.car10Feed=null;ReleaseCamera();Pad16.Host.pad20ShiftForMe=auto;
                upgrades20Forced=null;
            }
        }
    }
}
#endif
