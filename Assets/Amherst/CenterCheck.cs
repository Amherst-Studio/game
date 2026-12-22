using System.Collections;
using UnityEngine;
namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Eye heights relative to the same surveyed ground in both builds.
        IEnumerator CenterViews(){
            clearDay=true;LightingPreset();
            foreach(var f in fronts){
                OpenMap();typing=true;foreach(char ch in f.name)Listen(ch);
                Require(results.Count>0&&results[0].name==f.name,"downtown lookup "+f.name);
                if(f.name==BooksName){
                    for(int frame=0;town.Queued>0&&frame<360;frame++)yield return null;
                    Require(town.Queued==0,"pending tiles during search");
                    if(auditTarget==null)yield return Shot("lookup");
                }
                FindStreet(results[0]);
                Require(selection==PinId&&tripLength>2600&&tripLength<6600&&previewPin.area==f.street,
                    "downtown route "+f.name+" "+tripLength);
                if(f.name==BooksName){
                    foreach(int direction in new[]{1,-1}){
                        var start=previewPin.position-new Vector2(direction*7,-direction*.217f);
                        var lane=data.Route(start,previewPin);
                        var last=lane[lane.Count-1];
                        Require((last.y-previewPin.position.y)*direction>1.6f,"shop lane near destination");
                    }
                    var goal=preview[preview.Count-1];
                    Require(goal.y-previewPin.position.y>1.6f,"eastbound from North Pleasant");
                    Debug.Log($"AMHERST both approach lanes passed. From Cherry Lane to {goal}");
                }
                Debug.Log($"AMHERST address {f.name} approach {f.street} {tripLength:F1}m");
                if(f.name==BooksName&&auditTarget==null){yield return Settle(10);yield return Shot("route");}
                page=0;
            }
            int visits=0;
            foreach(var f in fronts){
                OpenMap();typing=true;foreach(char ch in f.alias)Listen(ch);
                Require(results.Count>0&&results[0].name==f.name,"downtown alias "+f.alias);
                FindStreet(results[0]);pin=previewPin;Jump(selection);
                Require(street.name==f.street&&!town.Blocked(player,.93f)&&Vector2.Distance(player,f.lane)<5,
                    "downtown arrival "+f.name+" at "+street.name+" "+player);
                Require(Vector2.Dot(WorldData.Direction(heading+gaze),(f.door-player).normalized)>.999f,"turn to "+f.name);
                yield return Settle(23);yield return Shot("visit"+visits++);
            }
            Debug.Log("AMHERST downtown destinations passed "+visits);
            cleanFrame=true;
            IEnumerator Look(string name,float x,float z,float tx,float tz,float rise,float fov=58,float eye=1.755f){
                var p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(tx,tz)-p));
                walking=onFootView=true;parked=new Vector2(-329.4f,1680.6f);Pose(1);
                lens.transform.position=data.World(p,eye);
                lens.transform.LookAt(data.World(p,rise)+new Vector3(tx-x,0,z-tz));
                lens.fieldOfView=fov;
                yield return Settle(26);yield return Shot(name);
            }
            IEnumerator Drive(string name,float x,float z,float tx,float tz){
                var p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(tx,tz)-p));pitch=-.72f;Pose(1);
                yield return Settle(27);yield return Shot(name);
            }
            yield return Look("phoenix",-409,1605,-368,1579,6.32f,38);
            yield return Look("cook",-387,1605,-374,1580,6.47f,43);
            yield return Look("books",-376.6f,1588,-375,1580,2.42f,61);
            yield return Look("marsh",-369.8f,1598,-343.6f,1576,5.48f,48);
            yield return Look("lincoln",-336.1f,1599,-319,1572,5.34f,43);
            yield return Look("main",-322.3f,1596.2f,-381,1581.41f,6.84f,44);
            yield return Look("east",-412.76f,1555,-389,1547,5.79f,42);
            yield return Look("pizza",-397.35f,1533.5f,-386,1532.45f,3.24f,58);
            yield return Look("north",-393.11f,1562,-389,1531,4.37f,56);
            yield return Look("works",-405.72f,1489.7f,-419,1505,5.68f,53);
            yield return Look("station",-406.1f,1475,-426,1474,5.93f,56);
            yield return Look("meeting",-406,1364,-379,1393,5.71f,50);
            yield return Look("coffee",-407.2f,1285,-429,1307,4.53f,50);
            yield return Look("toy",-402,1261,-391,1266,2.49f,53);
            yield return Look("bank",-394,1583,-421,1603,4.25f,54);
            yield return Look("merchants",-389,1655,-413,1649,5.46f,47);
            yield return Look("williams",-391,1622,-413,1633,5.68f,48);
            yield return Look("hastings",-405,1664,-413,1664.2f,2.34f,63);
            yield return Look("hunt",-396.71f,1684,-416.3f,1700,5.1f,50);
            yield return Look("bookshop",-399,1676.3f,-413,1676.6f,5.43f,49);
            yield return Look("post",-401.8f,1357.6f,-386,1359.6f,3.79f,44);
            yield return Look("common",-374,1640,-413,1646,6.73f,34);
            yield return Look("skyline",-417,1628,-364,1558,7.1f,45,31);
            yield return Drive("approach",-398.3f,1692,-398,1648);
            yield return Drive("pleasant",-401,1510,-398,1567);
            yield return Drive("bend",-398.26f,1560,-398,1590);
            yield return Drive("kellogg",-400.6f,1422,-396,1358);
            yield return Drive("cross",-379,1591,-411,1594);
            yield return Look("amity",-425.2f,1575.8f,-382,1573,5.69f,42);
            yield return Look("lanterns",-414.46f,1560.21f,-369,1599,6.21f,40);
            yield return Look("junction",-426.7f,1561.9f,-393,1588,2.46f,49,24.68f);
            yield return Look("canopy",-387.14f,1584.7f,-353,1580.2f,4.28f,55);
            yield return Look("cinema",-392,1597,-451,1649,6,45,39);
            yield return Look("roofs",-308.43f,1524,-346,1568,9.22f,48,36);
            yield return Look("bays",-470.3f,1454.7f,-430,1478,4,45,26);
            yield return Look("crossing",-408.6f,1606.1f,-383,1606.77f,3.42f,53);
            clearDay=false;LightingPreset();
            yield return Look("evening",-393,1602,-364,1578,6.27f,48);
            yield return Look("store",-391.58f,1541.24f,-389.5f,1533.1f,2.24f,61);
            yield return Look("dusk",-387.19f,1666.5f,-415,1640,5.78f,46);
            yield return Look("glow",-420.3f,1575.6f,-387,1582.11f,6.17f,47);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return Look("rain",-406,1604,-377,1576,6,42);
            yield return Drive("storm",-401,1491,-398,1574);
            Debug.Log("AMHERST district tour complete");
        }
    }
}
