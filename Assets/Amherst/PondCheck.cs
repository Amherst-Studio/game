using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        IEnumerator WalkBanks(){
            clearDay=true;LightingPreset();cleanFrame=true;
            int steps=0;
            float rise=0,total=0;
            Vector2 worst=Vector2.zero;
            float Floor()=>data.Height(player)+town.WalkLift(player);
            IEnumerator Go(Vector2 to){
                while(Vector2.Distance(player,to)>.09f){
                    var start=player;float y=Floor();
                    heading=WorldData.Heading(to-player);Walk(.05f,1,0);
                    float length=Vector2.Distance(start,player);
                    if(length<.13f||steps>13000)throw new System.InvalidOperationException(
                        $"Trail obstructed at {start} heading toward {to}, car at {parked}");
                    total+=length;
                    float dy=Mathf.Abs(Floor()-y);if(dy>rise){rise=dy;worst=start;}
                    if(++steps%20==0){town.Stream(player);Pose(1);yield return null;}
                }
            }
            IEnumerator StartAt(string query,int number){
                Jump(0);OpenMap();typing=true;foreach(char c in query)Listen(c);
                var f=waterside[number];
                Require(results.Count>0&&results[0].name==f.name,"search for "+query);
                FindStreet(results[0]);
                Debug.Log($"AMHERST route {f.name} {tripLength:F1}m to {previewPin.position}");
                Require(selection==PinId&&tripLength>1500&&tripLength<4700&&previewPin.area==f.street,"route to "+f.name);
                pin=previewPin;Jump(selection);
                Require(!town.Blocked(player,.95f)&&Vector2.Distance(player,f.lane)<3.4f,"pond road arrival "+f.name);
                yield return Settle(35);yield return Shot("arrive-"+number);
                ToggleCar();Require(walking,"cannot exit "+f.name);onFootView=true;gaze=pitch=0;
            }
            yield return StartAt("north beach",0);
            var car=player;
            Require(StreetName()=="North Beach"&&!AtBeach,"lot label or premature photo");
            var approach=new[]{new Vector2(-435.13f,-2990.22f),new Vector2(-432.51f,-2991.85f),
                new Vector2(-430.81f,-2991.14f),new Vector2(-428.44f,-2991.69f),new Vector2(-425,-2994.47f)};
            foreach(var p in approach)yield return Go(p);
            for(int i=1;i<town.trail.Length;i++){
                yield return Go(town.trail[i]);
                if(i==4)Require(AtBeach&&StreetName()=="North Beach","mapped North Beach");
                if(i==13)Require(StreetName()=="Jackson Trail","north shore trail label");
                if(i==4||i==13||i==23){
                    heading=WorldData.Heading(new Vector2(-255,-3006)-player);Pose(1);
                    yield return Settle(31);yield return Shot("walk-"+i);
                    if(i==4){
                        yield return StartCoroutine(Postcard());
                        Require(chapter==1&&(photos&2)!=0&&(visited&2)!=0,"North Beach journal credit");
                        Debug.Log("AMHERST North Beach postcard completed pond chapter");
                        cleanFrame=true;
                    }
                }
            }
            Debug.Log($"AMHERST one-way north and east walk {total:F2}m worst rise {rise:F3}m at {worst}");
            for(int j=town.trail.Length-2;j>=1;j--)yield return Go(town.trail[j]);
            for(int j=approach.Length-1;j>=0;j--)yield return Go(approach[j]);
            yield return Go(car);ToggleCar();Require(!walking,"north beach return");
            Debug.Log($"AMHERST walk from lot and back {total:F2}m worst rise {rise:F3}m at {worst}");
            yield return StartAt("fishing deck",1);
            var south=new[]{new Vector2(-172,-2845),new Vector2(-168,-2849),new Vector2(-167.8f,-2852f),
                new Vector2(-167.7f,-2859.8f),new Vector2(-171.1f,-2869.8f),new Vector2(-179.7f,-2882.9f),
                new Vector2(-173.7f,-2890f),new Vector2(-167.5f,-2894.3f),new Vector2(-165.7f,-2902.3f),
                new Vector2(-158.7f,-2908.4f)};
            foreach(var wp in south)yield return Go(wp);
            foreach(var wp in town.pointTrail)yield return Go(wp);
            yield return Go(new Vector2(-148.32f,-2933.82f));
            Require(Mathf.Abs(Floor()+27.11f)<.01f,"platform floor");
            Require(StreetName()=="Fishing deck","deck location label");
            Require(town.Blocked(new Vector2(-148.48f,-2935.71f),.24f),"north barrier");
            heading=0;Pose(1);yield return Settle(32);yield return Shot("from-deck");
            yield return Go(town.pointTrail[1]);
            for(int j=town.cutoff.Length-1;j>=0;j--)yield return Go(town.cutoff[j]);
            Debug.Log($"AMHERST pond walk complete {total:F2}m worst step {rise:F3}m at {worst} over {steps} updates");
            Require(rise<.144f,"review trail height");
        }
        IEnumerator BankTour(){
            clearDay=true;LightingPreset();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-pondDetail")>=0){
                yield return View("sign",-426,-2928,-421,-2936,1.65f,1.17f,54);
                yield return View("map",-426.27f,-2990.7f,-423.4f,-2991.52f,1.61f,1.36f,41);
                yield return View("timber",-375,-3020,-367,-3015);
                yield return View("picnic",-372,-3013,-381,-3012);
                yield return View("waymark",-378,-3018,-375.8f,-3022.84f);
                yield return View("tread",-302,-3125,-287,-3132);
                yield return View("boardwalk",-148,-2924,-148,-2935);
                yield return View("landing",-148.2f,-2933,-181,-3034,2.58f);
                yield return View("rail",-178,-2913,-185,-2922);
                yield return View("reed",-147,-2934,-156,-2958,2.24f,1,39);
                Debug.Log("AMHERST pond fittings complete");yield break;
            }
            IEnumerator View(string frame,float x,float z,float X,float Z,float eye=1.66f,float target=1.14f,float angle=58f){
                var p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(X,Z)-p));
                walking=onFootView=true;parked=data.stops[1].position;Pose(1);page=3;
                lens.transform.position=data.World(p,eye);
                lens.transform.LookAt(data.World(new Vector2(X,Z),target));lens.fieldOfView=angle;
                yield return Settle(34);yield return Shot(frame);page=0;
                Debug.Log($"AMHERST {frame} {p} h={data.Height(p):F2} blocked={town.Blocked(p,.24f)}");
            }
            yield return View("arrival",-433,-2918,-418,-2939,2.3f);
            yield return View("drive",-416,-2955,-431,-2989,2.1f);
            yield return View("lot",-424,-2978,-442,-2996,1.91f);
            yield return View("gate",-433,-2990,-403,-3005);
            yield return View("walk",-407,-3005.6f,-378,-3019);
            yield return View("clearing",-381,-3017.6f,-356,-3018);
            yield return View("sand",-371,-3023,-338,-3006);
            yield return View("rocks",-367.5f,-3015,-365,-3028,1.26f,.68f);
            yield return View("back",-367,-3011,-403,-3008);
            yield return View("return",-393,-3012,-434,-2990);
            yield return View("trail",-365,-3045,-351,-3065);
            yield return View("shore",-319,-3110,-270,-3101);
            yield return View("turn",-259,-3136.9f,-230,-3117,1.92f);
            yield return View("overlook",-301,-2894,-396,-3022,120,1,46);
            yield return View("across",-181,-2920,-369,-3018,1.67f,1,34);
            yield return View("point",-149,-2930,-163,-2960);
            yield return View("inlet",-180,-2921,-118,-2973,2);
            yield return View("delta",-197,-2905,-105,-2960,74,1,44);
            clearDay=false;LightingPreset();
            yield return View("gold",-372,-3019,-176,-2914);
            yield return View("dusk",-188,-2915,-291,-3079,1.32f);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return View("wet",-384,-3016,-337,-3015);
            yield return View("rain",-370,-3024,-327,-2973);
            Debug.Log("AMHERST pond banks complete");
        }
    }
}
