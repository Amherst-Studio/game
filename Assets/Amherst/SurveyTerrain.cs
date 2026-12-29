using System;
using UnityEngine;

namespace Amherst {
    // Contact under the cut paving. The renderer still owns the exact road and path outlines.
    public sealed class SurveyTerrain {
        const int Quads=48, Resolution=65, Step=3;
        static readonly bool[,] surface=Footprint();
        static bool[,] Footprint(){
            // Unity's smallest supported heightmap containing 49 samples is 65.
            // Keep the original spacing. Mark the extra east and north quads as holes.
            var mask=new bool[Resolution-1,Resolution-1];
            for(int z=0;z<Quads;z++)for(int x=0;x<Quads;x++)mask[z,x]=true;
            return mask;
        }

        readonly bool[,] footprint;
        readonly Vector3 anchor;
        readonly float span;
        float[,] heights;

        // The reader owns these points only until its packet goes back to the pool.
        public SurveyTerrain(Vector3[] points):this(points,null){}
        internal SurveyTerrain(Vector3[] points,ServiceTunnels tunnels){
            if(points.Length!=(Quads+1)*(Quads+1))throw new ArgumentException("Expected a 49 by 49 survey");
            var corner=points[Quads*(Quads+1)];
            footprint=surface;
            if(tunnels!=null){
                footprint=(bool[,])surface.Clone();
                for(int j=0;j<Quads;j++)for(int i=0;i<Quads;i++){
                    var p=points[j*(Quads+1)+i];
                    if(tunnels.Mouth(new Vector2(p.x+Step*.5f,-p.z+Step*.5f))!=null)
                        footprint[Quads-1-j,i]=false;
                }
            }
            float lo=corner.y,hi=corner.y;
            foreach(var p in points){lo=Math.Min(lo,p.y);hi=Math.Max(hi,p.y);}
            if(!float.IsFinite(lo)||!float.IsFinite(hi))throw new ArgumentException("Invalid survey height");
            float bottom=(float)Math.Floor(lo)-1;
            anchor=new Vector3(corner.x,bottom,corner.z);
            span=(float)Math.Ceiling(hi)-bottom+1;
            heights=new float[Resolution,Resolution];
            for(int j=0;j<=Quads;j++)for(int x=0;x<=Quads;x++){
                // Map rows increase south. Terrain rows increase toward positive world Z.
                heights[Quads-j,x]=(points[j*(Quads+1)+x].y-bottom)/span;
            }
        }

        // Called on the main thread only when the car or a nearby body needs this block.
        public TerrainCollider Attach(GameObject target){
            if(heights==null)throw new InvalidOperationException("Survey already attached");
            const float width=(Resolution-1)*Step;
            var data=new TerrainData{heightmapResolution=Resolution,size=new Vector3(width,span,width)};
            try{
                data.SetHeights(0,0,heights);
                data.SetHoles(0,0,footprint);
                target.transform.position=anchor;
                var collider=target.AddComponent<TerrainCollider>();
                collider.terrainData=data;
                heights=null;
                return collider;
            }catch{
                UnityEngine.Object.Destroy(data);
                throw;
            }
        }
    }
}
