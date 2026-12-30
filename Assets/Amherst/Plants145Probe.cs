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

        // Meter only full-sized trunks in front of the camera, once the timed frames are over.
        internal void Woods156Meter(Camera cam,Texture2D image,string name){
            var stem=new Solid8Shape();
            var samples=new Vector3[3];
            var pixels=new Vector2[3];
            var eye=cam.transform.position;
            var map=new Vector2(eye.x,-eye.z);
            int found=0;
            foreach(var pair in active){
                if(pair.Value.grove==null)continue;
                foreach(var tree in pair.Value.grove){
                    var m=tree.pose;
                    if(Mathf.Abs(m.m10)<.00001f||tree.model13==0||tree.model13>Trees13||tree.brushRange>0||tree.species>=18)continue;
                    float radius=Canopy.Radius[tree.species]*new Vector2(m.m00,m.m20).magnitude*1.08f;
                    if(radius<.05f||Canopy.Heights[tree.species]*m.m11<4.6f)continue;
                    var point=new Vector2(m.m03,-m.m23);
                    var toEye=map-point;
                    if(toEye.sqrMagnitude<4||toEye.sqrMagnitude>48*48)continue;
                    var q=cam.WorldToScreenPoint(Data.World(point,.85f));
                    if(q.z<1||q.x<2||q.x>=image.width-2||q.y<2||q.y>=image.height-2)continue;
                    stem.c=point;stem.pose=tree.pose;stem.cell=pair.Key;stem.r=radius;stem.element=tree.species;
                    if(!host.Woods156Face(stem,toEye.normalized,out var face,out float width))continue;
                    q=cam.WorldToScreenPoint(face);
                    float span=Vector3.Distance(q,cam.WorldToScreenPoint(face+cam.transform.right*width));
                    if(span<6||q.x<3||q.x>=image.width-3||q.y<3||q.y>=image.height-3)continue;
                    Vector3 sum=default;
                    for(int y=-2;y<=2;y++)for(int x=-1;x<=1;x++){
                        var c=image.GetPixel((int)q.x+x,(int)q.y+y).linear;
                        sum+=new Vector3(c.r,c.g,c.b);
                    }
                    sum/=15;
                    // Reject green occluders and sky, then keep the three brightest bark patches.
                    if(sum.y>sum.x*1.18f||sum.z>sum.y*1.24f||sum.x>.78f)continue;
                    int slot=0;
                    while(slot<found&&samples[slot].y>=sum.y)slot++;
                    if(slot==3)continue;
                    for(int j=2;j>slot;j--){samples[j]=samples[j-1];pixels[j]=pixels[j-1];}
                    samples[slot]=sum;pixels[slot]=q;found=Math.Min(3,found+1);
                }
            }
            if(found<3)throw new InvalidOperationException($"WOODS156 {name} only {found} measurable trunks");
            var mean=(samples[0]+samples[1]+samples[2])/3;
            Debug.Log($"WOODS156 {name} litTrunks=3 meanLinear={mean.ToString("F4")} pixels={pixels[0]} {pixels[1]} {pixels[2]}");
        }

        internal bool Woods156Ready=>under18.late>88;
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
                if(view!=null&&pass==under18){
                    int frames=pass.plants145Frames;
                    Debug.Log($"WOODS156 {view} ferns={pass.woods156Ferns/frames} saplings={pass.woods156Saplings/frames} branches={pass.woods156Branches/frames} triangles={pass.woods156Triangles/frames} underCpuMs={pass.plants145Ms/frames:F3}");
                }
                if(view!=null&&pass==under18)Debug.Log(FormattableString.Invariant(
                    $"VIEW171 {view} reach={gfx15Reach:F2} high={pass.lush} {pass.View171Pool} scanned={pass.view171Scanned/(double)pass.plants145Frames:F1} asked={pass.view171Asked/(double)pass.plants145Frames:F1} outerShare={pass.view171Outer:F2}"));
                pass.view171Scanned=pass.view171Asked=0;pass.view171Outer=0;
                pass.woods156Ferns=pass.woods156Saplings=pass.woods156Branches=pass.woods156Triangles=0;
                pass.plants147Lawn=pass.plants145Frames=pass.plants145Calls=0;
                pass.plants145Instances=pass.plants145Parts=0;
                pass.plants145Ms=0;
            }
            Read(grass18,"grass","blades");
            Read(under18,"understory","triangles");
        }

        // Search the loaded ground around a point, so the probes follow the woods and lawns of this map.
        internal Vector2 Plants153Site(Vector2 center,bool lawn){
            float best=float.MaxValue;
            Vector2 result=default;
            for(int z=-90;z<=90;z++)for(int x=-90;x<=90;x++){
                var p=center+new Vector2(x,z)*2;
                float distance=(p-center).sqrMagnitude;
                var cell=WorldData.Cell(p);
                if(distance>=best||!active.TryGetValue(cell,out var block)||!Resident(cell))continue;
                var tile=block.tile;
                bool mown=Grass9Look(tile,p,true,Grass9Around(cell,p))==Grass9Mown;
                if(lawn){
                    if(!mown||!Campus10.Lawn(Data,p))continue;
                }else{
                    var road=Data.Nearest(tile,p);
                    float depth=road.distance-road.width;
                    if(mown||depth<2.5f||depth>12||!Under18Woods(tile,p)||!Under18Woods(tile,p+(p-road.point).normalized*12))continue;
                }
                GatherSolid(cell,p-Vector2.one,p+Vector2.one);
                GatherTrunks(p);
                if(!Grass9Clear(block,cell,p,true,.6f))continue;
                result=p;
                best=distance;
            }
            if(result==default)throw new InvalidOperationException(lawn?"Missing campus lawn":"Missing woodland edge");
            return result;
        }

        // Pick a clearing between trunks on the wooded side of the road.
        internal Vector2 Plants145Interior(Vector2 edge,Vector2 inward,bool deep=false){
            var across=new Vector2(-inward.y,inward.x);
            for(int d=deep?30:16;d>=(deep?30:7);d--)for(int i=deep?-12:-4;i<=(deep?12:4);i++){
                var p=edge+inward*d+across*i;
                if(!active.TryGetValue(WorldData.Cell(p),out var block)||!Under18Woods(block.tile,p)||
                    Verge17(block.tile,p)<(deep?20:6))continue;
                if(deep&&(Woods156Clearing(p)||WoodEdge40(block.tile,p)||Rally21.Near(p,2,out _)))continue;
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
        internal bool Woods156Face(Solid8Shape stem,Vector2 toward,out Vector3 point,out float width)=>
            Shelter28Bark(stem,toward,out point,out width,out _);

        IEnumerator Plants145Probe(){
            Require(!Valley.Headless,"plants145 needs graphics");
            mute=true;
            Valley.RequestHour(12,true);
            var dir=Environment.GetEnvironmentVariable("AMHERST_SHOTS_DIR");
            if(string.IsNullOrWhiteSpace(dir))dir=TestFolder;
            Directory.CreateDirectory(dir);
            var old=auditTarget;
            var target=TestPicture(1280,720);
            var woods156Target=TestPicture(2560,1440);
            lens.targetTexture=auditTarget=target;
            Vector2 edge=default;
            IEnumerator Frame(string name,Vector2 eye,Vector2 aim,float height,float focus,bool forest=false){
                lens.targetTexture=auditTarget=forest?woods156Target:target;
                var dir145=(aim-eye).normalized;
                Teleport(eye-dir145*6,Mathf.Atan2(dir145.x,-dir145.y));
                page=0;
                HoldCamera(data.World(eye,height),data.World(aim,focus),51);
                double timeout=Time.realtimeSinceStartupAsDouble+40;
                int quiet=0;
                while(quiet<30&&Time.realtimeSinceStartupAsDouble<timeout){
                    yield return null;
                    // Distant retirements don't affect the plants in the shot.
                    quiet=town.Resident(WorldData.Cell(eye))&&town.Resident(WorldData.Cell(aim))&&town.Plants145Ready&&(!forest||town.Woods156Ready)?quiet+1:0;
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
                    Require(image&&image.width==auditTarget.width&&image.height==auditTarget.height,"plants145 capture "+name);
                    File.WriteAllBytes(Path.Combine(dir,"plants145-"+name+".png"),image.EncodeToPNG());
                    if(forest)town.Woods156Meter(lens,image,name);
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
                var deep=town.Plants145Interior(edge,inward,true);
                yield return Frame("driver156",lane.point-along*9,lane.point+along*15,1.19f,1.17f,true);
                yield return Frame("interior156",deep,deep+inward*14,1.58f,1.35f,true);
                // Drive past the same woods: 40 m at 14 m/s, with a picture at both ends and in the middle.
                lens.targetTexture=auditTarget=woods156Target;
                town.Plants145Sample(null);
                float moved=0;int shot=0;
                while(moved<40){
                    var at=lane.point+along*(moved-20);
                    HoldCamera(data.World(at,1.5f),data.World(at+(along+inward).normalized*20,1.2f),51);
                    yield return null;
                    if(moved>=shot*19){
                        yield return new WaitForEndOfFrame();
                        var image=CaptureView();
                        File.WriteAllBytes(Path.Combine(dir,"plants145-passing171-"+shot+++".png"),image.EncodeToPNG());
                        Destroy(image);
                    }
                    moved+=14*Mathf.Min(Time.deltaTime,.03f);
                }
                town.Plants145Sample("passing171");
                ReleaseCamera();
                Valley.RequestHour(18,true);
                yield return Frame("evening156",deep,deep+inward*14,1.58f,1.35f,true);
                Valley.RequestHour(12,true);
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
                Debug.Log("PROBE PASS plants145 nine views");
            }finally{
                ReleaseCamera();
                lens.targetTexture=auditTarget=old;
                woods156Target.Release();
                Destroy(woods156Target);
                target.Release();
                Destroy(target);
            }
        }
    }
}
#endif
