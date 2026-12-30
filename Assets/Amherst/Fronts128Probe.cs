#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        internal int Fronts128Panes(Vector2 at){
            if(!fabricLive.TryGetValue(WorldData.Cell(at),out var live)||!live.nearShown||!live.nearMesh)return -1;
            int slot=Shops12Book.First+Shops12Book.Fronts128Glass;
            int index=Array.IndexOf(live.nearSlots,slot);
            if(index<0||!fabricShown[slot])return 0;
            return (int)live.nearMesh.GetIndexCount(index)/6;
        }
    }

    public sealed partial class Homecoming {
        // -amherstTest -detail -fronts128Probe. Repeat each camera after dark.
        IEnumerator Fronts128Probe(){
            Require(!Valley.Headless,"fronts128 needs graphics");
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            mute=true;
            var stops=new (string name,Vector2 eye,Vector2 aim,int panes)[]{
                ("pleasant-original",new(-394,1535),new(-387.2f,1532.3f),0),
                ("main-original",new(-368,1588),new(-374.7f,1580.4f),0),
                ("main-east",new(139.0f,1602.4f),new(133.65f,1599.24f),5),
                ("awnings",new(-352.2f,1079.5f),new(-347.77f,1084.13f),12),
                ("pottery",new(-341.6f,1024.0f),new(-337.18f,1021.1f),12),
                ("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),7)
            };
            foreach(var stop in stops){
                var direction=(stop.aim-stop.eye).normalized;
                Teleport(stop.eye-direction*5,Mathf.Atan2(direction.x,-direction.y));
                page=0;
                var eye=data.World(stop.eye,1.65f);
                var aim=data.World(stop.aim,stop.name=="brick"?1.38f:1.83f);
                HoldCamera(eye,aim,53);
                for(int night=0;night<2;night++){
                    float hour=night==0?13:21;
                    Valley.RequestHour(hour,true);
                    int quiet=0;
                    double limit=Time.realtimeSinceStartupAsDouble+40;
                    while(quiet<28&&Time.realtimeSinceStartupAsDouble<limit){
                        yield return null;
                        bool ready=town.Queued==0&&Mathf.Abs(Valley.Hour-hour)<.15f;
                        if(stop.panes!=0)ready&=town.Fronts128Panes(stop.aim)==stop.panes;
                        quiet=ready?quiet+1:0;
                    }
                    string name="fronts128-"+stop.name+(night==0?"-day":"-night");
                    yield return new WaitForEndOfFrame();
                    var image=CaptureView();
                    Require(image!=null,name+" capture");
                    try{
                        File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                    Require(quiet==28,name+" timed out, page panes "+town.Fronts128Panes(stop.aim));
                    Debug.Log("PROBE PASS "+name+" hour "+Valley.Hour);
                }
            }
            ReleaseCamera();
        }
    }
}
#endif
