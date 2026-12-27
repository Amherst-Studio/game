using System;
using System.IO;
using System.Text.Json;
using Amherst;
using Level = Amherst.BoltwoodSupport.Level;
using Pose = Amherst.BoltwoodSupport.Pose;

// Standalone driver, outside Assets. Run with the #416 boltwood.json path.
static class BoltwoodSupportTests
{
    static readonly BoltwoodSupport model=new BoltwoodSupport(true);
    static int checks;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
        checks++;
    }
    static Pose Sample(Level level,float x,float s,float upper){
        Check(model.TrySample(level,x,s,upper,out var pose),"sample "+level);
        return pose;
    }
    static Pose Move(Pose p,float x,float s,float upper,Level expected){
        Check(model.TryMove(p,x,s,upper,out var q)&&q.Surface==expected,
              $"move {p.Surface} to {expected} at {x},{s}");
        return q;
    }
    static void Main(string[] args){
        using var doc=JsonDocument.Parse(File.ReadAllBytes(args[0]));
        var plan=doc.RootElement;
        var ramp=plan.GetProperty("ramp");
        var a=ramp.GetProperty("profile")[0];
        var b=ramp.GetProperty("profile")[1];
        float cx=a[0].GetSingle(),mouth=a[1].GetSingle(),top=a[2].GetSingle();
        float toe=b[1].GetSingle(),floor=plan.GetProperty("lower_height").GetSingle();
        float xi=ramp.GetProperty("inbound_x").GetSingle(),xo=ramp.GetProperty("outbound_x").GetSingle();
        var walls=plan.GetProperty("walls");
        float left=walls[5][2].GetSingle(),right=walls[6][0].GetSingle();
        float end=walls[5][3].GetSingle(),aisle=plan.GetProperty("aisles")[0][0][1].GetSingle();
        Check(b[2].GetSingle()==floor&&plan.GetProperty("design_headroom").GetProperty("metres").GetDecimal()==2.1336m
              &&ramp.GetProperty("clear_height").ValueKind==JsonValueKind.Null,"contract");

        // Upper fixtures from the game terrain probe. The model must preserve its input exactly.
        foreach(var point in new[]{(cx,toe,-2.5123f),(cx,aisle,-2.1437f),(-288f,aisle,-2.6714f)}){
            var (x,s,h)=point;
            var up=Sample(Level.Upper,x,s,h);
            var down=Sample(Level.Lower,x,s,h);
            Check(up.Height==h&&down.Height==floor&&up.Surface!=down.Surface,"shared XY");
            Check(model.TryRecover(down,h,out var r)&&r.Surface==Level.Lower&&r.Height==floor
                  &&r.East==x&&r.South==s,"lower recovery");
            Check(model.TryRecover(up,h,out var t)&&t.Surface==Level.Upper&&t.Height==h,"upper recovery");
        }
        var low=Sample(Level.Lower,-288.1f,aisle,-2.67f);
        foreach(float x in new[]{-288f,-287.9f,-288.1f}){
            low=Move(low,x,aisle,-2.67f,Level.Lower);
            Check(low.Height==floor,"seam");
        }
        Console.WriteLine("PASS independent supports, seam and recovery");

        foreach(float x in new[]{xi,xo}){
            var p=Sample(Level.Upper,x,mouth-1,-3.6f);
            for(int pass=0;pass<2;pass++){
                for(int k=0;k<=256;k++){
                    int n=pass==0?k:256-k;
                    float s=(float)(a[1].GetDouble()+(b[1].GetDouble()-a[1].GetDouble())*n/256);
                    p=Move(p,x,s,-3f,n==256?Level.Lower:Level.Ramp);
                    double expected=a[2].GetDouble()+(b[2].GetDouble()-a[2].GetDouble())*n/256;
                    Check(Math.Abs(p.Height-expected)<.00002,"profile");
                    if(n==0)Check(p.Height==top,"exact crest");
                    if(n==256)Check(p.Height==floor,"exact toe");
                    Check(model.TryRecover(p,12f,out var r)&&r.Height==p.Height&&r.Surface==p.Surface,
                          "recovery on profile");
                }
                if(pass==0)p=Move(p,x,aisle,-2.14f,Level.Lower);
            }
            p=Move(p,x,mouth-.01f,-3.55f,Level.Upper);
            Check(p.Height==-3.55f,"existing upper restored");
            p=Move(p,x,aisle,-2.14f,Level.Lower);
            Move(p,x,mouth-.1f,-3.56f,Level.Upper);
            Move(Sample(Level.Upper,x,mouth,top),x,mouth+.1f,top,Level.Ramp);
        }
        Console.WriteLine("PASS both lane axes, both directions, exact endpoints and long steps");

        var middle=Sample(Level.Ramp,cx,1482f,-3f);
        foreach(float wall in new[]{left,right}){
            Check(!model.TryMove(middle,wall,1483f,-3f,out _),"side escape");
            Check(!model.TrySample(Level.Ramp,wall,mouth,top,out _),"on wall");
            Check(!model.TrySample(Level.Lower,wall,end,top,out _),"throat");
            float outside=wall+(wall<cx?-1:1);
            var upper=Sample(Level.Upper,outside,mouth-1,top);
            Move(upper,outside,aisle,-2f,Level.Upper);
            Move(upper,cx,1482f,-3f,Level.Upper);
            Check(!model.TryMove(middle,outside,end+.001f,-2f,out _),"diagonal escape");
            Check(!model.TryMove(Sample(Level.Lower,outside,end+.001f,-2f),cx,1482f,-3f,out _),
                  "diagonal entry");
        }
        Check(!model.TryRecover(default,0,out _),"missing safe pose");
        Check(!model.TryRecover(new Pose(Level.Lower,cx,mouth,floor),top,out _),"invalid safe pose");
        foreach(float h in new[]{float.NaN,float.PositiveInfinity,top}){
            var stale=new Pose(Level.Lower,cx,aisle,h);
            Check(!model.TryMove(stale,cx,aisle,top,out _),"invalid origin height");
            Check(!model.TryRecover(stale,top,out _),"invalid recovery height");
        }
        Check(model.TryRecover(Sample(Level.Upper,cx,aisle,top),top+.1f,out var refreshed)
              &&refreshed.Height==top+.1f,"upper recovery uses current terrain");
        Check(!model.TryMove(low,float.NaN,aisle,-2f,out _),"invalid coordinate");
        Check(!model.TryMove(low,walls[0][2].GetSingle(),aisle,-2f,out _),"west edge");
        Check(!model.TryMove(low,walls[1][0].GetSingle(),aisle,-2f,out _),"east edge");
        Check(!model.TryMove(low,cx,walls[2][1].GetSingle(),-2f,out _),"south edge");
        Sample(Level.Lower,walls[0][2].GetSingle()+.001f,aisle,top);
        Sample(Level.Lower,walls[1][0].GetSingle()-.001f,aisle,top);
        Sample(Level.Lower,cx,walls[2][1].GetSingle()-.001f,top);
        Console.WriteLine("PASS wall bounds, off-ramp exclusion, invalid recovery and diagonal cuts");

        BoltwoodSupport off=default;
        Check(!off.TrySample(Level.Lower,cx,aisle,0,out _),"disabled lower");
        Check(!off.TrySample(Level.Ramp,cx,mouth,0,out _),"disabled ramp");
        Check(off.TryMove(Sample(Level.Upper,cx,mouth-1,top),cx,aisle,-2.14f,out var original)
              &&original.Surface==Level.Upper&&original.Height==-2.14f,"disabled crossing");
        for(int i=0;i<1000;i++){
            float x=-1200+i*.5f,h=i*.017f-21f;
            var p=Sample(Level.Upper,x,mouth-1,h);
            var q=Move(p,x,aisle,h,Level.Upper);
            Check(q.East==x&&q.South==aisle&&q.Height==h,"unrelated surface unchanged");
        }
        Console.WriteLine($"PASS default disabled and non-garage parity. {checks} assertions.");
    }
}
