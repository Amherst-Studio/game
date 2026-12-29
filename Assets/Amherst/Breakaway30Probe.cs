#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// -breakaway30Probe (with -amherstTest -detail): the player's car is driven into one of each thing that gives way at
// 15, 30, 50 and 80 km/h, and a traffic car into one. "PROBE PASS <what> <numbers>" or "PROBE FAIL <what> <numbers>".
// The traffic car is put on the line each step: its own driving is not what is tried.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool breakaway30Probed;
        Solid8Shape breakaway30Target;
        Vector2 breakaway30Dir;
        readonly List<Vector2> breakaway30Used=new List<Vector2>();

        // Parked cars have their own collider pool outside the static buckets.
        bool Break30Clear35(Solid8Shape target,Vector2 dir){
            var mid=target.c-dir*7;
            int n=solid8.Query(mid,13,solid8Found);
            for(int i=0;i<n+solid8ParkedCount;i++){
                var o=i<n?solid8Found[i]:solid8Parked[i-n];
                if(o!=target&&!o.dead&&o.y1-o.y0>.3f&&Solid8RectHit(o,mid,dir,11,1.15f))return false;
            }
            return true;
        }
        bool Break30Find(byte give,bool lot){
            int n=solid8.Query(player,90,solid8Found),kind=0,level=0;
            var all=new Solid8Shape[n];System.Array.Copy(solid8Found,all,n);
            foreach(var s in all){
                if(s.give!=give||s.dead||(give==Give30Lamp&&Break30Town(s)==lot))continue;
                if(breakaway30Used.Exists(u=>(u-s.c).sqrMagnitude<4))continue;
                kind++;
                for(int a=0;a<32;a++){
                    float turn=a*Mathf.PI/16;
                    var dir=new Vector2(Mathf.Cos(turn),Mathf.Sin(turn));
                    // Avoid launching off a grade or curb in the impact run.
                    bool even=true;
                    float last=data.Height(s.c-dir*18);
                    for(int d=-17;d<=9&&even;d++){
                        float y=data.Height(s.c+dir*d);
                        even=Mathf.Abs(y-last)<(d< -5?.05f:.03f);
                        last=y;
                    }
                    if(!even)continue;
                    level++;
                    if(!Break30Clear35(s,dir))continue;
                    breakaway30Target=s;breakaway30Dir=dir;breakaway30Used.Add(s.c);
                    return true;
                }
            }
            Debug.Log($"AMHERST breakaway30 seek {give} at {player.x:F0},{player.y:F0}: {n} shapes, {kind} of the kind, {level} level runs, none clear");
            return false;
        }
        // A lamp of the town, as against one of a parking lot.
        bool Break30Town(Solid8Shape s){
            var posts=town.Posts30At(s.cell);
            return posts!=null&&posts.Exists(q=>(q.map-s.c).sqrMagnitude<.01f);
        }
        IEnumerator Break30Seek(byte give,bool lot){
            breakaway30Target=null;
            var seeds=new List<Vector2>();
            if(lot){
                var lots=Lots10Seeds30();seeds.AddRange(lots);
            }else{
                if(give==Give30Meter){
                    seeds.Add(new Vector2(-399,1590));seeds.Add(new Vector2(-414,1480));
                    seeds.Add(new Vector2(-397,1690));seeds.Add(new Vector2(-508,1590));
                }
                seeds.Add(new Vector2(-586,1186));seeds.Add(new Vector2(-694,1580));seeds.Add(new Vector2(-639,1172));
                if(give!=Give30Meter)seeds.Add(new Vector2(-399,1590));
                seeds.Add(new Vector2(-500,1400));seeds.Add(new Vector2(-300,1100));
                if(give==Give30Hydrant){
                    seeds.Add(new Vector2(-760,1610));
                    seeds.Add(new Vector2(-810,1520));
                    seeds.Add(new Vector2(-720,1710));
                }
            }
            foreach(var seed in seeds){
                var at=RoadNear(seed,out var road)?road.point:seed;
                yield return Collide16Stage(at,Vector2.up);
                if(Break30Find(give,lot))yield break;
            }
        }
        List<Vector2> Lots10Seeds30(){
            var found=new List<Vector2>();
            var lots=town.Lot30Records();
            if(lots==null)return found;
            var from=new Vector2(-500,1400);
            foreach(var r in lots.records)if(r.kind==Lots10.Kind.Pole&&!found.Exists(f=>(f-r.p).sqrMagnitude<80*80))found.Add(r.p);
            found.Sort((a,b)=>(a-from).sqrMagnitude.CompareTo((b-from).sqrMagnitude));
            if(found.Count>8)found.RemoveRange(8,found.Count-8);
            return found;
        }

        Collider breakContact58;
        struct BreakPeak58{
            internal float value58,metres58,time58;
            internal Collider belly58;
            bool sampled58;
            internal WheelHit fr58,fl58,rr58,rl58;
            internal void Sample58(float value,float metres,float time,Collider belly,WheelCollider[] wheels){
                if(sampled58&&value<=value58)return;
                sampled58=true;
                value58=value;metres58=metres;time58=time;belly58=belly;
                wheels[0].GetGroundHit(out fr58);wheels[1].GetGroundHit(out fl58);
                wheels[2].GetGroundHit(out rr58);wheels[3].GetGroundHit(out rl58);
            }
            static string Ground58(WheelHit w)=>w.collider?$"{w.point.y:F3}/{w.collider.name}":"air";
            internal string Report58()=>!sampled58?"no samples":$"{value58:F3} at {metres58:F2} m after {time58:F3} s FR FL RR RL {Ground58(fr58)} {Ground58(fl58)} {Ground58(rr58)} {Ground58(rl58)} belly {(belly58?belly58.name:"none")}";
        }
        // Only the island counts as extra ground. A wheel on the fallen post still counts against it.
        float BreakCurb66(){
            float lift=0;
            for(int i=0;i<4;i++){
                if(!tires[i].GetGroundHit(out var hit)||!Neighborhood.Lots10KerbIds.Contains(hit.collider.GetEntityId()))continue;
                lift+=hit.point.y-data.Height(SolidMap(hit.point));
            }
            return lift*.25f;
        }
        IEnumerator Break30Hit(string name,byte give,bool lot,int kmh){
            string what=name+" at "+kmh+" km/h";
            Solid8Shape s=null;
            Vector2 dir=default;
            for(int attempt=0;attempt<5;attempt++){
                yield return Break30Seek(give,lot);
                if(breakaway30Target==null)break;
                dir=breakaway30Dir;
                var at=breakaway30Target.c;
                yield return Collide16Stage(at-dir*(kmh<20?8:kmh<40?10:15),dir);
                // The jump streams in nearby furniture and parked cars.
                if(give==Give30Hydrant||give==Give30Meter){
                    var key30=breakaway30Target.cell;
                    for(int i=0;i<480&&kerbside!=null;i++){
                        if(kerbside.cells.TryGetValue(key30,out var cell)&&cell.done&&(cell.floors||!town.FabricFloorsReady(key30)))break;
                        Collide16Quiet();yield return null;
                    }
                    Solid8Rebuild(player,dir);
                }
                var loaded=Break30Shape(at,give);
                if(loaded!=null&&Break30Clear35(loaded,dir)){s=loaded;break;}
            }
            if(s==null){Collide16Line(false,what,"no clear target found");yield break;}
            float pace=kmh/3.6f;
            var head=new Vector3(s.c.x,s.y0+8,-s.c.y);
            if(give==Give30Lamp){
                var posts=town.Posts30At(s.cell);
                if(posts!=null)foreach(var p in posts)if((p.map-s.c).sqrMagnitude<.01f)head=p.head;
            }
            int lit=Lamps30Near(head,1.2f);
            speed=pace;
            if(!motoring)Engage();
            chassis.linearVelocity=chassis.rotation*Vector3.forward*pace;
            var key=Key30(s.c,s.source);
            float before=pace,after=-1,low=chassis.position.y,since=-1,past=-99;
            float curb=lot?BreakCurb66():0;
            float baseGround=data.Height(SolidMap(chassis.position))+curb;
            Collide16Look(s.c,dir);
            bool shot=false;
            BreakPeak58 riseHit=default,upHit=default,riseRoad=default,upRoad=default;
            breakContact58=null;
            for(float t=0;t<4;t+=Collide16Dt){
                Collide16Quiet();
                float now=chassis.linearVelocity.magnitude;
                // The suspension follows a step over several samples.
                float support=lot?BreakCurb66():0;
                float climbing=(support-curb)/(.1f+Collide16Dt);
                curb+=climbing*Collide16Dt;
                var me=SolidMap(chassis.position+chassis.rotation*new Vector3(0,0,shellShift));
                float ahead=Vector2.Dot(s.c-me,dir)-shellLength*.5f;
                float metres=Vector2.Dot(me-s.c,dir);
                past=Mathf.Max(past,metres);
                if(since<0){
                    bool hit=solid8.broken.Contains(key)||ahead<.05f;
                    if(hit)since=0;
                    else{before=now;low=chassis.position.y;baseGround=data.Height(me)+curb;}
                }else since+=Collide16Dt;
                if(since>=0){
                    float dy=chassis.position.y-low-(data.Height(me)+curb-baseGround);
                    float vy=chassis.linearVelocity.y-Mathf.Max(0,climbing);
                    // The falling body ignores the car. Keep the full crossing and the speed sample.
                    if(past<=shellLength*.5f+s.r||since<=.15f){
                        riseHit.Sample58(dy,metres,since,breakContact58,tires);
                        upHit.Sample58(vy,metres,since,breakContact58,tires);
                    }else{
                        riseRoad.Sample58(dy,metres,since,breakContact58,tires);
                        upRoad.Sample58(vy,metres,since,breakContact58,tires);
                    }
                    if(after<0&&since>=.15f)after=now;
                    if(!shot&&since>=.45f){shot=true;Collide16Shot("break-"+name+"-"+kmh);}
                }
                breakContact58=null;
                yield return null;
            }
            float rise=Mathf.Max(0,riseHit.value58),up=Mathf.Max(0,upHit.value58);
            if(kmh>=20){
                Debug.Log($"AMHERST {what} crossing rise {riseHit.Report58()} up {upHit.Report58()}");
                Debug.Log($"AMHERST {what} beyond rise {riseRoad.Report58()} up {upRoad.Report58()}");
            }
            bool broke=solid8.broken.Contains(key);
            float loss=before>.1f&&after>=0?1-after/before:1;
            var gone=gone30.Find(g=>g.key==key);
            float tilt=gone!=null&&gone.body?Vector3.Angle(gone.body.transform.up,Vector3.up):-1;
            int litAfter=Lamps30Near(head,1.2f);
            string numbers=$"at {s.c} direction {dir} broke={broke} speed {before*3.6f:F0}->{after*3.6f:F0} km/h lost={loss*100:F0}% rise={rise:F2} m up={up:F2} m/s went past {past:F1} m";
            if(give==Give30Lamp)numbers+=$" lights {lit}->{litAfter}";
            if(broke)numbers+=$" tilt={tilt:F0} deg";
            // Where its middle ended up over the ground: under it, the post fell through the road.
            float lies=0,off=0;
            if(gone!=null&&gone.body){
                var middle=gone.body.GetComponent<Rigidbody>().worldCenterOfMass;
                lies=middle.y-data.Height(new Vector2(middle.x,-middle.z));off=(new Vector2(middle.x,-middle.z)-s.c).magnitude;
                numbers+=$" middle {lies:F2} m over the ground, {off:F1} m from the foot";
            }
            if(give==Give30Hydrant&&broke)numbers+=$" fountains={Fountains30(s.c)}";
            bool pass;
            if(kmh<20)pass=!broke&&past<0&&past>=-shellLength*.5f-s.r-.5f;
            else{
                pass=broke&&past>1&&rise<.12f&&up<.8f&&loss<.3f&&(give==Give30Hydrant||tilt>45);
                if(give==Give30Lamp)pass&=lit>0&&litAfter==0;
                pass&=lies>-.3f;
                if(give==Give30Hydrant)pass&=Fountains30(s.c)==1;
            }
            Collide16Line(pass,what,numbers);
            if(broke&&kmh==50){
                ParkPhysics();speed=0;
                Collide16Look(s.c,dir);
                yield return Collide16Settle(2);
                Collide16Shot("break-"+name+"-after");
                yield return Collide16Settle(.5f);
                yield return Break30Back(name,s.c,give,head,lit);
                // A restored hydrant is a clean target again, even in a sparse block.
                if(give==Give30Hydrant&&Break30Shape(s.c,give)!=null)breakaway30Used.Remove(s.c);
            }
        }
        Solid8Shape Break30Shape(Vector2 at,byte give){
            int n=solid8.Query(at,.5f,solid8Found);
            for(int i=0;i<n;i++)if(solid8Found[i].give==give&&!solid8Found[i].dead&&(solid8Found[i].c-at).sqrMagnitude<.04f)return solid8Found[i];
            return null;
        }
        // Away for a day, then back: it stands again. The day is written in, not waited for.
        IEnumerator Break30Back(string name,Vector2 at,byte give,Vector3 head,int lit){
            yield return Collide16Stage(at+new Vector2(900,0),Vector2.up);
            foreach(var g in gone30)if((g.map-at).sqrMagnitude<.01f)g.away=Give30Hours;
            yield return Collide16Settle(2.5f);
            bool forgotten=!gone30.Exists(g=>(g.map-at).sqrMagnitude<.01f);
            // Replay an old break before streaming the block, then repair it in view.
            var source=give==Give30Lamp?Solid8Source.Pole:give==Give30Sign?Solid8Source.Post:Solid8Source.Prop;
            var item=new Coop29Item{kind=4,x=Mathf.Round(at.x*100)/100,y=Mathf.Round(at.y*100)/100,data=(int)source|(give<<8)};
            Coop29ApplyPost(item,true);
            yield return Collide16Stage(at+new Vector2(0,-9),Vector2.up);
            Collide16Line(solid8.broken.Contains(Key30(at,source))&&Break30Shape(at,give)==null&&
                (give!=Give30Lamp||Lamps30Near(head,1.2f)==0),name+" replay before load","no solid or light");
            Coop29ApplyPost(item,false);
            Solid8Rebuild(player,Vector2.up);
            var s=Break30Shape(at,give);
            int now=Lamps30Near(head,1.2f);
            Collide16Look(at,Vector2.up);
            yield return Collide16Settle(1);
            Collide16Shot("break-"+name+"-again");
            yield return Collide16Settle(.5f);
            Collide16Line(forgotten&&s!=null&&now==lit,name+" stands again",$"forgotten={forgotten} solid={s!=null} lights {now} of {lit}");
        }
        IEnumerator Break30Traffic(){
            yield return Break30Seek(Give30Lamp,false);
            var s=breakaway30Target;
            if(s==null){Collide16Line(false,"traffic car into a lamp","no clear target found");yield break;}
            var dir=breakaway30Dir;
            yield return Collide16Stage(s.c-dir*25,dir);
            s=Break30Shape(s.c,Give30Lamp);
            var car=Collide16Car(s!=null?s.c-dir*12:Vector2.zero,dir,0);
            if(car==null){
                // No lane runs this way here: any lane car will do, it is put on the line anyway.
                foreach(var r in data.roads){
                    if(car!=null||r.type<2||r.points.Length<2)continue;
                    var along=(r.points[1]-r.points[0]).normalized;
                    car=Collide16Car((r.points[0]+r.points[1])*.5f,along,0);
                }
            }
            if(s==null||car==null){Collide16Line(false,"traffic car into a lamp",s==null?"target gone":"no lane car");yield break;}
            int had=broke30;
            float travel=-10,pace=13.9f;bool shot=false;
            Collide16Look(s.c,dir);
            breakaway30Npc=-1;
            // Set after the frame's Update, so the next physics step sees the car where it was put.
            for(int i=0;i<600&&travel<8;i++){
                Collide16Quiet();
                if(breakaway30Npc>=0)pace=breakaway30Npc;
                car.lane=s.c+dir*travel;car.forward=dir;car.speed=pace;
                Break30Step();      // at once: the traffic's own step would set the car back into its lane first
                travel+=pace*Collide16Dt;
                PoseCar(car);
                if(!shot&&travel>2){shot=true;Collide16Shot("break-traffic");}
                yield return null;
            }
            Collide16Line(broke30>had&&pace<13.9f&&pace>13.9f*.7f,"traffic car into a lamp",
                $"broke={broke30>had} speed {13.9f*3.6f:F0}->{pace*3.6f:F0} km/h");
        }
        // -breakaway30PairProbe with -coop16Host or -coop16Join: what the host breaks far from the guest is gone for the
        // guest too, the lamp whose rounded position gives another key among them; the guest's own break reaches the host; and
        // the host alone stands them up again.
        static readonly Vector2 Pair30At=new Vector2(-613.655f,1871.259f),Pair30Home=new Vector2(420,1250);
        List<Solid8Shape> Pair30Things(int most){
            int n=solid8.Query(Pair30At,45,solid8Found);
            var found=new List<Solid8Shape>();
            for(int i=0;i<n;i++)if(solid8Found[i].give!=Give30None&&!solid8Found[i].dead)found.Add(solid8Found[i]);
            found.Sort((a,b)=>(a.c-Pair30At).sqrMagnitude.CompareTo((b.c-Pair30At).sqrMagnitude));
            if(found.Count>most)found.RemoveRange(most,found.Count-most);
            return found;
        }
        IEnumerator Pair30Until(System.Func<bool> done,float seconds){
            float end=Time.realtimeSinceStartup+seconds;
            while(!done()&&Time.realtimeSinceStartup<end)yield return null;
        }
        bool Pair30Friend(out Vector2 at){
            at=default;
            for(int i=0;i<coop16Guests.Length;i++)if(Coop16Player(i,out var p,out _)){at=p;return true;}
            return false;
        }
        IEnumerator Breakaway30Pair(){
            bool host=Valley.Has("-coop16Host");
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;collide16Fails=0;
            if(!host)yield return Coop29Connect();
            yield return Pair30Until(()=>coop16On&&coop16Client!=host&&Pair30Friend(out _),200);
            if(!coop16On||!Pair30Friend(out _)){Collide16Line(false,"pair","no friend joined");Debug.Log("AMHERST breakaway30 probe done, 1 failed");Application.Quit();yield break;}
            yield return Collide16Settle(5);
            if(host){
                yield return Collide16Stage(Pair30At+new Vector2(0,-14),Vector2.up);
                var things=Pair30Things(2);
                foreach(var s in things)Break30(s.c,s.source,s,new Vector2(0,8),true);
                Collide16Line(things.Count>=2&&gone30.Count==things.Count,"host breaks",$"{gone30.Count} of {things.Count}");
                int had=gone30.Count;
                yield return Pair30Until(()=>gone30.Count>had,150);
                Collide16Line(gone30.Count==had+1,"the guest's break reaches the host",$"{had}->{gone30.Count}");
                yield return Collide16Stage(Pair30Home,Vector2.up);
                yield return Pair30Until(()=>Pair30Friend(out var p)&&(p-Pair30At).sqrMagnitude>500*500,120);
                yield return Collide16Settle(3);
                foreach(var g in gone30)g.away=Give30Hours;
                yield return Pair30Until(()=>gone30.Count==0,40);
                Collide16Line(gone30.Count==0,"host stands them up",$"left {gone30.Count}");
                yield return Collide16Settle(20);
            }else{
                yield return Collide16Stage(Pair30Home,Vector2.up);
                yield return Pair30Until(()=>gone30.Count>=2,200);
                yield return Collide16Settle(2);
                var keys=new HashSet<long>();foreach(var g in gone30)keys.Add(g.key);
                Collide16Line(keys.Count>=2,"the guest hears of the breaks",keys.Count.ToString());
                yield return Collide16Stage(Pair30At+new Vector2(0,-14),Vector2.up);
                yield return Collide16Settle(3);
                int standing=0,solid=0,lamps=0,edge=0;
                foreach(var g in gone30){
                    int n=solid8.Query(g.map,.5f,solid8Found);
                    for(int i=0;i<n;i++)if(solid8Found[i].give!=Give30None&&!solid8Found[i].dead&&solid8Found[i].Key==g.key)solid++;
                    var posts=town.Posts30At(g.cell);
                    if(posts!=null)foreach(var p in posts)if(Key30(p.map,g.source)==g.key){
                        lamps++;if(p.body)standing++;
                        if(Key30(new Vector2(Mathf.Round(p.map.x*100)/100,Mathf.Round(p.map.y*100)/100),g.source)!=g.key)edge++;
                    }
                }
                Collide16Line(solid==0&&standing==0,"gone for the guest who was far away",$"{gone30.Count} broken, {lamps} lamp posts among them ({edge} on a rounding edge), standing {standing}, solid {solid}");
                Collide16Look(Pair30At,Vector2.up);
                yield return Collide16Settle(1);
                Collide16Shot("pair-guest");
                yield return Collide16Settle(.5f);
                ReleaseCamera();
                var more=Pair30Things(1);
                if(more.Count==1){
                    var post=more[0];
                    // Let the host see the car in reach before reporting the impact.
                    yield return Collide16Stage(post.c-Vector2.up*5,Vector2.up);
                    post=Break30Shape(post.c,post.give);
                    bool sent=post!=null&&!keys.Contains(post.Key)&&Break30(post.c,post.source,post,new Vector2(0,8),true);
                    bool Confirmed(){
                        foreach(var g in gone30)if(g.key==post.Key)return true;
                        return false;
                    }
                    if(sent)yield return Pair30Until(Confirmed,10);
                    Collide16Line(sent&&Confirmed(),"the guest breaks one",$"key {post?.Key} sent {sent}");
                }else Collide16Line(false,"the guest breaks one","no standing post");
                yield return Collide16Settle(4);
                yield return Collide16Stage(Pair30Home,Vector2.up);
                yield return Pair30Until(()=>gone30.Count==0,150);
                Collide16Line(gone30.Count==0,"they stand again for the guest",$"left {gone30.Count}");
            }
            Debug.Log($"AMHERST breakaway30 probe done, {collide16Fails} failed, {broke30} broken");
            Application.Quit();
        }
        IEnumerator Breakaway30Probe(){
            while(!ready)yield return null;
            yield return null;
            castHeld.Clear();castTaps.Clear();testThrottle=false;page=0;mute=true;
            collide16Fails=0;
            Valley.RequestHour(21.5f,true);
            yield return Collide16Settle(1);
            (string name,byte give,bool lot)[] kinds={("lamp",Give30Lamp,false),("lot-lamp",Give30Lamp,true),("hydrant",Give30Hydrant,false),
                ("sign",Give30Sign,false),("meter",Give30Meter,false)};
            foreach(var k in kinds){
                foreach(int kmh in new[]{15,30,50,80})yield return Break30Hit(k.name,k.give,k.lot,kmh);
            }
            yield return Break30Traffic();
            Debug.Log($"AMHERST breakaway30 probe done, {collide16Fails} failed, {broke30} broken");
            Application.Quit();
        }
    }
}
#endif
