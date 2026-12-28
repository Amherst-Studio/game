// Co-op's two needs of the activity engine, added beside it (Engine.cs is unchanged): a guest's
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
            w.Byte((int)State);
            w.U32(Coop16Bits());
            for(int i=0;i<Book.Activities.Length;i++){w.Byte(Math.Min(255,Times[i]));w.Byte(Math.Min(255,Stars[i]));}
            if(State==State.Idle)return;
            w.Byte(Now.Index);w.Byte(StepIndex);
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
        uint Coop16Bits(){uint bits=0;for(int i=0;i<Open.Length&&i<32;i++)if(Open[i])bits|=1u<<i;return bits;}

        /// <summary>False for a packet that does not fit this book.</summary>
        public bool Coop16Read(Net16Reader r){
            int state=r.Byte();uint open=r.U32();
            if(!r.Ok||state>(int)State.Stopped)return false;
            for(int i=0;i<Book.Activities.Length;i++){Times[i]=r.Byte();Stars[i]=r.Byte();Open[i]=(open>>i&1)!=0;}
            if(!r.Ok)return false;
            if(state==(int)State.Idle){Coop16Idle();return true;}
            int index=r.Byte(),step=r.Byte();
            if(!r.Ok||index>=Book.Activities.Length||step>=Book.Activities[index].Steps.Length)return false;
            var a=Book.Activities[index];
            bool fresh=Now!=a;
            for(int i=0;i<picked.Length;i++){
                int place=r.U16();
                if(place>=Book.Places.Count)return false;
                if(picked[i]!=place){picked[i]=place;fresh=true;}
            }
            float left=r.F32(),cargoNow=r.F32(),holding=r.F32(),warning=r.F32(),seconds=r.F32();
            int warnText=r.U16()-1,count=r.U16(),of=r.U16(),missing=r.Byte()-1,hits=r.Byte(),fails=r.Byte(),asked=r.Byte()-1,marks=r.Byte();
            if(!r.Ok||marks>Coop16Marks||marks>Markers.Length||asked>=a.Steps[step].Need.Length)return false;
            if(fresh){Now=a;Words(a);}
            State=(State)state;StepIndex=step;
            TimeLeft=left;Cargo=cargoNow;Holding=holding;Warn=warning;Seconds=seconds;Count=count;Of=of;Missing=missing;Hits=hits;Fails=fails;
            WarnText=warnText>=0&&warnText<texts.Length?texts[warnText]:"";
            GoalText=texts[a.Steps[step].Goal];
            Question=asked<0?null:a.Steps[step].Need[asked];
            if(Question!=null&&Question.Options==null)Question=null;
            for(int i=0;i<marks;i++){
                int kind=r.Byte();
                float x=r.Fixed32(100,40000),y=r.Fixed32(100,40000),radius=r.Fixed16(10);
                int place=r.I16(),actor=r.I16();
                if(!r.Ok||kind>(int)Mark.Next||place>=Book.Places.Count||actor>=a.Actors.Length)return false;
                Markers[i]=new Marker{Kind=(Mark)kind,X=x,Y=y,Radius=radius,Place=place,Actor=actor};
            }
            MarkerCount=marks;
            int cast=r.Byte();
            if(!r.Ok||cast>a.Actors.Length||cast>Cast.Length)return false;
            for(int k=0;k<cast;k++){int order=r.Byte();Cast[k]=new Told{Order=(Order)order,Place=-1,Way=-1,Pace=1};}
            CastCount=cast;
            return r.Ok;
        }
        public void Coop16Idle(){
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
