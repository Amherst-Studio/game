#if AMHERST_TESTS
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace Amherst
{
    // -senseProbe (with -amherstTest -detail): a DualSense that is not there says who it is and sends the bytes a real one
    // sends, by cable and over Bluetooth. PROBE PASS / PROBE FAIL lines. It cannot show that a real pad vibrates.
    [StructLayout(LayoutKind.Explicit,Size=64)]
    struct Sense16Usb : IInputStateTypeInfo
    {
        public FourCC format=>new FourCC('H','I','D');
        [FieldOffset(0)] public byte id;
        [FieldOffset(1)] public byte lx;[FieldOffset(2)] public byte ly;[FieldOffset(3)] public byte rx;[FieldOffset(4)] public byte ry;
        [FieldOffset(5)] public byte l2;[FieldOffset(6)] public byte r2;
        [FieldOffset(8)] public byte face;[FieldOffset(9)] public byte more;[FieldOffset(10)] public byte system;
    }
    [StructLayout(LayoutKind.Explicit,Size=78)]
    struct Sense16Air : IInputStateTypeInfo
    {
        public FourCC format=>new FourCC('H','I','D');
        [FieldOffset(0)] public byte id;
        [FieldOffset(2)] public byte lx;[FieldOffset(3)] public byte ly;[FieldOffset(4)] public byte rx;[FieldOffset(5)] public byte ry;
        [FieldOffset(6)] public byte l2;[FieldOffset(7)] public byte r2;
        [FieldOffset(9)] public byte face;[FieldOffset(10)] public byte more;[FieldOffset(11)] public byte system;
    }
    sealed class Pad16SenseProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){if(Valley.Has("-senseProbe"))new GameObject("DualSense probe").AddComponent<Pad16SenseProbe>();}
        static void Line(bool pass,string what,object seen=null)=>Debug.Log((pass?"PROBE PASS sense ":"PROBE FAIL sense ")+what+" "+seen);

        static Gamepad Plug(int product,int output){
            string text="{\"vendorId\":1356,\"productId\":"+product+",\"usage\":5,\"usagePage\":1,\"inputReportSize\":"+(output>60?78:64)+
                ",\"outputReportSize\":"+output+",\"featureReportSize\":64,\"elements\":[],\"collections\":[]}";
            return InputSystem.AddDevice(new InputDeviceDescription{interfaceName="HID",manufacturer="Sony Interactive Entertainment",
                product="DualSense Wireless Controller",capabilities=text}) as Gamepad;
        }
        static void Send(Gamepad pad,bool air,byte lx=128,byte ly=128,byte rx=128,byte ry=128,byte l2=0,byte r2=0,byte face=8,byte more=0){
            if(air)InputSystem.QueueStateEvent(pad,new Sense16Air{id=0x31,lx=lx,ly=ly,rx=rx,ry=ry,l2=l2,r2=r2,face=face,more=more});
            else InputSystem.QueueStateEvent(pad,new Sense16Usb{id=1,lx=lx,ly=ly,rx=rx,ry=ry,l2=l2,r2=r2,face=face,more=more});
        }
        IEnumerator Start(){
            for(float t=0;t<8;t+=Time.unscaledDeltaTime)yield return null;
            Pad16.Host.pad16ProbeStarted=true;     // the full controller test stays out: it plugs in an Xbox pad of its own
            Pad16.Host.pad16Probe=true;            // else test mode ignores every pad; which one is in use stays the game's own choice
            uint c=0xFFFFFFFF;foreach(char d in "123456789")c=Pad16Sense.Crc(c,(byte)d);
            Line(~c==0xCBF43926,"checksum",(~c).ToString("X8"));
            Line(Marshal.SizeOf<Sense16Report>()==InputDeviceCommand.BaseCommandSize+Sense16Report.Most,"report size",Marshal.SizeOf<Sense16Report>());
            foreach(var kind in new[]{(name:"DualSense by cable",id:0x0CE6,output:48),(name:"DualSense over Bluetooth",id:0x0CE6,output:547),
                (name:"DualSense Edge by cable",id:0x0DF2,output:64)}){
                bool air=kind.output>=78;
                var pad=Plug(kind.id,kind.output);
                yield return null;
                Line(pad is DualSenseGamepadHID&&Pad16Sense.Sony(pad),kind.name+" is known",pad!=null?pad.layout+" \""+pad.displayName+"\"":"none");
                if(pad==null)continue;
                Line(Pad16Sense.Wireless(pad,out int size)==air,kind.name+" way of vibrating",size);
                bool ok=true;string bad="";
                void Is(bool good,string what){if(!good){ok=false;bad+=what+" ";}}
                // Face buttons: Square 16, Cross 32, Circle 64, Triangle 128; the low half is the d-pad, 8 at rest.
                foreach(var b in new[]{(16,GamepadButton.West),(32,GamepadButton.South),(64,GamepadButton.East),(128,GamepadButton.North)}){
                    Send(pad,air,face:(byte)(b.Item1|8));yield return null;
                    foreach(var other in new[]{GamepadButton.West,GamepadButton.South,GamepadButton.East,GamepadButton.North})
                        Is(pad[other].isPressed==(other==b.Item2),b.Item2+"/"+other);
                }
                for(int k=0;k<4;k++){
                    Send(pad,air,face:(byte)(k*2));yield return null;
                    Is(pad.dpad.up.isPressed==(k==0)&&pad.dpad.right.isPressed==(k==1)&&pad.dpad.down.isPressed==(k==2)&&pad.dpad.left.isPressed==(k==3),"d-pad"+k);
                }
                foreach(var b in new[]{(1,GamepadButton.LeftShoulder),(2,GamepadButton.RightShoulder),(16,GamepadButton.Select),(32,GamepadButton.Start),
                    (64,GamepadButton.LeftStick),(128,GamepadButton.RightStick)}){
                    Send(pad,air,more:(byte)b.Item1);yield return null;Is(pad[b.Item2].isPressed,b.Item2.ToString());
                }
                Send(pad,air,lx:255,ly:0,rx:0,ry:255,l2:128,r2:255);yield return null;
                Is(pad.leftStick.x.ReadValue()>.9f&&pad.leftStick.y.ReadValue()>.9f,"left stick");
                Is(pad.rightStick.x.ReadValue()<-.9f&&pad.rightStick.y.ReadValue()<-.9f,"right stick");
                Is(Mathf.Abs(pad.leftTrigger.ReadValue()-.5f)<.05f&&pad.rightTrigger.ReadValue()>.95f,"triggers");
                Line(ok,kind.name+" buttons, d-pad, sticks, triggers",bad);
                yield return null;
                // The first pad arrives while the game still starts, and a touch of the mouse takes over for a moment. Count frames too: they are long then.
                for((float t,int n)=(0,0);(t<1||n<90)&&!Pad16.UsingPad;t+=Time.unscaledDeltaTime,n++){Send(pad,air,lx:t%.2f<.1f?(byte)255:(byte)0,ly:128,rx:128,ry:128);yield return null;}
                Line(Pad16.UsingPad,kind.name+" drives the game",Pad16.UsingPad);
                string[] hints={"Menu","OpenMap","Board","Wheel","Tune","Brake","Gas"},pictures={"ps_options","ps_create","ps_triangle","ps_l1","ps_r1","ps_l2","ps_r2"};
                string wrong="";
                for(int k=0;k<hints.Length;k++)if(Pad16Hints.Text("{"+hints[k]+"}")!=PadGlyph.All[pictures[k]])wrong+=hints[k]+" ";
                Line(Pad16Hints.Kind()==1&&wrong.Length==0,kind.name+" pictures on screen",wrong);
                // Resting sticks tremble a little all the time. That must not take the game away from another pad.
                var xbox=InputSystem.AddDevice<Gamepad>();
                InputSystem.QueueStateEvent(xbox,new GamepadState().WithButton(GamepadButton.South));yield return null;
                InputSystem.QueueStateEvent(xbox,new GamepadState());yield return null;
                Send(pad,air);yield return null;
                InputSystem.QueueStateEvent(xbox,new GamepadState().WithButton(GamepadButton.South));yield return null;
                for(int i=0;i<20;i++){Send(pad,air,lx:(byte)(127+i%3),ry:(byte)(129-i%3));yield return null;}
                Line(Gamepad.current==xbox,kind.name+" at rest leaves another pad alone",Gamepad.current?.displayName);
                InputSystem.RemoveDevice(xbox);InputSystem.RemoveDevice(pad);
                yield return null;
            }
            Line(true,"done");
            Debug.Log("AMHERST sense probe done");
            Application.Quit();
        }
    }
}
#endif
