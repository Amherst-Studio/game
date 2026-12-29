using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Car10Size=1024,Deform124Tile=128;
        struct Deform124Corner { public Vector3 point,normal; public Vector2 uv; }
        static readonly VertexAttributeDescriptor[] deform124Layout={
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2)
        };

        sealed class Car10Sheet {
            // Tile order lets one scrape upload just the swath it crossed.
            internal NativeArray<Color32> pixels=new NativeArray<Color32>(Car10Size*Car10Size,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            internal NativeArray<ulong> touched=new NativeArray<ulong>(1,Allocator.Persistent);
            internal NativeArray<Vector2> low=new NativeArray<Vector2>(5,Allocator.Persistent),high=new NativeArray<Vector2>(5,Allocator.Persistent);
            internal NativeArray<Vector3> bounds=new NativeArray<Vector3>(2,Allocator.Persistent);
            internal NativeList<Deform124Corner> vertices=new NativeList<Deform124Corner>(8192,Allocator.Persistent);
            internal NativeList<int> indices=new NativeList<int>(32768,Allocator.Persistent);
            internal NativeArray<int> map;
            internal Texture2D tile;
            internal RenderTexture picture;
            internal Material ink;
            internal JobHandle job;
            internal int strokes,capacity,indexCapacity,sentVertices,sentIndices;
            internal bool fresh;
            internal void Wipe(){
                job.Complete();
                strokes=0;touched[0]=0;fresh=false;
                for(int i=0;i<5;i++){low[i]=new Vector2(1e9f,1e9f);high[i]=new Vector2(-1e9f,-1e9f);}
                var previous=RenderTexture.active;
                try {RenderTexture.active=picture;GL.Clear(false,true,Color.clear);}
                finally {RenderTexture.active=previous;}
            }
            internal void Dispose(){
                job.Complete();
                pixels.Dispose();touched.Dispose();low.Dispose();high.Dispose();
                vertices.Dispose();indices.Dispose();map.Dispose();bounds.Dispose();
                picture.Release();
            }
        }
        readonly Car10Sheet[] car10Sheets=new Car10Sheet[2];
        double car10PaintWorst,car10LoadWorst;

        Material Car10Ink(Crash8Shape_ body){
            var sheet=car10Sheets[body.gt?0:1];
            if(sheet!=null)return sheet.ink;
            int largest=1;
            foreach(var part in body.parts)if(part.paint)largest=Mathf.Max(largest,part.copy.vertexCount);
            sheet=car10Sheets[body.gt?0:1]=new Car10Sheet();
            sheet.map=new NativeArray<int>(5*largest,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            sheet.tile=new Texture2D(Deform124Tile,Deform124Tile,TextureFormat.RGBA32,false,false);
            sheet.picture=new RenderTexture(Car10Size,Car10Size,0,sheet.tile.graphicsFormat){
                name="Car10 scrapes",useMipMap=true,autoGenerateMips=false,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            sheet.Wipe();
            sheet.ink=Valley.NewMaterial("LitTransparent");
            sheet.ink.SetTexture("_BaseMap",sheet.picture);sheet.ink.SetColor("_BaseColor",Color.white);
            sheet.ink.SetFloat("_Smoothness",.34f);sheet.ink.SetFloat("_Metallic",.2f);
            return sheet.ink;
        }

        static RectInt Deform124Area(int region){
            if(region<2)return new RectInt(0,300*region,1024,300);
            if(region<4)return new RectInt((region-2)*460,600,460,300);
            return new RectInt(0,900,460,124);
        }
        // Body point to atlas texels of one region.
        static Vector2 Car10Texel(int region,Vector3 p){
            var r=Deform124Area(region);
            float u,v;
            if(region<2){u=(p.z+2.6f)/5.2f;v=p.y/1.5f;}
            else if(region<4){u=(p.x+1.15f)/2.3f;v=p.y/1.5f;}
            else {u=(p.x+1.15f)/2.3f;v=(p.z+.2f)/2.8f;}
            return new Vector2(r.x+math.saturate(u)*(r.width-1),r.y+math.saturate(v)*(r.height-1));
        }

        [BurstCompile]
        struct Deform124Ink : IJob {
            public NativeArray<Color32> pixels;
            public NativeArray<ulong> touched;
            public NativeArray<Vector2> low,high;
            public Crash8Blow blow;
            public int seed,hits;
            public bool wipe;
            ulong tiles;

            float Car10Random(){
                unchecked{uint x=(uint)(++seed)*2654435761u;x^=x>>13;x*=1274126177u;x^=x>>16;return (x&0xffffff)/16777216f;}
            }
            void Car10Dot(int region,int x,int y,Color32 c){
                var r=Deform124Area(region);
                // A clear rim keeps one region out of the next, mip levels included.
                if(x<r.x+3||y<r.y+3||x>=r.xMax-3||y>=r.yMax-3)return;
                int tile=y/Deform124Tile*8+x/Deform124Tile;
                int at=(tile*Deform124Tile+y%Deform124Tile)*Deform124Tile+x%Deform124Tile;
                if(c.a<=pixels[at].a)return;
                pixels[at]=c;tiles|=1UL<<tile;
            }
            // One tapering stroke 'length' metres long from a body point, 'wide' texels thick.
            void Car10Stroke(int region,Vector3 from,Vector3 along,float length,float wide,Color32 ink){
                var a=Car10Texel(region,from);var b=Car10Texel(region,from+along*length);
                int steps=(int)math.ceil((b-a).magnitude)+1;
                if(steps<3)return;
                var across=new Vector2(-(b.y-a.y),b.x-a.x).normalized;
                float wander=Car10Random()*6.3f;
                for(int i=0;i<=steps;i++){
                    float t=i/(float)steps;
                    var p=Vector2.Lerp(a,b,t)+across*(math.sin(wander+t*5)*.45f);
                    // Thin and faint at both ends, broken here and there.
                    float body=math.saturate(math.sin(t*math.PI)*2.4f+.12f)*(.88f+.12f*math.sin(wander*3+t*9));
                    float half=wide*.5f*body;
                    int reach=(int)math.ceil(half+.5f);
                    for(int k=-reach;k<=reach;k++){
                        var q=p+across*k;
                        float cover=math.saturate(half+.5f-math.abs(k))*body;
                        if(cover<=0)continue;
                        var c=ink;c.a=(byte)(ink.a*cover);
                        int x=(int)math.round(q.x),y=(int)math.round(q.y);
                        Car10Dot(region,x,y,c);
                        if(math.abs(across.x)>.3f)Car10Dot(region,x+1,y,c);
                    }
                }
            }
            // A soft oval, long in the direction of the slide.
            void Car10Haze(int region,Vector3 centre,Vector3 along,float half,float tall,Color32 ink){
                var c=Car10Texel(region,centre);var e=Car10Texel(region,centre+along*half)-c;
                float length=e.magnitude;
                if(length<2)return;
                var d=e/length;var n=new Vector2(-d.y,d.x);
                float thick=math.max(2,tall*180);
                int reach=(int)math.ceil(math.max(length,thick));
                for(int y=-reach;y<=reach;y++)for(int x=-reach;x<=reach;x++){
                    float u=(x*d.x+y*d.y)/length,v=(x*n.x+y*n.y)/thick;
                    float r=u*u+v*v;
                    if(r>=1)continue;
                    int px=(int)math.round(c.x)+x,py=(int)math.round(c.y)+y;
                    // Streaks in the haze run with the slide.
                    float streak=.77f+.16f*math.sin(v*thick*2.1f+u*.6f)+.07f*math.sin(u*length*.28f+v*thick*5);
                    var q=ink;q.a=(byte)(ink.a*math.saturate((1-r)*1.6f)*streak);
                    Car10Dot(region,px,py,q);
                }
            }
            void Car10Bounds(int region,Vector3 centre,float reach,float tall){
                var a=Car10Texel(region,centre-new Vector3(reach,tall,reach));
                var b=Car10Texel(region,centre+new Vector3(reach,tall,reach));
                low[region]=Vector2.Min(low[region],a);high[region]=Vector2.Max(high[region],b);
            }
            // Worker thread. One hit or one stretch of scraping.
            public void Execute(){
                if(wipe)for(int i=0;i<pixels.Length;i++)pixels[i]=default;
                var c=blow.centre;var n=blow.inward;
                float strength=blow.scrape?.6f:math.saturate((blow.dv-2)/9);
                if(strength<=.02f)return;
                int region=blow.scrape?(math.abs(c.x)>.6f?(c.x>0?0:1):c.z>0?2:3)
                    :math.abs(n.x)>math.abs(n.z)?(n.x<0?0:1):n.z<0?2:3;
                // Scratches follow the slide along the panel; a square hit drags them sideways and a little down.
                var along=blow.slide;
                if(region<2)along.x=0;else along.z=0;
                if(along.sqrMagnitude<1e-6f)along=region<2?new Vector3(0,-.08f,1):new Vector3(1,-.18f,0);
                along.Normalize();
                if(region<2){along.y=math.clamp(along.y,-.25f,.25f);along.Normalize();}
                float reach=blow.scrape?.34f:.22f+.4f*strength,tall=blow.scrape?.1f:.1f+.16f*strength;
                // Gouges keep their own heights along the panel, so one rub draws long lines and not dashes.
                var line=c;line.y=math.round(c.y*25)/25;
                var side=region<2?Vector3.forward:Vector3.right;
                Car10Haze(region,line,along,reach*1.5f,tall*.8f,new Color32(196,190,190,(byte)(35+40*strength)));
                for(int i=0;i<2;i++){
                    var at=line+side*((Car10Random()-.5f)*reach*1.6f)+Vector3.up*((Car10Random()-.9f)*tall*1.4f);
                    Car10Haze(region,at,along,.12f+.22f*Car10Random(),.014f+.022f*Car10Random(),new Color32(62,52,40,(byte)(70+60*Car10Random())));
                }
                int tracks=blow.scrape?9:(int)(9+16*strength);
                for(int k=0;k<tracks;k++){
                    uint mix=unchecked((uint)(k*73+region*19+hits*7+1)*2654435761u);
                    float one=(mix>>8&1023)/1023f,two=(mix>>18&1023)/1023f;
                    if(blow.scrape&&Car10Random()<.3f)continue;
                    // Bunched towards the line of contact.
                    float h=(one+two-1)*tall;
                    var at=line+Vector3.up*h-along*(reach*(.5f+.5f*Car10Random()))+side*((Car10Random()-.5f)*reach*.5f);
                    float length=blow.scrape?.3f+.3f*Car10Random():.14f+.5f*one*Car10Random();
                    float fine=two<.75f?1:2.2f;
                    byte tone=(byte)(168+50*one);
                    Car10Stroke(region,at,along,length,1.1f*fine+.5f,new Color32(tone,(byte)(tone-6),(byte)(tone-6),(byte)(135+105*two)));
                    // The lower lip of a gouge is in shadow: it is what makes the line read as cut in.
                    if(two>.35f)Car10Stroke(region,at-Vector3.up*.009f,along,length*.85f,1.3f,new Color32(34,14,14,(byte)(110+80*one)));
                    // Primer in the deeper ones, bare metal only in the middle of the worst.
                    if(math.abs(h)<tall*.45f&&fine>1){
                        Car10Stroke(region,at+along*length*.15f,along,length*.7f,2.6f+2*strength,new Color32(128,124,116,205));
                        if(strength>.45f&&one>.4f)Car10Stroke(region,at+along*length*.3f,along,length*.4f,1.5f,new Color32(170,176,186,240));
                    }
                }
                Car10Bounds(region,c,reach+.45f,tall+.1f);
                // A hard hit on the nose reaches over the edge of the bonnet.
                if(!blow.scrape&&region==2&&blow.dv>9){
                    for(int i=0;i<14;i++){
                        var at=new Vector3(c.x+(Car10Random()-.5f)*reach*2,c.y,c.z-Car10Random()*.35f);
                        byte tone=(byte)(190+40*Car10Random());
                        Car10Stroke(4,at,new Vector3((Car10Random()-.5f)*.5f,0,-1).normalized,.06f+.22f*Car10Random(),1.2f,new Color32(tone,tone,tone,(byte)(80+90*Car10Random())));
                    }
                    Car10Bounds(4,c,reach+.45f,.1f);
                }
                touched[0]=tiles;
            }
        }

        // Keep the atlas on the original paint while the overlay rides the bent sheet.
        [BurstCompile]
        struct Deform124Coat : IJob {
            [ReadOnly] public NativeArray<Vector3> rest,flat,work,normals;
            [ReadOnly] public NativeArray<int> tri;
            [ReadOnly] public NativeArray<Vector2> low,high;
            public NativeList<Deform124Corner> vertices;
            public NativeList<int> indices;
            public NativeArray<int> map;
            public NativeArray<Vector3> bounds;
            public Matrix4x4 toBody;
            public void Execute(){
                for(int i=0;i<5*rest.Length;i++)map[i]=-1;
                var minimum=bounds[0];var maximum=bounds[1];
                for(int t=0;t<tri.Length;t+=3){
                    var pa=toBody.MultiplyPoint3x4(rest[tri[t]]);
                    var pb=toBody.MultiplyPoint3x4(rest[tri[t+1]]);
                    var pc=toBody.MultiplyPoint3x4(rest[tri[t+2]]);
                    var face=toBody.MultiplyVector(flat[tri[t]]+flat[tri[t+1]]+flat[tri[t+2]]);
                    var mid=(pa+pb+pc)/3;
                    float x=math.abs(face.x),y=math.abs(face.y),z=math.abs(face.z);
                    int region;
                    if(x>=y&&x>=z){if(face.x*mid.x<0)continue;region=mid.x>0?0:1;}
                    else if(z>=y){if(face.z*mid.z<0)continue;region=mid.z>0?2:3;}
                    else {if(face.y<0)continue;region=4;}
                    if(high[region].x<low[region].x)continue;
                    Vector2 a=Car10Texel(region,pa),b=Car10Texel(region,pb),c=Car10Texel(region,pc);
                    var lo=Vector2.Min(a,Vector2.Min(b,c));var hi=Vector2.Max(a,Vector2.Max(b,c));
                    if(hi.x<low[region].x||hi.y<low[region].y||lo.x>high[region].x||lo.y>high[region].y)continue;
                    for(int k=0;k<3;k++){
                        int i=tri[t+k],key=i*5+region;
                        int j=map[key];
                        if(j<0){
                            map[key]=j=vertices.Length;
                            var normal=toBody.MultiplyVector(normals[i]).normalized;
                            var p=toBody.MultiplyPoint3x4(work[i])+normal*.004f;
                            minimum=Vector3.Min(minimum,p);maximum=Vector3.Max(maximum,p);
                            vertices.Add(new Deform124Corner{point=p,normal=normal,uv=(k==0?a:k==1?b:c)/Car10Size});
                        }
                        indices.Add(j);
                    }
                }
                bounds[0]=minimum;bounds[1]=maximum;
            }
        }

        void Car10Mark(Crash8Shape_ body,Crash8Blow blow){
            var s=car10Sheets[body.gt?0:1];
            if(s==null)return;
            long start=Stopwatch.GetTimestamp();
            float strength=blow.scrape?.6f:Mathf.Clamp01((blow.dv-2)/9);
            bool add=s.strokes<=900&&strength>.02f;
            if(!add&&s.strokes==0)return;
            s.vertices.Clear();s.indices.Clear();
            s.sentVertices=s.sentIndices=0;
            s.bounds[0]=Vector3.one*1e9f;s.bounds[1]=-s.bounds[0];
            if(add){
                s.job=new Deform124Ink{pixels=s.pixels,touched=s.touched,low=s.low,high=s.high,
                    hits=body.hits,seed=s.strokes,blow=blow,wipe=s.strokes==0}.Schedule();
                s.strokes+=blow.scrape?9:(int)(9+16*strength);
            }
            foreach(var part in body.parts){
                if(!part.paint)continue;
                s.job=new Deform124Coat{
                    rest=part.rest,flat=part.flat,work=part.work,normals=part.normals,tri=part.skin.Shown126,
                    toBody=part.toBody,vertices=s.vertices,indices=s.indices,map=s.map,bounds=s.bounds,low=s.low,high=s.high
                }.Schedule(s.job);
            }
            s.fresh=true;
            car10PaintWorst=Math.Max(car10PaintWorst,(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency);
        }

        bool Deform124Painting(Crash8Shape_ body){
            var s=car10Sheets[body.gt?0:1];
            return s!=null&&s.fresh&&!s.job.IsCompleted;
        }
        // Give the atlas and geometry separate turns so a large scrape can't stall the upload queue.
        bool Car10Upload(Crash8Shape_ body,bool flush=false){
            var s=car10Sheets[body.gt?0:1];
            if(s==null||!s.fresh)return false;
            if(!flush&&!s.job.IsCompleted)return true;
            long start=Stopwatch.GetTimestamp();
            s.job.Complete();
            ulong bits=s.touched[0];
            if(bits!=0){
                for(int i=0,sent=0;i<64&&sent<4;i++){
                    if((bits&(1UL<<i))==0)continue;
                    s.tile.SetPixelData(s.pixels,0,i*Deform124Tile*Deform124Tile);
                    s.tile.Apply(false,false);
                    Graphics.CopyTexture(s.tile,0,0,0,0,Deform124Tile,Deform124Tile,s.picture,0,0,
                        i%8*Deform124Tile,i/8*Deform124Tile);
                    bits&=~(1UL<<i);sent++;
                    if(Stopwatch.GetTimestamp()-start>Stopwatch.Frequency*.00025)break;
                }
                s.touched[0]=bits;
                if(bits==0)s.picture.GenerateMips();
            }else{
                var layer=body.scratch;
                layer.dirty=false;
                int n=s.vertices.Length,m=s.indices.Length;
                if(m>0){
                    var mesh=layer.mesh;
                    const int batch=8192;
                    if((n>batch||m>batch*6)&&layer.go.activeSelf)layer.go.SetActive(false);
                    if(n>s.capacity)mesh.SetVertexBufferParams(s.capacity=Mathf.NextPowerOfTwo(n),deform124Layout);
                    if(m>s.indexCapacity)mesh.SetIndexBufferParams(s.indexCapacity=Mathf.NextPowerOfTwo(m),IndexFormat.UInt32);
                    const MeshUpdateFlags quiet=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                    int vertices=Mathf.Min(batch,n-s.sentVertices),indices=Mathf.Min(batch*6,m-s.sentIndices);
                    if(vertices>0)mesh.SetVertexBufferData(s.vertices.AsArray(),s.sentVertices,s.sentVertices,vertices,0,quiet);
                    if(indices>0)mesh.SetIndexBufferData(s.indices.AsArray(),s.sentIndices,s.sentIndices,indices,quiet);
                    s.sentVertices+=vertices;s.sentIndices+=indices;
                    if(s.sentVertices==n&&s.sentIndices==m){
                        var box=new Bounds();
                        box.SetMinMax(s.bounds[0],s.bounds[1]);
                        mesh.subMeshCount=1;
                        mesh.SetSubMesh(0,new SubMeshDescriptor(0,m){bounds=box,vertexCount=n},quiet);
                        mesh.bounds=box;
                    }
                }
                s.fresh=s.sentVertices<n||s.sentIndices<m;
                if(!s.fresh&&layer.go.activeSelf!=(m>0))layer.go.SetActive(m>0);
            }
            car10LoadWorst=Math.Max(car10LoadWorst,(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency);
            return true;
        }
        void Car10Clear(Crash8Shape_ body){
            var s=car10Sheets[body.gt?0:1];
            if(s==null||s.strokes==0&&!s.fresh)return;
            s.Wipe();
            body.scratch.go.SetActive(false);
            body.scratch.dirty=false;
        }
        void Car10Dispose(){
            foreach(var s in car10Sheets)if(s!=null){
                s.Dispose();Destroy(s.ink);Destroy(s.picture);Destroy(s.tile);
            }
            Array.Clear(car10Sheets,0,2);
        }
    }
}
