using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        Texture2D pondCover;
        byte[] trailMap;
        void ReadPondLand(){
            var file=Resources.Load<TextAsset>("PondLand");
            trailMap=new byte[1024*1024*4];
            using(var stream=new DeflateStream(new MemoryStream(file.bytes),CompressionMode.Decompress))
            using(var reader=new BinaryReader(stream)){
                int n=0;
                while(n<trailMap.Length){
                    int r=reader.Read(trailMap,n,trailMap.Length-n);
                    if(r==0)throw new InvalidDataException("Truncated pond path mask");
                    n+=r;
                }
                if(reader.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Pond path mask size");
            }
            Resources.UnloadAsset(file);
            pondCover=new Texture2D(1024,1024,TextureFormat.RGBA32,false,true){
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            pondCover.LoadRawTextureData(trailMap);pondCover.Apply(false,true);
            groundMix.SetTexture("_PondLand",pondCover);
        }
        internal bool OnSand(Vector2 p){
            int u=Mathf.FloorToInt((p.x+480)*2),v=Mathf.FloorToInt((p.y+3264)*2);
            return (uint)u<1024&&(uint)v<1024&&trailMap[4*(u+v*1024)+1]>=128;
        }
        internal string NearShore(Vector2 p){
            if(p.x< -458||p.x>15||p.y< -3160||p.y> -2885)return null;
            if(OnSand(p))return p.x< -300?"North Beach":"South Beach";
            if((p-new Vector2(-434,-2991)).sqrMagnitude<20*20)return "North Beach";
            if((p-deck.center).sqrMagnitude<6*6)return "Fishing deck";
            for(int i=1;i<trail.Length;i++){
                var delta=trail[i]-trail[i-1];
                var off=p-trail[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(delta,off)/delta.sqrMagnitude);
                if((off-t*delta).sqrMagnitude<4*4)return i<24?"Jackson Trail":"Robert Frost Trail";
            }
            return null;
        }
        bool ClearGround(float x,float z,int rad){
            int u=Mathf.FloorToInt((x+480)*2),v=Mathf.FloorToInt((z+3264)*2);
            if(u<rad||u>=1024-rad||v<rad||v>=1024-rad)return false;
            for(int i=v-rad;i<=v+rad;i++)for(int j=u-rad;j<=u+rad;j++){
                int k=(i*1024+j)*4;
                if(trailMap[k]>43||trailMap[k+1]>85||trailMap[k+2]>35||trailMap[k+3]>62)return true;
            }
            return false;
        }
        // Leave the lawn to the northwest open. Rebuild the broken fringe
        // along the other side of the clearing from the 2025 aerial.
        static readonly Vector2[] meadowEdge={
            new(-416,-2988),new(-411,-2991),new(-405,-2995),new(-402,-2986),new(-397,-2983),
            new(-393,-2992),new(-389,-2990),new(-383,-2995),new(-386,-2985),new(-377,-2999),
            new(-373,-2994),new(-370,-2986),new(-367,-2996),new(-405,-2974),new(-397,-2976),
            new(-373,-3036),new(-385,-3049),new(-393,-3056),new(-400,-3052),new(-411,-3044),
            new(-421,-3043),new(-429,-3041),new(-433,-3038),new(-443,-3037),new(-445,-3029)
        };
        void MeadowTrees(Block block){
            var cell=block.tile.cell;
            for(int i=0;i<meadowEdge.Length;i++){
                var seed=meadowEdge[i];
                if(WorldData.Cell(seed)!=cell)continue;
                var rng=new System.Random(1737+139*i);
                float R()=>(float)rng.NextDouble();
                for(int j=0;j<6;j++){
                    var point=j==0?seed:seed+new Vector2(R()-.5f,R()-.5f)*7.3f;
                    if(WorldData.Cell(point)!=cell||ClearGround(point.x,point.y,3))continue;
                    var road=Data.Nearest(block.tile,point);
                    if(road.distance-road.width<3.25f)continue;
                    int id=j==0?(i%9==0?15:((i*7)%9)):rng.Next(3);
                    float spread=j==0?.81f+R()*.42f:.32f+R()*.46f;
                    float h=j==0?(9.6f+R()*8.5f)/Canopy.Heights[id]:.09f+R()*.18f;
                    block.Add(6+id,Matrix4x4.TRS(Data.World(point,j==0?-.18f:-.36f),
                        Quaternion.Euler(0,R()*360,0),new Vector3(spread,h,spread)));
                }
            }
        }
        void ClearPondTrail(Block block){
            var cell=block.tile.cell;
            if(cell.x< -4||cell.x>0||cell.y< -23||cell.y> -20)return;
            MeadowTrees(block);
            for(int i=block.grove.Count-1;i>=0;i--){
                var m=block.grove[i].pose;
                if(ClearGround(m.m03,-m.m23,m.m11>.58f?3:2))block.grove.RemoveAt(i);
            }
        }
    }
}
