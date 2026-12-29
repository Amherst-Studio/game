using System;
using System.Globalization;

namespace Amherst
{
    // Damage fractions, 0 sound to 1 ruined. Wheels in Drive10 order, steering in degrees.
    public sealed class Wreck31Damage
    {
        public enum Zone { Front, Rear, Left, Right, Wheel, Roof, Water }
        public enum Step { Sound, Rattle, Steam, Smoke, Dead, Fire, Wreck }
        public float engine,cooling,fuel,left,right,steeringOffset;
        public readonly float[] wheel=new float[4];
        internal byte[] deform124;
        internal int deform124Parts;
        public float fire,ash,cycle;
        public bool exploded;
        public const float Fuse=15,Breakdown=.8f;
        public bool Burning=>fire>0&&!exploded;
        public bool Repairable=>!Burning&&!exploded;
        public bool Empty=>!exploded&&engine+cooling+fuel+left+right+Math.Abs(steeringOffset)+wheel[0]+wheel[1]+wheel[2]+wheel[3]==0;
        // Only states produced by Save and Load can start a new garage car.
        public bool GarageSave=>fire==0&&ash==0&&cycle==0&&(!exploded||engine==1&&Flats==15);
        public void Cool(){
            if(Burning)engine=Math.Max(.8f,Math.Min(.95f,engine));
            fire=ash=cycle=0;
        }
        // Damage alone always ends in fire. Only water, or a fire that was saved, leaves a dead car cold.
        public bool Dead=>exploded||Burning||engine>=Breakdown;
        public bool Stalled=>!Dead&&engine>=.58f&&cycle>=4;
        public float Power=>Dead||Stalled?0:engine>=.58f?(cycle%1<.16f?.07f:.48f):
            Stage>=Step.Steam?.72f:1;
        // Fleet, knife and shared parked cars use a left-first mask.
        public int Flats=>((DriveFlats&5)<<1)|((DriveFlats&10)>>1);
        public int DriveFlats {
            get {
                int mask=0;
                for(int i=0;i<4;i++)if(wheel[i]>=1)mask|=1<<i;
                return mask;
            }
        }
        public Step Stage=>exploded?Step.Wreck:Burning?Step.Fire:Dead?Step.Dead:
            engine>=.58f?Step.Smoke:engine>=.36f||cooling>=.46f?Step.Steam:
            Math.Max(Math.Max(engine,fuel),Math.Max(left,right))>=.16f||Flats!=0?Step.Rattle:Step.Sound;
        public static float Energy(float dv)=>dv<=5?0:Math.Min(.21f,(dv*dv-25)/1150);
        public static float ContactEnergy(float gap,float closing,float dv)=>gap>.05f?0:Energy(Math.Min(closing,dv));
        public static float Pressure(float metres)=>Clamp(1-metres/12);
        public static float Harm(float metres)=>120*Pressure(metres);
        static float Clamp(float x)=>Math.Min(1,Math.Max(0,x));
        // x and z in half widths and half lengths. Height in metres.
        public static Zone Locate(float x,float z,float height,out int corner){
            corner=(x<0?1:0)+(z<0?2:0);
            if(height<.55f&&Math.Abs(x)>.68f&&Math.Abs(Math.Abs(z)-.61f)<.23f)return Zone.Wheel;
            return z>.55f?Zone.Front:z<-.55f?Zone.Rear:x<0?Zone.Left:Zone.Right;
        }
        public void Impact(Zone zone,int corner,float amount,bool shot=false){
            if(exploded||Burning||!(amount>0))return;
            float bend=(corner%2==0?1:-1)*amount;
            switch(zone){
                case Zone.Front: engine+=amount;cooling+=1.2f*amount;break;
                case Zone.Rear: fuel+=amount;engine+=.35f*amount;break;
                case Zone.Water: engine=Math.Min(.95f,engine+amount);cooling+=amount;break;
                case Zone.Roof: engine+=amount;cooling+=amount;left+=amount;right+=amount;break;
                case Zone.Wheel: wheel[corner]=Clamp(wheel[corner]+(shot?1:amount*3));break;
                default:
                    if(zone==Zone.Left)left+=amount;else right+=amount;
                    engine+=amount*.48f;wheel[corner]=Clamp(wheel[corner]+amount*1.6f);break;
            }
            if(zone!=Zone.Water)steeringOffset=Math.Max(-2.5f,Math.Min(2.5f,steeringOffset+bend*(zone==Zone.Wheel?5:2)));
            engine=Clamp(engine);cooling=Clamp(cooling);fuel=Clamp(fuel);left=Clamp(left);right=Clamp(right);
            // The engine breaks down and catches fire in the same moment. The explosion follows after Fuse.
            if(zone!=Zone.Water&&(engine>=Breakdown-.00001f||fuel>=.99999f&&zone==Zone.Rear))fire=Fuse;
        }
        public void Blast(float distance)=>Impact(Zone.Front,0,Pressure(distance)*1.55f);
        // Only the authority crosses the fuse boundary.
        public bool Advance(float dt,bool authority=true){
            if(exploded){ash=Math.Max(0,ash-dt);return false;}
            if(!Burning){
                if(engine>=.58f&&!Dead)cycle=(cycle+dt)%6;
                return false;
            }
            fire-=dt;
            if(fire>0)return false;
            if(!authority){fire=.001f;return false;}
            fire=0;exploded=true;ash=16;engine=1;
            for(int i=0;i<4;i++)wheel[i]=1;
            return true;
        }
        // Save only cold mechanical state. A burning vehicle loads disabled, without a live fuse.
        public string Save(){
            var fields=new[]{engine,cooling,fuel,left,right,steeringOffset,wheel[0],wheel[1],wheel[2],wheel[3],exploded?1:0,Burning?1:0};
            var text=string.Join(",",Array.ConvertAll(fields,x=>x.ToString("R",CultureInfo.InvariantCulture)));
            return deform124==null?text:text+","+Convert.ToBase64String(deform124);
        }
        public static Wreck31Damage Load(string value,bool legacy=false){
            var d=new Wreck31Damage();
            if(string.IsNullOrEmpty(value))return d;
            var fields=value.Split(',');
            if(fields.Length!=12&&fields.Length!=13)return d;
            if(fields.Length==13&&fields[12].Length==1444){
                try{d.deform124=Convert.FromBase64String(fields[12]);}
                catch(FormatException){d.deform124=null;}
                if(d.deform124?.Length!=1082)d.deform124=null;
            }
            float Read(int i)=>float.TryParse(fields[i],NumberStyles.Float,CultureInfo.InvariantCulture,out float x)&&!float.IsNaN(x)?
                i==5?Math.Max(-2.5f,Math.Min(2.5f,x)):Clamp(x):0;
            d.engine=Read(0);d.cooling=Read(1);d.fuel=Read(2);d.left=Read(3);d.right=Read(4);
            d.steeringOffset=Read(5);for(int i=0;i<4;i++)d.wheel[legacy?i^1:i]=Read(i+6);
            d.exploded=Read(10)>0;
            d.fire=Read(11);d.Cool();
            return d;
        }
    }
}
