#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    // -amherstTest -detail -groundEdges: brakes from 100 km/h over open ground, in eight directions and each time from
    // another point of the physics step, first without the contact filter of Streaming.cs and then with it. No car on its
    // wheels may be stopped by the edge between two triangles of level ground.
    public sealed partial class Homecoming
    {
        // Open ground: nothing solid within 2 m of the line, and no step in it.
        bool EdgeLineFree(Vector2 from,Vector2 way,float length){
            float last=data.Height(from);
            for(float d=0;d<=length;d+=1.5f){
                var p=from+way*d;float h=data.Height(p);
                if(town.Blocked(p,2)||Mathf.Abs(h-last)>.35f)return false;
                int n=solid8.Query(p,2,solid8Found);
                for(int i=0;i<n;i++){
                    var f=solid8Found[i];var off=p-f.c;          // Query only looks through the buckets
                    float x=f.circle?off.magnitude-f.r:Mathf.Max(Mathf.Abs(Vector2.Dot(off,f.axis))-f.hx,Mathf.Abs(off.x*f.axis.y-off.y*f.axis.x)-f.hz);
                    if(x<2&&f.y1>h+.1f&&f.y0<h+2)return false;
                }
                last=h;
            }
            return true;
        }
        IEnumerator GroundEdgeProbe(){
            mute=true;page=0;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            yield return Settle(60);
            yield return Roadside125Probe();
            Vector2[] places={new Vector2(2215,972),new Vector2(2120,900),new Vector2(2300,1010),new Vector2(-900,-1350),new Vector2(478.9f,2557.5f)};
            var lines=new List<(Vector2 from,float bearing)>();
            int[] stops=new int[2];float[] worst=new float[2];int passes=0;
            foreach(var place in places){
                Place(place,0);yield return Settle(90);
                lines.Clear();
                for(int turn=0;turn<8;turn++)for(int ring=0;ring<6;ring++){
                    float bearing=turn*Mathf.PI/4;
                    var from=place+WorldData.Direction(ring*Mathf.PI/3)*(ring*8);
                    if(!EdgeLineFree(from-WorldData.Direction(bearing)*3,WorldData.Direction(bearing),42))continue;
                    lines.Add((from,bearing));break;
                }
                Debug.Log($"GROUNDEDGES {lines.Count} of 8 directions free at {place}");
                for(int filter=0;filter<2;filter++){
                    town.EdgeFilter(filter==1);
                    foreach(var line in lines)for(int k=0;k<10;k++){
                        Place(line.from+WorldData.Direction(line.bearing)*(k*.137f),line.bearing+(k-5)*.01f);
                        speed=28;Engage();
                        castHeld.Clear();castHeld.Add(Key.S);
                        float before=chassis.linearVelocity.magnitude,lost=0;
                        for(float t=0;t<.8f;t+=Time.deltaTime){
                            yield return null;
                            float now=chassis.linearVelocity.magnitude;
                            lost=Mathf.Max(lost,before-now-12*Time.deltaTime);before=now;      // more than any brake takes
                        }
                        castHeld.Clear();
                        if(lost>4)stops[filter]++;
                        worst[filter]=Mathf.Max(worst[filter],lost);
                        if(filter==1)passes++;
                    }
                }
            }
            town.EdgeFilter(true);
            Debug.Log($"GROUNDEDGES {(passes>=80?"PASS":"FAIL")} enough open ground: {passes} passes each way");
            Debug.Log($"GROUNDEDGES {(stops[0]>0?"PASS":"FAIL")} the fault is there without the filter: stopped {stops[0]} times, at most {worst[0]:F1} m/s at once");
            Debug.Log($"GROUNDEDGES {(passes>0&&stops[1]==0?"PASS":"FAIL")} no stop with it: {stops[1]} times, at most {worst[1]:F1} m/s at once, {Neighborhood.groundGhosts} false contacts dropped");
        }

        static int Roadside125Difference(Color32 a,Color32 b)=>Mathf.Max(
            Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g)),Mathf.Max(Mathf.Abs(a.b-b.b),Mathf.Abs(a.a-b.a)));

        // Use the same road and right shoulder as the outside and pull pictures in SoundProbe75.
        IEnumerator Roadside125Probe(){
            System.IO.Directory.CreateDirectory(TestFolder);
            FindStraight();
            yield return OnRoad(0);
            var start=probeFrom+probeDir*8;
            var across=new Vector2(-probeDir.y,probeDir.x);
            var edge=start+across*data.Nearest(town.Tile(start),start).width;
            yield return Shot("roadside125-east");
            testLine=probeLine;testVertex=0;testThrottle=true;
            yield return Run(2);
            testThrottle=false;
            yield return Shot("roadside125-east-pull");

            const int side=GroundCut.Side;
            var before=new GroundCut();var after=new GroundCut();
            var sites=new List<(string name,Vector2 at)>();
            bool straight=false,bend=false,seam=false;
            var cells=town.Roadside125Cells(edge);
            // Search the actual cover so a missing or low-confidence survey cannot pass as a worn edge.
            for(int n=0;n<cells.Count&&n<16&&!(straight&&bend&&seam);n++){
                var cell=cells[n];var origin=WorldData.Origin(cell);
                if(!town.Resident(cell)){Place(origin+Vector2.one*72,0);yield return Settle();}
                var tile=town.Tile(origin);
                var source=town.Roadside125Source(cell);
                int valid=0,changed=0,local=0,worst=0;
                if(source.shoulder!=null){
                    after.Classify(source,origin);
                    source.roadside125Town=null;
                    before.Classify(source,origin);
                    Require(before.Roadside125Matches(after),"roadside125 changed paving or blades");
                    for(int k=0;k<after.cover.Length;k++){
                        int x=k%side,z=k/side;
                        var p=origin+new Vector2(x,z)*.5f;
                        float ahead=Vector2.Dot(p-edge,probeDir);
                        bool reference=ahead>=-3&&ahead<=20&&Mathf.Abs(Vector2.Dot(p-edge,across))<2;
                        GroundCut.Roadside125Sample(source.shoulder,x,z,out float gap,out float sure);
                        bool covered=gap>0&&gap<1.75f&&sure>.75f;
                        if(reference&&covered)valid++;
                        var a=before.cover[k];var b=after.cover[k];
                        if(a.Equals(b))continue;
                        int loss=a.r-b.r;
                        Require(covered&&loss>0&&loss<=a.r*.48f+.5f&&a.b==b.b&&b.a>=a.a&&b.g>=a.g&&loss==b.a-a.a+b.g-a.g,
                            "roadside125 invalid control weights");
                        changed++;worst=Mathf.Max(worst,loss);
                        if(reference)local++;
                        if(!seam&&(x==0||z==0||x==288||z==288)&&x!=z&&x+z!=288){
                            sites.Add(("seam",p));seam=true;
                        }
                        if(loss<20||straight&&bend)continue;
                        var road=data.Nearest(tile,p);
                        var way=WorldData.Direction(road.heading);
                        var left=data.Nearest(tile,road.point-way*9);var right=data.Nearest(tile,road.point+way*9);
                        if(left.id!=road.id||right.id!=road.id)continue;
                        float turn=Mathf.Abs(Mathf.DeltaAngle(left.heading*Mathf.Rad2Deg,right.heading*Mathf.Rad2Deg));
                        if(!straight&&turn<2){sites.Add(("straight",p));straight=true;}
                        if(!bend&&turn>6&&turn<65){sites.Add(("bend",p));bend=true;}
                    }
                }
                Debug.Log($"ROADSIDE125 cell={cell} page={source.shoulder!=null} worn={changed} maxLoss={worst} reference={edge} right worn/covered={local}/{valid}");
                yield return null;
            }
            Debug.Log($"PROBE {(straight&&bend&&seam?"PASS":"FAIL")} roadside125 straight={straight} bend={bend} seam={seam}");
            sites.Add(("drive",new Vector2(598.25f,-3362.75f)));
            sites.Add(("curb",new Vector2(-389.5f,1568)));
            sites.Add(("island",Aprons.Center));
            foreach(var (name,at) in sites){
                Place(at,0);yield return Settle();
                var road=town.Street(at);
                var way=WorldData.Direction(road.heading);
                var sideDir=new Vector2(-way.y,way.x);
                if(Vector2.Dot(at-road.point,sideDir)<0){way=-way;sideDir=-sideDir;}
                var target=name=="curb"?road.point+sideDir*road.width:at;
                var lane=data.LanePoint(road.id,road.point,way);
                Place(lane-way*6,WorldData.Heading(way));yield return Settle();
                var cell=WorldData.Cell(target);
                var origin=WorldData.Origin(cell);
                var source=town.Roadside125Source(cell);
                after.Classify(source,origin);
                source.roadside125Town=null;
                before.Classify(source,origin);
                Require(before.Roadside125Matches(after),"roadside125 changed ground at "+name);
                int x=Mathf.RoundToInt((target.x-origin.x)*2),z=Mathf.RoundToInt((target.y-origin.y)*2),k=z*side+x;
                int delta=before.cover[k].r-after.cover[k].r;
                bool control=name=="curb"||name=="drive"||name=="island";
                System.Action restoreNeighbor=null;
                if(name=="seam"){
                    var step=x==0?Vector2Int.left:Vector2Int.down;
                    var neighbor=town.Roadside125Source(cell+step);
                    var other=new GroundCut();var original=new GroundCut();
                    other.Classify(neighbor,WorldData.Origin(cell+step));
                    neighbor.roadside125Town=null;
                    original.Classify(neighbor,WorldData.Origin(cell+step));
                    int error=0,existing=0,pairs=0;
                    for(int j=0;j<side;j++){
                        int a=x==0?j*side:j,b=a+(x==0?288:288*side);
                        if(before.cover[a].Equals(after.cover[a])&&original.cover[b].Equals(other.cover[b]))continue;
                        pairs++;
                        existing=Mathf.Max(existing,Roadside125Difference(before.cover[a],original.cover[b]));
                        error=Mathf.Max(error,Roadside125Difference(after.cover[a],other.cover[b]));
                    }
                    Debug.Log($"PROBE {(pairs>0&&error<=1?"PASS":"FAIL")} roadside125 seam pairs={pairs}/{side} max before={existing} after={error}");
                    restoreNeighbor=town.Roadside125Preview(cell+step,original.cover);
                }
                float h=GroundHeight(target);
                var foot=GroundKind(target);var tire=GroundKind(target,false);
                float stepHeight=GroundHeight(target+sideDir*.15f)-GroundHeight(target-sideDir*.15f);
                // The same fixed lens sees both sides of the tile boundary.
                HoldCamera(data.World(target-way*3-sideDir*.85f,1.58f),data.World(target+way*1.5f),56);
                var restore=town.Roadside125Preview(cell,before.cover);
                try{
                    yield return Settle(8);
                    yield return Shot("roadside125-"+name+"-before");
                }finally{restore();restoreNeighbor?.Invoke();}
                yield return Settle(8);
                yield return Shot("roadside125-"+name+"-foot");
                ReleaseCamera();yield return Settle(15);
                yield return Shot("roadside125-"+name+"-car");
                bool ok=(control?delta==0:delta>0)&&h==GroundHeight(target)&&foot==GroundKind(target)&&tire==GroundKind(target,false);
                Debug.Log($"PROBE {(ok?"PASS":"FAIL")} roadside125 {name} {target} loss={delta} foot={foot} tire={tire} h={h:F3} existing rise/30cm={stepHeight:F3}");
                if(!control){
                    speed=12;Engage();yield return Run(.35f);
                    yield return Shot("roadside125-"+name+"-moving");
                }
            }
        }
    }
    public sealed partial class Neighborhood
    {
        internal void EdgeFilter(bool on){foreach(var b in active.Values)if(b.contact!=null)b.contact.hasModifiableContacts=on;}
        internal List<Vector2Int> Roadside125Cells(Vector2 at){
            var cells=new List<Vector2Int>(shoulders.Keys);
            var first=WorldData.Cell(at);
            cells.Remove(first);
            cells.Sort((a,b)=>(a-first).sqrMagnitude.CompareTo((b-first).sqrMagnitude));
            cells.Insert(0,first);
            return cells;
        }
        internal GroundCut.Sources Roadside125Source(Vector2Int cell){
            var block=active[cell];
            var source=GroundSources43(block.tile);
            if(cell!=millBridge)source.mown=block.mown;
            return source;
        }
        internal System.Action Roadside125Preview(Vector2Int cell,Color32[] cover){
            var block=active[cell];
            var view=block.root.transform.Find("Ground").GetComponent<MeshRenderer>();
            var props=new MaterialPropertyBlock();
            view.GetPropertyBlock(props,0);
            RootField43(block,WorldData.Origin(cell));
            ShadeRoots(cover);
            var preview=Control43(cover);
            props.SetTexture("_Control",preview);
            view.SetPropertyBlock(props,0);
            return ()=>{
                props.SetTexture("_Control",block.cover);
                view.SetPropertyBlock(props,0);
                Destroy(preview);
            };
        }
    }
}
#endif
