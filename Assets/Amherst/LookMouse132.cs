using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int mouse132LockedAt=-2;
        bool mouse132Captured,mouse132Blocked;
        // A window in a shared game can take input without pausing the world.
        bool Mouse132Page=>!ready||preparingPlace31||active72||Intro30Covers||openingOn||cleanFrame||
            page!=0||window16||typing||I5aKeyboardOpen||Actions.Blocked||up14||DealerUp78||Pad16.OverMenu||
            Switch30Mask||inspecting||Pad16.Lost||Echo17Host.Live!=null&&Echo17Host.Live.Asking||
            InTalk36||
            event21!=null&&(event21.Now==Rally21Event.State.Card||event21.Now==Rally21Event.State.Results)||
            live23!=null&&(live23.Now==Live23.State.Card||live23.Now==Live23.State.Results)||
            Radio15InCabin&&(Actions.Held(Cmd.Radio)||Actions.Held(Cmd.RadioAlt)||Pad16.RadioHold);
        bool Mouse132Pointer=>Mouse132Page||Answers278;
        // A call or an offer on screen must not disarm the player. Only the answer rows keep the press.
        bool Armed330=>Answers278&&Guns27Out&&!Mouse132Page&&missions13.State==Activities.State.Idle&&
            Row278(Actions.Vector(Cmd.Pointer),Count278)<0;

        void Mouse132Sync(bool release=false){
            if(coop16ServerOn||Valley.Headless)return;
            if((testing||Valley.Testing)&&!Valley.Has("-gfxScreen")&&!Answers278){
                // Nothing below runs then, so a block from the last card would stay for good.
                mouse132Blocked=false;
                return;
            }
            bool free=release||!Application.isFocused||Mouse132Pointer||Actions.Tap(Cmd.Pause);
            bool capture=!free&&!Pad16.UsingPad;
            var mode=capture?CursorLockMode.Locked:CursorLockMode.None;
            if(Cursor.lockState!=mode){
                Cursor.lockState=mode;
                if(capture)mouse132LockedAt=Time.frameCount;
            }
            if(Cursor.visible!=free)Cursor.visible=free;
            // A click that dismissed a window must never become a shot or a punch.
            if(free&&(release||!Application.isFocused||!Armed330))mouse132Blocked=true;
            else if(!Actions.Held(Cmd.Primary)&&!Actions.Held(Cmd.Fire)&&!Actions.Held(Cmd.PadFire))
                mouse132Blocked=false;
            mouse132Captured=capture;
        }

        // Consume the press once. The free-pointer drag detector must never see a gameplay press.
        internal Cmd Mouse132Primary{
            get{
                if(testing||up14||Radio15InCabin||Answers278)return Cmd.Primary;
                if(!mouse132Captured||mouse132Blocked||!GameOwnsInput)return Cmd.None;
                return PondAiming?Cmd.Stones:PondThrowTime>=0?Cmd.None:Cmd.Punch;
            }
        }
        Vector2 Mouse132Motion=>testing||mouse132Captured&&Time.frameCount>mouse132LockedAt+1
            ?Actions.Vector(Cmd.Motion):Vector2.zero;
        bool Mouse132Look(){
            if(testing||wheelOpen70||InTalk36)return false;
            // After breaking free, the pointer still needs to reach the answer rows.
            bool free=Answers278&&GameOwnsInput&&Row278(Actions.Vector(Cmd.Pointer),Count278)<0;
            if(!mouse132Captured&&!free)return false;
            var d=free?Actions.Vector(Cmd.Motion):Mouse132Motion;
            if(d.sqrMagnitude==0)return false;
            var pad=Pad16.Host;
            if(pad!=null){
                d*=pad.mouse132Speed;
                if(pad.mouse132Invert)d.y=-d.y;
            }
            // Motion already contains all the pixels traveled during this frame.
            Pad16Look(d.x*.005f,d.y*.009f);
            return true;
        }
    }
}
