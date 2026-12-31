#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Debug=UnityEngine.Debug;

namespace Amherst
{
    public sealed partial class Neighborhood{
        internal List<Vector2Int> Solid425Keys()=>new List<Vector2Int>(active.Keys);
        // What the game draws, listed without going through the collision shapes.
        internal void Solid8Objects(Vector2 at,float radius,List<(string kind,Vector2 p,float r,Vector2 normal)> into){
            bool In(Vector2 p)=>(p-at).sqrMagnitude<radius*radius;
            var houses=new HashSet<WorldData.Footprint>();
            foreach(var entry in active){
                var block=entry.Value;if(block.tile==null)continue;
                foreach(var t in block.grove){
                    if(t.brushRange>0||t.species>=18)continue;
                    var p=new Vector2(t.pose.m03,-t.pose.m23);
                    float h=Canopy.Heights[t.species]*t.pose.m11,r=Canopy.Radius[t.species]*new Vector2(t.pose.m00,t.pose.m20).magnitude;
                    if(In(p)&&h>=.8f&&r>=.015f)into.Add((h<4.6f||r<.06f?"sapling":"tree",p,Mathf.Max(.05f,r),default));
                }
                if(block.tile.roadside!=null)foreach(var part in block.tile.roadside){
                    var p=new Vector2(part.pose.m03,-part.pose.m23);
                    if(part.kind<=2&&In(p))into.Add((part.kind==0?"utilitypole":"lamppole",p,part.kind==2?.24f:.15f,default));
                }
                foreach(var batch in block.elements){
                    int id=batch.Key;
                    foreach(var m in batch.Value){
                        var p=new Vector2(m.m03,-m.m23);
                        if(!In(p))continue;
                        float h=new Vector3(m.m01,m.m11,m.m21).magnitude,w=new Vector3(m.m00,m.m10,m.m20).magnitude;
                        if((id==-1||id==-2||id==-3)&&Mathf.Abs(m.m11)>h*.9f&&w<.25f&&h*(id==-1?2:1)>1.5f&&m.m13-h*(id==-1?1:.5f)<Data.Height(p)+.6f)
                            into.Add((w<.13f?"signpost":"mast",p,w*.5f,default));
                        if(id>=postKit&&id<postKit+3)into.Add(("mailbox",p,.18f,default));
                        if(id>=44&&id<50)into.Add(("parkedcar",p,.9f,default));
                    }
                }
                if(block.fixedCars!=null)foreach(var car in block.fixedCars){
                    var p=new Vector2(car.pose.m03,-car.pose.m23);
                    if(In(p))into.Add(("parkedcar",p,.9f,default));
                }
                foreach(var f in block.tile.houses){
                    if(f.half.x<2.5f&&f.half.y<2.5f||!houses.Add(f))continue;
                    var ring=f.poly;
                    if(ring==null||ring.Length<3){
                        var u=new Vector2(f.cos,f.sin)*f.half.x;var v=new Vector2(-f.sin,f.cos)*f.half.y;
                        ring=new[]{f.center-u-v,f.center+u-v,f.center+u+v,f.center-u+v};
                    }
                    for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                        Vector2 a=ring[j],b=ring[i],mid=(a+b)*.5f;
                        if((b-a).magnitude<4||!In(mid))continue;
                        var n=new Vector2(a.y-b.y,b.x-a.x).normalized;
                        if(f.Contains(mid+n*.3f,0))n=-n;
                        if(f.Contains(mid+n*.3f,0))continue;
                        into.Add(("wall",mid,0,n));
                    }
                }
            }
            if(yardRails!=null)foreach(var f in yardRails)if(In(f.center))into.Add(("rail",f.center,0,f.half.x<f.half.y?new Vector2(f.cos,f.sin):new Vector2(-f.sin,f.cos)));
            if(rails!=null)foreach(var f in rails)if(In(f.center))into.Add(("fieldfence",f.center,0,f.half.x<f.half.y?new Vector2(f.cos,f.sin):new Vector2(-f.sin,f.cos)));
            var kerb=host.kerbside;
            if(kerb!=null)foreach(var cell in kerb.cells.Values)foreach(var p in cell.placed)
                if(In(p.position)){
                    var b=kerb.field.Near((int)p.kind).bounds;var f=p.forward.normalized;
                    into.Add(("prop-"+p.kind.ToString().ToLowerInvariant(),p.position+new Vector2(f.y,-f.x)*b.center.x+f*b.center.z,
                        Mathf.Max(.05f,Mathf.Min(b.extents.x,b.extents.z)*.8f),default));
                }
        }
        // Share of the drawn landmark geometry (the street-prop builder's own read back of it) that has a shape on it.
        internal void Solid8Coverage(Solid8World w,Solid8Shape[] found,Vector2 at,float radius,ref int drawn,ref int covered,List<Vector2> missed){
            var kerb=host.kerbside;
            if(kerb==null)return;
            foreach(var pair in kerb.cells){
                var grid=pair.Value.solid;
                if(grid==null)continue;
                var from=WorldData.Origin(pair.Key);
                for(int y=6;y<294;y+=2)for(int x=6;x<294;x+=2){
                    if(grid[y*300+x]==0)continue;
                    var p=from+new Vector2((x-6+.5f)*.5f,(y-6+.5f)*.5f);
                    if((p-at).sqrMagnitude>radius*radius||Paving(p)<1)continue;
                    drawn++;
                    bool hit=false;
                    int n=w.Query(p,1,found);
                    for(int i=0;i<n&&!hit;i++)hit=found[i].Distance(p,out _)<.6f;
                    var t=Tile(p);
                    if(!hit&&t!=null)foreach(var house in t.houses)if(house.Contains(p,.5f)){hit=true;break;}
                    if(hit)covered++;else if(missed.Count<10)missed.Add(p);
                }
            }
        }
    }

    public sealed partial class Homecoming
    {
        // Synchronous probes own their steps, including frames where they
        // yield to rendering. Nested probes restore the surrounding mode.
        readonly struct P1ProbeScope:System.IDisposable {
            readonly SimulationMode previous;
            public P1ProbeScope(SimulationMode current){
                previous=current;
                if(previous!=SimulationMode.Script)Physics.simulationMode=SimulationMode.Script;
            }
            public void Dispose(){if(previous!=SimulationMode.Script)Physics.simulationMode=previous;}
        }
        static P1ProbeScope P1ManualPhysics()=>new P1ProbeScope(Physics.simulationMode);
        static void P1ProbeStep()=>Physics.defaultPhysicsScene.Simulate(Step);

        // A scripted drive can yield between steps. Once parked, let Unity
        // settle the wrecks during the probe's real-time traffic observations.
        bool p1Scripted;
        P1ProbeScope? p1DriveScope;
        bool crash8Scripted {
            get=>p1Scripted;
            set{p1Scripted=value;P1ProbeDriving();}
        }
        partial void P1ProbeDriving(){
            if(crash8Scripted&&motoring){
                p1DriveScope??=P1ManualPhysics();
            }else{
                p1DriveScope?.Dispose();
                p1DriveScope=null;
            }
        }

        // PlayCheck drives synchronously without yielding a rendered frame.
        void Drive(float dt,float gas,float turn){
            bool stop=Held(UnityEngine.InputSystem.Key.Space)||handbrakeInput;
            if(!P1Guided(dt,gas,turn,stop))Motor(dt,gas,turn,stop);
        }

        void Motor(float dt,float gas,float turn,bool handbrake){
            if(!motoring){
                if(gas==0&&Mathf.Abs(speed)<.05f)return;
                Engage();
            }
            using(P1ManualPhysics()){
                int count=Mathf.RoundToInt(dt/Step);
                for(int i=0;i<count&&motoring;i++){
                    // Manual simulation skips the solid driver's FixedUpdate.
                    Break30Step();
                    P1Forces(gas,turn,handbrake);
                    P1ProbeStep();
                    P1FinishDrive();
                }
            }
        }

        readonly Dictionary<string,int[]> solid8Score=new Dictionary<string,int[]>();   // tried, car ok, car fail, car skipped, walk ok, walk fail, walk skipped
        int[] Solid8Row(string kind){
            if(!solid8Score.TryGetValue(kind,out var row))solid8Score[kind]=row=new int[7];
            return row;
        }
        bool Solid8Allowed(Vector2 from,Vector2 p){
            var keep=player;player=from;
            bool ok=!BridgeBarrier(p,.24f)&&!town.Blocked(p,.24f)&&!InParkedCar(p)&&!GroveLedge(p)&&!WalkBarred(p);
            player=keep;return ok;
        }
        Vector2 Solid8Walk(Vector2 p,Vector2 dir){
            var next=Solid8Step(p,p+dir*.04f);
            return next!=p&&Solid8Allowed(p,next)?next:p;
        }
        bool Solid8Free(Vector2 p){
            if(town.Blocked(p,.24f)||BridgeBarrier(p,.24f))return false;
            int n=Solid8Around(p,1);
            for(int i=0;i<n;i++)if(solid8Close[i].Distance(p,out _)<solid8Close[i].walk)return false;
            return true;
        }
        // Walk straight at the object. 1 stopped or turned aside, 0 went into it, -1 something else was in the way.
        int Solid8WalkAt((string kind,Vector2 p,float r,Vector2 normal) o){
            for(int k=0;k<8;k++){
                var dir=o.normal!=default?(k==0?-o.normal:(Vector2)(Quaternion.Euler(0,0,(k-4)*6)*-o.normal)):WorldData.Direction(k*Mathf.PI/4+.11f);
                var start=o.p-dir*(o.r+1.3f);
                if(!Solid8Free(start))continue;
                var p=start;float closest=99,deepest=-99;
                for(int i=0;i<110;i++){
                    p=Solid8Walk(p,dir);
                    closest=Mathf.Min(closest,(p-o.p).magnitude);
                    var rel=p-o.p;
                    if(Mathf.Abs(rel.x*dir.y-rel.y*dir.x)<.4f)deepest=Mathf.Max(deepest,Vector2.Dot(rel,dir));
                }
                if(o.normal!=default){
                    if(Vector2.Dot(p-o.p,o.normal)< -.12f)return 0;
                    if((p-o.p).magnitude<1.3f)return 1;
                    continue;
                }
                if(closest<o.r*.6f+.08f)return 0;
                if(closest<o.r+.7f)return 1;
            }
            return -1;
        }
        static string SolidShape444(Solid8Shape s,float ground)=>FormattableString.Invariant(
            $"{s.source} at ({s.c.x:F4},{s.c.y:F4}) axis ({s.axis.x:F6},{s.axis.y:F6}) half ({s.hx:F4},{s.hz:F4}) r {s.r:F4} y {s.y0-ground:F3}..{s.y1-ground:F3} walk {s.walk:F2} break {s.strength:F0}");
        void Solid8Explain((string kind,Vector2 p,float r,Vector2 normal) o){
            var say=new StringBuilder($"AMHERST solid probe near miss {o.kind}");
            float g=data.Height(o.p);
            say.Append(FormattableString.Invariant($" feet {Solid8Feet(o.p)-g:F2}:"));
            int n=solid8.Query(o.p,o.r+.8f,solid8Found);
            for(int i=0;i<n;i++){
                var s=solid8Found[i];float d=s.Distance(o.p,out _);
                if(d<o.r+.3f)say.Append(FormattableString.Invariant($" [{SolidShape444(s,g)} d {d:F5}]"));
            }
            Debug.Log(say.ToString());
        }
        bool Solid8Low(Vector2 p){
            int n=Solid8Around(p,.5f);
            for(int i=0;i<n;i++)if(solid8Close[i].Distance(p,out _)<.1f)return false;
            return true;
        }
        bool Solid8Alone(Func<bool> test){solid8Ignore=true;bool ok=test();solid8Ignore=false;return ok;}
        Rigidbody solid8Ram;
        // Throw a car-sized box at it at 10 m/s.
        int Solid8CarAt((string kind,Vector2 p,float r,Vector2 normal) o){
            var half=new Vector3(.99f,.37f,2.045f);
            float ground=data.Height(o.p);
            Solid8Rebuild(o.p,Vector2.up);
            bool sawNothing=false;
            for(int k=0;k<12;k++){
                var dir=o.normal!=default?(Vector2)(Quaternion.Euler(0,0,k==0?0:(k-6)*5)*-o.normal):WorldData.Direction(k*Mathf.PI/6+.07f);
                float back=o.r+2.045f+(o.normal!=default?2.5f:4);
                var start=o.p-dir*back;
                var rot=Quaternion.LookRotation(new Vector3(dir.x,0,-dir.y),Vector3.up);
                var origin=new Vector3(start.x,ground+.66f,-start.y);
                if(Physics.CheckBox(origin,half,rot,1<<Solid8Layer))continue;
                var way=new Vector3(dir.x,0,-dir.y);
                if(!Physics.BoxCast(origin,half,way,out var hit,rot,back+1.5f,1<<Solid8Layer)){sawNothing=true;continue;}
                float reach=hit.distance+2.045f;
                if(reach<back-o.r-.9f)continue;                     // something else is in front of it
                if(reach>back+.6f){sawNothing=true;continue;}
                if(solid8Ram==null){
                    var go=new GameObject("Ram"){layer=Solid8ProbeLayer};
                    go.AddComponent<BoxCollider>().size=half*2;
                    solid8Ram=go.AddComponent<Rigidbody>();
                    solid8Ram.mass=1490;solid8Ram.useGravity=false;
                    solid8Ram.constraints=RigidbodyConstraints.FreezePositionY|RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
                }
                solid8Ram.gameObject.SetActive(true);
                solid8Ram.transform.SetPositionAndRotation(origin,rot);
                solid8Ram.position=origin;solid8Ram.rotation=rot;
                solid8Ram.linearVelocity=way*10;solid8Ram.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();
                int broken=solid8Broken;
                float front=0,side=0;
                using(P1ManualPhysics())for(int i=0;i<90;i++){
                    P1ProbeStep();
                    var d=solid8Ram.position-origin;
                    front=Mathf.Max(front,Vector3.Dot(d,way)+2.045f);
                    side=Mathf.Max(side,Vector3.Cross(way,d).magnitude);
                    if(solid8Broken>broken)break;
                }
                solid8Ram.gameObject.SetActive(false);
                if(solid8Broken>broken)return 1;
                return front<back+.35f||side>1.2f?1:0;
            }
            return sawNothing?0:-1;
        }
        // A grid cell only marks a visit. Keep the actual slide and the walker's memory at each turn.
        sealed class Pocket444{
            readonly Homecoming game;
            readonly Vector2 center;
            const float Outside=1.6f,Inside=.16f;
            struct Step{
                internal Vector2 p,dir,last;
                internal float side,gone,clear;
                internal int parent;
            }
            readonly List<Step> entry=new List<Step>(1400),exit=new List<Step>(1400);
            readonly HashSet<Vector2Int> visited=new HashSet<Vector2Int>();
            readonly HashSet<Vector2Int> outside=new HashSet<Vector2Int>();
            readonly List<int> reached=new List<int>();
            internal Pocket444(Homecoming game,Vector2 center){this.game=game;this.center=center;}
            Step Save(Vector2 p,int parent)=>new Step{p=p,parent=parent,dir=game.walk12Dir,last=game.walk12Last,
                side=game.walk12Side,gone=game.walk12Gone,clear=game.walk12Clear};
            void Restore(Step s){
                game.walk12Dir=s.dir;game.walk12Last=s.last;game.walk12Side=s.side;
                game.walk12Gone=s.gone;game.walk12Clear=s.clear;
            }
            static string Point(Vector2 p)=>FormattableString.Invariant($"({p.x:F3},{p.y:F3})");
            static string Route(List<Step> path,int i,bool skipStart=false){
                var points=new List<string>();
                for(;i>=0;i=path[i].parent)points.Add(Point(path[i].p));
                if(skipStart)points.RemoveAt(points.Count-1);
                points.Reverse();
                return string.Join(">",points);
            }
            static Vector2 Aim(int d)=>WorldData.Direction(d*Mathf.PI/8);
            static Vector2Int Cell(Vector2 p)=>Vector2Int.RoundToInt(p*10);
            bool Free(Vector2 p)=>game.Solid8Free(p)&&game.Solid8Allowed(p,p);
            bool Returned(Vector2 p)=>(p-center).sqrMagnitude>=Outside*Outside&&Free(p);
            bool Rays(Step start){
                for(int d=0;d<16;d++){
                    Restore(start);
                    var p=start.p;var dir=Aim(d);
                    exit.Clear();exit.Add(start);
                    for(int i=0;i<80;i++){
                        var next=game.Solid8Walk(p,dir);
                        if(next==p)break;
                        p=next;
                        exit.Add(Save(p,i));
                        if(Returned(p))return true;
                    }
                }
                return false;
            }
            // Clearance alone can't tell whether the point is inside the shape.
            bool InsideSolid(Vector2 p,bool report=false){
                int n=game.Solid8Around(p,1);
                for(int i=0;i<n;i++){
                    var s=game.solid8Close[i];
                    if(s.Distance(p,out _)>=0)continue;
                    if(report)Debug.Log($"AMHERST solid pocket {Point(p)} inside solid yes, by {s.source} at {Point(s.c)}");
                    return true;
                }
                if(report)Debug.Log($"AMHERST solid pocket {Point(p)} inside solid no, by none");
                return false;
            }
            // Search inward from all clear approaches, or outward from one actual arrival.
            bool Search(Step? arrival){
                bool inward=!arrival.HasValue;
                var path=inward?entry:exit;
                var seen=inward?outside:visited;
                if(!inward){
                    seen.Clear();
                    path.Clear();path.Add(arrival.Value);
                    seen.Add(default);
                }
                var origin=inward?center:arrival.Value.p;
                for(int i=0;i<path.Count;i++){
                    var from=path[i];
                    if(inward){
                        if((from.p-center).sqrMagnitude>(Outside+.2f)*(Outside+.2f))continue;
                        if((from.p-center).sqrMagnitude<=Inside*Inside&&!seen.Add(Cell(from.p-center)))continue;
                    }
                    for(int d=0;d<16;d++){
                        Restore(from);
                        var p=from.p;var dir=Aim(d);
                        for(int k=0;k<3;k++){
                            p=game.Solid8Walk(p,dir);
                            if(inward&&(p-center).sqrMagnitude<=Inside*Inside){
                                if(p!=from.p){reached.Add(path.Count);path.Add(Save(p,i));}
                                continue;
                            }
                            if(!inward&&Returned(p)){
                                path.Add(Save(p,i));return true;
                            }
                            if(k<2)continue;
                            if(!inward&&(p-center).sqrMagnitude>9f)continue;
                            if(inward&&(p-center).sqrMagnitude>(Outside+.2f)*(Outside+.2f))continue;
                            if(seen.Add(Cell(p-origin)))path.Add(Save(p,i));
                        }
                    }
                }
                return false;
            }
            // Require a filled box here so an unloaded tile can't pass.
            bool Filled(){
                int n=game.Solid8Around(center,1);
                for(int i=0;i<n;i++){
                    var s=game.solid8Close[i];
                    if(s.source==Solid8Source.Mesh&&!s.circle&&s.hz>=.1f&&s.Distance(center,out _)<0)return true;
                }
                return false;
            }
            bool Approach(int d,out Vector2 p){
                var dir=Aim(d);
                p=center+dir*Outside;
                for(int j=1;j<=10&&!Free(p);j++)p=center+dir*(Outside+j*.1f);
                return Free(p);
            }
            internal bool StartsFree(){
                for(int d=0;d<16;d++)if(!Approach(d,out _))return false;
                return true;
            }
            // Start just inside the old downhill failure, as after a load or a throw.
            bool PondExit(){
                var p=new Vector2(-192.481f,-2876.403f);
                int n=game.Solid8Around(p,1);
                for(int i=0;i<n;i++){
                    var s=game.solid8Close[i];
                    float depth=s.Distance(p,out var normal);
                    if(s.source!=Solid8Source.Mesh||depth>=0)continue;
                    Restore(default);
                    var into=game.Solid8Walk(p,-normal);
                    bool ok=s.Distance(into,out _)>=depth;
                    Restore(default);
                    var q=p;
                    for(int k=0;k<5;k++){
                        var next=game.Solid8Walk(q,normal);
                        if(s.Distance(next,out _)<=s.Distance(q,out _))ok=false;
                        q=next;
                    }
                    ok&=Free(q);
                    Debug.Log($"AMHERST solid pocket pond exit {Point(p)} direction {Point(normal)} inward {Point(into)} outward {Point(q)} {(ok?"PASS":"FAIL")}");
                    if(!ok)game.Solid8Explain(("pond exit",p,.3f,default));
                    return ok;
                }
                game.Solid8Explain(("pond exit missing solid FAIL",p,.3f,default));
                return false;
            }
            internal bool Boulders(string name,out int twitches){
                twitches=0;
                var saved=Save(default,-1);
                try{
                    game.Solid8Rebuild(center,Vector2.up);
                    bool pond=name=="pond";
                    if(pond){
                        InsideSolid(new Vector2(-193.38f,-2877.50f),true);
                        InsideSolid(new Vector2(-193.41f,-2877.44f),true);
                    }
                    bool exitOk=!pond||PondExit();
                    bool filled=Filled();
                    if(!filled)game.Solid8Explain(("missing boulders "+name,center,.3f,default));
                    int starts=0,returned=0,inside=0;
                    for(int d=0;d<16;d++){
                        if(!Approach(d,out var p)){
                            game.Solid8Explain(($"boulders {name} blocked start {d} {Point(p)}",p,.3f,default));
                            continue;
                        }
                        starts++;
                        Restore(default);
                        var start=p;var aim=(center-p).normalized;
                        Vector2 tail=p;float travel=0;
                        for(int k=0;k<240&&(p-center).sqrMagnitude>Inside*Inside;k++){
                            if(k==180)tail=p;
                            aim=(center-p).normalized;
                            var next=game.Solid8Walk(p,aim);
                            if(k>=180)travel+=(next-p).magnitude;
                            p=next;
                        }
                        var stop=Save(p,-1);
                        float headway=(tail-center).magnitude-(p-center).magnitude;
                        bool twitch=travel-(p-tail).magnitude>.02f&&headway<.02f;
                        bool penetrated=InsideSolid(p);
                        bool free=Free(p);
                        bool back=Rays(stop)||Search(stop);
                        if(twitch)twitches++;
                        if(penetrated)inside++;
                        if(back)returned++;
                        if(pond||!back||penetrated||twitch)Debug.Log(FormattableString.Invariant(
                            $"AMHERST solid probe boulders {name} approach {d} from {Point(start)} stop {Point(p)} direction {Point(aim)} free {free} inside {penetrated} returned {back} twitch {twitch} travel {travel:F4} headway {headway:F4}"));
                        if(!back||penetrated||twitch)game.Solid8Explain(($"boulders {name} approach {d} {Point(p)} direction {Point(aim)}",p,.3f,default));
                    }
                    bool ok=exitOk&&filled&&starts==16&&returned==16&&inside==0;
                    Debug.Log($"AMHERST solid probe boulders {name}: starts free {starts}/16, returned {returned}/16, inside {inside}, twitch {twitches}, center {Point(center)} {(ok&&twitches==0?"PASS":"FAIL")}");
                    return ok;
                }finally{Restore(saved);}
            }
            internal bool Run(){
                var saved=Save(default,-1);
                try{
                    for(int d=0;d<16;d++){
                        var dir=Aim(d);
                        var p=center+dir*Outside;
                        for(int j=0;j<12&&!game.Solid8Free(p);j++)p+=dir*.1f;
                        if(!game.Solid8Free(p)||!game.Solid8Allowed(p,p))continue;
                        entry.Add(new Step{p=p,parent=-1});
                    }
                    int starts=entry.Count;
                    for(int i=0;i<starts;i++){
                        Restore(entry[i]);
                        var p=entry[i].p;var dir=(center-p).normalized;
                        int parent=i;
                        for(int k=0;k<80;k++){
                            p=game.Solid8Walk(p,dir);
                            if(p==entry[parent].p)break;
                            entry.Add(Save(p,parent));parent=entry.Count-1;
                            if((p-center).sqrMagnitude<=Inside*Inside)reached.Add(parent);
                            else outside.Add(Cell(p-center));
                        }
                    }
                    Search(null);
                    int worst=0;
                    string route="-";
                    foreach(int id in reached){
                        var start=entry[id];start.parent=-1;
                        bool inside=InsideSolid(start.p);
                        int kind=Rays(start)?1:Search(start)?2:3;
                        if(inside||kind==3){
                            var dir=(start.p-entry[entry[id].parent].p).normalized;
                            game.Solid8Explain(($"trap {Point(start.p)} direction {Point(dir)} inside {inside} returned {kind!=3}",start.p,.3f,default));
                            kind=3;
                        }
                        if(kind<=worst)continue;
                        worst=kind;
                        route=Route(entry,id);
                        if(kind!=3)route+=">"+Route(exit,exit.Count-1,true);
                        Debug.Log($"AMHERST solid pocket entered at {Point(start.p)}");
                    }
                    bool ok=starts>0&&worst!=3;
                    string label="sample pocket "+Point(center);
                    Debug.Log($"AMHERST solid pocket approaches {starts}/16, arrivals {reached.Count}");
                    Debug.Log($"AMHERST solid probe {label}: reachable {(worst==0?"no":"yes")}, escape {(worst==1?"straight":worst==2?"with turns":"none")}, route {route} {(ok?"PASS":"FAIL")}");
                    return ok;
                }finally{Restore(saved);}
            }
        }
        // Rank the streamed map boxes by rise per meter across opposite edges and corners.
        // The other mesh walls are thin strips or combined posts with a different walk radius.
        void SolidSlopes444(List<(Vector2 center,float grade,Vector2 site)> slopes,Vector2 site){
            foreach(var cell in solid8.cells.Values)foreach(var s in cell.shapes){
                if(s.dead||s.source!=Solid8Source.Mesh||s.circle||s.walk!=.14f||s.hz<.1f||s.hx<.35f)continue;
                if((s.c-site).sqrMagnitude>110*110)continue;
                var u=s.axis*s.hx;var v=new Vector2(-s.axis.y,s.axis.x)*s.hz;
                float Grade(Vector2 d)=>Mathf.Abs(data.Height(s.c+d)-data.Height(s.c-d))/(2*d.magnitude);
                float grade=Mathf.Max(Mathf.Max(Grade(u),Grade(v)),Mathf.Max(Grade(u+v),Grade(u-v)));
                if(grade>0)slopes.Add((s.c,grade,site));
            }
        }
        IEnumerator SolidProbe(){
            while(!ready||Valley.Frame<30||solid8==null)yield return null;
            Physics.SyncTransforms();
            var sites=new (string name,Vector2 at,int lanes)[]{
                ("downtown",new Vector2(-398,1500),1),("downtown-south",new Vector2(-385,1600),1),("kendrick",new Vector2(-392,1380),1),
                ("campus-pond",new Vector2(-1021,113),1),("campus-south",new Vector2(-1100,360),1),("college",new Vector2(-205,2115),1),
                ("cherry",new Vector2(670,-1042),1),("cherry-east",new Vector2(712,-1075),1),("eastman",new Vector2(-55,-915),1),
                ("school",new Vector2(90,290),1),("hadley-plaza",new Vector2(-2747,3446),1),("hadley-mall",new Vector2(-2689,3560),1),
                ("pine-woods",new Vector2(-560,-2320),1),("pond",new Vector2(-175,-2900),1),("north-pleasant",new Vector2(-398,1100),1),("south-east",new Vector2(-330,1850),1)
            };
            var random=new System.Random(8128);
            const int laneSeed=444;
            var laneRandom=new System.Random(laneSeed);
            const float halfLong=2.045f,halfWide=.99f;
            ulong laneHash=14695981039346656037UL;
            void Mix(int word)=>laneHash=unchecked((laneHash^(uint)word)*1099511628211UL);
            void MixPoint(Vector2 p){Mix(BitConverter.SingleToInt32Bits(p.x));Mix(BitConverter.SingleToInt32Bits(p.y));}
            MixPoint(new Vector2(halfLong,halfWide));
            float R()=>(float)random.NextDouble();
            var objects=new List<(string kind,Vector2 p,float r,Vector2 normal)>(4096);
            var done=new HashSet<long>();
            int lanePoints=0,laneBlocked=0,walkPoints=0,walkBlocked=0,traps=0,trapTries=0,slideOk=0,slideTries=0,wallSlideOk=0,wallSlideTries=0;
            int drawn=0,covered=0,slideNoted=0,wallNoted=0;
            var missed=new List<Vector2>();
            var laneBy=new Dictionary<Solid8Source,int>();var walkBy=new Dictionary<Solid8Source,int>();
            var notes=new StringBuilder();int noted=0,failNoted=0;
            bool only=Valley.Has("-solidQuick");
            var groups=new List<Vector2>();
            var slopes=new List<(Vector2 center,float grade,Vector2 site)>();
            int twitchCount=0,approaches=0;
            void CheckGroup(string name,Vector2 center){
                groups.Add(center);
                trapTries++;approaches+=16;
                if(!new Pocket444(this,center).Boulders(name,out int twitch))traps++;
                twitchCount+=twitch;
            }
            IEnumerator LoadSite(Vector2 at){
                Teleport(at,0);
                float began=Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(2.5f);
                while((town.Queued>0||kerbside!=null&&!kerbside.Idle(player))&&Time.realtimeSinceStartup-began<45)yield return null;
                yield return new WaitForSecondsRealtime(1);
            }
            for(int si=0;si<sites.Length;si++){
                var site=sites[si];
                bool selected=(!only||si==0||si==6||si==10||si==12)&&Walk12Site(si);
                if(!selected&&site.name!="pond"&&site.name!="eastman")continue;
                yield return LoadSite(site.at);
                if(site.name=="pond")CheckGroup("pond",new Vector2(-193.395f,-2877.47f));
                if(site.name=="eastman"){
                    CheckGroup("eastman-north",new Vector2(-33.54f,-999.30f));
                    CheckGroup("eastman-middle",new Vector2(-35.54f,-970.95f));
                    CheckGroup("eastman-south",new Vector2(-24f,-872.35f));
                }
                if(site.name=="pond"||site.name=="eastman")SolidSlopes444(slopes,site.at);
                if(!selected)continue;
                // Every cell gathered right here, one after another in the live world, against each gathered by itself.
                foreach(var key in new List<Vector2Int>(solid8.cells.Keys))solid8.Drop(key);
                Solid8Rebuild(site.at,Vector2.up);
                Solid8Ensure(site.at,75);
                string row425=Solid21Check();
                Debug.Log($"AMHERST solid probe cells in a row {site.name}: {row425} {(row425.EndsWith(", 0 different")?"PASS":"FAIL")}");
                yield return Solid425Behind(site.name);
                Solid8Rebuild(site.at,Vector2.up);
                Solid8Ensure(site.at,75);
                objects.Clear();
                town.Solid8Objects(site.at,62,objects);
                // Drawn-geometry objects: upright things in the landmark, scenery and porch meshes.
                int found=solid8.Query(site.at,55,solid8Found);
                for(int i=0;i<found;i++){
                    var s=solid8Found[i];
                    if(s.source!=Solid8Source.Mesh&&s.source!=Solid8Source.Porch&&s.source!=Solid8Source.Transit)continue;
                    if((s.c-site.at).sqrMagnitude>55*55||s.y0>data.Height(s.c)+.7f||s.y1<data.Height(s.c)+.8f)continue;
                    string kind=s.source==Solid8Source.Porch?"porchpiece":s.source==Solid8Source.Transit?"shelter":s.circle||Mathf.Max(s.hx,s.hz)<.5f?"meshpost":"meshwall";
                    if(s.circle||Mathf.Max(s.hx,s.hz)<.5f)objects.Add((kind,s.c,s.circle?s.r:Mathf.Min(s.hx,s.hz),default));
                    else if(s.hx>.7f&&s.hz<.1f){
                        var n=new Vector2(-s.axis.y,s.axis.x);
                        objects.Add((kind,s.c,0,R()<.5f?n:-n));
                    }
                }
                town.Solid8Coverage(solid8,solid8Close,site.at,55,ref drawn,ref covered,missed);
                // -solidSlides: only the walks past posts, every post from the same eight directions in
                // every run, so that two builds (or a switch on and off) can be compared walk by walk.
                if(Valley.Has("-solidSlides")){
                    int fine=0,all=0,own=0;
                    foreach(var o in objects){
                        if(o.normal!=default||o.r>=1||Solid8Low(o.p))continue;
                        for(int d=0;d<8;d++){
                            var dir=WorldData.Direction(d*Mathf.PI/4+.2f);var across=new Vector2(-dir.y,dir.x);
                            var p=o.p-dir*(o.r+1.2f)+across*(o.r*.6f+.1f);
                            Solid8Rebuild(o.p,Vector2.up);
                            if(!Solid8Free(p)||!Solid8Free(o.p+dir*(o.r+.6f)+across*(o.r+.4f)))continue;
                            all++;
                            var from=p;
                            for(int i=0;i<120;i++)p=Solid8Walk(p,dir);
                            bool ok=Vector2.Dot(p-o.p,dir)>.3f&&(p-o.p).magnitude>o.r;
                            Walk12Note(o,from,p,dir,ok,site.name);
                            if(ok)fine++;
                            else if(!Solid8Alone(()=>{var q=from;for(int i=0;i<120;i++)q=Solid8Walk(q,dir);return Vector2.Dot(q-o.p,dir)>.3f;}))own++;
                            else Debug.Log(FormattableString.Invariant($"AMHERST solid slide held {o.kind} {o.p.x:F1},{o.p.y:F1} d{d} site {site.name}"));
                        }
                    }
                    slideOk+=fine;slideTries+=all-own;
                    Debug.Log($"AMHERST walk12 totals so far: walker the player has {walk12Real}/{walk12Tries} past, old walker {walk12OldWalker}/{walk12Tries}; counting only fair walks, held: player {walk12RealHeld}/{walk12Fair}, old {walk12OldHeld}/{walk12Fair}; player held although a way past exists {walk12PathHeld}");
                    Debug.Log($"AMHERST solid slides site {site.name}: {fine}/{all-own} past, {own} held by the old world alone");
                    yield return null;continue;
                }
                // Sample lanes before the car tests can knock down any posts.
                int lanes=0,tries=0;
                var ids=new List<int>();
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    var t=town.Tile(site.at+new Vector2(x,y)*WorldData.Size*.6f);
                    if(t?.roadIds!=null)foreach(int id in t.roadIds)if(data.roads[id].points.Length>1&&!ids.Contains(id))ids.Add(id);
                }
                while(lanes<130&&ids.Count>0&&tries++<8000){
                    int id=ids[laneRandom.Next(ids.Count)];
                    var road=data.roads[id];
                    int i=1+laneRandom.Next(road.points.Length-1);
                    var a=road.points[i-1];var b=road.points[i];
                    if((b-a).sqrMagnitude<.25f)continue;
                    var dir=(b-a).normalized;if(laneRandom.NextDouble()<.5)dir=-dir;
                    var p=data.LanePoint(id,Vector2.Lerp(a,b,(float)laneRandom.NextDouble()),dir);
                    if((p-site.at).sqrMagnitude>65*65||data.spans.At(p)!=null)continue;
                    if(town.Blocked(p,.91f))continue;          // the game already stops a car here
                    lanes++;lanePoints++;
                    Mix(si);Mix(id);Mix(i);MixPoint(p);MixPoint(dir);
                    int n=solid8.Query(p,3,solid8Found);
                    float ground=data.Height(p);
                    for(int k=0;k<n;k++){
                        var s=solid8Found[k];
                        if(s.y1<ground+.3f||s.y0>ground+1.05f||!Solid8RectHit(s,p,dir,halfLong,halfWide))continue;
                        laneBlocked++;
                        laneBy.TryGetValue(s.source,out int c);laneBy[s.source]=c+1;
                        Debug.Log(FormattableString.Invariant(
                            $"AMHERST solid probe lane block {SolidShape444(s,ground)} cell {WorldData.Cell(s.c)} lane ({p.x:F4},{p.y:F4}) cell {WorldData.Cell(p)} direction ({dir.x:F6},{dir.y:F6}) half length {halfLong:F3} width {halfWide:F3} road {id} {road.name} type {road.type}"));
                        break;
                    }
                }
                // Shuffle, then take a share of every kind.
                for(int i=objects.Count-1;i>0;i--){int j=random.Next(i+1);(objects[i],objects[j])=(objects[j],objects[i]);}
                var taken=new Dictionary<string,int>();
                int count=0;
                foreach(var o in objects){
                    taken.TryGetValue(o.kind,out int have);
                    if(have>=(only?12:30))continue;
                    long key=((long)Mathf.RoundToInt(o.p.x*20)<<32)^(uint)Mathf.RoundToInt(o.p.y*20);
                    if(!done.Add(key))continue;
                    if((o.kind=="meshwall"||o.kind=="meshpost")&&Solid8Low(o.p))continue;
                    bool gone=false;
                    foreach(var b in solid8BrokenAt)if((b-o.p).sqrMagnitude<.5f*.5f){gone=true;break;}
                    if(gone)continue;                       // an earlier throw knocked it away
                    taken[o.kind]=have+1;
                    var row=Solid8Row(o.kind);row[0]++;
                    Solid8Rebuild(o.p,Vector2.up);
                    int walk=Solid8WalkAt(o);
                    row[walk==1?4:walk==0?5:6]++;
                    // Diagonal approach: get past without going through.
                    if(walk==1&&o.normal==default&&o.r<1&&have<6){
                        var dir=WorldData.Direction(R()*6.28f);var across=new Vector2(-dir.y,dir.x);
                        var p=o.p-dir*(o.r+1.2f)+across*(o.r*.6f+.1f);
                        if(Solid8Free(p)&&Solid8Free(o.p+dir*(o.r+.6f)+across*(o.r+.4f))){
                            slideTries++;
                            var from=p;
                            for(int i=0;i<120;i++)p=Solid8Walk(p,dir);
                            if(Vector2.Dot(p-o.p,dir)>.3f&&(p-o.p).magnitude>o.r)slideOk++;
                            else if(!Solid8Alone(()=>{var q=from;for(int i=0;i<120;i++)q=Solid8Walk(q,dir);return Vector2.Dot(q-o.p,dir)>.3f;}))slideTries--;
                            else if(slideNoted++<6)Solid8Explain(("slide-"+o.kind,p,.3f,default));
                        }
                    }else if(walk==1&&o.normal!=default&&have<8){
                        var along=new Vector2(-o.normal.y,o.normal.x);
                        var p=o.p+o.normal*.6f-along*.9f;
                        if(Solid8Free(p)){
                            var dir=(along*.75f-o.normal*.66f).normalized;
                            wallSlideTries++;var start=p;
                            for(int i=0;i<60;i++)p=Solid8Walk(p,dir);
                            if(Vector2.Dot(p-start,along)>.8f&&Vector2.Dot(p-o.p,o.normal)> -.12f)wallSlideOk++;
                            else if(!Solid8Alone(()=>{var q=start;for(int i=0;i<60;i++)q=Solid8Walk(q,dir);return Vector2.Dot(q-start,along)>.8f;}))wallSlideTries--;
                            else if(wallNoted++<6)Solid8Explain(("wallslide-"+o.kind,p,.3f,default));
                        }
                    }
                    // Traps: from free ground beside it some direction must always lead away.
                    if(have<8){
                        var p=o.p+WorldData.Direction(R()*6.28f)*(o.r+.3f+R()*1.2f);
                        if(Solid8Free(p)){
                            trapTries++;
                            bool free=false;
                            for(int d=0;d<16&&!free;d++){
                                var q=p;var dir=WorldData.Direction(d*Mathf.PI/8);
                                for(int i=0;i<40;i++)q=Solid8Walk(q,dir);
                                free=(q-p).magnitude>.6f;
                            }
                            // A pocket the game already makes, without any of these shapes, is not ours.
                            if(!free&&!Solid8Alone(()=>{
                                for(int d=0;d<16;d++){
                                    var q=p;var dir=WorldData.Direction(d*Mathf.PI/8);
                                    for(int i=0;i<40;i++)q=Solid8Walk(q,dir);
                                    if((q-p).magnitude>.6f)return true;
                                }
                                return false;
                            }))trapTries--;
                            else if(!free&&!new Pocket444(this,p).Run()){Solid8Explain(("trap",p,.3f,default));traps++;if(noted<6){noted++;notes.Append(FormattableString.Invariant($" trap({p.x:F2},{p.y:F2} by {o.kind})"));}}
                        }
                    }
                    if(walk==0&&failNoted<60)Solid8Explain(o);
                    int car=Solid8CarAt(o);
                    row[car==1?1:car==0?2:3]++;
                    if((walk==0||car==0)&&failNoted<60){
                        failNoted++;
                        Debug.Log(FormattableString.Invariant($"AMHERST solid probe miss {o.kind} at ({o.p.x:F2},{o.p.y:F2}) r {o.r:F2} walk {walk} car {car} site {site.name}"));
                    }
                    if(++count%25==0)yield return null;
                }
                Solid8Ensure(site.at,75);
                int walks=0;
                tries=0;
                while(walks<130&&tries++<30000){
                    var p=site.at+new Vector2(R()*2-1,R()*2-1)*65;
                    if(town.Paving(p)!=2||town.Blocked(p,.24f))continue;
                    walks++;walkPoints++;
                    int n=Solid8Around(p,1);
                    for(int k=0;k<n;k++){
                        var s=solid8Close[k];
                        if(s.Distance(p,out _)>=Mathf.Min(s.walk,.2f))continue;
                        walkBlocked++;
                        walkBy.TryGetValue(s.source,out int c);walkBy[s.source]=c+1;
                        if(s.source==Solid8Source.Building||s.source==Solid8Source.Mesh||s.source==Solid8Source.Post)
                            Debug.Log(FormattableString.Invariant($"AMHERST solid probe walk block {s.source} at ({s.c.x:F2},{s.c.y:F2}) point ({p.x:F2},{p.y:F2}) half ({s.hx:F2},{s.hz:F2}) r {s.r:F2} top {s.y1-data.Height(p):F2}"));
                        break;
                    }
                }
                Debug.Log($"AMHERST solid probe site {site.name}: objects listed {objects.Count} tested {count}, lanes {lanes}, walks {walks}, shapes built {solid8.builds}");
                yield return null;
            }
            slopes.Sort((a,b)=>{
                int order=b.grade.CompareTo(a.grade);
                if(order==0)order=a.center.x.CompareTo(b.center.x);
                return order!=0?order:a.center.y.CompareTo(b.center.y);
            });
            int picked=0;
            foreach(var candidate in slopes){
                var center=candidate.center;
                bool known=false;
                foreach(var p in groups)if((p-center).sqrMagnitude<2.6f*2.6f)known=true;
                if(known)continue;
                // Leave the parked car at the original site, clear of the approaches.
                if((candidate.site-parked).sqrMagnitude>1)yield return LoadSite(candidate.site);
                Solid8Rebuild(center,Vector2.up);
                // A group needs room to launch all 16 walks. Never select by the outcome.
                if(!new Pocket444(this,center).StartsFree()){
                    Debug.Log($"AMHERST solid probe slope at {center} grade {candidate.grade:F3} lacks 16 clear starts");
                    continue;
                }
                CheckGroup($"slope-{++picked} grade {candidate.grade:F3}",center);
                if(picked==4)break;
            }
            Debug.Log($"AMHERST solid probe slope groups {picked}/4 {(picked==4?"PASS":"FAIL")}");
            Debug.Log($"AMHERST solid probe twitch {twitchCount}/{approaches} {(twitchCount==0?"PASS":"FAIL")}");
            // ---- the table
            Debug.Log(FormattableString.Invariant($"AMHERST solid probe cell builds {solid8.builds}, mean {solid8.buildTotal/Math.Max(1,solid8.builds):F2} ms, worst {solid8.worstBuild:F2} ms"));
            Debug.Log(FormattableString.Invariant($"AMHERST solid probe wall faces on the streaming worker: {Solid8Mesh.WorkerCells} cells, mean {Solid8Mesh.WorkerTotal/Math.Max(1,Solid8Mesh.WorkerCells):F2} ms, worst {Solid8Mesh.WorkerWorst:F2} ms"));
            int tried=0,carOk=0,carFail=0,walkOk=0,walkFail=0;
            var keys=new List<string>(solid8Score.Keys);keys.Sort();
            foreach(var k in keys){
                var v=solid8Score[k];
                Debug.Log($"AMHERST solid probe kind {k}: {v[0]} objects, car stopped {v[1]} missed {v[2]} obstructed {v[3]}, walker stopped {v[4]} missed {v[5]} obstructed {v[6]}");
                tried+=v[0];carOk+=v[1];carFail+=v[2];walkOk+=v[4];walkFail+=v[5];
            }
            string Pct(int a,int b)=>b==0?"n/a":(100f*a/b).ToString("F2")+"%";
            string Mark(bool ok)=>ok?"PASS":"FAIL";
            Debug.Log($"AMHERST solid probe car stops {carOk}/{carOk+carFail} = {Pct(carOk,carOk+carFail)} {Mark(carOk>.98f*(carOk+carFail))} (objects {tried})");
            Debug.Log($"AMHERST solid probe walker stops {walkOk}/{walkOk+walkFail} = {Pct(walkOk,walkOk+walkFail)} {Mark(walkOk>.98f*(walkOk+walkFail))}");
            var by=new StringBuilder();foreach(var p in laneBy)by.Append($" {p.Key} {p.Value}");
            Debug.Log($"AMHERST solid probe lane samples {lanePoints} seed {laneSeed} hash {laneHash:X16}");
            Debug.Log($"AMHERST solid probe lane blocks {laneBlocked}/{lanePoints} = {Pct(laneBlocked,lanePoints)} {Mark(laneBlocked<.002f*lanePoints)}:{by}");
            by.Clear();foreach(var p in walkBy)by.Append($" {p.Key} {p.Value}");
            Debug.Log($"AMHERST solid probe walk and path points touching a shape {walkBlocked}/{walkPoints} = {Pct(walkBlocked,walkPoints)} by source:{by}");
            Debug.Log($"AMHERST solid probe traps {traps}/{trapTries} {Mark(traps==0)}{notes}");
            Debug.Log($"AMHERST solid probe diagonal slide past posts {slideOk}/{slideTries} {Mark(slideOk>=.9f*slideTries)}, slide along walls {wallSlideOk}/{wallSlideTries} {Mark(wallSlideOk>=.9f*wallSlideTries)}");
            var miss=new StringBuilder();foreach(var m in missed)miss.Append(FormattableString.Invariant($" ({m.x:F1},{m.y:F1})"));
            Debug.Log($"AMHERST solid probe drawn landmark geometry on paving with a shape or building over it {covered}/{drawn} = {Pct(covered,drawn)}; first uncovered:{miss}");
            yield return Solid8DriveCheck();
        }
        // A cell begun and then left behind must not keep the next one from being made.
        IEnumerator Solid425Behind(string site){
            var mid=WorldData.Cell(player);
            Vector2Int behind=mid,ahead=mid;
            float far=0;
            foreach(var key in town.Solid425Keys()){
                float d=(WorldData.Origin(key)+Vector2.one*(WorldData.Size*.5f)-player).magnitude;
                if(d>far){far=d;behind=key;}
                if(key!=mid&&solid8.cells.ContainsKey(key)&&(WorldData.Cell(player+new Vector2(61,0))==key||WorldData.Cell(player-new Vector2(61,0))==key||
                    WorldData.Cell(player+new Vector2(0,61))==key||WorldData.Cell(player-new Vector2(0,61))==key))ahead=key;
            }
            if(ahead==mid||far<62+WorldData.Size){Debug.Log($"AMHERST solid probe cell left behind {site}: no pair of cells here");yield break;}
            solid8.next=null;
            Solid8Cell(behind,true);
            bool begun=solid8.next!=null&&solid8.nextKey==behind;
            solid8.cells[ahead].parts=-1;                      // out of date, still solid
            int frames=0;
            while(frames<120&&(!solid8.cells.TryGetValue(ahead,out var made)||made.parts!=town.Solid8Parts(ahead))){frames++;yield return null;}
            Debug.Log($"AMHERST solid probe cell left behind {site}: {behind} begun {begun}, {ahead} made after {frames} frames {(begun&&frames<120?"PASS":"FAIL")}");
        }
        // The real car at 9 m/s into one of each prop, then a long drive for the cost.
        IEnumerator Solid8DriveCheck(){
            Teleport(new Vector2(670,-1042),0);
            yield return new WaitForSecondsRealtime(4);
            while(kerbside!=null&&!kerbside.Idle(player))yield return null;
            var sites=new[]{new Vector2(670,-1042),new Vector2(712,-1075),new Vector2(-398,1500),new Vector2(-385,1400),new Vector2(-2747,3446)};
            var seen=new Dictionary<string,int>();
            var ahead=new RaycastHit[1];
            foreach(var at in sites){
                Teleport(at,0);
                yield return new WaitForSecondsRealtime(4);
                while(kerbside!=null&&!kerbside.Idle(player))yield return null;
                Solid8Rebuild(at,Vector2.up);
                var list=new List<Solid8Shape>();
                int n=solid8.Query(at,50,solid8Found);
                for(int i=0;i<n;i++){
                    var s=solid8Found[i];
                    if(s.source==Solid8Source.Prop||s.source==Solid8Source.Mailbox||s.source==Solid8Source.Tree||s.source==Solid8Source.Post||s.source==Solid8Source.Pole)list.Add(s);
                }
                foreach(var s in list){
                    if(s.dead)continue;
                    string kind=s.source==Solid8Source.Prop?((KerbsideKit.Kind)s.element).ToString():s.source+(s.strength>0?" breakable":"");
                    if(seen.TryGetValue(kind,out int c)&&c>=2)continue;
                    float ground=data.Height(s.c);
                    for(int k=0;k<8;k++){
                        var dir=WorldData.Direction(k*Mathf.PI/4+.09f);
                        var start=s.c-dir*8;
                        if(town.Blocked(start,.95f)||town.Blocked(start+dir*3,.95f)||town.Blocked(s.c,.91f)||town.Blocked(s.c-dir*2,.91f))continue;
                        Solid8Rebuild(start,dir);
                        // Only a clear run at this one thing counts.
                        var rot=Quaternion.LookRotation(new Vector3(dir.x,0,-dir.y),Vector3.up);
                        var way=new Vector3(dir.x,0,-dir.y);
                        var origin=new Vector3(start.x,ground+.75f,-start.y);
                        if(Physics.CheckBox(origin,new Vector3(1,.35f,2.1f),rot,1<<Solid8Layer))continue;
                        if(!Physics.BoxCast(origin,new Vector3(.9f,.3f,.1f),way,out var hit,rot,9,1<<Solid8Layer))continue;
                        if(s.slot<0||hit.collider.transform!=solid8Pool[Solid8Kind(s)][s.slot].t)continue;
                        seen[kind]=c+1;
                        ParkPhysics();walking=false;floor=null;player=parked=lastPose=start;heading=parkedHeading=WorldData.Heading(dir);speed=9;
                        int broken=solid8Broken;bool engaged=false;float after=0,top=0;
                        for(int i=0;i<70;i++){
                            Motor(.02f,.35f,0,false);
                            engaged|=motoring;
                            if(!motoring)break;
                            if(solid8Broken>broken)after=Mathf.Max(after,speed);
                            top=Mathf.Max(top,Vector2.Dot(player-s.c,dir));
                            if(Vector2.Dot(player-s.c,dir)>3)break;
                        }
                        Debug.Log(FormattableString.Invariant($"AMHERST solid probe real car into {kind} at ({s.c.x:F1},{s.c.y:F1}) strength {s.strength:F0}: broke {solid8Broken-broken}, got {top:F2} m past, speed {speed:F1} (after break {after:F1}), engaged {engaged}"));
                        ParkPhysics();speed=0;
                        break;
                    }
                }
            }
            // Cost while moving at 14 m/s through town.
            foreach(var run in new[]{(from:new Vector2(-398,1680),to:new Vector2(-398,1250),name:"downtown"),(from:new Vector2(670,-1042),to:new Vector2(-55,-915),name:"residential")}){
                Teleport(run.from,0);
                yield return new WaitForSecondsRealtime(4);
                var route=data.Route(run.from,data.Pin(run.to,"Solid"));
                foreach(var key in new List<Vector2Int>(solid8.cells.Keys))solid8.Drop(key);   // every cell is new again
                Solid8Rebuild(player,Vector2.up);
                solid8Sum=solid8Worst=solid8Gather=solid8Assign=0;solid8Frames=0;solid8.worstBuild=solid8.buildTotal=0;solid8.builds=0;
                int next=1,frames=0,placed=0;float travelled=0;
                while(next<route.Count&&frames<2400){
                    var goal=route[next];
                    var d=goal-player;
                    float step=14*Mathf.Min(.02f,Mathf.Max(.008f,Time.deltaTime));
                    if(d.magnitude<=step){next++;continue;}
                    player=parked=player+d.normalized*step;heading=parkedHeading=WorldData.Heading(d);speed=14;travelled+=step;frames++;
                    town.Stream(player);
                    yield return null;
                    placed+=solid8Placed;
                }
                speed=0;
                Debug.Log(FormattableString.Invariant($"AMHERST solid probe cost {run.name}: {travelled:F0} m, {solid8Frames} frames, mean {solid8Sum/Math.Max(1,solid8Frames):F3} ms, worst {solid8Worst:F2} ms (gather {solid8Gather/Math.Max(1,solid8Frames):F3}, assign {solid8Assign/Math.Max(1,solid8Frames):F3} mean), cell builds {solid8.builds} mean {solid8.buildTotal/Math.Max(1,solid8.builds):F2} worst {solid8.worstBuild:F2} ms; {(solid8Sum/Math.Max(1,solid8Frames)<.3?"PASS":"FAIL")}"));
                var use=new int[4];for(int k=0;k<4;k++)use[k]=solid8Sizes[k]-solid8Free[k].Count;
                long before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<200;i++){Solid8Want(player,Vector2.up);Solid8Fill(120);Solid8Step(player,player+new Vector2(.03f,0));}
                Debug.Log($"AMHERST solid probe pool in use {use[0]}/{solid8Sizes[0]} boxes {use[1]}/{solid8Sizes[1]} capsules {use[2]}/{solid8Sizes[2]}+{use[3]}/{solid8Sizes[3]} breakable; 200 refreshes allocated {GC.GetAllocatedBytesForCurrentThread()-before} bytes");
            }
            Debug.Log($"AMHERST solid probe done, broke {solid8Broken}");
        }
    }
}
#endif
