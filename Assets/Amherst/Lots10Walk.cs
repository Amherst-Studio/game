using UnityEngine;

namespace Amherst
{
    // Feet on the kerbed islands of the shop lots. The tyres have their own boxes there (Lots10).
    public sealed partial class Neighborhood
    {
        float Lots10Walk(Vector2 p,float ground,float top){
            var lots=lots10;
            if(lots==null||!lots.islands.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/Lots10.IslandBin),Mathf.FloorToInt(p.y/Lots10.IslandBin)),out var list))return top;
            for(int k=0;k<list.Count;k++){
                var r=list[k];
                float dx=p.x-r.p.x,dy=p.y-r.p.y,cos=Mathf.Cos(r.a),sin=Mathf.Sin(r.a);
                float along=r.b*.5f-Mathf.Abs(dx*cos+dy*sin),across=r.c*.5f-Mathf.Abs(dy*cos-dx*sin);
                // The outline has its corners cut at 55 cm.
                if(along<0||across<0||along+across<.55f)continue;
                top=Mathf.Max(top,ground+.14f);
            }
            return top;
        }
    }
}
