using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst {
    public sealed partial class Homecoming {
        // Independent spacing, lateral offsets, floating point and source of
        // truth from check-ride.mjs. Includes the final bank and deck edits.
        IEnumerator CheckRoadbed(){
            Require(testing&&auditTarget!=null,"offline roadbed test only");
            page=3;mute=true;
            const float step=2.55f;
            int n=0,abrupt=0,main=0,flags=0;
            float peak=0;
            var path=new List<Vector2>();
            using(var audit=new StreamWriter(Path.Combine(TestFolder,"native-grade.csv"))){
                audit.WriteLine("road,offset_m,x,z,station_change_pp,actual_chord_pp");
                foreach(var r in data.roads){
                    if(Array.IndexOf(data.spans.buried,r.id)>=0)continue;
                    path.Clear();
                    float s=.51f;
                    for(int i=1;i<r.points.Length;i++){
                        Vector2 a=r.points[i-1],delta=r.points[i]-a;
                        float d=delta.magnitude;
                        if(d<.001f)continue;
                        for(;s<d;s+=step)path.Add(a+delta*(s/d));
                        s-=d;
                    }
                    for(int side=-1;side<=1;side++){
                        float prev=0,change=0,span=0;
                        Vector2 last=default;
                        for(int i=0;i<path.Count;i++){
                            var f=(path[Math.Min(i+1,path.Count-1)]-path[Math.Max(i-1,0)]).normalized;
                            var p=path[i]+new Vector2(-f.y,f.x)*(1.52f*side);
                            var b=data.spans.ForRoad(p,r.id);
                            float height=b==null?data.Height(p):b.Height(b.Along(p));
                            float dy=height-prev,length=(p-last).magnitude;
                            if(i>=2){
                                float bend=Mathf.Abs(dy-change)*100/step;
                                peak=Mathf.Max(peak,bend);n++;
                                if(r.type>0)main++;
                                if(bend>3){
                                    abrupt++;
                                    if(r.type>0)flags++;
                                    float actual=Mathf.Min(span,length)<.1f?float.NaN:Mathf.Abs(dy/length-change/span)*100;
                                    audit.WriteLine($"{r.id},{side*1.52f:F2},{last.x:F3},{last.y:F3},{bend:F4},{actual:F4}");
                                }
                            }
                            prev=height;change=dy;span=length;last=p;
                        }
                    }
                }
            }
            Debug.Log($"AMHERST final surfaces {n} probes {abrupt} above 3pp peak {peak:F4}pp through and residential {flags}/{main}");
            Require(n>1400000&&main>1100000&&float.IsFinite(peak),"native road coverage");
            Require(peak<3&&abrupt==0,"surface curvature regression "+abrupt+" peak "+peak);
            Require(data.spans.buried.Length==2,"covered spurs");
            foreach(int id in data.spans.buried){
                var tip=data.roads[id].points[1];
                Require(Array.IndexOf(data.Read(Cell(tip)).roadIds,id)<0&&Vector2.Distance(tip,data.Snap(tip))>1&&
                    Vector2.Distance(tip,data.Pin(tip,"test").position)>1,"underground spur "+id);
            }
            float low=data.Height(new Vector2(-1200,-105.8f)),high=data.Height(new Vector2(-1201,-166));
            Require(low<-36.5f&&low>-37.5f&&high-low>10.5f&&high-low<12.5f,"campus height separation");
            Debug.Log($"AMHERST garage approaches Power Plant Rd {low:F2}m Campus Center Way {high:F2}m separation {high-low:F2}m");
            float worst=0;
            int rays=0,queries=0,accelerated=0;
            long oldLinks=0,newLinks=0;
            var seen=new HashSet<Vector2Int>();
            void Inspect(Tile tile,Vector2 p,bool layers=false){
                var a=data.ScanRoads(tile,p,null,layers);var b=data.Nearest(tile,p,null,layers);
                if(a.id!=b.id||!a.point.Equals(b.point)||a.distance!=b.distance||a.width!=b.width||
                   a.name!=b.name||a.type!=b.type||a.heading!=b.heading)
                    Require(false,"different road at "+p.ToString("F5")+" roads "+a.id+" / "+b.id);
                queries++;
            }
            void InspectTiles(){
                foreach(var tile in town.VisibleTiles()){
                    if(!seen.Add(tile.cell)||tile.roadSearch==null)continue;
                    accelerated++;
                    var start=Origin(tile.cell);
                    int count=0;
                    foreach(int id in tile.roadIds)count+=data.roads[id].points.Length-1;
                    foreach(var group in tile.roadSearch){oldLinks+=count;newLinks+=group.Length;}
                    foreach(float t in new[]{0f,12.83f,23.997f}){
                        for(int y=0;y<144;y+=24)for(int x=0;x<144;x+=24)
                            Inspect(tile,start+new Vector2(x+t,y+t));
                    }
                    Inspect(tile,start+new Vector2(-.35f,2));
                    Inspect(tile,start+new Vector2(144,89));
                    foreach(int id in tile.roadIds)foreach(var q in data.roads[id].points)
                        if(Cell(q)==tile.cell)Inspect(tile,q,true);
                }
            }
            using(var contact=new StreamWriter(Path.Combine(TestFolder,"contact.csv"))){
                contact.WriteLine("road,name,samples,worst_m");
                foreach(int id in new[]{539,1435,1415,543,993,765,888,919,2675,2682,565,871,4863,2007,709,578,831,832,1978}){
                    var r=data.roads[id];int count=0;float err=0;
                    Vector2 loaded=new Vector2(float.PositiveInfinity,0);
                    for(int j=1;j<r.points.Length;j++){
                        var p0=r.points[j-1];var delta=r.points[j]-p0;
                        var f=delta.normalized;
                        for(float u=.24f;u<delta.magnitude;u+=1.84f){
                            Vector2 center=p0+f*u;
                            if((loaded-center).sqrMagnitude>100*100){
                                Place(center,Heading(f),1);page=3;
                                Physics.SyncTransforms();loaded=center;InspectTiles();
                            }
                            for(int side=-1;side<=1;side++){
                                Vector2 p=center+new Vector2(-f.y,f.x)*(.92f*side);
                                Inspect(town.Tile(p),p,true);
                                float y=data.Height(p);
                                var start=new Vector3(p.x,y+.28f,-p.y);
                                Require(Physics.Raycast(start,Vector3.down,out var hit,.34f),"road surface missing "+id+" "+p);
                                err=Mathf.Max(err,Mathf.Abs(hit.point.y-y));count++;
                            }
                        }
                    }
                    contact.WriteLine($"{id},{r.name},{count},{err:F6}");contact.Flush();
                    Require(err<.006f&&count>0,"contact error "+id+" "+err);
                    rays+=count;worst=Mathf.Max(worst,err);
                    yield return null;
                }
            }
            // Trace the four eastern entrances across the actual white
            // picket openings. Include the angled south exit at Rolling Ridge.
            int openings=0,gateSamples=0;
            foreach(var (id,reverse) in new[]{(578,false),(831,false),(832,false),(832,true)}){
                var p=data.roads[id].points;
                int i=reverse?p.Length-1:0,hop=reverse?-1:1;
                Vector2 q=p[i];
                Place(q,Heading((p[i+hop]-q).normalized),1);
                page=3;Physics.SyncTransforms();
                float covered=0;
                while(covered<19){
                    var delta=p[i+hop]-p[i];
                    for(float u=0;u<delta.magnitude&&covered+u<19;u+=.2f){
                        var v=p[i]+delta.normalized*u;
                        Require(!town.Blocked(v,.96f),"North gate obstructed "+id+" "+reverse+" at "+v.ToString("F3"));
                        gateSamples++;
                    }
                    covered+=delta.magnitude;i+=hop;
                }
                openings++;yield return null;
            }
            Debug.Log($"AMHERST North Cemetery {openings} entrances, {gateSamples} clear path samples at 0.96 m radius");
            Require(queries>rays&&accelerated>20&&newLinks<oldLinks,"road index coverage");
            Debug.Log($"AMHERST road search passed {queries} exact matches, {accelerated} indexed cells, {newLinks} / {oldLinks} candidates");
            Debug.Log($"AMHERST roadbed passed {rays} contacts on 19 roads worst {worst:F6}m");
        }
    }
}
