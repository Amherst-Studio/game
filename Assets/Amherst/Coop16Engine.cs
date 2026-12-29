// Co-op's two needs of the activity engine: a guest's
// engine never steps and only holds what the host's one says, and on the host a player who
// stayed keeps the others' walking off from failing the activity.
using System;
using Amherst.Net16;
namespace Amherst.Activities {
    public sealed partial class Engine {
        const int Coop16Marks=24;

        // The single-player engine only checks Busted during a wanted step.
        // Co-op has already selected the responsible seat, even on a quiet job.
        internal void Coop29Taken(){
            if(State==State.Running&&In.Busted&&!Hot())Fail("The job ended when the crew went down.");
        }

        /// <summary>Conditions that mean somebody walked off. While someone has not, their hold stays empty.</summary>
        public void Coop16Spare(Func<Condition,bool> someoneStays){
            if(State!=State.Running||Now==null)return;
            Coop16Spare(Now.Always,alwaysHold,someoneStays);
            Coop16Spare(Now.Steps[StepIndex].Fail,failHold,someoneStays);
        }
        static void Coop16Spare(Condition[] ways,float[] hold,Func<Condition,bool> someoneStays){
            for(int i=0;i<ways.Length;i++){
                var c=ways[i];
                bool walkOff=c.Is==Is.Near&&!c.Not&&c.Min>0||c.Is==Is.Away&&!c.Not||c.Is==Is.In&&c.Not;
                if(walkOff&&someoneStays(c))hold[i]=0;
            }
        }
        public void Coop16Place(Condition c,out float x,out float y){var p=Book.Places[Spot(c.Place)];x=p.StandX;y=p.StandY;}

        public void Coop16Write(Net16Writer w){
            int start=w.Length;
            Heist29WriteState(w);
            if(w.Ok)w.U32(Heist29Sum(w.Data,start,w.Length));
        }
        // Cover just the engine snapshot. Actor transforms follow in Coop16Missions.
        static uint Heist29Sum(byte[] data,int start,int end){
            uint sum=2166136261;
            for(int i=start;i<end;i++)sum=unchecked((sum^data[i])*16777619);
            return sum;
        }
        static void WriteFlags47(Net16Writer output,bool[] flags){
            for(int i=0;i<flags.Length;i+=8){
                int bits=0;
                for(int k=0;k<8&&i+k<flags.Length;k++)if(flags[i+k])bits|=1<<k;
                output.Byte(bits);
            }
        }
        void Heist29WriteState(Net16Writer w){
            w.Byte((int)State);
            WriteFlags47(w,Open);
            WriteFlags47(w,Offered);
            for(int i=0;i<Times.Length;i++){
                w.Byte(Math.Min(255,Times[i]));
                w.Byte(Stars[i]|(Book.Activities[i].Plan>=0&&When[i]<0?128:0));
            }
            if(State==State.Idle)return;
            w.Byte(Now.Index);w.Byte(StepIndex);
            w.Byte(Look);w.Byte(Posted);w.Byte(Hush<0?255:Math.Min(254,(int)MathF.Ceiling(Hush)));
            for(int i=0;i<picked.Length;i++)w.U16(picked[i]);
            w.F32(TimeLeft);w.F32(Cargo);w.F32(Holding);w.F32(Warn);w.F32(Seconds);
            int warn=-1;for(int i=0;i<texts.Length&&warn<0&&Warn>0;i++)if((object)texts[i]==WarnText)warn=i;
            w.U16(warn+1);
            w.U16(Count);w.U16(Of);w.Byte(Missing+1);w.Byte(Hits);w.Byte(Fails);
            int asked=Question==null?-1:Array.IndexOf(Now.Steps[StepIndex].Need,Question);
            w.Byte(asked+1);
            int marks=Math.Min(MarkerCount,Coop16Marks);w.Byte(marks);
            for(int i=0;i<marks;i++){
                var m=Markers[i];
                w.Byte((int)m.Kind);w.Fixed32(m.X,100);w.Fixed32(m.Y,100);w.Fixed16(m.Radius,10);w.I16(m.Place);w.I16(m.Actor);
            }
            w.Byte(CastCount);
            for(int k=0;k<CastCount;k++)w.Byte((int)Cast[k].Order);
        }
        readonly int[] heist29Picks=new int[Book.MaxPicks];
        readonly Marker[] heist29Marks=new Marker[Coop16Marks];
        readonly Told[] heist29Cast=new Told[Book.MaxActors];

        bool Heist29AcceptState(Net16Reader r,int start){
            int end=r.At;uint sum=r.U32();
            if(!r.Ok||sum!=Heist29Sum(r.Data,start,end))return false;
            int bits=start+1,calls=bits+(Times.Length+7)/8,at=calls+(Times.Length+7)/8;
            for(int i=0;i<Times.Length;i++){
                Open[i]=(r.Data[bits+i/8]&(1<<(i%8)))!=0;
                Offered[i]=(r.Data[calls+i/8]&(1<<(i%8)))!=0;
                Times[i]=r.Data[at++];int stars=r.Data[at++];
                Stars[i]=stars&127;
                if(Book.Activities[i].Plan>=0)When[i]=(stars&128)!=0?-1:0;
            }
            return true;
        }

