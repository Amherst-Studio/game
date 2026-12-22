using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Survey cameras are fixed across revisions. Heights are in the
        // game's elevation frame (95 m below the USGS vertical datum).
        IEnumerator CommonViews(){
            clearDay=true;LightingPreset();cleanFrame=true;
            IEnumerator Look(string title,float x,float z,float y,float tx,float tz,float ty,float field=58){
                Vector2 p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(tx,tz)-p));
                walking=onFootView=true;parked=new Vector2(-328.23f,1668.64f);
                Pose(1);
                lens.transform.position=new Vector3(x,y,-z);
                lens.transform.LookAt(new Vector3(tx,ty,-tz));
                lens.fieldOfView=field;
                yield return Settle(27);yield return Shot(title);
            }
            IEnumerator DriveView(string title,float x,float z,float tx,float tz,float tilt){
                var p=new Vector2(x,z);
                Place(p,WorldData.Heading(new Vector2(tx,tz)-p));pitch=tilt;Pose(1);
                yield return Settle(32);yield return Shot(title);
            }
            foreach(string name in new[]{"clock tower","town hall","North Common"}){
                OpenMap();typing=true;foreach(char c in name)Listen(c);
                Require(results.Count>0&&results[0].name==HallName,"search "+name);
                FindStreet(results[0]);page=0;
                Require(selection==PinId&&tripLength>2700&&tripLength<6000,"Town Hall route");
            }
            Debug.Log($"AMHERST Town Hall preview {tripLength:F0}m");
            pin=previewPin;Jump(selection);yield return Settle(50);
            Require(street.name=="Boltwood Avenue"&&WorldData.Direction(heading).y>.9f,"Boltwood jump");
            yield return Shot("jump");
            Place(new Vector2(-353.95f,1636.33f),0);walking=onFootView=true;
            parked=new Vector2(-327.81f,1658.29f);yield return Settle(24);
            float distance=0,largest=0;
            float Level()=>data.Height(player)+town.WalkLift(player);
            int steps=0;
            foreach(Vector2 point in new Vector2[]{new(-349.4f,1628.3f),new(-344.5f,1624.5f),new(-338.1f,1622.1f),
                 new(-335.21f,1615),new(-333.1f,1609.22f),new(-324.7f,1609.22f),new(-321.58f,1610.08f),new(-316.53f,1609.86f)}){
                while(Vector2.Distance(player,point)>.085f){
                    float y=Level();Vector2 start=player;
                    heading=WorldData.Heading(point-player);Walk(.025f,1,0);
                    float ds=Vector2.Distance(start,player);
                    Require(ds>.064f&&++steps<1400,"town walk blocked at "+start);
                    largest=Mathf.Max(largest,Mathf.Abs(Level()-y));distance+=ds;
                }
            }
            Debug.Log($"AMHERST walked Common to Town Hall {distance:F1}m over {steps} steps, maximum change {largest:F3}m, landed at {Level():F3}m");
            Require(largest<.245f&&Mathf.Abs(Level()-2.02f)<.01f,"entrance steps");
            heading=Mathf.PI*1.5f;Pose(1);yield return Settle(25);yield return Shot("landing");
            yield return Look("west",-358.1f,1616.3f,3.17f,-315,1615.3f,13.4f,42);
            yield return Look("plaza",-340,1621.8f,1.87f,-316,1609.75f,10,66);
            yield return Look("steps",-326.27f,1608.9f,1.84f,-315.1f,1608.62f,2.82f,50);
            yield return Look("clock",-343.48f,1595.2f,2.65f,-315.7f,1602.5f,19,35);
            yield return Look("main",-338.6f,1581.1f,2.39f,-312,1602,10.5f,57);
            yield return Look("lawn",-382,1616,4.31f,-312,1616,9.8f,39);
            yield return Look("south",-337,1659.8f,1.58f,-311,1616,9.4f,42);
            yield return Look("east",-276,1589.3f,.72f,-306,1615,10,55);
            yield return Look("terrace",-337.41f,1613.46f,1.93f,-360,1617,2.06f,60);
            yield return Look("tables",-358.5f,1636,2.8f,-365,1651,1.89f,63);
            yield return Look("garden",-377,1653.4f,3.4f,-328,1617,9,45);
            yield return Look("spring",-330.33f,1670.8f,.02f,-329,1617,5,50);
            yield return Look("roof",-348,1572,39,-306,1616,12,46);
            yield return Look("plan",-351,1634,120,-351,1634.01f,0,56);
            yield return DriveView("amity",-429.4f,1576.28f,-389,1576,-1.35f);
            yield return DriveView("turn",-361,1595.01f,-320,1590.9f,-1.1f);
            yield return DriveView("boltwood",-329.93f,1598.42f,-328.1f,1628,-1.08f);
            yield return DriveView("parking",-327.99f,1644.4f,-326,1680,-.28f);
            clearDay=false;LightingPreset();
            yield return Look("hour",-357,1617.27f,3.18f,-315,1613.8f,12,43);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return Look("rain",-340,1621.8f,1.87f,-316,1609.75f,10,66);
            yield return DriveView("storm",-362,1595,-322,1591,-1);
            Debug.Log("AMHERST North Common tour complete");
        }
    }
}
