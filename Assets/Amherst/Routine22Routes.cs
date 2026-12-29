using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;
using Kind = Amherst.KerbsideKit.Kind;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Door kit -Z faces the street. Convert both the translation and the
        // normal back to east/south. Never retain a streamed group's poses.
        internal int RoutineDoors22(Vector2Int key, Vector2[] doors, Vector2[] normals)
        {
            if (fabric == null || !active.ContainsKey(key) || !fabricLive.TryGetValue(key,out var live) ||
                live.groups == null) return 0;
            int n=0;
            foreach (var group in live.groups)
            {
                string name = fabric.kits[group.kit].name;
                if (!name.StartsWith("door_",StringComparison.Ordinal) || name == "door_patio") continue;
                foreach (var m in group.poses)
                {
                    Vector2 p = new Vector2(m.m03,-m.m23);
                    if (m.m13 - Data.Height(p) > 2.6f) continue;
                    doors[n] = p;
                    normals[n] = new Vector2(-m.m02,m.m22).normalized;
                    if (++n == doors.Length) return n;
                }
            }
            return n;
        }
    }

    public sealed partial class Homecoming
    {
        enum Duty22 : byte { None, Refuse, Bus, Mail, Delivery }
        partial class Neighbor
        {
            internal Duty22 duty22;
            internal bool flash22;
            internal float pull22;
        }
        struct Stop22
        {
            public Vector2 target, centre, forward, wait, first, box;
            public int road, step, segment;
            internal Vector2 projection62;
            internal bool projected62;
            public Vector2Int source;
            public bool window;
            public float pull;
        }
        sealed class Round22
        {
            public readonly Duty22 duty;
            public Neighbor car;
            public Folk worker, friend;
            public int uid, person, companion, leg, pick;
            // Whose street is next, for this round alone: with one count for all, two due rounds took turns
            // so evenly that the mail always looked at the host and never at a guest.
            public int eye;
            public Stop22 stop;
            public float elapsed, dwell, pause, cooldown;
            public bool parked, finished;
            public Round22(Duty22 kind) { duty=kind; }
            public bool Driver => duty == Duty22.Mail || duty == Duty22.Delivery;
            public bool HasCar => car != null && car.uid == uid && car.duty22 == duty;
            public bool HasWorker => worker != null && worker.alive && worker.id == person &&
                worker.act==Doing.Bus && (worker.wear & (Driver ? Worker22 : Child22)) != 0;
        }
        readonly Round22[] rounds22 = {new Round22(Duty22.Refuse),new Round22(Duty22.Bus),
            new Round22(Duty22.Mail),new Round22(Duty22.Delivery)};
        readonly Vector2[] doors22 = new Vector2[96], normals22 = new Vector2[96];
        readonly List<Vector2> posts22 = new List<Vector2>(192);
        readonly Vector2[] bins22 = new Vector2[128];
        int routeCursor22, pickupStops22, schoolStops22, mailboxVisits22, deliveries22, queueStops22;
        // Do not collect the same bin twice when a truck recirculates. One
        // weekday's local working set goes away with the session.
        readonly Vector2[] collected22=new Vector2[256];
        int collectedCount22, collectedDay22=-1;
        bool Collected22(Vector2 p)
        {
            for (int i=0;i<collectedCount22;i++) if ((collected22[i]-p).sqrMagnitude<2.25f) return true;
            return false;
        }
        float search22;
        struct Drop22 { public Vector2 map; public float lift, until; }
        readonly Drop22[] drops22 = new Drop22[8];
        int nextDrop22;
        // Only one delivery route can be active. TownStep22 releases expired
        // parcels out of sight. Leave a visible doorstep alone even on a long stay.
        bool ReserveDoor22(Vector2 at)
        {
            int slot=-1;
            for (int i=0;i<drops22.Length;i++)
            {
                int index=(nextDrop22+i)%drops22.Length;
                var drop=drops22[index];
                if (drop.until<=0) { if (slot<0) slot=index; }
                else if ((drop.map-at).sqrMagnitude<4) return false;
            }
            if (slot<0) return false;
            nextDrop22=slot;
            return true;
        }

        static bool Due22(Duty22 job, Day22 t) => job switch {
            Duty22.Refuse => t.Pickup, Duty22.Bus => t.School, Duty22.Mail => t.Mail,
            Duty22.Delivery => t.Delivery, _ => false
        };
        // Consecutive OSM ways with the same street name get the same weekly
        // round. String.GetHashCode is not stable across players.
        static int CollectionDay22(Match road)
        {
            int h = 17;
            if (string.IsNullOrEmpty(road.name)) h = road.id;
            else foreach (char c in road.name) h = unchecked(h*31+c);
            return Valley.HashInt(h,5);
        }
        static Vector2 RoutineRight22(Vector2 d) => new Vector2(-d.y,d.x);

        int Fixtures22(Vector2Int key)
        {
            posts22.Clear();
            town.KerbsideMailboxes(key,posts22);
            int n = 0;
            if (kerbside != null && kerbside.cells.TryGetValue(key,out var cell) && cell.done)
            {
                foreach (var prop in cell.placed)
                {
                    if (prop.kind == Kind.Mailbox && posts22.Count < 192) posts22.Add(prop.position);
                    if ((prop.kind == Kind.BinBlue || prop.kind == Kind.BinGrey) && n < bins22.Length)
                        bins22[n++] = prop.position;
                }
            }
            return n;
        }

        // Service the right side only. Approach and stop must lie on the same
        // way. Avoid intersections, overpasses, parking bays and highway lanes.
        static float CurbRoom22(Match road,Vector2 lane,Vector2 right,float halfWidth) =>
            Mathf.Max(0,road.width-Vector2.Dot(lane-road.point,right)-halfWidth-.23f);

        bool Locate22(Vector2 p,Duty22 job,out Stop22 s,int requiredRoad62=-1)
        {
            s=default;
            // Outside the host's tiles the road geometry is still in the map.
            if (!RoadNear(p,out var r))
            {
                if (job!=Duty22.Mail || !coop16On || coop16Client || (uint)requiredRoad62>=data.roads.Length) return false;
                net124Road.roadIds[0]=requiredRoad62;
                r=data.ScanRoads(net124Road,p);
            }
            if ((requiredRoad62>=0 && r.id!=requiredRoad62) || r.type < 1 || r.type > (job == Duty22.Bus ? 3 : 2) ||
                r.distance < r.width-.25f || r.distance > r.width + (job == Duty22.Delivery ? 29 : 8) ||
                data.spans.At(r.point) != null || job == Duty22.Refuse &&
                (CollectionDay22(r) != RoutineDay22 || Collected22(p))) return false;
            var along = Direction(r.heading);
            int step = Vector2.Dot(RoutineRight22(along),p-r.point) > 0 ? 1 : -1;
            if (data.controls.direction[r.id] == -step) return false;
            var d = along*step;
            var side = RoutineRight22(d);
            s.road=r.id; s.step=step; s.forward=d; s.target=p;
            s.centre=r.point-(job == Duty22.Bus ? d*3.3f : Vector2.zero);
            s.wait=r.point+side*(r.width+.85f);
            var street = data.roads[r.id];
            float nearest=12*12;
            for (int i=0;i<street.points.Length;i++)
            {
                var point=street.points[i];
                if ((point-s.centre).sqrMagnitude >= nearest) continue;
                int node=NodeAt(point);
                if (i==0 || i==street.points.Length-1 || node>=0 && roadNodes[node].legs>=3) return false;
            }
            if (job==Duty22.Mail) s.centre-=d*Cars18.Body(Cars18.Van).Seat.z;
            var lane=data.LanePoint(r.id,s.centre,d)+side*SideOffset(street);
            if (job == Duty22.Mail)
            {
                float half=Cars18.Body(Cars18.Van).width;
                // Put the passenger window alongside the post. Keep clearance
                // for the mirror even when the post is inside the mapped edge.
                float edge=Mathf.Min(r.width+.32f,r.distance-.48f);
                s.pull=Mathf.Clamp(edge-Vector2.Dot(lane-r.point,side)-half,0,2.65f);
                float gap=Vector2.Dot(p-lane,side)-half-s.pull;
                if (gap<.38f || gap>6) return false;
                s.window=gap<=1.05f;
            }
            else if (job == Duty22.Delivery)
                s.pull=Mathf.Min(CurbRoom22(r,lane,side,1.04f),1.65f);
            if (ParkedHitsCar(lane+side*s.pull,d,job == Duty22.Bus ? 12 : 6,2.65f)) return false;
            return true;
        }

        bool WalkLine22(Vector2 from,Vector2 to)
        {
            float length=(to-from).magnitude;
            if (length > 32) return false;
            int count=Mathf.Max(1,Mathf.CeilToInt(length/.49f));
            float last=0;
            for (int k=0;k<=count;k++)
            {
                var p=Vector2.Lerp(from,to,k/(float)count);
                if (!Clear22(p,.24f)) return false;
                float y=data.Height(p)+Lift22(p);
                if (k>0 && Mathf.Abs(y-last)>.34f) return false;
                last=y;
            }
            return true;
        }

        // One mail van. Keep its look-ahead separate from Fixtures22:
        // the bus and the refuse truck borrow that scratch list between frames.
        readonly HashSet<Vector2> deliveredMail22=new HashSet<Vector2>(512);
        readonly List<Vector2> mailPosts22=new List<Vector2>(192);
        Stop22 mailFrom22, mailNext22;
        Vector2Int mailCell22, mailLow22, mailHigh22;
        int mailIndex22;
        float mailBest22;
        bool mailScanning22, mailFound22;

        bool MailPresent22(in Stop22 s)
        {
            Fixtures22(s.source);
            foreach (var p in posts22) if ((s.target-p).sqrMagnitude<.001f) return true;
            return false;
        }

        // Only the crowd keeper can see the yards. The host still drives the one van.
        const byte Net124Street=53,Net124Offer=0,Net124Stop=1,Net124Return=2,Net124Tap=3,Net124Crash=4;
        struct Net124Route
        {
            internal Stop22 first,second;
            internal int serial;
            internal double until;
        }
        readonly Tile net124Road=new Tile{roadIds=new int[1]};
        readonly Net124Route[] net124Routes=new Net124Route[Net16.Net16Session.MaxPeers];
        int net124Keeper,net124Serial,net124Ticket,net124Van,net124Leg;
        bool net124Waiting,net124Served;
        double net124Search;
        Stop22 net124Second,net124Post;

        void Net124ResetMail()
        {
            Array.Clear(net124Routes,0,net124Routes.Length);
            var r=rounds22[2];
            if (net124Keeper!=0 || coop16Client)
            {
                if (r.car!=null || net124Waiting) EndRound22(r);
                mailScanning22=false;
            }
            net124Keeper=0; net124Waiting=false; net124Search=0;
        }

        static void Net124WritePost(Net16.Net16Writer w,in Stop22 s)
        {
            w.F32(s.target.x); w.F32(s.target.y);
            w.I16(s.source.x); w.I16(s.source.y);
        }
        static Stop22 Net124ReadPost(Net16.Net16Reader r)
        {
            var p=new Vector2(r.F32(-Coop16Edge,Coop16Edge),r.F32(-Coop16Edge,Coop16Edge));
            var key=new Vector2Int(r.I16(),r.I16());
            var delta=Cell(p)-key;
            if (Math.Abs(delta.x)>1 || Math.Abs(delta.y)>1) r.Ok=false;
            return new Stop22{target=p,source=key};
        }
        void Net124HearStreet(int from,Net16.Net16Reader reader)
        {
            int kind=reader.Byte();
            if (coop16Client && (kind==Net124Tap || kind==Net124Crash))
            {
                var at=new Vector2(reader.F32(-Coop16Edge,Coop16Edge),reader.F32(-Coop16Edge,Coop16Edge));
                int hard=kind==Net124Crash?reader.Byte():0;
                if (!Coop29Done(reader,hard<=1)) return;
                if (kind==Net124Crash) Life21Heard(hard!=0?"car/bump_hard":"car/bump_mid",at,0);
                else LifeFx82("fx.mailtap82",data.World(at,1),.23f);
                return;
            }
            int serial=reader.Byte();
            var r=rounds22[2];
            if (coop16Client && kind==Net124Stop)
            {
                int ticket=reader.I32(),van=reader.U16();
                var post=Net124ReadPost(reader);
                if (!Coop29Done(reader)) return;
                if (!RoutineOn22 || coop29Keeper!=Coop16Me || serial!=coop29Serial)
                {
                    Net124Reply(serial,ticket,0);
                    return;
                }
                if (r.car!=null) EndRound22(r);
                net124Keeper=Coop16Me; net124Serial=serial; net124Ticket=ticket; net124Van=van;
                net124Post=post; net124Waiting=true; net124Served=false;
                net124Search=Coop16Now+5; mailScanning22=false;
                return;
            }
            if (coop16Client || !Coop29IsKeeper(from) || !RoutineOn22) return;
            if (kind==Net124Offer && serial!=coop29Serials[from]) return;
            if (kind==Net124Offer)
            {
                var first=Net124ReadPost(reader); var second=Net124ReadPost(reader); first.road=reader.I32();
                if (!Coop29Done(reader,(uint)first.road<data.roads.Length) || !Coop16MayPassOn(from,Coop29Channel.News) || r.car!=null || !Now22.Mail) return;
                net124Routes[from]=new Net124Route{first=first,second=second,serial=serial,until=Coop16Now+6};
                return;
            }
            if (kind!=Net124Return) { reader.Ok=false; return; }
            int token=reader.I32(),served=reader.Byte();
            if (!Coop29Done(reader,served<=2) || !net124Waiting || from!=net124Keeper || serial!=net124Serial ||
                token!=net124Ticket || !r.HasCar || !r.parked || r.car.crash8!=0 || r.car.gone) return;
            if (served==0 || (coop16Guests[from].map-r.stop.target).sqrMagnitude>200*200) { EndRound22(r); return; }
            if (served==2)
            {
                if (r.dwell>=(r.stop.window?1.8f:1)) Net124MailTap(r.stop,from);
                return;
            }
            if (!deliveredMail22.Contains(r.stop.target)) { EndRound22(r); return; }
            net124Waiting=false; r.car.away23=0;
            if (++net124Leg==2 || !Now22.Mail) { EndRound22(r); return; }
            Indicate22(ref r.car.manners22,0,0);
            r.stop=net124Second; r.parked=false; r.elapsed=r.dwell=0;
        }

        void Net124MailTap(in Stop22 stop,int source)
        {
            if (!deliveredMail22.Add(stop.target)) return;
            mailboxVisits22++;
            if (!coop16ServerOn) LifeFx82("fx.mailtap82",data.World(stop.target,1),.23f);
            if (!coop16On) return;
            if (coop16Client)
            {
                net124Served=true;
                Net124Reply(net124Serial,net124Ticket,2);
            }
            else Net124StreetCue(Net124Tap,stop.target,source);
        }

        void Net124StreetCue(byte kind,Vector2 at,int source,bool hard=false)
        {
            if (!coop16On || coop16Client) return;
            var w=Coop16Begin16(Net124Street);
            w.Byte(kind); w.F32(at.x); w.F32(at.y);
            if (kind==Net124Crash) w.Bool(hard);
            float reach=kind==Net124Crash?150:60;
            for (int i=1;i<coop16Guests.Length;i++)
                if (i!=source && Coop29Present(i) && (coop16Guests[i].map-at).sqrMagnitude<reach*reach)
                    coop16.Send(i,w.Data,w.Length,false);
        }

        bool Net124Dispatch(Round22 r,int id)
        {
            var route=net124Routes[id];
            if (route.until<=Coop16Now || route.serial!=coop29Serials[id] || !Coop29IsKeeper(id)) return false;
            net124Routes[id]=default;
            var a=route.first; var b=route.second; var eye=coop16Guests[id].map;
            if ((a.target-eye).sqrMagnitude>150*150 || (b.target-eye).sqrMagnitude>180*180 ||
                !MailStop22(a.target,a.source,out var start,a.road) || !MailStop22(b.target,b.source,out var next,start.road) ||
                start.step!=next.step) return false;
            float gap=MailDistance22(start.centre,start.segment,next);
            if (gap<2 || gap>150 || !Dispatch22(r,start,true)) return false;
            net124Keeper=id; net124Serial=route.serial; net124Leg=0; net124Second=next;
            net124Waiting=false;
            return true;
        }

        void Net124Park(Round22 r)
        {
            if (r.dwell>75) { EndRound22(r); return; }
            if (net124Waiting || r.dwell<.32f) return;
            net124Waiting=true; net124Serial=coop29Serials[net124Keeper];
            if (!r.stop.window) r.car.away23=r.uid;
            var w=Coop16Begin16(Net124Street);
            w.Byte(Net124Stop); w.Byte(net124Serial); w.I32(++net124Ticket); w.U16(r.uid); Net124WritePost(w,r.stop);
            coop16.Send(net124Keeper,w.Data,w.Length,true);
        }

        // Report contact immediately. The van waits for a separate all-aboard.
        void Net124Reply(int serial,int ticket,int result)
        {
            var w=Coop16Begin16(Net124Street);
            w.Byte(Net124Return); w.Byte(serial); w.I32(ticket); w.Byte(result);
            Coop16Send(w);
        }

        void Net124ReturnVan(Round22 r)
        {
            if (r.HasWorker && !Interrupted22(r.worker)) FolkRemove(Array.IndexOf(folks,r.worker));
            else Release22(r.worker,r.person);
            r.worker=null;
            EndRound22(r);
            Net124Reply(net124Serial,net124Ticket,net124Served?1:0);
        }

        void Net124GuestMail(float dt)
        {
            var r=rounds22[2];
            if (coop29Keeper!=Coop16Me)
            {
                if (net124Waiting) { Release22(r.worker,r.person); r.worker=null; EndRound22(r); }
                mailScanning22=false;
                return;
            }
            if (!net124Waiting)
            {
                if (!Now22.Mail || !folkReady || folkPrefill!=0 || Coop16Now<net124Search) return;
                if (collectedDay22!=RoutineDay22) { collectedDay22=RoutineDay22; deliveredMail22.Clear(); }
                if (!mailScanning22)
                {
                    int k=r.pick++%9;
                    Candidate22(r,Cell(player)+new Vector2Int(k%3-1,k/3-1),out _);
                    net124Search=Coop16Now+.115;
                    return;
                }
                MailSlice22();
                if (mailScanning22 || !mailFound22 || !MailPresent22(mailFrom22) || !MailPresent22(mailNext22) ||
                    (mailNext22.target-player).sqrMagnitude>180*180) return;
                var w=Coop16Begin16(Net124Street); w.Byte(Net124Offer); w.Byte(coop29Serial);
                Net124WritePost(w,mailFrom22); Net124WritePost(w,mailNext22); w.I32(mailFrom22.road);
                net124Search=Coop16Now+2;
                Coop16Send(w,false);
                return;
            }
            // The reliable stop can beat the first parked car snapshot.
            if (r.car==null)
            {
                if (Coop16Now>net124Search) { Net124ReturnVan(r); return; }
                foreach (var c in traffic)
                {
                    if (c.uid!=net124Van || c.duty22!=Duty22.Mail || Mathf.Abs(c.speed)>.2f ||
                        (c.lane-net124Post.target).sqrMagnitude>12*12) continue;
                    if (!MailPresent22(net124Post) || !MailStop22(net124Post.target,net124Post.source,out var s,c.road.id) ||
                        !MailReach22(ref s)) { Net124ReturnVan(r); return; }
                    r.car=c; r.uid=c.uid; r.stop=s; r.parked=true; r.finished=false;
                    r.leg=0; r.dwell=r.pause=0;
                    break;
                }
                if (r.car==null) return;
            }
            r.dwell+=dt;
            if (!r.HasCar || !traffic.Contains(r.car) || Mathf.Abs(r.car.speed)>.5f || r.dwell>70 ||
                r.worker!=null && (!r.HasWorker || Interrupted22(r.worker))) { Net124ReturnVan(r); return; }
            if (r.stop.window)
            {
                if (r.dwell<1.8f) return;
                Net124Window(r);
                Net124ReturnVan(r);
                return;
            }
            if (r.worker==null)
            {
                if (!Net124StepOut(r) && r.dwell>4) Net124ReturnVan(r);
                return;
            }
            if (!r.finished && r.dwell<=40 && r.leg<=3) return;
            if (r.leg>6) Net124ReturnVan(r);
            else if (r.leg<4) { r.leg=4; r.finished=false; }
        }

        void Net124Window(Round22 r)
        {
            var van=Cars18.Body(Cars18.Van);
            var window=r.car.lane+r.car.forward*van.Seat.z+RoutineRight22(r.car.forward)*van.width;
            if ((window-r.stop.target).sqrMagnitude<=1.2f*1.2f) ServeMail22(r.stop);
        }
        bool Net124StepOut(Round22 r)
        {
            bool mail=r.duty==Duty22.Mail;
            int wear=Worker22|(mail ? Bag22 : Parcel22);
            r.worker=PlaceFolk22(r.stop.wait,r.stop.first,wear,atVan:mail);
            if (r.worker==null) return false;
            r.person=r.worker.id;
            Drivers23StepOut(r.car,r.worker);
            return true;
        }

        void ServeMail22(in Stop22 stop)
        {
            if (MailPresent22(stop)) Net124MailTap(stop,0);
        }

        bool MailStop22(Vector2 p,Vector2Int key,out Stop22 s,int requiredRoad62=-1)
        {
            s=default;
            if (deliveredMail22.Contains(p) || !Locate22(p,Duty22.Mail,out s,requiredRoad62)) return false;
            s.source=key;
            s.segment=StopSegment22(s,out var projection62);
            s.projection62=projection62; s.projected62=s.segment>=0;
            return s.segment>=0;
        }

        bool MailReach22(ref Stop22 s)
        {
            if (s.window) return true;
            var p=s.target;
            var side=RoutineRight22(s.forward);
            // Stand on the road-facing side, short of the mailbox footprint.
            // For posts immediately beside the pavement approach from behind.
            s.first=p-side*.85f;
            s.wait=s.wait-s.forward*.85f;
            if (WalkLine22(s.wait,s.first)) return true;
            s.first=p-s.forward*.85f;
            return WalkLine22(s.wait,s.first);
        }

        // Signed distance along the way, including bends between the two
        // projections. A hairpin must never bring a visited post back ahead.
        float MailDistance22(Vector2 from,int to,in Stop22 dest)
        {
            var line=data.roads[dest.road].points;
            if ((dest.segment-to)*dest.step<0) return -2;
            float metres=0;
            while (to!=dest.segment)
            {
                metres+=(line[to]-from).magnitude;
                if (metres>151) return metres;
                from=line[to]; to+=dest.step;
            }
            return metres+Vector2.Dot(dest.centre-from,dest.forward);
        }

        void MailLook22(in Stop22 from)
        {
            mailFrom22=from;
            mailBest22=150.01f; mailFound22=false; mailScanning22=true;
            // Kerbside yard props belong to the house cell, which can be
            // across a boundary from the post itself.
            mailLow22=Cell(from.centre-Vector2.one*200);
            mailHigh22=Cell(from.centre+Vector2.one*200);
            mailCell22=mailLow22; mailIndex22=-1;
        }

        void MailSlice22()
        {
            for (int budget=0;budget<2 && mailScanning22;budget++)
            {
                if (mailIndex22<0)
                {
                    Fixtures22(mailCell22);
                    mailPosts22.Clear(); mailPosts22.AddRange(posts22);
                    mailIndex22=0;
                }
                if (mailIndex22>=mailPosts22.Count)
                {
                    mailIndex22=-1;
                    if (++mailCell22.x>mailHigh22.x)
                    {
                        mailCell22.x=mailLow22.x;
                        if (++mailCell22.y>mailHigh22.y) mailScanning22=false;
                    }
                    continue;
                }
                var p=mailPosts22[mailIndex22++];
                if ((p-mailFrom22.target).sqrMagnitude>160*160 ||
                    p==mailFrom22.target ||
                    !MailStop22(p,mailCell22,out var candidate,mailFrom22.road) || candidate.step!=mailFrom22.step) continue;
                float distance=MailDistance22(mailFrom22.centre,mailFrom22.segment,candidate);
                if (distance<2 || distance>=mailBest22) continue;
                if (MailReach22(ref candidate))
                {
                    mailBest22=distance; mailNext22=candidate; mailFound22=true;
                }
                // At most one potential walk per slice, including rejected walks.
                if (!candidate.window) break;
            }
        }

        void LeavePost22(Round22 r)
        {
            r.worker=null; r.car.away23=0;
            Indicate22(ref r.car.manners22,0,0);
            if (!mailFound22 || !Now22.Mail || !MailPresent22(mailNext22))
            {
                EndRound22(r); return;
            }
            r.stop=mailNext22;
            r.leg=0; r.dwell=r.pause=r.elapsed=0;
            r.parked=r.finished=false;
            MailLook22(r.stop);
        }

        float Coop29RoundDistance(Vector2 at)=>coop16On?Coop16Nearest2(at):(at-FolkEye).sqrMagnitude;

        bool Candidate22(Round22 round,Vector2Int key,out Stop22 s)
        {
            s=default;
            if (!town.Resident(key)) return false;
            var job=round.duty;
            int pick=round.pick/9+Valley.HashInt(unchecked(key.x*73856093^key.y*19349663^Now22.Salt),97);
            if (job == Duty22.Delivery)
            {
                int n=town.RoutineDoors22(key,doors22,normals22);
                if (n==0) return false;
                int i=pick%n;
                var normal=normals22[i];
                if (!Locate22(doors22[i],job,out s) || Vector2.Dot(normal,RoutineRight22(s.forward))>-.56f ||
                    Coop29RoundDistance(s.wait)>88*88 || !Approach22(s,26,out _,out _)) return false;
                s.first=s.target+normal*1.14f;
                s.box=s.target+normal*.74f+RoutineRight22(normal)*.38f;
                return Clear22(s.box,.21f) && WalkLine22(s.wait,s.first);
            }
            int bins=Fixtures22(key);
            if (job == Duty22.Refuse)
            {
                for (int i=0;i<bins && i<16;i++)
                {
                    var p=bins22[(pick+i)%bins];
                    if (Locate22(p,job,out s) && Coop29RoundDistance(s.centre)<135*135 &&
                        Approach22(s,26,out _,out _)) return true;
                }
                return false;
            }
            if (job == Duty22.Mail)
            {
                // Services22 dispatches only after the look-ahead confirms a second stop.
                if (posts22.Count==0) return false;
                var p=posts22[pick%posts22.Count];
                if (Coop29RoundDistance(p)<150*150 && MailStop22(p,key,out s) &&
                    Coop29RoundDistance(s.centre)<135*135 && Approach22(s,MailApproach22,out _,out _) &&
                    MailReach22(ref s)) MailLook22(s);
                return false;
            }
            // Use the actual stop poles. A residential street without a transit
            // stop gets a school pickup on a clear stretch by a mailbox.
            for (int i=0;i<lifeStops.Count;i++)
            {
                var pole=lifeStops[(pick+i)%lifeStops.Count].pole;
                if (Cell(pole)==key && Locate22(pole,job,out s) && WaitSpot22(ref s)) return true;
            }
            return posts22.Count>0 && Locate22(posts22[pick%posts22.Count],job,out s) && WaitSpot22(ref s);
        }

        bool WaitSpot22(ref Stop22 s)
        {
            var basePoint=s.wait;
            for (int i=0;i<20;i++)
            {
                var p=basePoint+RoutineRight22(s.forward)*(-.35f+(i/2)*.58f)+s.forward*((i%2==0?1:-1)*1.17f);
                if (folkWalks.Kind(p)!=FolkWalks.Walk || !Clear22(p,.26f)) continue;
                s.wait=p; return true;
            }
            return false;
        }

        // At 7 m/s the mail van needs about 11 m to brake. Keep the lead-in
        // short enough to start after a bend on a residential street.
        const float MailApproach22=18;

        int StopSegment22(in Stop22 s,out Vector2 start)
        {
            int to=-1; start=default;
            var points=data.roads[s.road].points;
            float best=4;
            for (int i=1;i<points.Length;i++)
            {
                var d=points[i]-points[i-1];
                if (d.sqrMagnitude<.01f) continue;
                var q=points[i-1]+d*Mathf.Clamp01(Vector2.Dot(s.centre-points[i-1],d)/d.sqrMagnitude);
                float e=(q-s.centre).sqrMagnitude;
                if (e>=best) continue;
                best=e; start=q; to=s.step>0?i:i-1;
            }
            return to;
        }

        // Project the start backwards along the measured way. Reject a bend
        // or junction that could make the traffic planner turn before the call.
        bool Approach22(in Stop22 s,float setback,out int to,out Vector2 start)
        {
            // The same mail stop is checked at selection and again at dispatch.
            if(s.projected62)
            {
                to=s.segment; start=s.projection62;
            }
            else to=StopSegment22(s,out start);
            if (to<0) return false;
            var points=data.roads[s.road].points;
            for (int k=0;k<40;k++)
            {
                int prev=to-s.step;
                if ((uint)prev >= points.Length) return false;
                var back=points[prev]-start;
                float len=back.magnitude;
                if (Vector2.Dot(back,s.forward)>-.88f*len) return false;
                if (len>setback+.2f)
                {
                    start+=back*(setback/len);
                    return true;
                }
                int node=NodeAt(points[prev]);
                if (node>=0 && roadNodes[node].legs>=3) return false;
                setback=Mathf.Max(.25f,setback-len);
                start=points[prev]; to=prev;
            }
            return false;
        }

        int Spare22()
        {
            if (traffic.Count<trafficTarget) return -1;
            int spare=-2; float far=65*65;
            for (int i=0;i<traffic.Count;i++)
            {
                var c=traffic[i];
                if (c.ride14 || c.crash8!=0 || c.life21!=0 || c.inStream || c.duty22!=Duty22.None ||
                    mannersLive22 && (c.manners22.job!=Job22.Car || c.manners22.move!=Move22.Lane)) continue;
                float d=Coop29RoundDistance(c.lane);
                if (d>far && Hidden22(c.lane,9)) { far=d; spare=i; }
            }
            return spare;
        }

        bool Dispatch22(Round22 round,in Stop22 s,bool net124Remote=false)
        {
            if (trafficTarget<=0 || traffic.Count>=PoolCars ||
                round.duty!=Duty22.Refuse && round.duty!=Duty22.Mail && (s.wait-FolkEye).sqrMagnitude>88*88 ||
                round.duty==Duty22.Delivery && (!Hidden22(s.wait,3) && (s.wait-FolkEye).sqrMagnitude<65*65 ||
                    (s.first-FolkEye).sqrMagnitude>90*90) ||
                (round.duty==Duty22.Mail ? Coop29RoundDistance(s.centre) : (s.centre-player).sqrMagnitude)>135*135 ||
                !Approach22(s,round.duty==Duty22.Mail?MailApproach22:26,out int to,out var start) ||
                !net124Remote && !town.Resident(Cell(start))) return false;
            if (round.duty==Duty22.Delivery && !ReserveDoor22(s.box)) return false;
            bool hidden=Hidden22(start,15);
            if (!hidden && (coop16On ? Coop16Nearest2(start) : (start-FolkEye).sqrMagnitude)<78*78) return false;
            int spare=Spare22();
            if (spare == -2) return false;
            // prefill skips only the distance/view restriction (already checked
            // above), retaining TrafficLife's lane, junction and spacing tests.
            var car=SpawnAt(data.roads[s.road],s.step,to,start,true,false,round.duty);
            if (car==null) return false;
            var duty=round.duty;
            Folk primary=null, companion=null;
            if (duty==Duty22.Bus)
            {
                int wear=Pack22|Child22;
                primary=PlaceFolk22(s.wait,s.centre,wear,.78f);
                if (primary==null)
                {
                    traffic.RemoveAt(traffic.Count-1); spawnedCars--; return false;
                }
                var p=s.wait+s.forward*1.16f;
                if (folkWalks.Kind(p)==FolkWalks.Walk)
                    companion=PlaceFolk22(p,s.centre,wear,.82f);
            }
            if (spare>=0) { traffic.RemoveAt(spare); retiredCars++; }
            car.grow22=hidden?1:0;
            car.type=round.Driver ? Cars18.Van : Cars18.BoxTruck;
            car.color=duty==Duty22.Refuse ? 1 : duty==Duty22.Delivery ? 2 : 0;
            car.speed=car.startSpeed=6;
            round.car=car; round.uid=car.uid; round.stop=s;
            round.worker=primary; round.person=primary?.id??0;
            round.friend=companion; round.companion=companion?.id??0;
            round.leg=0; round.elapsed=round.pause=round.dwell=0;
            round.finished=round.parked=false;
            return true;
        }

        // A courier the round let go of while still on foot: the van stands, its seat empty, until they are gone.
        readonly (Neighbor car,Folk f,int uid,int person)[] left22=new (Neighbor,Folk,int,int)[4];
        void Left22Tick()
        {
            for (int i=0;i<left22.Length;i++)
            {
                var l=left22[i];
                if (l.car==null) continue;
                bool there=l.f.alive && l.f.id==l.person;
                if (there && l.f.rag==null && Hidden22(l.f.map,2))
                {
                    int index=Array.IndexOf(folks,l.f);
                    if (index>=0) FolkRemove(index);
                    there=false;
                }
                if (l.car.uid==l.uid && there) { l.car.holdFor=Mathf.Max(l.car.holdFor,.5f); continue; }
                if (l.car.uid==l.uid) l.car.away23=0;
                left22[i]=default;
            }
        }

        void Release22(Folk f,int id)
        {
            if (f==null || !f.alive || f.id!=id || (f.wear & (Child22|Worker22))==0) return;
            f.wear &= ~(Worker22|Parcel22);
            if (f.act==Doing.Bus) f.act=Doing.None;
            if (Interrupted22(f)) return;
            f.clock=0; f.jogger=false; f.speed=1.25f;
            if (f.state==FolkState.Standing) { f.act=Doing.None; f.state=FolkState.Walking; f.think=0; }
        }
        // Never let a pre-teleport actor reference bind to a newly cast walker.
        // FolkClear resets both the serial and all the slots.
        void Unlink22()
        {
            mailScanning22=false;
            foreach (var r in rounds22) if (r.car!=null) EndRound22(r);
            foreach (var l in left22) if (l.car!=null && l.car.uid==l.uid) l.car.away23=0;
            Array.Clear(left22,0,left22.Length);
            for (int i=0;i<market22.Length;i++)
                market22[i].vendor=market22[i].buyer=null;
        }
        void EndRound22(Round22 round)
        {
            if (round.duty==Duty22.Mail)
            {
                mailScanning22=false;
                net124Keeper=0; net124Waiting=false;
                if (round.HasCar) Indicate22(ref round.car.manners22,0,0);
            }
            var w=round.worker;
            bool left=false;
            if (round.Driver && round.HasCar && DriverOut23(round.car) && w!=null && w.alive && w.id==round.person)
                for (int i=0;i<left22.Length && !left;i++)
                    if (left22[i].car==null) { left22[i]=(round.car,w,round.car.uid,w.id); left=true; }
            if (round.HasCar) { round.car.flash22=false; if (!left) round.car.away23=0; }
            Release22(round.worker,round.person);
            Release22(round.friend,round.companion);
            round.car=null; round.worker=round.friend=null;
            round.cooldown=6;
        }

        // Follow the fixtures in street order. A diagonal 80 metre look-ahead
        // can touch the corner of a third cell. Bound the scan to the 2x2 box.
        bool NextStop22(Round22 r)
        {
            var s=r.stop;
            var next=s;
            bool school=r.duty==Duty22.Bus;
            float best=school?80:65;
            var first=Cell(s.target);
            var last=Cell(s.target+s.forward*best);
            bool found=false;
            for (int x=Mathf.Min(first.x,last.x);x<=Mathf.Max(first.x,last.x);x++)
            for (int y=Mathf.Min(first.y,last.y);y<=Mathf.Max(first.y,last.y);y++)
            {
                var key=new Vector2Int(x,y);
                int n=Fixtures22(key);
                if (school) n=posts22.Count+lifeStops.Count;
                for (int i=0;i<n;i++)
                {
                    var p=!school?bins22[i]:i<posts22.Count?posts22[i]:lifeStops[i-posts22.Count].pole;
                    if (school && Cell(p)!=key) continue;
                    float ahead=Vector2.Dot(p-s.target,s.forward);
                    if (ahead<(school?34:4) || ahead>=best || !Locate22(p,r.duty,out var t) ||
                        t.road!=s.road || t.step!=s.step || Vector2.Dot(t.forward,s.forward)<.92f) continue;
                    if (school && (!WaitSpot22(ref t) || Coop29RoundDistance(t.wait)>88*88)) continue;
                    best=ahead; next=t; found=true;
                }
            }
            if (!found) return false;
            if (school)
            {
                var child=PlaceFolk22(next.wait,next.centre,Child22|Pack22,.8f);
                if (child==null) return false;
                Release22(r.worker,r.person); Release22(r.friend,r.companion);
                r.worker=child; r.person=child.id; r.friend=null;
                r.car.flash22=false;
                changedFolk22=true;
            }
            r.stop=next; r.parked=false; r.dwell=0;
            return true;
        }

        void RoutineTraffic22(float dt)
        {
            using var sample=Measure22();
            int before=folkAlive;
            Services22(dt);
            // On desktop the normal publication has already happened. A new
            // worker may have exchanged a slot without changing the count.
            if (folkReady && !coop16Client && (before!=folkAlive || changedFolk22)) FolkPublish();
            changedFolk22=false;
        }
        bool changedFolk22;
        void Services22(float dt)
        {
            if (missions13==null && routineLastHour22-Valley.Hour>12) routineFallbackDay22++;
            routineLastHour22=Valley.Hour;
            if (coop16Client) return;
            Left22Tick();
            var now=Now22;
            if (collectedDay22!=now.day) { collectedDay22=now.day; collectedCount22=0; deliveredMail22.Clear(); }
            // Dedicated servers skip all Late hooks. Advance the same CPU
            // placement job in bounded slices instead of inventing bin sites.
            if (coop16ServerOn && kerbside!=null && Valley.Frame%24==0 && now.At(300,950))
                kerbside.Work(player);
            foreach (var r in rounds22)
            {
                if (r.car==null) { r.cooldown-=dt; continue; }
                r.elapsed+=dt;
                if (!r.HasCar || !traffic.Contains(r.car) || r.car.crash8!=0 || r.car.gone ||
                    r.car.road.id!=r.stop.road || r.car.curving ||
                    (r.duty==Duty22.Mail && net124Keeper!=0 ?
                        !Coop29IsKeeper(net124Keeper) ||
                        (coop16Guests[net124Keeper].map-r.stop.target).sqrMagnitude>200*200 :
                        !town.Resident(Cell(r.stop.centre))) ||
                    ((r.worker!=null || r.duty==Duty22.Bus) && (!r.HasWorker || Interrupted22(r.worker))) ||
                    (!r.parked && (r.elapsed>80 || !Due22(r.duty,now))))
                {
                    EndRound22(r); continue;
                }
                bool mail=r.duty==Duty22.Mail;
                if (mail && mailScanning22) MailSlice22();
                if (!r.parked) continue;
                r.dwell+=dt;
                if (mail)
                {
                    Indicate22(ref r.car.manners22,3,dt);
                    if (net124Keeper!=0) { Net124Park(r); continue; }
                    if (r.stop.window)
                    {
                        if (r.dwell<1.8f || mailScanning22) continue;
                        Net124Window(r);
                        LeavePost22(r);
                        continue;
                    }
                }
                if (r.Driver && r.worker==null)
                {
                    // Wait for the van to settle before stepping out. Recheck
                    // the source cell in case the post fell during the drive.
                    if (r.dwell<.32f) continue;
                    if (mail && !MailPresent22(r.stop))
                    {
                        if (!mailScanning22) LeavePost22(r);
                        continue;
                    }
                    if (Net124StepOut(r)) changedFolk22=true;
                    else if (r.dwell>4 && (!mail || !mailScanning22))
                    {
                        if (mail) LeavePost22(r); else EndRound22(r);
                    }
                }
                if (r.duty==Duty22.Refuse && r.dwell>3.8f)
                {
                    if (!now.Pickup || !NextStop22(r)) EndRound22(r);
                }
                else if (r.duty==Duty22.Bus && r.dwell>8)
                {
                    if (!now.School || !NextStop22(r)) EndRound22(r);
                }
                else if (r.Driver && (r.finished || r.dwell>40 || r.leg>3))
                {
                    // Back in before the van moves: at once when unseen, else on foot to its door (leg 7).
                    if (mail && mailScanning22) continue;
                    if (r.leg>6 || Hidden22(r.worker.map,2))
                    {
                        int index=Array.IndexOf(folks,r.worker);
                        if (index>=0) FolkRemove(index);
                        if (mail) { LeavePost22(r); continue; }
                    }
                    else if (r.dwell<75)
                    {
                        if (r.leg<4) { r.leg=4; r.finished=false; }
                        continue;
                    }
                    EndRound22(r);
                }
            }
            var post=rounds22[2];
            if (post.car==null && mailScanning22)
            {
                if (!now.Mail) mailScanning22=false;
                else
                {
                    MailSlice22();
                    if (!mailScanning22 && mailFound22 && MailPresent22(mailFrom22) && MailPresent22(mailNext22))
                        Dispatch22(post,mailFrom22);
                }
                return;
            }
            if ((search22-=dt)>0 || !folkReady || folkPrefill!=0 || trafficTarget<1) return;
            search22=.115f;
            for (int i=0;i<rounds22.Length;i++)
            {
                var r=rounds22[routeCursor22];
                routeCursor22=(routeCursor22+1)%rounds22.Length;
                if (r.car!=null || r.cooldown>0 || !Due22(r.duty,now)) continue;
                bool nearby=false;
                foreach (var c in traffic)
                    if (c.duty22==r.duty && Coop29RoundDistance(c.lane)<160*160) { nearby=true; break; }
                if (nearby) continue;
                int k=r.pick++%9;
                var centre=player;
                if(coop16On){
                    for(int j=0;j<coop16Guests.Length;j++){
                        int id=r.eye++%coop16Guests.Length;
                        if(id==Coop16Me){if(!coop16ServerOn)break;continue;}
                        var g=coop16Guests[id];
                        if (r.duty==Duty22.Mail && Coop29IsKeeper(id))
                        {
                            if (Net124Dispatch(r,id)) return;
                            continue;
                        }
                        if(g.here&&g.heard&&town.Resident(Cell(g.map)) &&
                            (r.duty!=Duty22.Mail || Coop29Keeper(id)==255)){centre=g.map;break;}
                    }
                }
                var key=Cell(centre)+new Vector2Int(k%3-1,k/3-1);
                if (Candidate22(r,key,out var stop) && Dispatch22(r,stop) && r.HasWorker) changedFolk22=true;
                break;
            }
        }

        void RoutinePace22(Neighbor car,ref float pace)
        {
            using var sample=Measure22();
            var r=rounds22[(int)car.duty22-1];
            if (car!=r.car || !r.HasCar) return;
            float distance=r.duty==Duty22.Mail ? MailDistance22(car.position,car.to,r.stop) :
                Vector2.Dot(r.stop.centre-car.position,r.stop.forward);
            if (distance< -1.5f) { EndRound22(r); return; }
            if (!r.parked && distance<.28f && car.speed<.18f)
            {
                r.parked=true;
                if (r.duty==Duty22.Bus) { car.flash22=true; schoolStops22++; }
                if (r.duty==Duty22.Refuse)
                {
                    pickupStops22++;
                    if (collectedCount22<collected22.Length) collected22[collectedCount22++]=r.stop.target;
                }
            }
            float limit=r.parked || distance<.17f ? 0 : Mathf.Sqrt(4.6f*(distance-.14f));
            pace=Mathf.Min(pace,Mathf.Min(r.duty==Duty22.Refuse?5:7,limit));
        }

        // Offset only while rolling, and only within the existing lane edge.
        void PullOver22(Neighbor car,float metres)
        {
            using var sample=Measure22();
            var r=rounds22[(int)car.duty22-1];
            float want=0;
            if (r.car==car && r.HasCar && r.Driver)
            {
                float left=r.duty==Duty22.Mail ? MailDistance22(car.position,car.to,r.stop) :
                    Vector2.Dot(r.stop.centre-car.position,r.stop.forward);
                want=r.stop.pull*Mathf.SmoothStep(0,1,1-left/16);
                if (ParkedHitsCar(car.lane+RoutineRight22(car.forward)*want,car.forward,6,2.4f)) want=0;
            }
            if (car.crash8Past!=0 || car.crash8Swerve!=0 || car.crash8Blend!=default) want=0;
            car.pull22=Mathf.MoveTowards(car.pull22,want,metres*.2f);
            car.lane+=RoutineRight22(car.forward)*car.pull22;
        }

        float RoutineGap22(Neighbor me,Neighbor other,float gap)
        {
            using var sample=Measure22();
            if (other.flash22 && gap<=12 && me.speed<.15f) queueStops22++;
            return gap-(me.duty22==Duty22.Bus?3.5f:0)-(other.duty22==Duty22.Bus?3.5f:0);
        }

        // A van must not hold off its own courier. It stands until he is aboard, and after three seconds
        // the rule for people beside a waiting car took back every step toward the driver's door.
        bool OwnCourier22(Neighbor car,Folk f)
        {
            if (car.duty22==Duty22.None || f==null) return false;
            var r=rounds22[(int)car.duty22-1];
            return r.Driver && r.car==car && r.worker==f;
        }

        // Round the nose of the van, never through it, to the driver's door.
        void Aboard22(Round22 r,Folk f,float dt)
        {
            var car=r.car;
            var right=RoutineRight22(car.forward);
            float side=BodyWidth(car)*.5f+.42f;
            var nose=car.lane+car.forward*(BodyLength(car)*.5f+.65f);
            var delta=(r.leg==4 ? nose+right*1.45f : r.leg==5 ? nose-right*side : car.lane-right*side)-f.map;
            float left=delta.magnitude;
            if (r.leg>6 || left<.1f)
            {
                if (r.leg<7) r.leg++;
                f.vel=default; f.pace=0;
                return;
            }
            f.heading=FolkTurn(f.heading,Heading(delta),dt*5);
            f.speed=1.5f; f.jogger=false; f.state=FolkState.Walking;
            float target=Vector2.Dot(Direction(f.heading),delta/left)<.7f ? 0 : f.speed;
            Rag10Walk(f,delta/left*Mathf.Min(target,left/Mathf.Max(dt,.001f)),dt,false);
            f.lift=Lift22(f.map);
        }

        bool RoutineFoot22(Folk f,float dt)
        {
            using var sample=Measure22();
            if ((f.wear & Worker22)!=0 && (f.act!=Doing.Bus || Interrupted22(f)))
            {
                Release22(f,f.id);
                return false;
            }
            if ((f.wear & Worker22)==0 || f.grow22<1) WeatherStep22(f,dt);
            if ((f.wear & Dog22)!=0)
            {
                // Simulate the lead even on a server with no Late pass. Slow
                // the walker before the line goes taut, then turn back to meet it.
                LeadDog22(f,dt);
                var back=f.dog22-f.map;
                float separation=back.magnitude;
                f.speed=Mathf.MoveTowards(f.speed,Mathf.Lerp(1.12f,.42f,
                    Mathf.InverseLerp(1.06f,1.55f,separation)),dt*2);
                if (separation>1.55f)
                {
                    f.want=Heading(back);
                    f.think=.35f;
                }
            }
            if (f.state==FolkState.Standing && (f.wear & Child22)!=0 && f.act==Doing.Bus)
                return true;
            if ((f.wear & Worker22)==0 || coop16Client && (!net124Waiting || rounds22[2].worker!=f)) return false;
            for (int i=2;i<rounds22.Length;i++)
            {
                var r=rounds22[i];
                if (r.worker!=f || !r.HasWorker || !r.HasCar) continue;
                if (!r.parked) return false;
                if (r.leg>3) { Aboard22(r,f,dt); return true; }
                if (r.finished)
                {
                    f.vel=default; f.pace=0; f.jogger=false;
                    f.heading=FolkTurn(f.heading,Heading(r.car.lane-f.map),dt*3);
                    return true;
                }
                var s=r.stop;
                bool mail=r.duty==Duty22.Mail;
                var to=r.leg==0 ? s.first : s.wait;
                var delta=to-f.map;
                float left=delta.magnitude;
                bool halt=left<.06f;
                Vector2 aim=halt ? (s.target-f.map).normalized : delta.normalized;
                f.heading=FolkTurn(f.heading,Heading(aim),dt*4);
                float target=halt || Vector2.Dot(Direction(f.heading),aim)<.7f ? 0 :
                    Mathf.Min(mail?1.34f:2.92f,Mathf.Sqrt(6*left));
                float speed=Mathf.MoveTowards(f.vel.magnitude,target,dt*3.6f);
                var move=Vector2.ClampMagnitude(delta,speed*dt);
                var p=f.map+move;
                bool moving=move.sqrMagnitude>0, blocked=false;
                if (moving)
                    foreach (var other in folks)
                        if (other!=f && other.alive && (other.map-p).sqrMagnitude<.58f*.58f &&
                            (other.map-p).sqrMagnitude<(other.map-f.map).sqrMagnitude) { blocked=true; break; }
                if (moving && (blocked || !Clear22(p,.22f) || Coop29RoundDistance(p)<.45f*.45f))
                {
                    move=default;
                    if ((r.pause+=dt)>2.5f) r.finished=true;
                }
                else if (!halt) r.pause=0;
                f.speed=mail?1.34f:2.92f; f.jogger=!mail && !halt;
                f.state=FolkState.Walking;
                Rag10Walk(f,move/dt,dt,false);
                f.lift=Lift22(f.map);
                if (halt && (r.pause+=dt)>.95f)
                {
                    r.pause=0;
                    if (r.leg==3) r.finished=true;
                    else if (mail)
                    {
                        if ((s.target-f.map).sqrMagnitude<1) ServeMail22(s);
                        r.leg=3;
                    }
                    else
                    {
                        drops22[nextDrop22]=new Drop22{map=s.box,lift=Lift22(s.box),until=Valley.Time+150};
                        LifeFx82("fx.cratetap82",data.World(s.box,Lift22(s.box)),.25f,.88f);
                        nextDrop22=(nextDrop22+1)%drops22.Length;
                        deliveries22++; f.wear &= ~Parcel22;
                        r.leg=3;
                    }
                }
                return true;
            }
            return f.state==FolkState.Standing && f.act==Doing.Bus;
        }
    }
}
