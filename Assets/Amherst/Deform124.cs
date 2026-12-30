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
            // Contact centers are already in the local space used by damage zones.
            if(amount>0&&c.width>0&&c.length>0){
                var zone=Wreck31Damage.Locate(center.x*2/c.width,center.z*2/c.length,center.y,out int corner);
                Wreck31Apply(c,zone,corner,amount,responsible);
            }
            Deform124Receive(c,patch);
            Deform124Send(c,patch);
        }
        void Deform124Receive(Wreck31Car c,in Deform124Patch hit){
            var r=Wreck31Get(c);
            Deform124Queue(r,hit);
#if AMHERST_TESTS
            r.deform124.dent234Accepted++;
            if(dent234Reports!=null&&c.key!=dent234Target)dent234WrongCar=true;
#endif
            impactFrame38=Time.frameCount;
            // Start a warm job even when the hit arrives after the last draw.
            if(deform124Queue.Count!=1||r.deform124.running!=null)return;
            if(!Valley.Headless&&r.deform124.shape==null){
                int model=Deform124Model(c.key),type=r.car.type;
                if(model>=0){
                    if(c.key!=Wreck31Own(Coop16Me,model==1)||crash8Bodies[model]==null)return;
                }else if((uint)type>=deform129Spare.Length||deform129Spare[type]==null)return;
            }
            foreach(var worker in deform124Workers){
                if(worker==null||worker.record!=null||!worker.job.nodes.IsCreated)continue;
                Fix132DentClock(impactFrame38);
                if(Fix132DentLeft<=0)return;
                long start=Stopwatch.GetTimestamp();
                Deform124Start(worker,0);
                JobHandle.ScheduleBatchedJobs();
                fix132DispatchTicks+=Stopwatch.GetTimestamp()-start;
                Fix132DentPeak();
                break;
            }
        }

        // Jobs borrow a slot only until their uploads have landed. Waiting bodies keep
        // their events in order and never share mutable skin buffers with another job.
        sealed class Deform124State {
            internal Solver.Result result;
            internal Deform124Patch dent242Marks;
            internal void Dent242Remember(Crash8Blow blow){
                var mark=Deform124Skin.Dent242Mark(blow);
                if(!Dent242Valid(mark,bounds))return;
                if(dent242Marks.count==4){
                    dent242Marks.a=dent242Marks.b;dent242Marks.b=dent242Marks.c;dent242Marks.c=dent242Marks.d;
                    dent242Marks.count--;
                }
                dent242Marks[dent242Marks.count]=mark;
                dent242Marks.count++;
            }
            internal int meshBytes;
            internal Deform124Worker running;
            internal Crash8Shape_ shape;
            internal Bounds bounds;
            internal bool ready,sleeping;
            internal Cars128Bend cars128Bend;
#if AMHERST_TESTS
            internal int deform129First=-1;
            internal int dent234Accepted,dent234Loose;
#endif
        }
        sealed class Deform124Worker {
            internal Solver job;
            internal JobHandle handle,deform129Bend;
            internal Crash8Part deform129Lead;
            internal Deform126Loose deform129Piece;
            internal int deform129At;
            internal int dent229Pass,dent229Panel;
            internal bool dent229First;
            internal Wreck31Record record;
            internal int cursor,phase,dent243Parts;
            internal int deform127Channel,deform127Sent;
            internal Crash8Blow mark;
            internal Deform126Cuts cut126;
            internal Deform126Steel steel126;
            internal int broken126;
            internal bool cutNeeded126,dent243Restore;
            internal void Init(){
                if(job.nodes.IsCreated)return;
                Burst21.Renew(ref job.deform129Mm,Deform124Bytes);
                Burst21.Renew(ref job.nodes,Solver.Count);
                Burst21.Renew(ref job.links,1400);
                Burst21.Renew(ref job.offsets,Solver.Count);
                Burst21.Renew(ref job.result,1);
            }
            internal void Dispose(){
                handle.Complete();deform129Bend.Complete();
                Burst21.Free(ref job.deform129Mm);
                cut126.Dispose();
                Burst21.Free(ref job.nodes);Burst21.Free(ref job.links);
                Burst21.Free(ref job.offsets);Burst21.Free(ref job.result);
            }
        }
        struct Deform124Event {
            internal Wreck31Record record;
            internal Deform124Patch patch;
            internal Crash8Blow scrape;
            internal byte[] dent243Snapshot;
            internal Deform124Patch dent243Marks;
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
        enum Deform129Step { Queue,Prepare,Solver,Bend,Store,Refit,Bind,Cut,Plates,Positions,Normals,Tangents,
            Dent208UV,Indices,Upload,Layers,Drop,Drop157Mesh,Dent220Finish,Drop157Box,Drop157Wake,Paint,Dispatch,Fleet,Impact,Count }
        partial void Deform129Mark(Deform129Step step);
        void Deform124Start(Deform124Worker w,int index){
            var e=deform124Queue[index];deform124Queue.RemoveAt(index);
            var r=e.record;var state=r.deform124;
            Deform129Mark(Deform129Step.Prepare);
            w.Init();w.record=r;state.running=w;deform124Active++;
            w.cursor=0;w.phase=0;w.mark=e.scrape;w.dent243Parts=r.damage.deform124Parts;
            w.dent243Restore=e.dent243Snapshot!=null;
            if(w.dent243Restore){
                r.damage.deform124=e.dent243Snapshot;
                state.dent242Marks=e.dent243Marks;
            }
            w.deform127Channel=w.deform127Sent=w.deform129At=0;
            w.deform129Lead=null;
            w.deform129Bend=default;
            if(e.scrape.scrape){
                int which=Deform124Model(r.car.key);
                if(which>=0)state.shape??=crash8Bodies[which];
                if(state.shape==null||!state.shape.personal){Deform124Stop(w);return;}
                state.Dent242Remember(e.scrape);
                state.shape.hits++;w.phase=3;
                foreach(var p in state.shape.parts)if(p.paint)
                    w.handle=JobHandle.CombineDependencies(w.handle,p.skin.Dent208Paint(e.scrape));
                return;
            }
            Fix127PrepareDent(w,state.bounds,e.patch,r.damage.deform124);
            Deform129Mark(Deform129Step.Solver);
            w.handle=w.job.Schedule();
            Deform129Mark(Deform129Step.Bind);
            w.steel126=Deform126Form(r);
            if(w.dent243Restore)w.steel126.flags=0;
            var saved=r.damage.deform124;
            if(saved!=null)w.steel126.flags|=saved[Deform124Bytes-2]|saved[Deform124Bytes-1]<<8;
            state.sleeping=state.shape==null&&Deform124Model(r.car.key)<0&&(r.car.Map-player).sqrMagnitude>180*180;
            if(Valley.Headless||state.sleeping)return;
            state.shape??=Deform124View(r);
            if(state.shape!=null)state.shape.dent243Dirty=true;
            Deform129Bend(w,state.shape);
        }
        void Deform129Bend(Deform124Worker w,Crash8Shape_ shape){
            if(shape?.deform129Lead==null)return;
            Deform129Mark(Deform129Step.Bend);
            w.deform129Lead=shape.deform129Lead;
            w.deform129Bend=w.deform129Lead.skin.Schedule(w.job,w.steel126,w.handle);
        }
        static void Fix127PrepareDent(Deform124Worker w,Bounds bounds,Deform124Patch patch,byte[] bytes){
            w.job.bounds=bounds;w.job.patch=patch;
            w.job.deform129Load=bytes!=null;
            if(bytes!=null)w.job.deform129Mm.CopyFrom(bytes);
        }
        void Deform124Stop(Deform124Worker w){
            if(w.record==deform129Primer){
                var body=w.record.deform124.shape;
                body.dent243Revision=0;
                foreach(var p in body.parts){p.moved=false;p.dent243Revision=0;}
                body.screen.dent243Revision=body.lamp.dent243Revision=body.dent243Gap.dent243Revision=body.dent243Flap.dent243Revision=0;
                var spare=deform129Primer.deform124.shape;
                deform129Spare[spare.deform129Type]=spare;
                deform129Primer=null;
            }
            if(w.deform129Piece!=null){
                w.deform129Piece.deform129Reserved=false;
                w.deform129Piece=null;
            }
            foreach(var piece in deform126Loose)if(piece?.dent243Waiting==w){
                piece.dent243Waiting=null;piece.deform129Reserved=false;
            }
            w.record.deform124.running=null;
            w.record=null;w.handle=default;w.deform129Lead=null;deform124Active--;
        }
        void Deform124Store(Deform124Worker w,Wreck31Damage d){
            var r=w.record;
            var value=w.job.result[0];
            var bytes=d.deform124??=new byte[Deform124Bytes];
            NativeArray<byte>.Copy(w.job.deform129Mm,bytes,Solver.Count*6);
            // A later blow can straighten a rail but cannot mend a torn mount.
            int flags=Solver.Count*6;
            int previous=(w.dent243Restore?0:d.deform124Parts)|bytes[flags]|(bytes[flags+1]<<8);
            d.deform124Parts=previous|value.parts;
            bytes[flags]=(byte)d.deform124Parts;bytes[flags+1]=(byte)(d.deform124Parts>>8);
            if(r!=null){
                var state=r.deform124;
                w.broken126=w.job.patch.count>0?value.parts&~previous:0;
                int shown=w.dent243Parts;
                w.dent243Parts=d.deform124Parts;
                if(!Valley.Headless&&state.shape!=null)d.deform124Parts=shown;
                state.result=value;
                w.steel126.flags=previous;
                w.steel126.Deform129Finish(value);
                w.cutNeeded126=r==deform129Primer||w.dent243Parts!=0||value.left>.058f||value.right>.058f||
                    value.front>.058f||value.rear>.058f||state.shape?.gap126;
            }
            var patch=w.job.patch;
            if(patch.count>0){
                float dv=0;
                for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
                w.mark=new Crash8Blow{centre=patch.a.point,inward=patch.a.inward,dv=dv};
                r?.deform124.Dent242Remember(w.mark);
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
            if(r!=null){
                Deform129Mark(Deform129Step.Refit);
                Deform124Refit(r.car.key,value);
            }
        }
        bool Deform124Advance(Deform124Worker w,bool flush){
            // Each cut depends on the preceding cut. Wait only at the upload boundary.
            if(w.phase!=1){
                if(!flush&&!w.handle.IsCompleted)return false;
                w.handle.Complete();
            }
            var r=w.record;var state=r.deform124;
            if(w.phase==0){
                Deform129Mark(Deform129Step.Store);
                Deform124Store(w,r.damage);
                if(Valley.Headless)w.phase=4;
                else if(state.sleeping||state.shape==null)Deform124Stop(w);
                else {w.phase=5;w.handle=w.deform129Bend;}
                return true;
            }
            if(w.phase==5){
                var shape=state.shape;
                if(shape.template!=null&&w.deform129Lead==null){
                    Deform129Mark(Deform129Step.Bind);
                    Deform124BindPeer(shape,state.bounds);
                    if(shape.template==null){
                        Deform129Bend(w,shape);
                        w.handle=w.deform129Bend;
                    }
                    return true;
                }
                w.dent229Pass=0;w.dent229Panel=0;w.dent229First=true;
                w.phase=1;
                return true;
            }
            if(w.phase==4){
                Deform129Mark(Deform129Step.Drop);
                int bit=w.cursor==0?Solver.LeftMirror:w.cursor==1?Solver.RightMirror:w.cursor==2?Solver.DropL126:Solver.DropR126;
                if((w.broken126&bit)!=0)Deform126Drop(w,bit);
                if(++w.cursor==4)Deform124Stop(w);
                return true;
            }
            if(w.phase==1){
                var shape=state.shape;
                Deform129Mark(Deform129Step.Bind);
                if(shape.template!=null){Deform124BindPeer(shape,state.bounds);return true;}
                if(shape.fleet&&!shape.screen.go){Deform129Glass(shape,state.bounds);return true;}
                // Check the queue budget after each panel. Gather every seam before applying any.
                while(w.dent229Pass<2&&shape.dent208Welds.IsCreated){
                    while(w.dent229Panel<shape.parts.Count){
                        var panel=shape.parts[w.dent229Panel++];
                        if(!panel.paint)continue;
                        bool finish=w.dent229Pass==1;
                        if(!finish&&panel!=w.deform129Lead)panel.skin.Schedule(w.job,w.steel126);
                        w.handle=panel.skin.Dent208Join(shape.dent208Welds,w.dent229First,finish,w.handle);
                        w.dent229First=false;
                        return true;
                    }
                    w.dent229Panel=0;w.dent229Pass++;
                }
                if(w.cutNeeded126&&w.dent229Pass<3){
                    w.cut126.Clear();w.dent229Pass=3;
                    return true;
                }
                if(w.cutNeeded126&&w.dent229Pass==3){
                    town.Cars128Mounts(r.car.type,Deform124Model(r.car.key),ref w.cut126.cars128Surface);
                    w.dent229Pass=4;
                    return true;
                }
                if(w.cursor<shape.parts.Count){
                    var p=shape.parts[w.cursor++];
                    Deform129Mark(Deform129Step.Bend);
                    if(p!=w.deform129Lead&&!(p.paint&&shape.dent208Welds.IsCreated))p.skin.Schedule(w.job,w.steel126);
                    // Restore paint without applying the impact forces again.
                    var bent=w.job.patch.count==0?p.skin.Dent242Paint(state.dent242Marks,w.dent243Restore):p.skin.Dent208Paint(w.mark);
                    Deform129Mark(Deform129Step.Cut);
                    if(w.cutNeeded126&&(shape.fleet||p.glass||p.paint||p.lens||p.bounds.max.z>w.steel126.length-.32f||
                        p.bounds.max.x>w.steel126.width*.95f||p.bounds.min.x< -w.steel126.width*.95f))
                        w.handle=p.skin.Cut126(w.steel126,w.cut126,p.glass,p.lens,
                            p.paint&&!shape.fleet&&p.bounds.min.z>=w.steel126.Hinge-.04f&&
                            p.bounds.min.y>w.steel126.lamp.y&&p.bounds.size.x>w.steel126.width,w.handle,p.bounds);
                    else w.handle=JobHandle.CombineDependencies(w.handle,bent);
                }
                if(w.cursor==shape.parts.Count){w.cursor=0;w.phase=2;}
                return true;
            }
            var body=state.shape;
            if(w.phase==2){
                if(w.cursor<body.parts.Count){
                    var p=body.parts[w.cursor];
                    Deform129Mark((Deform129Step)((int)Deform129Step.Positions+w.deform127Channel));
                    if(p.skin.Deform129Upload(p.Dent243Target(),p.moved,ref w.deform127Channel,ref w.deform129At)){
                        p.dent243Prepared=body.dent243Revision+1;
                        w.cursor++;
                    }
                    return true;
                }
                int step=w.cursor-body.parts.Count;
                Deform129Mark(step>=2&&step<=5?Deform129Step.Drop:Deform129Step.Layers);
                if(w.cutNeeded126&&Deform126Upload(w,body,step)){
                    if(w.deform127Sent==0)w.cursor++;
                    return true;
                }
            }else{
                // A scrape reuses the last cut and changes only painted panels.
                while(w.cursor<body.parts.Count){
                    var p=body.parts[w.cursor];
                    if(!p.paint){w.cursor++;continue;}
                    Deform129Mark(Deform129Step.Dent208UV);
                    if(p.skin.Deform129Upload(p.Dent243Target(),p.moved,ref w.deform127Channel,ref w.deform129At)){
                        p.dent243Prepared=body.dent243Revision+1;
                        w.cursor++;
                    }
                    return true;
                }
            }
            // The fleet has already submitted its old meshes by LateUpdate.
            if(!flush&&(body.fleet&&dent243Late||Fix132DentLeft-crash8Watch_.ElapsedTicks<Stopwatch.Frequency/10000))return false;
            Dent243Publish(w,body);
            Deform124Stop(w);
            return true;
        }
        bool dent243Late;
        void Dent243Publish(Deform124Worker w,Crash8Shape_ body){
            var r=w.record;var state=r.deform124;
            bool scrape=w.phase==3;
            int revision=body.dent243Revision+1;
            Deform129Mark(Deform129Step.Paint);
            foreach(var p in body.parts){
                if(!scrape||p.paint){
                    if(p.moved)(p.copy,p.dent243Back)=(p.dent243Back,p.copy);
                    if(p.filter)p.filter.sharedMesh=p.copy;
                    p.moved=true;
                    if(p.lens&&p.view){
                        int mask=p.skin.Deform127Broken?w.dent243Parts&(Solver.RightLamp|Solver.LeftLamp):0;
                        if(p.split!=mask){
                            p.split=mask;p.view.sharedMaterials=mask!=0?p.broken:p.materials;
                            if(mask!=0&&w.job.patch.count>0)LifeFx82("fx.lens82",p.view.bounds.center,.35f);
                        }
                    }
                }
                p.dent243Revision=scrape&&!p.paint?revision:p.dent243Prepared;
            }
            if(!scrape){
                r.damage.deform124Parts=w.dent243Parts;
                Deform129Mark(Deform129Step.Plates);
                state.cars128Bend=body.deform129Plates;
                state.cars128Bend.Publish(w.steel126,w.cutNeeded126?w.cut126.cars128Surface.pins:default);
                if(!w.cutNeeded126)body.dent243Gap.dent243Show=body.dent243Flap.dent243Show=
                    body.screen.dent243Show=body.lamp.dent243Show=false;
                Deform129Mark(Deform129Step.Layers);
                Dent243Layers(w,body,revision);
                Deform124Details(w,body);
            }else{
                body.dent243Gap.dent243Revision=body.dent243Flap.dent243Revision=
                    body.screen.dent243Revision=body.lamp.dent243Revision=revision;
            }
            body.dent243Revision=revision;
            state.ready=true;
#if AMHERST_TESTS
            if(!body.fleet&&state.deform129First<0)state.deform129First=Time.frameCount;
#endif
        }
        Wreck31Record deform129Primer;
#if ENABLE_MONO
        delegate void Fix132DentCall(Wreck31Car car,in Deform124Patch patch);
        delegate Wreck31Damage.Zone Dent154Locate(float x,float z,float height,out int corner);
        // Compile the cold paths without putting a fake hit in the world or on the wire.
        void Fix132WarmDent(int frame){
            switch(frame){
                case 0:
                    Move10Compile56((System.Action<Wreck31Damage.Zone,int,float,bool>)fix127SaveCopy.Impact);
                    Move10Compile56((System.Action<Wreck31Car,Deform124Patch,float,int>)Deform124Impact);
                    Move10Compile56((Dent154Locate)Wreck31Damage.Locate);
                    Move10Compile56((System.Func<float,float>)Wreck31Damage.Energy);
                    Move10Compile56((System.Func<long,Wreck31Damage>)Wreck31At);
                    Move10Compile56((System.Action<Wreck31Car,Wreck31Damage.Zone,int,float,int,bool>)Wreck31Apply);
                    Move10Compile56((System.Func<Wreck31Car,Wreck31Record>)Wreck31Get);
                    break;
                case 1:
                    Move10Compile56((Fix132DentCall)Deform124Receive);
                    Move10Compile56((Fix132DentCall)Deform124Send);
                    Move10Compile56((System.Action<Wreck31Record,bool,int>)Wreck31Send);
                    Move10Compile56((System.Action<long,Solver.Result>)Deform124Refit);
                    break;
                case 2:
                    Move10Compile56((System.Func<Wreck31Record,Crash8Shape_>)Deform124View);
                    Move10Compile56((System.Action<Mesh,Transform,Material>)Deform124Pane);
                    Move10Compile56((System.Action<Crash8Shape_,Transform>)Deform126Parent);
                    Move10Compile56((System.Action<Deform124Worker,int>)Deform126Drop);
                    Move10Compile56((System.Action<MeshRenderer,Crash8Shape_>)Dent214Mirror);
                    break;
                case 3:
                    Move10Compile56((System.Func<Deform124Worker,Crash8Shape_,int,bool>)Deform126Upload);
                    Move10Compile56((System.Action<Deform124Worker,Crash8Layer,NativeList<Deform126Vertex>>)Deform127Overlay);
                    Move10Compile56((System.Action<Wreck31Record,Deform124Patch,Crash8Blow>)Deform124Queue);
                    Move10Compile56((System.Action<Deform124Worker,int>)Deform124Start);
                    Move10Compile56((System.Func<Wreck31Car,Bounds>)Deform124Bounds);
                    Move10Compile56((System.Func<Solver.Result,float>)deform124BaseBox.Crush);
                    Move10Compile56((System.Action<float>)deform124BaseCabin.Lower);
                    Move10Compile56((System.Action<BoxCollider>)deform124BaseBox.Apply);
                    Move10Compile56((System.Action<Deform124Worker,Mesh,NativeList<Deform126Vertex>,int>)Deform127Stream);
                    break;
            }
        }
#endif
        // Run an unloaded cage through the real queue behind the existing opening card.
        // Key zero has no gameplay owner, collider, save or network entry.
        void Deform129Prime(int frame){
#if ENABLE_MONO
            Fix132WarmDent(frame);
#endif
            if(frame==0){
                int id=Cars18.Sedan;
                var bounds=Deform129Cage(id);
                var shell=Deform129Shell(id,bounds);
                if(shell==null)return;
                deform129Primer=new Wreck31Record{car=new Wreck31Car(0,default,Quaternion.identity,id),
                    deform124=new Deform124State{shape=shell,bounds=bounds}};
                return;
            }
            if(deform129Primer==null)return;
            if(frame==1){
                var state=deform129Primer.deform124;
                Deform129Glass(state.shape,state.bounds);
                town.Deform129Stand(state.shape.parts[0].copy,state.shape.parts.Count>1?state.shape.parts[1].copy:null);
                Deform124Queue(deform129Primer,default);
            }
            Crash8DamageTick();
        }
        // Dispatch is timed by the impact probe. Both paths share the same frame limit.
        long deform129Spent,fix132DispatchTicks;
        long dent256Budget;
        long Fix132DentLeft=>dent256Budget-deform129Spent-fix132DispatchTicks;
        // A dent appears only once it is complete, so the car in front of the camera gets more time.
        long Dent256Budget(){
            float ms=.3f;
            long mine=Wreck31Active;
            bool hit=false;
            foreach(var w in deform124Workers)if(w?.record!=null&&w.record.car.key==mine){hit=true;break;}
            for(int i=0;!hit&&i<deform124Queue.Count;i++)hit=deform124Queue[i].record.car.key==mine;
            // A slow frame can carry more of the work.
            if(hit)ms=Mathf.Clamp(Time.unscaledDeltaTime*40,.6f,2);
            return (long)(ms*Stopwatch.Frequency/1000);
        }
        void Fix132DentPeak(){
            double ms=(deform129Spent+fix132DispatchTicks)*1000.0/Stopwatch.Frequency;
            if(ms<=crash8DentWorst)return;
            crash8DentWorst=ms;
#if AMHERST_TESTS
            if(dent234Reports!=null)Dent242Peak();
#endif
        }
        bool Fix132DentClock(int frame){
            if(deform124Frame==frame)return false;
            deform124Frame=frame;deform129Spent=fix132DispatchTicks=0;dent256Budget=Dent256Budget();
            return true;
        }
        int deform129Warm;
        bool Deform129Next(int slot,int pass){
            var w=deform124Workers[slot];
            if(w?.record!=null){
                // Fleet changes reach the street on its next draw. Publish those first.
                int priority=w.phase==0?0:w.record.car.key==Wreck31Active||w.phase==5?1:2;
                if(pass!=priority)return false;
                return Deform124Advance(w,false);
            }
            if(pass!=0)return false;
            for(int i=0;i<deform124Queue.Count;i++){
                if(deform124Queue[i].record.deform124.running!=null)continue;
                Deform124Start(deform124Workers[slot]??=new Deform124Worker(),i);
                return true;
            }
            return false;
        }
        void Crash8DamageTick(bool late=false){
            dent243Late=late;
            if(Fix132DentClock(Time.frameCount)&&!Deform124Busy){
                if(deform129Warm<deform124Workers.Length){
                    var w=deform124Workers[deform129Warm++]??=new Deform124Worker();
                    w.Init();
                    if(!Valley.Headless)w.cut126.Clear();
                }else if(!Deform129Loose())Deform129Nearby();
                return;
            }
            // Update and LateUpdate share one clock. Give new shells the first pass.
            long left=Fix132DentLeft;
            if(!Deform124Busy||left<=0)return;
#if AMHERST_TESTS
            Deform129BeginFrame();
#endif
            crash8Watch_.Restart();
            int idle=0,slots=deform124Workers.Length;
            int pass=0;
            bool worked=false;
            do{
                int slot=deform124Next;deform124Next=(slot+1)%slots;
                Deform129Mark(Deform129Step.Queue);
                if(Deform129Next(slot,pass)){idle=0;worked=true;}
                else if(++idle==slots){
                    if(++pass>2)break;
                    idle=0;
                }
            }while(Deform124Busy&&crash8Watch_.ElapsedTicks<left);
            if(worked&&Deform124Busy){
                Deform129Mark(Deform129Step.Dispatch);
                JobHandle.ScheduleBatchedJobs();
            }
            deform129Spent+=crash8Watch_.ElapsedTicks;
#if AMHERST_TESTS
            Deform129EndFrame(deform129Spent*1000.0/Stopwatch.Frequency);
#endif
            Fix132DentPeak();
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
                if(e.record!=r||e.patch.count==0&&e.dent243Snapshot==null)continue;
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
                if(e.dent243Snapshot!=null){
                    System.Buffer.BlockCopy(e.dent243Snapshot,0,d.deform124,0,Deform124Bytes);
                    d.deform124Parts=0;
                    continue;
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
            if(bytes!=null&&bytes.Length==Deform124Bytes&&!Dent242Restore(r,bytes,default))r.damage.deform124=null;
        }
        bool Dent242Restore(Wreck31Record r,byte[] bytes,Deform124Patch marks){
            // Reject a bad network snapshot before replacing the previous shell.
            for(int i=0;i<Solver.Count*6;i+=2)if(Mathf.Abs(Deform124ReadMm(bytes,i))>.921f)return false;
            // Snapshots follow in-flight hits without draining uploads on the network thread.
            if(r.deform124==null)r.damage.deform124=bytes;
            Deform124Queue(r,default);
            deform124Queue[deform124Queue.Count-1]=new Deform124Event{record=r,dent243Snapshot=bytes,dent243Marks=marks};
            return true;
        }
        void Deform124Release(Wreck31Record r){
            var state=r.deform124;
            if(state==null)return;
            for(int i=deform124Queue.Count-1;i>=0;i--)if(deform124Queue[i].record==r)deform124Queue.RemoveAt(i);
            if(state.running!=null){
                state.running.handle.Complete();
                state.running.deform129Bend.Complete();
                Deform124Stop(state.running);
            }
            // Repairs retire lamps and mirrors together.
            foreach(var piece in deform126Loose){
                if(piece?.dent243Owner!=state)continue;
                piece.dent243Owner=piece.dent154MirrorOwner=null;
                piece.life=0;
                if(piece.rigid)piece.rigid.gameObject.SetActive(false);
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
            if(deform129Primer!=null){
                var r=deform129Primer;
                deform129Primer=null;
                r.deform124.shape.fleet=false;
                Deform124Release(r);
            }
            foreach(var r in wreck31Live)Deform124Release(r);
            foreach(var w in deform124Workers)w?.Dispose();
            fix127SaveWorker?.Dispose();
            deform129Warm=0;
            Deform129Free();
            Deform126Dispose();
        }
    }
}
