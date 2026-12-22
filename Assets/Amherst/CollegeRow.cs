using UnityEngine;
using System.Collections;
namespace Amherst {
    public sealed partial class Homecoming {
        sealed class QuadPlace {
            public readonly string name,note;
            public readonly Vector2 road,dir,focus;
            public QuadPlace(string name,string note,float x,float z,float u,float v,float X,float Z){
                this.name=name;this.note=note;
                road=new Vector2(x,z);dir=new Vector2(u,v).normalized;focus=new Vector2(X,Z);
            }
        }
        static readonly QuadPlace[] CollegeRow={
            new QuadPlace("Johnson Chapel","The steps are on your right. Walk across the lawn for a view of the clock above the roof.",-213.17f,2124.65f,.013f,1,-228,2125),
            new QuadPlace("Frost Library","Look across the reading room windows, then follow the path south through the trees.",-169.6f,2053,-1,.01f,-171.1f,2034),
            new QuadPlace("Memorial Hill","Leave the car and walk south to the round bronze memorial at the end of the path.",-161.1f,2191.23f,1,-.03f,-159.4f,2244.5f),
            new QuadPlace("The Octagon","The pale yellow observatory stands above South Pleasant Street. Look uphill for the chapel tower.",-356.5f,2071.24f,1,.055f,-337.9f,2060.47f)
        };
        static QuadPlace QuadStop(string name){
            foreach(var site in CollegeRow)if(site.name==name)return site;
            return null;
        }
        void LookOnCampus(QuadPlace site){
            gaze=Angle(heading,WorldData.Heading(site.focus-player));
            pitch=site==CollegeRow[0]?-1.83f:-1.3f;Pose(1);
        }
        IEnumerator CheckQuadrangle(){
            Require(testing&&auditTarget!=null,"quad check isolation");
            mute=true;clearDay=true;LightingPreset();
            Jump(7);yield return Settle(25);yield return Shot("college");
            Require(street.id==2191&&!town.Blocked(player,1.08f)&&WorldData.Direction(heading).y>.98f,"Amherst College orientation");
            foreach(var site in CollegeRow){
                Place(data.stops[0].position,data.stops[0].heading);
                OpenMap();typing=true;foreach(char c in site.name)Listen(c);
                Require(results.Count>0&&results[0].name==site.name,"campus search "+site.name);
                FindStreet(results[0]);pin=previewPin;
                Require(selection==PinId&&tripLength>2500&&preview.Count>1&&Vector2.Distance(preview[preview.Count-1],site.road)<4,"campus route "+site.name+" "+tripLength);
                Jump(PinId);yield return Settle(32);
                Debug.Log("AMHERST campus "+site.name+" "+street.name+" "+player+" heading "+WorldData.Direction(heading));
                Require(Vector2.Distance(player,site.road)<3&&!town.Blocked(player,1.05f)&&Vector2.Dot(WorldData.Direction(heading),site.dir)>.85f,"campus arrival "+site.name);
                yield return Shot(site.name.Replace(" ","-"));
            }
            Jump(7);yield return Settle(20);
            float pratt=0;
            for(int i=0;i<7;i++){
                Vector2 p=new Vector2(-108.71f-(6.5f-i)*3.28f/7,2203.76f);
                float step=data.Height(p)+town.WalkLift(p);
                if(i>0)Require(step-pratt>.12f&&step-pratt<.19f,"Pratt tread "+i+" "+(step-pratt));
                pratt=step;
            }
            Require(Mathf.Abs(pratt-1.64f)<.02f,"Pratt entrance elevation");
            Debug.Log("AMHERST Pratt entrance passed 7 treads");
            int samples=0;
            float lift=0,peak=0,last=0;
            for(int j=0;j<16;j++){
                float run=6.12f*(15.5f-j)/16+20.06f;
                Vector2 at=new Vector2(-247.9f+Mathf.Cos(.018f)*run,2125.1f-Mathf.Sin(.018f)*run);
                float off=town.WalkLift(at),top=data.Height(at)+off;
                if(j>0)Require(top-last>.085f&&top-last<.26f,"chapel tread "+j+" "+(top-last));
                last=top;peak=Mathf.Max(peak,off);lift+=off;samples++;
            }
            Require(peak>1&&Mathf.Abs(last-12.77f)<.02f&&lift>5,"top step");
            Debug.Log("AMHERST campus stair treads "+samples+" top "+last);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return FrontView("rain",-201,2112,-230,2125,1.82f,57,6);
            ChangeWeather(0);while(rain>0)yield return null;
            Debug.Log("AMHERST campus destinations passed");
        }
    }
}
