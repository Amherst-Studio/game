using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Read-only during the Village Park replay. The streamed footprints
        // and the two fixed shells include the mirrors even on the inactive car.
        void ParkVehicleCheck(){
            const int id=574;
            var road=data.roads[id];
            Require(road.name=="497 East Pleasant Street","Village Park route identity");
            var tile=town.Tile(new Vector2(104,-507));
            Require(tile!=null,"Village Park parking tile not attached");
            var cars=tile.houses.FindAll(b=>b.center.x>=88&&b.center.x<=130&&b.center.y>=-511&&b.center.y<=-503);
            Require(cars.Count==6,"Village Park six parked footprints");
            foreach(var b in cars){
                Require(b.poly.Length==0&&b.half.x>.93f&&b.half.x<=1.001f&&b.half.y>2.3f&&b.half.y<=2.54f&&
                    b.sin>.99f&&b.cos<-.09f&&b.cos>-.13f,"Village Park parked pose "+b.center);
            }
            Bounds Shell(Transform body){
                // The wheel and steering pivots are animated. Measure the fixed
                // exterior at rest in the common local frame of the two cars.
                var box=new Bounds(Vector3.zero,Vector3.zero);
                foreach(var part in body.GetComponentsInChildren<MeshFilter>(true)){
                    if(part.transform.parent!=body)continue;
                    var bounds=part.sharedMesh.bounds;
                    for(int i=0;i<8;i++){
                        var p=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,
                            (i&4)==0?bounds.min.z:bounds.max.z);
                        box.Encapsulate(body.InverseTransformPoint(part.transform.TransformPoint(p)));
                    }
                }
                Require(box.size.x>2&&box.size.z>4,"Village Park shell "+body.name);
                return box;
            }
            var shell=chassis.GetComponent<BoxCollider>();
            var boxes=new[]{Shell(concept),Shell(coupe),new Bounds(shell.center,shell.size)};
            // Separating axes in map coordinates. Bound every parked shell
            // by the widest mirror and longest overhang of the town's cars.
            float Gap(Vector2 p,float angle,Bounds box,WorldData.Footprint parkedCar,bool collision){
                Vector2 f=WorldData.Direction(angle),r=new Vector2(-f.y,f.x);
                var u=new Vector2(parkedCar.cos,parkedCar.sin);
                var v=new Vector2(parkedCar.sin,-parkedCar.cos);
                var delta=parkedCar.center-p-r*box.center.x-f*box.center.z;
                var span=collision?parkedCar.half:new Vector2(1.178f,2.53f)*parkedCar.half.x;
                float Axis(Vector2 a)=>Mathf.Abs(Vector2.Dot(delta,a))
                    -Mathf.Abs(Vector2.Dot(r,a))*box.extents.x-Mathf.Abs(Vector2.Dot(f,a))*box.extents.z
                    -Mathf.Abs(Vector2.Dot(u,a))*span.x-Mathf.Abs(Vector2.Dot(v,a))*span.y;
                return Mathf.Max(Mathf.Max(Axis(r),Axis(f)),Mathf.Max(Axis(u),Axis(v)));
            }
            var points=road.points;
            var west=Vector2.Lerp(points[1],points[2],.45f);
            var east=Vector2.Lerp(points[3],points[4],.52f);
            for(int way=0;way<2;way++){
                bool inbound=way==0;
                var tangent=inbound?points[2]-points[1]:points[3]-points[4];
                var start=data.LanePoint(id,inbound?west:east,tangent.normalized);
                var destination=data.Pin(inbound?east:west,"Village Park clearance test");
                var path=new GuidedPath(start,data.Route(start,destination));
                int samples=0;
                var min=new[]{float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity};
                var prev=start;
                for(int i=0;i<path.points.Count;i++){
                    Vector2 end=path.points[i];
                    float length=Vector2.Distance(prev,end);
                    int steps=Mathf.CeilToInt(length/.04f);
                    for(int j=0;j<steps;j++){
                        float t=(float)j/steps;
                        var p=Vector2.Lerp(prev,end,t);
                        if(p.x<84||p.x>132)continue;
                        float yawHere=path.Yaw(i,length*(1-t));
                        Require(Mathf.Abs(p.y-(-528.4f+(p.x+46.5f)*18.1f/161.6f))<2.5f,"Village Park route diverted");
                        foreach(var b in cars){
                            if(Mathf.Abs(b.center.x-p.x)>8)continue;
                            for(int n=0;n<boxes.Length;n++)min[n]=Mathf.Min(min[n],Gap(p,yawHere,boxes[n],b,n==2));
                        }
                        samples++;
                    }
                    prev=end;
                }
                Require(samples>1180&&min[0]>.025f&&min[1]>.025f&&min[2]>.20f&&min[2]<10,"Village Park guided clearance");
                Debug.Log($"AMHERST Village Park route {(inbound?"east":"west")} {samples} samples GT {min[0]:F3} m coupe {min[1]:F3} m active chassis {min[2]:F3} m");
            }
        }
    }
}
