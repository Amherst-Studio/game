// Bounds-checked packet writing and reading. No game types, no memory per call except for strings.
using System;
namespace Amherst.Net16 {
    public sealed class Net16Writer {
        public readonly byte[] Data;public int Length;public bool Ok=true;
        public Net16Writer(int capacity){Data=new byte[capacity];}
        public Net16Writer Reset(){Length=0;Ok=true;return this;}
        bool Room(int n){if(!Ok||n<0||n>Data.Length-Length){Ok=false;return false;}return true;}
        public void Byte(int v){if(Room(1))Data[Length++]=(byte)v;}
        public void Bool(bool v)=>Byte(v?1:0);
        public void U16(int v){if(!Room(2))return;Data[Length++]=(byte)v;Data[Length++]=(byte)(v>>8);}
        public void I16(int v)=>U16(v<short.MinValue?short.MinValue:v>short.MaxValue?short.MaxValue:v);
        public void U32(uint v){if(!Room(4))return;Data[Length++]=(byte)v;Data[Length++]=(byte)(v>>8);Data[Length++]=(byte)(v>>16);Data[Length++]=(byte)(v>>24);}
        public void I32(int v)=>U32((uint)v);
        public void F32(float v)=>I32(BitConverter.SingleToInt32Bits(v));
        /// <summary>A number in fixed steps: steps to the unit.</summary>
        public void Fixed16(float v,float steps){float s=v*steps;I16(float.IsNaN(s)?0:s>32767?32767:s<-32768?-32768:(int)Math.Round(s));}
        public void Fixed32(float v,float steps){float s=v*steps;I32(float.IsNaN(s)||s>2e9f||s<-2e9f?0:(int)Math.Round(s));}
        /// <summary>At most 255 printable ASCII characters.</summary>
        public void Text(string s,int most=255){
            int n=s==null?0:Math.Min(s.Length,Math.Min(most,255));Byte(n);
            if(!Room(n))return;
            for(int i=0;i<n;i++){char c=s[i];Data[Length++]=(byte)(c>=32&&c<127&&c!='<'&&c!='>'?c:'?');}
        }
        public void Bytes(byte[] from,int offset,int count){if(!Room(count))return;Buffer.BlockCopy(from,offset,Data,Length,count);Length+=count;}
    }
    /// <summary>Reading past the end, or a number that is not finite, clears Ok; everything read after that is zero.</summary>
    public sealed class Net16Reader {
        public byte[] Data;public int At,End;public bool Ok;
        public Net16Reader Set(byte[] data,int offset,int count){
            Data=data;At=offset;End=offset+count;Ok=data!=null&&offset>=0&&count>=0&&offset<=data.Length-count;return this;
        }
        public int Left=>Ok?End-At:0;
        bool Has(int n){if(!Ok||n<0||n>End-At){Ok=false;return false;}return true;}
        public int Byte()=>Has(1)?Data[At++]:0;
        public bool Bool(){int b=Byte();if(b>1)Ok=false;return b==1;}
        public int U16(){if(!Has(2))return 0;int v=Data[At]|Data[At+1]<<8;At+=2;return v;}
        public int I16()=>(short)U16();
        public uint U32(){if(!Has(4))return 0;uint v=(uint)(Data[At]|Data[At+1]<<8|Data[At+2]<<16|Data[At+3]<<24);At+=4;return v;}
        public int I32()=>(int)U32();
        public float F32(){float v=BitConverter.Int32BitsToSingle(I32());if(float.IsNaN(v)||float.IsInfinity(v)){Ok=false;return 0;}return v;}
        public float F32(float least,float most){float v=F32();if(v<least||v>most){Ok=false;return 0;}return v;}
        public float Fixed16(float steps)=>I16()/steps;
        public float Fixed32(float steps,float limit){float v=I32()/steps;if(v<-limit||v>limit){Ok=false;return 0;}return v;}
        /// <summary>A whole number in [0,count); anything else spoils the packet.</summary>
        public int Index(int value,int count){if(value<0||value>=count){Ok=false;return 0;}return value;}
        public string Text(int most){
            int n=Byte();if(n>most||!Has(n)){Ok=false;return "";}
            int start=At;
            for(int i=0;i<n;i++){
                int b=Data[At++];
                if(b<32||b>=127||b=='<'||b=='>'){Ok=false;return "";}
            }
            return System.Text.Encoding.ASCII.GetString(Data,start,n);
        }
    }
}
