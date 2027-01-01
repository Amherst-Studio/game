using System;
using System.Numerics;
using static Amherst.Weight134Body;

namespace Amherst {
    public static class CheckMove33 {
        const float Deg=MathF.PI/180;
        static readonly Weight134Ground ground=new Weight134Ground(Weight134Surface.Asphalt);

        static bool Run(string name,int hz,float initial,float angle,float top,Vector2[] path){
            var body=new Weight134Body();
            body.Reset(0,Forward(0)*initial);
            body.Effort.Training=body.Effort.Carry=0;
            var brake=new Weight134BrakeStudy{Speed=initial};
            Vector2 position=default;
            float peak=0,firstRate=0,full=0,turn=0,bank=0,back=0,error=0;
            int off=0,first=0;
            bool reversed=false,pivot=false,ok=true;
            for(int i=0;i<path.Length*hz/6;i++){
                float before=body.Yaw,goal=angle*Deg,want=top;
                Vector2 move=default;
                // Replay identical input at each render rate, splitting frames at command edges.
                int tick=i*(Hz/hz),end=tick+Hz/hz;
                while(tick<end){
                    int next=end;
                    if(name=="circle"){
                        // Use the highest capture rate for the stick, independent of frame length.
                        const int sampleTicks=Hz/144;
                        int sample=tick/sampleTicks;
                        goal=(sample+.5f)*sampleTicks*180*Deg/Hz;
                        next=Math.Min(next,(sample+1)*sampleTicks);
                    }
                    if(name=="release"||name=="redirect"){
                        if(tick<3*Hz/10)next=Math.Min(next,3*Hz/10);
                        else if(name=="release"){want=0;goal=body.Yaw;}
                        else goal=0;
                    }
                    if(name=="zigzag"){
                        int leg=tick/(2*Hz/5);
                        goal=(leg>=4||leg%2==0?45:-45)*Deg;
                        if(leg<4)next=Math.Min(next,(leg+1)*(2*Hz/5));
                    }
                    float yawRate=body.YawRate;
                    move+=body.Advance((next-tick)/(float)Hz,new Weight134Request(goal,want),ground);
                    tick=next;
                    ok&=!body.Falling&&body.Force<=1.001f*body.Load*ground.Shoe.Grip;
                    if(name=="zigzag"&&tick%(2*Hz/5)==0)ok&=body.Velocity.X*goal>0;
                    // With no drive, compare the entire stop to the independent contact integral.
                    if(name=="release"||(body.Braking&&initial>0)){
                        brake.Read(tick,0,ground);
                        ok&=Math.Abs(body.Speed-brake.Speed)<.001&&Math.Abs(body.Distance-brake.Distance)<.5f*Sprint/Hz+.002f;
                        if(body.Speed>1)ok&=Math.Abs(body.Velocity.X)<.001&&body.Velocity.Y<0;
                        if(body.Speed>3.65f)ok&=Math.Abs(body.Yaw)<.001;
                    }
                    if(want==0){
                        ok&=!body.Reversing&&!body.Turning&&Math.Abs(body.YawRate)<=Math.Abs(yawRate);
                        if(yawRate==0)ok&=Math.Abs(body.Yaw-goal)<.0001;
                    }
                    reversed|=body.Reversing;
                    pivot|=body.Turning&&body.Planted;
                }
                position+=move;
                // Travel and facing are separate during a weighted turn. A start first shifts the load.
                float d=move.Length(),along=body.Speed>0?Vector2.Dot(move,body.Velocity/body.Speed):0;
                if(first==0&&(d>.00001||initial==0&&Math.Abs(body.Shift)>.00001))first=i+1;
                if(d>1f/hz&&along<d*Math.Cos(25*Deg))off++;
                back+=Math.Max(0,-along);
                float rate=Math.Abs(body.Yaw-before)*hz/Deg;
                peak=Math.Max(peak,rate);
                bank=Math.Max(bank,Math.Abs(body.Bank));
                if(i==0)firstRate=rate;
                float time=(i+1f)/hz;
                if(want>0&&turn==0&&Math.Abs(Angle(body.Yaw,goal))<2*Deg&&Vector2.Dot(body.Velocity,Forward(goal))>.35f)turn=time;
                if(full==0&&body.Speed>=top-.001f&&Math.Cos(body.Yaw-goal)>(name=="circle"?.98:.9999))full=time;
                if(name=="circle"&&full>0)ok&=Math.Abs(body.Speed-top)<.001f;
                ok&=Vector2.Distance(position,body.Center)<.01f;
                if((i+1)%(hz/6)==0){
                    int j=(i+1)/(hz/6)-1;
                    if(hz==30)path[j]=position;
                    error=Math.Max(error,Vector2.Distance(position,path[j]));
                }
            }
            ok&=off<=hz*.1&&back<=.05&&first>0&&first<=2&&error<.01;
            ok&=!body.Reversing&&!body.Turning&&!body.Braking;
            if(name=="release")ok&=reversed&&pivot&&!body.Active&&body.Speed==0;
            else ok&=full>0&&Math.Abs(body.Speed-top)<.001;
            if(name=="redirect")ok&=reversed&&pivot&&Math.Abs(body.Yaw)<.001;
            // Weight134Probe measures cuts by exit direction and bank, before acceleration finishes.
            if(name.StartsWith("jog")||name.StartsWith("sprint")){
                ok&=turn>0&&turn<2&&bank>4&&full-turn<=(top==Sprint?3.6f:1.4f);
                if(angle==180)ok&=reversed&&pivot&&brake.Ticks>0&&full-turn>=(top==Sprint?2.45f:.95f);
                else ok&=!reversed&&!pivot;
                if(name=="sprint180")ok&=turn>=1.09f&&turn<=1.53f;
            }
            if(name.StartsWith("spot"))ok&=pivot&&!reversed&&Math.Abs(peak-321)<.03&&firstRate<peak*.6f;
            if(name=="spot180")ok&=turn>=.6f&&turn<=.81f;
            if(name=="circle"||name=="zigzag")ok&=!pivot&&!reversed;
            if(name=="circle")ok&=full<=.82f&&body.Yaw>350*Deg&&peak<200;
            if(name=="zigzag")ok&=Math.Abs(body.Yaw-45*Deg)<.001&&Math.Abs(peak-282)<.03;
            if(name=="walk")ok&=full<=.82f;
            Console.WriteLine($"{hz,3} {name,-10} {(ok?"PASS":"FAIL")} off={off} back={back:F3}m full={full:F3}s first={first} peak={peak:F1} turn={turn:F3}s path={error*1000:F2}mm");
            return ok;
        }

