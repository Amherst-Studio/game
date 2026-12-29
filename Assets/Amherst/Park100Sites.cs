using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // College paths can be painted in the land raster without a sidewalk survey.
        internal bool Park100Lawn(Vector2 p)
        {
            var tile=Tile(p);
            if(tile==null||Paving(p)>0||HandPaved(p,0))return false;
            var local=p-WorldData.Origin(tile.cell);
            if(Groundwork.Owns(tile.ground,local,out _))return !Groundwork.Paved(tile.ground,local,.13f);
            var c=tile.At(p);
            return c.g>c.b*1.75f&&c.r<c.g*1.28f&&!FolkWalks.Footpath(c);
        }

        // Use the final grove, including the cuts made for roads and buildings.
        internal bool Park100Shade(Vector2 p, out Vector2 trunk)
        {
            trunk=default;
            float best=4.2f*4.2f;
            var first=WorldData.Cell(p-Vector2.one*4.2f);
            var last=WorldData.Cell(p+Vector2.one*4.2f);
            for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++){
                if(!active.TryGetValue(new Vector2Int(x,y),out var block)||block.grove==null)continue;
                foreach(var tree in block.grove){
                    if(tree.brushRange>0||(uint)tree.species>=18||Canopy.Heights[tree.species]*tree.pose.m11<5)continue;
                    var root=new Vector2(tree.pose.m03,-tree.pose.m23);
                    float d=(root-p).sqrMagnitude;
                    if(d>=best)continue;
                    best=d;trunk=root;
                }
            }
            return best<4.2f*4.2f;
        }
    }

    public sealed partial class Homecoming
    {
        static Vector2 Park100Center(int site)=>site==0?new Vector2(-365,1656):
            site==1?new Vector2(-998,164):new Vector2(-213,2112);

        // Reserve the two protest loops, their officers, chess and wrestling.
        static bool Park100Reserved(Vector2 p,float r)=>
            (p-new Vector2(-355,1648)).sqrMagnitude<(13+r)*(13+r)||
            (p-new Vector2(-362,1712)).sqrMagnitude<(13+r)*(13+r)||
            (p-new Vector2(-365,1668)).sqrMagnitude<(7+r)*(7+r);

        struct Park100Survey
        {
            internal int group,cursor;
            internal readonly int[] attempts;
            internal Park100Survey(int count){group=cursor=0;attempts=new int[count];}
        }
        readonly Park100Survey[] park100Survey={new(8),new(7),new(7)};
        static readonly int[] park100Order={0,2,5,7,10,3,4,13};

        // Only the host surveys. A fixed sequence keeps the result independent of frame rate.
        void Park100Layout(int site,Vector2[] spots,float[] headings)
        {
            ref var survey=ref park100Survey[site];
            int count=site==0?8:7;
            if(survey.group==count)return;
            var center=Park100Center(site);
            var half=site==0?new Vector2(18,31):new Vector2(44,44);
            if(site==0)center.y=1648;
            var first=Cell(center-half-Vector2.one*9);
            var last=Cell(center+half+Vector2.one*9);
            for(int x=first.x;x<=last.x;x++)for(int y=first.y;y<=last.y;y++){
                var key=new Vector2Int(x,y);
                if(!town.Resident(key))return;
            }
            // A slow search for shade must not block the other groups.
            int group;
            do{
                group=survey.cursor;
                survey.cursor=(survey.cursor+1)%count;
            }while(spots[park100Order[group]]!=default);
            int slot=park100Order[group];
            for(int i=0;i<8;i++){
                int seed=site*10007+slot*881+survey.attempts[group]++;
                var p=center+new Vector2((Valley.Hash01(seed,293)*2-1)*half.x,(Valley.Hash01(seed,197)*2-1)*half.y);
                float yaw=Valley.Hash01(seed,149)*6.2831853f;
                if(!Park100Place(site,spots,headings,group,p,yaw))continue;
                survey.group++;return;
            }
        }

        static float Park100Gap(Vector2 p,Vector2 a,Vector2 b)
        {
            var span=b-a;
            return (p-a-span*Mathf.Clamp01(Vector2.Dot(p-a,span)/span.sqrMagnitude)).sqrMagnitude;
        }

        bool Park100Place(int site,Vector2[] spots,float[] headings,int group,Vector2 p,float yaw)
        {
            int slot=park100Order[group];
            bool game=slot==0||slot==2;
            float span=slot==0?6.7f:slot==2?3:0;
            float radius=game?.86f:slot>=7?1.94f:slot==5?1.7f:1.23f;
            if(!town.Park100Lawn(p)||site==0&&Park100Reserved(p,radius))return false;
            var dir=Direction(yaw);
            if(slot==5){
                if(!town.Park100Shade(p,out var trunk))return false;
                var away=(p-trunk).normalized;
                dir=new Vector2(-away.y,away.x);
                yaw=Heading(dir);
            }
            int steps=slot==0?10:slot==2?5:0;
            for(int i=0;i<=steps;i++){
                var q=game?p+dir*Mathf.Lerp(-span,span,(float)i/steps):p;
                if(site==0&&Park100Reserved(q,radius))return false;
                // Groups settle in any order, so compare with every one that has a place.
                for(int j=0;j<park100Order.Length;j++){
                    int other=park100Order[j];
                    if(j==group||other>=spots.Length||spots[other]==default)continue;
                    if(other==0){
                        var extra=Direction(headings[0])*1.7f;
                        if(Park100Gap(q,spots[0]-extra,spots[1]+extra)<25)return false;
                    }else if(other==2){
                        if(Park100Gap(q,spots[2],spots[2]+Direction(headings[2])*6)<25)return false;
                    }else if((spots[other]-q).sqrMagnitude<36)return false;
                }
                if(!Park100Grass(q,radius,game))return false;
            }
            if(slot>=7){
                for(int j=0;j<3;j++){
                    headings[slot+j]=yaw+j*2.0943951f;
                    spots[slot+j]=p-Direction(headings[slot+j])*1.04f;
                }
            }else if(slot==0||slot==5){
                var arm=dir*(slot==0?5:.9f);
                spots[slot]=p-arm;spots[slot+1]=p+arm;
                headings[slot]=yaw;headings[slot+1]=Heading(-dir);
            }else{
                spots[slot]=p-dir*span;headings[slot]=yaw;
            }
            return true;
        }

        bool Park100Grass(Vector2 p,float radius,bool game)
        {
            if(!town.Park100Lawn(p)||kerbside!=null&&kerbside.RoutineSolid22(p)||
               town.KerbsideDriveway(p)||town.KerbsideTrunk(p,radius+.4f)||
               town.Blocked(p,radius)||town.Crash8Water(p,radius)||
               RoadNear(p,out var road)&&road.distance<road.width+radius+.4f)return false;
            propScratch.Clear();
            KerbsideProps.Near(p,radius,propScratch);
            if(propScratch.Count!=0)return false;
            // Sample across the blanket, including the corners where a path can cut in.
            int n=game?1:3;
            float y=data.Height(p);
            var slope=Vector2.zero;
            if(radius>1.9f){
                slope=new Vector2(data.Height(p+Vector2.right)-y,data.Height(p+Vector2.up)-y);
                if(slope.sqrMagnitude>.045f*.045f)return false;
            }
            for(int i=-n;i<=n;i++)for(int j=-n;j<=n;j++){
                if(i*i+j*j>n*n+1||i==0&&j==0)continue;
                var q=p+new Vector2(i,j)*(radius/n);
                if(!town.Park100Lawn(q)||kerbside!=null&&kerbside.RoutineSolid22(q)||
                   Mathf.Abs(data.Height(q)-y-Vector2.Dot(slope,q-p))>(game?.11f:radius>1.9f?.018f:.05f))return false;
            }
            return true;
        }
    }
}
