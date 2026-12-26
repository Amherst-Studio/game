using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Streets
    {
        public enum Indication { Idle, Requested, Walk, Clearance, Buffer }
        // Freeze the vehicle sequence once the last yellow has ended. A
        // pending request survives tile eviction. The next approach keeps
        // its entire green when the extra interval has finished.
        public sealed class Cycle {
            public int group,clearance;
            public float start=float.PositiveInfinity;
            float offset;
            public float WalkAt=>start+2;
            public float CountAt=>WalkAt+7;
            public float BufferAt=>CountAt+clearance;
            public float Resume=>BufferAt+3;
            public Indication At(float clock){
                if(float.IsPositiveInfinity(start)||clock>=Resume)return Indication.Idle;
                if(clock<WalkAt)return Indication.Requested;
                if(clock<CountAt)return Indication.Walk;
                if(clock<BufferAt)return Indication.Clearance;
                return Indication.Buffer;
            }
            public bool Call(float clock){
                if(At(clock)!=Indication.Idle)return false;
                if(clock>=Resume)offset+=Resume-start;
                start=clock+19-Mathf.Repeat(clock+group*4.71f-offset,19);
                return true;
            }
            public bool Hold(ref float clock){
                if(clock>=start&&clock<Resume)return true;
                clock-=offset+(clock>=Resume?Resume-start:0);
                return false;
            }
            public int Left(float clock)=>Mathf.Clamp(Mathf.CeilToInt(BufferAt-clock),1,clearance);
        }
        public sealed class Station {
            public Vector2 pos,dir;
            public bool share;
            public Cycle cycle;
        }
        internal IEnumerable<District> Districts=>network.Values;
        public void LoadWalks(string grid){
            var cycles=new Dictionary<int,Cycle>();
            foreach(var c in JObject.Parse(grid)["crossings"]){
                int group=(int)c["group"];
                if(!cycles.TryGetValue(group,out var clock))cycles.Add(group,clock=new Cycle{group=group});
                clock.clearance=Mathf.Max(clock.clearance,7,Mathf.CeilToInt((float)c["length"]/1.0668f));
                foreach(var s in c["stations"]){
                    var post=new Station{pos=ReadPair((JArray)s["pos"],0),dir=ReadPair((JArray)s["dir"],0),
                                         share=(bool)s["share"],cycle=clock};
                    var k=WorldData.Cell(post.pos);
                    if(!network.TryGetValue(k,out var d))network[k]=d=new District();
                    d.buttons.Add(post);
                }
            }
            foreach(var d in network.Values)foreach(var bar in d.bars)
                if(bar.kind==3)cycles.TryGetValue(bar.group,out bar.cycle);
        }
        public Station Button(Vector2 p){
            Station nearest=null;
            float best=2.85f*2.85f;
            var key=WorldData.Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var d=Get(key+new Vector2Int(i,j));if(d==null)continue;
                foreach(var s in d.buttons){
                    float dist=(s.pos-p).sqrMagnitude;
                    if(dist<best){nearest=s;best=dist;}
                }
            }
            return nearest;
        }
    }

    public sealed partial class Homecoming {
        bool CallWalk(){
            if(!walking)return false;
            var s=data.controls.Button(player);
            return s!=null&&s.cycle.Call(town.RoadTime);
        }
        void WalkPrompt(){
            var c=data.controls.Button(player)?.cycle;
            if(c==null)return;
            var state=c.At(town.RoadTime);
            string cue=state switch {
                Streets.Indication.Idle=>"X     Request crossing",
                Streets.Indication.Requested=>"Wait for WALK",
                Streets.Indication.Walk=>"WALK",
                Streets.Indication.Clearance=>"Finish crossing    "+c.Left(town.RoadTime),
                _=>"Wait"
            };
            Fill(W-257,H-87,228,40,Glass);
            Center(Pad16.Text(cue),W-257,H-87,228,40,16,state==Streets.Indication.Walk?Mint:Gold,bold);
        }
    }
}
