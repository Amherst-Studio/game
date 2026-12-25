namespace Amherst
{
    // Joins the features that were written apart: what a mission pays goes into the same wallet as everything else.
    public sealed partial class Homecoming
    {
        // On the Triumph the player is still "walking" to the older code. To police, thieves and passers-by a rider is a driver.
        bool Feet13=>walking&&!TriumphRiding;
        float Pace13=>TriumphRiding?TriumphSpeed:speed;
        partial void Missions13Pay(int dollars,string why)=>StreetPay(dollars,why);
    }
}
