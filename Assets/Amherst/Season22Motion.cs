using UnityEngine;

namespace Amherst
{
    public sealed partial class Season22
    {
        struct Blade
        {
            internal Vector3 at,v;
            internal Vector2 checkedAt;
            internal float age,span,phase,ground,size;
            internal bool rolling,resting;
            internal Vector3 groundPoint,groundNormal;
            internal int groundX,groundY;
            internal bool diagonal;
            internal float wake;
        }
        struct Puff
        {
            internal Vector3 at,v;
            internal float age,span,size,opacity;
        }
        struct Fan
        {
            internal Vector3 at,outward,along;
            internal float age,reach,peak;
            internal bool coarse;
        }
        readonly Blade[] leaves=new Blade[112];
        readonly Puff[] clouds=new Puff[80];
        readonly Fan[] fans=new Fan[12];
        int bladeCount,puffCount,fanCount;
        float previous,hostWater,hostDrain,hostFor;
        internal void FollowHost(float dt){
            if(hostFor<=0||dt<=0)return;
            hostFor-=dt;
            if(Mathf.Abs(water-hostWater)>.01f)water=Mathf.MoveTowards(water,hostWater,dt*.8f);
            if(Mathf.Abs(drain-hostDrain)>.01f)drain=Mathf.MoveTowards(drain,hostDrain,dt);
        }
        internal int falling,tumbling,lifted,drifts,pools,rings,streams,drips,eaves,banks,breath,exhaust,splashes;
        internal bool Pulse(float period,float offset){
            float span=clock-previous;
            return span>0&&span<.25f&&Mathf.FloorToInt((clock+offset)/period)!=Mathf.FloorToInt((previous+offset)/period);
        }
        internal void Reset(){
            bladeCount=puffCount=fanCount=0;
            candidateCount=0;
            System.Array.Clear(distantTiles,0,distantTiles.Length);
            previous=town.RoadTime;
            foreach(var page in pages)page.Bind(null,ground);
        }
        internal void Begin(float dt,Vector2 focus,bool cheap){
            low=cheap;
            Climate(dt);
            FollowHost(dt);
            if(dt<=0)previous=clock;
            Survey(focus);
            BeginDraw();
            drifts=pools=banks=0;
        }
        internal void Finish(float dt){
            Sites();
            LeavesFly(dt);
            Vapour(dt);
            Sheets(dt);
            Submit();
            previous=clock;
        }

