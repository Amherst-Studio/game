#if AMHERST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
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
                    if(tree.species<18&&(Woods128Root(tree)-p).sqrMagnitude<2){open=false;break;}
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
                yield return new WaitForEndOfFrame();
                var image=CaptureView();
                try{
                    Require(image&&image.width==1280&&image.height==720,"plants145 capture "+name);
                    File.WriteAllBytes(Path.Combine(dir,"plants145-"+name+".png"),image.EncodeToPNG());
                }finally{if(image)Destroy(image);}
                ReleaseCamera();
            }
            try{
                var site=Neighborhood.View133Woods;
                Place(site,0);
                yield return Stream13Settle(35);
                if(town.view133Clump==default){
                    int visits=0;
                    foreach(var cell in town.Roadside125Cells(site)){
                        if(town.Resident(cell)||town.View137Returns(cell)<80)continue;
                        Place(WorldData.Origin(cell)+Vector2.one*72,0);
                        yield return Stream13Settle(35);
                        if(town.view133Clump!=default||++visits==6)break;
                    }
                }
                var edge=town.view133Clump;
                Require(edge!=default,"plants145 missing forest edge");
                Place(edge,0);
                yield return Stream13Settle(35);
                var lane=town.Street(edge);
                var inward=(edge-lane.point).normalized;
                var along=WorldData.Direction(lane.heading);
                var inside=town.Plants145Interior(edge,inward);
                yield return Frame("edge",edge-inward*4,edge+inward*2,1.56f,.42f);
                yield return Frame("woods",inside,inside+along*4+inward,1.21f,.19f);
                var lawn=Neighborhood.View132Campus;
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
