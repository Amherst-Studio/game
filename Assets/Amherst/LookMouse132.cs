using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int lockedFrame550=-2;
        bool Capture550=>ready&&!preparingPlace31&&!active72&&!Intro30Covers&&WheelAllowed70&&
            !DealerUp78&&!inspecting&&!Pad16.Lost&&!InTalk36&&!Answers278&&!Talk132Answering&&
            !(Echo17Host.Live!=null&&Echo17Host.Live.Asking)&&
            !(event21!=null&&(event21.Now==Rally21Event.State.Card||event21.Now==Rally21Event.State.Results))&&
            !(live23!=null&&(live23.Now==Live23.State.Card||live23.Now==Live23.State.Results))&&
            !(Radio15InCabin&&(Actions.Held(Cmd.Radio)||Actions.Held(Cmd.RadioAlt)||Pad16.RadioHold));

        void SyncCursor550(bool focused){
            if(coop16ServerOn||Valley.Headless||Application.isBatchMode||
                (testing||Valley.Testing)&&!Valley.Probe("-display550Probe")&&!Valley.Has("-gfxScreen"))return;
            bool capture=focused&&Capture550;
            var mode=capture?CursorLockMode.Locked:CursorLockMode.None;
            if(Cursor.lockState!=mode){
                Cursor.lockState=mode;
                if(capture)lockedFrame550=Time.frameCount;
            }
            if(Cursor.visible==capture)Cursor.visible=!capture;
        }

        bool MouseLook550(out Vector2 motion){
            motion=default;
            // Ignore the pointer warp when Unity centers the mouse.
            if(testing||wheelOpen70||!Application.isFocused||Time.frameCount<=lockedFrame550+1||
                Cursor.lockState!=CursorLockMode.Locked||!Capture550)return false;
            motion=Actions.Vector(Cmd.Motion);
            return motion.sqrMagnitude>0;
        }

        // A second mouse can win the position action while the first owns the press.
        Vector2 AnswerPointer278(){
            var button=Actions.Cine132Held(Cmd.Primary);
            return button?.device is UnityEngine.InputSystem.Pointer pointer?
                pointer.position.ReadValue():Actions.Talk278Vector(Cmd.Pointer);
        }
    }
}
