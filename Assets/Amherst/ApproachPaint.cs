using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // 144 m cells, Chebyshev rows 4 and 5. The maximum over all mapped
        // centres is 125,164 triangles. See scripts/check-approach-paint.mjs.
        const int PaintRadius=5,PaintVertices=3*131072;
        const MeshUpdateFlags PaintFlags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct Mark {
            public Vector3 point;
            public uint up; // signed 8-bit normal
            public ushort u,v;
        }
        // Keep the existing road mesh for any tile whose 6/12 m height
        // lattice is unchanged. A 144 m move is an exact multiple of both.
        const int PaintTiles=11*11-7*7,TileVertices=6144*3;
        struct PaintTile {
            public Vector2Int key;
            public Bounds bounds;
            public int grid,slot,start,count;
        }
        readonly Dictionary<Vector2Int,PaintTile> painted=new Dictionary<Vector2Int,PaintTile>(PaintTiles);
        readonly PaintTile[] preparedTiles=new PaintTile[PaintTiles];
        readonly bool[] retained=new bool[PaintTiles],paintUsed=new bool[PaintTiles];
        readonly Mesh[] approach=new Mesh[PaintTiles];
        readonly MeshRenderer[] approachViews=new MeshRenderer[PaintTiles];
        int preparedCount,queuedMarks;

        readonly Mark[] markingBuffer=new Mark[PaintVertices];
        readonly byte[] rawMarking=new byte[81920];
        readonly Mark[] swatchMarks=new Mark[4];
        bool auditPaint;
        void InitApproachPaint(){
            var args=Environment.GetCommandLineArgs();
            auditPaint=Array.IndexOf(args,"-amherstTest")>=0&&Array.IndexOf(args,"-checkPaint")>=0;
            for(int i=0;i<4;i++){
                var uv=PaintUV(i);
                swatchMarks[i]=new Mark{up=0x00007f00,u=(ushort)(uv.x*65535+.5f),v=(ushort)(uv.y*65535+.5f)};
            }
            InitJunctionApproach();
            // All index buffers are static and have < 65536 elements.
            // Reserve slots once. No new Mesh or layout on a road crossing.
            var indices=new ushort[TileVertices];
            for(int i=0;i<indices.Length;i++)indices[i]=(ushort)i;
            var layout=new[]{
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm16,2)};
            for(int i=0;i<PaintTiles;i++){
                var mesh=approach[i]=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Approach markings"};
                mesh.MarkDynamic();
                mesh.SetVertexBufferParams(TileVertices,layout);
                mesh.SetIndexBufferParams(TileVertices,IndexFormat.UInt16);
                mesh.SetIndexBufferData(indices,0,0,indices.Length,PaintFlags);
                mesh.subMeshCount=1;
            }
        }
        // Inverse of the first two intervals in InitHorizon. Include the
        // packet's small apron over adjacent cells, even on negative axes.
        static float RidgeCoordinate(float r){
            float over=Mathf.Max(0,Mathf.Abs(r)-504);
            return r/6-(r<0?-over:over)/12;
        }
        float PaintedHeight(float x,float z){
            int w=steps.Length;
            float fu=w/2+RidgeCoordinate(x),fv=w/2+RidgeCoordinate(z);
            int i=(int)fu,j=(int)fv,k=j*w+i;
            float u=fu-i,v=fv-j;
            float a=samples[k+1].point.y,b=samples[k+w].point.y;
            return u+v<=1?a*u+b*v+samples[k].point.y*(1-u-v):
                a*(1-v)+b*(1-u)+samples[k+w+1].point.y*(u+v-1);
        }
        // Run on the existing horizon worker using its newly generated
        // triangles. Read exactly the same compact stream as foreground paint.
        void PrepareApproachPaint(Vector2Int cell){
            preparedCount=queuedMarks=0;
            Array.Clear(retained,0,retained.Length);
            Vector2 center=WorldData.Origin(cell)+new Vector2(72,72);
            using var file=Data.controls.OpenPaint();
            for(int j=-PaintRadius;j<=PaintRadius;j++)for(int i=-PaintRadius;i<=PaintRadius;i++){
                int grid=(Mathf.Abs(i)>NearCells?1:0)|(Mathf.Abs(j)>NearCells?2:0);
                if(grid==0)continue;
                var key=cell+new Vector2Int(i,j);
                if(painted.TryGetValue(key,out var old)&&old.grid==grid){
                    retained[old.slot]=true;
                    preparedTiles[preparedCount++]=old;
                    continue;
                }
                var raw=Data.controls.Paint(key,rawMarking,file);
                if(raw.Length==0)continue;
                int count=raw.Length/13*3;
                if(count>TileVertices||queuedMarks+count>PaintVertices)
                    throw new System.IO.InvalidDataException("Approach paint capacity");
                int start=queuedMarks;
                float low=float.PositiveInfinity,high=float.NegativeInfinity;
                for(int k=0;k<raw.Length;){
                    int kind=raw[k++];
                    var mark=swatchMarks[kind];
                    float lift=kind==2&&PaintClean.On?.043f-PaintClean.StripDrop:.043f;
                    for(int v=0;v<3;v++,k+=4){
                        float x=i*144-76+(raw[k]+256*raw[k+1])*.0025f;
                        float z=j*144-76+(raw[k+2]+256*raw[k+3])*.0025f;
                        float h=PaintedHeight(x,z)+lift;
                        if(h<low)low=h;if(h>high)high=h;
                        mark.point=new Vector3(center.x+x,h,-center.y-z);
                        markingBuffer[queuedMarks++]=mark;
                    }
                }
                preparedTiles[preparedCount++]=new PaintTile{
                    key=key,grid=grid,slot=-1,start=start,count=count,
                    bounds=new Bounds(new Vector3(center.x+i*144,(low+high)*.5f,-center.y-j*144),
                        new Vector3(145,high-low+1,145))
                };
            }
        }
        // The materials are ready only after the horizon, so the renderers are made with the first set.
        void RaiseApproachPaint(){
            var home=new GameObject("Far road paint").transform;home.SetParent(transform,false);
            for(int i=0;i<PaintTiles;i++)approachViews[i]=Far("Far paint",approach[i],walls);
            for(int row=0;row<2;row++)for(int variant=0;variant<3;variant++)
                junctionViews[row,variant]=Far("Far pavement",junctionSurfaces[row,variant],fronts[30]);
            MeshRenderer Far(string title,Mesh mesh,Material material){
                var view=Solid18.Stand(home,title,mesh,material,Matrix4x4.identity,ShadowCastingMode.Off);
                view.receiveShadows=false;view.enabled=false;
                return view;
            }
        }
        // The worker has finished. Publish a complete set in one step. Any
        // superseded worker can be dropped without changing the current set.
        void PublishApproachPaint(){
            if(!approachViews[0])RaiseApproachPaint();
            int free=0,total=0,kept=0;
            painted.Clear();Array.Clear(paintUsed,0,paintUsed.Length);
            for(int i=0;i<preparedCount;i++){
                var tile=preparedTiles[i];
                total+=tile.count;
                if(tile.slot<0){
                    while(retained[free])free++;
                    tile.slot=free++;
                    var mesh=approach[tile.slot];
                    mesh.SetVertexBufferData(markingBuffer,tile.start,0,tile.count,0,PaintFlags);
                    mesh.SetSubMesh(0,new SubMeshDescriptor(0,tile.count,MeshTopology.Triangles){
                        firstVertex=0,vertexCount=tile.count,bounds=tile.bounds
                    },PaintFlags);
                    mesh.bounds=tile.bounds;
                }else kept++;
                painted.Add(tile.key,tile);paintUsed[tile.slot]=true;
            }
            for(int i=0;i<PaintTiles;i++)if(approachViews[i].enabled!=paintUsed[i])approachViews[i].enabled=paintUsed[i];
            if(auditPaint){
                Debug.Log($"AMHERST approach {ridgeCell.x},{ridgeCell.y} triangles={total/3}");
                Debug.Log($"AMHERST markings retained={kept} uploaded={preparedCount-kept} bytes={queuedMarks*20}");
            }
        }
    }
}
