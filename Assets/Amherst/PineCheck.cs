using System.Collections;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal void VerifyOrchardWalk(){
            var cell=new Vector2Int(4,-8);
            if(!active.TryGetValue(cell,out var block)||block.tile.walkField==null)
                throw new System.Exception("Cherry sidewalk page not resident");
            int solid=0,open=0;
            foreach(var row in orchard){
                var p=new Vector2(row[0],row[1]);
                if(row[2]<=6||WorldData.Cell(p)!=cell)continue;
                var local=(p-WorldData.Origin(cell))*2;
                int k=4*(1+Mathf.FloorToInt(local.x)+290*(1+Mathf.FloorToInt(local.y)));
                var mask=block.tile.walkField;
                bool cleared=(mask[k+1]&1)!=0||mask[k+2]>=65||mask[k+3]>=65;
                bool drawn=false,contact=false;
                foreach(var tree in block.grove)
                    if(tree.pose.m03==p.x&&tree.pose.m23==-p.y)drawn=true;
                foreach(var h in block.tile.houses)
                    if(h.center.Equals(p)&&h.Contains(p,0))contact=true;
                if(drawn==cleared||contact!=drawn)
                    throw new System.Exception($"Cherry orchard {p} masked {cleared} drawn {drawn} contact {contact}");
                if(drawn)solid++;else open++;
            }
            var probe=new Vector2(646.76f,-1048.74f);
            var trunk=new Vector2(656.9154f,-1041.6944f);
            if(open!=7||solid==0||Blocked(probe,.24f)||!Blocked(trunk,.24f)||!HasYardTrunk(trunk))
                throw new System.Exception($"Cherry sidewalk guard {probe} or tree {trunk}, solid {solid} cleared {open}");
            Debug.Log($"AMHERST Cherry orchard contact passed {solid} retained, {open} masked, SWALK 2434 open at {probe}");
        }
    }
    public sealed partial class Homecoming {
        // A test camera must follow the actual lane even after a map edit.
        void PlaceOnLane(int id,float x,float z,float dx,float dz){
            var points=data.roads[id].points;
            var query=new Vector2(x,z);
            float best=float.PositiveInfinity;
            var center=query;
            var direction=new Vector2(dx,dz);
            for(int i=1;i<points.Length;i++){
                var a=points[i-1];var axis=points[i]-a;
                var p=a+axis*Mathf.Clamp01(Vector2.Dot(query-a,axis)/axis.sqrMagnitude);
                float distance=(p-query).sqrMagnitude;
                if(distance>=best)continue;
                best=distance;center=p;
                direction=axis.normalized*Mathf.Sign(Vector2.Dot(axis,new Vector2(dx,dz)));
            }
            Require(best<64,"camera seed off route");
            var target=data.LanePoint(id,center,direction);
            Place(target,WorldData.Heading(direction));
        }
        // Keep movie capture, offscreen and window timings separate.
        IEnumerator PondRoutes(string key,bool window=false){
            Require(testing&&(window?auditTarget==null:auditTarget!=null),"wrong render target");
            string target=window?"window":"offscreen";
            mute=true;
            bool continuous=window||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-continuous")>=0;
            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-filmDrive")>=0;
            Require(!film||!continuous,"a capture run cannot serve as timing evidence");
            if(continuous&&!window)Require(lens.pixelWidth==1920&&lens.pixelHeight==1080&&QualitySettings.vSyncCount==0,"offscreen timing settings");
            bool pine=key=="pine",state=key=="state",henry=key=="henry";
            bool market=key=="market",rotary=key=="rotary";
            bool dual=key=="bridge"||key=="tunnel"||key=="rocky";
            bool garage=key=="garage",pleasant=key=="pleasant",southEast=key=="southeast";
            if(southEast){
                PlaceOnLane(981,1112,6551,.48f,1);
                pin=data.Pin(new Vector2(1621,7484),"South East Street");
                pin.laneStop=true;clearDay=false;LightingPreset();
            }else if(pleasant){
                PlaceOnLane(2529,-57,-973,0,-1);
                pin=data.Pin(new Vector2(28,-1760),"East Pleasant Street");
                pin.laneStop=true;
                clearDay=true;LightingPreset();
            }else if(garage){
                PlaceOnLane(919,-1424,-44,1,-.4f);
                pin=data.Pin(new Vector2(-1147.8f,-179.4f),"Campus Center Way");
                pin.laneStop=true;
                clearDay=true;LightingPreset();
            }else if(dual)BridgeDeparture(key);
            else if(rotary){
                PlaceOnLane(4865,-312.7f,749,-.44f,1);
                pin=data.Pin(new Vector2(-373,1123),"East Pleasant Street");
                pin.laneStop=true;
                clearDay=true;LightingPreset();
            }else if(market){
                PlaceOnLane(723,-798,-2286,1,-.14f);
                OpenMap();typing=true;foreach(char c in "Cushman Market")Listen(c);
                Require(results.Count>0&&results[0].name==MarketName,"market preview");
                FindStreet(results[0]);pin=previewPin;page=0;
                clearDay=true;LightingPreset();
            }else if(henry){
                PlaceOnLane(589,915,-2057,-.6f,-1);
                pin=data.Pin(new Vector2(583,-3083),"Bridge Street");
                pin.laneStop=true;
                clearDay=true;LightingPreset();
            }else if(pine||state){
                if(pine)PlaceOnLane(2528,434,-2561,-1,0);
                else PlaceOnLane(723,-798,-2286,1,-.14f);
                pin=pine?data.Pin(new Vector2(-1180,-2230),"Pine Street"):data.Pin(new Vector2(-385,-2820),"Mill Street");
                pin.laneStop=true;
            }
            int goal=pine||state||henry||market||rotary||dual||garage||pleasant||southEast?PinId:1;
            yield return Settle(60);
            double captureStart=Time.realtimeSinceStartupAsDouble;
            yield return Shot("departure");
            if(continuous){
                // The next Update interval includes synchronous PNG encode
                // and write in Shot(). Finish the capture while stationary.
                // Start recording on the departure tick, with no discarded
                // driving frames. Retain the original procedure for A/B tests.
                double captureMs=(Time.realtimeSinceStartupAsDouble-captureStart)*1000;
                bool separate=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-captureAtStart")<0;
                if(separate)yield return Settle(3);
                Debug.Log($"AMHERST departure capture {captureMs:F2}ms separated={separate} speed={speed:F3}");
            }
            Navigate(goal);GuidedRide();
            Require(cruise&&remaining>(southEast?1040:pleasant?765:garage?270:dual?170:pine?1590:state?740:henry?1010:market?1350:rotary?370:2000),"short reference route");
            Vector2 end=route[route.Count-1];
            if(window){
                Require(lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame,"window size or HUD");
                Debug.Log($"AMHERST window departure 1920x1080 HUD=True focused={Application.isFocused}");
            }
            Debug.Log($"AMHERST {target} drive {key} to {Destination(goal).name} {remaining:F1}m");
            Vector2[] gates=southEast?new[]{
                new Vector2(1146,6605),new Vector2(1200,6686),new Vector2(1226,6758),
                new Vector2(1249,6849),new Vector2(1275,6933),new Vector2(1314,7042),
                new Vector2(1351,7145),new Vector2(1380,7212),new Vector2(1479,7362),
                new Vector2(1567,7438)
            }:pleasant?new[]{
                new Vector2(-61,-1014),new Vector2(-62,-1079),new Vector2(-58,-1167),
                new Vector2(-48,-1246),new Vector2(-29,-1371),new Vector2(-16,-1454),
                new Vector2(-4,-1530),new Vector2(10,-1629),new Vector2(21,-1705)
            }:garage?new[]{
                new Vector2(-1385,-59),new Vector2(-1353,-81),new Vector2(-1321,-123),
                new Vector2(-1276,-150),new Vector2(-1231,-160),new Vector2(-1196,-167),new Vector2(-1162,-175)
            }:key=="bridge"?new[]{
                new Vector2(-2031,639),new Vector2(-2095,634),new Vector2(-2129,630),new Vector2(-2163,627),new Vector2(-2240,620)
            }:key=="tunnel"?new[]{
                new Vector2(-2131,555),new Vector2(-2139,630),new Vector2(-2144,703)
            }:key=="rocky"?new[]{
                new Vector2(-2322,1830),new Vector2(-2240,1822),new Vector2(-2172,1817)
            }:rotary?new[]{
                new Vector2(-334,801),new Vector2(-344,875),new Vector2(-352,908),
                new Vector2(-357,925),new Vector2(-367,937),new Vector2(-362,953),
                new Vector2(-361,970),new Vector2(-357,1006),new Vector2(-364,1078)
            }:market?new[]{
                new Vector2(-683,-2303),new Vector2(-541,-2323),new Vector2(-461,-2335),
                new Vector2(-184,-2440),new Vector2(48,-2517),new Vector2(150,-2547),
                new Vector2(255,-2570),new Vector2(434,-2561),new Vector2(494,-2567),
                new Vector2(528,-2560),new Vector2(561,-2556)
            }:henry?new[]{
                new Vector2(849,-2164),new Vector2(810,-2310),new Vector2(778,-2465),
                new Vector2(747,-2548),new Vector2(689,-2699),new Vector2(631,-2814),
                new Vector2(610,-2845),new Vector2(594,-2874),new Vector2(595,-2978),
                new Vector2(588,-3030)
            }:pine?new[]{
                new Vector2(255,-2570),new Vector2(167,-2552),new Vector2(48,-2517),
                new Vector2(-184,-2440),new Vector2(-461,-2335),new Vector2(-489,-2330),
                new Vector2(-541,-2323),new Vector2(-683,-2303),
                new Vector2(-1050,-2250)
            }:state?new[]{
                new Vector2(-739,-2293),new Vector2(-716,-2307),new Vector2(-681,-2339),new Vector2(-474,-2563),
                new Vector2(-349,-2732)
            }:new[]{
                new Vector2(462,-1223),new Vector2(332,-1411),new Vector2(152,-1538),
                new Vector2(25,-1725),new Vector2(59,-2002),new Vector2(104,-2279),
                new Vector2(140,-2485),new Vector2(149,-2531),new Vector2(122,-2539),
                new Vector2(74,-2550),new Vector2(-20,-2586),new Vector2(-71,-2609),
                new Vector2(-149,-2612),new Vector2(-218,-2649),new Vector2(-286,-2718),
                new Vector2(-321,-2757),new Vector2(-260,-2822)
            };
            int passed=0;
            if(film)yield return FilmDrive(gates);
            else{
            StartMetrics();
            double start=Time.realtimeSinceStartupAsDouble;
            while(cruise&&Time.realtimeSinceStartupAsDouble-start<500){
                yield return null;
                if(window)Require(lens.pixelWidth==1920&&lens.pixelHeight==1080&&page==0&&!cleanFrame,"window or HUD changed");
                if(passed<gates.Length&&Vector2.Distance(player,gates[passed])<9){
                    Debug.Log($"AMHERST gate {passed} at {player} on {street.name}");
                    if(!continuous)yield return Shot("gate-"+passed);
                    passed++;
                }
            }
            EndMetrics(continuous?"trip":"travel");
            if(window)Debug.Log($"AMHERST uninterrupted window 1920x1080 HUD=True vsync={QualitySettings.vSyncCount}");
            else if(continuous)Debug.Log("AMHERST uninterrupted offscreen 1920x1080 HUD=False vsync=0");
            }
            yield return Settle(40);yield return Shot("arrival");
            if(!film)Require(passed==gates.Length,"missed route gate "+passed);
            Require(!cruise&&Near(goal,goal==PinId?2.1f:1f)&&speed==0,"corridor arrival");
            if(southEast)town.VerifyWayside();
            Require(Vector2.Distance(end,player)<.15f,"end of the driving route");
            if(market)Require(street.name=="Pine Street"&&player.x>560&&player.x<569,"market lane");
            if(window)Debug.Log("AMHERST window ride passed 1920x1080");
            Debug.Log($"AMHERST {target} {key} drive passed {gates.Length} gates at {player}");
        }
        // QA only. Fixed simulation step, real game camera and streaming.
        // Stream tightly packed rows to the local encoder, with no frame dumps.
        IEnumerator FilmDrive(Vector2[] gates){
            int width=auditTarget.width,height=auditTarget.height;
            Require(testing&&width==1920&&height==1080,"film target");
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            var buffer=new byte[width*height*3];
            var end=new WaitForEndOfFrame();
            int frames=0,passed=0,hold=0;
            var restore=Time.captureDeltaTime;
            try{
                using(var stream=new System.IO.FileStream(System.IO.Path.Combine(TestFolder,"frames.fifo"),
                    System.IO.FileMode.Open,System.IO.FileAccess.Write,System.IO.FileShare.Read)){
                    Time.captureDeltaTime=1f/30;
                    while((cruise||hold<30)&&frames<13000){
                        yield return end;
                        if(passed<gates.Length&&Vector2.Distance(player,gates[passed])<9){
                            Debug.Log($"AMHERST film gate {passed} at {player} frame {frames} on {street.name}");
                            passed++;
                        }
                        var old=RenderTexture.active;
                        RenderTexture.active=auditTarget;
                        image.ReadPixels(new Rect(0,0,width,height),0,0,false);
                        RenderTexture.active=old;
                        image.GetRawTextureData<byte>().CopyTo(buffer);
                        stream.Write(buffer,0,buffer.Length);
                        frames++;
                        if(!cruise)hold++;
                    }
                }
                Require(passed==gates.Length&&hold==30,"film itinerary "+passed);
                Debug.Log($"AMHERST captured {frames} frames at 30 fps simulation");
            }finally{
                Time.captureDeltaTime=restore;Destroy(image);
            }
        }
        IEnumerator FrontView(string name,float x,float z,float X,float Z,float height=1.69f,float fov=49,float target=.19f){
            Vector2 p=new Vector2(x,z),q=new Vector2(X,Z);
            Place(p,WorldData.Heading(q-p));page=3;
            walking=onFootView=true;parked=data.stops[1].position;Pose(1);
            lens.transform.position=data.World(p,height);
            lens.transform.LookAt(data.World(q,target));lens.fieldOfView=fov;
            yield return Settle(26);yield return Shot(name);page=0;
        }

        // Run the production A* and tangent-arc code for all movements.
        // Same-leg trips start and end on the divided approaches so they
        // must travel around the island instead of turning on a straight.
        void RotaryPaths(){
            int[] incoming={2805,2803,2798,2800},outgoing={2804,2807,2802,2799};
            var seeds=new[]{new Vector2(-342,852),new Vector2(-401,882),new Vector2(-359,1025),new Vector2(-302,990)};
            using(var writer=new System.IO.StreamWriter(System.IO.Path.Combine(TestFolder,"turns.csv"))){
                writer.WriteLine("in,out,x,z,yaw");
                for(int i=0;i<4;i++)for(int j=0;j<4;j++){
                    var input=data.roads[incoming[i]].points;
                    var output=data.roads[outgoing[j]].points;
                    var source=i==j?Vector2.Lerp(input[0],input[1],.55f):seeds[i];
                    var dest=i==j?Vector2.Lerp(output[output.Length-2],output[output.Length-1],.4f):seeds[j];
                    var stop=data.Pin(dest,"Triangle");stop.laneStop=true;
                    var path=data.Route(source,stop);
                    Require(path.Count>=6,$"missing turn {i}/{j}");
                    var trip=new GuidedPath(source,path);
                    Vector2 prev=source;
                    for(int n=0;n<trip.points.Count;n++){
                        var q=trip.points[n];float d=Vector2.Distance(prev,q);
                        int steps=Mathf.CeilToInt(d/.095f);
                        for(int k=1;k<=steps;k++){
                            float t=k/(float)steps;
                            var p=Vector2.Lerp(prev,q,t);
                            float yaw=trip.Yaw(n,(1-t)*d);
                            writer.WriteLine(System.FormattableString.Invariant($"{i},{j},{p.x:F5},{p.y:F5},{yaw:F7}"));
                        }
                        prev=q;
                    }
                }
            }
            Debug.Log("AMHERST Triangle 16 guided paths saved");
        }
        // A car-sized sweep along real routes, independent of render timing.
        IEnumerator MainStreetTour(){
            var from=new[]{new Vector2(-175,1575),new Vector2(-463,1574),new Vector2(-399,1649),new Vector2(-403,1500)};
            var dest=new[]{new Vector2(-182,1577),new Vector2(-465,1575),new Vector2(-398,1650),new Vector2(-404,1499),new Vector2(-328,1653)};
            using(var file=new System.IO.StreamWriter(System.IO.Path.Combine(TestFolder,"lanes.csv"))){
                file.WriteLine("start,end,x,z,yaw,y");
                for(int i=0;i<from.Length;i++)for(int j=0;j<dest.Length;j++){
                    if(i==j)continue;
                    var a=from[i];
                    if(i==0)a=data.LanePoint(4878,a,Vector2.left);
                    var b=data.Pin(dest[j],"Main Street survey");b.laneStop=true;
                    var plan=data.Route(a,b);Require(plan.Count>1,"no downtown route");
                    var trip=new GuidedPath(a,plan);
                    Vector2 prev=a;
                    for(int n=0;n<trip.points.Count;n++){
                        var q=trip.points[n];float d=Vector2.Distance(prev,q);
                        int steps=Mathf.Max(1,Mathf.CeilToInt(d/.114f));
                        for(int k=1;k<=steps;k++){
                            var t=k/(float)steps;
                            var at=Vector2.Lerp(prev,q,t);
                            file.WriteLine(System.FormattableString.Invariant($"{i},{j},{at.x:F4},{at.y:F4},{trip.Yaw(n,(1-t)*d):F6},{data.Height(at):F5}"));
                        }
                        prev=q;
                    }
                }
            }
            foreach(var p in new[]{(-180f,1577f),(-239f,1579f),(-301f,1584f),(-334f,1590f),(-361f,1593f),(-376f,1593f),(-364f,1593f)}){
                PlaceOnLane(p.Item1< -330?637:4878,p.Item1,p.Item2,p.Item1==-364?1:-1,0);
                yield return Settle(26);
                Require(street.name=="Main Street","Main Street lane "+player);
                Debug.Log($"AMHERST Main camera {p.Item1} {player} blocked {town.Blocked(player,.95f)}");
                yield return Shot("lane"+(int)(-p.Item1));
            }
            clearDay=false;LightingPreset();yield return Settle(25);
            yield return FrontView("evening",-285,1580,-356,1588,2.19f,53,2.74f);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return FrontView("rain",-339.6f,1587.5f,-395,1590,2.34f,54,2.47f);
        }
        void CheckOutdoorLots(){
            var file=Resources.Load<TextAsset>("LoopPlants");
            var lots=Newtonsoft.Json.Linq.JObject.Parse(file.text)["lots"];
            Resources.UnloadAsset(file);
            int n=0,hits=0,wrong=0,guards=0,trees=0;
            float worst=0;
            foreach(var landing in lots["stairs"]){
                float previous=0;
                int index=0;
                foreach(var row in landing["probes"]){
                    var p=new Vector2((float)row[0],(float)row[1]);
                    float y=data.Height(p)+town.WalkLift(p);
                    if(town.Blocked(p,.24f)){
                        Debug.Log($"AMHERST stair blocked {landing["id"]} {index} {p}");hits++;
                    }
                    if(Mathf.Abs(y-(float)row[2])>.016f){
                        Debug.Log($"AMHERST stair height {landing["id"]} {index} {p} {y} expected {row[2]}");wrong++;
                    }
                    if(index++>0)worst=Mathf.Max(worst,Mathf.Abs(previous-y));
                    previous=y;n++;
                }
            }
            foreach(var b in lots["rails"]){
                Require(town.Blocked(new Vector2((float)b[0],(float)b[1]),.24f),"guard collision");
                guards++;
            }
            foreach(var b in lots["trees"]){
                var root=new Vector2((float)b[1],(float)b[2]);
                Require(town.Blocked(root,.24f)&&town.HasYardTrunk(root),"trunk and collision "+b[0]);
                trees++;
            }
            var court=new Vector2(663.93f,-1154);
            Require(town.Blocked(new Vector2(656,-1151),.24f)&&!town.Blocked(court,.24f)&&
                Mathf.Abs(data.Height(court)+town.WalkLift(court)-(float)lots["court"]["y"])<.01f,"court surface");
            Debug.Log($"AMHERST outdoor lots {n} samples {hits} blocked {wrong} offsets {guards} barriers {trees} trunks max rise {worst:F3}");
            Require(hits==0&&wrong==0&&n>50&&guards>=50&&trees==5&&worst<.202f,"deck clearances");
        }
        // Material inspection uses the ordinary fair-weather lighting and the
        // same pavement wetness as full rain, without mist hiding distant faces.
        bool strollWetOnly;
        IEnumerator GableTour(){
            Require(auditTarget!=null&&testing,"GableTour requires an offscreen QA pass");
            mute=true;clearDay=true;LightingPreset();
            var input=System.Environment.GetEnvironmentVariable("AMHERST_VIEWS");
            bool amity=System.IO.Path.GetFileName(input)=="amity-views.csv";
            if(amity){
                yield return Settle();
                var f=FrontByName(JonesName);
                foreach(var address in new[]{JonesName,"43 Amity St","43 Amity Street"}){
                    OpenMap();typing=true;
                    foreach(char c in address)Listen(c);
                    Require(results.Count>0&&results[0].name==JonesName,"Jones lookup "+address);
                    FindStreet(results[0]);pin=previewPin;
                    Debug.Log($"AMHERST {address} via {pin.area} {tripLength:F1}m");
                    Require(pin.area==f.street&&selection==PinId&&tripLength>2500&&tripLength<6000,"Jones preview");
                    if(address=="43 Amity Street")break;
                    page=0;
                }
                yield return Settle(14);yield return Shot("route");
                Jump(selection);yield return Settle(30);
                Require(street.name==f.street&&!town.Blocked(player,.94f)&&Vector2.Distance(player,f.lane)<5,"Amity stop "+player);
                Require(Vector2.Dot(WorldData.Direction(heading+gaze),(f.door-player).normalized)>.999f,"Jones view");
                yield return Shot("parked");
                Vector2 PathAt(float v)=>f.door+new Vector2(.037991f,.999278f)*v;
                Require(town.Blocked(PathAt(-2),.25f),"Jones front wall");
                float previous=0,peak=0;
                for(int i=215;i>=5;i--){
                    var p=PathAt(.1f*i);
                    Require(!town.Blocked(p,.31f),"Jones path "+p);
                    float top=data.Height(p)+town.WalkLift(p);
                    if(i<215)peak=Mathf.Max(peak,Mathf.Abs(top-previous));
                    previous=top;
                }
                Debug.Log($"AMHERST Jones walk highest step {peak:F3}m top {previous:F3}m");
                Require(peak<.202f&&Mathf.Abs(previous-5.831f)<.005f,"Jones entry steps");
            }
            if(System.IO.Path.GetFileName(input)=="triangle-views.csv")RotaryPaths();
            bool woodlandViews=System.IO.Path.GetFileName(input)=="distance-views.csv";
            bool loopfront=System.IO.Path.GetFileName(input)=="loopfront-views.csv";
            if(loopfront){
                using var sha=System.Security.Cryptography.SHA256.Create();
                foreach(string name in new[]{"Cherry","LoopPlants","YardSurface"}){
                    var resource=Resources.Load<TextAsset>(name);
                    Require(resource!=null,"Missing "+name);
                    var hash=System.BitConverter.ToString(sha.ComputeHash(resource.bytes)).Replace("-","").ToLowerInvariant();
                    Debug.Log($"AMHERST loop resource {name} {hash}");
                    Resources.UnloadAsset(resource);
                }
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-strollDamp")>=0){
                Require(testing && weather==0 && rain==0f,"damp control must start in fair weather");
                strollWetOnly=true;
                yield return Settle(48);
                Require(town.StrollDampReady() && rain==0f,"damp material");
                Debug.Log("AMHERST Stroll damp active wet=1.000 rain=0.000");
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-strollRain")>=0){
                ChangeWeather(2);
                while(rain<1)yield return null;
                yield return Settle(48);
                Require(rain==1f,"stroll wet weather");
                Debug.Log("AMHERST Stroll rain active wet="+rain.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
            }
            foreach(var row in System.IO.File.ReadAllLines(input)){
                var args=row.Split(',');
                float At(int i)=>float.Parse(args[i],System.Globalization.CultureInfo.InvariantCulture);
                yield return FrontView(args[0],At(1),At(2),At(3),At(4),At(5),At(6),At(7));
                string plate=System.IO.Path.GetFileName(input);
                if(plate=="views.csv" && args[0].StartsWith("wild-") && At(5)<2) ExitLensCheck(args);
                if(plate=="exit.csv"||((plate=="3515.csv"||plate=="3515-extra.csv")&&At(5)<2)) ExitLensCheck(args);
                if(System.IO.Path.GetFileName(input)=="first-court.csv") CourtCheck(args[0]);
                if(plate=="east-court.csv") EastCourtCheck(args[0]);
                if(plate=="3515.csv"||plate=="grove-spur.csv")GroveWalk(args[0]);
                if(args[0]=="bank-2434")town.VerifyOrchardWalk();
                if(woodlandViews)town.AuditForest(args[0]);
                if(System.IO.Path.GetFileName(input).StartsWith("houseline-"))town.AuditHomes(args[0]);
            }
            if(System.IO.Path.GetFileName(input)=="first-court.csv")yield return CourtArrival();
            if(System.IO.Path.GetFileName(input)=="east-court.csv")yield return EastArrival();
            if(System.IO.Path.GetFileName(input)=="main-views.csv")yield return MainStreetTour();
            if(System.IO.Path.GetFileName(input)=="arcade-views.csv"){
                PlaceOnLane(637,-367,1593,1,0);
                yield return Settle(36);
                Require(street.name=="Main Street"&&!town.Blocked(player,.95f),"Town Hall traffic lane");
                yield return Shot("chase");
                var q=new Vector2(-359.876f,1603.98f);
                float last=0,step=0;
                for(int i=0;i<=14;i++){
                    var foot=q+new Vector2(0,-1.83f+i*.1f);
                    Require(!town.Blocked(foot,.29f),"Town Hall shelter access "+foot);
                    float y=data.Height(foot)+town.WalkLift(foot);
                    if(i>0)step=Mathf.Max(step,Mathf.Abs(y-last));
                    last=y;
                }
                Debug.Log($"AMHERST Town Hall shelter entrance step {step:F3} m");
                Require(step<.18f&&Mathf.Abs(last-2.029f)<.009f,"shelter walking surface");
                Require(town.Blocked(q+Vector2.up*.46f,.28f)&&town.Blocked(q+Vector2.left*1.8f,.28f),"bench and glass");
                Require(town.Blocked(new Vector2(-356.95f,1602.01f),.28f),"bus stop pole");
                Require(town.Blocked(new Vector2(-367.3f,1605.4f),.28f),"docked bicycle");
                yield return FrontView("docks",-369.9f,1602.4f,-364.1f,1605.18f,1.61f,44,.84f);
                yield return FrontView("inside",-359.9f,1603.5f,-325,1600,1.76f,57,5.1f);
                clearDay=false;LightingPreset();yield return Settle(30);
                yield return FrontView("evening",-367.5f,1601.6f,-347.6f,1603,1.74f,54,3.04f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",-362,1600.1f,-358.9f,1602.47f,1.73f,43,1.91f);
            }
            if(System.IO.Path.GetFileName(input)=="orchard-views.csv")CheckOutdoorLots();
            if(loopfront){
                ChangeWeather(3);yield return Settle(48);
                yield return FrontView("mist",683.5f,-1039.3f,659,-1042.7f,2.14f,60,1.28f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",679.1f,-1040.3f,670.3f,-1016.3f,1.73f,57,1.55f);
            }
            if(amity){
                clearDay=false;LightingPreset();yield return Settle(24);
                yield return FrontView("evening",-477.68f,1578.26f,-486,1548.42f,2.13f,53,5.68f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",-500.42f,1569.94f,-486.6f,1548.4f,1.74f,48,5.54f);
            }
            if(System.IO.Path.GetFileName(input)=="wayside-views.csv"){
                town.VerifyWayside();
                clearDay=false;LightingPreset();yield return Settle(24);
                yield return FrontView("lamp-evening",-104.917f,-336.949f,-96.759f,-339.437f,3.7f,49,7.74f);
                yield return FrontView("evening",-104.48f,-317,-94.55f,-347,1.94f,55,2.99f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",-104.48f,-317,-94.55f,-347,1.94f,55,2.99f);
            }
            if(System.IO.Path.GetFileName(input)=="reservoir-views.csv"){
                ChangeWeather(3);yield return Settle(48);
                yield return FrontView("mist",14321,11588,14201,11431,2.02f,61,4);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",2490,-3462,2661,-3618,1.8f,63,1.5f);
            }
            if(System.IO.Path.GetFileName(input)=="bridge-views.csv"){
                ChangeWeather(3);yield return Settle(48);
                yield return FrontView("mist",-2122.7f,687,-2116,613,2.06f,54,2.23f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",-2081.4f,635.9f,-2141,629,2.12f,57,5.78f);
            }
            if(System.IO.Path.GetFileName(input)=="triangle-views.csv"){
                ChangeWeather(3);yield return Settle(48);
                yield return FrontView("mist",-353.1f,905.3f,-354,937.6f,2.18f,58,1.06f);
                ChangeWeather(2);while(rain<1)yield return null;
                yield return FrontView("rain",-357,943,-333.6f,977.5f,2.48f,55,6.41f);
            }
        }
        IEnumerator PineTour(){
            clearDay=true;LightingPreset();
            yield return FrontView("pleasant",143,-2498,149,-2543,2.1f);
            yield return FrontView("fork",144,-2545,103,-2537,2.3f);
            yield return FrontView("trail",88,-2549,52,-2556,1.7f);
            yield return FrontView("brook",31,-2562,-13,-2583,1.81f);
            yield return FrontView("puffer",-54,-2604,-98,-2611,2.2f);
            yield return FrontView("bank",-109,-2610,-88,-2610,1.86f);
            yield return FrontView("garden",-138,-2609,-106,-2608,1.73f);
            yield return FrontView("curve",-178,-2621,-135,-2612,2.2f);
            yield return FrontView("slope",-218,-2649,-249,-2672,1.77f);
            yield return FrontView("west",-289,-2719,-327,-2764,2.08f);
            yield return FrontView("mill",-352,-2770,-327,-2765,1.87f);
            yield return FrontView("state",-450,-2596,-421,-2639,2.04f);
            yield return FrontView("shade",-615,-2386,-573,-2429,1.89f);
            yield return FrontView("return",-704,-2317,-724,-2295,2.41f);
            yield return FrontView("hollow",-477,-2332,-516,-2327,1.74f);
            yield return FrontView("pine",-545,-2322,-518,-2329,1.82f);
            yield return FrontView("yards",-314,-2372,-275,-2391,2.06f);
            yield return FrontView("walk",-195,-2434,-158,-2457,1.83f);
            yield return FrontView("east",4,-2502,67,-2523,2.25f);
            yield return FrontView("bend",232,-2570,302,-2572,2.72f);
            yield return FrontView("air-pine",142,-2479,133,-2543,81,47,0);
            yield return FrontView("air-hill",-75,-2493,-81,-2606,112,52,0);
            yield return FrontView("air-state",-289,-2700,-329,-2764,78,51,0);
            yield return FrontView("field",-468,-2332,-503,-2319,2.17f);
            yield return FrontView("furrows",-451,-2329,-441,-2295,1.78f);
            yield return FrontView("leverett",533,-3182,561,-3207,1.97f);
            yield return FrontView("bridge",552,-3203,576,-3207,2.28f);
            yield return FrontView("split",472,-2559,500,-2569,2.21f);
            yield return FrontView("state-walk",-713,-2309,-719,-2302,2.26f);
            clearDay=false;LightingPreset();
            yield return FrontView("sunset",-126,-2608,-161,-2614,2.1f);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return FrontView("rain",-67,-2607,-106,-2613,2.17f);
            ChangeWeather(3);while(rain>0)yield return null;
            yield return FrontView("fog",-480,-2332,-533,-2324,1.93f);
            Debug.Log("AMHERST Pine tour complete");
        }
    }
}
