// Standalone .NET console test outside Assets. From the repository root:
// d=$(mktemp -d) && dotnet new console --no-restore -o "$d"
// cp Assets/Amherst/Boltwood{Support,Contact}.cs "$d"
// cp scripts/BoltwoodTransitionTests.cs "$d/Program.cs"
// { echo 'namespace Amherst {'; sed -n '/^    internal static class BoltwoodApproach {/,/^    }$/p' Assets/Amherst/BoltwoodGarage.cs; echo '}'; } > "$d/Approach.cs"
// dotnet run --project "$d" -- /absolute/path/to/town/downtown/boltwood.json
using System;
using System.IO;
using System.Text.Json;
using Amherst;
using Level = Amherst.BoltwoodSupport.Level;

static class BoltwoodTransitionTests {
    static void Main(string[] args){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(args[0]));
        var ramp=doc.RootElement.GetProperty("ramp");
        var support=new BoltwoodSupport(true);
        var profile=ramp.GetProperty("profile").Deserialize<float[][]>();
        var walls=doc.RootElement.GetProperty("walls").Deserialize<float[][]>();
        var edge=BoltwoodContact.Build(support,profile,walls,(x,s)=>profile[0][2]);
        float n=edge.North,t=edge.Toe,m=profile[0][1],c=profile[0][0];
        int checks=0;
        void Check(bool ok,string name){
            if(!ok)throw new Exception(name);
            checks++;
        }
        bool Clear(float x,float s,float u,float v,bool outside)=>
            BoltwoodApproach.Clear(x,s,u,v,outside,edge.Left,edge.Right,n,t);
        Check(n==1467&&n<m&&m<t,"apron extent");
        float clearance=doc.RootElement.GetProperty("design_headroom").GetProperty("metres").GetSingle();
        bool Warn(float x,float s,float vx,float vs,float top=2.2f)=>
            BoltwoodApproach.TooTall(edge,x,s,vx,vs,top,clearance);
        foreach(string lane in new[]{"inbound_x","outbound_x"}){
            float x=ramp.GetProperty(lane).GetSingle();
            Check(Warn(x,n-14,0,5),"advance notice");
            Check(!Warn(x,n-15,0,5),"outside approach");
            Check(Warn(x,m,0,3,2.77f),"truck on ramp");
            Check(!Warn(x,m,0,3,1.87f),"van fits");
            Check(!Warn(x,n,0,5,clearance),"at clearance");
            Check(!Warn(x,m,0,-2),"retreat");
            Check(!Warn(x,n,5,0),"cross traffic");
            Check(!Warn(x,t,0,2),"above the lower deck");
        }
        Check(Warn(c-6,n-12,2,4),"diagonal approach");
        Check(!Warn(c,n-12,2,4),"turning past entrance");
        Check(!Warn(edge.Right+1,n+1,-2,4),"outside retaining wall");
        foreach(float wall in new[]{edge.Left,edge.Right}){
            float sign=wall<c?-1:1;
            float outX=wall+sign, inX=wall-sign;
            Check(!Clear(outX,n+2,inX,n+2,true),"side entry");
            Check(!Clear(inX,n+2,outX,n+2,false),"side exit");
            Check(!Clear(outX,n-1,inX,n+2,true),"diagonal cut");
            Check(!Clear(inX,n+2,outX,n-1,false),"reverse cut");
            Check(!Clear(outX,n-1,inX,n+1,true),"corner contact");
            Check(Clear(outX,n-2,inX,n+1,true),"clear before lip");
            Check(Clear(inX,n+1,outX,n-2,false),"retreat after lip");
            Check(!Clear(wall,n-1,wall,n+1,true),"along wall");
            Check(!Clear(outX,n-2,inX,t+1,true),"long cut");
            Check(Clear(outX,t+1,outX,n-2,true),"ordinary plaza");
            Check(Clear(outX,t+1,c,t+1,false),"lower aisle");
        }
        Check(Clear(edge.Left-1,n-1,edge.Right+1,n-1,true),"cross north");
        Check(!Clear(edge.Left-1,n+1,edge.Right+1,n+1,true),"through both walls");
        Check(!Clear(c,t+1,c,t-1,true),"deck to ramp");
        Check(!Clear(c,n-1,c,t+1,true),"skip opening");
        Check(!Clear(c,t+1,c,n-1,true),"reverse skip");
        Check(!Clear(c,n-1,float.NaN,n,true),"nonfinite target");
        Check(!Clear(c,float.PositiveInfinity,c,t,true),"nonfinite start");
        // A parked bumper extends across the mouth even when the walker
        // stands on the other surface. No such connection at the lift.
        float outbound=ramp.GetProperty("outbound_x").GetSingle();
        Check(support.TrySample(Level.Upper,outbound,1470.9f,
              edge.Approach(outbound,1470.9f,0),out var car),"park on apron");
        Check(support.TryMove(car,outbound,1471.4f,0,out var walker),"step onto ramp");
        Check(Math.Abs(car.Height-walker.Height)<.1f,"continuous mouth height");
        Check(BoltwoodApproach.AcrossMouth(walker.Surface,car.Surface),"apron car");
        Check(BoltwoodApproach.AcrossMouth(car.Surface,walker.Surface),"ramp car");
        foreach(var above in new[]{Level.Invalid,Level.Upper}){
            Check(!BoltwoodApproach.AcrossMouth(above,Level.Lower),"car under plaza");
            Check(!BoltwoodApproach.AcrossMouth(Level.Lower,above),"car above garage");
        }
        foreach(string lane in new[]{"inbound_x","outbound_x"}){
            float x=ramp.GetProperty(lane).GetSingle();
            Check(support.TrySample(Level.Upper,x,n-1,0,out var pose),"start");
            bool outside=true;
            foreach(var (s,expected) in new[]{
                (n,Level.Upper),(n+1,Level.Upper),(m,Level.Ramp),(t,Level.Lower),
                (t+2,Level.Lower),(t,Level.Lower),(m,Level.Ramp),(n,Level.Upper),(n-1,Level.Upper)}){
                Check(Clear(pose.East,pose.South,x,s,outside),"lane clearance "+s);
                Check(support.TryMove(pose,x,s,edge.Approach(x,s,0),out var next)
                      &&next.Surface==expected,"support "+s);
                pose=next;
                outside=false;
            }
        }
        Console.WriteLine($"Boltwood transition checks passed: {checks}");
    }
}
