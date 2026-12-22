using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Run only after FrontView has settled each east-court.csv shot.
        void EastCourtCheck(string view){
            bool ground=view=="east-drive"||view=="east-fork"||view=="east-entry"||view=="east-doors"||
                view=="east-south"||view=="east-rear"||view=="east-bank";
            if(!ground&&view!="east-near"&&view!="east-far"&&view!="east-return")return;
            Require(testing&&walking&&town.Queued==0,"East court requires settled walking view");
            Vector2 P(float x,float z)=>new Vector2(x,z);
            if(ground){
                var camera=lens.transform.position;
                Require(!town.InBuilding(P(camera.x,-camera.z)),"East court occupied lens "+view);
                if(view!="east-doors")return;
            }
            var wall=town.EastCourtVisibility(view,WorldData.Cell(player),Require);
            if(view!="east-doors")return;
            // TOA09 STRUCTURES 3528. The west wing lies in the next cell.
            // Check all 26 edges and the actual cached camera bounds there.
            Vector2[] ring={
                P(150.02267f,-475.34686f),P(157.71828f,-474.15453f),P(157.31489f,-471.55157f),
                P(158.44175f,-471.37702f),P(157.71962f,-466.71659f),P(156.59276f,-466.89114f),
                P(156.19569f,-464.32846f),P(152.46418f,-464.90655f),P(152.09462f,-462.52143f),
                P(153.23971f,-462.34410f),P(152.51005f,-457.63548f),P(151.36505f,-457.81291f),
                P(150.60242f,-452.89126f),P(151.74751f,-452.71393f),P(151.01841f,-448.00841f),
                P(149.87332f,-448.18575f),P(149.48257f,-445.66385f),P(141.75091f,-446.86174f),
                P(142.49199f,-451.64431f),P(142.10428f,-451.70442f),P(143.62712f,-461.53299f),
                P(144.01493f,-461.47289f),P(144.76363f,-466.30476f),P(148.01914f,-465.80043f),
                P(148.76488f,-470.61256f),P(149.27685f,-470.53323f)
            };
            Require(wall!=null&&wall.radiusAware&&wall.poly.Length==ring.Length,"East court radius footprint");
            for(int i=0;i<ring.Length;i++){
                var a=ring[i];var b=ring[(i+1)%ring.Length];
                var mid=.5f*(a+b);var outside=P(b.y-a.y,a.x-b.x).normalized;
                Require(Vector2.Distance(wall.poly[i],a)<.002f&&
                    wall.Contains(mid-.01f*outside,0)&&!wall.Contains(mid+.01f*outside,0)&&
                    town.InBuilding(mid-.01f*outside),"East court wall edge "+i);
            }
            const float radius=.24f,landing=13.417f;
            int probes=0,impacts=0,guards=0,cameras=0,eastward=0,westward=0;
            var east=P(Mathf.Cos(.153719185f),Mathf.Sin(.153719185f));
            var tangent=P(-east.y,east.x);
            // Exercise the same clearance cast as third-person Pose without
            // mutating the animation, camera or vehicle in a FrontView.
            void Follow(Vector2 back){
                float range=town.CameraRange(player,back,3.12f);
                var cam=player+back*range;
                if(!(range>=0&&range<=3.12f)||town.InBuilding(cam))
                    Require(false,$"East court camera {player:F4} back {back:F4} range {range:F4} lens {cam:F4}");
                cameras++;
            }
            // Synchronous. Restore all gait and transform state below.
            void Step(Vector2 target,bool stop=false){
                var before=player;
                heading=WorldData.Heading(target-before);
                Walk(Vector2.Distance(target,before)/1.63f,1,0);
                if(Vector2.Distance(player,stop?before:target)>=.0003f)
                    Require(false,$"East court walk to {target:F4} reached {player:F4}, stop={stop}");
                if(before.x<144&&player.x>=144)eastward++;
                if(before.x>=144&&player.x<144)westward++;
            }
            void Trace(int id,Vector2 outer,Vector2 bend,Vector2 door,int stairs,bool rear=false){
                var normal=rear?-east:east;
                var exit=(bend-door)/Vector2.Dot(bend-door,normal);
                Vector2 Gap(float d)=>door+d*exit;
                float peak=0,prior=0;
                int rises=0,drops=0,tests=0;
                void Probe(){
                    var p=player;
                    float lift=town.WalkLift(p),top=data.Height(p)+lift;
                    if(town.Tile(p)==null||!float.IsFinite(top)||lift<0||(!rear&&lift<.009f))
                        Require(false,$"East court {id} unsupported {p:F4} lift {lift:F5}");
                    if(!rear&&(tests==0||Vector2.Distance(p,bend)<.001f))
                        Require(Mathf.Abs(lift-.014f)<.002f,$"East court {id} public tie {lift:F5}");
                    if(tests>0){
                        peak=Mathf.Max(peak,Mathf.Abs(top-prior));
                        if(top-prior>.055f)rises++;
                        if(prior-top>.055f)drops++;
                    }
                    prior=top;tests++;probes++;
                }
                void Segment(Vector2 target){
                    var start=player;
                    var back=(start-target).normalized;
                    int n=Mathf.CeilToInt(Vector2.Distance(start,target)/.035f);
                    for(int j=1;j<=n;j++){
                        Step(Vector2.Lerp(start,target,(float)j/n));
                        Probe();
                        if(j==1||j==n||j%6==0)Follow(back);
                    }
                }
                player=outer;
                Require(!town.Blocked(player,radius)&&!InParkedCar(player),"East court approach "+id);
                Probe();Segment(bend);Segment(Gap(.245f));
                float floorY=prior;
                Require(rises==stairs&&drops==0&&Mathf.Abs(floorY-landing)<.002f,
                    $"East court {id} steps {rises}/{stairs} drops {drops} floor {floorY:F5}");
                var inside=Gap(-.02f);
                Require(!wall.Contains(player,radius)&&!town.InBuilding(player)&&wall.Contains(inside,0)&&
                    town.Blocked(inside,0)&&town.InBuilding(inside),"East court wall "+id);
                Require(!wall.Contains(Gap(.235f),0)&&wall.Contains(Gap(.235f),radius)&&
                    town.Blocked(Gap(.235f),radius),"East court player radius "+id);
                Step(Gap(.235f),true);impacts++;
                Follow(-normal); // turn away while still touching the door
                Segment(bend);Segment(outer);
                Require(rises==stairs&&drops==stairs&&peak<.185f,
                    $"East court {id} steps {rises}/{drops}, max {peak:F5}");
                Debug.Log($"AMHERST Court 3528 {(rear?"deck":"walk")} {id} steps={rises}/{drops} probes={tests} peak={peak:F4} landing={floorY:F4}");
            }
            void Deck(int id,Vector2 outer,Vector2 door,int n){
                var approach=outer-east*(.275f*(n-1)+.18f);
                var middle=.5f*(outer+door);
                Require(Mathf.Abs(data.Height(middle)+town.WalkLift(middle)-landing)<.002f,
                    "East court deck surface "+id);
                // Sample each of the six distinct solid runs away from its
                // neighbours. The open centre is traversed in both directions.
                foreach(float sign in new[]{-1f,1f}){
                    var side=tangent*sign;
                    foreach(var p in new[]{outer+east*.039f+side*.92f,middle+side*1.3141f,
                        outer-east*.275f*((n-1)*.5f)+side*.58f}){
                        Require(town.Blocked(p,.015f)&&town.InBuilding(p),"East court missing rail "+id+" at "+p);
                        guards++;
                    }
                }
                Trace(id,approach,outer,door,n,true);
            }
            void Common(){
                // 3771, 3772, 3773, 2801. Last point is on 3438, where
                // pavement and terrain must meet without another step.
                Vector2[] line={P(155.31381f,-438.81165f),P(156.73941f,-447.91043f),
                    P(156.87631f,-448.81392f),P(158.33666f,-458.44832f),P(159.21107f,-464.21745f),
                    P(159.98527f,-469.27806f),P(161.20843f,-477.27344f)};
                player=line[0];float lift=town.WalkLift(player),y=data.Height(player)+lift,peak=0;
                Require(!town.Blocked(player,radius)&&lift>.002f,"East court southern tie");
                int n=0;
                for(int i=1;i<line.Length;i++){
                    var a=line[i-1];var b=line[i];var back=(a-b).normalized;
                    int count=Mathf.CeilToInt(Vector2.Distance(a,b)/.05f);
                    for(int j=1;j<=count;j++){
                        Step(Vector2.Lerp(a,b,(float)j/count));
                        lift=town.WalkLift(player);
                        float next=data.Height(player)+lift;
                        if(!float.IsFinite(next)||(player.y>=-476.6f&&lift<.002f))
                            Require(false,$"East court common walk gap {player:F4} lift {lift:F5}");
                        peak=Mathf.Max(peak,Mathf.Abs(y-next));y=next;n++;
                        if(j==count||j%6==0)Follow(back);
                    }
                }
                Require(n>=770&&peak<.03f&&lift<.002f,$"East court walk 1733 n={n} peak={peak:F5} roadLift={lift:F5}");
                Debug.Log($"AMHERST Court 3528 walk 1733 probes={n} peak={peak:F5} roadLift={lift:F5}");
            }
            var saved=player;float oldHeading=heading,oldBody=bodyAngle,oldStride=stride,oldPace=pace,oldRun=runWeight;
            try{
                Common();
                Trace(3242,P(159.98527f,-469.27806f),P(159.15235f,-469.43050f),P(158.16406f,-469.58509f),4);
                Trace(3243,P(158.33666f,-458.44832f),P(157.53169f,-458.58868f),P(152.78458f,-459.40716f),3);
                Trace(3244,P(156.87631f,-448.81392f),P(156.10084f,-448.94654f),P(151.28095f,-449.70284f),4);
                Deck(3858,P(148.518541f,-473.843071f),P(149.759948f,-473.650725f),9);
                Deck(3856,P(147.429463f,-467.520603f),P(148.265709f,-467.391034f),6);
                Deck(3854,P(143.254573f,-464.711252f),P(144.487155f,-464.520274f),10);
                Deck(3852,P(142.382582f,-458.319023f),P(143.111700f,-458.206052f),7);
                Deck(3851,P(141.861395f,-455.006656f),P(142.598236f,-454.892489f),6);
                Deck(4450,P(140.815693f,-448.830299f),P(142.026920f,-448.642630f),6);
            }finally{
                player=saved;heading=oldHeading;bodyAngle=oldBody;stride=oldStride;pace=oldPace;runWeight=oldRun;
            }
            // No cracks between the two tiles at sub-texel offsets.
            for(int k=0;k<=24;k++)for(int j=-1;j<=1;j++){
                var p=P(144+j*.001f,-465.8f+k*.10f);
                Require(Mathf.Abs(data.Height(p)+town.WalkLift(p)-landing)<.002f,"East deck seam "+p);
            }
            Require(probes>1500&&impacts==9&&guards==36&&eastward==1&&westward==1&&cameras>350,"East court contact coverage");
            Debug.Log($"AMHERST Court 3528 contacts passed probes={probes} entrances={impacts} guards={guards} cameras={cameras} boundary={eastward}/{westward}");
        }
    }
    public sealed partial class Neighborhood {
        // Inspect the loaded renderers and the same distance/frustum
        // predicates as DrawSkyline. Pixel coverage is reviewed separately.
        internal WorldData.Footprint EastCourtVisibility(string view,Vector2Int center,System.Action<bool,string> check){
            var key=new Vector2Int(1,-4);var address=Address(152.4f,-461.4f);
            bool far=view=="east-far",live=active.TryGetValue(key,out var block);
            int cells=Distance(previous,key);
            check(previous==center&&live!=far&&cells==(view=="east-doors"?0:far?4:3),"East court ring "+view);
            int roofs=0,draws=0,shops=0;
            foreach(var item in ridgeBlocks){
                var mesh=item.Value;
                if(mesh.name!="Court 3528")continue;
                roofs++;
                check(item.Key==key&&mesh.subMeshCount>16&&mesh.GetIndexCount(16)>=642&&
                    mesh.bounds.min.x<141.76f&&mesh.bounds.max.x>158.43f&&
                    mesh.bounds.Contains(new Vector3(149.30781f,16.9f,460.56603f))&&
                    Mathf.Abs(mesh.bounds.max.y-21.2649f)<.10f,"East court roof placement");
                if(!testHideDistance&&!live&&cells<=FarCells&&GeometryUtility.TestPlanesAABB(planes,mesh.bounds))draws++;
            }
            var west=new Vector2Int(0,-4);
            foreach(var cell in new[]{key,west})
            if(skyline.TryGetValue(cell,out var skylineGroup))foreach(var group in skylineGroup){
                if(group==null)continue;
                foreach(var matrix in group)if(Address(matrix.m03,-matrix.m23)==address)shops++;
            }
            if(active.TryGetValue(west,out var neighbour)){
                foreach(var h in neighbour.tile.houses)
                    check(Address(h.center.x,h.center.y)!=address,"East court duplicate west wall "+view);
                foreach(var batch in neighbour.elements)if(batch.Key>=40&&batch.Key<=43)
                    foreach(var matrix in batch.Value)if(Address(matrix.m03,-matrix.m23)==address)shops++;
            }
            WorldData.Footprint body=null;
            if(live){
                foreach(var batch in block.elements)if(batch.Key>=40&&batch.Key<=43)
                    foreach(var matrix in batch.Value)if(Address(matrix.m03,-matrix.m23)==address)shops++;
                foreach(var h in block.tile.houses)if(Address(h.center.x,h.center.y)==address){
                    check(body==null,"East court duplicate wall "+view);
                    body=h;
                }
                check(body!=null&&body.poly.Length==26,"East court live footprint "+view);
                var landmark=block.root.transform.Find("Landmarks");
                var renderer=landmark==null?null:landmark.GetComponent<MeshRenderer>();
                check(renderer!=null&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&
                    landmark.GetComponent<MeshFilter>().sharedMesh==block.details&&
                    block.details.subMeshCount>16&&block.details.GetIndexCount(16)>=642&&
                    GeometryUtility.TestPlanesAABB(planes,renderer.bounds),"East court live renderer "+view);
            }
            check(roofs==1&&shops==0&&draws==(far?1:0),"East court duplicate/missing silhouette "+view);
            Debug.Log($"AMHERST Court 3528 {view} cells={cells} live={live} distanceEligible={draws} shared={shops}");
            return body;
        }
    }
}