        /// <summary>False for a packet that does not fit this book.</summary>
        public bool Coop16Read(Net16Reader r,int maxPhase=-1,int seats=0){
            // Check the actor records and opening trailer before publishing any state.
            bool Fits(int actors)=>maxPhase<0||r.Left==4+12*actors+2&&r.Data[r.End-2]<=maxPhase&&r.Data[r.End-1]<seats;
            int start=r.At,state=r.Byte();
            if(!r.Ok||state>(int)State.Stopped)return false;
            int n=Times.Length,bytes=2*((n+7)/8);
            if(r.Left<bytes+2*n+4)return false;
            r.At+=bytes;
            for(int i=0;i<n;i++){
                r.Byte();int stars=r.Byte();
                if((stars&127)>3||stars>=128&&Book.Activities[i].Plan<0)return false;
            }
            if(state==(int)State.Idle){if(!Fits(0)||!Heist29AcceptState(r,start))return false;Coop16Idle();return true;}
            int index=r.Byte(),step=r.Byte();
            if(!r.Ok||index>=Book.Activities.Length||step>=Book.Activities[index].Steps.Length)return false;
            var a=Book.Activities[index];
            int looking=r.Byte(),posts=r.Byte(),quietLeft=r.Byte();
            if(looking>2||posts>3)return false;
            bool fresh=Now!=a;
            for(int i=0;i<picked.Length;i++){
                int place=r.U16();
                if(place>=Book.Places.Count)return false;
                heist29Picks[i]=place;
                if(picked[i]!=place)fresh=true;
            }
            float left=r.F32(-1,float.MaxValue),cargoNow=r.F32(-1,1),holding=r.F32(0,1),warning=r.F32(0,1),seconds=r.F32(0,float.MaxValue);
            int warnText=r.U16()-1,count=r.U16(),of=r.U16(),missing=r.Byte()-1,hits=r.Byte(),fails=r.Byte(),asked=r.Byte()-1,marks=r.Byte();
            if(!r.Ok||marks>Coop16Marks||marks>Markers.Length||asked>=a.Steps[step].Need.Length)return false;
            if(warnText>=a.Texts.Length||asked>=0&&a.Steps[step].Need[asked].Options==null)return false;
            for(int i=0;i<marks;i++){
                int kind=r.Byte();
                float x=r.Fixed32(100,40000),y=r.Fixed32(100,40000),radius=r.Fixed16(10);
                int place=r.I16(),actor=r.I16();
                if(!r.Ok||kind>(int)Mark.Next||radius<0||place< -1||place>=Book.Places.Count||actor< -1||actor>=a.Actors.Length)return false;
                heist29Marks[i]=new Marker{Kind=(Mark)kind,X=x,Y=y,Radius=radius,Place=place,Actor=actor};
            }
            int cast=r.Byte();
            if(!r.Ok||cast!=a.Actors.Length||cast>Cast.Length)return false;
            for(int k=0;k<cast;k++){
                int order=r.Byte();if(order>(int)Order.Push)return false;
                heist29Cast[k]=new Told{Order=(Order)order,Place=-1,Way=-1,Pace=1};
            }
            // Publish only after the entire packet has passed validation.
            if(!Fits(cast)||!Heist29AcceptState(r,start))return false;
            if(fresh){Array.Copy(heist29Picks,picked,picked.Length);Now=a;Words(a);}
            State=(State)state;StepIndex=step;
            look=(byte)looking;posted=posts;hush=quietLeft==255?-1:quietLeft;
            TimeLeft=left;Cargo=cargoNow;Holding=holding;Warn=warning;Seconds=seconds;Count=count;Of=of;Missing=missing;Hits=hits;Fails=fails;
            WarnText=warnText>=0?texts[warnText]:"";GoalText=texts[a.Steps[step].Goal];
            Question=asked<0?null:a.Steps[step].Need[asked];
            Array.Copy(heist29Marks,Markers,marks);MarkerCount=marks;
            Array.Copy(heist29Cast,Cast,cast);CastCount=cast;
            return true;
        }
        public void Coop16Idle(){
            Heist29Clear();
            State=State.Idle;Now=null;StepIndex=-1;GoalText="";Why="";TimeLeft=-1;Cargo=-1;Question=null;MarkerCount=0;CastCount=0;
            Count=Of=0;Holding=Warn=0;WarnText="";texts=none;
        }
        /// <summary>What an event brings with it, before the game shows it.</summary>
        public void Coop16Event(EventKind kind,int activity,int a,int b,string text){
            if(kind==EventKind.Failed)Why=text;
            // Done brings the activity and its stars; the money comes after it, in Cash.
            if(kind==EventKind.Done)Last=new Result{Activity=activity,Stars=b};
            if(kind==EventKind.Cash){Last=new Result{Activity=activity,Stars=Last.Stars,Cash=a};Cash+=a;}
        }
    }
}
