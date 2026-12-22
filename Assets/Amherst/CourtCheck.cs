using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Exercise the production destination, vehicle exit, walk and weather.
        // Test-only input never commits the shared save.
        System.Collections.IEnumerator EastArrival()=>CourtArrival(true);
        System.Collections.IEnumerator CourtArrival(bool east=false){
            string place=east?EastCourtStop:CourtStop;
            bool film=System.Environment.GetEnvironmentVariable(east?"AMHERST_EAST_FILM":"AMHERST_COURT_FILM")=="1";
            bool wasClean=cleanFrame;
            float priorStep=Time.captureDeltaTime;
            string folder=System.IO.Path.Combine(TestFolder,"frames");
            int frame=0;
            if(film){
                Time.captureFramerate=30;
                cleanFrame=true;
                System.IO.Directory.CreateDirectory(folder);
            }
            var end=new WaitForEndOfFrame();
            System.Collections.IEnumerator Record(){
                yield return end;
                var image=CaptureView();
                Require(image.width==1920&&image.height==1080,"Courtyard film size");
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,frame.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                Destroy(image);frame++;
            }
            query=east?"East Court":"Courtyard";SearchStreets();
            Require(results.Count>0&&results[0].name==place,"Courtyard search");
            FindStreet(results[0]);pin=previewPin;
            Require(selection==PinId&&pin.laneStop&&pin.approach,"Courtyard destination");
            Jump(selection);yield return Settle(38);
            if(!east)CourtDriveCheck();
            Require(!walking&&street.id==(east?3438:574)&&WorldData.Direction(heading).x<-.94f&&
                !town.Blocked(player,1.1f)&&Vector2.Distance(player,parked)<.001f,"Courtyard car arrival "+player);
            yield return Shot("arrival");
            if(film)for(int i=0;i<43;i++){Pose(1f/30f);yield return Record();}
            ToggleCar();Require(walking&&!InParkedCar(player),"Exit at Courtyard");
            var start=player;
            var route=east?new[]{new Vector2(161.036f,-476.15f),new Vector2(159.98527f,-469.27806f),
                new Vector2(159.21107f,-464.21745f),new Vector2(158.33666f,-458.44832f),
                new Vector2(157.53169f,-458.58868f),new Vector2(154.26f,-459.15f)}:
                new[]{new Vector2(133,-503f),new Vector2(131.35f,-491.66f),
                new Vector2(130.48f,-488.11f),new Vector2(133.36f,-484.56f),
                new Vector2(132.81f,-483.09f),new Vector2(128.23f,-483.47f)};
            int steps=0;float closest=10;
            // Match the arrival bearing, keep the lead-in along the shared
            // walk, and only swing behind the avatar once clear of the sedan.
            // Fixed 30 Hz rehearsal. Send only gaze input to the regular Pose.
            float EastPan(int tick){
                float Ease(int a,int b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,tick));
                return Mathf.Deg2Rad*(197f-7f*Ease(0,44)+10f*Ease(70,192)
                    +6.5f*Ease(228,307)+41.5f*Ease(340,421));
            }
            var priorEye=Vector3.zero;float peakMotion=0;
            var corner=new Vector2(133.18f,-489.58f);
            Require(town.InBuilding(corner),"Missing cross-cell house at camera");
            Require(!town.InBuilding(new Vector2(131.35f,-491.66f)),"Cross-cell check closed the footpath");
            foreach(var next in route){
                while(Vector2.Distance(player,next)>.052f){
                    var before=player;
                    heading=WorldData.Heading(next-player);
                    if(east)gaze=Angle(heading,EastPan(steps));
                    else{
                        float look=WorldData.Heading(new Vector2(126.83f,-483.58f)-player);
                        float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-495,-484,player.y));
                        float target=heading+Angle(heading,look)*blend;
                        gaze=Angle(heading,yaw+Mathf.Clamp(Angle(yaw,target),-.06f,.06f));
                    }
                    Walk(1f/30f,1,0);Pose(1f/30f);
                    var eye=lens.transform.position;
                    if(east){
                        if(steps!=0)peakMotion=Mathf.Max(peakMotion,Vector3.Distance(eye,priorEye));
                        priorEye=eye;
                        var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                        var crown=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                        Require(foot.z>0&&crown.z>0&&foot.y>.04f&&crown.y<.96f&&
                            foot.x>.1f&&foot.x<.9f,"East arrival avatar crop "+steps);
                    }
                    var cam=new Vector2(eye.x,-eye.z);
                    closest=Mathf.Min(closest,Vector2.Distance(player,cam));
                    Require(!town.InBuilding(cam),"Courtyard camera inside scenery "+cam+" at "+steps);
                    Require(Vector2.Distance(player,before)>.025f&&++steps<900,"Courtyard path blocked "+player);
                    if(film)yield return Record();
                    else if(steps%6==0)yield return null;
                    if(east&&!film&&(steps==239||steps==386||steps==422)){
                        yield return Settle(20);
                        yield return Shot(steps==239?"reveal":steps==386?"red-turn":"entry");
                    }
                }
                if(next==route[1]||next==route[3]){
                    if(!film)yield return Settle(20);
                    yield return Shot(next==route[1]?"fork":"approach");
                }
            }
            if(film){
                for(int i=0;i<39;i++){Walk(1f/30f,0,0);Pose(1f/30f);yield return Record();}
                Debug.Log($"AMHERST Court film {frame} frames offscreen fixed 30 Hz");
                Time.captureDeltaTime=priorStep;cleanFrame=wasClean;
            }
            if(east){
                Debug.Log($"AMHERST East walk camera ticks={steps} shortestArm={closest:F3} peakMotion={peakMotion:F4}");
                Require(steps==422&&closest>=3.10f&&peakMotion<.085f,"East walk camera continuity");
            }
            Require(town.WalkLift(player)>.01f,"Courtyard private path");
            Debug.Log($"AMHERST Court journey passed road {(east?3438:574)} exit={start} steps={steps} final={player} shortestArm={closest:F3}");
            ChangeWeather(3);yield return Settle(48);
            if(east)yield return FrontView("mist",161.4f,-478.7f,154.6f,-463.2f,1.648f,57,3.1f);
            else yield return FrontView("mist",130.97f,-495.65f,124.3f,-483.02f,1.648f,50,3.51f);
            ChangeWeather(0);clearDay=false;LightingPreset();yield return Settle(45);
            if(east)yield return FrontView("evening",157.3f,-441.4f,151f,-456f,1.648f,64,3.44f);
            else yield return FrontView("evening",134.5f,-486.3f,125.8f,-479.4f,1.64f,79,3.42f);
            ChangeWeather(2);while(rain<1)yield return null;
            if(east)yield return FrontView("rain",157.3f,-441.4f,151f,-456f,1.648f,64,3.44f);
            else yield return FrontView("rain",134.5f,-486.3f,125.8f,-479.4f,1.64f,79,3.42f);
        }
        // Called immediately after the first-court.csv FrontView has settled.
        // The original "distant" view is still only 100 m from the building.
        void CourtCheck(string view){
            if(view!="entries"&&view!="court-near"&&view!="court-far"&&view!="court-return")return;
            Require(testing&&walking&&town.Queued==0,"Court test requires settled walking view");
            var wall=town.CourtVisibility(view,WorldData.Cell(player),Require);
            if(view!="entries")return;
            Vector2 P(float x,float z)=>new Vector2(x,z);
            // Town 2009 STRUCTURES 3531. Compare all the returns, not just
            // area or centre. An old polygon covers >1 m of every entry.
            Vector2[] ring={
                P(118.7757f,-489.4989f),P(126.5084f,-488.2278f),P(126.0883f,-485.6731f),
                P(127.1439f,-485.4995f),P(126.3870f,-480.8945f),P(125.3312f,-481.0680f),
                P(124.9342f,-478.6530f),P(128.5528f,-478.0581f),P(128.1356f,-475.5201f),
                P(129.2871f,-475.3308f),P(128.5275f,-470.7103f),P(127.3759f,-470.8996f),
                P(126.5484f,-465.8663f),P(127.7000f,-465.6771f),P(126.9438f,-461.0775f),
                P(125.7922f,-461.2669f),P(125.3568f,-458.6185f),P(117.8089f,-459.8592f),
                P(118.5854f,-464.5820f),P(118.0534f,-464.6695f),P(119.6871f,-474.6060f),
                P(120.2190f,-474.5186f),P(120.9920f,-479.2201f),P(116.7707f,-479.9140f),
                P(117.6194f,-485.0769f),P(118.0375f,-485.0083f)
            };
            Require(wall!=null&&wall.radiusAware&&wall.poly.Length==ring.Length,"Court 3531 footprint");
            for(int i=0;i<ring.Length;i++){
                var a=ring[i];var b=ring[(i+1)%ring.Length];
                var mid=.5f*(a+b);var outside=P(b.y-a.y,a.x-b.x).normalized;
                Require(Vector2.Distance(wall.poly[i],a)<.002f&&
                    wall.Contains(mid-.01f*outside,0)&&!wall.Contains(mid+.01f*outside,0),
                    "Court 3531 wall edge "+i);
            }

            const float radius=.24f,landing=11.3031f;
            int probes=0,impacts=0,guardPairs=0;
            var east=P(Mathf.Cos(.162933785f),Mathf.Sin(.162933785f));
            var tangent=P(-east.y,east.x);
            // Exercise the same Walk and AdvanceStride as W. This test is
            // synchronous, and every mutable gait field is restored below.
            void Step(Vector2 target,bool stop){
                var before=player;
                heading=WorldData.Heading(target-before);
                Walk(Vector2.Distance(target,before)/1.63f,1,0);
                Require(Vector2.Distance(player,stop?before:target)<.0003f,
                    $"Court walk to {target:F4} reached {player:F4}, stop={stop}");
            }
            void Trace(int id,Vector2 outer,Vector2 bend,Vector2 door,int stairs,bool rear=false){
                // The approach can skew slightly to the normal. Gap is
                // perpendicular distance from the wall, not path mileage.
                var normal=rear?-east:east;
                var exit=(bend-door)/Vector2.Dot(bend-door,normal);
                Vector2 Gap(float d)=>door+d*exit;
                float peak=0,prior=0,least=float.PositiveInfinity;
                int rises=0,tests=0;
                void Probe(){
                    var p=player;
                    Require(town.Tile(p)!=null&&!town.Blocked(p,radius)&&!BridgeBarrier(p,radius)&&!InParkedCar(p),
                        $"Court {id} obstructed at {p:F4}");
                    float lift=town.WalkLift(p),top=data.Height(p)+lift;
                    Require(float.IsFinite(top)&&lift>=0&&(rear||lift>.009f),
                        $"Court {id} unsupported at {p:F4}, lift {lift:F5}");
                    if(!rear&&tests==0)Require(Mathf.Abs(lift-.014f)<.002f,$"Court {id} public tie {lift:F5}");
                    if(tests>0){
                        peak=Mathf.Max(peak,Mathf.Abs(top-prior));
                        if(top-prior>.055f)rises++;
                    }
                    prior=top;least=Mathf.Min(least,lift);tests++;probes++;
                }
                void Segment(Vector2 target){
                    var start=player;
                    int n=Mathf.CeilToInt(Vector2.Distance(start,target)/.035f);
                    for(int j=1;j<=n;j++){
                        Step(Vector2.Lerp(start,target,(float)j/n),false);
                        Probe();
                    }
                }
                player=outer;Probe();Segment(bend);Segment(Gap(.245f));
                Require(peak<.185f&&rises==stairs&&Mathf.Abs(prior-landing)<.002f,
                    $"Court {id} steps {rises}/{stairs}, max {peak:F5}, floor {prior:F5}");
                var inside=Gap(-.02f);
                Require(!wall.Contains(Gap(.245f),radius)&&wall.Contains(inside,0)&&town.Blocked(inside,0),
                    "Court wall contact "+id);
                Require(!wall.Contains(Gap(.235f),0)&&wall.Contains(Gap(.235f),radius)&&
                    town.Blocked(Gap(.235f),radius),"Court player radius "+id);
                Step(Gap(.235f),true);impacts++;
                Debug.Log($"AMHERST Court 3531 {(rear?"deck":"walk")} {id} steps={rises} probes={tests} minLift={least:F4} peak={peak:F4} landing={prior:F4}");
            }
            void Deck(int id,Vector2 outer,Vector2 door,int n){
                // One tread for each rise except the last. Start on the
                // ground just ahead of the first tread and use the rail gap.
                var approach=outer-east*(.275f*(n-1)+.11f);
                var middle=.5f*(outer+door);
                Require(Mathf.Abs(data.Height(middle)+town.WalkLift(middle)-landing)<.002f,
                    "Court deck surface "+id);
                foreach(float sign in new[]{-1f,1f}){
                    Require(town.Blocked(outer+east*.039f+tangent*(sign*.92f),.025f)&&
                        town.Blocked(outer-east*.27f+tangent*(sign*.58f),.025f),
                        "Court missing rail "+id);
                    guardPairs++;
                }
                Trace(id,approach,outer,door,n,true);
            }
            var saved=player;float oldHeading=heading,oldBody=bodyAngle,oldStride=stride,oldPace=pace,oldRun=runWeight;
            try{
                // SWALK_CL in outside-to-door order. Preserve the bends
                // between path 1733 and private walks 1801, 1794 and 1753.
                Trace(3245,P(132.81170f,-483.09125f),P(131.18257f,-483.24392f),P(126.82902f,-483.58387f),3);
                Trace(3246,P(131.03398f,-473.39987f),P(130.11196f,-473.50774f),P(129.01041f,-473.64808f),1);
                Trace(3324,P(129.50513f,-462.04914f),P(128.38598f,-462.23158f),P(127.17293f,-462.47112f),2);
                Deck(3861,P(116.251635f,-481.53814f),P(117.016975f,-481.41231f),6);
                Deck(3859,P(119.394415f,-477.65557f),P(120.699445f,-477.44104f),4);
                Deck(3857,P(118.395795f,-471.41577f),P(119.142395f,-471.29302f),5);
                Deck(3853,P(116.935405f,-461.70086f),P(118.080775f,-461.51258f),6);
            }finally{
                player=saved;heading=oldHeading;bodyAngle=oldBody;stride=oldStride;pace=oldPace;runWeight=oldRun;
            }
            Require(probes>475&&impacts==7&&guardPairs==8,"Court contact coverage");
            Debug.Log($"AMHERST Court 3531 contacts passed probes={probes} entrances={impacts} radius={radius:F2} guardPairs={guardPairs}");
        }
    }

    public sealed partial class Neighborhood {
        // Inspect the loaded renderers and the same distance/frustum
        // predicates as DrawSkyline. Pixel coverage is reviewed separately.
        internal WorldData.Footprint CourtVisibility(string view,Vector2Int center,System.Action<bool,string> check){
            var key=new Vector2Int(0,-4);var address=Address(124.9f,-474.8f);
            bool far=view=="court-far",live=active.TryGetValue(key,out var block);
            int cells=Distance(previous,key);
            check(previous==center&&live!=far&&cells==(view=="entries"?0:far?4:3),"Court ring "+view);
            int roofs=0,draws=0,shops=0;
            foreach(var item in ridgeBlocks){
                var mesh=item.Value;
                if(mesh.name!="Court 3531")continue;
                roofs++;
                check(item.Key==key&&mesh.subMeshCount>16&&mesh.GetIndexCount(16)>=540&&
                    mesh.bounds.Contains(new Vector3(122.89f,14.93f,473.95f))&&
                    Mathf.Abs(mesh.bounds.max.y-19.0971f)<.10f,"Court roof placement");
                if(!testHideDistance&&!live&&cells<=FarCells&&GeometryUtility.TestPlanesAABB(planes,mesh.bounds))draws++;
            }
            if(skyline.TryGetValue(key,out var skylineGroup))foreach(var group in skylineGroup){
                if(group==null)continue;
                foreach(var matrix in group)if(Address(matrix.m03,-matrix.m23)==address)shops++;
            }
            WorldData.Footprint body=null;
            if(live){
                foreach(var batch in block.elements)if(batch.Key>=40&&batch.Key<=43)
                    foreach(var matrix in batch.Value)if(Address(matrix.m03,-matrix.m23)==address)shops++;
                foreach(var h in block.tile.houses)if(Address(h.center.x,h.center.y)==address){
                    check(body==null,"Court duplicate wall "+view);
                    body=h;
                }
                check(body!=null&&body.poly.Length==26,"Court live footprint "+view);
                var landmark=block.root.transform.Find("Landmarks");
                var renderer=landmark==null?null:landmark.GetComponent<MeshRenderer>();
                check(renderer!=null&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&
                    landmark.GetComponent<MeshFilter>().sharedMesh==block.details&&
                    block.details.subMeshCount>16&&block.details.GetIndexCount(16)>=540&&
                    GeometryUtility.TestPlanesAABB(planes,renderer.bounds),"Court live renderer "+view);
            }
            check(roofs==1&&shops==0&&draws==(far?1:0),"Court duplicate/missing silhouette "+view);
            Debug.Log($"AMHERST Court 3531 {view} cells={cells} live={live} distanceEligible={draws} shared={shops}");
            return body;
        }
    }
}