        // Also visit previously visible sites beyond the fade band so
        // a camera cut cannot leave full-size water on the old street.
        void Sites(){
            foreach(var page in pages){
                if(page.tile==null)continue;
                for(int i=0;i<Area;i++){
                    ref var s=ref page.sites[i];
                    if(s.crown>0)CanopyDrift(in s);
                    if(s.kerb!=default)Gutter(ref s);
                    if(mist>.001f&&s.bank!=default)Fog(in s);
                }
                if(drain>.02f)Roofs(page.tile.cell);
            }
        }
        static float Fade(Vector3 at,float born){
            float d=Valley.CamDistance2(at);
            return Ease((84*84-d)/(84*84-60*60))*Ease((Valley.Time-born)*1.25f);
        }
        void CanopyDrift(in Site s){
            float d=Valley.CamDistance2(s.tree);
            if(d>68*68)return;
            if(drain>.02f)
                Drip(s.tree,s.treeSeed,false,s.treeSeed<.5f?1:detail);
            float period=low?6.6f:3.8f;
            if(!Pulse(period,s.treeSeed*9))return;
            float h=Valley.Hash01(Mathf.FloorToInt((clock+s.treeSeed*9)/period),Mathf.RoundToInt(s.tree.x*3));
            if(h>.31f+.68f*Valley.Gust)return;
            int n=!low&&Valley.Gust>.72f?3:1;
            for(int i=0;i<n;i++){
                float k=Mathf.Repeat(h+i*.38197f,1);
                var offset=new Vector3(Mathf.Sin(k*32),k-.5f,Mathf.Cos(k*32))*Mathf.Min(1.6f,s.crown*.28f);
                if(Launch(s.tree+offset,Wind*.24f+Vector3.down*.3f,k,10+k*3))falling++;
            }
        }
        bool Launch(Vector3 at,Vector3 velocity,float seed,float life,float wake=0){
            int limit=(low?40:leaves.Length)-(wake>0?0:6);
            if(bladeCount>=limit||!Dry(Map(at)))return false;
            leaves[bladeCount++]=new Blade{at=at,v=velocity,span=life,phase=seed*6.28f,wake=wake,
                checkedAt=Map(at),ground=data.Height(Map(at)),size=.115f+.077f*seed};
            return true;
        }
        internal void Wake(Vector3 rear,Vector3 along,Vector3 side,float speed,float seed){
            if(speed<4||Valley.CamDistance2(rear)>48*48||!Dry(Map(rear)))return;
            float force=Mathf.Clamp01(speed/14);
            var outwards=side*(seed<.5f?1:-1);
            // Entrain a blade just behind a tyre as well as any already
            // skittering in the low-pressure wake.
            var p=Map(rear+outwards*(.53f+.43f*seed));
            if(town.Paving(p)!=2&&Launch(data.World(p,.025f),along*(speed*.18f)+outwards*1.6f+
                Vector3.up*(1.1f+force*3.4f),seed,2.8f+seed*2,1))lifted++;
            for(int i=0;i<bladeCount;i++){
                ref var leaf=ref leaves[i];
                if((leaf.at-rear).sqrMagnitude>5||leaf.v.y>1)continue;
                leaf.v+=along*(force*2)+Vector3.up*(force*3.2f);
                leaf.rolling=leaf.resting=false;leaf.wake=1;leaf.span=Mathf.Max(leaf.span,leaf.age+2);
            }
        }
        // Reuse the exact triangle until a rolling blade crosses its diagonal
        // or leaves the three-metre square. Map south is negative world Z.
        float Floor(ref Blade f,Vector2 p){
            int x=Mathf.FloorToInt(p.x/3),y=Mathf.FloorToInt(p.y/3);
            bool diagonal=p.x-3*x+p.y-3*y>3;
            if(f.groundNormal.y<=0||x!=f.groundX||y!=f.groundY||diagonal!=f.diagonal){
                f.groundPoint=town.SeasonGround22(p,out f.groundNormal);
                f.groundX=x;f.groundY=y;f.diagonal=diagonal;
            }
            var a=f.groundPoint;var n=f.groundNormal;
            return n.y>.01f?a.y-((p.x-a.x)*n.x+(-p.y-a.z)*n.z)/n.y:data.Height(p);
        }
        void LeavesFly(float dt){
            for(int i=bladeCount-1;i>=0;i--){
                ref var f=ref leaves[i];
                f.age+=dt;
                if(f.age>=f.span||Valley.CamDistance2(f.at)>90*90){leaves[i]=leaves[--bladeCount];continue;}
                float t=f.age*5.1f+f.phase,flutter=Mathf.Sin(t);
                if(dt>0&&!f.resting){
                    float roll=f.rolling?.24f:.59f;
                    var target=Wind*roll+new Vector3(.66f*flutter,-1.23f+.38f*flutter,.64f*Mathf.Cos(t*.83f));
                    if(f.wake>0){
                        f.wake=Mathf.Max(0,f.wake-dt*.91f);
                        target+=new Vector3(Mathf.Cos(t*2),0,Mathf.Sin(t*2))*5.4f*f.wake;
                    }
                    f.v=Vector3.Lerp(f.v,target,dt*(f.rolling?3.1f:1.65f));
                    var next=f.at+f.v*dt;
                    var p=Map(next);
                    if((p-f.checkedAt).sqrMagnitude>.16f){
                        var ahead=p+(p-f.checkedAt)*.65f;
                        if(!Dry(ahead)||f.rolling&&town.Paving(ahead)==2){
                            // A skittering blade piles up against the curb.
                            // An airborne blade settles back on the near side.
                            f.v.x=f.v.z=0;f.resting=f.rolling;
                            // Let the curb catch and hold this leaf until a
                            // passing wheel lifts it or the litter fades.
                            f.span=f.rolling?f.age+3.5f+f.phase*.6f:Mathf.Min(f.span,f.age+.45f);
                            next=f.at+Vector3.up*(dt*f.v.y);p=Map(next);
                        }
                        f.checkedAt=p;
                        if(!f.rolling)f.ground=Floor(ref f,p);
                    }
                    if(next.y<=f.ground+.25f){
                        f.ground=Floor(ref f,p);
                        if(!f.rolling&&town.Paving(p)==2){
                            float walk=f.ground+town.WalkLift(p);
                            if(next.y<=walk+.024f){
                                f.ground=walk;f.resting=true;
                                f.span=Mathf.Min(f.span,f.age+1.35f);
                            }
                        }
                        if(next.y<=f.ground+.026f){
                            if(!f.rolling){f.rolling=true;tumbling++;}
                            next.y=f.ground+(f.resting?.015f:.026f+(.01f+.045f*Valley.Gust)*Mathf.Abs(flutter));
                            f.v.y=0;
                        }
                    }
                    f.at=next;
                }
                if(!Valley.Visible(f.at,.22f))continue;
                float size=f.size*Ease(f.age*4)*Ease((f.span-f.age)*1.5f)*Ease((84*84-Valley.CamDistance2(f.at))/3200);
                var spin=f.resting?Quaternion.FromToRotation(Vector3.up,f.groundNormal)*Quaternion.Euler(0,f.phase*57,0):
                    Quaternion.Euler((f.rolling?18:69)*flutter,t*39,(f.rolling?12:39)*Mathf.Cos(t*1.37f));
                Stamp(f.phase<3.8f?Maple:Oak,f.at,spin,Vector3.one*size);
            }
        }

