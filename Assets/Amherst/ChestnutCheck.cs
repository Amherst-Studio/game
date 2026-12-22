using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        IEnumerator ChestnutTour(){
            clearDay=true;LightingPreset();
            IEnumerator Street(string name,float x,float z,float X,float Z,float height=1.69f,float fov=49,float target=.19f){
                Vector2 p=new Vector2(x,z),q=new Vector2(X,Z);
                Place(p,WorldData.Heading(q-p));page=3;
                walking=onFootView=true;parked=data.stops[1].position;Pose(1);
                lens.transform.position=data.World(p,height);
                lens.transform.LookAt(data.World(q,target));lens.fieldOfView=fov;
                yield return Settle(26);yield return Shot(name);page=0;
            }
            // Fixed geographic cameras independent of revised road/route data.
            yield return Street("pleasant",-286,688,-256,692,2.1f);
            yield return Street("court",-226,698,-195,702,1.83f);
            yield return Street("cottage",-136,710,-111,716,2.3f);
            yield return Street("toward-town",-69,721,-98,716);
            yield return Street("west",1,732,-17,730,1.95f);
            yield return Street("east",42,739,66,741,2.4f);
            yield return Street("eames",93,746,111,746,1.74f);
            yield return Street("hill",155,753.4f,177,755,2.05f);
            yield return Street("yards",196,759,207,753,1.75f,57,1.1f);
            yield return Street("walk",221,767,245,769,1.71f);
            yield return Street("grade",253,766,215,761,2.4f);
            yield return Street("school",298,772,334,775,2.15f);
            yield return Street("crosswalk",344,776,330,775,2.2f);
            yield return Street("arc",386,785,414,790,2.2f);
            yield return Street("bend",446,819,427,796,2.18f);
            yield return Street("high",468,859,485,897,1.83f);
            yield return Street("air-west",57,739,57,732,78);
            yield return Street("air-center",214,762,214,755,76);
            yield return Street("air-school",332,775,332,768,62);
            yield return Street("air-east",422,796,422,789,73);
            clearDay=false;LightingPreset();
            yield return Street("shower",156,755,190,758,2.3f);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return Street("rain",200,759,237,764,2.26f);
            yield return Street("rain-crossing",362,777,330,775,1.95f);
            ChangeWeather(3);while(rain>0)yield return null;
            yield return Street("fog",429,794,402,784,2.06f);
            Debug.Log("AMHERST Chestnut tour complete");
        }
    }
}
