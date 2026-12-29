using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using Solver=Amherst.Deform124Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        Deform124Patch deform124Patch,deform124Opposite;
        Wreck31Car deform124Other;
        float deform124OtherDv;

        static Deform124Patch Deform124Local(Wreck31Car c,Vector3 at,Vector3 normal,float dv){
            var inverse=Quaternion.Inverse(c.turn);
            var local=inverse*(at-c.at);
            var n=normal.sqrMagnitude>.001f?inverse*normal:(Vector3.up*.65f-local);
            return Deform124Patch.Single(local,n.sqrMagnitude>.001f?n.normalized:Vector3.back,Mathf.Min(40,dv));
        }
        static void Deform124Scale(ref Deform124Patch patch,float dv){
            float sum=0;
            for(int i=0;i<patch.count;i++)sum+=patch[i].dv;
            if(sum<=0)return;
            for(int i=0;i<patch.count;i++){
                var h=patch[i];h.dv*=dv/sum;patch[i]=h;
            }
        }
        static Deform124Patch Deform124Capture(Collision hit,Wreck31Car c,float dv,float sign){
            var patch=new Deform124Patch();
            var inverse=Quaternion.Inverse(c.turn);
            for(int i=0;i<hit.contactCount;i++){
                var point=hit.GetContact(i);
                float weight=Mathf.Abs(Vector3.Dot(point.impulse,point.normal));
                // Keep the strongest contacts when a compound collider reports more than four.
                int j=patch.count;
                if(j==4){
                    j=0;for(int k=1;k<4;k++)if(patch[k].dv<patch[j].dv)j=k;
                    if(weight<=patch[j].dv)continue;
                }else patch.count++;
                patch[j]=new Deform124Contact{point=inverse*(point.point-c.at),inward=inverse*(point.normal*sign),dv=weight};
            }
            float sum=0;
            for(int i=0;i<patch.count;i++)sum+=patch[i].dv;
            if(sum<=.001f)for(int i=0;i<patch.count;i++){
                var p=patch[i];p.dv=1;patch[i]=p;
            }
            Deform124Scale(ref patch,dv);
            return patch;
        }
        void Deform124Remember(Collision hit,Collider other){
            var mine=new Wreck31Car(Wreck31Active,chassis.position,chassis.rotation,Missions13Kind);
            deform124Patch=Deform124Capture(hit,mine,1,1);
            deform124Other=default;
            var struck=other?other.attachedRigidbody:null;
            if(!struck)return;
            foreach(var s in crash8Cars){
                if(s==null||!s.active||struck!=s.body)continue;
                long key=Wreck31LooseKey(s);
                if(key==0)return;
                deform124Other=new Wreck31Car(key,struck.position,struck.rotation,s.type);
                deform124OtherDv=Mathf.Min(40,Mathf.Min(hit.impulse.magnitude/struck.mass,hit.relativeVelocity.magnitude*1.25f));
                deform124Opposite=Deform124Capture(hit,deform124Other,deform124OtherDv,-1);
                if(deform124OtherDv>5)s.damage=Mathf.Max(s.damage,deform124OtherDv);
                return;
            }
        }
        static int Deform124Model(long key){
            if(key<=-61&&key>=-70)key+=60;
            return key>=-5&&key<0?1:key>=-10&&key<=-6?0:-1;
        }
        static int Deform124Type(Wreck31Car c){
            if(c.key<=-51&&c.key>=-55)return Cars18.Muscle;
            if(c.key<=-56&&c.key>=-60)return Cars18.Hatchback;
            return c.type;
        }
        Bounds Deform124Bounds(Wreck31Car c){
            // Use the same measurements on a server without a rendered player.
            int model=Deform124Model(c.key);
            if(model==1)return new Bounds(new Vector3(0,.72f,.17f),new Vector3(1.93f,1.18f,4.32f));
            if(model==0)return new Bounds(new Vector3(0,.69f,.075f),new Vector3(1.98f,1.12f,4.46f));
            int type=Deform124Type(c);
            if(type>=0){
                var b=Cars18.Body(type);
                return new Bounds(new Vector3(0,(b.height+.14f)*.5f,0),new Vector3(2*b.width,b.height-.14f,2*b.length));
            }
            return new Bounds(new Vector3(0,.8f,0),new Vector3(c.width,1.32f,c.length));
        }

        void Deform124Impact(Wreck31Car c,Deform124Patch patch,float amount,int responsible){
            if(coop16Client||c.key==0||patch.count==0)return;
            float dv=0;Vector3 center=default;
            for(int i=0;i<patch.count;i++){var h=patch[i];center+=h.point*h.dv;dv+=h.dv;}
            if(!(dv>=2.49f)||Wreck31At(c.key)?.exploded==true)return;
            center/=dv;
            if(c.key==Wreck31Active)crash8DentHits++;
            if(amount>0)Wreck31Hit(c,c.at+c.turn*center,amount,responsible);
            Deform124Receive(c,patch);
            Deform124Send(c,patch);
        }
        void Deform124Receive(Wreck31Car c,in Deform124Patch hit){
            var r=Wreck31Get(c);
            Deform124Queue(r,hit);
            impactFrame38=Time.frameCount;
        }

        // Jobs borrow a slot only until their uploads have landed. Waiting bodies keep
        // their events in order and never share mutable skin buffers with another job.
        sealed class Deform124State {
            internal Solver.Result result;
            internal int meshBytes;
            internal Deform124Worker running;
            internal Crash8Shape_ shape;
            internal Bounds bounds;
            internal bool ready,sleeping;
            internal Cars128Bend cars128Bend;
        }
        sealed class Deform124Worker {
            internal Solver job;
            internal JobHandle handle;
            internal Wreck31Record record;
            internal int cursor,phase;
            internal int deform127Channel,deform127Sent;
            internal Crash8Blow mark;
            internal Deform126Cuts cut126;
            internal Deform126Steel steel126;
            internal int broken126;
            internal bool cutNeeded126;
            internal void Init(){
                if(job.nodes.IsCreated)return;
                Burst21.Renew(ref job.nodes,Solver.Count);
                Burst21.Renew(ref job.links,1400);
                Burst21.Renew(ref job.offsets,Solver.Count);
                Burst21.Renew(ref job.result,1);
            }
            internal void Dispose(){
                handle.Complete();
                cut126.Dispose();
                Burst21.Free(ref job.nodes);Burst21.Free(ref job.links);
                Burst21.Free(ref job.offsets);Burst21.Free(ref job.result);
            }
        }
        struct Deform124Event {
            internal Wreck31Record record;
            internal Deform124Patch patch;
            internal Crash8Blow scrape;
        }
        readonly List<Deform124Event> deform124Queue=new List<Deform124Event>(256);
        readonly Deform124Worker[] deform124Workers=new Deform124Worker[6];
        int deform124Active,deform124Next,deform124Frame=-1;
        bool Deform124Busy=>deform124Active!=0||deform124Queue.Count!=0;
        void Deform124Queue(Wreck31Record r,Deform124Patch patch,Crash8Blow scrape=default){
            if(r.deform124==null){
                r.car.type=Deform124Type(r.car);
                r.deform124=new Deform124State{bounds=Deform124Bounds(r.car)};
            }
            deform124Queue.Add(new Deform124Event{record=r,patch=patch,scrape=scrape});
        }
        static float Deform124ReadMm(byte[] bytes,int i)=>(short)(bytes[i]|bytes[i+1]<<8)*.001f;
        static void Deform124WriteMm(byte[] bytes,int i,float v){
            int mm=Mathf.RoundToInt(v*1000);
            bytes[i]=(byte)mm;bytes[i+1]=(byte)(mm>>8);
        }
        void Deform124Start(Deform124Worker w,int index){
            var e=deform124Queue[index];deform124Queue.RemoveAt(index);
            var r=e.record;var state=r.deform124;
            w.Init();w.record=r;state.running=w;deform124Active++;
            w.cursor=0;w.phase=0;w.mark=e.scrape;
            w.deform127Channel=w.deform127Sent=0;
            if(e.scrape.scrape){
                int which=Deform124Model(r.car.key);
                if(which>=0)state.shape??=crash8Bodies[which];
                if(state.shape==null||!state.shape.personal){Deform124Stop(w);return;}
                Car10Mark(state.shape,e.scrape);w.phase=3;
                return;
            }
            Fix127PrepareDent(w,state.bounds,e.patch,r.damage.deform124);
            w.handle=w.job.Schedule();
        }
        static void Fix127PrepareDent(Deform124Worker w,Bounds bounds,Deform124Patch patch,byte[] bytes){
            w.job.bounds=bounds;w.job.patch=patch;
            for(int i=0;i<Solver.Count;i++){
                int at=i*6;
                w.job.offsets[i]=bytes==null?default:new Vector3(Deform124ReadMm(bytes,at),Deform124ReadMm(bytes,at+2),Deform124ReadMm(bytes,at+4));
            }
        }
        void Deform124Stop(Deform124Worker w){
            w.record.deform124.running=null;
            w.record=null;w.handle=default;deform124Active--;
        }
        void Deform124Store(Deform124Worker w,Wreck31Damage d){
            var r=w.record;
            var value=w.job.result[0];
            var bytes=d.deform124??=new byte[Deform124Bytes];
            for(int i=0;i<Solver.Count;i++){
                int at=i*6;var p=w.job.offsets[i];
                Deform124WriteMm(bytes,at,p.x);Deform124WriteMm(bytes,at+2,p.y);Deform124WriteMm(bytes,at+4,p.z);
            }
            // A later blow can straighten a rail but cannot mend a torn mount.
            int flags=Solver.Count*6;
            int previous=d.deform124Parts|bytes[flags]|(bytes[flags+1]<<8);
            d.deform124Parts=previous|value.parts;
            bytes[flags]=(byte)d.deform124Parts;bytes[flags+1]=(byte)(d.deform124Parts>>8);
            if(r!=null){
                var state=r.deform124;
                w.broken126=w.job.patch.count>0?value.parts&~previous:0;
                state.result=value;
                w.steel126=Deform126Form(r);
                w.cutNeeded126=d.deform124Parts!=0||value.left>.058f||value.right>.058f||
                    value.front>.058f||value.rear>.058f||state.shape?.metal126;
            }
            var patch=w.job.patch;
            if(patch.count>0){
                float dv=0;
                for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
                w.mark=new Crash8Blow{centre=patch.a.point,inward=patch.a.inward,dv=dv};
                if(!coop16Client&&!d.Burning&&!d.exploded){
                    int flats=d.Flats;
                    for(int i=0;i<4;i++){
                        float stress=i==0?value.rf:i==1?value.lf:i==2?value.rr:value.lr;
                        // At the tower stop the rim collapses. Only the damage channel changes.
                        d.wheel[i]=stress>=.066f?1:Mathf.Max(d.wheel[i],Mathf.Clamp01((stress-.016f)*4.6f));
                    }
                    // A bent radiator restricts cooling. Repeated blows to the same
                    // flattened end still wear the engine, even after travel runs out.
                    d.cooling=Mathf.Max(d.cooling,Mathf.Clamp01(value.front*.83f));
                    d.steeringOffset=Mathf.Clamp(d.steeringOffset+(d.wheel[0]-d.wheel[1])*.21f,-2.5f,2.5f);
                    float wear=Mathf.Min(.024f,.00016f*dv*dv);
                    if(d.engine<.8f)d.Impact(Wreck31Damage.Zone.Front,patch.a.point.x<0?1:0,wear);
                    if(r!=null){
                        if(flats!=d.Flats)Wreck31Flat(r);
                        Wreck31Send(r);
                    }
                }
            }
            if(r!=null)Deform124Refit(r.car.key,value);
        }
        bool Deform124Advance(Deform124Worker w,bool flush){
            // Each cut depends on the preceding cut. Wait only at the upload boundary.
            if(w.phase!=1){
                if(!flush&&!w.handle.IsCompleted)return false;
                w.handle.Complete();
            }
            var r=w.record;var state=r.deform124;
            if(w.phase==0){
                Deform124Store(w,r.damage);w.phase=1;
                state.sleeping=state.shape==null&&Deform124Model(r.car.key)<0&&(r.car.Map-player).sqrMagnitude>180*180;
                if(Valley.Headless)w.phase=4;
                else if(state.sleeping)Deform124Stop(w);
                return true;
            }
            if(w.phase==4){
                int bit=w.cursor==0?Solver.LeftMirror:w.cursor==1?Solver.RightMirror:w.cursor==2?Solver.DropL126:Solver.DropR126;
                if((w.broken126&bit)!=0)Deform126Drop(w,bit);
                if(++w.cursor==4)Deform124Stop(w);
                return true;
            }
            if(w.phase==1){
                if(state.shape==null){
                    state.shape=Deform124View(r);
                    if(state.shape==null)Deform124Stop(w);
                    return true;
                }
                var shape=state.shape;
                if(shape.template!=null){Deform124BindPeer(shape,r);return true;}
                if(w.cursor==0&&w.cutNeeded126)w.cut126.Clear();
                if(w.cursor==0&&w.cutNeeded126)town.Cars128Mounts(r.car.type,Deform124Model(r.car.key),ref w.cut126.cars128Surface);
                if(w.cursor<shape.parts.Count){
                    var p=shape.parts[w.cursor++];
                    if(p.skin==null)p.skin=new Deform124Skin(p.copy,p.toBody,state.bounds);
                    var bent=p.skin.Schedule(w.job.offsets,w.steel126);
                    if(w.cutNeeded126&&(shape.fleet||p.glass||p.paint||p.lens||p.bounds.max.z>w.steel126.length-.32f||
                        p.bounds.max.x>w.steel126.width*.95f||p.bounds.min.x< -w.steel126.width*.95f))
                        w.handle=p.skin.Cut126(p.copy,w.steel126,w.cut126,p.glass,p.lens,p.paint||shape.fleet,
                            !p.glass&&(shape.fleet||p.paint),w.handle,p.bounds);
                    else w.handle=JobHandle.CombineDependencies(w.handle,bent);
                }
                if(w.cursor==shape.parts.Count){w.cursor=0;w.phase=2;}
                return true;
            }
            var body=state.shape;
            if(w.phase==2){
                if(w.cursor==0&&w.deform127Channel==0){
                    state.cars128Bend??=new Cars128Bend();
                    state.cars128Bend.Publish(w.job,w.steel126,w.cutNeeded126?w.cut126.cars128Surface.pins:default);
                }
                if(w.cursor<body.parts.Count){
                    var p=body.parts[w.cursor];
                    if(!p.skin.Deform127Upload(p.copy,ref w.deform127Channel))return true;
                    w.cursor++;
                    if(p.lens&&p.skin.Deform127Broken){
                        int mask=r.damage.deform124Parts&(Solver.RightLamp|Solver.LeftLamp);
                        if(p.split!=mask){
                            p.split=mask;p.view.sharedMaterials=p.broken;
                            if(w.job.patch.count>0)LifeFx82("fx.lens82",p.view.bounds.center,.35f);
                        }
                    }
                    if(p.filter&&!p.moved){p.filter.sharedMesh=p.copy;p.moved=true;}
                    return true;
                }
                if(w.cutNeeded126&&Deform126Upload(w,body,w.cursor-body.parts.Count)){
                    if(w.deform127Sent==0)w.cursor++;
                    return true;
                }
                Deform124Details(w,body);
                state.ready=true;w.phase=3;
                return true;
            }
            if(body.personal){
                if(!flush&&Deform124Painting(body))return false;
                if(Car10Upload(body,flush))return true;
            }
            Deform124Stop(w);
            return true;
        }
        void Crash8DamageTick(){
            if(!Deform124Busy||deform124Frame==Time.frameCount)return;
            deform124Frame=Time.frameCount;
            crash8Watch_.Restart();
            // Poll each slot once before starting another pass. A slow upload cannot
            // starve the other five bodies. Never wait for unfinished jobs here.
            int idle=0;
            do{
                int slot=deform124Next;deform124Next=(slot+1)%6;
                var w=deform124Workers[slot];
                bool worked=false;
                if(w?.record!=null)worked=Deform124Advance(w,false);
                else if(deform124Queue.Count>0){
                    for(int i=0;i<deform124Queue.Count;i++){
                        if(deform124Queue[i].record.deform124.running!=null)continue;
                        Deform124Start(deform124Workers[slot]??=new Deform124Worker(),i);
                        worked=true;break;
                    }
                }
                idle=worked?0:idle+1;
            }while(idle<6&&Deform124Busy&&crash8Watch_.ElapsedTicks<Stopwatch.Frequency*.0003);
            double ms=crash8Watch_.ElapsedTicks*1000.0/Stopwatch.Frequency;
            crash8DentWorst=System.Math.Max(crash8DentWorst,ms);
#if AMHERST_TESTS
            Deform127Measure(deform124Frame,ms);
#endif
        }
        void Deform124Drain(Wreck31Record r,bool visuals=false){
            if(r.deform124==null)return;
            while(true){
                var active=r.deform124.running;
                int i=0;while(i<deform124Queue.Count&&deform124Queue[i].record!=r)i++;
                // Save the solver result without forcing the renderer to catch up.
                if(active!=null){
                    if(!visuals&&active.phase!=0&&i==deform124Queue.Count)return;
                    Deform124Advance(active,true);continue;
                }
                if(i==deform124Queue.Count)return;
                int slot=0;
                while(slot<deform124Workers.Length-1&&deform124Workers[slot]?.record!=null)slot++;
                var w=deform124Workers[slot]??=new Deform124Worker();
                while(w.record!=null)Deform124Advance(w,true);
                Deform124Start(w,i);
            }
        }
        Deform124Worker fix127SaveWorker;
        readonly Wreck31Damage fix127SaveCopy=new Wreck31Damage();
        string Fix127SaveDamage(Wreck31Record r){
            if(r==null)return null;
            var state=r.deform124;
            if(state==null||!Deform124Busy)return r.damage.Save();
            // Phase zero owns only the solver. Later phases already stored its damage.
            if(state.running?.phase==0)Deform124Advance(state.running,true);
            var d=r.damage;
            foreach(var e in deform124Queue){
                if(e.record!=r||e.patch.count==0)continue;
                // Project queued blows onto a private copy. Live jobs keep their
                // buffers and still apply each hit, decal and network update once.
                if(d!=fix127SaveCopy){
                    Deform124Mechanics(fix127SaveCopy,d);
                    fix127SaveCopy.deform124Parts=d.deform124Parts;
                    var bytes=fix127SaveCopy.deform124??=new byte[Deform124Bytes];
                    if(d.deform124==null)System.Array.Clear(bytes,0,bytes.Length);
                    else System.Buffer.BlockCopy(d.deform124,0,bytes,0,bytes.Length);
                    d=fix127SaveCopy;
                }
                var w=fix127SaveWorker??=new Deform124Worker();
                w.Init();
                Fix127PrepareDent(w,state.bounds,e.patch,d.deform124);
                w.job.Run();
                Deform124Store(w,d);
            }
            return d.Save();
        }
        byte[] Deform124Snapshot(Wreck31Record r){
            Deform124Drain(r);
            return r.damage.deform124;
        }
        void Deform124Restore(Wreck31Record r,byte[] bytes){
            if(bytes==null||bytes.Length!=Deform124Bytes)return;
            for(int i=0;i<Solver.Count*6;i+=2)if(Mathf.Abs(Deform124ReadMm(bytes,i))>.921f){
                r.damage.deform124=null;return;
            }
            Deform124Release(r);
            r.damage.deform124=bytes;
            Deform124Queue(r,default);
        }
        void Deform124Release(Wreck31Record r){
            var state=r.deform124;
            if(state==null)return;
            for(int i=deform124Queue.Count-1;i>=0;i--)if(deform124Queue[i].record==r)deform124Queue.RemoveAt(i);
            if(state.running!=null){
                state.running.handle.Complete();
                Deform124Stop(state.running);
            }
            if(state.shape!=null){
                if(state.shape.personal)Crash8Mend(state.shape.gt?0:1);
                else Deform124Destroy(state.shape);
            }
            r.deform124=null;r.damage.deform124Parts=0;
            Deform124Refit(r.car.key,default);
        }
        // A distant wreck keeps only its millimeters. Hysteresis avoids rebuilding
        // the same shell at the edge of the detail range.
        void Deform124Distance(Wreck31Record r,float distance){
            var state=r.deform124;
            if(state==null||state.running!=null||Deform124Model(r.car.key)>=0)return;
            if(state.ready&&distance>205*205&&state.shape!=null&&state.shape.fleet){
                Deform124Destroy(state.shape);
                state.shape=null;state.ready=false;state.sleeping=true;
            }else if(state.sleeping&&distance<155*155&&r.damage.deform124!=null&&r.car.type>=0){
                state.sleeping=false;
                Deform124Queue(r,default);
            }
        }
        void Deform124Dispose(){
            foreach(var r in wreck31Live)Deform124Release(r);
            foreach(var w in deform124Workers)w?.Dispose();
            fix127SaveWorker?.Dispose();
            Deform126Dispose();
        }
    }
}
