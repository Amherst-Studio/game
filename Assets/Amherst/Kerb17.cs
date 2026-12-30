using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Higher curbs, so that streets read as narrower. The curbs and walks are baked into the map; while a tile is read,
    // everything that stands a little above the ground beside a road is lifted by a share of its own height: curb, walk
    // and the feet of posts together, so nothing comes apart. The usual 6 cm become 11, a full 15 cm curb gains 5.
    // The lift ends 5 m from the asphalt, where the doors begin.
    // Walkers and wheels follow by themselves, because they stand on the same triangles.
    static class Kerb17
    {
        const float Full=2.2f,End=5;            // metres from the edge of the road
        const float High=.24f;                  // height above the ground from which nothing moves
        internal const int Grid=16;             // metres of a search square
        static readonly object gate=new object();
        static WorldData known;
        static Dictionary<Vector2Int,List<(WorldData.Road road,int index)>> near;
        internal static int Lifted;internal static double Sum,Before;     // for the log of a test run

        // Every piece of road, in squares, once for the whole map. A tile's own list ends at its border and would leave a step there.
        internal static Dictionary<Vector2Int,List<(WorldData.Road road,int index)>> Index(WorldData data){
            lock(gate){
                if(known==data)return near;
                var made=new Dictionary<Vector2Int,List<(WorldData.Road,int)>>(32768);
                foreach(var road in data.roads)for(int i=1;i<road.points.Length;i++){
                    Vector2 a=road.points[i-1],b=road.points[i];
                    float reach=Mathf.Max(WorldData.HalfRoad(road,i,0),WorldData.HalfRoad(road,i,1))+End+1.5f;
                    int x0=Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach)/Grid),x1=Mathf.FloorToInt((Mathf.Max(a.x,b.x)+reach)/Grid);
                    int y0=Mathf.FloorToInt((Mathf.Min(a.y,b.y)-reach)/Grid),y1=Mathf.FloorToInt((Mathf.Max(a.y,b.y)+reach)/Grid);
                    for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++){
                        // Long slanted pieces touch few of the squares in their box.
                        var middle=new Vector2((x+.5f)*Grid,(y+.5f)*Grid);
                        if(Away(middle,a,b,out _)>reach+Grid*.7072f)continue;
                        var key=new Vector2Int(x,y);
                        if(!made.TryGetValue(key,out var list))made[key]=list=new List<(WorldData.Road,int)>(8);
                        list.Add((road,i));
                    }
                }
                near=made;known=data;
                return made;
            }
        }
        internal static float Away(Vector2 p,Vector2 a,Vector2 b,out float t){
            var ab=b-a;
            t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));
            return (a+ab*t-p).magnitude;
        }
        static float Edge(Vector2 p){
            if(!near.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/Grid),Mathf.FloorToInt(p.y/Grid)),out var list))return End+1;
            float best=End+1;
            foreach(var (road,i) in list){
                float d=Away(p,road.points[i-1],road.points[i],out float t);
                best=Mathf.Min(best,d-WorldData.HalfRoad(road,i,t));
            }
            return best;
        }
        // The downtown covers were baked level. Seat all three rims and the bars on the road grade.
        static void Seat124Covers(Vector3[] v,int count,WorldData data){
            const int rim=22*2*3,cover=3*rim+9*12*3;
            for(int i=0;i+cover<=count;i+=3){
                var p=v[i];
                // The three concentric rims start at radii 395, 355 and 322 mm.
                if(v[i+1].y!=p.y||Mathf.Abs(v[i+2].y-p.y-.026f)>.0001f||
                    Mathf.Abs(v[i+rim].z-p.z-.04f)>.0002f||
                    Mathf.Abs(v[i+2*rim].z-p.z-.073f)>.0002f||
                    Mathf.Abs(v[i+3*rim].y-p.y-.042f)>.0001f)continue;
                for(int j=i;j<i+cover;j++){
                    var point=v[j];
                    float road=data.Height(new Vector2(point.x,-point.z));
                    // Keep the lip above paint and the highest bar below the curb lift.
                    v[j].y=road+.004f+(point.y-p.y-.026f)*.5f;
                }
                i+=cover-3;
            }
        }
        // The distance is worked out on a one-metre lattice of the whole map and is the same from both sides of a tile's border.
        internal static void Raise(Vector3[] v,int count,WorldData data,Vector2Int cell){
            Index(data);
            if(cell.x==-3&&(cell.y==10||cell.y==11))Seat124Covers(v,count,data);
            const int side=(int)WorldData.Size+17;
            var origin=WorldData.Origin(cell)-Vector2.one*8;
            var away=new float[side*side];                // distance + 1000 once known
            float At(int x,int y){
                float d=away[y*side+x];
                if(d==0)away[y*side+x]=d=Edge(origin+new Vector2(x,y))+1000;
                return d-1000;
            }
            int lifted=0;double sum=0,before=0;
            for(int i=0;i<count;i++){
                var map=new Vector2(v[i].x,-v[i].z);
                var q=map-origin;
                if(q.x<0||q.y<0||q.x>=side-1||q.y>=side-1)continue;
                int x=(int)q.x,y=(int)q.y;float fx=q.x-x,fy=q.y-y;
                float edge=At(x,y);
                if(edge>End+2)continue;
                float up=v[i].y-data.Height(map);
                if(up<=.015f||up>=High)continue;
                // Eastman Lane's drain was baked on a 6 cm plinth. Leave the adjoining curb intact.
                if(up>=.062f&&up<=.074f&&(map-new Vector2(-914.055f,-611.093f)).sqrMagnitude<.54f*.54f){
                    v[i].y-=.059f;
                    continue;
                }
                edge=Mathf.Lerp(Mathf.Lerp(edge,At(x+1,y),fx),Mathf.Lerp(At(x,y+1),At(x+1,y+1),fx),fy);
                // Thin paving, such as a crossing of pavers, needs clearance and not a second curb.
                float add=up*(1-up/High)*Mathf.SmoothStep(0,1,(up-.025f)/.025f)*(1-Mathf.SmoothStep(0,1,(edge-Full)/(End-Full)));
                if(add<=0)continue;
                v[i].y+=add;
                if(up>.05f&&up<=.17f&&edge<.6f){lifted++;sum+=add;before+=up;}
            }
            if(Valley.Testing)lock(gate){Lifted+=lifted;Sum+=sum;Before+=before;}
        }
        // The curb lift exposes a tall, shaded slab edge above the grass.
        // Return the concrete to grade without changing the walkable triangles.
        [ThreadStatic] static Dictionary<(Vector3 a,Vector3 b),int> view139Rim;
        [ThreadStatic] static Dictionary<Vector3,Vector3> view139Feet;
        [ThreadStatic] static List<(Vector3 a,Vector3 b,int group)> view139Sides;
        internal static void View139Return(Neighborhood.SurfaceBuffers mesh,WorldData data){
            if(mesh.groups[12].Count==0&&mesh.groups[22].Count==0)return;
            var rim=view139Rim??=new();
            rim.Clear();
            void Outline(int group){
                var top=mesh.groups[group];
                for(int i=0;i<top.Count;i+=3){
                    if(mesh.normals[top[i]].y<.92f)continue;
                    for(int j=0;j<3;j++){
                        var a=mesh.vertices[top[i+j]];var b=mesh.vertices[top[i+(j+1)%3]];
                        if(!rim.Remove((b,a)))rim[(a,b)]=group;
                    }
                }
            }
            Outline(12);
            Outline(22);
            var sides=view139Sides??=new();
            sides.Clear();
            var feet=view139Feet??=new();
            feet.Clear();
            static Vector2 Map(Vector3 p)=>new(p.x,-p.z);
            void Join(Vector3 p,Vector3 outward){
                feet.TryGetValue(p,out var sum);
                feet[p]=sum+outward;
            }
            foreach(var entry in rim){
                var (a,b)=entry.Key;
                float road=Edge(Map((a+b)*.5f));
                if(road<.25f||road>End)continue;
                float h=a.y-data.Height(Map(a)),k=b.y-data.Height(Map(b));
                if(Mathf.Min(h,k)<.018f||Mathf.Max(h,k)>.26f)continue;
                var outward=Vector3.Cross(b-a,Vector3.up).normalized;
                Join(a,outward);Join(b,outward);
                sides.Add((a,b,entry.Value));
            }
            if(feet.Count==0)return;
            Vector3 Toe(Vector3 p,Vector3 direction){
                var q=p+direction.normalized*Mathf.Min(.14f,p.y-data.Height(Map(p)));
                q.y=data.Height(Map(q))-.028f;
                return q;
            }
            void Triangle(int group,Vector3 a,Vector3 b,Vector3 c){
                var normal=Vector3.Cross(b-a,c-a).normalized;
                int i=mesh.vertexCount;
                mesh.vertices[i]=a;mesh.vertices[i+1]=b;mesh.vertices[i+2]=c;
                for(int j=i;j<i+3;j++){
                    mesh.normals[j]=normal;
                    mesh.uv[j]=Map(mesh.vertices[j])/3.6f;
                    mesh.groups[group].Add(j);
                }
                mesh.vertexCount+=3;
            }
            foreach(var (a,b,group) in sides){
                if(mesh.vertexCount+6>mesh.vertices.Length){
                    int size=mesh.vertexCount+Math.Max(384,mesh.vertexCount/4);
                    Array.Resize(ref mesh.vertices,size);
                    Array.Resize(ref mesh.normals,size);
                    Array.Resize(ref mesh.uv,size);
                }
                var c=Toe(a,feet[a]);var d=Toe(b,feet[b]);
                Triangle(group,a,c,b);Triangle(group,b,c,d);
            }
        }
        internal static string Line()=>Lifted==0?"AMHERST kerb17 nothing lifted":FormattableString.Invariant(
            $"AMHERST kerb17 {Lifted} curb points, {Before/Lifted*100:F1} cm high before, {(Before+Sum)/Lifted*100:F1} cm now");
    }
}
