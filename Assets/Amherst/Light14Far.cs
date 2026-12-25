using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

// Sun shadows past the last cascade. Every resident cell is turned once into a 4 m grid of ground, roof and crown
// heights; a worker thread walks from each point towards the sun and keeps how high the shade reaches there. The
// shaders (Resources/Light14/Light14.hlsl) compare their own height with it. 1024 m across, no draw calls.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int FarCell=36,FarSide=256;
        const float FarStep=4;
        sealed class FarTile {public object tile;public int seen;public readonly float[] solid=new float[FarCell*FarCell],crown=new float[FarCell*FarCell];}
        readonly Dictionary<Vector2Int,FarTile> farTiles=new Dictionary<Vector2Int,FarTile>(64);
        readonly List<Vector2Int> farDrop=new List<Vector2Int>(16);
        readonly List<Valley.Cell> farCells=new List<Valley.Cell>(64);
        readonly List<BounceBlocker> farBlock=new List<BounceBlocker>(4096);
        Texture2D farMap;
        ushort[] farData;
        float[] farSolid,farCrown;
        FarTile[] farJob;
        Vector2Int farJobFrom;                       // grid cell of the job's low corner, in 4 m steps of map space
        Vector2 farFlat;float farRise,farBase,farJobBase;
        Vector4 farFrame,farJobFrame;
        Vector3 farSunAt;Vector2 farAt;
        Thread farThread;AutoResetEvent farGo;
        volatile bool farDone,farQuit;
        bool farBusy,farHave,farStale;
        int farBuilds,farStamp,farScan;
        double farWork,farMs;
        static readonly int FarFrameId=Shader.PropertyToID("_L14FarFrame"),FarSunId=Shader.PropertyToID("_L14FarSun"),FarBaseId=Shader.PropertyToID("_L14FarBase");

        void FarRig14(){
            farMap=new Texture2D(FarSide,FarSide,TextureFormat.RGHalf,false,true){name="Far shade",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            farData=new ushort[FarSide*FarSide*2];farSolid=new float[FarSide*FarSide];farCrown=new float[FarSide*FarSide];
            farJob=new FarTile[81];
            Shader.SetGlobalTexture("_L14Far",farMap);
            farGo=new AutoResetEvent(false);
            farThread=new Thread(()=>{
                while(true){
                    farGo.WaitOne();
                    if(farQuit)return;
                    try{FarRun();}catch(Exception e){Debug.LogException(e);}
                    farDone=true;
                }
            }){IsBackground=true,Name="far shade",Priority=System.Threading.ThreadPriority.BelowNormal};
            farThread.Start();
        }
        void FarEnd14(){
            farQuit=true;farGo.Set();farThread.Join(500);
            if(farMap)Destroy(farMap);
        }
        void FarTick14(){
            if(town==null||data==null)return;
            var eye=lens.transform.position;
            var here=new Vector2(eye.x,-eye.z);
            // One cell a frame is measured. The list of cells is read every half second.
            if(--farScan<=0){
                farScan=30;farCells.Clear();town.ResidentCells(farCells);farStamp++;
                foreach(var cell in farCells)if(farTiles.TryGetValue(cell.key,out var have))have.seen=farStamp;
                farDrop.Clear();
                foreach(var pair in farTiles)if(pair.Value.seen!=farStamp)farDrop.Add(pair.Key);
                foreach(var key in farDrop)farTiles.Remove(key);
            }
            if(farRow>=0)FarMeasure();
            else for(int i=farCells.Count-1;i>=0;i--){
                var cell=farCells[i];
                if(farTiles.TryGetValue(cell.key,out var have)&&ReferenceEquals(have.tile,cell.tile))continue;
                farNow=cell;farMaking=new FarTile{tile=cell.tile};farRow=0;farStale=true;break;
            }
            var toSun=-sun.transform.forward;
            float strength=L14.Get("far",1)*skyMix.x*sun.shadowStrength*Ramp(1,5,sunElevation);
            if(farBusy&&farDone){
                farBusy=farDone=false;farBuilds++;farWork+=farMs;
                farMap.SetPixelData(farData,0);farMap.Apply(false);
                farFrame=farJobFrame;farBase=farJobBase;farHave=true;
            }
            if(farHave&&strength>.01f){
                farFrame.w=strength;
                Shader.SetGlobalVector(FarFrameId,farFrame);
                // Sunlight over skylight on level ground. The sky's part is what the exposure was set for.
                float ratio=L14.Get("farRatio",3.6f)*Mathf.Lerp(.55f,1,Ramp(4,24,sunElevation));
                Shader.SetGlobalVector(FarSunId,new Vector4(toSun.x,toSun.y,toSun.z,ratio));
                float rise=toSun.y/Mathf.Max(.05f,Mathf.Sqrt(toSun.x*toSun.x+toSun.z*toSun.z));
                Shader.SetGlobalVector(FarBaseId,new Vector4(farBase,Mathf.Max(.35f,rise*FarStep*.9f),L14.Get("farCrown",.78f),0));
            }else Shader.SetGlobalVector(FarFrameId,Vector4.zero);
            if(farBusy||strength<=.01f)return;
            bool turned=Vector3.Angle(toSun,farSunAt)>.4f,moved=(here-farAt).sqrMagnitude>48*48;
            // A cell that has just come in waits until its neighbours are measured too.
            if(!turned&&!moved&&!(farStale&&farScan==15))return;
            farSunAt=toSun;farAt=here;farStale=false;
            var flat=new Vector2(toSun.x,-toSun.z);                    // map space: south is +y
            float level=flat.magnitude;
            farFlat=level>.001f?flat/level:Vector2.up;farRise=Mathf.Max(.06f,toSun.y/Mathf.Max(level,.05f));
            farJobFrom=new Vector2Int(Mathf.RoundToInt(here.x/16)*4-FarSide/2,Mathf.RoundToInt(here.y/16)*4-FarSide/2);
            farJobBase=GroundHeight(here);
            // World corner: x as the map, z = -map y, so row 0 of the texture is the job's last row.
            farJobFrame=new Vector4(farJobFrom.x*FarStep,-(farJobFrom.y+FarSide)*FarStep,1/(FarSide*FarStep),1);
            for(int i=0;i<farJob.Length;i++)farJob[i]=null;
            var first=FarKey(farJobFrom);
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)if(farTiles.TryGetValue(first+new Vector2Int(x,y),out var tile))farJob[y*9+x]=tile;
            farBusy=true;farGo.Set();
        }
        static Vector2Int FarKey(Vector2Int step)=>new Vector2Int(Mathf.FloorToInt(step.x/(float)FarCell),Mathf.FloorToInt(step.y/(float)FarCell));
        Valley.Cell farNow;FarTile farMaking;int farRow=-1,farNext=-1;
        // Six rows of ground a frame, then the houses and crowns.
        void FarMeasure(){
            var tile=farMaking;var cell=farNow;
            var from=WorldData.Origin(cell.key);
            for(int y=farRow;y<Mathf.Min(FarCell,farRow+6);y++)for(int x=0;x<FarCell;x++){
                tile.solid[y*FarCell+x]=GroundHeight(from+new Vector2((x+.5f)*FarStep,(y+.5f)*FarStep));
                tile.crown[y*FarCell+x]=-1e5f;
            }
            farRow+=6;
            if(farRow<FarCell+6)return;
            // The list of houses and crowns takes one frame, then three hundred of them a frame.
            if(farNext<0){farBlock.Clear();town.BounceBlockers(data,from,from+Vector2.one*144,farBlock);farNext=0;return;}
            int until=Mathf.Min(farBlock.Count,farNext+300);
            for(;farNext<until;farNext++){
                var b=farBlock[farNext];
                bool leafy=b.density>0;
                float reach=leafy?b.half.x:Mathf.Max(b.half.x,b.half.y)*1.42f;
                int x0=Mathf.Max(0,Mathf.FloorToInt((b.center.x-reach-from.x)/FarStep)),x1=Mathf.Min(FarCell-1,Mathf.FloorToInt((b.center.x+reach-from.x)/FarStep));
                int y0=Mathf.Max(0,Mathf.FloorToInt((b.center.y-reach-from.y)/FarStep)),y1=Mathf.Min(FarCell-1,Mathf.FloorToInt((b.center.y+reach-from.y)/FarStep));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    var p=from+new Vector2((x+.5f)*FarStep,(y+.5f)*FarStep);var d=p-b.center;
                    int i=y*FarCell+x;
                    if(leafy){
                        // Crowns are domes: lower at the rim.
                        float r=d.sqrMagnitude/(b.half.x*b.half.x+2);
                        if(r<=1)tile.crown[i]=Mathf.Max(tile.crown[i],Mathf.Lerp(b.high,b.low,r*.6f));
                    }else{
                        if(b.ring!=null){if(!FarInside(b.ring,p))continue;}
                        else if(Mathf.Abs(d.x*b.cos+d.y*b.sin)>b.half.x||Mathf.Abs(d.y*b.cos-d.x*b.sin)>b.half.y)continue;
                        tile.solid[i]=Mathf.Max(tile.solid[i],b.high);
                    }
                }
            }
            if(farNext<farBlock.Count)return;
            farRow=farNext=-1;tile.seen=farStamp;
            farTiles[cell.key]=tile;
        }
        static bool FarInside(Vector2[] ring,Vector2 p){
            bool inside=false;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                Vector2 a=ring[i],b=ring[j];
                if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }
        // On the worker: put the cells together, then walk to the sun from every point.
        void FarRun(){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var first=FarKey(farJobFrom);
            for(int y=0;y<FarSide;y++)for(int x=0;x<FarSide;x++){
                int gx=farJobFrom.x+x-first.x*FarCell,gy=farJobFrom.y+y-first.y*FarCell;
                var tile=farJob[gy/FarCell*9+gx/FarCell];
                int i=y*FarSide+x;
                if(tile==null){farSolid[i]=farCrown[i]=-1e5f;continue;}
                int j=gy%FarCell*FarCell+gx%FarCell;
                farSolid[i]=tile.solid[j];farCrown[i]=tile.crown[j];
            }
            var away=new float[24];
            float d=1;for(int s=0;s<away.Length;s++){away[s]=d;d+=s<12?1:s<18?2:3;}   // in 4 m steps, out to about 170 m
            for(int y=0;y<FarSide;y++)for(int x=0;x<FarSide;x++){
                float solid=-1e5f,crown=-1e5f;
                for(int s=0;s<away.Length;s++){
                    int u=(int)(x+.5f+farFlat.x*away[s]),v=(int)(y+.5f+farFlat.y*away[s]);
                    if((uint)u>=FarSide||(uint)v>=FarSide)break;
                    int j=v*FarSide+u;float drop=away[s]*FarStep*farRise;
                    float a=farSolid[j]-drop,b=farCrown[j]-drop;
                    if(a>solid)solid=a;if(b>crown)crown=b;
                }
                int at=((FarSide-1-y)*FarSide+x)*2;
                farData[at]=Mathf.FloatToHalf(Mathf.Clamp(solid-farJobBase,-400,400));
                farData[at+1]=Mathf.FloatToHalf(Mathf.Clamp(crown-farJobBase,-400,400));
            }
            farMs=watch.Elapsed.TotalMilliseconds;
        }
    }
}