        void Gutter(ref Site s){
            float fade=Fade(s.kerb,s.born);
            if(fade<=0&&s.leafScale==0&&s.runScale==0&&s.poolScale==0)return;
            float size=(.72f+.46f*s.seed)*fade*(s.seed>.32f?1:detail);
            float w=drain>.02f&&s.drop>.003f?drain*fade:0;
            float growth=s.pool==default?0:Growth(in s)*fade;
            if(growth<.003f)growth=0;
            if(s.leafScale!=size){
                s.leafScale=size;
                s.leafView?.Resize(new Vector3(size,size,size*Mathf.Min(1,s.run*.91f)));
            }
            if(s.runScale!=w){
                s.runScale=w;
                s.runView?.Resize(new Vector3(.104f*w,1,s.run*Ease(w*2)));
            }
            if(s.poolScale!=growth){
                s.poolScale=growth;
                s.poolView?.Resize(new Vector3(s.width*growth,1,s.length*growth));
            }
            if(s.leafView!=null&&size>=.001f)renderers++;
            if(s.runView!=null&&.104f*w>=.001f)renderers++;
            if(s.poolView!=null&&s.width*growth>=.001f)renderers++;
            if(fade<=0||!Valley.Visible(s.kerb,9))return;
            if(size>0)drifts++;
            if(w>0){
                float t=Mathf.Repeat(clock*(.36f+s.drop)+s.seed,1);
                Card(Bead,s.kerb+s.along*((t-.5f)*1.52f*s.run)+s.normal*.019f,s.across*.027f,s.along*.2f,
                    .58f*w*Mathf.Sin(t*3.14159f));
                streams++;
            }
            if(growth<=0)return;
            pools++;
            float rain=Valley.Rain*Ease((1600-Valley.CamDistance2(s.pool))/600);
            if(rain<.01f||growth<.06f)return;
            for(int i=0;i<(detail>0?3:1);i++){
                float t=clock*(1.64f+i*.13f)+s.seed*13+i*.34f;
                int cycle=Mathf.FloorToInt(t);t-=cycle;
                float x=(Valley.Hash01(cycle,31+i)-.5f)*s.width;
                float z=(Valley.Hash01(cycle,61+i)-.5f)*s.length;
                var at=s.pool+s.poolUp*.021f+(s.poolWide*x+s.poolLong*z)*growth;
                float r=(.023f+.179f*t)*growth;
                Card(Ripple,at,s.poolWide*r,s.poolLong*r,.68f*rain*Ease(t*9)*(1-t)*growth*(i==0?1:detail));
                rings++;
            }
        }
        void Roofs(Vector2Int key){
            int count=town.SeasonEaves22(key,out var edges,out int first);
            for(int i=0;i<count;i+=detail>0?1:3){
                var at=edges[first+i];
                if(Valley.CamDistance2(at)>42*42)continue;
                Drip(at,Valley.Hash01(at.x,at.z,22),true,i%3==0?1:detail);
            }
        }
        void Drip(Vector3 at,float seed,bool roof,float weight){
            if(weight<=0||!Valley.Visible(at-Vector3.up*6,8))return;
            float period=1.68f+.97f*seed;
            float phase=Mathf.Repeat(clock+seed*12,period);
            if(phase>1.62f)return;
            var p=Map(at);
            float h=at.y-data.Height(p);
            if(h<1.4f||h>13||phase*phase*4.9f>h)return;
            float reach=roof?42:68;                       // a crown drips as far off as its leaves are seen
            var drop=at+Wind*((roof?.003f:.053f)*phase*phase)-Vector3.up*(4.9f*phase*phase);
            if(drop.y<data.Height(Map(drop)))return;
            float fade=Ease(phase*10)*Ease((h-phase*phase*4.9f)*2)*Ease((reach*reach-Valley.CamDistance2(at))/800);
            Card(Bead,drop,right*.016f,Vector3.up*(.035f+.083f*phase),drain*.88f*fade*weight);
            if(roof)eaves++;else drips++;
        }
        void Fog(in Site s){
            if(!Valley.Visible(s.bank,23)||detail==0&&s.seed>.55f)return;
            float opacity=mist*Fade(s.bank,s.born)*(s.seed>.55f?detail:1);
            if(opacity<=0)return;
            // Several overlapping wisps at different heights. No camera-centred
            // cylinder, no change to the sun, global fog or exposure.
            var flat=new Vector3(right.x,0,right.z).normalized;
            for(int i=0;i<(detail>0?3:1);i++){
                float a=clock*.18f+s.seed*43+i*2.09f;
                float cycle=Mathf.Repeat(clock*.047f+s.seed*7+i*.33333f,1);
                var at=s.bank+Wind.normalized*(10*cycle-5)+flat*(2*Mathf.Cos(a*.43f));
                at.y+=.49f+.34f*i+.16f*Mathf.Cos(a);
                float near=Ease((Valley.CamDistance2(at)-4)/110)*Ease(Mathf.Min(cycle,1-cycle)*5);
                Card(Air,at,flat*(11+4*s.seed),Vector3.up*(1.17f+.76f*s.seed),opacity*near*(.32f+.08f*Mathf.Cos(a))*(i==0?1:detail));
            }
            banks++;
        }

