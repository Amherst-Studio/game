using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // The near ground ends at +/-504 m from the center cell. Its 3 m
        // vertices lie on linear intervals between the same 6 m USGS samples.
        // 1.125 m in town, 6 m further out, 12 m in the outer valley.
        // Density boundaries align with 144 m cells. See houseline-streets.mjs.
        // The picture ends at y -8496; the woods beyond it repeat its last 900 m, mirrored back and forth.
        internal static Vector2 ValleyUV(Vector2 p)=>ValleyUV27(p.y< -8496?new Vector2(p.x,-8496+Mathf.PingPong(-8496-p.y,900)):p);
        static Vector2 ValleyUV27(Vector2 p)=>new Vector2(
            (p.x+10368f+Mathf.Clamp(p.x+7200,0,13248)+(26f/3)*Mathf.Clamp(p.x+3024,0,6048))/(12*8192f),
            (p.y+8496f+Mathf.Clamp(p.y+7056,0,15120)+(26f/3)*Mathf.Clamp(p.y+3744,0,6912))/(12*8192f));
        int[] steps;
        Mesh ridge;
        Texture2D land;
        Material slope;
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct TerrainSample {
            public Vector3 point,normal;
            public Vector2 uv;
        }
        // One worker owns this buffer until a complete mesh is ready.
        // Keep the previous GPU mesh live even if the car changes cells
        // several times or turns around before the worker finishes.
        TerrainSample[] samples;
        int[] ridgeOrder;
        Vector2Int ridgeCell;
        Task<Bounds> pendingRidge;
        void InitHorizon(Texture2D distant){
            // Nearby tree placement still needs the woodland atlas on a headless host.
            InitForest(distant!=null);
            if(distant==null&&Valley.Headless)return;
            InitApproachPaint();
            land=distant;
            if(land.width!=8192||land.height!=8192)throw new System.IO.InvalidDataException("Incomplete town background");
            land.filterMode=FilterMode.Trilinear;
            land.anisoLevel=4;
            land.wrapMode=TextureWrapMode.Clamp;
            slope=Lit(land,.08f);
            var axis=new List<int>{0};
            for(int s=0;s<7320;){
                s+=s<504?6:s<1296?12:s<2304?36:s<5400?72:144;
                axis.Insert(0,-s);axis.Add(s);
            }
            steps=axis.ToArray();
            int w=steps.Length;
            var order=new List<int>(6*w*w);
            ridgeRow=new int[w];
            for(int j=0;j<w-1;j++)for(int i=0;i<w-1;i++){
                if(i==0)ridgeRow[j]=order.Count;
                if(steps[i]>=-348&&steps[i]<348&&steps[j]>=-348&&steps[j]<348)continue;
                int k=j*w+i;
                order.Add(k);order.Add(k+1);order.Add(k+w);
                order.Add(k+w);order.Add(k+1);order.Add(k+w+1);
            }
            ridgeOrder=order.ToArray();
            samples=new TerrainSample[w*w];
            ridge=new Mesh{indexFormat=IndexFormat.UInt32};
            ridge.MarkDynamic();
            ridge.SetVertexBufferParams(samples.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            // The start draws frames before the first mountains are made. A new buffer holds whatever was in memory,
            // and Unity drops a mesh whose points are not numbers.
            ridge.SetVertexBufferData(samples,0,0,samples.Length,0,MeshUpdateFlags.DontRecalculateBounds);
            CreateBendRidge();
        }
        Bounds Mountains(Vector2Int cell){
            int w=steps.Length;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int j=0;j<w;j++)for(int i=0;i<w;i++){
                int x=(cell.x*144+72)+steps[i],z=(cell.y*144+72)+steps[j];
                int d=Mathf.Max(Mathf.Abs(steps[i]),Mathf.Abs(steps[j]));
                if(d<348)continue;
                // A land point always has the same height on the far
                // mesh. Forest cover is a separate world-anchored layer.
                var p=new Vector2(Mathf.Clamp(x,-10800,22188),Mathf.Clamp(z,Data.lake27==null?-9300:Lake27Data.Y0,14088));
                float elevation=Data.Height(p)-.54f;
                low=Mathf.Min(low,elevation);high=Mathf.Max(high,elevation);
                samples[j*w+i]=new TerrainSample{
                    point=new Vector3(p.x,elevation,-p.y),
                    uv=ValleyUV(p)
                };
            }
            // Sum the area-weighted normals of the original triangles,
            // including the transitions between different grid spacings.
            for(int i=0;i<ridgeOrder.Length;i+=3){
                ref var a=ref samples[ridgeOrder[i]];
                ref var b=ref samples[ridgeOrder[i+1]];
                ref var c=ref samples[ridgeOrder[i+2]];
                var normal=Vector3.Cross(b.point-a.point,c.point-a.point);
                a.normal+=normal;b.normal+=normal;c.normal+=normal;
            }
            for(int i=0;i<samples.Length;i++)samples[i].normal.Normalize();
            var first=samples[0].point;
            var last=samples[samples.Length-1].point;
            var bounds=new Bounds();
            bounds.SetMinMax(new Vector3(first.x,low,last.z),new Vector3(last.x,high,first.z));
            preparedForest=PlanForest(cell);
            PrepareApproachPaint(cell);
            return bounds;
        }
        bool ridgePublished31;
        Vector2Int intro32PublishedCell;
        Task<Bounds> StartHorizon(Vector2Int cell)=>Task.Run(()=>Mountains(cell));
        void UpdateHorizon(Vector2Int cell,bool move,bool jump,bool covered){
            if(ridge==null||(!move&&pendingRidge==null))return;
            // Place immediately follows a covered load. Its horizon is already on the GPU.
            if(jump&&pendingRidge==null&&ridgePublished31&&ridgeCell==cell)return;
            if(pendingRidge!=null&&ridgeCell!=cell){
                if(!jump&&!pendingRidge.IsCompleted)return;
                pendingRidge.GetAwaiter().GetResult();
                pendingRidge=null;
            }
            if(pendingRidge==null){
                ridgeCell=cell;
                pendingRidge=StartHorizon(cell);
            }
            // The worker can finish under the old sky. Swap land, trees and paint together on the cut.
            if(Intro32Waiting)return;
            // Do not make the final tile pay for the horizon as well.
            if(!jump&&(!pendingRidge.IsCompleted||(!covered&&Queued>0)||StreamEvents!=0))return;
            PublishHorizon(cell);
        }
        void PublishHorizon(Vector2Int cell){
            var bounds=pendingRidge.GetAwaiter().GetResult();
            pendingRidge=null;
            ridge.SetVertexBufferData(samples,0,0,samples.Length,0,MeshUpdateFlags.DontRecalculateBounds);
            PublishBendRidge(cell,bounds);
            ridge.bounds=bounds;
            PublishApproachPaint();
            PublishRidgeLot(cell);
            forest=preparedForest;preparedForest=null;
            intro32PublishedCell=cell;
            ridgePublished31=true;
            StreamEvents|=32;
        }
        void ReleaseHorizon(){ReleaseJunctionApproach();ReleaseForest();foreach(var mesh in approach)Destroy(mesh);Destroy(bendSlope);Destroy(slope);Destroy(ridge);if(land)Resources.UnloadAsset(land);}
    }
}
