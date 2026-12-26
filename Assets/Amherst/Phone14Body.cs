using System;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // Everything about a friend's car that depends on its shape, in one place. The two stand-ins
    // are bodies of the town's own traffic. When the real model arrives, its metadata fills the same
    // names: put StreamingAssets/Amherst/<name>.car.json beside the model, any field left out keeps the
    // value written here. Metres, car space: x right, y up from the road, z ahead of the middle.
    [Serializable] public sealed class Body14
    {
        public string name="";
        public int shape;                       // traffic body that stands in (Neighborhood.StreetFleet)
        public float length=4.9f,width=1.95f,height=1.75f;
        public float wheelbase=2.95f,track=1.7f,wheelRadius=.39f;
        // Hips on the cushion, and the lens where a passenger's eyes are.
        public Vector3 driverSeat,frontSeat,rearSeat,frontEye,rearEye;
        public Vector3 wheel;                   // middle of the steering wheel
        public float wheelSize=.185f,wheelTilt=22;
        public float roof18;                     // height of the lining in a stand-in, 0: not known
        public float driverSize=.93f;           // the figure at the wheel, so that the head clears the roof
        // Beside the car, where one stands to open the door, on the kerb side.
        public Vector3 frontDoor,rearDoor;
        public float reach=2.6f;                // how near a door must be for F
        public Vector3 turnFront,turnRear;      // indicators, right side; mirrored for the left
        public float kerb=.34f;                 // gap between the body and the kerb when parked
        public float cruise=1,comfort=1.9f;     // share of the limit it is driven at; braking for a stop, m/s2

        static Body14[] table;
        static Body14[] Table=>table??=new[]{
            Fill(new Body14{name="highlander",shape=5,length=4.96f,width=1.96f,height=1.85f,wheelbase=2.97f,track=1.7f,wheelRadius=.39f,
                driverSeat=new Vector3(-.38f,.90f,-.17f),frontSeat=new Vector3(.38f,.88f,-.17f),rearSeat=new Vector3(.36f,.88f,-1.02f),
                frontEye=new Vector3(.37f,1.46f,-.22f),rearEye=new Vector3(.10f,1.50f,-1.02f),
                wheel=new Vector3(-.38f,.93f,.40f),frontDoor=new Vector3(1.55f,0,.1f),rearDoor=new Vector3(1.55f,0,-.85f),
                turnFront=new Vector3(.86f,.85f,2.2f),turnRear=new Vector3(.89f,.93f,-2.36f)}),
            Fill(new Body14{name="acura",shape=Cars18.WhiteSedan,length=5.01f,width=1.89f,height=1.5f,wheelbase=2.98f,track=1.6f,wheelRadius=.345f,
                driverSeat=new Vector3(-.36f,.65f,-.17f),frontSeat=new Vector3(.36f,.65f,-.17f),rearSeat=new Vector3(.34f,.65f,-.97f),
                frontEye=new Vector3(.35f,1.17f,-.24f),rearEye=new Vector3(.06f,1.17f,-.98f),driverSize=.85f,
                wheel=new Vector3(-.36f,.80f,.41f),frontDoor=new Vector3(1.5f,0,.1f),rearDoor=new Vector3(1.5f,0,-.85f),
                turnFront=new Vector3(.81f,.66f,2.24f),turnRear=new Vector3(.80f,.84f,-2.34f)})};
        static Body14 Fill(Body14 b){
            try{
                var path=Path.Combine(Application.streamingAssetsPath,"Amherst",b.name+".car.json");
                if(File.Exists(path))JsonUtility.FromJsonOverwrite(File.ReadAllText(path),b);
                else if(Model14.Off||!File.Exists(Path.Combine(Application.streamingAssetsPath,"Amherst/cars",b.name+".bin")))StandIn18(b);
            }catch(Exception e){Debug.LogWarning("AMHERST phone14: "+b.name+".car.json not used, "+e.Message);}
            return b;
        }
        // No model of its own yet: the measures of the street body that stands in.
        static void StandIn18(Body14 b){
            var c=Cars18.Body(b.shape);var up=new Vector3(0,.13f,-.04f);
            b.length=c.length*2;b.width=c.width*2;b.height=c.height;b.wheelbase=c.front-c.back;b.track=c.track*2;b.wheelRadius=c.radius;
            b.driverSeat=c.Seat+up;b.frontSeat=Cars18.V(c.passenger)+up;b.rearSeat=b.frontSeat+new Vector3(-.02f,0,-.82f);
            b.frontEye=new Vector3(b.frontSeat.x,c.roofInside-.14f,b.frontSeat.z-.05f);b.rearEye=new Vector3(.08f,c.roofInside-.15f,b.rearSeat.z);
            b.wheel=c.Wheel;b.wheelSize=c.wheelSize;b.roof18=c.roofInside;
            b.frontDoor=new Vector3(-c.Stand.x,0,c.Stand.z);b.rearDoor=b.frontDoor+new Vector3(0,0,-.95f);
            b.turnFront=Cars18.V(c.head);b.turnRear=Cars18.V(c.tail);
        }
        public static Body14 Named(string name){
            foreach(var b in Table)if(string.Equals(b.name,name,StringComparison.OrdinalIgnoreCase))return b;
            return null;
        }
        public static string Names{get{var all="";foreach(var b in Table)all+=(all==""?"":", ")+"\""+b.name+"\"";return all;}}
    }
}
