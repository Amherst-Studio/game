#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    sealed class ZFight179 {
        internal static readonly bool Enabled=Valley.Probe("-fronts128Probe");
        readonly List<(int pane,int axis,float depth,Rect rect,bool before)> panels=new();
        internal Vector3Int before,after;
        // F128 is in millimeters. Count the whole quad once, including opposed jamb faces.
        internal void Record(int pane,Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool raw){
            var lo=Vector3.Min(Vector3.Min(a,b),Vector3.Min(c,d));
            var hi=Vector3.Max(Vector3.Max(a,b),Vector3.Max(c,d));
            int axis=lo.x==hi.x?0:lo.y==hi.y?1:lo.z==hi.z?2:-1;
            if(axis<0)return;
            int x=(axis+1)%3,y=(axis+2)%3;
            var r=Rect.MinMaxRect(lo[x],lo[y],hi[x],hi[y]);
            if(r.width*r.height<=200000)return;
            foreach(var p in panels){
                if(p.before!=raw||p.pane!=pane||p.axis!=axis||Mathf.Abs(p.depth-lo[axis])>=5)continue;
                float w=Mathf.Min(r.xMax,p.rect.xMax)-Mathf.Max(r.xMin,p.rect.xMin);
                float h=Mathf.Min(r.yMax,p.rect.yMax)-Mathf.Max(r.yMin,p.rect.yMin);
                if(w<=0||w*h<=200000)continue;
                int kind=axis==2?0:p.depth==lo[axis]?1:2;
                if(raw)before[kind]++;else after[kind]++;
            }
            panels.Add((pane,axis,lo[axis],r,raw));
        }

        internal struct Front {
            internal Vector3 center,normal;
            internal float half,height,key;
            internal string kind;
            internal bool glass;
        }
        internal readonly List<Front> fronts=new();
        readonly Dictionary<(Vector3,Vector3,string),Vector3> halves=new();
        // Landmark triangles have separate vertices. Join the two halves by their diagonal.
        internal void Triangle(Vector3 a,Vector3 b,Vector3 c,string kind,bool glass,float key){
            if((a-b).sqrMagnitude>(a-c).sqrMagnitude)(b,c)=(c,b);
            if((b-c).sqrMagnitude>(a-c).sqrMagnitude)(a,b)=(b,a);
            if(a.y>c.y)(a,c)=(c,a);
            float h=c.y-a.y;
            if(h<.02f||Mathf.Min(Mathf.Abs(b.y-a.y),Mathf.Abs(b.y-c.y))>.001f)return;
            var u=c-a;u.y=0;
            float w=u.magnitude;
            if(w*h<=.2f)return;
            var end=b.y-a.y<h*.5f?c:a;
            if(Mathf.Abs(b.x-end.x)+Mathf.Abs(b.z-end.z)>.001f)return;
            var id=(a,c,kind);
            if(!halves.TryGetValue(id,out var other)){halves[id]=b;return;}
            if((b+other-a-c).sqrMagnitude>.000004f)return;
            halves.Remove(id);
            fronts.Add(new Front{center=(a+c)*.5f,normal=new Vector3(u.z,0,-u.x)/w,
                half=w*.5f,height=h*.5f,kind=kind,glass=glass,key=key});
        }
        internal void Finish(){halves.Clear();halves.TrimExcess();panels.Clear();}
    }

    sealed partial class FabricBuilt {
        internal readonly Fronts128Fits fronts128Fits=ZFight179.Enabled?new Fronts128Fits():null;
        internal readonly ZFight179 zFight179=ZFight179.Enabled?new ZFight179():null;
        internal int view132Prints,view133Kicks,view139Slots;
        internal Vector3 view139Goods,view139Panel,view139Normal;
    }

    // The loader still knows which shop owns each quad before the page combines them.
    sealed class Fronts128Fits {
        static readonly Dictionary<Vector2Int,Fronts128Fits> pages=new();
        readonly List<(Vector2 shop,Vector2 center)> panes=new();
        bool deliberate;

        internal void Record(Vector2Int cell,Vector2 shop,Vector2 center){
            lock(pages){
                pages[cell]=this;
                panes.Add((shop,center));
            }
        }

        internal static int Count(Vector2 at,int quads){
            lock(pages){
                if(!pages.TryGetValue(WorldData.Cell(at),out var page))return quads==0?0:-2;
                if(page.deliberate)quads++;
                if(page.panes.Count!=quads)return -2;
                // Pick the closest pane, then include every face of its shop.
                float best=float.PositiveInfinity;
                Vector2 shop=default;
                foreach(var pane in page.panes){
                    float distance=(pane.center-at).sqrMagnitude;
                    if(distance<best){best=distance;shop=pane.shop;}
                }
                int count=0;
                foreach(var pane in page.panes)if(pane.shop.Equals(shop))count++;
                return count;
            }
        }

        internal static bool Matches(int actual,int expected)=>actual==expected;

        internal static bool RejectsPane(Neighborhood town,Vector2 at){
            lock(pages){
                var cell=WorldData.Cell(at);
                if(pages.ContainsKey(cell))return false;
                try{
                    var control=new Fronts128Fits{deliberate=true};
                    control.Record(cell,at,at);
                    int actual=town.Fronts128Panes(at);
                    return actual==1&&!Matches(actual,0);
                }finally{pages.Remove(cell);}
            }
        }
    }

    public sealed partial class Neighborhood {
        internal int Fronts128Panes(Vector2 at){
            if(!fabricLive.TryGetValue(WorldData.Cell(at),out var live)||!live.nearShown||!live.nearMesh)return -1;
            int slot=Shops12Book.First+Shops12Book.Fronts128Glass;
            int index=Array.IndexOf(live.nearSlots,slot);
            int quads=index<0?0:(int)live.nearMesh.GetIndexCount(index)/6;
            if(quads>0&&!fabricShown[slot])return -3;
            return Fronts128Fits.Count(at,quads);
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
                ("awnings",new(-352.2f,1079.5f),new(-347.77f,1084.13f),10),
                ("pottery",new(-341.6f,1024.0f),new(-337.18f,1021.1f),2),
                ("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),7)
            };
            foreach(var stop in stops){
                var direction=(stop.aim-stop.eye).normalized;
                // Point the headlights away from the glass.
                Teleport(stop.eye-direction*5,Mathf.Atan2(-direction.x,direction.y));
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
                        ready&=Fronts128Fits.Matches(town.Fronts128Panes(stop.aim),stop.panes);
                        quiet=ready?quiet+1:0;
                    }
                    string name="fronts128-"+stop.name+(night==0?"-day":"-night");
                    yield return new WaitForEndOfFrame();
                    var image=CaptureView();
                    Require(image!=null,name+" capture");
                    try{
                        File.WriteAllBytes(Path.Combine(dir,name+".png"),image.EncodeToPNG());
                    }finally{Destroy(image);}
                    int actual=town.Fronts128Panes(stop.aim);
                    Require(actual!=-1,name+" page unloaded");
                    Require(actual!=-2,name+" fitted panes disagree with page glass");
                    Require(actual!=-3,name+" glass material missing");
                    Require(Fronts128Fits.Matches(actual,stop.panes),name+" expected "+stop.panes+" fitted panes, got "+actual);
                    Require(quiet==28,name+" timed out");
                    if(stop.panes==0&&night==0){
                        Require(Fronts128Fits.RejectsPane(town,stop.aim),name+" missed deliberate fit");
                        Require(town.Fronts128Panes(stop.aim)==0,name+" fit left behind");
                    }
                    Debug.Log("PROBE PASS "+name+" hour "+Valley.Hour);
                }
            }
            ReleaseCamera();
        }
    }
}
#endif
