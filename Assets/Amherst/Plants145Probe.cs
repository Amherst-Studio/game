#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Sample the same bank in both shots, after the timed frames.
        sealed partial class Plants18 {
            internal int Plants150Roots(Vector2 start,Vector2 inward,Vector2 along,float[] end,bool[] occupied){
                int kind=this==town.grass18?Grass9Woods:Under18Fern;
                var roots=new Tuft18[made[kind].Length];
                int total=0;
                foreach(var patch in patches.Values){
                    int n=patch.count[kind];
                    if(patch.tufts==null||n==0||Gap(patch.key,start)>13)continue;
                    patch.tufts.GetData(roots,0,patch.first[kind],n);
                    for(int i=0;i<n;i++){
                        var root=roots[i];
                        // Short woodland fans don't count toward tall cover.
                        if(this==town.grass18&&root.high<2.8f)continue;
                        var delta=new Vector2(root.at.x,-root.at.z)-start;
                        int x=Mathf.FloorToInt(2*Vector2.Dot(delta,along)+12);
                        float depth=Vector2.Dot(delta,inward);
                        if((uint)x>=24||depth<0||depth>=end[x/4])continue;
                        occupied[x+24*Mathf.FloorToInt(depth*2)]=true;
                        total++;
                    }
                }
                return total;
            }
        }
        internal void Plants150Strip(string view,Vector2 edge){
            var road=Street(edge);
            var inward=(edge-road.point).normalized;
            var along=new Vector2(-inward.y,inward.x);
            var start=road.point+inward*(road.width+.75f);
            var end=new float[6];
            Array.Fill(end,10f);
            GatherTrunks(start+inward*5);
            foreach(var trunk in nearTrunks){
                var delta=trunk.p-start;
                int bin=Mathf.FloorToInt(.5f*Vector2.Dot(delta,along)+3);
                float depth=Vector2.Dot(delta,inward);
                if((uint)bin<6&&depth>0)end[bin]=Mathf.Min(end[bin],depth);
            }
            // Check exclusions at cell centers separately from the jittered roots on the card.
            int cells=0,filled=0,outside=0,mown=0,blocked=0,drift=0;
            for(int x=0;x<24;x++)for(int y=0;y<Mathf.CeilToInt(end[x/4]*2);y++){
                cells++;
                var p=start+along*(x*.5f-5.75f)+inward*Mathf.Min(y*.5f+.25f,end[x/4]);
                var cell=WorldData.Cell(p);
                if(!active.TryGetValue(cell,out var block)||!Plants150Shoulder(block.tile,p,inward,Under18Woods(block.tile,p))){
                    outside++;continue;
                }
                var center=Vector2Int.FloorToInt(p/4)*4+new Vector2Int(2,2);
                if(Grass9Look(block.tile,p,true,Grass9Around(cell,center))==Grass9Mown){mown++;continue;}
                GatherSolid(cell,p-Vector2.one,p+Vector2.one);
                GatherTrunks(center);
                if(Rally21.Near(p,.6f,out _)||!Grass9Clear(block,cell,p,true,.6f)||YardHouse(p,1.5f)){blocked++;continue;}
                if(Plants147Edge(p,Verge17(block.tile,p))>=.5f)drift++;
            }
            Debug.Log($"PLANTS150 {view} centers={cells} outside={outside} mown={mown} clearance={blocked} strongDrift={drift}");
            var occupied=new bool[24*20];
            int ferns=under18.Plants150Roots(start,inward,along,end,occupied);
            int tall=grass18.Plants150Roots(start,inward,along,end,occupied);
            foreach(bool hit in occupied)if(hit)filled++;
            Debug.Log($"PLANTS150 {view} bank={start} ferns={ferns} tallTufts={tall} occupiedHalfMeterCells={filled}/{cells} cover={100f*filled/Math.Max(1,cells):F1}%");
        }

        internal bool Plants145Ready=>grass18!=null&&under18!=null&&grass18.late>16&&under18.late>16;

        internal string Plants147Status(Vector2 eye){
            var cell=WorldData.Cell(eye);
            return $"queued={Queued} cell={cell} floors={FabricFloorsReady(cell)} beds={cellBeds.ContainsKey(cell)} grass={grass18?.late} under={under18?.late}";
        }

        internal void Plants145Sample(string view){
            void Read(Plants18 pass,string name,string parts){
                if(view!=null){
                    int frames=pass.plants145Frames;
                    if(frames==0)throw new InvalidOperationException("No plant draws for "+view);
                    Debug.Log(FormattableString.Invariant($"PLANTS145 {view} {name} high={pass.lush} frames={frames} instances={pass.plants145Instances/frames} {parts}={pass.plants145Parts/frames} calls={pass.plants145Calls/(double)frames:F1} cpuMs={pass.plants145Ms/frames:F3}"));
                }
                if(view=="quad"&&pass==grass18){
                    Debug.Log($"PLANTS147 quad mown tufts in nearby patches per frame={pass.plants147Lawn/pass.plants145Frames}");
                    if(pass.plants147Lawn==0)throw new InvalidOperationException("No nearby mown grass at the quad");
                }
                pass.plants147Lawn=pass.plants145Frames=pass.plants145Calls=0;
                pass.plants145Instances=pass.plants145Parts=0;
                pass.plants145Ms=0;
            }
            Read(grass18,"grass","blades");
            Read(under18,"understory","triangles");
        }

        // Use live roots so the probes follow the stands and lawns on this map.
        internal Vector2 Plants153Site(Vector2 center,bool lawn){
            float best=float.MaxValue;
            Vector2 result=default;
            foreach(var block in active.Values){
                var tile=block.tile;
                if(!Resident(tile.cell))continue;
                foreach(var tree in block.grove){
                    if((tree.species<18)!=lawn)continue;
                    var p=new Vector2(tree.pose.m03,-tree.pose.m23);
                    if(lawn)p+=new Vector2(2,2);
                    float distance=(p-center).sqrMagnitude;
                    if(distance>=best||WorldData.Cell(p)!=tile.cell)continue;
                    var road=Data.Nearest(tile,p);
                    if(lawn){
                        if(!Campus10.Lawn(Data,p)||Grass9Look(tile,p,true,Grass9Around(tile.cell,p))!=Grass9Mown)continue;
                    }else{
                        float depth=road.distance-road.width;
                        if(depth<2||depth>7||!Under18Woods(tile,p))continue;
                        if(!Under18Woods(tile,p+(p-road.point).normalized*12))continue;
                        if(Grass9Look(tile,p,true,Grass9Around(tile.cell,p))==Grass9Mown)continue;
                    }
                    GatherSolid(tile.cell,p-Vector2.one,p+Vector2.one);
                    GatherTrunks(p);
                    if(!Grass9Clear(block,tile.cell,p,true,.6f))continue;
                    result=p;
                    best=distance;
                }
            }
            if(result==default)throw new InvalidOperationException(lawn?"Missing campus lawn":"Missing woodland edge");
            return result;
        }

        // Pick a clearing between trunks on the wooded side of the road.
        internal Vector2 Plants145Interior(Vector2 edge,Vector2 inward){
            var across=new Vector2(-inward.y,inward.x);
            for(int d=16;d>=7;d--)for(int i=-4;i<=4;i++){
                var p=edge+inward*d+across*i;
                if(!active.TryGetValue(WorldData.Cell(p),out var block)||!Under18Woods(block.tile,p)||
                    Verge17(block.tile,p)<6)continue;
                GatherSolid(block.tile.cell,p-Vector2.one,p+Vector2.one);
                GatherTrunks(p);
                if(!Grass9Clear(block,block.tile.cell,p,true,.6f))continue;
                bool open=true;
                foreach(var tree in block.grove){
                    if(tree.species<18&&(new Vector2(tree.pose.m03,-tree.pose.m23)-p).sqrMagnitude<2){open=false;break;}
                }
                if(open)return p;
            }
            throw new InvalidOperationException("plants145 could not find a woodland interior");
        }
    }

    public sealed partial class Homecoming {
        IEnumerator Plants145Probe(){
            Require(!Valley.Headless,"plants145 needs graphics");
            mute=true;
            Valley.RequestHour(12,true);
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var target=TestPicture(1280,720);
            lens.targetTexture=auditTarget=target;
            Vector2 edge=default;
            IEnumerator Frame(string name,Vector2 eye,Vector2 aim,float height,float focus){
                var dir145=(aim-eye).normalized;
                Teleport(eye-dir145*6,Mathf.Atan2(dir145.x,-dir145.y));
                page=0;
                HoldCamera(data.World(eye,height),data.World(aim,focus),51);
                double timeout=Time.realtimeSinceStartupAsDouble+40;
                int quiet=0;
                while(quiet<30&&Time.realtimeSinceStartupAsDouble<timeout){
                    yield return null;
                    // Distant retirements don't affect the plants in the shot.
                    quiet=town.Resident(WorldData.Cell(eye))&&town.Resident(WorldData.Cell(aim))&&town.Plants145Ready?quiet+1:0;
                }
                if(quiet<30)Require(false,"plants145 streaming timeout "+name+" "+town.Plants147Status(eye));
                // Let newly uploaded plants finish growing before measuring.
                yield return new WaitForSeconds(.75f);
                town.Plants145Sample(null);
                for(int i=0;i<30;i++)yield return null;
                town.Plants145Sample(name);
                if(name=="edge"||name=="verge")town.Plants150Strip(name,edge);
                yield return new WaitForEndOfFrame();
                var image=CaptureView();
                try{
                    Require(image&&image.width==1280&&image.height==720,"plants145 capture "+name);
                    File.WriteAllBytes(Path.Combine(dir,"plants145-"+name+".png"),image.EncodeToPNG());
                }finally{if(image)Destroy(image);}
                ReleaseCamera();
            }
            try{
                var site=new Vector2(-390,-1900);
                Place(site,0);
                yield return Stream13Settle(35);
                edge=town.Plants153Site(site,false);
                Place(edge,0);
                yield return Stream13Settle(35);
                var lane=town.Street(edge);
                var inward=(edge-lane.point).normalized;
                var along=WorldData.Direction(lane.heading);
                var inside=town.Plants145Interior(edge,inward);
                yield return Frame("edge",edge-inward*4,edge+inward*2,1.56f,.42f);
                yield return Frame("woods",inside,inside+along*4+inward,1.21f,.19f);
                var campus=new Vector2(-1155,83);
                Place(campus,0);
                yield return Stream13Settle(35);
                var lawn=town.Plants153Site(campus,true);
                var eye=lawn+new Vector2(2.2f,4.6f);
                var look=(lawn-eye).normalized;
                yield return Frame("quad",eye,lawn,1.62f,.12f);
                yield return Frame("shoe",eye,eye+look*1.25f,.16f,.055f);
                yield return Frame("far",eye,eye+look*25,2.65f,.22f);
                yield return Frame("verge",lane.point-along*4,edge,.86f,.21f);
                Debug.Log("PROBE PASS plants145 six views");
            }finally{
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                target.Release();
                Destroy(target);
            }
        }
    }
}
#endif
