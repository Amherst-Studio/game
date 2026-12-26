using UnityEngine;
using A13=Amherst.Activities;

namespace Amherst
{
    // What the skills are worth at the till. A price on a sign and the price charged both come from here.
    public sealed partial class Skills16
    {
        internal static int ShopPrice(int price)=>Mathf.Max(1,Mathf.RoundToInt(price*ShopDiscount));
        internal static int RepairPrice(int price)=>Mathf.Max(1,Mathf.RoundToInt(price*RepairDiscount));
        internal static int MissionPay(int dollars,A13.Activity activity)=>TakesPhotos(activity)?Mathf.RoundToInt(dollars*PhotoPay):dollars;

        internal static bool TakesPhotos(A13.Activity activity){
            foreach(var step in activity.Steps)foreach(var need in step.Need)if(need.Is==A13.Is.Photo||need.Photo)return true;
            return false;
        }
    }
}
