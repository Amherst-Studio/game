using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Axes from MassGIS 2025 leaf-off photography and OpenStreetMap contributors
        // (ODbL). Ends adjusted to the game banks, which can differ by a whole
        // channel width at Hickory Ridge. Deck levels are in survey metres - 95.
        internal enum SpanKind { Timber, Francis, Lattice, Cart, Drain, Road }
        internal sealed class WaterSpan
        {
            internal readonly string name;
            internal readonly Vector2 centre,axis,side;
            internal readonly float end,half,join,level,slope;
            internal readonly SpanKind kind;
            internal bool OnGrade=>kind==SpanKind.Drain||kind==SpanKind.Road;
            internal WaterSpan(string name,float x,float s,float dx,float ds,float length,float width,
                               float level,float ramp,SpanKind kind=SpanKind.Timber,float slope=0){
                this.name=name;centre=new Vector2(x,s);axis=new Vector2(dx,ds).normalized;
                side=new Vector2(-axis.y,axis.x);end=length*.5f;half=width*.5f;
                this.level=level;this.slope=slope;this.kind=kind;join=end+ramp;
            }
            internal Vector2 Map(float t,float w=0)=>centre+axis*t+side*w;
            internal Vector3 Point(float t,float w,float h)=>FortPoint(Map(t,w),level+t*slope+h);
            internal float Height(WorldData data,float t,float w){
                float y=level+t*slope;
                float a=Mathf.Abs(t);
                if(a<=end)return y;
                float land=data.Height(Map(t,w))+.04f;
                return Mathf.Lerp(Mathf.Max(y,land),land,Mathf.SmoothStep(0,1,(a-end)/(join-end)));
            }
        }

        internal static readonly WaterSpan[] waterSpans={
            // Holth 2019 and DCR 2013. Eight spans plus the end seats.
            new("Elwell",-8607.235f,5934.815f,.789804f,-.613359f,454.8f,4.10f,-53.80f,15,SpanKind.Lattice,-.0005f),
            // Kestrel Robert Frost Trail guide section 9 and Amherst's Cushman bridge photo.
            new("Francis",225.38f,-2878.75f,-.9927f,-.1204f,21.336f,2.05f,-20.75f,6,SpanKind.Francis,.025f),
            new("CherryHill",-859.6f,-3273.9f,.86f,.51f,7,2.46f,-38.72f,4,SpanKind.Cart),
            new("Skerry",6638.51f,-12840.89f,-.9297f,.3684f,9.8f,1.68f,159.57f,4),
            new("Dickinson",188.7f,3467.5f,-.981f,.194f,9.5f,1.55f,-48.82f,4,SpanKind.Timber,.04f),
            new("Wentworth",1539.6f,3106.2f,.47f,.883f,18,1.92f,-46.72f,5),
            new("HickoryWest",-1504.2f,5316.2f,-.949f,-.315f,22,2.42f,-52.85f,5),
            new("HickoryBend",-1168f,5278f,-.908f,-.419f,18,2.4f,-52.7f,4),
            new("HickoryEast",-884.2f,5255f,.409f,.912f,18,3.4f,-52.05f,6),
            new("HickorySouth",-1122.4f,5334.5f,.35f,-.94f,15.24f,2.4f,-53.01f,4),
            new("CherryCart",-835,-3476,.97f,-.23f,7,2.48f,-38.50f,3,SpanKind.Cart),
            new("Cuddeback",245,6219,.94f,.34f,11,1.4f,-47.37f,3),
            new("Reservoir",5188,1124,.55f,-.835f,19,1.55f,48.89f,4,SpanKind.Timber,-.055f),
            // Low road crossings, including Shutesbury's two box culverts.
            new("Warner",-5443.2f,471.6f,.4201f,.9075f,26.7f,12,0,0,SpanKind.Road),
            new("Locks",6437.68f,-12421.75f,-.5081f,-.8613f,16,11,0,0,SpanKind.Road),
            new("Lakeview",7045.94f,-13102.33f,.8405f,-.5418f,42,13.7f,0,0,SpanKind.Road),
            // Service crossings. Maintain the paved or gravel profile for tyres.
            new("FarmWest",-2441.46f,-2807.01f,.9734f,-.2289f,8,4,-48.53f,4,SpanKind.Drain),
            new("FarmEast",-2184.27f,-2850.82f,.9618f,.2738f,9,4,-47.55f,4,SpanKind.Drain),
            new("Meadow",-1332.6f,-2979.75f,.98f,-.2f,9,4,-45.07f,4,SpanKind.Drain),
            new("SouthDrive",-801.75f,7911.32f,-.259f,-.966f,8,4.4f,-29.3f,4,SpanKind.Drain,-.045f),
            new("NorthDrive",474.57f,-4575.75f,.996f,.087f,8,5,14.43f,4,SpanKind.Drain,.034f),
            new("Track",1946.01f,6124.62f,1,-.028f,8,4.5f,-44.02f,4,SpanKind.Drain),
        };

        // Only index cells intersecting the bounds. World queries run per foot,
        // per tyre and per tree. Never loop over the whole inventory there.
        static readonly Dictionary<Vector2Int,List<WaterSpan>> spanCells=IndexWaterSpans();
        static Dictionary<Vector2Int,List<WaterSpan>> IndexWaterSpans(){
            var result=new Dictionary<Vector2Int,List<WaterSpan>>();
            foreach(var b in waterSpans){
                var a=b.Map(-b.join);var z=b.Map(b.join);
                var pad=Vector2.one*(b.half+6);
                var lo=WorldData.Cell(Vector2.Min(a,z)-pad);var hi=WorldData.Cell(Vector2.Max(a,z)+pad);
                for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
                    var cell=new Vector2Int(i,j);
                    if(!result.TryGetValue(cell,out var row))result[cell]=row=new();
                    row.Add(b);
                }
            }
            return result;
        }
        static WaterSpan CrossingAt(Vector2 p,float pad,out float t,out float w){
            t=w=0;
            if(spanCells.TryGetValue(WorldData.Cell(p),out var row))foreach(var b in row){
                var d=p-b.centre;
                w=Vector2.Dot(d,b.side);t=Vector2.Dot(d,b.axis);
                if(Mathf.Abs(w)<=b.half+pad&&Mathf.Abs(t)<=b.join)return b;
            }
            return null;
        }

        // The atlas cut through short drives outside the road graph. Retain
        // the continuous terrain collider and feather the grade at both edges.
        void CrossingGrades(){
            foreach(var b in waterSpans){
                if(b.kind!=SpanKind.Drain)continue;
                var m=Vector2Int.RoundToInt(b.centre/3);
                // The west approach at NorthDrive bends across the bank. Carry
                // the grade through the bend to avoid a 45 cm drop between tyres.
                bool bend=b.name=="NorthDrive";
                int extent=bend?6:4;
                for(int i=m.x-extent;i<=m.x+extent;i++)for(int j=m.y-extent;j<=m.y+extent;j++){
                    Vector2 p=new Vector2(i*3,j*3),d=p-b.centre;
                    float t=Vector2.Dot(d,b.axis),w=Mathf.Abs(Vector2.Dot(d,b.side));
                    float along=bend?(15-Mathf.Abs(t))/5:(b.join-Mathf.Abs(t))/3;
                    float f=Mathf.Clamp01(along)*Mathf.Clamp01((b.half+(bend?4.25f:2.3f)-w)/2);
                    if(f<=0)continue;
                    float y=Data.Height(p),target=b.level+t*b.slope;
                    if(y<target)Data.FortGradeNode(i,j,Mathf.Lerp(y,target,f));
                }
            }
        }

        void SpanFinish(Block block,FortBatch batch,string name,string texture,Color tint){
            var mat=Lit(Resources.Load<Texture2D>(texture),.22f);
            mat.SetColor("_BaseColor",tint);
            (block.fortMaterials??=new List<Material>()).Add(mat);
            batch.Attach(block,name,mat);
        }
        void WaterCrossings(Block block){
            if(Valley.Headless||!spanCells.TryGetValue(block.tile.cell,out var row))return;
            block.grove.RemoveAll(tree=>CrossingAt(new Vector2(tree.pose.m03,-tree.pose.m23),1.6f,out _,out _)!=null);
            foreach(var b in row){
                int count=b.kind==SpanKind.Lattice?8:1;
                for(int i=0;i<count;i++){
                    float a=Mathf.Lerp(-b.end,b.end,i/(float)count),z=Mathf.Lerp(-b.end,b.end,(i+1f)/count);
                    if(WorldData.Cell(b.Map((a+z)*.5f))!=block.tile.cell)continue;
                    if(b.OnGrade){CrossingHeadwalls(block,b);continue;}
                    if(count>1)RailBay(block,b,i);
                    CrossingWalk(block,b,a,z,i==0,i==count-1);
                }
            }
        }
        void CrossingWalk(Block block,WaterSpan b,float a,float z,bool first,bool last){
            bool steel=b.kind==SpanKind.Francis,rail=b.kind==SpanKind.Lattice;
            var wood=new FortBatch();var frame=new FortBatch();var basework=new FortBatch();
            var up=Vector3.up;var across=FortPoint(b.side,0);
            Vector3 P(float t,float w,float h)=>FortPoint(b.Map(t,w),b.Height(Data,t,w)+h);
            float left=first?-b.join:a,right=last?b.join:z;
            float width=b.half+.13f;
            int boards=Mathf.CeilToInt((right-left)/.185f);
            for(int i=0;i<boards;i++){
                float l=Mathf.Lerp(left,right,i/(float)boards),r=Mathf.Lerp(left,right,(i+1f)/boards);
                wood.Face(P(l,-width,0),P(r,-width,0),P(r,width,0),P(l,width,0));
                if(i%2==0)frame.Beam(P(l,-width,-.003f),P(l,width,-.003f),.008f,.011f,up);
            }
            int bays=steel?14:Mathf.CeilToInt((z-a)/1.82f);
            foreach(int sign in new[]{-1,1}){
                float w=b.half*sign;
                frame.Beam(P(a,w,-.18f),P(z,w,-.18f),.20f,.32f,up);
                for(int i=0;i<bays;i++){
                    float t=Mathf.Lerp(a,z,i/(float)bays),u=Mathf.Lerp(a,z,(i+1f)/bays);
                    if(b.kind==SpanKind.Cart){
                        wood.Beam(P(t,w,.10f),P(u,w,.10f),.14f,.2f,up);continue;
                    }
                    float high=rail?1.38f:1.17f;
                    var post=rail||steel?frame:wood;
                    post.Beam(P(t,w,-.23f),P(t,w,high),.106f,.11f,across);
                    if(i==bays-1&&last)post.Beam(P(u,w,-.23f),P(u,w,high),.106f,.11f,across);
                    wood.Beam(P(t,w,high),P(u,w,high),.16f,.085f,up);
                    post.Beam(P(t,w,.1f),P(u,w,.1f),.08f,.105f,up);
                    wood.Beam(P(t,w,.62f),P(u,w,.62f),.075f,.095f,up);
                    if(steel)frame.Beam(P(t,w+sign*.07f,.08f),P(u,w+sign*.07f,high),.088f,.09f,across);
                    if(steel||rail)for(int j=1;j<11;j++){
                        float x=Mathf.Lerp(t,u,j/11f),size=rail?.023f:.066f;
                        (rail?frame:wood).Beam(P(x,w,.1f),P(x,w,high),size,size,across);
                    }
                }
                if(sign<0?!first:!last)continue;
                float end=sign*b.end;
                if(!rail)basework.Beam(P(end,-width,-1.63f),P(end,width,-1.63f),.72f,3.1f,up);
                for(int k=0;k<10;k++){
                    float t=Mathf.Lerp(end,sign*b.join,k*.1f),u=Mathf.Lerp(end,sign*b.join,(k+1)*.1f);
                    foreach(float edge in new[]{-width,width}){
                        var l=P(t,edge,0);var r=P(u,edge,0);
                        basework.Beam(l-up*.75f,r-up*.75f,.16f,1.5f,up);
                    }
                }
            }
            wood.MapBoards();
            SpanFinish(block,wood,b.name+" boards","TrailBoards",new Color(.87f,.82f,.73f));
            SpanFinish(block,frame,b.name+" stringers","PavementGrain",steel?new Color(.19f,.31f,.245f):new Color(.22f,.2f,.18f));
            if(first||last)SpanFinish(block,basework,b.name+" abutments","BankGranite",new Color(.72f,.7f,.63f));
        }

        // Follow the existing tyre surface. For the two Wyola boxes the
        // headwall and wing dimensions are estimated from the MassGIS views.
        void CrossingHeadwalls(Block block,WaterSpan b){
            var stone=new FortBatch();var metal=new FortBatch();
            var up=Vector3.up;var along=FortPoint(b.axis,0);
            bool road=b.kind==SpanKind.Road;
            float y=Data.Height(b.centre),mouth=b.name=="Locks"?1.525f:road?2.1f:.65f;
            foreach(int sign in new[]{-1,1}){
                float w=sign*b.half;
                Vector3 Seat(float t,float h)=>FortPoint(b.Map(t,w),y+h);
                var drop=road?2.3f:.84f;
                var top=road?.1f:-.09f;
                stone.Beam(Seat(-mouth-.36f,top),Seat(mouth+.36f,top),.39f,road?.34f:.20f,up);
                foreach(int edge in new[]{-1,1}){
                    var head=Seat(edge*(mouth+.18f),top-drop*.5f);
                    stone.Beam(head-up*drop*.5f,head+up*drop*.5f,.37f,.4f,along);
                    var wing=FortPoint(b.Map(edge*(mouth+(road?3.1f:.94f)),w*1.35f),head.y-.1f);
                    stone.Beam(head,wing,.26f,drop,up);
                }
                if(!road)continue;
                int bays=Mathf.CeilToInt(b.end);
                for(int i=0;i<=bays;i++){
                    Vector3 Edge(int k){
                        float t=Mathf.Lerp(-b.end,b.end,k/(float)bays);
                        return FortPoint(b.Map(t,w),Data.Height(b.Map(t))+.74f);
                    }
                    var p=Edge(i);
                    metal.Beam(p-up*2,p,.13f,.14f,along);
                    if(i<bays){
                        var q=Edge(i+1);
                        metal.Beam(p,q,.12f,.18f,up);
                        metal.Beam(p-up*.14f,q-up*.14f,.085f,.09f,up);
                    }
                }
            }
            SpanFinish(block,stone,b.name+" headwalls","CampusConcrete",new Color(.65f,.63f,.59f));
            if(road)SpanFinish(block,metal,b.name+" guards","PavementGrain",new Color(.70f,.71f,.72f));
        }

        // Connecticut River, Hadley to Northampton. Eight 12-panel lattice spans
        // after Holth's 2019 survey, with the twin diamond portals visible in the
        // Johns Hopkins engineer's guide. Equal bay lengths and sections estimated.
        void RailBay(Block block,WaterSpan span,int bay){
            const float end=227.4f,spacing=2*end/8,web=2.48f,low=-.52f,high=6.08f;
            float start=-end+bay*spacing;
            // Leave room for separate end posts on a shared granite bearing.
            float T(int panel)=>start+.32f+(spacing-.64f)*panel/12f;
            Vector3 P(float t,float w,float h)=>span.Point(t,w,h);
            Vector3 across=new Vector3(-span.axis.y,0,-span.axis.x);
            Vector3 along=new Vector3(span.axis.x,0,-span.axis.y);
            var up=Vector3.up;
            var frame=new FortBatch();var ties=new FortBatch();var stone=new FortBatch();
            void Pier(float t){
                // 2013 DCR repair application, nine mortared stone supports.
                // Step out the lower courses below the steel shoes to the bed.
                for(int i=0;i<15;i++){
                    float y=-1.83f-i*.85f,w=3.45f+i*.037f;
                    stone.Beam(P(t,-w,y),P(t,w,y),2.38f+.09f*i,.85f,up);
                }
                stone.Beam(P(t,-3.61f,-1.2f),P(t,3.61f,-1.2f),2.65f,.41f,up);
            }
            Pier(start);
            if(bay==7)Pier(end);
            for(int sign=-1;sign<=1;sign+=2){
                float w=sign*web,a=T(0),b=T(12);
                frame.Beam(P(a,w,high),P(b,w,high),.46f,.4f,up);
                frame.Beam(P(a,w,low),P(b,w,low),.42f,.39f,up);
                ties.Beam(P(a,w,high+.21f),P(b,w,high+.21f),.52f,.035f,up);
                ties.Beam(P(start,sign*1.22f,-.365f),P(start+spacing,sign*1.22f,-.365f),.25f,.46f,up);
                // Stagger each set of flat bars by half a panel. Four diagonals
                // in each direction pass through the middle of a typical panel.
                for(int i=-3;i<24;i++){
                    int left=Mathf.Max(0,i),right=Mathf.Min(24,i+4);
                    float x=Mathf.Lerp(a,b,left/24f),z=Mathf.Lerp(a,b,right/24f);
                    float h=(left-i)*.25f,k=(right-i)*.25f;
                    frame.Beam(P(x,w,Mathf.Lerp(low,high,h)),P(z,w,Mathf.Lerp(low,high,k)),.135f,.065f,across);
                    float outer=w+sign*.068f;
                    ties.Beam(P(x,outer,Mathf.Lerp(high,low,h)),P(z,outer,Mathf.Lerp(high,low,k)),.125f,.07f,across);
                }
            }
            for(int i=0;i<=12;i++){
                float t=T(i);
                bool portal=i==0||i==12;
                ties.Beam(P(t,-web,low),P(t,web,low),.24f,.48f,up);
                frame.Beam(P(t,-web,high),P(t,web,high),.18f,.16f,up);
                if(portal){
                    frame.Beam(P(t,-web,high-.77f),P(t,web,high-.77f),.19f,.14f,up);
                    for(int j=0;j<8;j++){
                        float l=(j-4)*web*.25f,r=l+web*.25f;
                        float h=(j%2==0?high:high-.77f);
                        frame.Beam(P(t-.048f,l,h),P(t-.048f,r,2*high-.77f-h),.085f,.08f,along);
                        frame.Beam(P(t+.048f,l,2*high-.77f-h),P(t+.048f,r,h),.085f,.08f,along);
                    }
                }
                for(int sign=-1;sign<=1;sign+=2){
                    float w=sign*web;
                    if(portal){
                        frame.Beam(P(t,w,low),P(t,w,high),.48f,.48f,across);
                        ties.Beam(P(t-.27f,w,-.855f),P(t+.27f,w,-.855f),.59f,.29f,up);
                        frame.Beam(P(t,w,high-1.45f),P(t,w*.64f,high-.77f),.15f,.14f,along);
                    }else{
                        // Paired channels with open lacing along the inside face.
                        float inset=w-sign*.15f;
                        for(int side=-1;side<=1;side+=2)
                            frame.Beam(P(t+side*.11f,inset,low),P(t+side*.11f,inset,high),.065f,.15f,across);
                        for(int j=0;j<16;j++){
                            float offset=j%2==0?.11f:-.11f;
                            ties.Beam(P(t+offset,inset,Mathf.Lerp(low,high,j/16f)),
                                      P(t-offset,inset,Mathf.Lerp(low,high,(j+1)/16f)),.046f,.05f,across);
                        }
                    }
                    if(i<12){
                        float height=high-.09f*sign;
                        ties.Beam(P(t,w,height),P(T(i+1),-w,height),.105f,.08f,up);
                    }
                }
            }
            SpanFinish(block,frame,"Norwottuck lattice","PavementGrain",new Color(.54f,.21f,.145f));
            SpanFinish(block,ties,"Norwottuck bracing","PavementGrain",new Color(.36f,.155f,.10f));
            SpanFinish(block,stone,"Norwottuck piers","BankGranite",new Color(.68f,.63f,.55f));
        }

    }
}
