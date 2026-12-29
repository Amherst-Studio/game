#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int wheels32Failures;
        internal void Wheels32Check(bool ok,string detail){
            if(!ok)wheels32Failures++;
            Debug.Log("PROBE "+(ok?"PASS":"FAIL")+" props32-wheels "+detail);
        }

        internal IEnumerator Wheels32Picture(string name){
            yield return new WaitForEndOfFrame();
            var frame=CaptureView();
            if(!frame){Wheels32Check(false,name+" missing capture");yield break;}
            float low=1,high=0;
            for(int y=5;y<frame.height;y+=20)for(int x=5;x<frame.width;x+=20){
                float value=frame.GetPixel(x,y).grayscale;
                low=Mathf.Min(low,value);
                high=Mathf.Max(high,value);
            }
            Wheels32Check(high-low>.04f,name+" image contrast");
            File.WriteAllBytes(Path.Combine(TestFolder,"props32-wheels-"+name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }

        partial void Wheels32HandViews(string name,ref IEnumerator views);

        IEnumerator Wheels32Transit(){
            Wheels32Check(vehicles22!=null&&vehicles22.ShuttleReady,"transit parts and glazing");
            var model=Resources.Load<GameObject>("Props32Wheels/Shuttle");
            if(!model||!bus30Ready){Wheels32Check(false,"shuttle and campus stop");yield break;}
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                var m=filter.sharedMesh;
                if(!m){Wheels32Check(false,"shuttle missing mesh");continue;}
                int triangles=Wheels32Triangles(m);
                int level=m.name.EndsWith("_LOD0")?0:m.name.EndsWith("_LOD1")?1:2;
                int limit=m.name.StartsWith("CoachWheel")?(level==0?900:level==1?200:48):
                    m.name.StartsWith("ShuttleDoor")?(level==0?500:60):(level==0?16000:level==1?4000:700);
                Wheels32Check(triangles>0&&triangles<=limit,m.name+" triangles "+triangles);
            }
            var stop=bus30Calls[2];
            Teleport(stop.wait+stop.forward*32,Heading(stop.forward));
            Missions13StepOut();
            player=lastPose=stop.wait+stop.forward*.95f;
            heading=bodyAngle=yaw=Heading(-Right22(stop.forward));
            move10Live=false;
            float until=Time.realtimeSinceStartup+55;
            while((bus30Door==null||bus30Door.manners22.door<.95f)&&Time.realtimeSinceStartup<until)yield return null;
            var bus=bus30Door;
            Wheels32Check(bus!=null&&bus.manners22.door>=.95f,"open shuttle at Campus Center");
            if(bus==null)yield break;
            IEnumerator View(string key,Vector3 eye,Vector3 target,float fov){
                var pose=CarPose14(bus);
                HoldCamera(pose.MultiplyPoint3x4(eye),pose.MultiplyPoint3x4(target),fov);
                yield return null;
                yield return Wheels32Picture("bus-"+key);
                ReleaseCamera();
            }
            yield return View("doors",new Vector3(3.38f,1.72f,4.66f),new Vector3(.72f,1.32f,1.59f),60);
            yield return View("seat",Bus30Place(2)+Vector3.up*.61f,new Vector3(0,1.4f,2),68);
            Valley.RequestHour(22,true);
            yield return Guns27Wait(.5f);
            yield return View("night",Bus30Place(3)+Vector3.up*.61f,new Vector3(0,1.4f,2),68);
            Valley.RequestHour(13,true);
            yield return Guns27Wait(.5f);
            yield return View("passing",new Vector3(9.6f,1.58f,-3.5f),new Vector3(0,1.4f,0),33);
            yield return View("far",new Vector3(68,1.6f,42),new Vector3(0,1.4f,0),44);
        }

        IEnumerator Wheels32Police(){
            var c=street13Cops[0];
            var from=player+Vector2.right*9;
            StreetSetStars(1);
            foreach(int hour in new[]{13,22}){
                Valley.RequestHour(hour,true);
                yield return Guns27Wait(.5f);
                foreach(bool red in new[]{true,false}){
                    float end=Time.realtimeSinceStartup+2;
                    do{
                        c.on=true;c.sent=false;c.map=from;c.forward=Vector2.up;c.speed=0;
                        c.goal=from;c.repath=1e9f;street13Spawn=1e9f;
                        Street13Place(c);
                        HoldCamera(c.at+c.turn*new Vector3(.9f,2.12f,2.78f),c.at+Vector3.up*1.42f,29);
                        yield return null;
                    }while((Mathf.Repeat(Valley.Time*3.2f,1)<.5f)!=red&&Time.realtimeSinceStartup<end);
                    var mesh=wheels32Bar[red?0:1];
                    int count=Wheels32Triangles(mesh);
                    Wheels32Check(mesh&&mesh.subMeshCount==2&&count>0,(red?"red":"blue")+" lens triangles "+count);
                    yield return Wheels32Picture("police-"+hour+(red?"-red":"-blue"));
                    Wheels32Check(wheels32Spill[0]&&wheels32Spill[0].enabled==(hour==22),"roof light at "+hour);
                }
            }
            long key=Wreck31Police(0);
            wreck31.TryGetValue(key,out var old);
            wreck31[key]=new Wreck31Record{car=new Wreck31Car(key,c.at,c.turn,Street13PoliceType),damage=new Wreck31Damage{engine=1}};
            yield return null;
            yield return Wheels32Picture("police-wreck");
            Wheels32Check(Wreck31Dead(key)&&(!wheels32Spill[0]||!wheels32Spill[0].enabled),"wreck dark");
            if(old==null)wreck31.Remove(key);else wreck31[key]=old;
            StreetSetStars(0);
            ReleaseCamera();
        }

        internal static int Wheels32Triangles(Mesh m){
            int count=0;
            if(m)for(int sub=0;sub<m.subMeshCount;sub++)count+=(int)m.GetIndexCount(sub)/3;
            return count;
        }

        IEnumerator Wheels32Service(){
            // Hold a service vehicle in the adjacent lane. Use the normal player car and cabin view.
            var stop=bus30Calls[2];
            var way=stop.forward;
            // Stay within the straight 40.83 m approach, at the right shoulder.
            Teleport(stop.point-way*20+Right22(way)*3.2f,Heading(way));
            Valley.RequestHour(13,true);
            yield return Guns27Wait(1);
            var fleet=new Manners22Vehicles();
            var lamps=new Props22("Pumper lens test",1,false,false);
            try{
                foreach(string name in new[]{"Pumper","Tractor"}){
                    bool fire=name=="Pumper";
                    if(!fire){
                        Teleport(data.LanePoint(stop.road,stop.point-way*20,way),Heading(way));
                        yield return Guns27Wait(.5f);
                    }
                    var model=Resources.Load<GameObject>("Props32Wheels/"+name);
                    Wheels32Check(model&&(fire?fleet.PumperReady&&fleet.ShuttleReady:fleet.TractorReady),name+" complete");
                    if(!model)continue;
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                        var m=filter.sharedMesh;
                        if(!m){Wheels32Check(false,name+" missing mesh");continue;}
                        int level=m.name.EndsWith("_LOD0")?0:m.name.EndsWith("_LOD1")?1:2;
                        int[] limits=m.name.StartsWith("FieldFront")?new[]{1600,350,70}:
                            m.name.StartsWith("FieldRear")?new[]{2400,500,90}:
                            m.name.StartsWith("PumperLens")?new[]{300,300,300}:
                            fire?new[]{16000,4500,750}:new[]{9000,2500,400};
                        int count=Wheels32Triangles(m);
                        Wheels32Check(count>0&&count<=limits[level],m.name+" triangles "+count);
                    }
                    var map=player+way*8-Right22(way)*(fire?2.7f:0);
                    var pose=Matrix4x4.TRS(data.spans.Position(map,floor,.048f),data.spans.Rotation(map,heading,floor),Vector3.one);
                    fleet.Begin();
                    fleet.Add(777,fire?5:6,pose,0,0);
                    fleet.Draw();
                    IEnumerator View(string key,Vector3 eye){
                        HoldCamera(pose.MultiplyPoint3x4(eye),pose.MultiplyPoint3x4(new Vector3(0,1.23f,0)),64);
                        yield return Guns27Wait(.3f);
                        yield return Wheels32Picture(key);
                        ReleaseCamera();
                    }
                    if(fire){
                        void Flash(bool red){
                            fleet.FireFlash(lamps,pose,red,lamps22[(int)(red?Lens22.Red:Lens22.White)]);
                            lamps.End();
                        }
                        Flash(true);
                        yield return View("pumper-shoulder",new Vector3(4,1.68f,3));
                        Valley.RequestHour(18.5f,true);
                        Flash(false);
                        yield return Guns27Wait(1);
                        yield return Wheels32Picture("pumper-cabin-dusk");
                        Valley.RequestWeather(2,true);
                        Flash(true);
                        yield return Guns27Wait(3);
                        yield return Wheels32Picture("pumper-cabin-rain");
                        lamps.End();
                        Valley.RequestWeather(0,true);
                        Valley.RequestHour(13,true);
                    }else{
                        yield return Guns27Wait(1);
                        yield return Wheels32Picture("tractor-behind");
                        yield return View("tractor-passing",new Vector3(-4.6f,1.2f,-.6f));
                        yield return View("tractor-walk",new Vector3(3,1.66f,4));
                    }
                }
            }finally{
                ReleaseCamera();
                lamps.Dispose();
                fleet.Dispose();
            }
        }

        IEnumerator Wheels32Club(){
            yield return Factions28Place(1,Factions28Centre(1),14);
            float until=Time.realtimeSinceStartup+20;
            while(!wheels32DetailDone&&Time.realtimeSinceStartup<until)yield return null;
            Wheels32Check(wheels32DetailDone&&wheels32BikePeakMs<=4,$"club detail peak main-thread work {wheels32BikePeakMs:F3} ms");
            for(int i=0;i<2;i++){
                int count=Wheels32Triangles(wheels32Bikes[i]?.mesh);
                Wheels32Check(i==0?count>30000&&count<=33233:count>0&&count<6000,"club LOD"+i+" triangles "+count);
            }
            var first=factions28Bikes[0].map;
            HoldCamera(data.World(first+Factions28Along(1)*1.5f,1.1f),data.World(Vector2.Lerp(first,factions28Bikes[3].map,.29f),.73f),81);
            yield return Guns27Wait(.4f);
            int near=0,shown=0;
            for(int i=0;i<4;i++){
                if(!wheels32Filters[i]||!wheels32Filters[i].gameObject.activeInHierarchy)continue;
                shown++;
                if(wheels32Filters[i].sharedMesh==wheels32Bikes[0]?.mesh)near++;
            }
            Wheels32Check(shown==4&&near==2,"club row "+shown+" active, "+near+" detailed");
            yield return Wheels32Picture("club-row");
            ReleaseCamera();
        }

        IEnumerator Props32WheelsProbe(){
            Directory.CreateDirectory(TestFolder);
            move10Known=move10On=true;
            Missions13StepOut();
            Valley.RequestHour(13,true);
            float until=Time.realtimeSinceStartup+15;
            while((!folkReady||!Move10Active||activePerson==null||!Arms29CanHold)&&Time.realtimeSinceStartup<until)yield return null;
            Wheels32Check(Arms29CanHold&&activePerson!=null,"ready for hand views");
            foreach(string name in new[]{"axe","crowbar","hammer","sledgehammer","bat","shotgun","revolver","rifle","smg"}){
                var levels=Wheels32Load(name);
                Wheels32Check(levels!=null,name+" imported");
                if(levels==null)continue;
                for(int i=0;i<3;i++){
                    int count=0;
                    foreach(var p in levels[i])count+=(int)p.mesh.GetIndexCount(0)/3;
                    Wheels32Check(count>0&&count<=(i==0?8000:i==1?1200:300),name+" LOD"+i+" triangles "+count);
                }
                IEnumerator views=null;
                Wheels32HandViews(name,ref views);
                Wheels32Check(views!=null,name+" joined hand display");
                if(views!=null)yield return views;
            }
            yield return Wheels32Transit();
            yield return Wheels32Police();
            if(bus30Ready)yield return Wheels32Service();
            yield return Wheels32Club();
            if(Rooms19Host.Live)yield return Rooms19Host.Live.Wheels32Shop();
            else Wheels32Check(false,"rooms host");
            Debug.Log("AMHERST props32-wheels finished, "+wheels32Failures+" failed");
        }
    }
    sealed partial class Rooms19Host
    {
        internal IEnumerator Wheels32Shop(){
            int i=Count>0?Index("dicks"):-1;
            if(i<0){game.Wheels32Check(false,"joined sporting goods room");yield break;}
            Valley.RequestHour(13,true);
            yield return Arrive(i,0);
            if(live[i]==null||!live[i].ready){game.Wheels32Check(false,"shop load");yield break;}
            yield return StepIn(i,0);
            var room=live[i];
            game.Wheels32Check(room!=null&&inside==room,"inside sporting goods");
            if(room==null||inside!=room)yield break;
            int count=0;
            foreach(var mesh in room.meshes)count+=Homecoming.Wheels32Triangles(mesh);
            game.Wheels32Check(count>150000&&count<=350000,"sporting goods triangles "+count);
            IEnumerator View(string key,Vector3 from,Vector3 to,float fov){
                game.HoldCamera(room.World(from.x,from.y,from.z),room.World(to.x,to.y,to.z),fov);
                yield return Seconds(.5f);
                yield return game.Wheels32Picture("room-"+key);
            }
            yield return View("floor",new Vector3(0,.94f,1.72f),new Vector3(-1.8f,10,1.57f),89);
            yield return View("counter",new Vector3(-.15f,11.65f,1.65f),new Vector3(-1.6f,17,1.86f),84);
            yield return View("case",new Vector3(-2.34f,14.72f,1.8f),new Vector3(-2.81f,15.22f,.83f),64);
            yield return View("shoes",new Vector3(-13.4f,6.55f,1.42f),new Vector3(-14.55f,6.38f,1.38f),72);
            yield return View("rack",new Vector3(-4.63f,3.38f,1.56f),new Vector3(-5.98f,4.4f,1.15f),76);
            yield return View("balls",new Vector3(.7f,8,1.26f),new Vector3(.5f,9,.59f),62);
            game.ReleaseCamera();
        }
    }
}
#endif
