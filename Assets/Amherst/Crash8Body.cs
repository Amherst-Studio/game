using UnityEngine;

namespace Amherst
{
    // On the player's chassis: hands every solved contact to the game. Collision
    // objects are reused (Physics settings) and GetContact does not allocate.
    public sealed class Crash8Body : MonoBehaviour
    {
        internal int looseSlot=-1;
        void OnCollisionEnter(Collision hit){
#if AMHERST_TESTS
            if(looseSlot>=0)Homecoming.Game?.ProbeContact79(looseSlot,hit,true);
#endif
            if(looseSlot<0)Homecoming.Game?.Crash8Contact(hit,true);
            else Homecoming.Game?.Wreck31LooseContact(looseSlot,hit);
        }
        void OnCollisionStay(Collision hit){
#if AMHERST_TESTS
            if(looseSlot>=0)Homecoming.Game?.ProbeContact79(looseSlot,hit,false);
#endif
            if(looseSlot<0)Homecoming.Game?.Crash8Contact(hit,false);
            else Homecoming.Game?.Wreck31LooseContact(looseSlot,hit);
        }
    }
    // Per frame effects, after the camera has been posed by Update.
    public sealed class Crash8Driver : MonoBehaviour
    {
        public Homecoming game;
        void LateUpdate(){ if(game!=null)game.Crash8Frame(); }
    }
}
