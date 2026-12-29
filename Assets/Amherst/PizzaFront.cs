using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace Amherst
{
    // Buildings 2 stores entire streets as two contiguous arrays of
    // triangle positions and swatches. Replace only the one shop in each
    // stream. A rebake may move or replace the shop, so require a match
    // on every original vertex and swatch before touching a tile.
    internal sealed class PizzaFront
    {
        internal static readonly Vector2Int Cell = new Vector2Int(-3,10);
        readonly byte[] street, distant;

        internal PizzaFront(string root)
        {
            using var input = new BinaryReader(File.OpenRead(Path.Combine(root,"pizza-front.bin")));
            if(input.ReadUInt32()!=0x31415A50 || input.ReadInt32()!=3446*72 ||
               input.ReadInt32()!=1192*72 || input.BaseStream.Length!=12+(3446+1192)*72)
                throw new InvalidDataException("Pizza front mesh");
            street=input.ReadBytes(3446*72);
            distant=input.ReadBytes(1192*72);
        }

        internal byte[] Fit(byte[] src,int size,bool far)
        {
            int offset=(far?4685:21945)*36, old=(far?168:632)*36;
            int half=size/2;
            if(size%72!=0 || offset+old>half) return src;
            var original=new byte[2*old];
            for(int i=0;i<2;i++) Buffer.BlockCopy(src,i*half+offset,original,i*old,old);
            using var hash=SHA256.Create();
            string expected=far
                ? "FFBDA201B9B444D23F3C834CF71E7DADF0080914BFAC9B52578B9782E7A2927D"
                : "E5D25FD462A079794EEFA68B8842212E03C1854CDDF7A54CAB8EE3340F7314A5";
            if(BitConverter.ToString(hash.ComputeHash(original)).Replace("-","")!=expected) return src;

            byte[] shop=far?distant:street;
            int insert=shop.Length/2, width=half-old+insert;
            var result=new byte[2*width];
            for(int i=0;i<2;i++){
                Buffer.BlockCopy(src,i*half,result,i*width,offset);
                Buffer.BlockCopy(shop,i*insert,result,i*width+offset,insert);
                Buffer.BlockCopy(src,i*half+offset+old,result,i*width+offset+insert,half-offset-old);
            }
            return result;
        }
    }
}
