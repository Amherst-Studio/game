using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
#if AMHERST_TESTS
    public sealed partial class Homecoming {
        internal bool Wayside126Control=>ready&&!preparingPlace31&&!coop16ServerOn&&!active72&&!openingOn&&
            !Intro30Covers&&!Switch30Mask&&!World16Frozen&&(page==0||Coop16Runs);
    }
#endif
    public sealed partial class Neighborhood {
        // Keep one compact directory and shared model kit. Build transforms
        // only for requested blocks, on the same worker as their terrain.
        readonly Dictionary<Vector2Int,(int start,int posts,int wires)> waysideIndex=new();
        byte[] waysideData;
        int firstPole;
        Material streetLens;
        internal readonly struct WaysidePart {
            public readonly Matrix4x4 pose;
            public readonly int kind;
            public WaysidePart(int slot,Matrix4x4 m){kind=slot;pose=m;}
        }
        // Map and building reads have finished. Only the fixture meshes need model slots.
        byte[][] Wayside126Read(){
            var file=Resources.Load<TextAsset>("Wayside");
            var fixtures=new byte[10][];
            try{
                using var r=new BinaryReader(new MemoryStream(file.bytes));
                if(r.ReadUInt32()!=0x31594157||r.ReadInt32()!=10)throw new InvalidDataException("Expected WAY1");
                for(int i=0;i<fixtures.Length;i++){
                    int n=r.ReadInt32();
                    if(n<=0||n%72!=0||n>200000)throw new InvalidDataException("Invalid fixture geometry");
                    fixtures[i]=r.ReadBytes(n);
                    if(fixtures[i].Length!=n)throw new EndOfStreamException("Incomplete fixture geometry");
                }
                int size=r.ReadInt32();
                waysideData=r.ReadBytes(checked((int)(r.BaseStream.Length-r.BaseStream.Position)));
                int at=0;
                if(size<0||size>waysideData.Length/8)throw new InvalidDataException("Invalid roadside directory");
                for(int i=0;i<size;i++){
                    if(at>waysideData.Length-8)throw new InvalidDataException("Incomplete roadside cell");
                    var cell=new Vector2Int(BitConverter.ToInt16(waysideData,at),BitConverter.ToInt16(waysideData,at+2));
                    int n=BitConverter.ToUInt16(waysideData,at+4),w=BitConverter.ToUInt16(waysideData,at+6);
                    int length=8+n*16+w*24;
                    if(length>waysideData.Length-at)throw new InvalidDataException("Incomplete roadside records");
                    waysideIndex.Add(cell,(at+8,n,w));at+=length;
                }
                if(at!=waysideData.Length)throw new InvalidDataException("Incomplete roadside records");
            }finally{Resources.UnloadAsset(file);}
            Street20Begin();
#if AMHERST_TESTS
            if(Valley.Testing){
                wayside126Start=Time.realtimeSinceStartupAsDouble;
                foreach(var fixture in fixtures)wayside126Bytes+=fixture.Length;
            }
#endif
            return fixtures;
        }
        void LoadWayside(byte[][] fixtures){
            firstPole=models.Count;
            foreach(var fixture in fixtures)models.Add(ToMesh(fixture));
            streetLens=Valley.NewMaterial("LitEmissive");
            streetLens.SetTexture("_BaseMap",Texture2D.whiteTexture);
            streetLens.SetFloat("_Metallic",.03f);streetLens.SetFloat("_Smoothness",.46f);
            streetLens.SetColor("_BaseColor",new Color(.66f,.625f,.526f));
            streetLens.SetTexture("_EmissionMap",Texture2D.whiteTexture);
        }
#if AMHERST_TESTS
        double wayside126Start;
        int wayside126Bytes;
        System.Collections.IEnumerator Wayside126Probe(){
            // Observe the existing barrier from the last town slice, without holding up publication.
            double end=Time.realtimeSinceStartupAsDouble;
            bool pending=street20Plan!=null&&!street20Plan.IsCompleted;
            while(street20Plan!=null&&!street20Plan.IsCompleted)yield return null;
            double wait=pending?Time.realtimeSinceStartupAsDouble-end:0;
            Debug.Log(FormattableString.Invariant($"AMHERST wayside126 start={wayside126Start*1000:F1}ms overlapWindow={(end-wayside126Start)*1000:F1}ms exposedWait={wait*1000:F1}ms peakFixtureBytes={wayside126Bytes} firstPole={firstPole} models={models.Count}"));
            var game=GetComponent<Homecoming>();
            if(!game||Valley.Headless)yield break;
            while(!game.Wayside126Control)yield return null;
            Debug.Log(FormattableString.Invariant($"AMHERST wayside126 firstControl={Time.realtimeSinceStartupAsDouble*1000:F1}ms"));
            if(!Valley.Has("-pieces33Probe"))yield break;
            yield return null;
            int posts=0,wires=0;
            uint order=2166136261;
            void Mix(int value)=>order=unchecked((order^(uint)value)*16777619);
            foreach(var pair in waysideIndex){
                var page=pair.Value;
                posts+=page.posts;wires+=page.wires;
                Mix(pair.Key.x);Mix(pair.Key.y);Mix(page.start);Mix(page.posts);Mix(page.wires);
            }
            for(int i=0;i<waysideData.Length;i++){
                Mix(waysideData[i]);
                if((i&65535)==65535)yield return null;
            }
            Debug.Log($"AMHERST wayside126 cells={waysideIndex.Count} posts={posts} wires={wires} ordered={order:X8}");
        }
#endif
        // Extra cobra heads: a plain wooden pole on a residential street gets the arm and lamp the other poles
        // already have, unless one is within 45 m. Houses must stand near, so none go in woods or fields.
        void AddStreetLamps(){
            if(fabric==null)return;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            // Looked up by square: with power lines on most streets, comparing each pole with all of them takes seconds.
            var lit=new Dictionary<Vector2Int,List<Vector2>>();
            var homesAt=new Dictionary<Vector2Int,List<Vector2>>();
            foreach(var b in fabric.buildings){
                var centre=new Vector2((b.lo.x+b.hi.x)*.5f,(b.lo.y+b.hi.y)*.5f);
                WaysidePut(homesAt,WaysideSquare(centre,60),centre);
            }
            var plain=new List<(int at,Vector2 p)>();
            foreach(var page in waysideIndex.Values)for(int k=0;k<page.posts;k++){
                int at=page.start+k*16;
                var p=new Vector2(BitConverter.ToSingle(waysideData,at),BitConverter.ToSingle(waysideData,at+4));
                if((waysideData[at+12]&3)!=0)WaysidePut(lit,WaysideSquare(p,45),p);else plain.Add((at,p));
            }
            // A fixed order: the same poles every run.
            plain.Sort((a,b)=>a.p.x!=b.p.x?a.p.x.CompareTo(b.p.x):a.p.y.CompareTo(b.p.y));
            int added=0;
            foreach(var pole in plain){
                var p=pole.p;
                bool near=false;
                var square=WaysideSquare(p,45);
                for(int x=-1;x<=1&&!near;x++)for(int y=-1;y<=1&&!near;y++)
                    if(lit.TryGetValue(square+new Vector2Int(x,y),out var lamps))foreach(var other in lamps)if((other-p).sqrMagnitude<45*45){near=true;break;}
                if(near)continue;
                int homes=0;
                square=WaysideSquare(p,60);
                for(int x=-1;x<=1&&homes<4;x++)for(int y=-1;y<=1&&homes<4;y++)
                    if(homesAt.TryGetValue(square+new Vector2Int(x,y),out var houses))foreach(var house in houses)if((house-p).sqrMagnitude<60*60&&++homes>=4)break;
                if(homes<4)continue;
                if(!RoadSide(p,out var road))continue;
                // The arm reaches along the pole's own +x: turn it to the road side.
                float yaw=BitConverter.ToSingle(waysideData,pole.at+8)*Mathf.Rad2Deg;
                var arm=Quaternion.Euler(0,yaw,0)*Vector3.right;
                if(arm.x*(road.x-p.x)-arm.z*(road.y-p.y)<0){
                    var turned=BitConverter.GetBytes((yaw+180)*Mathf.Deg2Rad);
                    Array.Copy(turned,0,waysideData,pole.at+8,4);
                }
                waysideData[pole.at+12]|=2;
                WaysidePut(lit,WaysideSquare(p,45),p);added++;
            }
            Debug.Log($"AMHERST night homes: street lamps added to {added} of {plain.Count} plain poles, {watch.Elapsed.TotalMilliseconds:F0} ms");
        }
        static Vector2Int WaysideSquare(Vector2 p,float size)=>new Vector2Int(Mathf.FloorToInt(p.x/size),Mathf.FloorToInt(p.y/size));
        static void WaysidePut<T>(Dictionary<Vector2Int,List<T>> map,Vector2Int key,T value){
            if(!map.TryGetValue(key,out var list))map[key]=list=new List<T>(4);
            list.Add(value);
        }
        // Every road segment, listed in each 64 m square that it comes within 14 m of. Built once, on first use.
        Dictionary<Vector2Int,List<(Vector2 a,Vector2 b)>> waysideRoads;
        // The nearest point of any road within 14 m of a map point.
        bool RoadSide(Vector2 p,out Vector2 on){
            if(waysideRoads==null){
                waysideRoads=new Dictionary<Vector2Int,List<(Vector2,Vector2)>>(8192);
                foreach(var road in Data.roads){
                    var line=road.points;
                    for(int i=1;i<line.Length;i++){
                        Vector2 a=line[i-1],b=line[i];
                        var lo=WaysideSquare(Vector2.Min(a,b)-Vector2.one*14,64);var hi=WaysideSquare(Vector2.Max(a,b)+Vector2.one*14,64);
                        for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)WaysidePut(waysideRoads,new Vector2Int(x,y),(a,b));
                    }
                }
            }
            float best=14*14;on=p;
            if(waysideRoads.TryGetValue(WaysideSquare(p,64),out var segments))foreach(var (a,b) in segments){
                var ab=b-a;
                var at=a+ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(ab.sqrMagnitude,.001f));
                if((at-p).sqrMagnitude<best){best=(at-p).sqrMagnitude;on=at;}
            }
            return best<14*14;
        }
        void LampSky(bool day){
            // The lens has no probe or shadow refresh. Surroundings still use
            // the sun, sky, weather and reflected environment.
            LitGlow.Set(streetLens,day?Color.black:new Color(4400,2980,1570));
        }
        static Vector3 Connection(Vector3 p,Vector3 across,int i)=>
            p+across*(i==3?0:(i-1)*.911f)+Vector3.up*(i==3?6.572f:10.045f);
        WaysidePart[] ProjectWayside(Vector2Int key){
            if(!waysideIndex.TryGetValue(key,out var page))return null;
            int at=page.start,n=page.posts+page.wires*4;
            for(int k=0;k<page.posts;k++){
                int flags=waysideData[at+k*16+12];
                if((flags&3)!=0)n++;
                if((flags&4)!=0)n++;
            }
            var output=new WaysidePart[n];
            int count=0;
            float F(int pos)=>BitConverter.ToSingle(waysideData,pos);
            for(int j=0;j<page.posts;j++,at+=16){
                var p=Data.World(new Vector2(F(at),F(at+4)));
                var q=Quaternion.Euler(0,F(at+8)*Mathf.Rad2Deg,0);
                var m=Matrix4x4.TRS(p,q,Vector3.one);
                int flags=waysideData[at+12],model=flags&3;
                output[count++]=new WaysidePart(model,m);
                if((flags&4)!=0)output[count++]=new WaysidePart(6,m);
                if(model!=0){
                    var lens=p+q*new Vector3(model==1?2.31f:2.08f,(model==1?7.523f:7.21f)+.369f,0);
                    output[count++]=new WaysidePart(7,Matrix4x4.TRS(lens,q,Vector3.one));
                }
            }
            for(int j=0;j<page.wires;j++,at+=24){
                var p=Data.World(new Vector2(F(at),F(at+4)));
                var q=Data.World(new Vector2(F(at+12),F(at+16)));
                var a=new Vector3(Mathf.Cos(F(at+8)),0,-Mathf.Sin(F(at+8)));
                var b=new Vector3(Mathf.Cos(F(at+20)),0,-Mathf.Sin(F(at+20)));
                for(int k=0;k<4;k++){
                    var u=Connection(p,a,k);
                    var d=Connection(q,b,k)-u;
                    var axis=new Vector3(-d.z,0,d.x);
                    var length=axis.magnitude;
                    if(length<10||length>69)throw new InvalidDataException("Invalid roadside span "+key);
                    // Shear accounts for the different heights at the ends.
                    // The x component of each shared wire runs from 0 to 1.
                    var m=Matrix4x4.identity;
                    m.SetColumn(0,d);m.SetColumn(1,Vector3.up*(length/40));
                    m.SetColumn(2,axis/length);m.SetColumn(3,new Vector4(u.x,u.y,u.z,1));
                    output[count++]=new WaysidePart(k==3?9:8,m);
                }
            }
            return output;
        }
        void PlaceWayside(Block b){
            TrimRightOfWay(b);
            StandSignals18(b);
            Posts30Stand(b);
            var parts=b.tile.roadside;
            if(parts==null)return;
            if(Solid18.New)b.wayside18=StandWayside18(b,parts);
            foreach(ref readonly var part in parts.AsSpan()){
                if(part.kind>2)continue;
                var p=new Vector2(part.pose.m03,-part.pose.m23);
                float radius=part.kind==2?.2825f:.177f;
                b.tile.houses.Add(new WorldData.Footprint{center=p,half=Vector2.one*radius,cos=1,sin=0,poly=Array.Empty<Vector2>()});
            }
        }
        // Poles, lamps and wires as ordinary renderers (issue 118), under the block's root so that they go with it.
        Solid18.Part StandWayside18(Block b,WaysidePart[] parts)=>
            Solid18.Load(b.root.transform,"Roadside",parts.Length,(home,i)=>{
                ref readonly var part=ref parts[i];
                int k=part.kind;
                var shadows=k>=7?ShadowCastingMode.Off:ShadowCastingMode.On;
                var near=Solid18.Stand(home,"Roadside "+k,models[firstPole+k],k==7?streetLens:walls,part.pose,shadows);
                if(k<3){
                    // The simpler pole beyond 153 m.
                    var far=Solid18.Stand(near.transform,"Far",models[firstPole+k+3],walls,part.pose,shadows);
                    Solid18.Reach(near.gameObject,Vector3.zero,153,near,float.PositiveInfinity,far);
                }
                return near.gameObject;
            });
    }
}
