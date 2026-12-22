using UnityEngine;

namespace Amherst {
    public sealed partial class Homecoming {
        // Park north test only, after streaming and before recording frames.
        // Exercise the same terrain, triangle contacts and obstacle queries
        // as walking. Keep the player and the car on their departure pose.
        void ParkFootCheck(){
            Vector2 P(float x,float south)=>new Vector2(x,south);
            int total=0,road=0;
            void Trace(string name,bool crossing,bool access,params Vector2[] points){
                int probes=0,raised=0,onRoad=0;
                float min=1,max=0,peakLift=0,peakStep=0,peakPair=0;
                float lastLift=0,lastTop=0,prevTop=0;
                for(int i=1;i<points.Length;i++){
                    var a=points[i-1];var b=points[i];
                    int count=Mathf.CeilToInt(Vector2.Distance(a,b)/.05f);
                    for(int j=i==1?0:1;j<=count;j++){
                        var p=j==count?b:Vector2.Lerp(a,b,(float)j/count);
                        var tile=town.Tile(p);
                        if(tile==null)Require(false,$"Village Park {name} tile missing at {p:F4}");
                        float lift=town.WalkLift(p),top=data.Height(p)+lift;
                        bool blocked=town.Blocked(p,.24f);
                        // Only segment two crosses open asphalt. Leave 10 cm
                        // at the edge for the dropped end of each ramp.
                        bool lane=crossing&&i==2&&j>2&&j<count-2;
                        bool lip=crossing&&(i==2||i==1&&j>=count-2||i==3&&j<=2);
                        bool contact=lift>=0&&lift<.136f&&float.IsFinite(top);
                        if(lane){
                            var c=tile.At(p);
                            contact&=lift<.001f&&c.r>=79&&c.r<=89&&c.g==86&&c.b==101;
                            onRoad++;
                        }else if(access){
                            // Eastern footway ties down to the land at x=130.
                            contact&=p.x<=127 ? Mathf.Abs(lift-.031f)<.0015f :
                                lift>=.004f&&lift<=.032f&&lift<=lastLift+.0005f;
                            if(p.x==130)contact&=Mathf.Abs(lift-.005f)<.0015f;
                        }else if(!lip)contact&=lift>.008f;
                        if(lift>.001f)raised++;
                        min=Mathf.Min(min,lift);max=Mathf.Max(max,lift);
                        if(probes>0){
                            peakLift=Mathf.Max(peakLift,Mathf.Abs(lift-lastLift));
                            peakStep=Mathf.Max(peakStep,Mathf.Abs(top-lastTop));
                        }
                        if(probes>1)peakPair=Mathf.Max(peakPair,Mathf.Abs(top-prevTop));
                        if(!contact||blocked||peakLift>.013f||peakStep>.018f||peakPair>.03f)
                            Require(false,$"Village Park {name} at {p:F4} lift={lift:F5} prior={lastLift:F5} blocked={blocked} step={peakStep:F5} pair={peakPair:F5} road={lane}");
                        lastLift=lift;prevTop=lastTop;lastTop=top;probes++;
                    }
                }
                Require(raised>0&&(!crossing||onRoad>240),$"Village Park {name} missing walk or crossing");
                if(!crossing)Require(raised==probes,$"Village Park {name} missing walk contact");
                Debug.Log($"AMHERST Park walk {name} probes={probes} raised={raised} lane={onRoad} lift={min:F4}..{max:F4} maxLiftDelta={peakLift:F5} step5cm={peakStep:F5} step10cm={peakPair:F5}");
                total+=probes;road+=onRoad;
            }
            Trace("west",false,false,
                P(-59.926f,-543.8f),P(-60.01f,-541.55f),P(-60.079f,-539.53f),
                P(-60.338f,-538.615f),P(-61.154f,-536.738f),P(-62.752f,-533.57f),
                P(-64.151f,-530.646f),P(-65.661f,-520.376f),P(-67.748f,-510.173f),
                P(-67.96f,-506.521f),P(-67.89f,-504.681f),P(-67.38f,-501.4f),
                P(-67.17f,-500.073f),P(-67.7f,-495.23f));
            Trace("east",false,false,
                P(-40.934f,-577.87f),P(-41.902f,-573.944f),P(-41.215f,-568.886f),
                P(-40.71f,-564.968f),P(-42.476f,-552.795f),P(-43.677f,-545.392f),
                P(-44.545f,-539.606f),P(-44.522f,-537.267f),P(-44.52f,-535.73f));
            Trace("main",true,false,
                P(-60.16f,-539.534f),P(-59.142f,-539.359f),P(-45.675f,-536.894f),P(-44.52f,-536.66f));
            Trace("leg",true,false,
                P(-44.52f,-536.66f),P(-44.779f,-535.217f),P(-48.057f,-522.832f),
                P(-47.937f,-521.914f),P(-48.263f,-519.738f),P(-48.583f,-517.268f),
                P(-48.909f,-514.223f),P(-49.764f,-507.374f));
            Trace("branch",false,false,
                P(-47.937f,-521.914f),P(-46.23f,-521.86f),P(-45.12f,-521.696f),
                P(-42.1f,-521.27f),P(-38.5f,-520.904f));
            // Midpoints of both measured 497 walk edges at the union
            // of their x stations, including the tie, tile seam and runout.
            Trace("access",false,true,
                P(-38.5f,-520.904f),P(-37f,-520.6216f),P(-30f,-519.807f),
                P(-12f,-517.821f),P(0f,-516.524f),P(8f,-515.6593f),P(9f,-515.5512f),
                P(24f,-513.9649f),P(25f,-513.8617f),P(40f,-512.2523f),
                P(41f,-512.1478f),P(52.5f,-510.9155f),P(53.25f,-510.8477f),
                P(56.58f,-510.4847f),P(59f,-509.908f),P(70f,-508.651f),
                P(85f,-507.036f),P(100f,-505.486f),P(105f,-504.9827f),
                P(115f,-503.9777f),P(119.56f,-503.5043f),P(127f,-502.7145f),
                P(130f,-502.396f));
            foreach(var p in new[]{P(-41.23792f,-548.5346f),P(-68.91973f,-504.48357f)}){
                float lift=town.WalkLift(p);
                Require(Mathf.Abs(lift-.085f)<.001f&&town.Blocked(p,.02f),
                    $"Village Park boarding pole contact {p:F4} lift={lift:F5}");
            }
            Require(total>6300&&road>510,"Village Park incomplete walk traversal");
            Debug.Log($"AMHERST Village Park foot checks passed samples={total} asphalt={road} platforms=2");
            ParkVehicleCheck();
            query=VillageStop;
            SearchStreets();
            Require(results.Count>0&&results[0].name==VillageStop,"Village Park map result");
            FindStreet(results[0]);
            Require(selection==PinId&&previewPin.name==VillageStop&&previewPin.laneStop&&
                Vector2.Distance(previewPin.position,new Vector2(-58.8f,-505f))<2f&&
                WorldData.Direction(previewPin.heading).y<-.9f,"Village Park pin placement");
            Debug.Log($"AMHERST Village Park found on map {previewPin.position}");
        }
    }
}
