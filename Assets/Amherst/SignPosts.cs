using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst {
    // The posts of street names, speed limits and one-way plates were placed before the streets got their surveyed
    // widths. Whatever now stands on the asphalt steps back behind the nearest curb. Runs once, while the town data load.
    public sealed partial class Streets {
        internal void MovePosts(Func<Vector2,bool,Vector2> stand){
            var names=new List<JArray>();var limits=new List<JArray>();var arrows=new List<JArray>();
            foreach(var d in network.Values){
                names.AddRange(d.streets);limits.AddRange(d.limits);arrows.AddRange(d.oneWay);
                d.streets.Clear();d.limits.Clear();d.oneWay.Clear();
            }
            District Home(JArray row,bool corner){
                var to=stand(ReadPair(row,0),corner);
                row[0]=to.x;row[1]=to.y;
                var key=WorldData.Cell(to);
                if(!network.TryGetValue(key,out var d))network[key]=d=new District();
                return d;
            }
            foreach(var row in names)Home(row,true).streets.Add(row);
            foreach(var row in limits)Home(row,false).limits.Add(row);
            foreach(var row in arrows)Home(row,false).oneWay.Add(row);
        }
    }
    public sealed partial class WorldData {
        internal int postsMoved,postsLeft;
        void PostsOffRoads(){
            const int Side=48;
            var near=new Dictionary<Vector2Int,List<(int road,int end)>>();
            static Vector2Int Square(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x/Side),Mathf.FloorToInt(p.y/Side));
            foreach(var r in roads){
                if(r.type<=0)continue;      // drives and footways: a post may stand beside them as mapped
                for(int i=1;i<r.points.Length;i++){
                    float reach=Mathf.Max(HalfWidth(r,i,0),HalfWidth(r,i,1))+3;
                    var out_=new Vector2(reach,reach);
                    var lo=Square(Vector2.Min(r.points[i-1],r.points[i])-out_);
                    var hi=Square(Vector2.Max(r.points[i-1],r.points[i])+out_);
                    for(int y=lo.y;y<=hi.y;y++)for(int x=lo.x;x<=hi.x;x++){
                        var key=new Vector2Int(x,y);
                        if(!near.TryGetValue(key,out var list))near[key]=list=new List<(int,int)>();
                        list.Add((r.id,i));
                    }
                }
            }
            // How far the point lies inside the margin of the worst street, and the way out of it.
            float Inside(Vector2 p,float margin,out Vector2 way){
                way=default;float worst=0;
                if(!near.TryGetValue(Square(p),out var list))return 0;
                foreach(var (road,end) in list){
                    var r=roads[road];
                    Vector2 a=r.points[end-1],ab=r.points[end]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    var off=p-(a+ab*t);
                    float gap=off.magnitude,deep=HalfWidth(r,end,t)+margin-gap;
                    if(deep<=worst)continue;
                    worst=deep;
                    way=gap>.05f?off/gap:new Vector2(-ab.y,ab.x).normalized;
                }
                return worst;
            }
            // The curb of a street corner is an arc. How far the point lies on the asphalt in front of it, and the way out.
            float Curve(Vector2 p,out Vector2 way){
                const float Radius=9,Behind=.5f;
                way=default;float worst=0;
                if(!near.TryGetValue(Square(p),out var list))return 0;
                var sides=new List<(float gap,Vector2 way)>();
                foreach(var (road,end) in list){
                    var r=roads[road];
                    Vector2 a=r.points[end-1],ab=r.points[end]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                    var off=p-(a+ab*t);
                    float gap=off.magnitude-HalfWidth(r,end,t);
                    if(gap>=0&&gap<Radius)sides.Add((gap,off.normalized));
                }
                for(int i=0;i<sides.Count;i++)for(int k=0;k<i;k++){
                    if(Mathf.Abs(Vector2.Dot(sides[i].way,sides[k].way))>.5f)continue;       // one street, or two in a line
                    float deep=new Vector2(Radius-sides[i].gap,Radius-sides[k].gap).magnitude-(Radius-Behind);
                    if(deep<=worst)continue;
                    worst=deep;way=(sides[i].way+sides[k].way).normalized;
                }
                return worst;
            }
            controls.MovePosts((p,corner)=>{
                if(Inside(p,.1f,out _)<=0&&(!corner||Curve(p,out _)<=0))return p;
                var q=p;
                for(int k=0;k<32;k++){
                    float deep=Inside(q,.7f,out var way);
                    if(deep<.02f&&corner)deep=Curve(q,out way);
                    if(deep<.02f)break;
                    q+=way*deep;
                }
                if(Inside(q,.1f,out _)>0||(q-p).magnitude>14){postsLeft++;return p;}
                postsMoved++;
                return q;
            });
        }
    }
}