        public static int Main(){
            if(Walk!=1.6f||Jog!=3.6f||Sprint!=6.9f||Move33.RunDelay!=.8f||
               Move33.Demand(Sprint,.5f)!=3.45f||Move33.Demand(Walk,.5f)!=1.8f||Move33.Demand(Walk,.25f)!=.9f)
                throw new Exception("Gait speeds changed");
            int failures=0;
            foreach(string test in new[]{"jog90","sprint90","jog180","sprint180","spot90","spot180","zigzag","circle","release","redirect","half","walk"}){
                float top=test.StartsWith("sprint")?Sprint:test=="circle"?Move33.Demand(Walk,.25f):test=="half"?Move33.Demand(Walk,.5f):test=="walk"?Walk:Jog;
                float initial=test.StartsWith("spot")||test=="circle"||test=="half"||test=="walk"?0:top;
                float angle=test.EndsWith("90")?90:test=="half"||test=="walk"?0:180;
                // Two seconds of inputs, then hold the last command for recovery after cuts.
                int seconds=top==Sprint?6:test=="zigzag"?4:2;
                var path=new Vector2[seconds*6];
                foreach(int hz in new[]{30,60,144})if(!Run(test,hz,initial,angle,top,path))failures++;
            }
            return failures;
        }
    }
}
