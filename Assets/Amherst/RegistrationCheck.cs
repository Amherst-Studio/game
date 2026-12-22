using UnityEngine;
using System.Collections;

namespace Amherst {
    public sealed partial class Homecoming {
        // Reference points in each clipped part of the town bituminous footways.
        // Test the streamed collision and ground sampling in the shipped player.
        // Optional Mac test input only. Measure against live streamed
        // geometry, including the parts which cross a tile boundary.
        void FrontageWalk(string file){
            var origin=new Vector2(9999,9999);
            var lots=new System.Collections.Generic.HashSet<int>();
            int cars=0,steps=0,failures=0;
            foreach(var row in System.IO.File.ReadLines(file)){
                var data=row.Split(',');
                float Read(int i)=>float.Parse(data[i],System.Globalization.CultureInfo.InvariantCulture);
                var p=new Vector2(Read(1),Read(2));
                if(Vector2.Distance(p,origin)>90){Place(p,0);origin=p;}
                if(data[3]=="car"){
                    Require(town.Tile(p)!=null&&town.Blocked(p,.1f),"missing driveway vehicle at "+p);
                    cars++;continue;
                }
                float lift=town.WalkLift(p);
                bool blocked=town.Blocked(p,.24f);
                if(blocked||Mathf.Abs(lift-.036f)>.001f){
                    if(++failures<=12)Debug.Log($"AMHERST walk {row} blocked={blocked} lift={lift:F4}");
                }
                lots.Add(int.Parse(data[0]));steps++;
            }
            Require(steps>=1800&&lots.Count==66&&cars==22&&failures==0,$"front walk {steps} samples, {failures} failures");
            Debug.Log($"AMHERST tested {lots.Count} private walks, {steps} clear steps, {cars} parked cars solid");
        }
        // Driveway to Chestnut in a single on-foot session. Take 5 cm
        // steps using the same collision tests as ordinary player movement.
        IEnumerator SchoolPath(){
            Require(testing&&auditTarget!=null,"isolated school path test");
            var lines=System.IO.File.ReadAllLines(System.Environment.GetEnvironmentVariable("AMHERST_WALK_TEST"));
            var culture=System.Globalization.CultureInfo.InvariantCulture;
            Vector2 Point(string line){
                var q=line.Split(',');
                return new Vector2(float.Parse(q[0],culture),float.Parse(q[1],culture));
            }
            Require(lines.Length>=70&&Vector2.Distance(Point(lines[0]),new Vector2(39,209))<1,"school path source");
            bool reverse=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-returnWalk")>=0;
            if(reverse)System.Array.Reverse(lines);
            var target=reverse?new Vector2(38.81f,209.2f):new Vector2(352.6f,769.59f);
            clearDay=true;mute=true;LightingPreset();
            Place(Point(lines[0]),3.14f);
            parked=new Vector2(59.6f,300);walking=true;
            yield return Settle(24);
            if(reverse){
                ChangeWeather(2);
                while(rain<1)yield return null;
            }
            int steps=0,raised=0;
            float length=0,largest=0,untilStream=0;
            float Level()=>data.Height(player)+town.WalkLift(player);
            float last=Level();
            for(int k=1;k<lines.Length;k++){
                var end=Point(lines[k]);
                while(Vector2.Distance(player,end)>.034f){
                    var before=player;
                    heading=WorldData.Heading(end-player);
                    bool running=Held(UnityEngine.InputSystem.Key.LeftShift)||Held(UnityEngine.InputSystem.Key.RightShift);
                    Walk(.05f/FootSpeed(running),1,0);
                    float move=Vector2.Distance(player,before);
                    Require(steps<18000&&move>.02f,"path obstructed at "+player+" toward "+end+" section "+k);
                    length+=move;untilStream-=move;steps++;
                    float top=Level();
                    if(town.WalkLift(player)>.015f)raised++;
                    if(Mathf.Abs(top-last)>largest)largest=Mathf.Abs(top-last);
                    Require(Mathf.Abs(top-last)<.195f,"path riser "+player+" "+(top-last));
                    last=top;
                    if(untilStream<=0){
                        town.Stream(player);Pose(.1f);untilStream=11;
                        yield return Settle(2);
                    }
                }
                if(k==5||k==19||k==37||k==50||k==62||k==lines.Length-1){
                    Pose(1);yield return Settle(10);yield return Shot("section-"+k);
                    Debug.Log($"AMHERST school walk {k} at {player} travelled {length:F1} m");
                }
            }
            Require(length>801&&length<817&&Vector2.Distance(player,target)<1,"school path endpoint");
            Debug.Log($"AMHERST school path passed {length:F2}m {steps} steps {raised} raised largest change {largest:F4}m");
        }
        // Sample the on-disk boxes from the drive, inside the closed garage,
        // and across the short connector wall. Local coordinates are measured
        // independently of the generated collider positions.
        void CheckHomeDrive(){
            Vector2 Local(float u,float v){
                const float a=-2.851f;
                return new Vector2(662+u*Mathf.Cos(a)-v*Mathf.Sin(a),-1016+u*Mathf.Sin(a)+v*Mathf.Cos(a));
            }
            Require(town.Tile(Local(-9.92f,1.1f))!=null,"garage tile loaded");
            Require(!town.Blocked(Local(-9.3f,4.2f),.4f)&&!town.Blocked(Local(-9.3f,1.1f),.38f),"recessed garage apron");
            Require(town.Blocked(Local(-5.4f,.84f),.12f),"solid garage connector");
            Require(town.Blocked(Local(-12.82f,-2f),.1f)&&!town.Blocked(Local(-13.42f,-2f),.14f),"outer gable wall");
            for(int lane=-1;lane<=1;lane++){
                float u=-9.92f+lane*1.73f;
                Require(town.Blocked(Local(u,.2f),.12f),"garage wall");
                for(int i=0;i<=32;i++){
                    var axle=Local(u,1.11f+i*.27f);
                    Require(!town.Blocked(axle,.38f)&&FrontDeck(axle)<.01f,"garage and apron clear across both bays");
                }
            }
            Require(town.Blocked(Local(-6.41f,6.65f),.14f),"gallery end rail");
            Require(!town.Blocked(Local(2.7f,-7.62f),.32f)&&town.Blocked(Local(1.3f,-7.62f),.16f),"deck stair gate");
            Require(FrontDeck(Local(2.7f,-6))>.11f,"deck floor");
            Debug.Log("AMHERST home 99 garage approaches clear, connector and outside wall solid, gallery and deck passed");
        }
        IEnumerator LaneWalk(){
            Place(new Vector2(677.22f,-1038.06f),0);
            CheckHomeDrive();
            string probes=System.Environment.GetEnvironmentVariable("AMHERST_WALK_TEST");
            if(!string.IsNullOrEmpty(probes)){
                FrontageWalk(probes);
                // Sample the actual central tread surfaces of the rotated entry.
                // These are absolute elevations, not offsets from a shared plane.
                var steps=new[]{
                    new Vector3(498.225f,-7.83154f,-1152.119f),
                    new Vector3(498.460f,-7.96254f,-1152.295f),
                    new Vector3(498.695f,-8.09354f,-1152.472f)
                };
                Place(new Vector2(495,-1150),0);
                foreach(var step in steps){
                    var q=new Vector2(step.x,step.z);
                    float actual=data.Height(q)+town.WalkLift(q);
                    Debug.Log($"AMHERST Cherry tread {q:F3} floor {actual:F4} reference {step.y:F4}");
                    Require(Mathf.Abs(actual-step.y)<.025f,"Cherry Lane step "+q);
                }
            }
            clearDay=true;LightingPreset();
            var checks=new Vector2[]{
                new Vector2(719.147f,-1088.144f), // 2442
                new Vector2(717.075f,-1054.754f), // 2433
                new Vector2(702.932f,-1108.235f), // 2450
                new Vector2(690.550f,-1033.718f), // 2431
                new Vector2(655.853f,-1106.703f), // 2451
                new Vector2(653.241f,-1042.836f), // 2434
                new Vector2(639.329f,-1077.634f), // 2445
                new Vector2(637.606f,-1099.072f), // 2446
                new Vector2(573.581f,-1116.646f), // 2458
                new Vector2(509.172f,-1165.241f), // 2464
                new Vector2(498.323f,-1106.715f), // 1986
                new Vector2(462.419f,-1104.786f), // 1987
                new Vector2(444.972f,-1276.999f), // 2040
                new Vector2(406.022f,-1390.174f), // 2061
                new Vector2(354.587f,-1399.225f), // 2062
                new Vector2(298.601f,-1596.858f), // 2617
                new Vector2(297.462f,-1408.313f), // 2071
                new Vector2(291.773f,-1550.967f), // 2158
                new Vector2(284.822f,-1503.525f), // 2113
                new Vector2(277.147f,-1449.263f), // 2086
                new Vector2(264.781f,-1601.245f), // 2618
                new Vector2(233.021f,-1418.266f), // 2074
            };
            var fixtures=new Vector2[]{
                new Vector2(390.117f,-1291.501f), // 3781
                new Vector2(114.986f,-1476.230f), // 3934
                new Vector2(138.270f,-1432.557f), // 4090
                new Vector2(717.487f,-1050.374f), // 4563
                new Vector2(688.595f,-1099.550f), // 7477
                new Vector2(687.796f,-1097.970f), // 4685
                new Vector2(628.069f,-1106.024f), // 4566
                new Vector2(569.846f,-1114.611f), // 4565
                new Vector2(527.106f,-1140.974f), // 4564
                new Vector2(526.804f,-1138.275f), // 4684
                new Vector2(460.926f,-1360.225f), // 2579
                new Vector2(444.714f,-1234.783f), // 2727
                new Vector2(380.799f,-1259.234f), // 3786
                new Vector2(356.309f,-1396.224f), // 2729
                new Vector2(353.188f,-1121.677f), // 2737
                new Vector2(310.551f,-1297.407f), // 3783
                new Vector2(292.849f,-1298.107f), // 2738
                new Vector2(271.221f,-1410.696f), // 3931
                new Vector2(270.603f,-1624.448f), // 4561
                new Vector2(269.778f,-1621.914f), // 4711
                new Vector2(189.153f,-1425.112f), // 3937
                new Vector2(158.009f,-1429.510f), // 3932
                new Vector2(155.184f,-1479.369f), // 3935
                new Vector2(153.482f,-1514.925f), // 3936
                new Vector2(150.366f,-1571.397f), // 5281
                new Vector2(116.350f,-1607.603f), // 5285
                new Vector2(110.251f,-1450.637f), // 3933
                new Vector2(72.819f,-1326.407f), // 2728
                new Vector2(70.482f,-1623.473f), // 5286
                new Vector2(17.817f,-1633.939f), // 6091
            };
            Vector2 origin=new Vector2(9999,9999);
            foreach(var p in checks){
                if(Vector2.Distance(origin,p)>95){Place(p,0);origin=p;}
                float y=town.WalkLift(p);
                Require(!town.Blocked(p,.24f)&&Mathf.Abs(y-.031f)<.001f,"footway "+p+" height "+y);
            }
            foreach(var p in fixtures){
                if(Vector2.Distance(origin,p)>95){Place(p,0);origin=p;}
                Require(town.Tile(p)!=null&&town.Blocked(p,.08f),"fixture "+p);
            }
            Debug.Log($"AMHERST sidewalks {checks.Length} clear and grounded, {fixtures.Length} fixture centres solid");
            // Fixed reference coordinates, independent of the mesh decoder.
            // Trace three paths across each new landing, down to the gutter.
            var landings=new Vector2[]{
                new Vector2(281.6080f,-1412.9080f),new Vector2(277.4760f,-1413.5510f),new Vector2(281.6417f,-1413.1245f),new Vector2(277.5096f,-1413.7668f), // 2071
                new Vector2(272.8550f,-1414.2690f),new Vector2(271.0590f,-1414.5480f),new Vector2(272.8886f,-1414.4850f),new Vector2(271.0926f,-1414.7642f), // 2071
                new Vector2(286.1260f,-1577.7460f),new Vector2(286.3380f,-1579.1890f),new Vector2(286.3442f,-1577.7139f),new Vector2(286.5554f,-1579.1571f), // 2618
                new Vector2(287.7150f,-1538.6520f),new Vector2(287.5490f,-1537.5210f),new Vector2(287.4976f,-1538.6839f),new Vector2(287.3311f,-1537.5530f), // 2158
                new Vector2(295.7260f,-1593.2490f),new Vector2(295.2320f,-1589.7040f),new Vector2(295.5069f,-1593.2795f),new Vector2(295.0145f,-1589.7343f), // 2617
                new Vector2(633.0600f,-1090.3990f),new Vector2(631.3920f,-1091.2050f),new Vector2(633.4078f,-1091.1187f),new Vector2(631.6942f,-1091.8303f), // 2445
                new Vector2(634.7520f,-1098.6900f),new Vector2(636.4940f,-1097.9660f),new Vector2(634.6688f,-1098.4899f),new Vector2(636.4110f,-1097.7664f), // 2446
            };
            int contacts=0;
            for(int i=0;i<landings.Length;i+=4){
                Place(landings[i],0);
                for(int lane=1;lane<=3;lane++){
                    float t=.25f*lane;
                    var a=Vector2.Lerp(landings[i],landings[i+1],t);
                    var b=Vector2.Lerp(landings[i+2],landings[i+3],t);
                    float previous=.032f;
                    for(int j=1;j<16;j++){
                        var p=Vector2.Lerp(a,b,j/16f);
                        float lift=town.WalkLift(p);
                        Require(!town.Blocked(p,.19f)&&lift<=previous+.0004f&&Mathf.Abs(lift-(.031f-.024f*j/16))<.0017f,
                            $"Landing {i/4} at {p:F4} unexpected lift {lift:F5}");
                        previous=lift;
                        contacts++;
                    }
                }
            }
            Debug.Log($"AMHERST pavement {contacts} clear and descending landing samples");
            // Three wheel paths beside the 2009 south pavement return. Check
            // the actual streamed material with the same rule as Handling.
            var curb=new Vector2[]{
                new Vector2(635.6279f,-1090.1837f),new Vector2(636.7570f,-1089.4945f),new Vector2(637.7551f,-1088.4286f),
                new Vector2(638.5905f,-1087.1067f),new Vector2(639.4310f,-1085.9677f),new Vector2(640.1621f,-1084.8160f),
                new Vector2(640.7299f,-1083.5764f),new Vector2(641.1550f,-1082.2796f),new Vector2(641.4629f,-1080.9500f),
                new Vector2(641.8588f,-1079.5882f),new Vector2(642.3146f,-1078.2021f),new Vector2(642.6744f,-1076.8146f),
                new Vector2(642.7978f,-1075.4943f)
            };
            Place(curb[0],0);
            int wheelContacts=0;
            for(int j=1;j<curb.Length;j++){
                Vector2 dir=(curb[j]-curb[j-1]).normalized;
                foreach(float offset in new[]{.48f,1.3f,2.05f})for(int k=0;k<16;k++){
                    var p=Vector2.Lerp(curb[j-1],curb[j],(k+.5f)/16f)+offset*new Vector2(dir.y,-dir.x);
                    Color32 c=town.Tile(p).At(p);
                    Require(!town.Blocked(p,.22f)&&!(c.a!=2&&(c.g>c.b*1.35f||c.r>c.b*1.46f)),
                        $"Loose patch or obstacle on south return {p:F4} {c}");
                    wheelContacts++;
                }
            }
            Debug.Log($"AMHERST south return {wheelContacts} paved wheel samples");
            // Sample every 25 cm between the roadside and outer rails.
            Place(new Vector2(312,-1406.3438f),0);
            float[] path={-1409.7043f,-1409.0899f,-1408.4908f,-1407.9471f,-1407.4788f,
                -1406.9661f,-1406.3438f,-1405.5941f,-1404.8216f,-1404.1014f,
                -1403.4362f,-1402.8047f,-1402.1627f,-1401.5172f,-1400.889f};
            int sampled=0;
            for(int k=0;k<=(path.Length-1)*16;k++){
                int v=Mathf.Min(path.Length-2,k/16);
                var point=new Vector2(288+k*.25f,Mathf.Lerp(path[v],path[v+1],k/16f-v));
                Require(!town.Blocked(point,.35f)&&Mathf.Abs(town.WalkLift(point)-.031f)<.001f,"rail walk "+point);
                sampled++;
            }
            foreach(var p in new[]{new Vector2(321.792f,-1415.034f),new Vector2(315.111f,-1407.31f),new Vector2(316.368f,-1404.115f)})
                Require(town.Blocked(p,.10f),"missing railing at "+p);
            Debug.Log($"AMHERST verified {sampled} steps between the rails");
            IEnumerator Street(string name,float x,float z,float X,float Z,float fov=54,float h=1.67f,float target=.43f){
                Vector2 p=new Vector2(x,z),q=new Vector2(X,Z);
                Place(p,WorldData.Heading(q-p));page=3;
                walking=onFootView=true;parked=data.stops[1].position;Pose(1);
                lens.transform.position=data.World(p,h+town.WalkLift(p));
                lens.transform.LookAt(data.World(q,target));lens.fieldOfView=fov;
                yield return Settle(26);yield return Shot(name);page=0;
            }
            yield return Street("welcome",688.15f,-1033.37f,667,-1038);
            yield return Street("mail",653.24f,-1042.84f,672,-1033);
            yield return Street("outbound",639.05f,-1081.56f,617,-1097);
            yield return Street("upper",703.64f,-1107.75f,684,-1097);
            yield return Street("corner",573.58f,-1116.65f,530,-1136,48,1.68f,.94f);
            yield return Street("lamps",509.17f,-1165.24f,531,-1139,54,1.74f,1.8f);
            yield return Street("curve",443.53f,-1262.90f,449,-1303);
            yield return Street("homeward",297.46f,-1408.31f,337,-1402,48);
            yield return Street("rail",328,-1403.4362f,302,-1407.81f,54,1.53f,.81f);
            yield return Street("overlook",295,-1414,316,-1405,50,3.1f,.64f);
            yield return Street("toward-weaver",350,-1405,302,-1414,50,1.88f,.64f);
            yield return Street("across",229.76f,-1418.84f,274,-1418,48,1.68f,1.38f);
            yield return Street("uphill",275.86f,-1439.65f,282,-1480);
            yield return Street("circle",292.91f,-1620.45f,270,-1619);
            yield return Street("valley",110,-1604,148,-1571,55,2.16f,2.9f);
            clearDay=false;LightingPreset();
            yield return Street("sunset-turn",634.4f,-1092.8f,641,-1083,53,1.56f,.29f);
            yield return Street("golden",688.15f,-1033.37f,667,-1038);
            ChangeWeather(2);while(rain<1)yield return null;
            yield return Street("wet-turn",640,-1081.42f,637,-1092,58,1.6f,.19f);
            yield return Street("shower",688.15f,-1033.37f,667,-1038);
            Debug.Log("AMHERST walking tour complete");
        }
    }
}
