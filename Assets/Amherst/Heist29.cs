using UnityEngine;

// The heists in the running game: the crew at the post, the one who looks, shouts, stars, paying, Hattie.
// Nothing here does anything yet; the hooks that call it are in place.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool heist29Taken;                      // the one the stars were set on was arrested or knocked out
        float heist29RetryAt;                   // Time.unscaledTime from which a retry is allowed again

        void Heist29Start(){}
        // At every teleport too (Recover, an arrest, a retry): only what is drawn may be dropped here.
        void Heist29Reset(){}
        void Heist29Dispose(){}
        // Host and server, before the engine steps: In.Mates and In.Paid.
        void Heist29Sense(){}
        // Host and server, after the actors have moved.
        void Heist29Tick(float dt){}
        // True: this actor is moved here in this frame (the one who looks; the crew at a post).
        bool Heist29Turns(Missions13Actor a,int k,float dt)=>false;
        // Digit 1 as a dollar. True: used.
        bool Heist29Press()=>false;
        // This player, now. Also asked by the screen and the pad.
        internal bool Heist29CanPay=>false;
        // Host: takes one dollar of this player (0 = own) into In.Paid.
        bool Heist29Accept(int from)=>false;
        // Host: C16Act 7. Not accepted: C16Event 101 to that guest.
        void Heist29HearPay(int from){}
        // Guest: the dollar comes back.
        void Heist29Refund(){}
        // Null: Danny may come. Otherwise what he says. Every machine asks for itself.
        string Heist29NoRide=>null;
        // "arm", "paybox": struck without Missions13Bang.
        static bool Heist29Quiet(string model)=>false;
        // Somebody is still being taken away: no retry yet. A server has no outcome of its own, only the clock.
        bool Heist29Fades()=>street13Outcome!=0||Time.unscaledTime<heist29RetryAt;
        // A police car here must stand.
        bool Heist29Holds(Vector2 cop)=>false;
        // Host: puts the road for <road>.
        string Heist29Words(string text)=>text;
        // The label of the waiting bar, and of the take.
        string Heist29Bar(string otherwise)=>otherwise;
        string Heist29Take(string cargo)=>cargo;
        // Before Coop16Forget.
        void Heist29Left(int id){}
        void Heist29Fault(System.Exception e){}
        // The borrowable vehicle of a running heist, or -1.
        int Heist29Truck=>-1;
        // Where the vehicle that carries this actor is drawn here, and its fleet shape.
        bool Heist29Carrier(int actor,out Vector3 at,out Quaternion turn,out int shape){at=default;turn=Quaternion.identity;shape=0;return false;}
    }
}
