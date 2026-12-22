using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    internal sealed class Landings {
        internal readonly byte[] step;
        internal readonly Dictionary<Vector2Int,(float datum,float rise,float width,int count,float depth)> entries=new();
        internal Landings(string root){
            using var r=new BinaryReader(File.OpenRead(Path.Combine(root,"sills.bin")));
            if(r.ReadUInt32()!=0x314c4953)throw new InvalidDataException("Expected SIL1");
            int len=r.ReadInt32();
            if(len<=0||len%72!=0||len>65536)throw new InvalidDataException("Invalid tread mesh");
            step=r.ReadBytes(len);
            while(r.BaseStream.Position<r.BaseStream.Length){
                var key=new Vector2Int(r.ReadInt32(),r.ReadInt32());
                float y=r.ReadSingle(),rise=r.ReadSingle(),w=r.ReadSingle();
                int n=r.ReadInt32();
                float depth=r.ReadSingle();
                if(n<0||n>10||rise<0||rise>.208f||w<.8f||w>1.82f||depth<0||
                   !float.IsFinite(y+rise+w+depth))
                    throw new InvalidDataException("Invalid door survey "+key);
                entries.Add(key,(y,rise,w,n,depth));
            }
        }
    }
    public sealed partial class Neighborhood {
        int stepModel;
        void Landing(Block b,int id,ref Matrix4x4 m){
            var p=new Vector2(m.m03,-m.m23);
            if(!Data.landings.entries.TryGetValue(Address(p.x,p.y),out var q))
                throw new InvalidDataException("Missing residential grade "+p);
            m.m13=q.datum;
            var side=new Vector2(m.m00,-m.m20);
            // Model +south is Unity -Z. Use the same local face as the
            // thresholds in the exported house mesh.
            var front=new Vector2(-m.m02,m.m22);
            float sx=side.magnitude,sz=front.magnitude;
            side/=sx;front/=sz;
            var turn=Quaternion.LookRotation(new Vector3(-front.x,0,front.y));
            Vector3 At(float x,float top,float z){
                var v=p+front*z+side*x;
                return new Vector3(v.x,top,-v.y);
            }
            void BlockAt(float width,float depth,float z,float top,float height){
                var size=new Vector3(width,height,depth);
                b.Add(stepModel,Matrix4x4.TRS(At(0,top,z),turn,size));
            }
            // The walker uses the same horizontal planes as the visible tops.
            void Walk(float half,float back,float fore,float level){
                var list=b.walks??=new List<Vector3>();
                var a=At(-half,level,back);var h=At(half,level,back);
                var c=At(half,level,fore);var d=At(-half,level,fore);
                list.Add(a);list.Add(h);list.Add(c);
                list.Add(c);list.Add(d);list.Add(a);
            }
            bool small=SmallLanding(id);
            float lip=sz*(small?5.91f:7.57f),top=q.datum+(small?.308f:.3205f);
            Walk((small?1.04f:2.3f)*sx,5.5f*sz,lip,top);
            if(q.depth>2.74f)BlockAt(16*sx,11*sz,0,q.datum-2.68f,q.depth-2.46f);
            float bottom=small?.45f:1.18f;
            float drop=q.depth+.4f;
            if(drop>bottom)BlockAt((small?1.96f:4.55f)*sx,lip-5.5f*sz,(lip+5.5f*sz)*.5f,
                q.datum-bottom+.12f,drop-bottom+.62f);
            for(int j=0;j<q.count;j++){
                float z=lip+j*.307f,y=top-(j+1)*q.rise;
                BlockAt(q.width,.312f,z+.1535f,y,Mathf.Max(.29f,top-y>1?.53f:.39f)+(q.count-j-1)*q.rise);
                Walk(q.width*.5f,z,z+.307f,y);
            }
        }
    }
}
