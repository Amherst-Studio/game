# powershell -ExecutionPolicy Bypass -File scripts/check-move33.ps1
# Compile the actual mover in memory, without Unity or a project file.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw (Join-Path $PSScriptRoot '../Assets/Amherst/Move33.cs')
Add-Type -TypeDefinition ($source + @'

namespace Amherst {
    public static class CheckMove33 {
        const float Deg=(float)Math.PI/180;
        static int failures;
        static readonly double[,] path=new double[12,2];

        static void Run(string name,int hz,float initial,float angle,float top){
            var body=new Move33();
            float speed=initial,heading=0,peak=0,firstRate=0,full=0;
            double x=0,y=0,back=0,error=0;
            int off=0,first=0;
            bool planted=false,ok=true;
            for(int i=0;i<2*hz;i++){
                float goal=angle*Deg,want=top,dt=1f/hz;
                if(name=="circle"){goal=(i+.5f)*180*Deg/hz;want=Move33.Demand(Move33.Walk,.25f);}
                if(name=="half")want=Move33.Demand(Move33.Walk,.5f);
                float before=heading,dx,dy;
                if((name=="release"||name=="redirect")&&(i+1)*10>3*hz){
                    if(i*10<3*hz){
                        float until=.3f-i/(float)hz;
                        body.Step(until,goal,want,ref speed,ref heading,out dx,out dy);
                        x+=dx;y+=dy;dt-=until;before=heading;
                    }
                    if(name=="release")want=0;else goal=0;
                }
                if(name=="zigzag"){
                    // Split at the input edge even when .4 s falls between samples.
                    int leg=i*5/(2*hz);
                    goal=(leg%2==0?45:-45)*Deg;
                    float until=(leg+1)*.4f-i/(float)hz;
                    if(until<dt-.00001f){
                        body.Step(until,goal,want,ref speed,ref heading,out dx,out dy);
                        x+=dx;y+=dy;dt-=until;goal=-goal;
                    }
                }
                float entry=speed;
                body.Step(dt,goal,want,ref speed,ref heading,out dx,out dy);
                // A frame crossing 1 m/s may already include part of the pivot.
                if(body.Braking&&speed>1)ok&=Math.Abs((entry-speed)/dt-10)<.01&&Math.Abs(heading-before)<.001;
                x+=dx;y+=dy;
                double d=Math.Sqrt(dx*dx+dy*dy),along=dx*Math.Sin(heading)-dy*Math.Cos(heading);
                if(first==0&&d>.00001)first=i+1;
                if(d>dt&&along<d*Math.Cos(25*Deg))off++;
                back+=Math.Max(0,-along);
                planted|=body.Planted;
                float rate=Math.Abs(heading-before)*hz/Deg;
                peak=Math.Max(peak,rate);
                if(i==0)firstRate=rate;
                if(full==0&&speed>=top-.001f&&Math.Cos(heading-goal)>(name=="circle"?.98:.9999))full=(i+1f)/hz;
                if(name=="release"&&want==0&&(body.Planted||Math.Abs(heading-before)>.0001))ok=false;
                if(name=="circle"&&i>hz/4&&Math.Abs(speed-top)>.001f)ok=false;
                if((i+1)%(hz/6)==0){
                    int j=(i+1)/(hz/6)-1;
                    if(hz==30){path[j,0]=x;path[j,1]=y;}
                    double ex=x-path[j,0],ey=y-path[j,1];
                    error=Math.Max(error,Math.Sqrt(ex*ex+ey*ey));
                }
            }
            ok&=off<=hz*.1&&back<=.05&&first>0&&first<=2&&error<.01;
            ok&=Math.Abs(speed-(name=="release"?0:top))<.001&& !body.Planted;
            if(name=="jog180")ok&=planted&&full>=.8&&full<=1;
            if(name=="sprint180")ok&=planted&&full>0;
            if(name=="jog90"||name=="sprint90")ok&=Math.Abs(peak*Deg*initial-11)<.03&&full>0;
            if(name.StartsWith("spot"))ok&=peak>=360&&peak<=450&&firstRate<peak*.6f&&full>0;
            if(name=="circle"||name=="zigzag")ok&= !planted;
            if(name=="circle")ok&=full>0&&heading>350*Deg&&peak<200;
            if(name=="redirect")ok&=Math.Abs(heading)<.001;
            if(name=="release")ok&=planted&&speed==0;
            if(!ok)failures++;
            Console.WriteLine("{0,3} {1,-10} {2} off={3} back={4:F3}m full={5:F3}s first={6} peak={7:F1} path={8:F2}mm",
                hz,name,ok?"PASS":"FAIL",off,back,full,first,peak,error*1000);
        }
        public static int Main(){
            if(Move33.Walk!=1.6f||Move33.Jog!=3.6f||Move33.Sprint!=6.9f||Move33.Demand(Move33.Sprint,.5f)!=3.1f)
                throw new Exception("Gait speeds changed");
            foreach(string test in new[]{"jog90","sprint90","jog180","sprint180","spot90","spot180","zigzag","circle","release","redirect","half","walk"}){
                float top=test.StartsWith("sprint")?6.2f:test=="circle"?.9f:test=="half"?1.8f:test=="walk"?1.6f:3.6f;
                float initial=test.StartsWith("spot")||test=="circle"||test=="half"||test=="walk"?0:top;
                float angle=test.EndsWith("90")?90:test=="half"||test=="walk"?0:180;
                foreach(int hz in new[]{30,60,144})Run(test,hz,initial,angle,top);
            }
            return failures;
        }
    }
}
'@)
exit [Amherst.CheckMove33]::Main()
