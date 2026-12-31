using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // A second mouse can win the position action while the first owns the press.
        Vector2 AnswerPointer278(){
            var button=Actions.Cine132Held(Cmd.Primary);
            return button?.device is UnityEngine.InputSystem.Pointer pointer?
                pointer.position.ReadValue():Actions.Talk278Vector(Cmd.Pointer);
        }
    }
}
