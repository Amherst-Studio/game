using System.Numerics;
using static System.MathF;

namespace Amherst
{
    // Positions are east, height, south. A site is the heel with the sole laid flat.
    internal struct Weight134Shoe
    {
        internal Vector3 Site,Point;
        internal float Yaw,Pitch,Arc,Swing,Stance;
        internal bool Planted,Ready,Toe,Slipping;
        Vector3 release,baseAt;
        float rest,frame,fromYaw,siteYaw,fromPitch,sitePitch,flight,clearance,strike,roll,arrival;
        bool airborne,gather,redirect;
        float resume;
        int impact;

        static float Unit(float t)=>System.Math.Clamp(t,0,1);
        static float Ease(float t){t=Unit(t);return t*t*(3-2*t);}
        static float Scale(float lo,float hi,float value)=>Ease((value-lo)/(hi-lo));
        static float Blend(float a,float b,float t)=>a+(b-a)*t;
        static float Signed(float angle,float limit)=>System.Math.Clamp(angle,-limit,limit);
        static Vector3 Offset(Vector2 p)=>new(p.X,0,p.Y);

        internal void Reset(Vector3 heel,float yaw,float pitch,Vector3 root){
            this=default;
            Point=Site=heel;
            Yaw=siteYaw=yaw;
            Pitch=sitePitch=pitch;
            baseAt=root;
            Ready=Planted=true;
        }

        // Predict only the time remaining to the plant. The planted foot never follows this prediction.
        internal Vector3 Predict(in Weight134Body body,int sign,Vector3 root,out float heading){
            if(gather){
                heading=body.Yaw+sign*.08f;
                var f=Weight134Body.Forward(body.Yaw);
                float stop=body.Speed*body.Speed/10;
                return root+Offset(new Vector2(-f.Y,f.X)*(body.Height*.056f*sign)+f*(stop+sign*.032f));
            }
            bool trailing=sign==body.Support;
            float remaining=body.Remaining+(trailing?body.SecondsPerStep:0);
            float speed=body.Speed;
            float target=body.Stride/Max(.01f,body.SecondsPerStep);
            float accel=body.Recovering&&speed>.01f?-4.95f*Vector2.Dot(body.Disturbance,body.Velocity)/(Max(.01f,body.Disturbance.Length())*speed):body.Braking?-5.5f:Signed((target-speed)/Max(.01f,remaining),3.1f);
            float terminal=Max(0,speed+remaining*accel);
            float travel=.5f*(speed+terminal)*remaining;
            if(accel<0&&terminal==0)travel=speed*speed/(-2*accel);
            heading=body.StepYaw;
            if(body.Reversing&&speed>3.65f)heading=body.Yaw;
            Vector2 forward=Weight134Body.Forward(heading);
            Vector2 normal=new(-forward.Y,forward.X);
            Vector2 course=speed>.04f?body.Velocity/speed:forward;
            if(body.Turning&&speed<.4f)travel=0;
            float width=body.Height*.056f;
            float outer=Scale(1,20,-body.Bank*sign);
            width*=1+.8f*outer+.6f*body.Spread+(body.Turning?.45f:0);
            if(body.ShortStep)width+=.047f;
            float ahead=Min(body.Height*.20f,terminal*body.ContactSeconds*.39f);
            if(body.Braking)ahead=Min(ahead+.052f,body.LastPlant?.12f:body.Height*.245f);
            if(body.ShortStep)ahead*=.76f;
            var next=normal*(sign*width)+course*ahead;
            // Near touchdown the actual stance and grade are known.
            if(!trailing){
                float known=Scale(.12f,.85f,body.Phase);
                var planned=body.NextFoot-body.Center;
                if(body.ShortStep)planned+=normal*(sign*.047f);
                next=Vector2.Lerp(next,planned,known);
            }
            if(body.Reversing||Abs(body.Bank)>5){
                // The braking foot must still be on its own side when the pelvis comes around.
                float side=Vector2.Dot(next,normal);
                next+=normal*(sign*Max(width,sign*side)-side);
            }
            if(body.Reversing){
                // Open the inside knee toward the exit while the outside foot is still loaded.
                float open=Scale(4.1f,2.1f,speed)*Scale(0,2,body.YawRate*sign);
                next=Vector2.Lerp(next,forward*.065f+normal*(sign*.25f),open);
            }
            float skid=Scale(.15f,.65f,body.Spread);
            if((!body.Recovering||body.Slipping)&&skid>0){
                // Keep the feet under the center while both the boot and the body slide.
                next=Vector2.Lerp(next,normal*(sign*width)+course*.065f,skid);
                travel=Blend(travel,speed*remaining,skid);
            }
            return root+Offset(course*travel+next);
        }

