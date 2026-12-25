using UnityEngine;

namespace Amherst
{
    // On the player's chassis: hands every solved contact to the game. Collision
    // objects are reused (Physics settings) and GetContact does not allocate.
    public sealed class Crash8Body : MonoBehaviour
    {
        void OnCollisionEnter(Collision hit)=>Homecoming.Game?.Crash8Contact(hit,true);
        void OnCollisionStay(Collision hit)=>Homecoming.Game?.Crash8Contact(hit,false);
    }
    // Per frame effects, after the camera has been posed by Update.
    public sealed class Crash8Driver : MonoBehaviour
    {
        public Homecoming game;
        void LateUpdate(){ if(game!=null)game.Crash8Frame(); }
    }
}
