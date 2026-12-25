using UnityEngine;

namespace Amherst
{
    // The ride from a friend, as plain logic: what state it is in and what may happen next.
    // Nothing here draws, drives or reads the town. The world is told in through Facts and
    // told out through events, so that the phone, the car and the test all ask the same thing.
    public enum Ride14 {Idle,Ringing,Talking,OnTheWay,Waiting,Riding,Arriving,Leaving,Failed}
    public enum Ride14Event {None,PickedUp,Dispatch,Outside,StillHere,GaveUp,Boarded,Arrived,SteppedOut,Gone,Failed}

    public sealed class Ride14Machine
    {
        public struct Facts {
            public bool standing;   // the car is at its stop beside the road
            public bool gone;       // the car has been taken away, out of sight
            public bool broken;     // it was hit and will not drive on
        }
        public const float Patience=120,RingFor=3.4f,Forget=6,WayLong=300,LeaveLong=90;   // WayLong: a car that has not come by then will not
        public Ride14 state {get;private set;}
        public float time {get;private set;}       // seconds in this state
        public float patience=Patience;            // how long the car waits at the kerb
        public string why {get;private set;}="";
        public int turns {get;private set;}        // how many changes of state so far
        bool nudged;
        readonly Ride14Event[] queue=new Ride14Event[16];
        int head,tail;

        public bool Busy=>state!=Ride14.Idle&&state!=Ride14.Failed;
        public bool OnCall=>state==Ride14.Ringing||state==Ride14.Talking;
        public bool Next(out Ride14Event e){
            if(head==tail){e=Ride14Event.None;return false;}
            e=queue[head];head=(head+1)%queue.Length;return true;
        }
        void Say(Ride14Event e){queue[tail]=e;tail=(tail+1)%queue.Length;}
        void Go(Ride14 next){state=next;time=0;turns++;}

        // Dial. False while a ride is already going on: one at a time. A car that is only leaving may be called back.
        public bool Call(){
            if(Busy&&state!=Ride14.Leaving)return false;
            why="";nudged=false;Go(Ride14.Ringing);return true;
        }
        // A destination was chosen while talking: the friend sets off.
        public bool Ask(float waits){
            if(state!=Ride14.Talking)return false;
            patience=waits;Go(Ride14.OnTheWay);Say(Ride14Event.Dispatch);return true;
        }
        public bool Fail(string reason){
            if(!Busy)return false;
            why=reason;Go(Ride14.Failed);Say(Ride14Event.Failed);return true;
        }
        // "Never mind", before getting in.
        public bool Cancel(){
            if(state!=Ride14.OnTheWay&&state!=Ride14.Waiting)return false;
            Go(Ride14.Leaving);return true;
        }
        public bool Board(){
            if(state!=Ride14.Waiting)return false;
            Go(Ride14.Riding);Say(Ride14Event.Boarded);return true;
        }
        // The player got out, wherever the car stood.
        public bool StepOut(){
            if(state!=Ride14.Riding&&state!=Ride14.Arriving)return false;
            Go(Ride14.Leaving);Say(Ride14Event.SteppedOut);return true;
        }
        // Arrived, but the player stays in and names another place.
        public bool Onward(){
            if(state==Ride14.Arriving)Go(Ride14.Riding);
            return state==Ride14.Riding;
        }
        // Hung up, nobody there, or the answer was no.
        public void End(){if(OnCall)Go(Ride14.Idle);}
        // Is the car wanted by the player at the moment?
        public bool Wanted=>state==Ride14.OnTheWay||state==Ride14.Waiting||state==Ride14.Riding||state==Ride14.Arriving;
        public void Clear(){state=Ride14.Idle;time=0;head=tail=0;nudged=false;why="";}

        public void Tick(float dt,in Facts f){
            time+=dt;
            switch(state){
                case Ride14.Ringing:
                    if(time>=RingFor){Go(Ride14.Talking);Say(Ride14Event.PickedUp);}
                    break;
                case Ride14.OnTheWay:
                    if(f.broken){Fail("crash");break;}
                    if(f.standing){nudged=false;Go(Ride14.Waiting);Say(Ride14Event.Outside);break;}
                    if(time>WayLong)Fail("stuck");
                    break;
                case Ride14.Waiting:
                    if(f.broken){Fail("crash");break;}
                    if(!nudged&&time>patience*.55f){nudged=true;Say(Ride14Event.StillHere);}
                    if(time>patience){Go(Ride14.Leaving);Say(Ride14Event.GaveUp);}
                    break;
                case Ride14.Riding:
                    if(f.broken){Fail("crash");break;}
                    if(f.standing&&time>1){Go(Ride14.Arriving);Say(Ride14Event.Arrived);}
                    break;
                case Ride14.Leaving:
                    // In a queue the car may stand in sight for long. The ride is over all the same; the car goes unseen.
                    if(f.gone||time>LeaveLong){Go(Ride14.Idle);Say(Ride14Event.Gone);}
                    break;
                case Ride14.Failed:
                    if(time>Forget)Go(Ride14.Idle);
                    break;
            }
        }
    }
}