        // Begin the swing from the last solved ankle, including any rotation about the toe.
        internal bool Advance(in Weight134Body body,int sign,Vector3 root,Vector3 heel,float dt,bool remote=false){
            if(dt<=0)return false;
            frame=dt;
            redirect=impact!=body.Impact&&!Planted&&Swing<.76f;
            impact=body.Impact;
            if(redirect){
                // The old landing may be a meter past the new capture point. Replan from the actual shoe.
                resume=Swing;
                release=heel;
                fromYaw=Yaw;fromPitch=Pitch;
                clearance=0;
            }
            bool stance=body.Support==sign;
            bool moving=body.Active&&!body.Caught;
            bool drive=stance&&body.Planted;
            if(remote&&drive&&body.Reversing&&body.Speed>3.65f){
                // The interpolated root can pass a pinned shoe before the next phase sample arrives.
                // Shorten the incoming reach once. After contact only release, never drag the pin.
                float reach=body.Height*Weight134Stance.CutReach;
                var gap=Site-root;
                float length=gap.X*gap.X+gap.Z*gap.Z;
                if(airborne&&!Planted)drive=false;
                else if(length>reach*reach){
                    if(Planted)drive=false;
                    else Site=root+new Vector3(gap.X,0,gap.Z)*(reach/Sqrt(length))+new Vector3(0,gap.Y,0);
                }
            }
            bool down=!moving||drive;
            if(Planted&&(body.Starting||body.Turning&&!body.Reversing)&&body.Phase<.10f)down=true;
            var delta=root-baseAt;
            baseAt=root;
            bool wasDown=Planted;
            Slipping=body.Slipping&&drive;
            // The last braking plant bears the load while the trailing foot comes in under the hip.
            rest=body.Active?0:rest+dt;
            if(!moving&&(!stance||rest>.30f)&&!body.Falling){
                var f=Weight134Body.Forward(body.Yaw);
                var line=Offset(new Vector2(-f.Y,f.X)*(body.Height*.056f*sign)+f*(sign*.032f));
                var gap=root+line-heel;
                // Uncross the turn and bring the trailing foot back under the free hip.
                if(!gather&&Planted&&gap.X*gap.X+gap.Z*gap.Z>(stance?.173f*.173f:.145f*.145f)){
                    gather=true;
                    Planted=Toe=false;
                    fromYaw=Yaw;fromPitch=Pitch;
                    release=heel;
                    roll=Swing=flight=resume=0;
                    strike=0;
                    clearance=.041f;
                }
                if(gather){
                    Swing=Min(1,Swing+dt/.265f);
                    if(Swing<1)return Swing<.78f;
                }
            }
            gather=false;
            if(down){
                if(!Planted){
                    // An interrupted recovery may settle between samples.
                    if(!moving&&!stance&&Swing<.96f){
                        Swing=Min(1,Swing+dt/.2f);
                        return false;
                    }
                    Yaw=siteYaw;
                    Pitch=sitePitch;
                    Point=Site;
                    Planted=true;
                    Toe=false;
                    arrival=0;
                }
                if(Slipping){
                    // Touchdown already includes this frame's travel. Let the hips catch up to a skidding heel.
                    if(wasDown)Site+=delta;
                    var f=Weight134Body.Forward(body.Yaw);
                    float far=Vector3.Dot(Site-root,Offset(f));
                    Site-=Offset(f)*(Max(0,far-.17f)*Unit(dt*12));
                    Point=Site;
                }
                Stance=drive?Unit(body.Phase/body.Duty):0;
                if(moving&&drive){
                    float peel=Scale(.52f,.99f,Stance);
                    if(body.Reversing&&body.YawRate*sign< -1)peel=Max(peel,Scale(.16f,.61f,Stance));
                    float effort=Scale(.35f,3.65f,body.Speed);
                    float press=Blend(24,58,effort)*Scale(.25f,1.35f,body.Speed);
                    // On the first push the back knee extends before the heel starts to lift.
                    press=Max(press,body.Launch*(body.Starting?21:31)*Scale(.13f,.7f,Stance));
                    if(body.ShortStep||body.Turning)press*=.36f;
                    if(body.Reversing&&body.YawRate*sign< -1)press=Max(press,28);
                    if(Slipping)press=0;
                    // A weight-bearing heel rolls onto a stationary ball of the foot.
                    roll=Blend(roll,press*peel,Unit(22*dt));
                    if(roll>1)Toe=true;
                }else roll=Max(0,roll-190*dt);
                if(roll==0&&Toe){
                    Site.X=heel.X;Site.Z=heel.Z;
                    Toe=false;
                }
                if(body.Turning){
                    float error=Weight134Body.Angle(siteYaw,body.Yaw);
                    float give=Toe&&body.YawRate*sign<0?.22f:.84f;
                    siteYaw+=Signed(error-Signed(error,give),6.8f*dt);
                }
                arrival+=dt;
                float rock=strike*(1-Scale(0,.10f,arrival));
                Yaw=siteYaw;
                Pitch=sitePitch+roll-rock;
                Point=Site;
                Swing=Arc=0;
                return false;
            }

            if(Planted){
                resume=0;
                Planted=Toe=false;
                release=heel;
                fromYaw=Yaw;fromPitch=Pitch;
                clearance=roll=0;
                flight=stance?1-body.Duty:0;
                airborne=stance;
                Swing=0;
            }
            if(!stance)airborne=false;
            float phase=airborne?(body.Phase-body.Duty)/(2-body.Duty):(flight+body.Phase)/(1+flight);
            if(body.Starting||body.Turning&&!body.Reversing)phase=Unit((phase-.10f)/.9f);
            Swing=Max(Swing,Unit(phase));
            // Leave the last few centimeters alone so a curb cannot steal a landing.
            return Swing<.83f||Swing<=dt/Max(.01f,body.SecondsPerStep);
        }

