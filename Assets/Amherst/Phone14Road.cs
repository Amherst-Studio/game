using System;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // Ways for the friend's car. Traffic's road graph is searched by direction of travel, so a car
    // never starts by turning on the spot and can be made to arrive on the right side of the street.
    // The path itself is the guided ride's (GuidedPath.cs), laid along the lanes the traffic uses.
    // Searches run beside the game on a worker thread; nothing here touches a Unity object.
    public sealed partial class Homecoming
    {
        struct Leg14 {public int road,to,step;}          // drive to point 'to' of the road
        struct Spot14 {                                   // a place beside a road
            public int road,to,step;public Vector2 centre,dir,at;public float side,score;
            public int Segment=>step>0?to:to+1;
        }
        struct Source14 {public Leg14 leg;public Vector2 centre;public float metres;public int id;}

        Vector2 Lane14(int road,Vector2 p,Vector2 dir)=>
            data.LanePoint(road,p,dir)+new Vector2(-dir.y,dir.x)*SideOffset(data.roads[road]);

        sealed class Roads14
        {
            readonly Homecoming game;readonly WorldData data;
            readonly int[] first,segRoad,pointNode;
            readonly float[] cost;readonly int[] via,stamp;
            // Some pieces of road on the map lead through a building or scrape along one (found by laying a car's body
            // along every lane of the town against every footprint). Their middles; a friend takes another way.
            static readonly Vector2[] walled={
                new Vector2(2523.25f,11909.4f),new Vector2(36.55f,12089.5f),new Vector2(-5548.95f,701.95f),new Vector2(-8478.65f,5208.45f),new Vector2(-6147.1f,-3044.55f),new Vector2(-6931.6f,2174.1f),
                new Vector2(-6962.65f,2171.45f),new Vector2(-10099.5f,11626.1f),new Vector2(2795.1f,1349.6f),new Vector2(-9757.05f,9038.2f),new Vector2(-8920.2f,8179.2f),new Vector2(-9456f,7780.75f),
                new Vector2(-9761.25f,7523.6f),new Vector2(-9707.7f,7804.7f),new Vector2(-9710.85f,7796.6f),new Vector2(-9753.55f,7218.15f),new Vector2(-9916.55f,8383.7f),new Vector2(-10064f,7009.5f),
                new Vector2(-9395.7f,6870.2f),new Vector2(-8403.8f,6231.3f),new Vector2(-8414.7f,6225.35f),new Vector2(-9107f,10767.9f),new Vector2(7359.3f,8469.25f),new Vector2(-1579.95f,7319.1f),
                new Vector2(-1579.5f,7328.8f),new Vector2(-1836.5f,7661.85f),new Vector2(1309.05f,896.35f),new Vector2(1331.45f,901.3f)};
            readonly HashSet<int> shut=new HashSet<int>();
            readonly int[] piece,pieceSize;            // the parts of the network that hang together
            int turn;
            readonly List<(float f,int id)> heap=new List<(float,int)>(4096);
            internal Roads14(Homecoming g){
                game=g;data=g.data;
                first=new int[data.roads.Length+1];
                for(int i=0;i<data.roads.Length;i++)first[i+1]=first[i]+data.roads[i].points.Length;
                int n=first[data.roads.Length];
                segRoad=new int[n];pointNode=new int[n];
                for(int i=0;i<data.roads.Length;i++){
                    var road=data.roads[i];
                    bool open=road.type>=1&&road.points.Length>1&&Array.IndexOf(data.spans.buried,road.id)<0;
                    for(int k=0;k<road.points.Length;k++){segRoad[first[i]+k]=i;pointNode[first[i]+k]=open?g.NodeAt(road.points[k]):-1;}
                }
                cost=new float[n*2];via=new int[n*2];stamp=new int[n*2];
                foreach(var w in walled)if(g.roadCells.TryGetValue(WorldData.Cell(w),out var close))foreach(var link in close){
                    var line=data.roads[link.road].points;
                    if(((line[link.index-1]+line[link.index])*.5f-w).sqrMagnitude<1)shut.Add(first[link.road]+link.index);
                }
                piece=new int[g.roadNodes.Length];
                var sizes=new List<int>();var todo=new Stack<int>();
                for(int i=0;i<piece.Length;i++)piece[i]=-1;
                for(int i=0;i<piece.Length;i++){
                    if(piece[i]>=0)continue;
                    int size=0;todo.Push(i);piece[i]=sizes.Count;
                    while(todo.Count>0){
                        var node=g.roadNodes[todo.Pop()];size++;
                        for(int k=node.first;k<node.first+node.count;k++)for(int z=-1;z<=1;z+=2){
                            var link=g.roadLinks[k];int at=link.index+z;
                            if(at<0||at>=data.roads[link.road].points.Length)continue;
                            int m=pointNode[first[link.road]+at];
                            if(m>=0&&piece[m]<0){piece[m]=sizes.Count;todo.Push(m);}
                        }
                    }
                    sizes.Add(size);
                }
                pieceSize=sizes.ToArray();
            }
            internal int Segment(in Leg14 l)=>Id(l)>>1;
            internal int Node(int road,int point)=>pointNode[first[road]+point];
            internal int Piece(int road,int point){int n=Node(road,point);return n<0?-1:piece[n];}
            internal bool Shut(int road,int point)=>shut.Contains(first[road]+point);
            internal bool Small(int which)=>which<0||pieceSize[which]<400;   // a few lanes with no way out
            internal bool Junction(int node)=>node>=0&&game.roadNodes[node].legs>=3;
            int Id(in Leg14 l)=>(first[l.road]+(l.step>0?l.to:l.to+1))*2+(l.step>0?0:1);
            internal Leg14 LegOf(int id){
                int at=id>>1,road=segRoad[at],i=at-first[road];
                return (id&1)==0?new Leg14{road=road,to=i,step=1}:new Leg14{road=road,to=i-1,step=-1};
            }
            internal Vector2 End(in Leg14 l)=>data.roads[l.road].points[l.to];
            internal Vector2 Begin(in Leg14 l)=>data.roads[l.road].points[l.to-l.step];
            internal Vector2 Dir(in Leg14 l){var d=End(l)-Begin(l);float m=d.magnitude;return m>.0001f?d/m:Vector2.up;}
            internal bool Open(int road,int step){int d=data.controls.direction[road];return d==0||d==step;}
            float Metre(int road){var r=data.roads[road];return r.type>=3?1:r.type==2?1.08f:string.IsNullOrEmpty(r.name)?2:1.3f;}

            void Clear(){turn++;heap.Clear();}
            void Push(int id,float g,float f,int from){
                if(stamp[id]==turn&&cost[id]<=g)return;
                stamp[id]=turn;cost[id]=g;via[id]=from;
                heap.Add((f,id));
                int i=heap.Count-1;
                while(i>0){int p=(i-1)/2;if(heap[p].f<=heap[i].f)break;(heap[p],heap[i])=(heap[i],heap[p]);i=p;}
            }
            int Pop(out float f){
                var top=heap[0];int last=heap.Count-1;heap[0]=heap[last];heap.RemoveAt(last);
                for(int i=0;;){
                    int a=2*i+1,b=a+1,m=i;
                    if(a<last&&heap[a].f<heap[m].f)m=a;
                    if(b<last&&heap[b].f<heap[m].f)m=b;
                    if(m==i)break;
                    (heap[m],heap[i])=(heap[i],heap[m]);i=m;
                }
                f=top.f;return top.id;
            }
            static float Bend(Vector2 a,Vector2 b){
                float dot=Vector2.Dot(a,b);
                if(dot>.8f)return 0;
                return a.x*b.y-a.y*b.x>0?10:22;   // right turns are easier than left ones
            }
            // The way from a car on 'start' at 'from' to the point 'goal' on a road segment. ways: 1 arrive
            // with rising point numbers, 2 with falling ones, 3 either. Null when there is none.
            // With away above zero there is no goal: any road at least that many metres off will do.
            // 'avoid' is a piece of road that is blocked, or -1.
            internal List<Leg14> Find(Leg14 start,Vector2 from,int goalRoad,int goalSegment,Vector2 goal,int ways,bool about,int avoid=-1,float away=0){
                lock(this){
                    Clear();
                    bool roam=away>0;
                    float Far(Vector2 p)=>roam?0:Vector2.Distance(p,goal);
                    if(roam){goalRoad=0;goalSegment=0;ways=0;}
                    int gA=(first[goalRoad]+goalSegment)*2,gB=gA+1;
                    if((ways&1)==0||!Open(goalRoad,1))gA=-1;
                    if((ways&2)==0||!Open(goalRoad,-1))gB=-1;
                    if(!roam&&gA<0&&gB<0)return null;
                    int s=Id(start);
                    if((s==gA||s==gB)&&Vector2.Dot(goal-from,Dir(start))>4)return new List<Leg14>{start};
                    via[s]=-1;
                    void Leave(int id,float g,int parent){
                        var l=LegOf(id);
                        int node=Node(l.road,l.to);
                        if(node<0)return;
                        var into=Dir(l);
                        var n=game.roadNodes[node];
                        for(int k=n.first;k<n.first+n.count;k++){
                            var link=game.roadLinks[k];
                            var road=data.roads[link.road];
                            if(pointNode[first[link.road]]<0)continue;
                            for(int step=-1;step<=1;step+=2){
                                int next=link.index+step;
                                if(next<0||next>=road.points.Length||!Open(link.road,step))continue;
                                var leg=new Leg14{road=link.road,to=next,step=step};
                                var way=Dir(leg);
                                float extra;
                                if(link.road==l.road&&link.index==l.to&&step==-l.step){
                                    if(!about)continue;
                                    extra=road.type>=3?700:road.type==2?300:140;
                                }else{
                                    if(Vector2.Dot(into,way)<-.8f)continue;
                                    extra=Bend(into,way);
                                }
                                int nid=Id(leg);
                                float length=nid==gA||nid==gB?Vector2.Distance(Begin(leg),goal):Vector2.Distance(Begin(leg),End(leg));
                                float total=g+extra+length*Metre(link.road)+(nid>>1==avoid||shut.Contains(nid>>1)?2500:0);
                                Push(nid,total,total+(nid==gA||nid==gB?0:Far(End(leg))),parent);
                            }
                        }
                    }
                    Leave(s,Vector2.Distance(from,End(start)),-1);
                    int guard=0;
                    while(heap.Count>0&&guard++<400000){
                        int id=Pop(out float f);
                        if(id==gA||id==gB||roam&&cost[id]>=away&&data.roads[LegOf(id).road].type>=2){
                            var path=new List<Leg14>();
                            for(int at=id,n=0;at>=0&&n<20000;at=via[at],n++)path.Add(LegOf(at));
                            path.Add(start);path.Reverse();
                            return path;
                        }
                        float g0=cost[id];
                        if(f>g0+Far(End(LegOf(id)))+.01f)continue;
                        Leave(id,g0,id);
                    }
                    return null;
                }
            }
            // Every place from which a car reaches the spot after 'least' to 'most' metres, and the way there.
            internal List<Source14> Before(Spot14 spot,float least,float most,Dictionary<int,int> next,bool delivery124=false){
                lock(this){
                    Clear();next.Clear();
                    var list=new List<Source14>();
                    var goal=new Leg14{road=spot.road,to=spot.to,step=spot.step};
                    int g=Id(goal);
                    Push(g,Vector2.Distance(Begin(goal),spot.centre),0,-1);
                    while(heap.Count>0&&list.Count<1500){
                        int id=Pop(out float f);
                        float d=cost[id];
                        if(f>d+.01f&&id!=g)continue;
                        next[id]=via[id];
                        var l=LegOf(id);
                        if((id!=g||delivery124)&&data.roads[l.road].points.Length>1){
                            var end=id==g?spot.centre:End(l);
                            float size=Vector2.Distance(Begin(l),end);
                            for(float back=delivery124?Mathf.Min(size*.5f,8):size*.5f;back<size||back==size*.5f;back+=30){
                                float metres=d-size+back;
                                if(metres>=least&&metres<=most&&size>8)
                                    list.Add(new Source14{leg=l,id=id,metres=metres,centre=end-Dir(l)*back});
                            }
                        }
                        if(d>most)continue;
                        int node=Node(l.road,l.to-l.step);
                        if(node<0)continue;
                        var n=game.roadNodes[node];var into=Dir(l);
                        for(int k=n.first;k<n.first+n.count;k++){
                            var link=game.roadLinks[k];
                            var road=data.roads[link.road];
                            if(pointNode[first[link.road]]<0)continue;
                            for(int step=-1;step<=1;step+=2){
                                int from=link.index-step;
                                if(from<0||from>=road.points.Length||!Open(link.road,step))continue;
                                var leg=new Leg14{road=link.road,to=link.index,step=step};
                                if(link.road==l.road&&link.index==l.to-l.step&&step==-l.step)continue;
                                if(Vector2.Dot(Dir(leg),into)<-.8f||shut.Contains(Segment(leg)))continue;
                                float total=d+Vector2.Distance(Begin(leg),End(leg));
                                Push(Id(leg),total,total,id);
                            }
                        }
                    }
                    return list;
                }
            }
            internal List<Leg14> Follow(int id,Dictionary<int,int> next){
                var legs=new List<Leg14>();
                for(int n=0;id>=0&&n<5000;n++){legs.Add(LegOf(id));if(!next.TryGetValue(id,out id))break;}
                return legs;
            }
        }

        // The line a car drives, metre by metre: place, heading, top speed, and which road it is on.
        sealed class Track14
        {
            const float Ease=3;             // braking for bends, m/s2
            const float Swing=5.2f;         // radius of a turn in three moves
            readonly List<Vector2> p=new List<Vector2>();
            readonly List<float> yaw=new List<float>(),s=new List<float>(),cap=new List<float>();
            readonly List<int> leg=new List<int>();
            readonly List<bool> back=new List<bool>();
            internal readonly List<Leg14> legs=new List<Leg14>();
            internal readonly List<(float s,int node)> junctions=new List<(float,int)>();
            internal readonly List<Vector2> turns=new List<Vector2>();   // where it turns round
            internal Vector2 goal;
            internal float Length=>s.Count==0?0:s[s.Count-1];
            internal int Count=>p.Count;
            internal Vector2 Point(int i)=>p[i];
            internal float At(int i)=>s[i];

            int Slot(float d){
                int lo=0,hi=s.Count-1;
                while(hi-lo>1){int m=(lo+hi)/2;if(s[m]<=d)lo=m;else hi=m;}
                return lo;
            }
            internal Vector2 Sample(float d,out float heading,out int onLeg,out bool reverse){
                if(d<=0||s.Count<2){heading=yaw.Count>0?yaw[0]:0;onLeg=leg.Count>0?leg[0]:0;reverse=false;
                    return p.Count>0?p[0]+(d<0?Direction(heading)*d:default):default;}     // before the start: straight back, for a car that backs up
                int i=Slot(d);
                float span=s[i+1]-s[i],t=span>.0001f?Mathf.Clamp01((d-s[i])/span):1;
                heading=yaw[i]+Angle(yaw[i],yaw[i+1])*t;onLeg=leg[i+1];reverse=back[i+1];
                var at=Vector2.LerpUnclamped(p[i],p[i+1],t);
                if(d>s[i+1]&&i+2>=s.Count)at+=Direction(heading)*(d-s[i+1]);
                return at;
            }
            internal float Cap(float d){
                if(s.Count<2)return 0;
                int i=Slot(Mathf.Clamp(d,0,Length));
                float room=Mathf.Max(0,s[i+1]-d);
                return Mathf.Sqrt(Mathf.Max(cap[i+1]+2*Ease*room,0));
            }
            void Add(Vector2 q,float a,float limit,int on,bool reverse){
                float d=p.Count==0?0:Vector2.Distance(p[p.Count-1],q);
                if(p.Count>0&&d<.0005f){yaw[yaw.Count-1]=a;return;}
                p.Add(q);yaw.Add(a);cap.Add(limit);leg.Add(on);back.Add(reverse);
                s.Add(p.Count==1?0:s[s.Count-1]+d);
            }

            // shift moves the place of a turn in three moves farther from the end of the street.
            // lead: a turn right at the start is made this much farther on, along the road, but never past its end.
            // atOnce: that turn is made where the car is.
            internal static Track14 Build(Homecoming game,Roads14 roads,Vector2 from,List<Leg14> legs,Vector2 goal,float shift=0,float lead=0,bool atOnce=false){
                var t=new Track14{goal=goal};
                t.legs.AddRange(legs);
                int a=0;var begin=from;
                for(int j=0;j<legs.Count;j++){
                    // The same piece of road again, not merely the same street: some lanes loop back onto themselves.
                    bool about=j+1<legs.Count&&legs[j+1].step==-legs[j].step&&roads.Segment(legs[j+1])==roads.Segment(legs[j]);
                    if(j==legs.Count-1){t.Lay(game,roads,begin,a,j,goal,true);break;}
                    if(!about)continue;
                    // Back from the end of the street to where there is room, as long as the way out is the same.
                    int m=j;float left=11+shift;Vector2 x;
                    while(true){
                        var l=legs[m];var foot=m==a?begin:roads.Begin(l);var end=roads.End(l);
                        float size=Vector2.Distance(foot,end);
                        if(left<size-.5f){x=end-(end-foot).normalized*left;break;}
                        int twin=j+1+(j-m)+1;
                        if(m==a||twin>=legs.Count||legs[twin].road!=legs[m-1].road||legs[twin].step!=-legs[m-1].step){x=Vector2.Lerp(foot,end,.25f);break;}
                        left-=size;m--;
                    }
                    if(a==0&&m==0){
                        var way=roads.Dir(legs[0]);
                        if(atOnce)x=from+way*Mathf.Clamp(Vector2.Dot(roads.End(legs[0])-from,way),0,1.5f);
                        else{
                            var points=game.data.roads[legs[0].road].points;float more=lead;
                            for(int i=legs[0].to;more>0&&i>=0&&i<points.Length;i+=legs[0].step){
                                float d=Vector2.Distance(x,points[i]);
                                x=Vector2.MoveTowards(x,points[i],more);more-=d;
                            }
                        }
                    }
                    t.Lay(game,roads,begin,a,m,x,false);
                    t.About(game,legs[m],x,m);
                    begin=x;a=j+1+(j-m);j=a-1;
                }
                for(int i=t.cap.Count-2;i>=0;i--)t.cap[i]=Mathf.Min(t.cap[i],t.cap[i+1]+2*Ease*(t.s[i+1]-t.s[i]));
                return t;
            }
            static float Off(Vector2 q,Vector2 a,Vector2 b){
                var d=b-a;float m=d.sqrMagnitude;
                return Vector2.Distance(q,m<.0001f?a:a+d*Mathf.Clamp01(Vector2.Dot(q-a,d)/m));
            }
            // Where the line through a along u meets the line through b that ends in 'to' along v; halfway if that is far off.
            static Vector2 Meet(Vector2 a,Vector2 b,Vector2 u,Vector2 v,Vector2 to){
                var mid=(a+b)*.5f;
                float cross=u.x*v.y-u.y*v.x;
                if(Mathf.Abs(cross)<.15f)return mid;
                var d=b-a;
                var q=a+u*((d.x*v.y-d.y*v.x)/cross);
                return (q-mid).sqrMagnitude<5.5f*5.5f&&Vector2.Dot(to-q,v)>0?q:mid;
            }
            // Legs a..b along their lanes, from one centre point to another.
            void Lay(Homecoming game,Roads14 roads,Vector2 begin,int a,int b,Vector2 end,bool last){
                var data=game.data;
                var line=new List<Vector2>();var owner=new List<int>();
                var dir=roads.Dir(legs[a]);
                var start=game.Lane14(legs[a].road,begin,dir);
                for(int j=a;j<b;j++){
                    var node=roads.End(legs[j]);
                    var u=roads.Dir(legs[j]);var v=roads.Dir(legs[j+1]);
                    var ru=new Vector2(-u.y,u.x);var rv=new Vector2(-v.y,v.x);
                    float wu=Vector2.Dot(game.Lane14(legs[j].road,node,u)-node,ru),wv=Vector2.Dot(game.Lane14(legs[j+1].road,node,v)-node,rv);
                    float cross=ru.x*rv.y-ru.y*rv.x;
                    Vector2 q;
                    if(Mathf.Abs(cross)>.2f)q=node+Vector2.ClampMagnitude(new Vector2((wu*rv.y-wv*ru.y)/cross,(ru.x*wv-rv.x*wu)/cross),8);
                    else q=node+(ru+rv).normalized*((wu+wv)*.5f);
                    line.Add(q);owner.Add(j);
                }
                var final=roads.Dir(legs[b]);
                line.Add(game.Lane14(legs[b].road,end,final));owner.Add(b);
                // Pieces that run backwards on the inside of a bend, and short crooked ones that would make
                // the car pivot: take them out, and let the lanes before and after meet instead.
                for(int guard=0;guard<line.Count+20;guard++){
                    int drop=-1;
                    for(int i=0;i<line.Count-1&&drop<0;i++){
                        var foot=i==0?start:line[i-1];var way=line[i]-foot;float size=way.magnitude;
                        if(size<.05f||Vector2.Dot(way,roads.Dir(legs[owner[i]]))<.1f*size){drop=i;break;}
                        if(i==0||size>5)continue;
                        var before=foot-(i==1?start:line[i-2]);var after=line[i+1]-line[i];
                        if(before.sqrMagnitude<.01f||after.sqrMagnitude<.01f)continue;
                        float h=Heading(way);
                        if(Mathf.Abs(Angle(Heading(before),h))+Mathf.Abs(Angle(h,Heading(after)))>.55f)drop=i;
                    }
                    if(drop<0)break;
                    if(drop>0)line[drop-1]=Meet(line[drop-1],line[drop],roads.Dir(legs[owner[drop-1]]),roads.Dir(legs[owner[drop+1]]),line[drop+1]);
                    line.RemoveAt(drop);owner.RemoveAt(drop);
                }
                // The stop lies before the last corner instead of behind it: straight there.
                while(line.Count>1&&Vector2.Dot(line[line.Count-1]-line[line.Count-2],final)<.5f){line.RemoveAt(line.Count-2);owner.RemoveAt(owner.Count-2);}
                // Beside parked cars the lane moves over between two map points (Parking17Plan.cs): a point
                // about every 3 m wherever it does, so that the line moves over with it.
                if(data.parking17!=null){
                    var previous=start;
                    for(int i=0;i<line.Count;i++){
                        var next=line[i];int j=owner[i],road=legs[j].road;
                        if(data.parking17.On(road)){
                            // Only between the two ends, on the centre line: the first leg starts at the car, the last ends at the stop.
                            Vector2 foot=roads.Begin(legs[j]),u=roads.Dir(legs[j]);
                            float size=Vector2.Distance(foot,roads.End(legs[j]));
                            float from=Mathf.Clamp(Vector2.Dot(previous-foot,u),0,size),to=Mathf.Clamp(Vector2.Dot(next-foot,u),0,size);
                            int steps=Mathf.CeilToInt((to-from)/3);
                            for(int n=1;n<steps;n++){
                                var c=foot+u*Mathf.Lerp(from,to,n/(float)steps);
                                if(Mathf.Abs(data.parking17.Delta(road,c,u,data.RightLane(road,c,u.x)))<=.02f)continue;
                                line.Insert(i,game.Lane14(road,c,u));owner.Insert(i,j);i++;
                            }
                        }
                        previous=next;
                    }
                }
                var guide=new GuidedPath(start,line);
                if(guide.points.Count==0){Add(start,Heading(dir),0,a,false);return;}
                if(p.Count==0)Add(start,guide.Yaw(0,1e9f),400,a,false);
                // Which leg each point belongs to: a lane corner passes the car on to the next one.
                int k=0,open=p.Count-1;
                for(int i=0;i<guide.points.Count;i++){
                    var q=guide.points[i];
                    // The piece of the way nearest to this point; never back, and only a few pieces on at a time.
                    int best=k;float near=Off(q,k==0?start:line[k-1],line[k]);
                    for(int m=k+1;m<line.Count&&m<=k+5;m++){float d=Off(q,line[m-1],line[m]);if(d<near-.01f){near=d;best=m;}}
                    k=best;
                    float limit=guide.Speed(i,0);
                    bool stop=i==guide.points.Count-1;
                    Add(q,guide.Yaw(i,0),stop?last?.04f:.6f:limit*limit,owner[Mathf.Min(k,owner.Count-1)],false);
                }
                // Where each junction lies along the line: at the point nearest to its corner.
                for(int c=0;c<line.Count-1;c++){
                    float near=float.PositiveInfinity,at=0;int found=open;
                    for(int i=open;i<p.Count-1;i++){
                        var d=p[i+1]-p[i];float m=d.sqrMagnitude,f=m<.0001f?0:Mathf.Clamp01(Vector2.Dot(line[c]-p[i],d)/m);
                        float gap=Vector2.Distance(line[c],p[i]+d*f);
                        if(gap<near-.001f){near=gap;at=s[i]+(s[i+1]-s[i])*f;found=i;}
                        else if(near<10&&s[i]>at+40)break;
                    }
                    open=found;
                    for(int j=owner[c];j<owner[c+1];j++){
                        int node=roads.Node(legs[j].road,legs[j].to);
                        if(roads.Junction(node))junctions.Add((at,node));
                    }
                }
            }
            // Turn round in three moves: forward and left, back and right, forward and left.
            void About(Homecoming game,Leg14 l,Vector2 x,int on){
                var road=game.data.roads[l.road].points;
                var u=(road[l.to]-road[l.to-l.step]).normalized;
                var left=new Vector2(u.y,-u.x);
                float a0=Heading(u);
                float across=Vector2.Dot(game.Lane14(l.road,x,-u)-game.Lane14(l.road,x,u),left);
                float theta=Mathf.Acos(Mathf.Clamp((1-Mathf.Clamp(across,0,9)/(2*Swing))*.5f,-.2f,.5f));
                var at=game.Lane14(l.road,x,u);
                turns.Add(x);
                float turned=0;
                void Arc(float by,bool reverse){
                    int n=Mathf.CeilToInt(by/.12f);
                    for(int i=1;i<=n;i++){
                        float mid=turned+by/n*.5f,step=by/n*Swing;
                        at+=(u*Mathf.Cos(mid)+left*Mathf.Sin(mid))*(reverse?-step:step);
                        turned+=by/n;
                        Add(at,a0-turned,i==n?.02f:3.2f,on,reverse);
                    }
                }
                Arc(theta,false);Arc(Mathf.PI-2*theta,true);Arc(theta,false);
                cap[cap.Count-1]=3.2f;
            }
        }
        Roads14 roads14;
    }
}
