using System;
using System.Collections.Generic;
using UnityEngine;
using Timer68=System.Diagnostics.Stopwatch;

namespace Amherst {
    sealed partial class FabricReader {
        struct Edge68 {
            internal Vector3 mid68,out68;
            internal float span68,top68;
            internal bool sided68;
        }
        sealed class Lot68 {
            internal readonly List<Edge68> walls68=new(),eaves68=new(),caps68=new();
            internal readonly List<Bounds> stops68=new(),openings68=new(),slopes68=new();
            internal FabricBuilding source68;
            internal readonly List<(Vector3 p,float r)> decks68=new();
            internal readonly List<Vector3> mouths68=new();
            internal Vector3 lamp68,front68;
            internal bool porch158Sconce;
            internal bool metered68,cooled68,vented68;
            static void ClearList68<T>(List<T> list){
                list.Clear();
                if(list.Capacity>8192)list.Capacity=0;
            }
            internal void Reset68(FabricBuilding source){
                ClearList68(walls68);ClearList68(eaves68);ClearList68(caps68);
                ClearList68(stops68);ClearList68(openings68);ClearList68(slopes68);
                ClearList68(decks68);ClearList68(mouths68);
                source68=source;
                lamp68=default;front68=default;
                porch158Sconce=false;
                metered68=cooled68=vented68=false;
            }
        }
        // Per-reader scratch reused across near cells so Shell68 avoids regrowing eight lists per building.
        readonly List<Lot68> lotPool68=new();
        Lot68[] lots68;
        Vector3 origin68;

