using UnityEngine;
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
    }
}