        internal void Aim(in Weight134Body body,Vector3 site,float yaw,float pitch){
            if(redirect||Swing<.22f||body.Braking&&Swing<.33f&&Abs(pitch)>1)Site=site;
            else if(Abs(site.Y-Site.Y)<.085f||Abs(pitch)>1&&Abs(sitePitch-pitch)<5){
                // Commit to a riser early. Ease a late change of plan into the remaining arc.
                var delta=site-Site;
                float length=delta.Length();
                float limit=frame*(.92f+body.Speed*.65f+(body.Reversing?4:0));
                if(length>limit)delta*=limit/length;
                Site+=delta*(1-Scale(.65f,.84f,Swing));
            }
            siteYaw=yaw;
            sitePitch=pitch;
            float stride=Scale(.07f,1.3f,body.Speed);
            strike=(body.Braking?12:8)*stride*(1-body.Spread)*(1-.78f*Scale(2,6,body.Speed));
            float running=Scale(1.6f,6.4f,body.Speed);
            float toe=body.Turning?.065f:.024f+.028f*stride+.17f*running;
            if(body.ShortStep)toe*=.72f;
            if(!body.Recovering)toe*=1-.8f*body.Spread;
            float obstacle=Min(.095f,body.Lift);
            clearance=Max(clearance,(toe+obstacle)*(1-resume));
        }

        // Use the incoming pose between contacts. A riser needs the knee up before the toe advances.
        internal void Sample(in Weight134Body body){
            if(Planted)return;
            float t=Unit((Swing-resume)/(1-resume));
            float rise=Site.Y-release.Y;
            float up=Scale(.045f,.36f,rise),down=Scale(.045f,.36f,-rise);
            float across=Ease((t-.11f*up)/(1-.11f*up-.08f*down));
            float vertical=Ease(t+.16f*(up-down)*4*t*(1-t));
            float bell=4*t*(1-t);
            Arc=bell*bell;
            Point=Vector3.Lerp(release,Site,across);
            Point.Y=Blend(release.Y,Site.Y,vertical)+Arc*clearance;
            if(body.Reversing){
                // Sweep the outside foot clear of the inside calf as the hips turn past it.
                var f=Weight134Body.Forward(body.Yaw);
                float outside=Scale(.1f,1.8f,-body.YawRate*(airborne?body.Support:-body.Support));
                Point+=Offset(new Vector2(-f.Y,f.X))*((airborne?body.Support:-body.Support)*outside*Arc*.20f);
            }
            Yaw=fromYaw+Weight134Body.Angle(fromYaw,siteYaw)*Scale(.03f,.94f,t);
            float lift=gather?5:Blend(13,48,Scale(1.1f,5,body.Speed));
            if(body.Turning||body.ShortStep)lift*=.4f;
            Pitch=Blend(fromPitch,sitePitch-strike,Scale(.12f,.94f,t))+lift*Arc*(1-Scale(.36f,.8f,t));
        }
    }
}
