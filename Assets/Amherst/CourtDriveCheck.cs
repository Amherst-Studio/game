using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Offscreen regression, after the court arrival has settled. Sample
        // actual map pins, A* lane controls and rounded GuidedPath headings
        // in both directions without switching cars or moving the player.
        void CourtDriveCheck(){
            const int id=3438;
            var road=data.roads[id];
            var pts=road.points;
            var bend=new Vector2(134.4f,-470.7f);
            var cell=town.Tile(bend);
            Require(testing&&cell!=null&&road.type==0&&pts.Length==8&&Vector2.Distance(pts[6],bend)<.005f,
                "Court 3438 road or tile");
            WorldData.Footprint Obstacle(float x,float z,float w,float d,float yaw){
                var at=new Vector2(x,z);
                var matches=cell.houses.FindAll(h=>(h.center-at).sqrMagnitude<.00001f);
                Require(matches.Count==1,"Court 3438 missing or duplicate obstacle "+at);
                var box=matches[0];
                Require(box.poly.Length==0&&Vector2.Distance(2*box.half,new Vector2(w,d))<.002f&&
                    Mathf.Abs(box.sin-Mathf.Sin(yaw))<.001f&&Mathf.Abs(box.cos-Mathf.Cos(yaw))<.001f,
                    "Court 3438 obstacle extent "+at);
                return box;
            }
            var wall=Obstacle(133.81185f,-472.5952f,13.627206f,.292f,-1.2157326f);
            var lamp=Obstacle(128.6452f,-461.0235f,.254f,.254f,0);
            Bounds Body(Transform root){
                var bounds=new Bounds(Vector3.zero,Vector3.zero);
                foreach(var part in root.GetComponentsInChildren<MeshFilter>(true)){
                    if(part.transform.parent!=root)continue;
                    var box=part.sharedMesh.bounds;
                    for(int j=0;j<8;j++){
                        var p=new Vector3((j&1)==0?box.min.x:box.max.x,(j&2)==0?box.min.y:box.max.y,
                            (j&4)==0?box.min.z:box.max.z);
                        bounds.Encapsulate(root.InverseTransformPoint(part.transform.TransformPoint(p)));
                    }
                }
                Require(bounds.size.x>2&&bounds.size.z>4,"Court 3438 body "+root.name);
                return bounds;
            }
            int supported=0,loose=0;
            for(int ix=0;ix<6;ix++)for(int iz=0;iz<12;iz++){
                var p=new Vector2(134.75f+ix*.5f,-472.25f+iz*.5f);
                var c=cell.At(p);
                if(c.a==2||!(c.g>c.b*1.35f||c.r>c.b*1.46f))continue;
                if(LooseGround(p,c))loose++;else supported++;
            }
            Require(supported>=7&&loose>=30,"Court 3438 traction "+supported+"/"+loose);
            Debug.Log($"AMHERST Court 3438 terrain corrected={supported} verge={loose}");
            var gt=Body(concept);var touringBody=Body(coupe);
            var shell=chassis.GetComponent<BoxCollider>();
            // The widest GT front wheel in Roadster.bytes reaches 1.27141 m
            // from centre. Extend this envelope over the full body length.
            var wheels=gt;
            wheels.Encapsulate(new Vector3(-1.272f,0,0));wheels.Encapsulate(new Vector3(1.272f,0,0));
            var boxes=new[]{gt,touringBody,wheels,new Bounds(shell.center,shell.size)};
            float Gap(Vector2 p,float angle,Bounds body,WorldData.Footprint obstacle){
                var forward=WorldData.Direction(angle);var right=new Vector2(-forward.y,forward.x);
                var u=new Vector2(obstacle.cos,obstacle.sin);var v=new Vector2(-u.y,u.x);
                var d=obstacle.center-p-right*body.center.x-forward*body.center.z;
                float Axis(Vector2 a)=>Mathf.Abs(Vector2.Dot(d,a))
                    -Mathf.Abs(Vector2.Dot(a,right))*body.extents.x-Mathf.Abs(Vector2.Dot(a,forward))*body.extents.z
                    -Mathf.Abs(Vector2.Dot(a,u))*obstacle.half.x-Mathf.Abs(Vector2.Dot(a,v))*obstacle.half.y;
                return Mathf.Max(Mathf.Max(Axis(forward),Axis(right)),Mathf.Max(Axis(u),Axis(v)));
            }
            var start=Vector2.Lerp(pts[2],pts[3],.3f);
            var end=Vector2.Lerp(pts[6],pts[7],.895f);
            var close=Vector2.Lerp(pts[6],pts[7],.25f);
            for(int way=0;way<3;way++){
                var origin=way==1?end:start;var target=way==0?end:way==1?start:close;
                var expected=way==1?target:data.LanePoint(id,target,(pts[7]-pts[6]).normalized);
                var pin=data.Pin(target,"Court 3438 clearance");
                var path=data.Route(origin,pin);
                float shift=float.PositiveInfinity;
                foreach(var q in path)shift=Mathf.Min(shift,Vector2.Distance(q,bend));
                Require(shift<=.651f&&Vector2.Distance(target,pin.position)<.01f,"Court 3438 altered route");
                var guide=new GuidedPath(origin,path);
                var min=new[]{99f,99f,99f,99f};
                float lightGap=99;
                var prev=origin;
                int samples=0;
                for(int i=0;i<guide.points.Count;i++){
                    var to=guide.points[i];
                    float distance=Vector2.Distance(prev,to);
                    int n=Mathf.CeilToInt(distance/.02f);
                    for(int j=1;j<=n;j++){
                        float t=(float)j/n;
                        var p=Vector2.Lerp(prev,to,t);
                        if(p.y< -480)continue;
                        float yaw=guide.Yaw(i,distance*(1-t));
                        for(int k=0;k<boxes.Length;k++){
                            min[k]=Mathf.Min(min[k],Gap(p,yaw,boxes[k],wall));
                            lightGap=Mathf.Min(lightGap,Gap(p,yaw,boxes[k],lamp));
                        }
                        samples++;
                    }
                    prev=to;
                }
                Debug.Log($"AMHERST Court 3438 {(way==0?"in":way==1?"out":"pin")} samples={samples} shift={shift:F4} wall GT={min[0]:F4} coupe={min[1]:F4} wheels={min[2]:F4} chassis={min[3]:F4} lamp={lightGap:F4} endError={Vector2.Distance(prev,expected):F5}");
                Require((way==2?samples>675:samples>1200)&&Vector2.Distance(prev,expected)<.01f&&
                    min[0]>.22f&&min[1]>.22f&&min[2]>.12f&&min[3]>.35f&&min[3]<2&&
                    lightGap>.55f&&(way==2||lightGap<1.5f),"Court 3438 vehicle clearance");
                if(way==2){
                    Require(Vector2.Distance(prev,target)>.47f,"Court bend destination offset");
                    var direct=data.Route(data.LanePoint(id,end,(pts[6]-pts[7]).normalized),pin);
                    Require(direct.Count==1&&Vector2.Distance(direct[0],expected)<.002f,
                        "Court same-leg custom pin");
                }
            }
        }
    }
}
