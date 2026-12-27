using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Amherst {
    // Public-record ground pages (ground.bin, 'GWK1'). Same half-metre lattice
    // and size as the walk field. R asphalt, G concrete walk, B gravel: signed
    // distance, byte = 128 + 60 * metres, positive inside. A = authority.
    internal sealed class Groundwork {
        readonly Dictionary<Vector2Int,(int pos,int bytes)> directory=new();
        readonly string path;
        internal static Groundwork Load(string root){
            var file=Path.Combine(root,"ground.bin");
            if(!File.Exists(file)){Debug.LogError("AMHERST missing ground.bin");return null;}
            // The same pages with specks and saw-cut corners mended (tools/groundedge.sh).
            var mended=Path.Combine(root,"groundedge.bin");
            if(File.Exists(mended)){
                using var stamp=new BinaryReader(File.OpenRead(mended));
                stamp.BaseStream.Seek(-16,SeekOrigin.End);
                long houses=stamp.ReadInt64(),survey=stamp.ReadInt64();
                var fabric=Path.Combine(root,"fabric.bin");
                if(File.Exists(fabric)&&new FileInfo(fabric).Length!=houses)
                    Debug.LogWarning("AMHERST groundedge.bin has front paths for other houses: run tools/groundedge.sh again");
                if(survey==new FileInfo(file).Length)file=mended;
                else Debug.LogWarning("AMHERST groundedge.bin is for other ground: run tools/groundedge.sh again");
            }
            else Debug.LogError("AMHERST missing groundedge.bin");
            var pages=new Groundwork(file);
            Debug.Log($"AMHERST groundwork ready: {pages.directory.Count} pages from {Path.GetFileName(file)}");
            return pages;
        }
        Groundwork(string file){
            path=file;
            using var source=File.OpenRead(path);
            using var reader=new BinaryReader(source);
            if(reader.ReadUInt32()!=0x314b5747)throw new InvalidDataException("Expected GWK1");
            int count=reader.ReadInt32();
            long cursor=8L+count*12L;
            if(count<=0||cursor>source.Length)throw new InvalidDataException("Invalid ground count");
            for(int i=0;i<count;i++){
                var cell=new Vector2Int(reader.ReadInt16(),reader.ReadInt16());
                int pos=reader.ReadInt32(),bytes=reader.ReadInt32();
                if(pos!=cursor||bytes<=0||bytes>Aprons.Bytes+1024||(cursor+=bytes)>source.Length)
                    throw new InvalidDataException("Invalid ground page "+cell);
                directory.Add(cell,(pos,bytes));
            }
            // groundedge.bin ends with a 16 byte stamp.
            if(cursor!=source.Length&&cursor+16!=source.Length)throw new InvalidDataException("Incomplete ground index");
        }
        internal bool Has(Vector2Int cell)=>directory.ContainsKey(cell)||Rally21.In(cell)!=null;
        // Tile worker: inflate into the loaned buffer. The directory is read only.
        internal byte[] Read(Vector2Int cell,byte[] reuse){
            if(!directory.TryGetValue(cell,out var page))return Rally21Page.Blank(cell,reuse);
            var buffer=reuse??new byte[Aprons.Bytes];
            using var file=File.OpenRead(path);
            file.Seek(page.pos,SeekOrigin.Begin);
            using var stream=new DeflateStream(file,CompressionMode.Decompress);
            for(int at=0;at<buffer.Length;){
                int amount=stream.Read(buffer,at,buffer.Length-at);
                if(amount<=0)throw new EndOfStreamException("Truncated ground page "+cell);
                at+=amount;
            }
            Campus10.Page(cell,buffer);
            return buffer;
        }

        // Seal joint where a drive or lot meets a street. R: signed distance
        // to the carriageway edge (128 + 128 * metres), G: 255 where paving
        // runs on well past that edge.
        internal const int SealBytes=Aprons.Side*Aprons.Side*2;
        internal byte[] Seal(Vector2Int cell,byte[] page,WorldData.Road[] roads,int[] ids,Vector2 origin,byte[] reuse){
            const int side=Aprons.Side;
            var seal=reuse??new byte[SealBytes];
            Array.Clear(seal,0,SealBytes);
            var near=new float[side*side];
            var outward=new Vector2[side*side];
            for(int k=0;k<near.Length;k++)near[k]=-9;
            foreach(int id in ids){
                var road=roads[id];
                for(int s=1;s<road.points.Length;s++){
                    Vector2 a=road.points[s-1]-origin,b=road.points[s]-origin,ab=b-a;
                    float h0=road.widths==null?WorldData.HalfRoad(road,s,0):.5f*road.widths[s-1];
                    float h1=road.widths==null?h0:.5f*road.widths[s];
                    float reach=Mathf.Max(h0,h1)+1;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,b.x)-reach)*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.x,b.x)+reach)*2)+1);
                    int z0=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.y,b.y)-reach)*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt((Mathf.Max(a.y,b.y)+reach)*2)+1);
                    float len=Mathf.Max(1e-6f,ab.sqrMagnitude);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                        var p=new Vector2((x-.5f)*.5f,(z-.5f)*.5f);
                        float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/len);
                        var off=p-(a+ab*t);
                        float d=off.magnitude,sd=Mathf.Lerp(h0,h1,t)-d;
                        int k=z*side+x;
                        if(sd<=near[k])continue;
                        near[k]=sd;outward[k]=d>.01f?off/d:Vector2.zero;
                    }
                }
            }
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                int k=z*side+x;
                float sd=near[k];
                seal[2*k]=(byte)Mathf.Clamp(128+sd*128,0,255);
                if(sd<-.75f||sd>.75f||page[4*k]<140)continue;
                var far=new Vector2((x-.5f)*.5f,(z-.5f)*.5f)+outward[k]*(sd+2.8f);
                int fx=1+Mathf.FloorToInt(far.x*2),fz=1+Mathf.FloorToInt(far.y*2);
                if((uint)fx>=side||(uint)fz>=side)continue;
                if(page[4*(fz*side+fx)]>140&&near[fz*side+fx]< -1.5f)seal[2*k+1]=255;
            }
            ClearModelled(cell,page,near,origin);
            TrimRims(page);
            KeepDowntown(page,origin);
            Rally21Page.Stamp(cell,page,near,origin);
            return seal;
        }

        // Where authority covers only a street (commercial parcels, hero
        // areas) its margin would cut a thin ribbon of lawn through the old
        // paving. Unpaved samples within 1.5 m of that limit keep the old ground.
        static void TrimRims(byte[] page){
            const int side=Aprons.Side,reach=3;
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                int k=4*(z*side+x);
                if(page[k+3]<128||page[k]>142||page[k+1]>142||page[k+2]>142)continue;
                bool limit=false;
                for(int dz=-reach;dz<=reach&&!limit;dz+=reach)for(int dx=-reach;dx<=reach;dx+=reach){
                    int nx=Mathf.Clamp(x+dx,0,side-1),nz=Mathf.Clamp(z+dz,0,side-1);
                    // 1 marks a sample trimmed by this pass, not a real limit.
                    byte a=page[4*(nz*side+nx)+3];
                    if(a<128&&a!=1){limit=true;break;}
                }
                if(limit)page[k+3]=1;
            }
        }

        // Downtown's kerbs and brick walks are hand built and its asphalt runs
        // wider than the surveyed edge: leave that block's ground as it was.
        static void KeepDowntown(byte[] page,Vector2 origin){
            const int side=Aprons.Side;
            if(origin.x>-285||origin.x+144<-470||origin.y>1765||origin.y+144<1225)return;
            for(int z=0;z<side;z++)for(int x=0;x<side;x++){
                if(KerbsideProps.Urban(origin+new Vector2((x-.5f)*.5f,(z-.5f)*.5f)))page[4*(z*side+x)+3]=0;
            }
        }

        // The UMass pond walks are a landmark model laid over the terrain, a
        // little off their surveyed lines. Keep lawn beside them rather than
        // a second, offset path. Streets (near >= -.5) are left alone.
        Dictionary<Vector2Int,List<Vector2>> modelled;
        // Main thread, once, before any tile is read.
        internal void ModelledWalks(byte[] raw){
            int at=0,bytes=0;
            for(int part=0;part<3;part++){
                if(part>0)at+=bytes;
                bytes=BitConverter.ToInt32(raw,at);at+=4;
                if(bytes<=0||bytes%72!=0||at+bytes>raw.Length)throw new InvalidDataException("Unexpected campus walk model");
            }
            var f=new float[bytes/4];
            Buffer.BlockCopy(raw,at,f,0,bytes);
            int n=bytes/24;
            modelled=new Dictionary<Vector2Int,List<Vector2>>();
            for(int i=0;i<n;i+=3){
                if(f[(n+i)*3]!=-3f)continue;           // the paving material
                Vector2 a=new(f[i*3],f[i*3+2]),b=new(f[i*3+3],f[i*3+5]),c=new(f[i*3+6],f[i*3+8]);
                float rise=Mathf.Max(Mathf.Abs(f[i*3+1]-f[i*3+4]),Mathf.Abs(f[i*3+1]-f[i*3+7]));
                if(rise>.4f||Mathf.Abs(Cross(b-a,c-a))<.01f)continue;
                var lo=WorldData.Cell(Vector2.Min(a,Vector2.Min(b,c))-Vector2.one*3);
                var hi=WorldData.Cell(Vector2.Max(a,Vector2.Max(b,c))+Vector2.one*3);
                for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++){
                    var key=new Vector2Int(x,y);
                    if(!modelled.TryGetValue(key,out var list))modelled.Add(key,list=new List<Vector2>(256));
                    list.Add(a);list.Add(b);list.Add(c);
                }
            }
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static float Segment2(Vector2 p,Vector2 a,Vector2 b){
            var ab=b-a;
            return (p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude))).sqrMagnitude;
        }
        void ClearModelled(Vector2Int cell,byte[] page,float[] near,Vector2 origin){
            if(modelled==null||!modelled.TryGetValue(cell,out var list))return;
            const int side=Aprons.Side;
            const float reach=2.8f;
            for(int i=0;i<list.Count;i+=3){
                Vector2 a=list[i]-origin,b=list[i+1]-origin,c=list[i+2]-origin;
                var lo=Vector2.Min(a,Vector2.Min(b,c))-Vector2.one*reach;
                var hi=Vector2.Max(a,Vector2.Max(b,c))+Vector2.one*reach;
                int x0=Mathf.Max(0,Mathf.FloorToInt(lo.x*2)),x1=Mathf.Min(side-1,Mathf.CeilToInt(hi.x*2)+1);
                int z0=Mathf.Max(0,Mathf.FloorToInt(lo.y*2)),z1=Mathf.Min(side-1,Mathf.CeilToInt(hi.y*2)+1);
                for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
                    int k=z*side+x;
                    if(near[k]>=-.5f||page[4*k]<=110&&page[4*k+1]<=110)continue;
                    var p=new Vector2((x-.5f)*.5f,(z-.5f)*.5f);
                    float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
                    bool inside=u>=0&&v>=0&&w>=0||u<=0&&v<=0&&w<=0;
                    if(!inside&&Mathf.Min(Segment2(p,a,b),Mathf.Min(Segment2(p,b,c),Segment2(p,c,a)))>reach*reach)continue;
                    page[4*k]=(byte)Mathf.Min(page[4*k],(byte)104);
                    page[4*k+1]=(byte)Mathf.Min(page[4*k+1],(byte)104);
                }
            }
        }

        // True when the page owns this point of the cell (metres from its origin).
        internal static bool Owns(byte[] page,Vector2 local,out int k){
            int x=1+Mathf.FloorToInt(local.x*2),z=1+Mathf.FloorToInt(local.y*2);
            k=0;
            if(page==null||(uint)x>=Aprons.Side||(uint)z>=Aprons.Side)return false;
            k=4*(z*Aprons.Side+x);
            return page[k+3]>=128;
        }
        // Any owned paving within 'margin' metres of the point.
        internal static bool Paved(byte[] page,Vector2 local,float margin){
            if(!Owns(page,local,out int k))return false;
            int edge=128-Mathf.RoundToInt(margin*60);
            return page[k]>=edge||page[k+1]>=edge||page[k+2]>=edge;
        }
    }

    public sealed partial class Neighborhood {
        Texture2D groundworkTexture,groundworkSeal;
        readonly Stack<byte[]> groundworkSeals=new Stack<byte[]>(12);
        // Every ground composition must call this: the material is shared.
        void BindGroundwork(Block block){
            var page=block.tile.ground;
            groundMix.SetFloat("_HasGroundwork",page==null?0:1);
            groundMix.SetFloat("_Rally21",Rally21.In(block.tile.cell)!=null?1:0);
            if(page==null)return;
            if(groundworkTexture==null){
                groundworkTexture=new Texture2D(Aprons.Side,Aprons.Side,TextureFormat.RGBA32,false,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
                };
                groundworkSeal=new Texture2D(Aprons.Side,Aprons.Side,TextureFormat.RG16,false,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
                };
                groundMix.SetTexture("_Groundwork",groundworkTexture);
                groundMix.SetTexture("_GroundSeal",groundworkSeal);
            }
            groundworkTexture.LoadRawTextureData(page);groundworkTexture.Apply(false,false);
            groundworkSeal.LoadRawTextureData(block.tile.groundSeal);groundworkSeal.Apply(false,false);
        }
        // A tree root deep inside a surveyed drive, lot or walk.
        static bool GroundworkRoot(byte[] page,Vector2 local)=>Groundwork.Owns(page,local,out int k)&&(page[k]>=146||page[k+1]>=146);
        void GroundworkTrees(Block block,Vector2 origin){
            Rally21Attach(block,origin);
            var page=block.tile.ground;
            if(page==null)return;
            for(int i=block.grove.Count-1;i>=0;i--){
                if(block.grove[i].treeWell)continue;
                var m=block.grove[i].pose;
                if(GroundworkRoot(page,new Vector2(m.m03,-m.m23)-origin))block.grove.RemoveAt(i);
            }
        }
    }
}
