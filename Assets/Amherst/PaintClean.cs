using System;
using System.IO;

namespace Amherst {
    // Two faults in the surveyed paint stream, mended as it is read. -nocleanpaint restores it.
    // 1. The kerb strip (kind 2) lay at the same height as the lane lines. Where it ran under the
    //    white edge line the two fought for depth. It now lies 3 mm lower.
    // 2. Hatch strokes inside a narrow double yellow read as ladder rungs. paintfix.py lists them.
    public static class PaintClean {
        public static readonly bool On=!Valley.Classic&&!Valley.Has("-nocleanpaint");
        public const float StripDrop=.003f;

        // Sorted file offsets of the records to leave out of paint.bin.
        internal static int[] Load(string root){
            var rungs=List(root,"paintfix.bin",On,"rung");
            // Kerb strip across side road and drive mouths (tools/edgefix.py).
            var mouths=List(root,"edgefix.bin",EdgeClean.On,"mouth");
            var all=new int[rungs.Length+mouths.Length];
            rungs.CopyTo(all,0);mouths.CopyTo(all,rungs.Length);
            Array.Sort(all);
            return all;
        }
        static int[] List(string root,string name,bool on,string what){
            string list=Path.Combine(root,name);
            if(!on||!File.Exists(list))return Array.Empty<int>();
            using var r=new BinaryReader(File.OpenRead(list));
            if(r.ReadUInt32()!=0x31584650||r.ReadInt64()!=new FileInfo(Path.Combine(root,"paint.bin")).Length){
                UnityEngine.Debug.LogWarning($"AMHERST {name} is for other paint: run its script again");
                return Array.Empty<int>();
            }
            var drop=new int[r.ReadInt32()];
            for(int i=0;i<drop.Length;i++)drop[i]=r.ReadInt32();
            UnityEngine.Debug.Log($"AMHERST cleanpaint ready: {drop.Length} {what} triangles");
            return drop;
        }
        // Collapse a listed triangle onto its first corner: same record count, nothing drawn.
        internal static void Apply(int[] drop,byte[] records,long offset,int length){
            int i=Array.BinarySearch(drop,(int)offset);
            if(i<0)i=~i;
            for(;i<drop.Length&&drop[i]<offset+length;i++){
                int at=drop[i]-(int)offset;
                Buffer.BlockCopy(records,at+1,records,at+5,4);
                Buffer.BlockCopy(records,at+1,records,at+9,4);
            }
        }
    }
}
