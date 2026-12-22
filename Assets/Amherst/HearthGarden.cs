using System.IO;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // Load once into the original upload buffer. There is no second
        // texture, material, render pass or per-frame update.
        static void ApplyGarden(byte[] pixels,BinaryReader input)
        {
            const int w=864,h=768;
            int runs=input.ReadInt32(),end=0;
            if(pixels.Length!=w*h*4||runs<1||runs>w*h)
                throw new InvalidDataException("Hearth garden size");
            for(int i=0;i<runs;i++){
                int start=input.ReadInt32(),count=input.ReadUInt16();
                if(start<end||count==0||start>w*h-count||start%w+count>w)
                    throw new InvalidDataException("Hearth garden range");
                if(input.Read(pixels,start*4,count*4)!=count*4)
                    throw new EndOfStreamException("Incomplete Hearth garden");
                end=start+count;
            }
        }
    }
}
