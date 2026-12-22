using UnityEngine;
using System.Collections;
namespace Amherst {
    public sealed partial class Homecoming {
        IEnumerator CheckAprons(){
            Require(testing&&auditTarget!=null,"apron test isolation");
            mute=true;
            var c=Aprons.Center;
            var road=data.roads[Aprons.Jeffrey];
            var pts=road.points;
            var start=pts[Aprons.Steps+4];
            Place(start,-Mathf.PI*.5f);
            yield return Settle(18);
            var cell=WorldData.Cell(c);
            var tile=data.Read(cell);
            int Read(Vector2 p){
                Require(WorldData.Cell(p)==cell,"Jeffrey test bounds");
                return tile.aprons[Aprons.At(p-WorldData.Origin(cell))];
            }
            Require(Read(c)>230,"lost central island");
            Require(pts[0]==pts[Aprons.Steps],"open end");
            int samples=0;
            for(int i=0;i<Aprons.Steps;i++){
                var a=pts[i];var b=pts[i+1];var d=(b-a).normalized;
                foreach(float offset in new[]{-1.28f,0,1.28f})for(int k=0;k<12;k++){
                    var p=Vector2.Lerp(a,b,k/12f)+new Vector2(d.y,-d.x)*offset;
                    Require(!town.Blocked(p,.95f),"Jeffrey blockage "+p);
                    Require(Read(p)<203,"loop enters island "+p);
                    Require(town.Street(p,null).id==Aprons.Jeffrey,"road match "+p);
                    samples++;
                }
            }
            foreach(int dest in new[]{5,9,14}){
                var pin=data.Pin(pts[dest],"Jeffrey Lane");
                foreach(bool reverse in new[]{false,true}){
                    var path=reverse?data.Route(pts[dest],data.Pin(start,"East")):data.Route(start,pin);
                    Require(path.Count>=4,"missing Jeffrey route");
                    float min=1000f;
                    for(int k=1;k<path.Count;k++)for(int j=0;j<=12;j++)
                        min=Mathf.Min(min,Vector2.Distance(c,Vector2.Lerp(path[k-1],path[k],j/12f)));
                    Require(min>6.42f,"cut across central planting "+min);
                    Vector2 at=reverse?pts[dest]:start;
                    var guided=new GuidedPath(at,path);
                    int footprint=0;
                    for(int i=0;i<guided.points.Count;i++){
                        var to=guided.points[i];
                        int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(at,to)*8));
                        for(int j=0;j<=count;j++){
                            var p=Vector2.Lerp(at,to,(float)j/count);
                            if((p-c).sqrMagnitude>15*15)continue;
                            float yaw=guided.Yaw(i,Vector2.Distance(p,to));
                            var f=WorldData.Direction(yaw);var r=new Vector2(-f.y,f.x);
                            for(int v=-4;v<=4;v++)for(int u=-1;u<=1;u++){
                                var q=p+(u*.98f)*r+(v*.565f)*f;
                                Require(Read(q)<208,"guided body overlaps planted island "+q);
                                Require(!town.Blocked(q,.04f),"guided body blocked "+q);
                                footprint++;
                            }
                        }
                        at=to;
                    }
                    Require(footprint>400,"short swept footprint check");
                    Debug.Log($"AMHERST Jeffrey pin {dest} reverse {reverse} points {path.Count}, closest to center {min:F2} m, {footprint} body probes");
                }
            }
            Debug.Log($"AMHERST Jeffrey ring passed {samples} clearance samples");
            int decks=0,steps=0,boxes=0,vehicles=0;
            foreach(var where in new[]{start,new Vector2(735,1394),new Vector2(-1801,5811),new Vector2(2269,4473)}){
                Place(where,0);yield return Settle(6);
                var t=data.Read(WorldData.Cell(where));
                foreach(var row in t.instances){
                    int kind=(int)row[0];
                    if(!(kind>=24&&kind<38||kind>=50&&kind<64))continue;
                    var h=new Vector2((float)row[1],(float)row[3]);
                    var address=Vector2Int.RoundToInt(h*10);
                    var fit=data.landings.entries[address];
                    float a=(float)row[4],sz=(float)row[7];
                    var n=new Vector2(-Mathf.Sin(a),Mathf.Cos(a));
                    float lip=sz*(kind>=50?5.91f:7.57f);
                    float top=fit.datum+(kind>=50?.308f:.3205f);
                    void Surface(Vector2 q,float expected){
                        float baseY=data.Height(q);
                        float actual=baseY+town.WalkLift(q);
                        Require(actual>=expected-.012f,"missing landing "+q+" at "+actual+" expected "+expected);
                        Require(actual<Mathf.Max(expected,baseY)+.08f,"wrong landing height "+q);
                    }
                    var front=h+n*(lip-.06f);
                    Require(top>data.Height(front)-.04f,"buried entry "+address);
                    Surface(front,top);decks++;
                    for(int j=0;j<fit.count;j++){
                        Surface(h+n*(lip+(j+.5f)*.307f),top-fit.rise*(j+1));
                        steps++;
                    }
                }
                if(t.garden!=null)foreach(var (id,p,angle) in t.garden.props){
                    Require(town.Blocked(p,.08f),"prop lacks contact "+p);
                    if(id<3)boxes++;else vehicles++;
                }
            }
            Require(decks>=10&&steps>=10&&boxes>=1&&vehicles>=1,"residential sample coverage");
            Debug.Log($"AMHERST checked {decks} landings, {steps} treads, {boxes} posts and {vehicles} parked cars");
        }
    }
}
