using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.HID;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace Amherst
{
    // What Sony's pads need beyond Unity's Input System, which reads all of them by itself: the names printed on
    // their buttons, and vibration of a DualSense over Bluetooth. Test: -senseProbe (Pad16SenseProbe.cs).
    public static class Pad16Sense
    {
        internal static bool Sony(Gamepad pad)=>pad is DualShockGamepad;

        // ---- names
        static readonly Regex names=new Regex(@"\b(LB|RB|LT|RT|LS|RS)\b");
        // A text written for an Xbox pad, in the words of the pad in use.
        public static string Words(string s)=>string.IsNullOrEmpty(s)||Pad16Hints.Kind()!=1?s:Own(s);
        internal static string Own(string s)=>names.Replace(s.Replace("L-stick click","L3").Replace("R-stick click","R3"),
            m=>m.Value=="LB"?"L1":m.Value=="RB"?"R1":m.Value=="LT"?"L2":m.Value=="RT"?"R2":m.Value=="LS"?"L3":"R3");

        // ---- vibration
        static float low=-1,high=-1,sentAt;static int sentTo=-1;static byte turn;
        // Says it to the pad only when it changes, or four times a second while it lasts: every message is a call into Windows.
        internal static void Rumble(Gamepad pad,float l,float h){
            if(pad==null)return;
            float now=Time.unscaledTime;
            bool same=pad.deviceId==sentTo&&Mathf.Abs(l-low)<.02f&&Mathf.Abs(h-high)<.02f&&(l>0||h>0||low<=0&&high<=0);
            if(same&&(l<=0&&h<=0||now-sentAt<.25f&&now>=sentAt))return;
            low=l;high=h;sentAt=now;sentTo=pad.deviceId;
            if(pad is DualSenseGamepadHID&&Wireless(pad,out int size)){
                var report=Report(l,h,turn++,size);
                pad.ExecuteCommand(ref report);
            }else pad.SetMotorSpeeds(l,h);
        }
        static int askedFor=-1,askedSize;
        // By cable a DualSense takes reports of 48 bytes, over Bluetooth much longer ones.
        internal static bool Wireless(Gamepad pad,out int size){
            if(pad.deviceId!=askedFor){
                askedFor=pad.deviceId;askedSize=0;
                try{askedSize=HID.HIDDeviceDescriptor.FromJson(pad.description.capabilities).outputReportSize;}catch(System.Exception){}
            }
            size=Mathf.Min(askedSize,Sense16Report.Most);
            return size>=Sense16Report.Length;
        }

        // Unity's own report for Bluetooth lacks the checksum, and the pad ignores it.
        internal static Sense16Report Report(float l,float h,byte turn,int size){
            var r=new Sense16Report{
                command=new InputDeviceCommand(Sense16Report.Type,InputDeviceCommand.BaseCommandSize+size),
                id=0x31,turn=(byte)((turn&15)<<4),tag=0x10,
                flags=3,                       // vibration, in place of the finer haptics
                right=(byte)Mathf.RoundToInt(Mathf.Clamp01(h)*255),left=(byte)Mathf.RoundToInt(Mathf.Clamp01(l)*255)};
            // Over the byte that opens an output message (0xA2) and the first 74 of the report, which are 0 where none is named here.
            uint c=Crc(0xFFFFFFFF,0xA2);
            for(int i=0;i<74;i++)c=Crc(c,i==0?r.id:i==1?r.turn:i==2?r.tag:i==3?r.flags:i==5?r.right:i==6?r.left:(byte)0);
            r.crc=~c;
            return r;
        }
        internal static uint Crc(uint c,byte b){
            c^=b;
            for(int k=0;k<8;k++)c=(c&1)!=0?c>>1^0xEDB88320:c>>1;
            return c;
        }
    }

    [StructLayout(LayoutKind.Explicit,Size=InputDeviceCommand.BaseCommandSize+Most)]
    internal struct Sense16Report : IInputDeviceCommandInfo
    {
        internal const int Length=78,Most=547;
        internal static FourCC Type=>new FourCC('H','I','D','O');
        public FourCC typeStatic=>Type;
        const int At=InputDeviceCommand.BaseCommandSize;
        [FieldOffset(0)] public InputDeviceCommand command;
        [FieldOffset(At)] public byte id;
        [FieldOffset(At+1)] public byte turn;
        [FieldOffset(At+2)] public byte tag;
        [FieldOffset(At+3)] public byte flags;
        [FieldOffset(At+5)] public byte right;
        [FieldOffset(At+6)] public byte left;
        [FieldOffset(At+74)] public uint crc;
    }
}
