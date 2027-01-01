#if AMHERST_TESTS
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class HadleyTouch425:MonoBehaviour{
            internal readonly HashSet<Collider> walls=new HashSet<Collider>();
            internal bool touched;
            void OnCollisionEnter(Collision c)=>touched|=walls.Contains(c.collider);
            void OnCollisionStay(Collision c)=>touched|=walls.Contains(c.collider);
        }

        // Match the original polygon even if a build omitted its physics pieces.
        static int HadleyEdge425(Vector2[] polygon,Vector2 point){
            if(polygon==null)return -1;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){
                var edge=polygon[i]-polygon[j];
                var offset=point-polygon[j];
                float t=Vector2.Dot(offset,edge)/Mathf.Max(.0001f,edge.sqrMagnitude);
                if(t>=0&&t<=1&&(offset-t*edge).sqrMagnitude<.01f)return i;
            }
            return -1;
        }

        static float HadleyCorners425(Solid8Shape a,Solid8Shape b){
            var x=a.axis*a.hx;
            var z=new Vector2(-a.axis.y,a.axis.x)*a.hz;
            float gap=float.PositiveInfinity;
            for(int i=0;i<4;i++)
                gap=Mathf.Min(gap,b.Distance(a.c+((i&1)==0?x:-x)+((i&2)==0?z:-z),out _));
            return gap;
        }

        IEnumerator Hadley425Probe(){
            while(!ready||Valley.Frame<30||solid8==null)yield return null;
            var a=new Vector2(-2791.245f,3418.382f);
            var b=new Vector2(-2799.250f,3417.502f);
            var east=new Vector2(.994016f,.109233f).normalized;
            var middle=(a+b)*.5f;
            var key=new Vector2Int(-20,23);
            Teleport(new Vector2(-2747,3446),0);
            yield return new WaitForSecondsRealtime(2.5f);
            float until=Time.realtimeSinceStartup+45;
            while((town.Queued>0||kerbside!=null&&!kerbside.Idle(player))&&Time.realtimeSinceStartup<until)yield return null;
            Solid8Rebuild(middle,east);
            var houses=town.Houses(key);
            if(houses==null||!solid8.cells.TryGetValue(key,out var cell)){
                Debug.LogError("AMHERST Hadley425 FAIL missing cell (-20,23)");
                yield break;
            }
            var walls=new List<Solid8Shape>();
            void Sample(Vector2 p,Vector2 dir,Vector2 center){
                var line=new StringBuilder($"AMHERST Hadley425 road=2693 cell={key} lane={p:F4} target={center:F4}");
                bool outline=false;
                for(int h=0;h<houses.Count;h++){
                    var poly=houses[h].poly;
                    int edge=HadleyEdge425(poly,center);
                    if(edge<0)continue;
                    outline=true;
                    var from=poly[(edge+poly.Length-1)%poly.Length];
                    var delta=poly[edge]-from;
                    int pieces=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/4));
                    int part=Mathf.Clamp((int)(pieces*Vector2.Dot(center-from,delta)/delta.sqrMagnitude),0,pieces-1);
                    line.Append($" house={h} edge={edge} edgePiece={part}/{pieces} outline=");
                    foreach(var v in poly)line.Append(v.ToString("F4"));
                    foreach(var s in cell.shapes)
                        if(!s.dead&&s.source==Solid8Source.Building&&HadleyEdge425(poly,s.c)>=0&&!walls.Contains(s))walls.Add(s);
                }
                if(!outline)line.Append(" outline=absent");
                int n=solid8.Query(p,3,solid8Found);
                bool found=false;
                float y=data.Height(p);
                for(int i=0;i<cell.shapes.Count;i++){
                    var s=cell.shapes[i];
                    if(s.dead||(s.c-center).sqrMagnitude>.01f)continue;
                    bool queried=System.Array.IndexOf(solid8Found,s,0,n)>=0;
                    bool hit=queried&&s.y1>=y+.3f&&s.y0<=y+1.05f&&Solid8RectHit(s,p,dir,2.045f,.99f);
                    line.Append($" source={s.source} piece={i} center={s.c:F4} axis={s.axis:F6} half=({s.hx:F4},{s.hz:F4}) queried={queried} hit={hit}");
                    if(s.source!=Solid8Source.Building)continue;
                    found=true;
                    if(!walls.Contains(s))walls.Add(s);
                }
                if(!found)line.Append(" source=Building piece=absent");
                line.Append($" gathered={found}");
                Debug.Log(line.ToString());
            }
            Sample(a,east,new Vector2(-2792.134f,3417.323f));
            Sample(b,-east,new Vector2(-2797.975f,3415.087f));

            var touch=chassis.gameObject.AddComponent<HadleyTouch425>();
            // Use the lane sampler's rectangle for clearance and Unity contacts for impacts.
            var car=new Solid8Shape{hx=2.045f,hz=.99f};
            const float target=30/3.6f;
            for(int sign=1;sign>=-1;sign-=2){
                var dir=east*sign;
                var start=middle-dir*13;
                Place(start,WorldData.Heading(dir));
                Solid8Rebuild(start,dir);
                touch.walls.Clear();touch.touched=false;
                foreach(var wall in walls)if(wall.slot>=0){
                    var slot=solid8Pool[Solid8Kind(wall)][wall.slot];
                    if(slot.shape==wall)touch.walls.Add(slot.box);
                }
                speed=target;Engage();
                float closest=float.PositiveInfinity,minimum=target,progress=-13,drift=0,nearestSample=float.PositiveInfinity;
                for(int i=0;i<600&&motoring&&progress<13;i++){
                    Motor(Step,Mathf.Clamp01((target-Drive10Flat)*1.5f),0,false);
                    minimum=Mathf.Min(minimum,Drive10Flat);
                    progress=Vector2.Dot(player-middle,dir);
                    drift=Mathf.Max(drift,Mathf.Abs(Vector2.Dot(player-middle,new Vector2(-dir.y,dir.x))));
                    nearestSample=Mathf.Min(nearestSample,(player-(sign>0?a:b)).magnitude);
                    car.c=player;car.axis=WorldData.Direction(heading);
                    foreach(var wall in walls){
                        if(Solid8RectHit(wall,car.c,car.axis,car.hx,car.hz)){closest=0;break;}
                        closest=Mathf.Min(closest,Mathf.Min(HadleyCorners425(car,wall),HadleyCorners425(wall,car)));
                    }
                }
                string gap=walls.Count==0?"absent":closest.ToString("F4");
                Debug.Log($"AMHERST Hadley425 road=2693 dir={dir:F6} start=30km/h closest_m={gap} sample_error_m={nearestSample:F3} colliders={touch.walls.Count}/{walls.Count} contact={touch.touched} lost_kmh={(target-minimum)*3.6f:F2} passed={progress>=13} along_m={progress:F2} drift_m={drift:F3}");
                ParkPhysics();speed=0;
            }
            Destroy(touch);
        }
    }
}
#endif
