using UnityEngine;
namespace Amherst {
    public sealed partial class Homecoming {
        const string SpringLot="Spring Street lot";
        sealed class LotEntry {
            public readonly string name,area,note;
            public readonly Vector2 at,axis;
            public LotEntry(string name,string area,string note,float x,float z,float dx,float dz){
                this.name=name;this.area=area;this.note=note;
                at=new Vector2(x,z);axis=new Vector2(dx,dz).normalized;
            }
        }
        static readonly LotEntry[] ParkingStops={
            new LotEntry(SpringLot,"North Common","You’re between the two commons. Walk north through the trees to the plaza and the clock tower.",-364,1688.8f,-1,-.012f),
            new LotEntry("UMass Lot 22","University Drive","Go straight across the service lane for the long, covered aisle. The stadium is to the south.",-1406.4f,1019.9f,-1,.12f),
            new LotEntry("UMass Lot 25","Commonwealth Avenue","Look right for the banks of solar panels along the west side of the avenue.",-1526.2f,-212.95f,.31f,1),
            new LotEntry("UMass Lot 34","Massachusetts Avenue","Look right for the three blue roofs beside the visitor parking area.",-844.92f,514.25f,1,-.31f),
            new LotEntry("UMass Lot 44","North campus","Follow the lane north between the two banks of solar panels.",-808.61f,-941,-.01f,-1),
            new LotEntry("UMass Lot 49","Orchard Hill Drive","The solar roofs are ahead on the left. Follow the drive toward the hill.",-424.37f,-258.81f,.87f,-1)
        };
        LotEntry ParkingStop(string name){
            foreach(var lot in ParkingStops)if(name==lot.name)return lot;
            return null;
        }
    }
}
