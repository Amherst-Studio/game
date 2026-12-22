using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst {
    public sealed partial class Homecoming {
        // Run from settled 3515.csv frames. Keep the user's profile, camera
        // and world positions untouched after the synchronous probes.
        void GroveWalk(string view){
            bool atDoors=view=="exit-doors";
            bool swap=view=="exit-near"||view=="exit-far"||view=="exit-return"||
                view=="spur-near"||view=="spur-far"||view=="spur-return";
            if(!atDoors&&!swap&&view!="exit-walk"&&view!="cross-entry"&&view!="cross-tie"&&
               view!="exit-pad"&&view!="exit-rear"&&!view.StartsWith("door-")&&!view.StartsWith("deck-"))return;
            Require(testing&&walking&&town.Queued==0,"Grove requires a settled walking view");
            Vector2 P(float x,float z)=>new Vector2(x,z);
            if(!swap){
                var camera=lens.transform.position;
                Require(!town.InBuilding(P(camera.x,-camera.z)),"Grove occupied lens "+view);
                if(!atDoors)return;
            }
            var wall=town.GroveVisibility(view,WorldData.Cell(player),Require);
            if(!atDoors)return;
            // TOA09 3515. The retired shop also had 24 corners at this anchor.
            Vector2[] ring={
                P(137.63026f,-421.51578f),P(145.21551f,-420.29665f),P(144.81286f,-417.79162f),
                P(146.04962f,-417.59287f),P(145.29761f,-412.91439f),P(144.06074f,-413.11323f),
                P(143.27137f,-408.20286f),P(144.50824f,-408.00412f),P(143.75724f,-403.33225f),
                P(142.52038f,-403.53099f),P(142.13814f,-401.15282f),P(145.94142f,-400.54148f),
                P(145.52527f,-397.95287f),P(146.66733f,-397.7693f),P(145.91009f,-393.05885f),
                P(144.76803f,-393.24242f),P(144.35439f,-390.66934f),P(136.70714f,-391.89843f),
                P(137.47621f,-396.68224f),P(137.04979f,-396.75078f),P(137.83264f,-401.62037f),
                P(134.15973f,-402.21075f),P(136.50444f,-416.79645f),P(136.86241f,-416.739f),
            };
            Require(wall!=null&&wall.radiusAware&&wall.poly.Length==ring.Length,"Grove radius footprint");
            for(int i=0;i<ring.Length;i++){
                var a=ring[i];var b=ring[(i+1)%ring.Length];
                var mid=.5f*(a+b);var outside=P(b.y-a.y,a.x-b.x).normalized;
                Require(Vector2.Distance(wall.poly[i],a)<.002f&&
                    wall.Contains(mid-.01f*outside,0)&&!wall.Contains(mid+.01f*outside,0)&&
                    town.InBuilding(mid-.01f*outside),"Grove wall edge "+i);
            }
            const float radius=.24f,landing=13.317f;
            int probes=0,impacts=0,guards=0,cameras=0,eastward=0,westward=0;
            var east=P(Mathf.Cos(.159379128f),Mathf.Sin(.159379128f));
            var tangent=P(-east.y,east.x);
            // Exercise the same clearance cast as third-person Pose without
            // mutating the animation, camera or vehicle in a FrontView.
            void Follow(Vector2 back){
                float range=town.CameraRange(player,back,3.12f);
                var cam=player+back*range;
                if(!(range>=0&&range<=3.12f)||town.InBuilding(cam))
                    Require(false,$"Grove camera {player:F4} back {back:F4} range {range:F4} lens {cam:F4}");
                cameras++;
            }
            // Synchronous. Restore all gait and transform state below.
            void Step(Vector2 target,bool stop=false){
                var before=player;
                heading=WorldData.Heading(target-before);
                Walk(Vector2.Distance(target,before)/1.63f,1,0);
                if(Vector2.Distance(player,stop?before:target)>=.0003f)
                    Require(false,$"Grove walk to {target:F4} reached {player:F4}, stop={stop}");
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
                        Require(false,$"Grove {id} unsupported {p:F4} lift {lift:F5}");
                    if(!rear&&(tests==0||Vector2.Distance(p,bend)<.001f))
                        Require(Mathf.Abs(lift-.014f)<.002f,$"Grove {id} public tie {lift:F5}");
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
                Require(!town.Blocked(player,radius)&&!InParkedCar(player),"Grove approach "+id);
                Probe();Segment(bend);Segment(Gap(.245f));
                float floorY=prior;
                Require(rises==stairs&&drops==0&&Mathf.Abs(floorY-landing)<.002f,
                    $"Grove {id} steps {rises}/{stairs} drops {drops} floor {floorY:F5}");
                var inside=Gap(-.02f);
                Require(!wall.Contains(player,radius)&&!town.InBuilding(player)&&wall.Contains(inside,0)&&
                    town.Blocked(inside,0)&&town.InBuilding(inside),"Grove wall "+id);
                Require(!wall.Contains(Gap(.235f),0)&&wall.Contains(Gap(.235f),radius)&&
                    town.Blocked(Gap(.235f),radius),"Grove player radius "+id);
                Step(Gap(.235f),true);impacts++;
                Follow(-normal); // turn away while still touching the door
                Segment(bend);Segment(outer);
                Require(rises==stairs&&drops==stairs&&peak<.185f,
                    $"Grove {id} steps {rises}/{drops}, max {peak:F5}");
                Debug.Log($"AMHERST Court 3515 {(rear?"deck":"walk")} {id} steps={rises}/{drops} probes={tests} peak={peak:F4} landing={floorY:F4}");
            }
            void Deck(int id,Vector2 outer,Vector2 door,int n){
                var approach=outer-east*(.28f*(n-1)+.18f);
                var middle=.5f*(outer+door);
                Require(Mathf.Abs(data.Height(middle)+town.WalkLift(middle)-landing)<.002f,
                    "Grove deck surface "+id);
                // Sample each of the six distinct solid runs away from its
                // neighbours. The open centre is traversed in both directions.
                foreach(float sign in new[]{-1f,1f}){
                    var side=tangent*sign;
                    foreach(var p in new[]{outer+east*.055f+side*.92f,middle+side*(id==3824?1.4202f:1.34464f),
                        outer-east*.28f*((n-1)*.5f)+side*.58f}){
                        Require(town.Blocked(p,.015f)&&town.InBuilding(p),"Grove missing rail "+id+" at "+p);
                        guards++;
                    }
                }
                Trace(id,approach,outer,door,n,true);
            }
            void Common(){
                // SWALK 1733, 2800 to 3776. At the internal z=-432.125 seam
                // both pavement layers fall to +3 mm and share the same edge.
                Vector2[] line={
                    P(155.31381f,-438.81165f),P(154.53597f,-433.84771f),P(153.24686f,-424.95508f),
                    P(152.97774f,-423.09845f),P(152.80062f,-421.95174f),P(152.28214f,-418.24261f),
                    P(151.78501f,-414.84988f),P(151.7394f,-414.53849f),P(151.17868f,-410.83215f),
                    P(150.60112f,-407.12872f),P(150.10875f,-404.11883f),P(149.99731f,-403.43788f),
                    P(149.95607f,-403.17984f),P(149.77624f,-402.10931f),P(148.66939f,-395.52277f),
                    P(148.52338f,-394.56966f),P(148.096f,-391.781f)
                };
                player=line[0];
                float y=data.Height(player)+town.WalkLift(player),peak=0;
                int count=0;
                for(int pass=0;pass<2;pass++){
                    for(int i=1;i<line.Length;i++){
                        var target=line[pass==0?i:line.Length-1-i];
                        var start=player;
                        int n=Mathf.CeilToInt(Vector2.Distance(start,target)/.05f);
                        for(int j=1;j<=n;j++){
                            Step(Vector2.Lerp(start,target,(float)j/n));
                            float lift=town.WalkLift(player);
                            float next=data.Height(player)+lift;
                            if(!float.IsFinite(next)||lift<.0028f||lift>.0143f)
                                Require(false,$"Grove 1733 unsupported {player:F4} lift {lift:F6}");
                            peak=Mathf.Max(peak,Mathf.Abs(y-next));y=next;count++;
                            if(j==n||j%7==0)Follow((start-target).normalized);
                        }
                    }
                }
                Require(count>1880&&peak<.025f,$"Grove path probes={count} peak={peak:F6}");
                Debug.Log($"AMHERST Court 3515 walk 1733 probes={count} peak={peak:F5}");
            }
            void Boundary(){
                // The north apron is 36 mm beyond the radius queried from
                // its house tile. Probe on both sides of the private join.
                for(int i=0;i<5;i++){
                    var tie=Vector2.Lerp(P(151.03598f,-415.67044f),P(150.839f,-414.387f),.004f+.019f*i);
                    foreach(float side in new[]{-.006f,.006f}){
                        var probe=tie+east*side;
                        Require(probe.x>151&&Mathf.Abs(town.WalkLift(probe)-.014f)<.0004f,
                            "Grove 1714 east tile "+probe);
                    }
                }
                var pad=P(138.95865f,-390.64365f);
                Require(!town.Blocked(pad,radius)&&Mathf.Abs(town.WalkLift(pad)-.024f)<.0002f,
                    "Grove concrete pad 2363");
                // x=144 crosses this same surveyed wall and the clear lane north of it.
                for(int i=-1;i<=1;i++)Require(town.InBuilding(P(144+i*.001f,-419.8f)),"Grove wall seam "+i);
                player=P(143.7f,-425.42f);
                for(int i=1;i<=12;i++)Step(P(143.7f+i*.05f,-425.42f));
                for(int i=11;i>=0;i--)Step(P(143.7f+i*.05f,-425.42f));
            }
            var saved=player;float oldHeading=heading,oldBody=bodyAngle,oldStride=stride,oldPace=pace,oldRun=runWeight;
            try{
                Boundary();Common();
                Trace(3321,P(151.78501f,-414.84988f),P(150.93136f,-414.98787f),P(145.76825f,-415.84241f),2);
                Trace(3322,P(150.10875f,-404.11883f),P(149.26996f,-404.25229f),P(144.02446f,-404.99463f),3);
                Trace(3255,P(148.52338f,-394.56966f),P(147.72642f,-394.70122f),P(146.20563f,-394.89689f),3);
                Deck(3835,P(136.173618f,-419.956099f),P(137.349173f,-419.767137f),5);
                Deck(3833,P(135.118197f,-413.638804f),P(135.974771f,-413.501116f),6);
                Deck(3831,P(134.59182f,-410.359967f),P(135.447679f,-410.222394f),5);
                Deck(3828,P(133.603501f,-404.052994f),P(134.434511f,-403.919415f),5);
                Deck(3824,P(136.820271f,-400.28896f),P(137.598517f,-400.163863f),4);
                Deck(3820,P(135.791611f,-393.868623f),P(136.99281f,-393.675539f),6);
            }finally{
                player=saved;heading=oldHeading;bodyAngle=oldBody;stride=oldStride;pace=oldPace;runWeight=oldRun;
            }
            Require(probes>1350&&impacts==9&&guards==36&&eastward==1&&westward==1&&cameras>450,
                $"Grove contact counts {probes}/{impacts}/{guards}/{eastward}/{westward}/{cameras}");
            Debug.Log($"AMHERST Court 3515 contacts passed probes={probes} entrances={impacts} guards={guards} cameras={cameras} boundary={eastward}/{westward}");
        }

        // One continuous third-person, native-resolution route. Movement
        // comes from W through Update. Direct only the bearing and the look.
        // Fixed capture timing measures neither wall-frame rate nor the GPU.
        IEnumerator GroveFilm(){
            Require(testing&&Keys==null&&lens.pixelWidth==1920&&lens.pixelHeight==1080,"Grove native 1080p film");
            var folder=Path.Combine(TestFolder,"frames");
            Directory.CreateDirectory(folder);
            var end=new WaitForEndOfFrame();
            Vector2 P(float x,float z)=>new Vector2(x,z);
            var landing=P(145.76825f,-415.84241f);
            var bend=P(150.93136f,-414.98787f);
            var stop=landing+(bend-landing).normalized*.48f;
            var route=new[]{P(159.04f,-402.65f),P(150.10875f,-404.11883f),
                P(150.60112f,-407.12872f),P(151.17868f,-410.83215f),P(151.78501f,-414.84988f),bend,stop};
            const float dt=1f/30f;
            float priorStep=Time.captureDeltaTime;
            Time.captureFramerate=30;
            mute=true;cleanFrame=false;clearDay=true;page=0;ChangeWeather(0);Navigate(-1);
            query=GroveStop;SearchStreets();
            Require(results.Count>0&&results[0].name==GroveStop,"Grove search");
            FindStreet(results[0]);pin=previewPin;
            Require(selection==PinId&&pin.laneStop&&pin.approach,"Grove lane pin");
            Jump(selection);yield return Settle(38);
            Require(!walking&&street.id==3418&&WorldData.Direction(heading).y<-.97f&&
                !town.Blocked(player,1.1f)&&Vector2.Distance(player,P(160.45f,-399.7f))<.12f,
                "Grove arrival "+player);
            yield return Shot("arrival");
            castTaps.Add(Key.F);yield return null;castTaps.Clear();
            Require(walking&&!InParkedCar(player)&&player.x<parked.x,"Grove driver-side exit");
            pitch=.16f;
            yaw=6*Mathf.Deg2Rad;gaze=Angle(heading,yaw);Pose(1);
            yield return Settle(28);
            yield return end;
            int frame=0,steps=0,rises=0;
            float travel=0,peak=0,closest=10;
            Vector3 priorEye=lens.transform.position;
            float Top()=>data.Height(player)+town.WalkLift(player);
            float prior=Top();
            var before=player;
            using var log=new StreamWriter(Path.Combine(TestFolder,"route.csv"));
            log.WriteLine("frame,east,south,height,lift,eyeEast,eyeSouth,eyeY,arm,advance,heading,gaze,footY,headY");
            void Record(bool moving){
                var eye=lens.transform.position;
                var cam=P(eye.x,-eye.z);
                float delta=Vector2.Distance(player,before),arm=Vector2.Distance(player,cam);
                float lift=town.WalkLift(player),top=Top();
                float change=top-prior;
                if(change>.055f)rises++;
                Require(page==0&&!cleanFrame&&walking&&!onFootView&&!inspecting&&walker.gameObject.activeInHierarchy,
                    "Grove missing third-person frame "+frame);
                Require(!town.InBuilding(cam)&&!InParkedCar(cam)&&!town.Blocked(player,.24f)&&!InParkedCar(player),
                    $"Grove film collision at {frame} player={player:F4} eye={cam:F4}");
                Require(Mathf.Abs(delta-(moving?1.63f*dt:0f))<.00035f&&(travel<4.6f||lift>.009f)&&Mathf.Abs(change)<.18f,
                    $"Grove film contact {frame} advance={delta:F5} lift={lift:F5} step={change:F5}");
                var foot=lens.WorldToViewportPoint(walker.position-Vector3.up*.05f);
                var crown=lens.WorldToViewportPoint(walker.position+Vector3.up*1.92f);
                Require(foot.z>0&&foot.y>.04f&&crown.z>0&&crown.y<.96f&&foot.x>.1f&&foot.x<.9f,
                    $"Grove film framing {frame} foot={foot} crown={crown}");
                closest=Mathf.Min(closest,arm);
                peak=Mathf.Max(peak,Vector3.Distance(eye,priorEye));
                log.WriteLine(System.FormattableString.Invariant($"{frame},{player.x:F5},{player.y:F5},{top:F5},{lift:F5},{eye.x:F5},{-eye.z:F5},{eye.y:F5},{arm:F5},{delta:F5},{heading:F5},{gaze:F5},{foot.y:F5},{crown.y:F5}"));
                var shot=CaptureView();
                Require(shot&&shot.width==1920&&shot.height==1080,"Grove film resolution");
                File.WriteAllBytes(Path.Combine(folder,frame.ToString("D4")+".jpg"),shot.EncodeToJPG(94));
                Destroy(shot);
                priorEye=eye;before=player;prior=top;travel+=delta;frame++;
            }
            try{
                for(int i=0;i<15;i++){yield return end;Record(false);}
                castHeld.Add(Key.W);
                // Look north until clear of the parked car, then pan past
                // the middle entrance before turning onto PWALK 1714.
                int waypoint=0;
                float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,travel));
                while(Vector2.Distance(player,stop)>.052f){
                    while(waypoint<route.Length-1&&Vector2.Distance(player,route[waypoint])<.35f)waypoint++;
                    heading=WorldData.Heading(route[waypoint]-player);
                    float pan=6-73*Ease(2.3f,9.1f)+38*Ease(10.9f,15.8f)-52*Ease(17.6f,24.9f);
                    gaze=Angle(heading,pan*Mathf.Deg2Rad);
                    yield return end;
                    Record(true);
                    Require(++steps<535,"Grove film exceeded walk budget");
                }
                castHeld.Clear();
                for(int i=0;i<25;i++){yield return end;Record(false);}
                Require(travel>27&&travel<27.5f&&rises==2&&Mathf.Abs(Top()-13.317f)<.002f&&
                    peak<.15f&&closest>3.09f,$"Grove walk end {travel:F4} rises={rises} peak={peak:F4} arm={closest:F4}");
                log.Flush();
                Debug.Log($"AMHERST Court 3515 film passed frames={frame} advances={steps} travel={travel:F4} rises={rises} peakEye={peak:F4} minArm={closest:F4} fixed 30 Hz");
            }finally{
                castHeld.Clear();Time.captureDeltaTime=priorStep;
            }
        }
    }

    public sealed partial class Neighborhood {
        // Check renderer ownership, address deduplication and the active
        // frustum as DrawSkyline sees it. Review the native pixels separately.
        internal WorldData.Footprint GroveVisibility(string view,Vector2Int center,System.Action<bool,string> check){
            var home=new Vector2Int(0,-3);var spur=new Vector2Int(1,-3);
            var address=Address(141.8f,-406.5f);
            bool second=view.StartsWith("spur-");
            bool far=second||view=="exit-far",live=active.TryGetValue(home,out var block);
            bool pathFar=view=="spur-far",pathLive=active.ContainsKey(spur);
            int expected=second?(pathFar?5:4):view=="exit-doors"?1:far?4:3;
            int cells=Distance(previous,home);
            check(previous==center&&live!=far&&cells==expected,"Grove ring "+view);
            check(pathLive!=pathFar&&Distance(previous,spur)==expected-1,
                "Grove adjacent 1714 owner "+view);
            int roofs=0,paths=0,draws=0,shops=0;
            foreach(var item in ridgeBlocks){
                var mesh=item.Value;
                if(mesh.name=="Court 3515"){
                    roofs++;
                    check(item.Key==home&&mesh.subMeshCount>16&&mesh.GetIndexCount(16)>=648&&
                        mesh.bounds.min.x<132.37f&&mesh.bounds.max.x>149.35f&&
                        mesh.bounds.Contains(new Vector3(140.54f,16.9f,406.13f))&&
                        Mathf.Abs(mesh.bounds.max.y-21.23871f)<.05f,"Grove distant roof registration");
                }else if(mesh.name=="Grove approach"){
                    paths++;
                    check(item.Key==spur&&mesh.bounds.max.x>151.03f&&mesh.bounds.min.z<391.62f&&
                        mesh.bounds.max.z>416.32f,"Grove distant 1714 registration");
                }else continue;
                if(!testHideDistance&&!active.ContainsKey(item.Key)&&Distance(previous,item.Key)<=FarCells&&
                    GeometryUtility.TestPlanesAABB(planes,mesh.bounds))draws++;
            }
            WorldData.Footprint body=null;
            foreach(var key in new[]{home,spur}){
                if(skyline.TryGetValue(key,out var groups))foreach(var group in groups){
                    if(group==null)continue;
                    foreach(var matrix in group)if(Address(matrix.m03,-matrix.m23)==address)shops++;
                }
                if(!active.TryGetValue(key,out var tile))continue;
                foreach(var batch in tile.elements)if(batch.Key>=40&&batch.Key<=43)
                    foreach(var matrix in batch.Value)if(Address(matrix.m03,-matrix.m23)==address)shops++;
                foreach(var house in tile.tile.houses)if(Address(house.center.x,house.center.y)==address){
                    check(body==null&&key==home,"Grove duplicate wall "+view);
                    body=house;
                }
                var landmark=tile.root.transform.Find("Landmarks");
                var renderer=landmark==null?null:landmark.GetComponent<MeshRenderer>();
                check(renderer!=null&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&
                    landmark.GetComponent<MeshFilter>().sharedMesh==tile.details&&
                    GeometryUtility.TestPlanesAABB(planes,renderer.bounds),"Grove live renderer "+view+" at "+key);
            }
            if(live)check(body!=null&&body.poly.Length==24&&block.details.subMeshCount>16&&
                block.details.GetIndexCount(16)>=648,"Grove live roof and wall "+view);
            check(roofs==1&&paths==1&&shops==0&&draws==(pathFar?2:far?1:0),"Grove duplicate/missing silhouette "+view);
            Debug.Log($"AMHERST Court 3515 {view} cells={cells} live={live} distanceEligible={draws} shared={shops} approachLive={pathLive}");
            return body;
        }
    }
}
