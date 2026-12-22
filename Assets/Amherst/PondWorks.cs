using System;
using System.IO;
using System.Text;
using UnityEngine;
using Newtonsoft.Json.Linq;
using Object=UnityEngine.Object;

namespace Amherst {
    public sealed partial class Neighborhood {
        FieldLayer[] shores;
        WorldData.Footprint[] shoreProps;
        WorldData.Footprint deck;
        Material boards,reeds,granite;
        float deckLevel;
        float[][] visitors;
        internal Vector2[] trail,cutoff,pointTrail;
        void LoadTrail(){
            var file=Resources.Load<TextAsset>("PondWorks");
            using var reader=new BinaryReader(new MemoryStream(file.bytes));
            var info=JObject.Parse(Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32())));
            var data=info["barriers"].ToObject<float[][]>();
            shoreProps=Array.ConvertAll(data,t=>new WorldData.Footprint{
                center=new Vector2(t[0],t[1]),half=new Vector2(t[3]/2,t[4]/2),
                cos=Mathf.Cos(t[2]),sin=Mathf.Sin(t[2]),poly=Array.Empty<Vector2>()
            });
            Vector2[] Line(string key)=>Array.ConvertAll(info[key].ToObject<float[][]>(),q=>new Vector2(q[0],q[1]));
            visitors=info["cars"].ToObject<float[][]>();
            trail=Line("trail");cutoff=Line("south");pointTrail=Line("spur");
            deckLevel=(float)info["deckY"];
            deck=new WorldData.Footprint{center=new Vector2(-148.4f,-2933.2f),cos=1,half=Vector2.one*4,poly=Line("deck")};
            var atlas=Resources.Load<Texture2D>("TrailBoards");
            atlas.wrapMode=TextureWrapMode.Clamp;atlas.filterMode=FilterMode.Trilinear;atlas.anisoLevel=14;
            boards=Lit(atlas,.175f);
            reeds=new Material(foliage);
            reeds.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("TrailGrass"));
            reeds.SetFloat("_AlphaCutoff",.38f);
            granite=Lit(Resources.Load<Texture2D>("BankGranite"),.157f);
            var list=(JArray)info["inventory"];
            shores=new FieldLayer[list.Count];
            for(int j=0;j<list.Count;j++){
                var row=list[j];int n=(int)row["count"]*3;
                var buf=reader.ReadBytes(n*24);
                if(buf.Length!=n*24)throw new InvalidDataException("Pond fixtures");
                int kind=(int)row["texture"];
                var s=DecodeSurface(buf,-1);
                if(kind>0)for(int k=0;k<n;k++){
                    int at=12*(n+k);
                    s.uv[k]=new Vector2(BitConverter.ToSingle(buf,at+4),BitConverter.ToSingle(buf,at+8));
                }
                var mesh=UploadSurface(s,kind==3?-2:-1);
                Vector3 p=mesh.bounds.center;
                var go=Make(transform,(string)row["name"],mesh,kind switch {1=>boards,2=>reeds,3=>granite,_=>walls});
                go.SetActive(false);
                shores[j]=new FieldLayer{model=go,range=(float)row["range"],surface=mesh,center=new Vector2(p.x,-p.z)};
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Trailing fixture data");
            Resources.UnloadAsset(file);
        }
        void BeachLot(Block block){
            if(block.tile.cell.x< -4||block.tile.cell.x> -3||block.tile.cell.y!= -21)return;
            foreach(var t in visitors){
                var center=new Vector2(t[0],t[1]);
                if(WorldData.Cell(center)!=block.tile.cell)continue;
                block.Add(44+(int)t[3],Matrix4x4.TRS(Data.World(center,.016f),Data.Orientation(center,t[2]),Vector3.one));
                block.tile.houses.Add(new WorldData.Footprint{center=center,cos=Mathf.Cos(t[2]),sin=Mathf.Sin(t[2]),
                    half=new Vector2(1,2.43f),poly=Array.Empty<Vector2>()});
            }
        }
        bool ShoreObstacle(Vector2 p,float margin){
            if(p.x< -461||p.x> -116||p.y> -2900||p.y< -3075)return false;
            foreach(var obstacle in shoreProps)if(obstacle.Contains(p,margin))return true;
            return margin>.6f&&deck.Contains(p,0);
        }
        void ShoreRange(Vector2 p){
            foreach(var item in shores){
                float d=item.range+(item.model.activeSelf?51:0);
                bool draw=(p-item.center).sqrMagnitude<d*d;
                if(draw!=item.model.activeSelf)item.model.SetActive(draw);
            }
        }
        void ReleaseTrail(){
            if(shores!=null)foreach(var m in shores)Object.Destroy(m.surface);
            Object.Destroy(boards);Object.Destroy(reeds);Object.Destroy(granite);
        }
    }
}