        internal void Plume(Vector3 at,Vector3 forward,float phase,bool tail){
            if(cold<.01f||puffCount>=(low?24:clouds.Length)||Valley.CamDistance2(at)>32*32)return;
            if(tail){
                if(!Pulse(low?.33f:.18f,phase))return;
                exhaust++;
            }else{
                if(!Pulse(3.15f,phase)&&!Pulse(3.15f,phase+.14f))return;
                breath++;
            }
            clouds[puffCount++]=new Puff{at=at,v=forward*(tail?1.45f:.76f)+Vector3.up*.16f,
                span=tail?1.46f:1.18f,size=tail?.49f:.28f,opacity=cold*(tail?.34f:.42f)};
        }
        void Vapour(float dt){
            for(int i=puffCount-1;i>=0;i--){
                ref var p=ref clouds[i];p.age+=dt;
                if(p.age>=p.span){clouds[i]=clouds[--puffCount];continue;}
                p.v=Vector3.Lerp(p.v,Wind*.39f+Vector3.up*.44f,dt*1.75f);
                p.at+=p.v*dt;
                float age=p.age/p.span,size=p.size*(.15f+age),fade=Ease((Valley.CamPos-p.at).sqrMagnitude*2);
                Card(Air,p.at,right*size,up*(size*.8f),p.opacity*Ease(age*6)*(1-age)*fade);
            }
        }

        internal void Splash(Vector3 at,Vector3 outward,Vector3 along,float speed,float depth){
            float power=Ease(speed/14)*(.36f+.64f*depth);
            if(fanCount>=fans.Length)return;
            fans[fanCount++]=new Fan{at=at,outward=outward,along=along,reach=Reach(speed,depth),peak=.24f+1.16f*power,coarse=low};
            splashes++;
        }
        void Sheets(float dt){
            for(int i=fanCount-1;i>=0;i--){
                ref var f=ref fans[i];f.age+=dt;
                float t=f.age/.63f;
                if(t>=1){fans[i]=fans[--fanCount];continue;}
                int strips=f.coarse?4:9;
                float fade=Ease(t*12)*Ease((1-t)*3);
                var colour=silver;
                colour.a=.56f*fade;
                Vector3 foot=default,crest=default;
                for(int j=0;j<=strips;j++){
                    float a=2f*j/strips-1;
                    float lift=4*t*(1-t)*f.peak*(1-.66f*a*a);
                    var baseAt=f.at+f.along*(a*(.13f+t*1.26f)-.58f*t);
                    var rim=baseAt+f.outward*(f.reach*t*(1.05f-.32f*a*a));
                    var high=rim+Vector3.up*(lift*(.89f+.27f*Valley.Hash01(j,2)));
                    var lowAt=baseAt+f.outward*(f.reach*t*t*.78f)+Vector3.up*(lift*.16f);
                    if(j>0){
                        // Fit one oriented particle to each curved spray strip.
                        var x=(lowAt-foot+high-crest)*.25f;
                        var y=(crest-foot+high-lowAt)*.25f;
                        cards.Add(Sheet,(foot+lowAt+crest+high)*.25f,x,y,colour);
                    }
                    if(!f.coarse)Card(Bead,high+Vector3.up*(lift*.17f),right*.023f,up*.045f,fade*.83f);
                    foot=lowAt;crest=high;
                }
            }
        }
    }
}
