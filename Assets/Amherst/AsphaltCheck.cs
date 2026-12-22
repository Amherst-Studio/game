using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        IEnumerator AsphaltTour(){
            clearDay=true;LightingPreset();
            IEnumerator Street(string name,float x,float z,float X,float Z,float height=1.69f,float fov=49,float target=.19f){
                Vector2 p=new Vector2(x,z),q=new Vector2(X,Z);
                Place(p,WorldData.Heading(q-p));page=3;
                walking=onFootView=true;parked=data.stops[1].position;Pose(1);
                lens.transform.position=data.World(p,height);
                lens.transform.LookAt(data.World(q,target));lens.fieldOfView=fov;
                yield return Settle(26);yield return Shot(name);page=0;
            }
            yield return Street("loop",681,-1066,681,-1073,116,48);
            yield return Street("home",679,-1035,666,-1042,2.31f);
            yield return Street("cover",682,-1036,684,-1040,2.16f,43);
            yield return Street("seam",654,-1046,668,-1041,1.53f);
            yield return Street("landing",647,-1066,644,-1083,2.78f);
            yield return Street("coming",592,-1115,617,-1101);
            yield return Street("emily",562,-1131,531,-1155,2.4f);
            yield return Street("grade",483,-1196,459,-1221);
            yield return Street("sweep",451,-1251,453,-1288,2.1f);
            yield return Street("bend",458,-1332,450,-1363);
            yield return Street("straight",366,-1403,316,-1411,2.1f);
            yield return Street("weaver",288,-1417,253,-1421,2.3f);
            yield return Street("west",149,-1520,149,-1550);
            yield return Street("stop",67,-1617,29,-1625,1.56f);
            yield return Street("pleasant",-56,-990,-52,-948,2.34f);
            yield return Street("strong",43,206,85,222,2.41f);
            yield return Street("mill",-390,-2873,-387,-2840,2.28f);
            yield return Street("college",-78,1868,-126,1863,1.9f);
            yield return Street("amity",-421,1572,-398,1572,1.65f);
            yield return Street("weaver-air",267,-1415,267,-1422,43,48);
            yield return Street("weaver-sign",268,-1426,274,-1425,1.6f,58,1.75f);
            yield return Street("weaver-turn",273,-1418,261,-1427,2.1f,56);
            yield return Street("sheerman-air",274,-1287,274,-1293,43,48);
            yield return Street("sheerman-turn",269,-1296,279,-1286,1.9f,57);
            yield return Street("emily-air",542,-1133,542,-1142,44,48);
            yield return Street("emily-turn",544,-1142,533,-1143,1.83f,53);
            clearDay=false;LightingPreset();
            yield return Street("sun",667,-1041,647,-1058,1.42f);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return Street("wet",679,-1035,666,-1042,2.31f);
            yield return Street("rain",366,-1403,316,-1411,2.1f);
            yield return Street("drizzle",682,-1036,684,-1040,2.16f,43);
            Debug.Log("AMHERST pavement tour complete");
        }
    }
}
