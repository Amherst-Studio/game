using System;
using System.IO;
using UnityEngine;

namespace Amherst
{
    // The packer emits these frames from the surveyed wall used to cut each doorway.
    [Serializable]
    sealed class MechanicBay
    {
        [Serializable] sealed class Directory { public MechanicBay[] bays=null; }
        public string id="", shop="";
        public int edge;
        public float x,y,dx,dy,width,height,depth,approach;
        internal Vector2 Door=>new(x,y);
        internal Vector2 Right=>new(dx,dy);
        internal Vector2 In=>new(dy,-dx);
        internal Vector2 At(float across,float along)=>Door+Right*across+In*along;
        internal Vector2 Local(Vector2 p)=>new(Vector2.Dot(p-Door,Right),Vector2.Dot(p-Door,In));
        internal bool Annex=>edge== -2;
        internal bool ReverseView=>id=="ma-108849_899467"||id=="toa-9132";
        internal bool Dealer=>id=="toa-16675";
        internal float Stop=>Dealer?6.4f:Mathf.Min(4.85f,depth*.52f);
        static MechanicBay[] sites;
        internal static MechanicBay[] All=>sites??=JsonUtility.FromJson<Directory>(
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Amherst","mechanics.json"))).bays;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Preload()=>_ = All;

        internal static bool Reserved(Vector2 p){
            foreach(var site in All){
                if((site.Door-p).sqrMagnitude>20*20)continue;
                var q=site.Local(p);
                if(q.y> -site.approach-4&&q.y<site.depth+2&&Mathf.Abs(q.x)<(site.Annex&&q.y>=-2?6:4.2f))return true;
            }
            return false;
        }

        internal void AddAnnex(WorldData.Tile tile){
            if(!Annex||tile.cell!=WorldData.Cell(At(0,5)))return;
            float w=width*.5f;
            var walls=new[]{At(-4.4f,0),At(-w,0),At(-w,depth),At(w,depth),At(w,0),
                At(4.4f,0),At(4.4f,depth+1),At(-4.4f,depth+1)};
            var lo=walls[0];var hi=lo;
            foreach(var p in walls){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
            tile.houses.Add(new WorldData.Footprint{center=(hi+lo)*.5f,half=(hi-lo)*.5f,cos=1,
                poly=walls,radiusAware=true,tall=4.8f});
        }

        internal static WorldData.Footprint[] Open(FabricBuilding site){
            var ring=site.ring;
            foreach(var b in All){
                if(b.Dealer||b.edge<0||b.edge>=ring.Length)continue;
                int k=b.edge;
                Vector2 a=b.Local(ring[k]),z=b.Local(ring[(k+1)%ring.Length]);
                if(Mathf.Abs(a.y)>.008f||Mathf.Abs(z.y)>.008f||a.x> -b.width*.5f||z.x<b.width*.5f)continue;
                var p=new Vector2[ring.Length+4];
                Array.Copy(ring,p,k+1);
                float w=b.width*.5f;
                p[k+1]=b.At(-w,0);p[k+2]=b.At(-w,b.depth);
                p[k+3]=b.At(w,b.depth);p[k+4]=b.At(w,0);
                Array.Copy(ring,k+1,p,k+5,ring.Length-k-1);
                return new[]{new WorldData.Footprint{center=(site.lo+site.hi)*.5f,half=(site.hi-site.lo)*.5f,
                    cos=1,poly=p,radiusAware=true}};
            }
            return null;
        }
    }
}
