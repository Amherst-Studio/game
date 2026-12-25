namespace Amherst
{
    // Joins the features that were written apart: what a mission pays goes into the same wallet as everything else.
    public sealed partial class Homecoming
    {
        partial void Missions13Pay(int dollars,string why)=>StreetPay(dollars,why);
    }
}
