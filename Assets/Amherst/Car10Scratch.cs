using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Crash paint damage as a picture laid over the dented panels: scuffed clear coat,
    // long scratches along the slide, primer and bare metal low in the deepest ones, road dirt.
    // The picture is painted in body space (two sides, nose, tail, top) as hits happen.
    // -noscrapes brings the old cut-out flecks back.
    public sealed partial class Homecoming
    {
        const int Car10Size=1024;
        // Regions of the atlas: right, left, front, rear, top. Origin, size in texels, texels a metre.
        static readonly RectInt[] Car10Area={new RectInt(0,0,1024,300),new RectInt(0,300,1024,300),
            new RectInt(0,600,460,300),new RectInt(460,600,460,300),new RectInt(0,900,460,124)};
        sealed class Car10Sheet {
            public readonly Color32[] pixels=new Color32[Car10Size*Car10Size];
            // What has been painted, per region, so that only those triangles are laid again.
            public readonly Vector2[] low=new Vector2[5],high=new Vector2[5];
            public readonly Dictionary<int,int> map=new Dictionary<int,int>(4096);
            public Texture2D picture;public Material ink;
            public bool fresh;public int seed,strokes;
            public void Wipe(){
                Array.Clear(pixels,0,pixels.Length);seed=strokes=0;fresh=true;
                for(int i=0;i<5;i++){low[i]=new Vector2(1e9f,1e9f);high[i]=new Vector2(-1e9f,-1e9f);}
            }
        }
        readonly Car10Sheet[] car10Sheets=new Car10Sheet[2];
        bool car10Scrapes;
        double car10PaintWorst,car10LoadWorst;

        void Car10Ink(Crash8Shape_ body){
            car10Scrapes=!Valley.Off("scrapes");
            if(!car10Scrapes)return;
            var sheet=car10Sheets[body.gt?0:1];
            if(sheet==null){
                sheet=car10Sheets[body.gt?0:1]=new Car10Sheet();sheet.Wipe();
                sheet.picture=new Texture2D(Car10Size,Car10Size,TextureFormat.RGBA32,true,false){name="Car10 scrapes",
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
                sheet.picture.SetPixels32(sheet.pixels);sheet.picture.Apply(true,false);sheet.fresh=false;
                sheet.ink=Valley.NewMaterial("LitTransparent");
                sheet.ink.SetTexture("_BaseColorMap",sheet.picture);sheet.ink.SetColor("_BaseColor",Color.white);
                sheet.ink.SetFloat("_Smoothness",.34f);sheet.ink.SetFloat("_Metallic",.2f);
            }
            body.scratch.go.GetComponent<MeshRenderer>().sharedMaterial=sheet.ink;
        }
        static float Car10Random(Car10Sheet s){
            unchecked{uint x=(uint)(++s.seed)*2654435761u;x^=x>>13;x*=1274126177u;x^=x>>16;return (x&0xffffff)/16777216f;}
        }
        // Body point to atlas texels of one region.
        static Vector2 Car10Texel(int region,Vector3 p){
            var r=Car10Area[region];
            float u,v;
            if(region<2){u=(p.z+2.6f)/5.2f;v=p.y/1.5f;}
            else if(region<4){u=(p.x+1.15f)/2.3f;v=p.y/1.5f;}
            else {u=(p.x+1.15f)/2.3f;v=(p.z+.2f)/2.8f;}
            return new Vector2(r.x+Mathf.Clamp01(u)*(r.width-1),r.y+Mathf.Clamp01(v)*(r.height-1));
        }
        static void Car10Dot(Car10Sheet s,int region,int x,int y,Color32 c){
            var r=Car10Area[region];
            // A clear rim keeps one region out of the next, mip levels included.
            if(x<r.x+3||y<r.y+3||x>=r.xMax-3||y>=r.yMax-3)return;
            int at=y*Car10Size+x;
            if(c.a>s.pixels[at].a)s.pixels[at]=c;
        }
        // One tapering stroke 'length' metres long from a body point, 'wide' texels thick.
        static void Car10Stroke(Car10Sheet s,int region,Vector3 from,Vector3 along,float length,float wide,Color32 ink){
            var a=Car10Texel(region,from);var b=Car10Texel(region,from+along*length);
            int steps=Mathf.CeilToInt((b-a).magnitude)+1;
            if(steps<3)return;
            var across=new Vector2(-(b.y-a.y),b.x-a.x).normalized;
            float wander=Car10Random(s)*6.3f;
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps;
                var p=Vector2.Lerp(a,b,t)+across*(Mathf.Sin(wander+t*5)*.45f);
                // Thin and faint at both ends, broken here and there.
                float body=Mathf.Clamp01(Mathf.Sin(t*Mathf.PI)*2.4f+.12f)*(.88f+.12f*Mathf.Sin(wander*3+t*9));
                float half=wide*.5f*body;
                int reach=Mathf.CeilToInt(half+.5f);
                for(int k=-reach;k<=reach;k++){
                    var q=p+across*k;
                    float cover=Mathf.Clamp01(half+.5f-Mathf.Abs(k))*body;
                    if(cover<=0)continue;
                    var c=ink;c.a=(byte)(ink.a*cover);
                    int x=Mathf.RoundToInt(q.x),y=Mathf.RoundToInt(q.y);
                    Car10Dot(s,region,x,y,c);
                    if(Mathf.Abs(across.x)>.3f)Car10Dot(s,region,x+1,y,c);
                }
            }
        }
        // A soft oval, long in the direction of the slide.
        static void Car10Haze(Car10Sheet s,int region,Vector3 centre,Vector3 along,float half,float tall,Color32 ink){
            var c=Car10Texel(region,centre);var e=Car10Texel(region,centre+along*half)-c;
            float length=e.magnitude;
            if(length<2)return;
            var d=e/length;var n=new Vector2(-d.y,d.x);
            float thick=Mathf.Max(2,tall*180);
            int reach=Mathf.CeilToInt(Mathf.Max(length,thick));
            for(int y=-reach;y<=reach;y++)for(int x=-reach;x<=reach;x++){
                float u=(x*d.x+y*d.y)/length,v=(x*n.x+y*n.y)/thick;
                float r=u*u+v*v;
                if(r>=1)continue;
                int px=Mathf.RoundToInt(c.x)+x,py=Mathf.RoundToInt(c.y)+y;
                // Streaks in the haze run with the slide.
                float streak=.55f+.45f*Mathf.PerlinNoise(u*length*.03f+7,v*thick*.45f+13);
                var q=ink;q.a=(byte)(ink.a*Mathf.Clamp01((1-r)*1.6f)*streak);
                Car10Dot(s,region,px,py,q);
            }
        }
        void Car10Bounds(Car10Sheet s,int region,Vector3 centre,float reach,float tall){
            var a=Car10Texel(region,centre-new Vector3(reach,tall,reach));
            var b=Car10Texel(region,centre+new Vector3(reach,tall,reach));
            s.low[region]=Vector2.Min(s.low[region],a);s.high[region]=Vector2.Max(s.high[region],b);
        }
        // Worker thread. One hit or one stretch of scraping.
        void Car10Mark(Crash8Shape_ body,Crash8Blow blow){
            if(!car10Scrapes)return;
            var s=car10Sheets[body.gt?0:1];
            if(s==null)return;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var c=blow.centre;var n=blow.inward;
            float strength=blow.scrape?.6f:Mathf.Clamp01((blow.dv-2)/9);
            if(strength<=.02f)return;
            int region=blow.scrape?(Mathf.Abs(c.x)>.6f?(c.x>0?0:1):c.z>0?2:3)
                :Mathf.Abs(n.x)>Mathf.Abs(n.z)?(n.x<0?0:1):n.z<0?2:3;
            // Scratches follow the slide along the panel; a square hit drags them sideways and a little down.
            var along=blow.slide;
            if(region<2)along.x=0;else along.z=0;
            if(along.sqrMagnitude<1e-6f)along=region<2?new Vector3(0,-.08f,1):new Vector3(1,-.18f,0);
            along.Normalize();
            if(region<2){along.y=Mathf.Clamp(along.y,-.25f,.25f);along.Normalize();}
            float reach=blow.scrape?.34f:.22f+.4f*strength,tall=blow.scrape?.1f:.1f+.16f*strength;
            // A long rub keeps passing the same place: stop adding once it is well worked.
            if(s.strokes>900)return;
            // Gouges keep their own heights along the panel, so one rub draws long lines and not dashes.
            var line=c;line.y=Mathf.Round(c.y*25)/25;
            var side=region<2?Vector3.forward:Vector3.right;
            Car10Haze(s,region,line,along,reach*1.5f,tall*.8f,new Color32(196,190,190,(byte)(35+40*strength)));
            for(int i=0;i<2;i++){
                var at=line+side*((Car10Random(s)-.5f)*reach*1.6f)+Vector3.up*((Car10Random(s)-.9f)*tall*1.4f);
                Car10Haze(s,region,at,along,.12f+.22f*Car10Random(s),.014f+.022f*Car10Random(s),new Color32(62,52,40,(byte)(70+60*Car10Random(s))));
            }
            int tracks=blow.scrape?9:(int)(9+16*strength);
            s.strokes+=tracks;
            for(int k=0;k<tracks;k++){
                uint mix=unchecked((uint)(k*73+region*19+body.hits*7+1)*2654435761u);
                float one=(mix>>8&1023)/1023f,two=(mix>>18&1023)/1023f;
                if(blow.scrape&&Car10Random(s)<.3f)continue;
                // Bunched towards the line of contact.
                float h=(one+two-1)*tall;
                var at=line+Vector3.up*h-along*(reach*(.5f+.5f*Car10Random(s)))+side*((Car10Random(s)-.5f)*reach*.5f);
                float length=blow.scrape?.3f+.3f*Car10Random(s):.14f+.5f*one*Car10Random(s);
                float fine=two<.75f?1:2.2f;
                byte tone=(byte)(168+50*one);
                Car10Stroke(s,region,at,along,length,1.1f*fine+.5f,new Color32(tone,(byte)(tone-6),(byte)(tone-6),(byte)(135+105*two)));
                // The lower lip of a gouge is in shadow: it is what makes the line read as cut in.
                if(two>.35f)Car10Stroke(s,region,at-Vector3.up*.009f,along,length*.85f,1.3f,new Color32(34,14,14,(byte)(110+80*one)));
                // Primer in the deeper ones, bare metal only in the middle of the worst.
                if(Mathf.Abs(h)<tall*.45f&&fine>1){
                    Car10Stroke(s,region,at+along*length*.15f,along,length*.7f,2.6f+2*strength,new Color32(128,124,116,205));
                    if(strength>.45f&&one>.4f)Car10Stroke(s,region,at+along*length*.3f,along,length*.4f,1.5f,new Color32(170,176,186,240));
                }
            }
            Car10Bounds(s,region,c,reach+.45f,tall+.1f);
            // A hard hit on the nose reaches over the edge of the bonnet.
            if(!blow.scrape&&region==2&&blow.dv>9){
                for(int i=0;i<14;i++){
                    var at=new Vector3(c.x+(Car10Random(s)-.5f)*reach*2,c.y,c.z-Car10Random(s)*.35f);
                    byte tone=(byte)(190+40*Car10Random(s));
                    Car10Stroke(s,4,at,new Vector3((Car10Random(s)-.5f)*.5f,0,-1).normalized,.06f+.22f*Car10Random(s),1.2f,new Color32(tone,tone,tone,(byte)(80+90*Car10Random(s))));
                }
                Car10Bounds(s,4,c,reach+.45f,.1f);
            }
            s.fresh=true;
            car10PaintWorst=Math.Max(car10PaintWorst,watch.Elapsed.TotalMilliseconds);
        }
        // Worker thread. The painted panels again, a hair proud, with the picture on them.
        bool Car10Coat(Crash8Shape_ body){
            if(!car10Scrapes)return false;
            var s=car10Sheets[body.gt?0:1];
            var layer=body.scratch;
            layer.Clear();
            if(s==null)return true;
            foreach(var part in body.parts){
                if(!part.paint)continue;
                s.map.Clear();
                var tri=part.triangles;
                for(int t=0;t<tri.Length;t+=3){
                    var pa=part.toBody.MultiplyPoint3x4(part.work[tri[t]]);
                    var pb=part.toBody.MultiplyPoint3x4(part.work[tri[t+1]]);
                    var pc=part.toBody.MultiplyPoint3x4(part.work[tri[t+2]]);
                    var face=part.toBody.MultiplyVector(part.normals[tri[t]]+part.normals[tri[t+1]]+part.normals[tri[t+2]]);
                    var mid=(pa+pb+pc)/3;
                    float x=Mathf.Abs(face.x),y=Mathf.Abs(face.y),z=Mathf.Abs(face.z);
                    int region;
                    if(x>=y&&x>=z){if(face.x*mid.x<0)continue;region=mid.x>0?0:1;}
                    else if(z>=y){if(face.z*mid.z<0)continue;region=mid.z>0?2:3;}
                    else {if(face.y<0)continue;region=4;}
                    if(s.high[region].x<s.low[region].x)continue;
                    Vector2 a=Car10Texel(region,pa),b=Car10Texel(region,pb),c=Car10Texel(region,pc);
                    var lo=Vector2.Min(a,Vector2.Min(b,c));var hi=Vector2.Max(a,Vector2.Max(b,c));
                    if(hi.x<s.low[region].x||hi.y<s.low[region].y||lo.x>s.high[region].x||lo.y>s.high[region].y)continue;
                    for(int k=0;k<3;k++){
                        int i=tri[t+k],key=i*5+region;
                        if(!s.map.TryGetValue(key,out int j)){
                            s.map[key]=j=layer.points.Count;
                            var normal=part.toBody.MultiplyVector(part.normals[i]).normalized;
                            var p=k==0?pa:k==1?pb:pc;
                            layer.points.Add(p+normal*.004f);layer.normals.Add(normal);
                            layer.uv.Add((k==0?a:k==1?b:c)/Car10Size);
                        }
                        layer.indices.Add(j);
                    }
                }
            }
            return true;
        }
        // Main thread: send the picture to the GPU, at most one upload a step.
        bool Car10Upload(Crash8Shape_ body){
            var s=car10Sheets[body.gt?0:1];
            if(s==null||!s.fresh)return false;
            s.fresh=false;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            s.picture.SetPixels32(s.pixels);s.picture.Apply(true,false);
            car10LoadWorst=Math.Max(car10LoadWorst,watch.Elapsed.TotalMilliseconds);
            return true;
        }
        void Car10Clear(Crash8Shape_ body){
            var s=car10Sheets[body.gt?0:1];
            if(s==null)return;
            s.Wipe();Car10Upload(body);
        }
        void Car10Dispose(){
            foreach(var s in car10Sheets)if(s!=null){Destroy(s.ink);Destroy(s.picture);}
            Array.Clear(car10Sheets,0,2);
        }
    }
}
