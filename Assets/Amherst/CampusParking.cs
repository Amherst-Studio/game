using UnityEngine;
using System.Collections;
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
        IEnumerator CheckParking(){
            Require(testing&&auditTarget!=null,"parking check isolation");
            mute=true;clearDay=true;LightingPreset();
            foreach(var lot in ParkingStops){
                OpenMap();typing=true;foreach(char ch in lot.name)Listen(ch);
                Require(results.Count>0&&results[0].name==lot.name,"parking search "+lot.name);
                FindStreet(results[0]);pin=previewPin;
                Require(selection==PinId&&tripLength>120&&preview.Count>1&&
                    Vector2.Distance(preview[preview.Count-1],lot.at)<5,"route to "+lot.name+" "+tripLength);
                if(lot.name==SpringLot){yield return Settle(8);yield return Shot("spring-map");}
                Jump(PinId);yield return Settle(32);
                Require(Vector2.Distance(player,lot.at)<4&&!town.Blocked(player,1f)&&
                    Vector2.Dot(WorldData.Direction(heading),lot.axis)>.85f,"landing "+lot.name);
                Debug.Log($"AMHERST parking search {lot.name} landed on {street.name} at {player}");
                yield return Shot(lot.name==SpringLot?"spring":lot.name.Replace(" ","-"));
                if(lot.name=="UMass Lot 22"){
                    int tests=0;
                    for(int j=0;j<=320;j++){
                        var q=new Vector2(-1418,1024.21f)+new Vector2(-1,-.03698f)*(j*.25f);
                        for(int side=-1;side<=1;side++){
                            var v=q+new Vector2(0,side*1.12f);
                            Require(!town.Blocked(v,.12f),"covered aisle "+v);
                            tests++;
                        }
                    }
                    Debug.Log($"AMHERST covered aisle {tests} samples");
                    var at=new Vector2(-1459,1022.68f);
                    var head=data.World(at,1.74f);
                    var cap=data.shelter.CameraHeight(at,head.y+5);
                    Require(cap>head.y+.71f&&cap<head.y+4,"roof clearance");
                    data.shelter.Near(head);
                    Require(data.shelter.Dry(head)&&!data.shelter.Dry(head+Vector3.up*6),"rain bounds");
                    Place(at,WorldData.Heading(new Vector2(-1,-.037f)));pitch=2.1f;Pose(1);
                    yield return Settle(14);yield return Shot("under");
                    ChangeWeather(2);while(rain<1)yield return null;
                    yield return Settle(24);yield return Shot("under-rain");
                    ChangeWeather(0);while(rain>0)yield return null;
                }
            }
            Debug.Log("AMHERST parking destinations passed");
        }
    }
}
