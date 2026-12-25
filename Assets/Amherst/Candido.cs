using UnityEngine;

namespace Amherst
{
    // Candido, the fourth traveler (id 3), only with the switch "candido".
    // His body and textures are in Assets/Afterhours/person3, made from a
    // Microsoft Rocketbox body (MIT: the notice is in that folder).
    public sealed partial class Homecoming
    {
        bool candidoHello;
        int CandidoTravelers(){
            if(!Valley.Has("candido"))return 3;
            // Player posing keeps one slot per traveler; with only three, a
            // fourth would throw on every frame.
            if(folk9Travelers.Length<4||m10RestKnown.Length<4||m10RestTurn.Length<4){
                Debug.LogWarning("AMHERST candido needs four traveler slots in Folk9Player.cs and Move10Anim.cs");
                return 3;
            }
            return 4;
        }
        void CandidoChosen()=>candidoHello=traveler==3;
        // Said on the next frame, over the number the traveler key shows.
        void CandidoGreet(float dt){
            if(!candidoHello||dt<=0)return;
            candidoHello=false;
            Tell("Candido");
        }
    }
}
