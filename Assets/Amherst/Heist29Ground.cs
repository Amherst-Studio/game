using UnityEngine;

// Where the lot lies, and its ground. Every position comes from this table. Static data: tile workers run it.
namespace Amherst
{
    internal static class Heist29Page
    {
        // Map metres. U runs east along the road, V toward the road.
        internal static readonly Vector2 Centre=new Vector2(1760,-520),U=new Vector2(.9993f,.0368f),V=new Vector2(-.0368f,.9993f),Half=new Vector2(20,15);
        internal static Vector2 At(float a,float b)=>Centre+U*a+V*b;
        internal static bool Touches(Vector2Int cell)=>false;
        internal static byte[] Blank(Vector2Int cell,byte[] reuse)=>null;
        internal static void Stamp(Vector2Int cell,byte[] page,WorldData.Road[] roads,int[] ids,Vector2 origin){}
        // False inside the lot: no deer, no flowers.
        internal static bool Clear(Vector2 p)=>true;
    }
}
