#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst {
    sealed partial class FabricBuilt {
        internal int view132Prints;
    }

    // Keep the evidence with the worker's page until that page is actually uploaded.
    struct View132Survey {
        internal int green,dry,edge,invalid,paint,road;
        internal Vector2 shoulder,stripe;
        internal void Lawn(float mix){
            if(mix>=.08f&&mix<.20f)green++;
            if(mix>.44f&&mix<.85f)dry++;
        }
        internal void Shoulder(Vector2 p,Color32 from,Color32 to,float gap){
            int loss=from.r-to.r;
            if(loss<0||loss>from.r*.48f+.5f||from.b!=to.b||to.g<from.g||to.a<from.a||
                loss!=to.g-from.g+to.a-from.a)invalid++;
            if(gap<.5f&&to.a-from.a>=28){
                if(edge==0)shoulder=p;
                edge++;
            }
        }
        internal void Lane(Vector2 p,bool marking,float delta){
            if(!marking){
                if(Mathf.Abs(delta)>.06f)road++;
            }else if(delta>.16f){
                if(paint==0)stripe=p;
                paint++;
            }
        }
    }

    public sealed partial class Neighborhood {
        internal View132Survey view132Total;
        internal Vector2Int view132PaintCell;
        internal static readonly Vector2 View132Campus=new(-175.45f,2184.03f);
        int view132Main,view132West,view132Brick;
        void View132Publish(FabricBuilt built){
            if(built.cell==new Vector2Int(0,11))view132Main=built.view132Prints;
            if(built.cell==new Vector2Int(-3,7))view132West=built.view132Prints;
            if(built.cell==new Vector2Int(-2,7))view132Brick=built.view132Prints;
        }
        internal int View132Prints(Vector2 aim)=>WorldData.Cell(aim).x switch{
            0=>view132Main,-3=>view132West,-2=>view132Brick,_=>-1
        };
        void View132Upload(GroundCut cut,Vector2Int cell){
            var page=cut.view132Survey;
            if(cell==WorldData.Cell(View132Campus)&&cut.faces[0].Count>0){
                view132Total.green=page.green;
                view132Total.dry=page.dry;
            }
            if(page.edge>view132Total.edge&&cut.faces[0].Count>0){
                view132Total.edge=page.edge;
                view132Total.shoulder=page.shoulder;
            }
            if(page.paint>view132Total.paint){
                view132Total.paint=page.paint;
                view132Total.stripe=page.stripe;
                view132PaintCell=cell;
            }
            view132Total.invalid+=page.invalid;
            view132Total.road=Math.Max(view132Total.road,page.road);
        }
        internal bool View132LawnBound(){
            var block=active[WorldData.Cell(View132Campus)];
            var props=new MaterialPropertyBlock();
            block.root.transform.Find("Ground").GetComponent<MeshRenderer>().GetPropertyBlock(props,0);
            return block.cover&&props.GetTexture("_Control")==block.cover&&
                Mathf.Abs(props.GetVector("_Splat0_ST").x-80)<.001f&&Mathf.Abs(props.GetVector("_Splat1_ST").x-61)<.001f;
        }
        internal bool View132RoadBound(Vector2Int cell,int count){
            if(!active.TryGetValue(cell,out var block)||!block.striping||!block.paving)return false;
            return block.striping.vertexCount>=count&&stripes39.GetFloat("_Chips")>1.25f&&
                block.striping.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)&&
                block.paving.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color);
        }

        internal int Fronts128Panes(Vector2 at){
            if(!fabricLive.TryGetValue(WorldData.Cell(at),out var live)||!live.nearShown||!live.nearMesh)return -1;
            int slot=Shops12Book.First+Shops12Book.Fronts128Glass;
            int index=Array.IndexOf(live.nearSlots,slot);
            if(index<0||!fabricShown[slot])return 0;
            return (int)live.nearMesh.GetIndexCount(index)/6;
        }
    }

    public sealed partial class Homecoming {
        // -amherstTest -detail -view132Probe. Use a graphics player for the six views.
        IEnumerator View132Probe(){
            Require(!Valley.Headless,"view132 needs graphics");
            mute=true;
            Valley.RequestHour(13,true);
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            IEnumerator Frame(string name,Vector2 eye,Vector2 aim,float height,int panes=0,int prints=0){
                var direction=(aim-eye).normalized;
                Teleport(eye-direction*5,Mathf.Atan2(direction.x,-direction.y));
                page=0;
                HoldCamera(data.World(eye,1.62f),data.World(aim,height),51);
                int quiet=0;
                double limit=Time.realtimeSinceStartupAsDouble+40;
                while(quiet<28&&Time.realtimeSinceStartupAsDouble<limit){
                    yield return null;
                    bool ready=town.Queued==0&&town.Resident(WorldData.Cell(aim));
                    if(panes!=0)ready&=town.Fronts128Panes(aim)==panes;
                    quiet=ready?quiet+1:0;
                }
                Require(quiet==28,"view132 page timeout "+name);
                if(panes!=0)Require(town.View132Prints(aim)==prints,"view132 "+name+" prints "+town.View132Prints(aim));
                yield return new WaitForEndOfFrame();
                var image=CaptureView();
                Require(image!=null,"view132 capture "+name);
                try{File.WriteAllBytes(Path.Combine(dir,"view132-"+name+".png"),image.EncodeToPNG());}
                finally{Destroy(image);}
                ReleaseCamera();
                Debug.Log($"PROBE PASS view132 {name} aim={aim} panes={panes} prints={prints}");
            }
            var lawn=Neighborhood.View132Campus;
            yield return Frame("campus",lawn+new Vector2(3,4),lawn,.12f);
            Require(town.View132LawnBound(),"view132 campus control and grass scales");
            yield return Frame("main",new(137,1600),new(133.65f,1599.24f),1.43f,5,9);
            yield return Frame("west",new(-341.6f,1024),new(-337.18f,1021.1f),1.6f,12,15);
            yield return Frame("brick",new(-265.9f,1121.25f),new(-263.3f,1121.45f),1.38f,7,6);
            FindStraight();
            yield return OnRoad(0);
            var s=town.view132Total;
            var paintCell=town.view132PaintCell;
            Debug.Log($"VIEW132 campus green={s.green} dry={s.dry} shoulder={s.edge} invalid={s.invalid} asphalt={s.road} paint={s.paint}");
            Require(s.green>40&&s.dry>40,"view132 lawn mix");
            Require(s.edge>8&&s.invalid==0&&s.road>30&&s.paint>12,"view132 insufficient changed road samples");
            foreach(bool paint in new[]{false,true}){
                var at=paint?s.stripe:s.shoulder;
                Place(at,0);
                double limit=Time.realtimeSinceStartupAsDouble+40;
                while(!town.Resident(WorldData.Cell(at))&&Time.realtimeSinceStartupAsDouble<limit)yield return null;
                Require(town.Resident(WorldData.Cell(at)),"view132 road page timeout");
                var road=town.Street(at);
                var along=WorldData.Direction(road.heading);
                var side=new Vector2(-along.y,along.x);
                if(Vector2.Dot(side,at-road.point)<0)side=-side;
                yield return Frame(paint?"paint":"shoulder",at-along*3-side*.85f,at,.03f);
                if(paint)Require(town.View132RoadBound(paintCell,s.paint),"view132 wear on both road meshes");
            }
            Require(town.view132Total.invalid==0,"view132 lost shoulder weight");
            Debug.Log("PROBE PASS view132 all five surfaces");
        }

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
