using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using Amherst;
using Level=Amherst.BoltwoodSupport.Level;

// Standalone fixture. See boltwood_fixture.py for all source and data inputs.
// Inputs: #416 boltwood.json and 29 x 26 little-endian float32 WorldData.Vertex
// samples from (-354,1464), east first, step 3 m. No Unity registration.
sealed class BoltwoodContactTests : IGround
{
    static readonly BoltwoodSupport model=new BoltwoodSupport(true);
    static BoltwoodContact mesh;
    enum Mode { Original, Joined, Smooth, Blend }
    readonly Mode mode;
    BoltwoodContactTests(Mode mode){this.mode=mode;}
    static Vector3[] v;
    static int[] indices;
    static float mouth,toe,top,floor,aisle,throat,left,right;
    static readonly float[] grid=new float[29*26];
    static int probes,multiple,wheels,masked,footprints;
    static float worst;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
    }

    static float Terrain(float x,float s){
        // WorldData.Height uses global float coordinates and the NE-SW diagonal.
        float u=(x+10800)/3-3482, t=(s+9300)/3-3588;
        int i=(int)u,j=(int)t,k=j*29+i;
        Check(u>=0&&t>=0&&i<28&&j<25,"terrain fixture bounds");
        u-=i;t-=j;
        return u+t<=1?grid[k+1]*u+grid[k+29]*t+grid[k]*(1-u-t):
            grid[k+1]*(1-t)+grid[k+29]*(1-u)+grid[k+30]*(u+t-1);
    }

    // Independent vertical intersection, no surface lookup or terrain fallback.
    static bool Hit(float x,float s,out float h,out Vector3 normal){
        h=float.NaN;normal=default;
        for(int k=0;k<indices.Length;k+=3){
            var a=v[indices[k]];
            var b=v[indices[k+1]]-a;
            var c=v[indices[k+2]]-a;
            double dx=x-a.X,dz=-s-a.Z,det=(double)b.X*c.Z-(double)b.Z*c.X;
            double u=(dx*c.Z-dz*c.X)/det,w=(dz*b.X-dx*b.Z)/det;
            if(u< -1e-9||w< -1e-9||u+w>1+1e-9)continue;
            float y=(float)(a.Y+u*b.Y+w*c.Y);
            if(!float.IsNaN(h)){
                Check(Math.Abs(h-y)<.00001,"overlapping surfaces");
                multiple++;
            }
            h=y;normal=Vector3.Normalize(Vector3.Cross(b,c));
        }
        return float.IsFinite(h);
    }

    static void Topology(float west,float east,float south){
        var edges=new Dictionary<(int,int),(int count,int balance)>();
        double area=0,perimeter=0;
        int seam=0;
        float grade=(floor-top)/(toe-mouth);
        foreach(var p in v)Check(float.IsFinite(p.X+p.Y+p.Z),"finite vertex");
        for(int k=0;k<indices.Length;k+=3){
            var a=v[indices[k]];var b=v[indices[k+1]];var c=v[indices[k+2]];
            var n=Vector3.Cross(b-a,c-a);
            Check(n.Y>0&&float.IsFinite(n.Length()),"upward winding");
            area+=n.Y*.5;
            float expected=-(a.Z+b.Z+c.Z)/3<toe?grade:0;
            if(-Math.Max(a.Z,Math.Max(b.Z,c.Z))>=mouth)Check(Math.Abs(n.Z/n.Y-expected)<1e-6&&n.X==0,"triangle normal");
            else Check(Vector3.Normalize(n).Y>.99f,"approach normal");
            Check(Math.Min(a.X,Math.Min(b.X,c.X))>=-288||Math.Max(a.X,Math.Max(b.X,c.X))<=-288,"tile split");
            for(int j=0;j<3;j++){
                int p=indices[k+j],q=indices[k+(j+1)%3];
                var key=(Math.Min(p,q),Math.Max(p,q));
                edges.TryGetValue(key,out var e);
                edges[key]=(e.count+1,e.balance+(p<q?1:-1));
            }
        }
        foreach(var pair in edges){
            var a=v[pair.Key.Item1];var b=v[pair.Key.Item2];
            var e=pair.Value;
            if(e.count==1)perimeter+=new Vector2(a.X-b.X,a.Z-b.Z).Length();
            else Check(e.count==2&&e.balance==0,"nonmanifold edge");
            if(a.X==-288&&b.X==-288){Check(e.count==2,"seam crack");seam++;}
            for(int i=0;i<=16;i++){
                var p=a+(b-a)*(i/16f);
                Check(Hit(p.X,-p.Z,out var h,out _)&&Math.Abs(h-p.Y)<.00002,"edge interpolation");
            }
        }
        Check(seam==1&&v.Length-edges.Count+indices.Length/3==1,"connected disk");
        Check(Math.Abs(perimeter-2*(east-west+south-mesh.North))<.001,"open interior edge");
        Check(Math.Abs(area-((east-west)*(south-throat)+(right-left)*(throat-mesh.North)))<.001,"coverage");
        Console.WriteLine($"{v.Length} vertices, {indices.Length/3} triangles, {edges.Count} edges, projected {area:F3} m2, grade {grade:P4}");
    }

    static void Probe(float x,float s){
        float upper=Terrain(x,s);
        Check(model.TrySample(s<toe?Level.Ramp:Level.Lower,x,s,upper,out var p),"support domain");
        Check(Hit(x,s,out var h,out _),"missing mesh");
        worst=Math.Max(worst,Math.Abs(p.Height-h));
        Check(worst<.00002,"contact interpolation");
        Check(model.TryRecover(p,upper,out var safe)&&safe.Height==p.Height,"terrain snap");
        Check(model.TrySample(Level.Upper,x,s,upper,out var up)&&up.Height==upper,"upper changed");
        probes++;
    }

    // Full cross-section at 5 cm intervals or finer, including both shoulders.
    static void Width(float x,float s,float fx,float fs){
        for(int j=-20;j<=20;j++){
            float offset=j*.99f/20;
            Probe(x+fs*offset,s-fx*offset);
        }
    }

    static void Sweep(float x,int sign,float finish){
        const float radius=5.2f; // #416 plan fillet
        var path=new List<(float x,float s,float fx,float fs)>();
        for(int i=0;i<=600;i++)path.Add((x,mouth+(aisle-radius-mouth)*i/600,0,1));
        for(int i=0;i<=90;i++){
            float a=i*MathF.PI/180;
            path.Add((x+sign*radius*(1-MathF.Cos(a)),aisle-radius+radius*MathF.Sin(a),
                      sign*MathF.Sin(a),MathF.Cos(a)));
        }
        for(int i=0;i<=500;i++)path.Add((x+sign*radius+(finish-x-sign*radius)*i/500,aisle,sign,0));
        for(int pass=0;pass<2;pass++){
            var first=path[0];
            Check(model.TrySample(first.s<toe?Level.Ramp:Level.Lower,first.x,first.s,0,out var p),"start");
            foreach(var q in path){
                Check(model.TryMove(p,q.x,q.s,Terrain(q.x,q.s),out var next)&&next.Surface!=Level.Upper,"path continuity");
                p=next;
                Width(q.x,q.s,q.fx,q.fs);
                // #416 rear axle rectangle, widened to the 1.98 m Roadster box.
                // Include both overhangs at the fillet apex. Reverse the path, not the body.
                if(q.s>=mouth+1.01f){
                    foreach(float along in new[]{-1f,3.8f})
                        Width(q.x+along*q.fx,q.s+along*q.fs,q.fx,q.fs);
                    footprints++;
                }
            }
            foreach(float s in new[]{mouth,mouth+.01f,toe-.01f,toe,toe+.01f,throat,throat+.01f})
                Width(x,s,0,1);
            foreach(float u in new[]{-288.01f,-288f,-287.99f})Width(u,aisle,sign,0);
            path.Reverse();
        }
    }

    // Only the northern approach is supplied by the terrain fixture.
    // Diagnostic only: use the last unsurveyed inbound apron interval. No vertical
    // tolerance is specified. A C1 tie to the negative ramp grade would require
    // rising above the fixed crest or modifying the design ramp itself.
    static float first,span,mid,rise;
    static void Blend(float x,float s,ref float h,ref Vec normal){
        if(s<=first||s>=mouth||x<=left||x>=mid)return;
        float u=(x-left)/(mid-left),t=(s-first)/span;
        float w=4*u*(1-u),f=t*t*(1-t);
        // Squared lateral envelope has zero derivative at both boundaries.
        h+=rise*w*w*f;
        float dx=rise*8*w*(1-2*u)*f/(mid-left);
        float ds=rise*w*w*t*(2-3*t)/span;
        normal=new Vec(normal.X/normal.Y-dx,1,normal.Z/normal.Y+ds).Unit;
    }

    static void CheckBlend(){
        mid=(left+right)/2;
        first=mesh.North;
        foreach(var p in v)if(-p.Z<mouth)first=Math.Max(first,-p.Z);
        span=mouth-first;
        rise=float.PositiveInfinity;
        foreach(var p in v)if(-p.Z==first)rise=Math.Min(rise,top-p.Y);
        Check(span>0&&rise>0&&float.IsFinite(rise),"apron interval");
        float max=0;
        for(int j=0;j<=128;j++){
            float x=left+(right-left)*j/128,previous=float.NegativeInfinity;
            for(int i=0;i<=96;i++){
                float s=first+span*i/96;
                Check(Hit(x,s,out float h,out var n),"profile sample");
                float before=h;
                var normal=new Vec(n.X,n.Y,n.Z);
                Blend(x,s,ref h,ref normal);
                Check(h>=previous-.000002f&&h<=top+.000002f,"crest overshoot");
                previous=h;
                if(j>=64||j==0||i==0||i==96)Check(h==before,"protected boundary");
                max=Math.Max(max,h-before);
            }
        }
        Check(Math.Abs(max-4*rise/27)<.000001f,"cubic maximum");
        Console.WriteLine($"apron [{first:F6},{mouth:F6}] cubic maximum {4000*rise/27:F6} mm, sampled {1000*max:F6} mm");
    }

    public void At(float x,float z,out float h,out Vec normal,out Ground ground){
        float s=-z;
        ground=Ground.Asphalt;
        if(mode==Mode.Smooth){
            float t=Math.Clamp((s-mouth)/(toe-mouth),0,1);
            h=top+(floor-top)*t*t*(3-2*t);
            normal=new Vec(0,1,(floor-top)*6*t*(1-t)/(toe-mouth)).Unit;
        }else if(s<(mode==Mode.Original?mouth:mesh.North)){
            h=Terrain(x,s);
            float dx=(Terrain(x+.01f,s)-Terrain(x-.01f,s))/.02f;
            float ds=(Terrain(x,s+.01f)-Terrain(x,s-.01f))/.02f;
            normal=new Vec(-dx,1,ds).Unit;
        }else{
            Check(Hit(x,s,out h,out var n),"wheel outside support");
            normal=new Vec(n.X,n.Y,n.Z);
            if(mode==Mode.Blend)Blend(x,s,ref h,ref normal);
        }
    }

    static readonly int[] zero=new int[4],counts=new int[4];
    static void Roll(VehicleTable car,float x,int direction,Mode mode,float speed,float phase=0){
        float start=direction>0?1465.75f:aisle;
        start+=phase*speed*direction*VehicleSim.Dt;
        float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
        var road=new BoltwoodContactTests(mode);
        road.At(x,-start,out var h,out _,out _);
        var sim=new VehicleSim(car,road,new Vec(x,h+.018f,-start),direction>0?MathF.PI:0);
        sim.Push(speed);
        int lost=0,unloaded=0,steps=0,nearLip=0,nearTop=0,nearToe=0;
        float error=0,at=0,interior=0;
        while((direction>0?-sim.Body.Position.Z<toe+4:-sim.Body.Position.Z>1465.75f)&&steps++<4000){
            // Controlled longitudinal speed. Leave vertical, roll and pitch dynamics free.
            sim.Body.Velocity.Z=-speed*direction;
            sim.Step(0,0,false);
            Check(float.IsFinite(sim.Body.Position.Length)&&Math.Abs(sim.Body.Position.X-x)<1.06f,"lane drift");
            foreach(var wheel in sim.Drive.Wheels){
                wheels++;
                if(!wheel.Grounded){lost++;continue;}
                var p=wheel.Point;
                if(wheel.Force<=0){
                    unloaded++;lo=Math.Min(lo,-p.Z);hi=Math.Max(hi,-p.Z);
                    if(Math.Abs(-p.Z-mesh.North)<1)nearLip++;
                    if(Math.Abs(-p.Z-mouth)<1)nearTop++;
                    if(Math.Abs(-p.Z-toe)<1)nearToe++;
                }
                road.At(p.X,p.Z,out var y,out _,out _);
                float delta=Math.Abs(y-p.Y);
                Check(float.IsFinite(delta),"nonfinite wheel error");
                if(delta>error){error=delta;at=-p.Z;}
                if(-p.Z>mouth+.2f)interior=Math.Max(interior,delta);
            }
        }
        zero[(int)mode]+=unloaded;counts[(int)mode]+=steps*4;
        Check(steps<4000,"incomplete coast");
        if(mode!=Mode.Original)Check(lost==0,"lost wheel support");
        string where=unloaded==0?"none":$"{lo:F4}..{hi:F4}";
        Console.WriteLine($"{mode} {car.Name} x={x} direction={direction} speed={speed:F4} south={where} steps={steps} ungrounded={lost} zero-load={unloaded} lip/crest/toe(1m)={nearLip}/{nearTop}/{nearToe} max={1000*error:F2} mm at {at:F4}, past crest+0.2={interior*1000:F2} mm");
    }

    static void Boundary(){
        Check(mesh.North==1467&&mesh.Left==left&&mesh.Right==right&&mesh.Toe==toe,"cut limits");
        Check(Math.Abs(top+3.53f)<1e-6&&Math.Abs(floor+5.292f)<1e-6,"anchors");
        foreach(float step in new[]{3f,.5f}){
            var kept=new List<Vector3>();
            Vector3 P(float x,float s)=>new Vector3(x,Terrain(x,s),-s);
            for(float x=-318;x< -300;x+=step)for(float s=1464;s<1497;s+=step){
                var a=P(x,s);var b=P(x+step,s);var c=P(x,s+step);var d=P(x+step,s+step);
                mesh.RetainUpper(a,b,c,kept);mesh.RetainUpper(c,b,d,kept);
            }
            double area=0,northLength=0;
            var joined=new HashSet<Vector3>();
            float mismatch=0;
            for(int k=0;k<kept.Count;k+=3){
                var a=kept[k];var b=kept[k+1];var c=kept[k+2];
                float cross=Vector3.Cross(b-a,c-a).Y;
                Check(cross>0,"cut winding");
                area+=cross*.5;
                Check(Math.Max(a.X,Math.Max(b.X,c.X))<=left||Math.Min(a.X,Math.Min(b.X,c.X))>=right||
                      Math.Min(a.Z,Math.Min(b.Z,c.Z))>=-mesh.North||Math.Max(a.Z,Math.Max(b.Z,c.Z))<=-toe,
                      "upper triangle in opening");
                for(int j=0;j<3;j++){
                    var p=kept[k+j];var q=kept[k+(j+1)%3];
                    if(p.Z!=-mesh.North||q.Z!=p.Z||Math.Min(p.X,q.X)<left||Math.Max(p.X,q.X)>right)continue;
                    northLength+=Math.Abs(p.X-q.X);
                    joined.Add(p);joined.Add(q);
                    for(int t=0;t<=32;t++){
                        float f=t/32f,x=p.X+(q.X-p.X)*f;
                        Check(Hit(x,mesh.North,out var h,out _),"lip crack");
                        mismatch=Math.Max(mismatch,Math.Abs(h-(p.Y+(q.Y-p.Y)*f)));
                    }
                }
            }
            for(int i=0;i<mesh.LipCount;i++)Check(joined.Contains(v[i]),"unwelded lip knot");
            Check(Math.Abs(northLength-(right-left))<1e-5&&mismatch<.000002f,"lip interpolation");
            Check(Math.Abs(area-(18*33-(right-left)*(toe-mesh.North)))<.001,"retained area");
            Console.WriteLine($"grid={step} retained={kept.Count/3} faces, area={area:F5}, shared lip={northLength:F6} m, gap={mismatch:G5} m");
        }
        float query=0,delta=0,sides=0;
        for(int i=0;i<=1024;i++){
            float x=left+(right-left)*i/1024;
            for(int j=0;j<=64;j++){
                float s=mesh.North+(mouth-mesh.North)*j/64;
                float old=Terrain(x,s),y=mesh.Approach(x,s,old);
                Check(Hit(x,s,out var h,out _),"apron hole");
                delta=Math.Max(delta,Math.Abs(h-y));
                if(j==0)query=Math.Max(query,Math.Abs(h-old));
                if(j==64)Check(Math.Abs(h-top)<1e-6,"mouth anchor");
                if(i==0||i==1024)sides=Math.Max(sides,Math.Abs(old-y));
                Check(model.TrySample(Level.Upper,x,s,y,out var p)&&p.Height==y,"apron support");
            }
        }
        Check(delta<.000002f&&query<.0001f,"incorrect approach interpolation");
        Console.WriteLine($"approach mesh error={delta:G5} m, world query at lip={query:G5} m, lateral difference={sides:F6} m");
    }

    // Optional raw entrance overlays extracted from the locked world tile.
    static void Overlay(string path){
        using var input=new BinaryReader(File.OpenRead(path));
        Vector3 Read()=>new Vector3(input.ReadSingle(),input.ReadSingle(),-input.ReadSingle());
        var kept=new List<Vector3>();
        int count=0;
        while(input.BaseStream.Position<input.BaseStream.Length){
            mesh.RetainUpper(Read(),Read(),Read(),kept);
            count++;
        }
        Check(count==36,"world tile fixture");
        foreach(var p in kept)Check(p.X<=left,"baked mouth surface remains");
        Console.WriteLine($"baked faces={count}, retained fragments west of opening={kept.Count/3}");
    }

    static void Main(string[] args){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(args[0]));
        var plan=doc.RootElement;
        var r=plan.GetProperty("ramp");
        float[][] Rows(JsonElement e)=>JsonSerializer.Deserialize<float[][]>(e.GetRawText());
        var profile=Rows(r.GetProperty("profile"));
        var walls=Rows(plan.GetProperty("walls"));
        var axis=Rows(plan.GetProperty("aisles")[0]);
        mouth=profile[0][1];toe=profile[1][1];top=profile[0][2];floor=profile[1][2];
        throat=walls[5][3];left=walls[5][2];right=walls[6][0];aisle=axis[0][1];
        Check(plan.GetProperty("design_headroom").GetProperty("metres").GetDecimal()==2.1336m
              &&r.GetProperty("clear_height").ValueKind==JsonValueKind.Null,"clearance status");
        using(var f=new BinaryReader(File.OpenRead(args[1]))){
            for(int i=0;i<grid.Length;i++)grid[i]=f.ReadSingle();
            Check(f.BaseStream.Position==f.BaseStream.Length&&Math.Abs(Terrain(-288,aisle)+2.6714)<.001,"grid");
        }
        void Reject(float[][] candidate,float[][] boundary){
            try{BoltwoodContact.Build(new BoltwoodSupport(true),candidate,boundary,Terrain);}
            catch(ArgumentException){return;}
            throw new Exception("accepted a stale or malformed contact boundary");
        }
        Reject(Array.Empty<float[]>(),walls);
        Reject(profile,Array.Empty<float[]>());
        var stale=Rows(plan.GetProperty("walls"));
        stale[0][2]-=.10f;
        Reject(profile,stale);
        stale=Rows(plan.GetProperty("walls"));
        stale[5][3]=stale[6][3]=1494.6f;
        Reject(profile,stale);
        var shifted=Rows(r.GetProperty("profile"));
        shifted[0][0]=shifted[1][0]=-309.3f;
        Reject(shifted,walls);
        try{BoltwoodContact.Build(default,profile,walls,Terrain);throw new Exception("disabled");}
        catch(InvalidOperationException){}
        mesh=BoltwoodContact.Build(model,profile,walls,Terrain);
        v=mesh.Vertices;indices=mesh.Indices;
        Boundary();
        CheckBlend();
        if(args.Length>2)Overlay(args[2]);
        Topology(walls[0][2],walls[1][0],walls[2][1]);
        foreach(int sign in new[]{-1,1}){
            float x=r.GetProperty(sign<0?"inbound_x":"outbound_x").GetSingle();
            Sweep(x,sign,axis[sign<0?0:1][0]);
            foreach(float edge in new[]{left+.001f,right-.001f})
                foreach(float s in new[]{mouth,toe,throat})Probe(edge,s);
            foreach(var car in new[]{VehicleTables.Roadster,VehicleTables.Coupe}){
                // Negative control: upper grid left intact and a vertical ray from
                // the nominal mount. Count intervening terrain, not PhysX hits.
                int blocked=0;
                for(int i=0;i<=1000;i++){
                    float s=mouth+(toe-mouth)*i/1000;
                    foreach(var hub in car.Sockets){
                        Check(Hit(x+hub.X,s,out var y,out _),"socket miss");
                        float gap=Terrain(x+hub.X,s)-y;
                        if(gap>0&&gap<hub.Y)blocked++;
                    }
                }
                masked+=blocked;
                Console.WriteLine($"uncut terrain between support and nominal mount: {car.Name} {blocked}/4004");
            }
            Console.WriteLine($"mouth terrain minus crest at body edges: {Terrain(x-.99f,mouth)-top:F4}, {Terrain(x+.99f,mouth)-top:F4} m");
        }
        Console.WriteLine($"footprints={footprints}, uncut obstructions={masked}/16016");
        foreach(int kmh in new[]{0,5,10,15}){
            Array.Clear(zero,0,4);Array.Clear(counts,0,4);
            foreach(string lane in new[]{"inbound_x","outbound_x"})
            foreach(var car in new[]{VehicleTables.Roadster,VehicleTables.Coupe})
            foreach(int d in new[]{1,-1}){
                float speed=kmh==0?(d>0?7:11):kmh/3.6f;
                foreach(var mode in new[]{Mode.Original,Mode.Joined,Mode.Smooth,Mode.Blend})
                    Roll(car,r.GetProperty(lane).GetSingle(),d,mode,speed);
            }
            if(kmh==0)Check(zero[1]<zero[0],"matched unloading comparison");
            string label=kmh==0?"7 m/s down, 11 m/s up":$"{kmh} km/h";
            Console.WriteLine($"{label} original/fixed/smooth/blend zero-load={string.Join("/",zero)} queries={string.Join("/",counts)}");
        }
        for(int i=0;i<8;i++){
            Array.Clear(zero,0,4);
            foreach(var car in new[]{VehicleTables.Roadster,VehicleTables.Coupe})
            foreach(int d in new[]{1,-1})
            foreach(var mode in new[]{Mode.Joined,Mode.Blend})
                Roll(car,r.GetProperty("inbound_x").GetSingle(),d,mode,15/3.6f,i/8f);
            Console.WriteLine($"inbound 15 km/h phase={i}/8 fixed={zero[1]} blend={zero[3]}");
        }
        Check(masked>0,"negative control");
        int outside=0;
        for(int x=-351;x<=-273;x++)for(int s=1467;s<=1536;s++){
            if(s>=mesh.North&&s<throat&&x>left&&x<right||
               s>=throat&&s<walls[2][1]&&x>walls[0][2]&&x<walls[1][0])continue;
            float h=Terrain(x,s);
            Check(mesh.Approach(x,s,h)==h,"outside apron changed");
            Check(!Hit(x,s,out _,out _)&&model.TrySample(Level.Upper,x,s,h,out var up)&&up.Height==h,"outside parity");
            outside++;
        }
        Console.WriteLine($"PASS samples={probes}, max error={worst:G4} m, shared hits={multiple}, off-site={outside}, wheel queries={wheels}");
    }
}
