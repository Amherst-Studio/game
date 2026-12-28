using System;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // Everything about a friend's car that depends on its shape, in one place. The model's own data sheet
    // (StreamingAssets/Amherst/cars/<name>.json, read by Model14.Fill) then fills in what it knows.
    // StreamingAssets/Amherst/<name>.car.json can change any field; one left out keeps the
    // value written here. Metres, car space: x right, y up from the road, z ahead of the middle.
    [Serializable] public sealed class Body14
    {
        public string name="";
        public int shape;                       // the traffic body nearest to it (Neighborhood.StreetFleet)
        public float length=4.9f,width=1.95f,height=1.75f;
        public float wheelbase=2.95f,track=1.7f,wheelRadius=.39f;
        // Hips on the cushion, and the lens where a passenger's eyes are.
        public Vector3 driverSeat,frontSeat,rearSeat,frontEye,rearEye;
        public Vector3 wheel;                   // middle of the steering wheel
        public float wheelSize=.185f,wheelTilt=22;
        public float roof18;                     // height of the lining over the driver, 0: not known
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
            // The shape is the town's own white sedan, which was made from this model: the same size, for collisions and sounds.
            Fill(new Body14{name="acura",shape=Cars18.WhiteSedan,length=4.89f,width=1.795f,height=1.365f,wheelbase=2.745f,track=1.555f,wheelRadius=.3234f,
                driverSeat=new Vector3(-.37f,.50f,-.205f),frontSeat=new Vector3(.37f,.50f,-.205f),rearSeat=new Vector3(.36f,.53f,-1.055f),
                frontEye=new Vector3(.37f,1.13f,-.185f),rearEye=new Vector3(.36f,1.16f,-1.035f),driverSize=1,roof18=1.27f,
                wheel=new Vector3(-.37f,.80f,.30f),frontDoor=new Vector3(1.5f,0,.02f),rearDoor=new Vector3(1.5f,0,-.98f),
                turnFront=new Vector3(.80f,.627f,2.04f),turnRear=new Vector3(.66f,.878f,-2.41f)})};
        static Body14 Fill(Body14 b){
            try{
                var path=Path.Combine(Application.streamingAssetsPath,"Amherst",b.name+".car.json");
                if(File.Exists(path))JsonUtility.FromJsonOverwrite(File.ReadAllText(path),b);
            }catch(Exception e){Debug.LogWarning("AMHERST phone14: "+b.name+".car.json not used, "+e.Message);}
            return b;
        }
        public static Body14 Named(string name){
            foreach(var b in Table)if(string.Equals(b.name,name,StringComparison.OrdinalIgnoreCase))return b;
            return null;
        }
        public static string Names{get{var all="";foreach(var b in Table)all+=(all==""?"":", ")+"\""+b.name+"\"";return all;}}
    }
}
