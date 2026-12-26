using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // AMH.802. Keep the detailed collision set off the global list of
        // buildings. Only the bins touched by the moving body are tested.
        readonly Dictionary<Vector2Int,List<WorldData.Footprint>> northBins=new();
        readonly List<(Mesh mesh,Bounds box,Matrix4x4[] transforms)> northDraw=new();
        readonly List<(MeshRenderer view,Bounds box)> northWalls=new();      // the large single shapes: normal renderers
        Material northStone;
        float[][] northTrees;

        static bool NorthGround(Vector2 p){
            float x=p.x-66,z=p.y+2067.2f;
            if(x< -21||x>191||Mathf.Abs(z)>107)return false;
            float u=.989506f*x+.144492f*z,v=.989506f*z-.144492f*x;
            return u>5.5f&&u<175&&v> -75&&v<72;
        }
        static Vector2Int NorthCell(Vector2 p)=>Vector2Int.FloorToInt(p*.25f);
        void NorthObstacle(Vector2 p,float yaw,float w,float d){
            var f=new WorldData.Footprint{center=p,half=new Vector2(w,d),
                sin=Mathf.Sin(yaw),cos=Mathf.Cos(yaw),poly=Array.Empty<Vector2>()};
            var r=Vector2.one*(w+d);
            var start=NorthCell(p-r);var end=NorthCell(p+r);
            for(int x=start.x;x<=end.x;x++)for(int y=start.y;y<=end.y;y++){
                var k=new Vector2Int(x,y);
                if(!northBins.TryGetValue(k,out var list))northBins[k]=list=new List<WorldData.Footprint>();
                list.Add(f);
            }
        }
        bool NorthBlocked(Vector2 p,float r){
            if(p.x< -39||p.x>261||p.y< -2539||p.y> -1394)return false;
            var start=NorthCell(p-Vector2.one*r);var end=NorthCell(p+Vector2.one*r);
            for(int x=start.x;x<=end.x;x++)for(int y=start.y;y<=end.y;y++){
                if(!northBins.TryGetValue(new Vector2Int(x,y),out var list))continue;
                foreach(var f in list)if(f.Contains(p,r))return true;
            }
            return false;
        }
        void ReadNorth(){
            var tex=Resources.Load<Texture2D>("NorthStone");
            tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;
            northStone=Lit(tex,.196f);
            groundMix.SetTexture("_NorthShade",Resources.Load<Texture2D>("NorthShade"));
            var file=Resources.Load<TextAsset>("NorthSites");
            var data=JObject.Parse(file.text);
            Resources.UnloadAsset(file);
            northTrees=data["trees"].ToObject<float[][]>();
            foreach(var a in northTrees)if(a[2]>4)
                NorthObstacle(new Vector2(a[0],a[1]),0,.293f*a[3],.293f*a[3]);
            foreach(var a in data["walls"].ToObject<float[][]>())
                NorthObstacle(new Vector2(a[0],a[1]),a[2],a[3],a[4]);
            file=Resources.Load<TextAsset>("North");
            using var reader=new BinaryReader(new MemoryStream(file.bytes));
            var shapes=new List<Mesh>();
            while(reader.BaseStream.Position<reader.BaseStream.Length){
                int n=reader.ReadInt32();
                if(n<=0||n%3!=0||n>200000)throw new InvalidDataException("North section");
                var v=new Vector3[n];var uv=new Vector2[n];var indices=new int[n];
                for(int i=0;i<n;i++){
                    v[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),-reader.ReadSingle());
                    indices[i]=i+(i%3==0?0:i%3==1?1:-1);
                }
                for(int i=0;i<n;i++)uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,uv=uv};
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                if(shapes.Count>=12){
                    var view=Make(transform,"North walls",mesh,northStone).GetComponent<MeshRenderer>();
                    view.gameObject.SetActive(false);northWalls.Add((view,mesh.bounds));
                }
                shapes.Add(mesh);
            }
            Resources.UnloadAsset(file);
            var batches=new Dictionary<Vector3Int,List<Matrix4x4>>();
            foreach(var a in data["plots"].ToObject<float[][]>()){
                var p=new Vector2(a[1],a[2]);
                NorthObstacle(p,a[3],a[4]/2,a[6]/2);
                // Two contiguous groups per style. Even the densest
                // section fits a single instance buffer.
                var k=new Vector3Int((int)a[0],p.x<156?0:1,0);
                if(!batches.TryGetValue(k,out var list))batches[k]=list=new List<Matrix4x4>();
                list.Add(Matrix4x4.TRS(Data.World(p),Quaternion.Euler(0,Mathf.Rad2Deg*a[3],0),new Vector3(a[4],a[5],a[6])));
            }
            foreach(var item in batches){
                if(item.Value.Count>511)throw new InvalidDataException("North instance count");
                var b=new Bounds(item.Value[0].GetColumn(3),Vector3.zero);
                foreach(var m in item.Value)b.Encapsulate((Vector3)m.GetColumn(3));
                b.Expand(new Vector3(3,10,3));
                northDraw.Add((shapes[item.Key.x],b,item.Value.ToArray()));
            }
        }
        void PlantNorth(Block block){
            var cell=block.tile.cell;
            if(cell.x<0||cell.x>1||cell.y< -15||cell.y> -14)return;
            foreach(var a in northTrees){
                var p=new Vector2(a[0],a[1]);
                if(WorldData.Cell(p)!=cell)continue;
                int id=(int)a[4];
                var size=new Vector3(a[3],(a[2]+.16f)/Canopy.Heights[id],a[3]);
                block.Add(6+id,Matrix4x4.TRS(Data.World(p,-.16f),Quaternion.Euler(0,a[5],0),size));
            }
        }
        void DrawNorth(Vector3 eye){
            bool around=(new Vector2(eye.x-148,eye.z-2058)).sqrMagnitude<=650*650;
            foreach(var wall in northWalls){
                float d=wall.box.SqrDistance(eye);
                bool show=around&&d<=505*505;
                if(wall.view.gameObject.activeSelf!=show)wall.view.gameObject.SetActive(show);
                var shade=d>144*144?ShadowCastingMode.Off:ShadowCastingMode.On;
                if(show&&wall.view.shadowCastingMode!=shade)wall.view.shadowCastingMode=shade;
            }
            if(Stones18(eye,around)||!around)return;
            var draw=new RenderParams(northStone){receiveShadows=true};
            foreach(var batch in northDraw){
                if(!GeometryUtility.TestPlanesAABB(planes,batch.box))continue;
                float d=batch.box.SqrDistance(eye);
                if(d>505*505)continue;
                draw.shadowCastingMode=d>144*144?ShadowCastingMode.Off:ShadowCastingMode.On;
                Graphics.RenderMeshInstanced(draw,batch.mesh,0,batch.transforms,batch.transforms.Length);
            }
        }
    }
}
