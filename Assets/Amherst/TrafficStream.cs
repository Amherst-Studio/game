using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // The stream the driver sees. The road under the player is traced ahead and
    // behind through its junctions, and on a through street a steady number of
    // cars is kept on it in both directions. New cars appear only far away or
    // outside the picture. Quiet streets are left to the ambient spawner.
    public sealed partial class Homecoming
    {
        partial class Neighbor {
            // Spawned for the stream; its place along the traced road.
            public bool stream,inStream,sameWay;
            public float corridorAt;
            public void StreamFresh(){stream=inStream=sameWay=false;corridorAt=0;}
        }
        const int StreamSegments=400;
        const float StreamAhead=320,StreamBehind=110,HiddenBeyond=230;
        // 'twin' marks the other carriageway of a divided road.
        struct StreamSegment { public int road,a,b; public float at,length; public Vector2 from,to; public bool twin; }
        // The busiest class found anywhere along each street name.
        Dictionary<string,int> streetClass;
        readonly StreamSegment[] streamPath=new StreamSegment[StreamSegments];
        int streamCount,streamType,streamShort,streamOwn,streamOncoming,streamWantOwn,streamWantOncoming,streamDraw;
        float streamClock;

        void TraceStream()=>TraceStreamAt(player,heading,street,streamPath,out streamCount,out streamType);
        void TraceStreamAt(Vector2 at,float yaw,Match atStreet,StreamSegment[] path,out int count,out int type){
            count=0;type=0;
            if(atStreet.distance>16||atStreet.id<0||atStreet.id>=data.roads.Length)return;
            var road=data.roads[atStreet.id];
            // Unnamed slips and turning pieces lie on top of the through road.
            if(road.type<2){
                int through=ThroughRoad(at,yaw);
                if(through<0)return;
                road=data.roads[through];
            }
            var line=road.points;
            int best=-1;float nearest=float.PositiveInfinity,part=0;
            for(int i=1;i<line.Length;i++){
                var span=line[i]-line[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(at-line[i-1],span)/Mathf.Max(.0001f,span.sqrMagnitude));
                float d=(line[i-1]+span*t-at).sqrMagnitude;
                if(d<nearest){nearest=d;best=i;part=t;}
            }
            if(best<0||nearest>20*20)return;
            // An arterial stays one through its narrower mapped pieces.
            type=streetClass.TryGetValue(road.name??"",out int top)&&top>=3?3:road.type;
            int step=Vector2.Dot(line[best]-line[best-1],Direction(yaw))>=0?1:-1;
            int a=step>0?best-1:best,b=a+step;
            if(step<0)part=1-part;
            float length=Vector2.Distance(line[a],line[b]);
            AddSegment(path,ref count,road.id,a,b,-part*length);
            TraceOn(path,ref count,road.id,b,a,(1-part)*length,1);
            TraceOn(path,ref count,road.id,a,b,part*length,-1);
            TraceTwins(path,ref count);
        }
        int ThroughRoad(Vector2 at,float yaw){
            var cell=WorldData.Cell(at);
            var facing=Direction(yaw);
            int found=-1;float nearest=14*14;
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!roadCells.TryGetValue(cell+new Vector2Int(i,j),out var list))continue;
                for(int n=0;n<list.Count;n++){
                    int id=list[n].road,idx=list[n].index;
                    if(data.roads[id].type<2)continue;
                    var line=data.roads[id].points;
                    var span=line[idx]-line[idx-1];
                    if(Mathf.Abs(Vector2.Dot(span.normalized,facing))<.9f)continue;
                    float t=Mathf.Clamp01(Vector2.Dot(at-line[idx-1],span)/Mathf.Max(.0001f,span.sqrMagnitude));
                    float d=(line[idx-1]+span*t-at).sqrMagnitude;
                    if(d<nearest){nearest=d;found=id;}
                }
            }
            return found;
        }
        void AddSegment(StreamSegment[] path,ref int count,int road,int a,int b,float at,bool twin=false){
            if(count>=StreamSegments)return;
            var line=data.roads[road].points;
            path[count++]=new StreamSegment{road=road,a=a,b=b,at=at,twin=twin,from=line[a],to=line[b],length=Vector2.Distance(line[a],line[b])};
        }
        // Where the road ahead is one way, the oncoming cars run on the other
        // carriageway of the same street.
        void TraceTwins(StreamSegment[] path,ref int count){
            int main=count;
            for(int k=0;k<main;k++){
                var s=path[k];
                if(data.controls.direction[s.road]==0||s.length<1)continue;
                var name=data.roads[s.road].name;
                var forward=(s.to-s.from)/s.length;
                var mid=(s.from+s.to)*.5f;
                var cell=WorldData.Cell(mid);
                int legal=(s.b-s.a)*data.controls.direction[s.road];
                // The opposite carriageway often has several short links beside one long link.
                int reach=Mathf.CeilToInt((s.length*.5f+45)/WorldData.Size);
                for(int i=-reach;i<=reach;i++)for(int j=-reach;j<=reach;j++){
                    if(!roadCells.TryGetValue(cell+new Vector2Int(i,j),out var list))continue;
                    for(int n=0;n<list.Count;n++){
                        int id=list[n].road,at=list[n].index,only=data.controls.direction[id];
                        if(only==0||id==s.road||data.roads[id].name!=name)continue;
                        var line=data.roads[id].points;
                        var span=line[at]-line[at-1];
                        if(Vector2.Dot(span.normalized*(only*legal),forward)>-.85f)continue;
                        int from=only*legal>0?at:at-1,to=from-only*legal;
                        float start=Vector2.Dot(line[from]-s.from,forward);
                        float end=Vector2.Dot(line[to]-s.from,forward);
                        if(end<=0||start>=s.length)continue;
                        var delta=Vector2.Lerp(line[from],line[to],(.5f*s.length-start)/(end-start))-s.from;
                        float lateral=Mathf.Abs(delta.x*forward.y-delta.y*forward.x);
                        if(lateral<3||lateral>45)continue;
                        bool known=false;
                        for(int m=main;m<count&&!known;m++)known=path[m].road==id&&path[m].a==from;
                        if(!known)AddSegment(path,ref count,id,from,to,s.at+start,true);
                    }
                }
            }
        }
        // Walk on from point 'index' (reached from 'previous'), keeping to the
        // same street where it can. way is +1 ahead of the player, -1 behind.
        void TraceOn(StreamSegment[] path,ref int count,int id,int index,int previous,float travelled,int way){
            float limit=way>0?StreamAhead:StreamBehind;
            for(int guard=0;guard<StreamSegments&&travelled<limit&&count<StreamSegments;guard++){
                var road=data.roads[id];
                var p=road.points[index];
                var incoming=(p-road.points[previous]).normalized;
                int node=NodeAt(p);
                if(node<0)return;
                var here=roadNodes[node];
                int nextRoad=-1,nextFrom=0,nextTo=0;float score=float.NegativeInfinity;
                for(int k=here.first;k<here.first+here.count;k++){
                    var link=roadLinks[k];
                    var other=data.roads[link.road];
                    for(int s=-1;s<=1;s+=2){
                        int next=link.index+s;
                        if(next<0||next>=other.points.Length||data.controls.direction[link.road]==(way>0?-s:s))continue;
                        float dot=Vector2.Dot(incoming,(other.points[next]-other.points[link.index]).normalized);
                        if(dot<.45f)continue;
                        float value=dot+(other.name==road.name?.3f:0)+(other.type>=3?.1f:0);
                        if(value>score){score=value;nextRoad=link.road;nextFrom=link.index;nextTo=next;}
                    }
                }
                if(nextRoad<0)return;
                float length=Vector2.Distance(data.roads[nextRoad].points[nextFrom],data.roads[nextRoad].points[nextTo]);
                // Segments are stored pointing the way the player is heading.
                if(way>0)AddSegment(path,ref count,nextRoad,nextFrom,nextTo,travelled);
                else AddSegment(path,ref count,nextRoad,nextTo,nextFrom,-travelled-length);
                travelled+=length;id=nextRoad;previous=nextFrom;index=nextTo;
            }
        }
        bool trafficNone;   // probe only: Valley.TrafficCap is written over every second
        int StreamTarget(int density)=>StreamTargetFor(density,streamPath,streamCount,streamType,out streamWantOwn,out streamWantOncoming);
        int StreamTargetFor(int density,StreamSegment[] path,int count,int type,out int wantOwn,out int wantOncoming){
            wantOwn=wantOncoming=0;
            if(trafficNone)return 0;
            if(count>0&&type>=2){
                float f=HourFactor(Valley.Hour)*Mathf.Clamp01(Valley.Quality);
                f*=Rush(Valley.Hour);
                int want=Mathf.RoundToInt((type>=3?StreetLife?11:9:3)*f);
                for(int k=0;k<count;k++){
                    ref var s=ref path[k];
                    int legal=data.controls.direction[s.road]*(s.b-s.a);
                    if(legal>=0)wantOwn=want;
                    if(legal<=0)wantOncoming=want;
                }
            }
            int wanted=wantOwn+wantOncoming;
            return wanted==0?density:Mathf.Min(LiveCars,Mathf.Max(density,wanted+5));
        }
        // Which cars are on the traced road, and how far along it.
        // Whoever stands still is caught up from behind: those cars are arriving, not left behind.
        bool Standing71=>walking||Mathf.Abs(speed)<6;
        void SurveyStream(){
            streamOwn=streamOncoming=0;
            for(int i=0;i<traffic.Count;i++){
                var car=traffic[i];
                car.inStream=false;
                float nearest=8*8;
                for(int k=0;k<streamCount;k++){
                    ref var s=ref streamPath[k];
                    if(s.road!=car.road.id)continue;
                    var span=s.to-s.from;
                    float t=Mathf.Clamp01(Vector2.Dot(car.lane-s.from,span)/Mathf.Max(.0001f,span.sqrMagnitude));
                    float d=(s.from+span*t-car.lane).sqrMagnitude;
                    if(d>=nearest)continue;
                    nearest=d;car.inStream=true;car.corridorAt=s.at+t*s.length;car.sameWay=Vector2.Dot(span,car.forward)>0;
                }
                if(!car.inStream)continue;
                if(car.sameWay){if(car.corridorAt>(Standing71?-112:-80)&&car.corridorAt<290)streamOwn++;}
                else if(car.corridorAt>-5&&car.corridorAt<StreamAhead)streamOncoming++;
            }
        }
        Neighbor StreamSpawn(float at,bool same,bool prefill){
            for(int k=0;k<streamCount;k++){
                ref var s=ref streamPath[k];
                if(at<s.at||at>s.at+s.length||s.length<1)continue;
                var road=data.roads[s.road];
                if(road.type<2)continue;
                int to=same?s.b:s.a,step=same?s.b-s.a:s.a-s.b;
                int only=data.controls.direction[road.id];
                if(only!=0&&only!=step)continue;
                var car=SpawnAt(road,step,to,Vector2.Lerp(s.from,s.to,(at-s.at)/s.length),prefill,true);
                if(car==null)continue;
                car.inStream=true;car.sameWay=same;car.corridorAt=at;
                car.speed=car.startSpeed=prefill?9:11;
                return car;
            }
            return null;
        }
        // After a teleport: both directions already busy, spaced along the road.
        void StreamFill(){
            if(streamCount==0)return;
            for(int i=0;i<Mathf.Max(streamWantOwn,streamWantOncoming);i++)for(int side=0;side<2;side++){
                bool same=side==0;
                int want=same?streamWantOwn:streamWantOncoming;
                if(i>=want)continue;
                float first=same?24:18,gap=(same?250f:280f)/want;
                for(int attempt=0;attempt<4;attempt++)
                    if(StreamSpawn(first+gap*i+Valley.Hash01(++streamDraw,side)*gap*.45f+attempt*7,same,true)!=null)break;
            }
            // One or two behind, for a look over the shoulder.
            if(streamWantOwn>2)StreamSpawn(-60,true,true);
        }
        void StreamStep(float dt){
            if((streamClock-=dt)>0)return;
            streamClock=.25f;
            TraceStream();
            SurveyStream();
            int own=Mathf.Max(0,streamWantOwn-streamOwn),oncoming=Mathf.Max(0,streamWantOncoming-streamOncoming);
            streamShort=own+oncoming;
            if(streamShort==0)return;
            // Make room: take away cars that are out of sight and off the stream,
            // or have passed and will not be seen again.
            for(int i=traffic.Count-1;i>=0&&traffic.Count+streamShort>trafficTarget;i--){
                var car=traffic[i];
                if(car.bus30Leg>=0||car.ride14||car.life21!=0||car.manners22.call505!=null||car.inStream&&!(car.corridorAt<(Standing71&&car.sameWay?-112:-45)))continue;
                if((car.lane-player).sqrMagnitude<70*70||coop16On&&(Coop16Nearest2(car.lane)<290*290||Coop29Keeps(car.lane))||Valley.Visible(data.spans.Position(car.lane,car.deck,.9f),5))continue;
                traffic.RemoveAt(i);retiredCars++;
            }
            for(int side=0;side<2;side++){
                bool same=(side==0)==(own>=oncoming);
                if((same?own:oncoming)==0)continue;
                // Oncoming cars come toward the player, so they start well up the road.
                for(int attempt=0;attempt<8;attempt++){
                    // A straight road hides nothing short of the far distance.
                    float at=Mathf.Lerp(attempt<3?same?75:100:HiddenBeyond+3,StreamAhead-10,Valley.Hash01(++streamDraw,977));
                    if(same&&attempt<4&&Standing71)at=-75-32*Valley.Hash01(streamDraw,978);
                    if(StreamSpawn(at,same,false)!=null)break;
                }
            }
        }
        // Cars ahead going the player's way settle near the player's pace, so
        // the road in front does not empty itself.
        float StreamPace(Neighbor car,float free){
            if(walking||Mathf.Abs(speed)<6||!car.inStream||!car.sameWay||streamType<3||car.corridorAt<40)return free;
            float mine=Mathf.Abs(speed);
            return Mathf.Min(free,Mathf.Max(6,car.corridorAt>150?mine-6:car.corridorAt>90?mine-3:mine+.5f));
        }
    }
}
