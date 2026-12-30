#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int wheelFails70,wheelSeen70;
        string wheelOrder70;
        void WheelCheck70(bool ok,string label,string numbers){
            if(!ok)wheelFails70++;
            Debug.Log($"PROBE {(ok?"PASS":"FAIL")} wheel70 {label} ({numbers})");
        }

        IEnumerator WheelAll70(){
            wheelSeen70=0;wheelOrder70="";
            for(int slot=1;slot<wheelRows70.Length;slot++){
                float a=slot*Mathf.PI/4;
                var aim=new GamepadState{rightStick=new Vector2(Mathf.Sin(a),Mathf.Cos(a))}.WithButton(GamepadButton.LeftShoulder);
                int count=0;
                for(int row=1;row<Arms29.Count;row++)if(WheelSlot70(row)==slot)count++;
                for(int n=0;n<count;n++){
                    InputSystem.QueueStateEvent(guns27Pad,aim);
                    yield return new WaitForSecondsRealtime(.42f);
                    if(n>0){
                        var press=aim; // WithButton changes the state it is called on, and the button would stay down.
                        InputSystem.QueueStateEvent(guns27Pad,press.WithButton(GamepadButton.DpadRight));
                        yield return null;yield return null;
                    }
                    InputSystem.QueueStateEvent(guns27Pad,new GamepadState());
                    yield return null;yield return null;
                    wheelSeen70|=1<<arms29Held;wheelOrder70+=" "+arms29Held;
                }
            }
        }

        // Read the selected sector and the opposite sector in the finished frame.
        IEnumerator WheelPicture70(string name,int slot){
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            int gold=0,opposite=0,ink=0;
            var mid=new Vector2(shot.width*.5f,shot.height*.5f);
            float a=slot*Mathf.PI/4;
            var axis=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
            for(int i=-8;i<=8;i++){
                var p=(axis*244+new Vector2(axis.y,-axis.x)*i)*scale;
                Color c=shot.GetPixel((int)(mid.x+p.x),(int)(mid.y+p.y));
                Color other=shot.GetPixel((int)(mid.x-p.x),(int)(mid.y-p.y));
                if(c.r>.8f&&c.g>.5f&&c.b<.48f)gold++;
                if(other.r>.8f&&other.g>.5f&&other.b<.48f)opposite++;
            }
            var icon=mid+axis*(203*scale)+Vector2.up*(10*scale);
            for(int x=-42;x<=42;x++)for(int y=-19;y<=19;y++){
                Color pixel=shot.GetPixel((int)(icon.x+x*scale),(int)(icon.y+y*scale));
                if(pixel.r<.4f&&pixel.g<.4f)ink++;
            }
            WheelCheck70(gold>=14&&opposite==0&&ink>30,name,$"sector={slot} gold={gold}/17 opposite={opposite} profile={ink}");
            if(guns27Shots_!=null)File.WriteAllBytes(Path.Combine(guns27Shots_,name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }

        IEnumerator WheelProbe70(){
            Arms30Clear();
            System.Array.Clear(wheelRows70,0,wheelRows70.Length);
            Arms29Give(2,0);Arms29Give(5,0);
            WheelCheck70(arms29Held==2&&wheelRows70[1]==5&&WheelMore70(1,5)==1,"newest find first",$"held={arms29Held} shown={wheelRows70[1]} more={WheelMore70(1,5)}");
            // Opening the wheel can overwrite the pickup before the player sees it.
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));
            yield return new WaitForSecondsRealtime(.42f);
            yield return new WaitForEndOfFrame();
            WheelCheck70(wheelOpen70&&wheelPick70==1&&arms29Held==2&&wheelRows70[1]==5&&WheelMore70(1,5)==1,
                "newest find on open",$"held={arms29Held} shown={wheelRows70[1]} sector={wheelPick70}");
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState());
            yield return null;yield return null;
            WheelCheck70(!wheelOpen70&&arms29Held==5,"newest find on release",$"held={arms29Held}");
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));
            yield return new WaitForSecondsRealtime(.42f);
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState().WithButton(GamepadButton.LeftShoulder).WithButton(GamepadButton.DpadRight));
            yield return null;yield return null;
            WheelCheck70(wheelOpen70&&wheelRows70[1]==2&&arms29Held==5,"pad cycles to bat",$"shown={wheelRows70[1]} held={arms29Held}");
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState());
            yield return null;yield return null;
            WheelCheck70(!wheelOpen70&&arms29Held==2,"pad equips bat",$"held={arms29Held}");
            Arms29Take(5,5);Arms29Give(5,0);
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState(Key.H));
            yield return new WaitForSecondsRealtime(.42f);
            WheelCheck70(wheelOpen70&&wheelPick70==1&&wheelRows70[1]==5&&arms29Held==2,"keyboard shows ax",$"shown={wheelRows70[1]} held={arms29Held}");
            InputSystem.QueueStateEvent(guns27Mouse,new MouseState{scroll=new Vector2(0,120)});
            yield return null;yield return null;
            WheelCheck70(wheelOpen70&&wheelRows70[1]==2,"mouse cycles to bat",$"shown={wheelRows70[1]}");
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState());
            yield return null;yield return null;
            WheelCheck70(!wheelOpen70&&arms29Held==2,"mouse equips bat",$"held={arms29Held}");
            Arms30Clear();
            for(int row=1;row<Arms29.Count;row++)Arms29Give(row,Arms29.Rows[row].most);
            WheelCheck70(WheelMore70(1,5)==4,"others in one place",$"melee={WheelMore70(1,5)}");
            System.Array.Clear(wheelRows70,0,wheelRows70.Length);
            Arms29Draw(0);
            yield return null;
            float facing=heading,up=pitch;
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState(Key.H));
            yield return new WaitForSecondsRealtime(.42f);
            InputSystem.QueueStateEvent(guns27Mouse,new MouseState{delta=new Vector2(100,-100)});
            yield return null;yield return null;
            yield return WheelPicture70("wheel70-handgun",3);
            InputSystem.QueueStateEvent(guns27Mouse,new MouseState{scroll=new Vector2(0,-120)});
            yield return null;yield return null;
            WheelCheck70(arms29Held==0&&wheelOpen70&&Time.timeScale==.25f,"hold before release",$"held={arms29Held} scale={Time.timeScale}");
            InputSystem.QueueStateEvent(guns27Keys,new KeyboardState());
            yield return null;yield return null;
            WheelCheck70(arms29Held==8&&!wheelOpen70&&Time.timeScale==1,"release after scroll",$"held={arms29Held} scale={Time.timeScale}");
            var pad=new GamepadState{rightStick=Vector2.left}.WithButton(GamepadButton.LeftShoulder);
            InputSystem.QueueStateEvent(guns27Pad,pad);
            yield return new WaitForSecondsRealtime(.42f);
            yield return WheelPicture70("wheel70-smg",6);
            float drift=Mathf.Abs(heading-facing)+Mathf.Abs(pitch-up);
            WheelCheck70(drift<.01f&&!Pad16.Host.pad16Wheel,"camera and action wheel",$"drift={drift:F4} action={Pad16.Host.pad16Wheel}");
            InputSystem.QueueStateEvent(guns27Pad,new GamepadState());
            yield return null;yield return null;
            int before=arms29Held;
            yield return Guns27PadTap(GamepadButton.LeftShoulder);
            WheelCheck70(before==11&&arms29Held==8,"tap restores last",$"before={before} after={arms29Held}");
            yield return WheelAll70();
            WheelCheck70(wheelSeen70==(1<<Arms29.Count)-2,"all weapons",$"mask={wheelSeen70} order={wheelOrder70} own={arms29Own}");
            yield return CrossProbe70();
            Arms30Clear();
            yield return BailProbe70();
        }
    }
}
#endif
