using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.AI;
using TrafficControls=Amherst.Streets;

namespace Amherst
{
    internal sealed partial class FolkWalks
    {
        // WalkGrid keeps the actual kerbs. Button positions are offset to
        // the posts, and several different crossings can share a signal.
        sealed class Crossing {
            internal Vector2 a,b;
            internal TrafficControls.Cycle cycle;
            internal NavMeshLinkInstance link;
            internal Vector3 start,end;
        }
        readonly List<Crossing> crossings=new();
        readonly List<Crossing> linked=new();
        readonly List<KerbsideProps.Hit> obstructions=new();
        void ReadCrossings(){
            var grid=Resources.Load<TextAsset>("WalkGrid");
            if(!grid)return;
            foreach(var row in JObject.Parse(grid.text)["crossings"]){
                var post=TrafficControls.ReadPair((JArray)row["stations"][0]["pos"],0);
                var cycle=game.TownData.controls.Button(post)?.cycle;
                if(cycle==null||cycle.group!=(int)row["group"])continue;
                crossings.Add(new Crossing{a=TrafficControls.ReadPair((JArray)row["a"],0),
                    b=TrafficControls.ReadPair((JArray)row["b"],0),cycle=cycle});
            }
        }
        bool Landing(Vector2 kerb,Vector2 outward,out Vector3 point){
            point=default;
            // Keep the projection on the approach side of the marked kerb.
            if(!cells.ContainsKey(WorldData.Cell(kerb)))return false;
            if(!Sample(kerb+outward*.8f,out var hit,out float lift,2))return false;
            var p=Map(hit.position);
            if(Vector2.Dot(p-kerb,outward)<-.2f||Kind(p,lift)!=Walk||game.TownView.Blocked(p,.2f))return false;
            point=hit.position;
            return true;
        }
        bool ClearCrossing(Vector2 a,Vector2 b){
            int count=Mathf.CeilToInt(Vector2.Distance(a,b)/.25f);
            if(count<12)return false;
            for(int i=0;i<=count;i++){
                var p=Vector2.Lerp(a,b,i/(float)count);
                if(!cells.ContainsKey(WorldData.Cell(p))||game.TownView.InBuilding(p)||
                    game.TownData.boltwood?.Opening(p,.65f)==true)return false;
                if(!Streets)continue;
                obstructions.Clear();
                KerbsideProps.Near(p,.12f,obstructions);
                if(obstructions.Count!=0)return false;
            }
            return true;
        }
        void RefreshCrossings(){
            if(!instance.valid){RemoveCrossings();return;}
            foreach(var c in crossings){
                var direction=(c.b-c.a).normalized;
                bool live=NavMesh.IsLinkValid(c.link);
                if(!Landing(c.a,-direction,out var start)||!Landing(c.b,direction,out var end)||
                    !ClearCrossing(Map(start),Map(end))){
                    if(live)Unlink(c);
                    continue;
                }
                if(live&&start==c.start&&end==c.end)continue;
                if(live)Unlink(c);
                c.start=start;c.end=end;
                c.link=NavMesh.AddLink(new NavMeshLinkData{
                    agentTypeID=settings.agentTypeID,area=Walkable,bidirectional=true,
                    startPosition=start,endPosition=end,costModifier=-1});
                if(!NavMesh.IsLinkValid(c.link))continue;
                NavMesh.SetLinkActive(c.link,false);
                if(linked.Count==0)NavMesh.onPreUpdate+=Signals;
                linked.Add(c);
            }
            if(linked.Count>0)Signals();
        }
        void Unlink(Crossing c){
            NavMesh.RemoveLink(c.link);
            c.link=default;
            linked.Remove(c);
            if(linked.Count==0)NavMesh.onPreUpdate-=Signals;
        }
        void UnlinkRetired(Vector2Int key){
            for(int i=linked.Count-1;i>=0;i--){
                var c=linked[i];
                var a=WorldData.Cell(Map(c.start));var b=WorldData.Cell(Map(c.end));
                if(key.x>=Mathf.Min(a.x,b.x)&&key.x<=Mathf.Max(a.x,b.x)&&
                    key.y>=Mathf.Min(a.y,b.y)&&key.y<=Mathf.Max(a.y,b.y))Unlink(c);
            }
        }
        // Only marked, connected kerbs are candidates. A request can be
        // made while the link is closed. Most people wait for WALK.
        internal TrafficControls.Cycle CrossingAt(Vector2 from,Vector2 forward,out Vector2 goal){
            goal=from;
            foreach(var c in linked){
                var a=Map(c.start);var b=Map(c.end);
                if((from-b).sqrMagnitude<(from-a).sqrMagnitude)(a,b)=(b,a);
                if((from-a).sqrMagnitude>2.25f||Vector2.Dot(forward,(b-a).normalized)<.35f||
                    !WalkLine(from,a)||!ClearCrossing(from,b))continue;
                goal=b;
                return c.cycle;
            }
            return null;
        }
        internal bool CanEnter(Vector2 from,Vector2 goal,int? risk497=null){
            if(!RoutesReady)return false;
            foreach(var c in linked){
                var a=Map(c.start);var b=Map(c.end);
                if(goal==a)(a,b)=(b,a);
                if(goal!=b||(from-a).sqrMagnitude>9||!NavMesh.IsLinkValid(c.link))continue;
                bool active=NavMesh.IsLinkActive(c.link);
                if(!risk497.HasValue&&(!active||c.cycle.At(game.TownView.RoadTime)!=TrafficControls.Indication.Walk))continue;
                if(!WalkLine(from,a)||!ClearCrossing(from,b)||!game.FolkLinkClear(from,b,risk497))continue;
                if(active)return TryPath(a,b,route);
                // A jaywalker still needs this exact link. Keep it closed to other routes.
                NavMesh.SetLinkActive(c.link,true);
                try{return TryPath(a,b,route);}
                finally{NavMesh.SetLinkActive(c.link,false);}
            }
            return false;
        }
        // Changing the signal never stops a walker already crossing.
        void Signals(){
            float clock=game.TownView.RoadTime;
            foreach(var c in linked){
                bool allow=c.cycle.At(clock)==TrafficControls.Indication.Walk&&
                    game.FolkLinkClear(Map(c.start),Map(c.end));
                if(NavMesh.IsLinkActive(c.link)!=allow)NavMesh.SetLinkActive(c.link,allow);
            }
        }
#if AMHERST_TESTS
        internal void ProbePhase497(TrafficControls.Cycle cycle,float start){
            cycle.start=start;
            Signals();
        }
        internal bool ProbeLink497(Vector2 near,out Vector2 curb,out Vector2 goal,out TrafficControls.Cycle cycle){
            curb=goal=default;cycle=null;
            if(!RoutesReady)return false;
            foreach(var c in linked){
                var a=Map(c.start);var b=Map(c.end);
                if((a-near).sqrMagnitude>40*40||!game.FolkLinkClear(a,b))continue;
                cycle=CrossingAt(a,(b-a).normalized,out goal);
                if(cycle==null)continue;
                curb=a;
                return true;
            }
            return false;
        }
#endif
        void RemoveCrossings(){
            while(linked.Count!=0)Unlink(linked[linked.Count-1]);
        }
    }

    public sealed partial class Homecoming
    {
        internal bool FolkLinkClear(Vector2 from,Vector2 to,int? risk497=null){
            if(!WalkersClear497(from,to,risk497))return false;
            if(StreetLife)for(int i=0;i<=20;i++)
                if(ParkedAt(Vector2.Lerp(from,to,i*.05f),.3f))return false;
            return true;
        }
    }
}