        static readonly Vector2[] protected68={
            new(-230,1610),new(-1000,260),new(-486,1560),new(-1030,-1662),new(-881.9f,1034.2f),
            new(-795,875),new(-383,1120),new(-641,674),new(-971,1328),new(-158,1645),new(-64,1222),
            new(-471,471),new(252,182),new(-414,-183),new(-562,1095),new(-293,1404)
        };
        static bool Skip68(FabricBuilding b){
            if(b.left)return true;
            var box=new Rect(b.lo,b.hi-b.lo);
            bool Near68(Vector2 p,float distance){
                var d=p-box.center;
                return Mathf.Abs(d.x)<box.width*.5f+distance&&Mathf.Abs(d.y)<box.height*.5f+distance;
            }
            foreach(var p in Factions28Page.Centre)if(Near68(p,34))return true;
            if(Near68(Heist29Page.Centre,38))return true;
            for(int i=0;i<protected68.Length;i++)if(Near68(protected68[i],i<2?40:13))return true;
            return false;
        }
        void Begin68(FabricBuilt built,FabricCell cell){
            long began68=Timer68.GetTimestamp();
            origin68=new Vector3(built.cell.x*144+72,0,-built.cell.y*144-72);
            if(lots68==null||lots68.Length<cell.count)lots68=new Lot68[cell.count];
            else if(lots68.Length>cell.count)Array.Clear(lots68,cell.count,lots68.Length-cell.count);
            int used=0;
            for(int i=0;i<cell.count;i++){
                var b=set.buildings[cell.first+i];
                if(Skip68(b)){lots68[i]=null;continue;}
                if(used==lotPool68.Count)lotPool68.Add(new Lot68());
                var lot=lotPool68[used++];
                lot.Reset68(b);
                lots68[i]=lot;
            }
            built.houses68=new Page68();
            built.houses68.ticks68=Timer68.GetTimestamp()-began68;
        }
        // Read triangles before paint grouping erases the building boundaries.
        void Shell68(FabricBuilt built,int index,string slot,float baseY,int first,int count){
            var lot=lots68[index];if(lot==null)return;
            long t=Timer68.GetTimestamp();
            bool roof=slot.StartsWith("roof_",StringComparison.Ordinal);
            bool sided=slot=="clapboard"||slot=="wall_shingle"||slot=="board_batten";
            bool wall=sided||slot=="brick"||slot=="stucco"||slot=="block"||slot=="concrete";
            bool paint=slot=="paint"||slot=="metal";
            bool glass=slot=="glass"||slot=="lit_glass";
            var v=built.vertices;var ix=built.indices;
            for(int i=first;i+2<first+count;i+=3){
                var vert=v[(int)ix[i]];
                int up=(sbyte)(vert.normal>>8);
                var a=vert.position;var b=v[(int)ix[i+1]].position;var c=v[(int)ix[i+2]].position;
                if(roof&&up==127&&a.y-baseY>2.8f&&a.y==b.y&&a.y==c.y){
                    float x=(b-c).magnitude,y=(a-c).magnitude,z=(a-b).magnitude,sum=x+y+z;
                    float radius=Vector3.Cross(b-a,c-a).magnitude/Mathf.Max(.01f,sum);
                    if(radius>2.22f)lot.decks68.Add(((a*x+b*y+c*z)/sum,radius));
                    continue;
                }
                if(up==127&&a.y-baseY>3&&i+5<first+count&&ix[i]==ix[i+3]&&ix[i+1]==ix[i+5]){
                    if(paint){
                        var rgb=set.palette[FabricVertex.Colour(vert.at)];
                        int color=rgb.r<<16|rgb.g<<8|rgb.b;
                        if((color==0x2a2725||color==0x77797c)&&Mathf.Abs((a-b).magnitude-(color==0x2a2725?.32527f:.25456f))<.015f)
                            lot.mouths68.Add((a+b)*.5f+Vector3.up*(color==0x2a2725?.07f:0));
                    }
                    if(wall||slot=="stone"||slot=="metal"){
                        var u=c-a;var w=b-c;if(u.sqrMagnitude<w.sqrMagnitude)(u,w)=(w,u);
                        if(u.sqrMagnitude>9&&w.sqrMagnitude>.006f&&w.sqrMagnitude<.1225f&&Mathf.Abs(Vector3.Dot(u.normalized,w.normalized))<.02f)
                            lot.caps68.Add(new Edge68{mid68=(a+b)*.5f,out68=w.normalized,span68=u.magnitude,top68=w.magnitude});
                    }
                }
                if(a.y>c.y)(a,c)=(c,a);
                if(b.y>c.y)(b,c)=(c,b);
                if(Mathf.Abs(a.y-b.y)<.012f&&(a-b).sqrMagnitude>4&&c.y-a.y>.15f){
                    var face=Vector3.Cross(b-a,Vector3.up).normalized;
                    if(roof&&up>20&&up<127){
                        var slope=new Bounds(a,Vector3.zero);slope.Encapsulate(b);slope.Encapsulate(c);
                        lot.slopes68.Add(slope);
                        if(Vector3.Dot(face,c-a)>0)face=-face;
                        lot.eaves68.Add(new Edge68{mid68=(a+b)*.5f,out68=face,span68=(b-a).magnitude});
                        continue;
                    }
                    if(wall&&up==0&&c.y-a.y>1.95f){
                        if(Vector3.Dot(face,new Vector3((sbyte)vert.normal,0,(sbyte)(vert.normal>>16)))<0)face=-face;
                        lot.walls68.Add(new Edge68{mid68=(a+b)*.5f,out68=face,span68=(b-a).magnitude,top68=c.y,sided68=sided});
                    }
                }
                if(roof){
                    if(up>0&&up<127){
                        var slope=new Bounds(a,Vector3.zero);slope.Encapsulate(b);slope.Encapsulate(c);
                        lot.slopes68.Add(slope);
                    }
                    continue;
                }
                // Trim, glazing and equipment also occur baked into the shell.
                if(up==0||up==127){
                    var box=new Bounds(a,Vector3.zero);box.Encapsulate(b);box.Encapsulate(c);
                    if(box.size.sqrMagnitude>.012f&&(!wall||up==127||box.size.y<1.95f))
                        lot.stops68.Add(box);
                    if(glass&&up==0)lot.openings68.Add(box);
                }
            }
            built.houses68.ticks68+=Timer68.GetTimestamp()-t;
        }
        readonly Dictionary<FabricKit,Bounds> sizes68=new();
        void Kit68(int index,FabricKit piece,Matrix4x4 pose,float[] datum){
            var lot=lots68[index];if(lot==null)return;
            var p=(Vector3)pose.GetColumn(3)-origin68;
            var right=(Vector3)pose.GetColumn(0);
            float width=piece.width*right.magnitude;
            string name=piece.name;
            if(name.StartsWith("door_",StringComparison.Ordinal)&&!homeDoors.Contains(index)&&p.y-datum[index]<2.6f&&name!="door_patio"){
                lot.front68=-((Vector3)pose.GetColumn(2)).normalized;
                lot.lamp68=p+right.normalized*(width*.5f+.24f)+Vector3.up*2.02f+lot.front68*.16f;
            }
            if(name.StartsWith("chimney_",StringComparison.Ordinal)){
                var mouth=name=="chimney_wide"?new Vector3(.30f,1.82f,0):Vector3.up*(name=="chimney_metal"?1.35f:1.90f);
                lot.mouths68.Add(pose.MultiplyPoint3x4(mouth)-origin68);
            }
            if(!sizes68.TryGetValue(piece,out var local)){
                var verts=piece.lods[0].position;
                if(verts.Length==0)return;
                local=new Bounds(verts[0],Vector3.zero);
                foreach(var vertex in verts)local.Encapsulate(vertex);
                sizes68.Add(piece,local);
            }
            Vector3 Abs68(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
            var size=Abs68(right)*local.size.x+Vector3.up*(local.size.y*pose.m11)+Abs68(pose.GetColumn(2))*local.size.z;
            var box=new Bounds(p+pose.MultiplyVector(local.center),size);
            lot.stops68.Add(box);
            if(HomeGlazed(name)||name.StartsWith("door_",StringComparison.Ordinal)||name.StartsWith("garage_",StringComparison.Ordinal))
                lot.openings68.Add(box);
        }
        void Finish68(FabricBuilt built,FabricCell cell){
            long t=Timer68.GetTimestamp();
            page68=built.houses68;
            try{
                for(int i=0;i<cell.count;i++){
                    var lot=lots68[i];if(lot==null)continue;
                    current68=lot;
                    int id=cell.first+i;
                    float roll=Valley.Hash01(id,68);
                    foreach(var e in lot.eaves68){
                        foreach(var wall in lot.walls68){
                            if(Vector3.Dot(e.out68,wall.out68)<.9998f||Mathf.Abs(e.mid68.y-wall.top68)>.35f)continue;
                            float depth=Vector3.Dot(e.mid68-wall.mid68,wall.out68);
                            if(depth<.035f||depth>.72f)continue;
                            var axis=Vector3.Cross(Vector3.up,wall.out68);
                            float shift=Vector3.Dot(e.mid68-wall.mid68,axis);
                            float left=Mathf.Max(-wall.span68*.5f,shift-e.span68*.5f);
                            float right=Mathf.Min(wall.span68*.5f,shift+e.span68*.5f);
                            if(right-left<2.1f)continue;
                            Eave68(lot,wall,e.mid68.y,depth,left,right,roll);
                            break;
                        }
                    }
                    if(lot.front68!=default&&!lot.porch158Sconce)Door68(lot,id,built,i);
                    foreach(var p in lot.mouths68)Chimney68(p);
                    Deck68(lot,roll);
                    CheckPart68();current68=null;
                }
            }finally{
                page68.ticks68+=Timer68.GetTimestamp()-t;
                if(lots68!=null){
                    for(int i=0;i<cell.count;i++){
                        if(lots68[i]!=null)lots68[i].source68=null;
                        lots68[i]=null;
                    }
                }
                current68=null;page68=null;batch68=null;
            }
        }
    }
}
