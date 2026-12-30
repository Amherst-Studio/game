using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The ground of a square, cut into what it is made of. Paving is geometry with an edge of its own and wears URP Lit;
// lawn, dry grass, forest floor and earth wear URP's Terrain Lit, mixed by a control map as on a Unity Terrain.
// The pieces lie exactly on the 3 m grid of the square (StreetGrid.cs), which stays the collision mesh.
// Why not a Terrain component: it holds one height per point and one weight per control pixel, so its roads have soft
// edges and it cannot leave the river bed under a bridge its own shape.
namespace Amherst
{
    // Cuts one square. Works on the reading threads: touches nothing of Unity's but plain maths.
    internal sealed class GroundCut
    {
        internal const int Side=289;                    // points every half metre, both borders included
        const int Half=96;                              // quads of 1.5 m
        enum Kind{Open,Asphalt,Concrete,Gravel}
        struct Point{public float x,z,a,c,g;public int at;}
        static readonly float[] linear=Curve();
        // Mean colours of the four open layers, for the blades that stand on them.
        static readonly Vector3 lawn=new Vector3(.101f,.126f,.045f),hay=new Vector3(.158f,.144f,.064f),
            floor=new Vector3(.085f,.052f,.026f),earth=new Vector3(.11f,.08f,.05f);

        readonly float[] a=new float[Side*Side],c=new float[Side*Side],g=new float[Side*Side];
        byte[] view139Wear;
        readonly byte[] surface32=new byte[Side*Side];
        readonly float[] underLot32=new float[Side*Side];
        const byte Lot32=4,Visiting96=6;
        bool hasLots32;
        readonly int[] lattice=new int[Side*Side];
        readonly bool[] split=new bool[Half*Half],whole=new bool[48*48];
        readonly List<Point> ins=new List<Point>(12),outs=new List<Point>(12);
        internal readonly Color32[] cover=new Color32[Side*Side];   // weights: lawn, dry grass, forest floor, earth
#if AMHERST_TESTS
        internal float painted43;
        internal bool Roadside125Matches(GroundCut other){
            for(int i=0;i<a.Length;i++)
                if(a[i]!=other.a[i]||c[i]!=other.c[i]||g[i]!=other.g[i]||surface32[i]!=other.surface32[i])return false;
            for(int i=0;i<tint.Length;i++)if(!tint[i].Equals(other.tint[i]))return false;
            return beach==other.beach;
        }
#endif
        internal readonly Color32[] tint=new Color32[288*288];      // what the grass blades take their colour from
        internal readonly List<Neighborhood.StreetPoint> points=new List<Neighborhood.StreetPoint>(16384);
        internal readonly List<int>[] faces={new List<int>(32768),new List<int>(16384),new List<int>(16384),new List<int>(4096)};
        internal bool beach;
        internal List<Color32> wear39;
        List<Streets.Approach> bars39;
#if AMHERST_TESTS
        internal View132Survey view132Survey;
        internal readonly Vector2[] view137Roots=new Vector2[12];
        internal int view137Count;
#endif

        // Interpolate across the whole road. Folding at each lane here would
        // lose both tire paths inside a single three-meter triangle.
        Color32 Lane39(WorldData data,WorldData.Tile tile,Vector3 vertex,bool stripe){
            var p=new Vector2(vertex.x,-vertex.z);
            var road=data.Nearest(tile,p);
            if(road.distance>road.width+4)return new Color32(128,1,0,0);
            int lanes=Mathf.Max(1,data.controls.lanes[road.id]);
            float pitch=Mathf.Clamp((road.width*2-.9f)/lanes,2.65f,3.54f);
            float side=Vector2.Dot(p-road.point,new Vector2(Mathf.Cos(road.heading),Mathf.Sin(road.heading)));
            float phase=side/pitch+((lanes&1)==0?.5f:0);
            float brake=0;
            foreach(var bar in bars39){
                var delta=bar.point-p;
                float ahead=Vector2.Dot(delta,bar.forward);
                if(ahead< -6||ahead>26)continue;
                float across=Mathf.Abs(delta.x*bar.forward.y-delta.y*bar.forward.x);
                float near=Step(26,4,ahead)*Step(-6,-1,ahead)*Step(bar.width+4,bar.width,across);
                brake=Mathf.Max(brake,near);
            }
            float use=road.type==0?.19f:road.type==1?.42f:.76f;
            // Speed limits distinguish through highways from downtown stretches of the same route.
            bool highway=data.controls.limit[road.id]>=40||road.type==4||
                (road.type>=3&&tile.fields!=null&&data.controls.limit[road.id]==0);
            float newer=highway?.3f:1;
            float edge=Step(lanes*.5f*pitch+1,lanes*.5f*pitch-.55f,road.distance);
            float strength=Mathf.Lerp(use,road.type<=1?.68f:1,brake)*newer*edge;
            // Repairs cross lane boundaries. Fresh paint can run across older pavement.
            float age=Step(.28f,.69f,Noise(.046f*p.x+.032f*p.y,.046f*p.y-.032f*p.x));
            float scars=newer*Step(road.width+.8f,road.width-.6f,road.distance);
#if AMHERST_TESTS
            float initial=strength;
#endif
            if(stripe){
                float worn=Step(.32f,.68f,.36f*age+.64f*Noise(.21f*p.x,.21f*p.y));
                float contact=Step(road.width+.45f,road.width-.4f,road.distance);
                strength=Mathf.Max(strength*(.6f+.4f*worn),contact*worn*(.54f+.4f*use));
                scars=Mathf.Lerp(.28f*scars,contact,worn);
            }else{
                strength=Mathf.Min(1,strength*(.52f+.84f*age));
                scars*=.44f+(highway?1.58f:.56f)*age;
                // The walk survey's red channel follows the gutter, including divider islands.
                if(tile.walkField!=null&&Mathf.Abs(road.distance-road.width)<1.6f){
                    var local=(p-WorldData.Origin(tile.cell))*2;
                    int x=Mathf.Clamp(Mathf.RoundToInt(local.x),0,Side-1);
                    int y=Mathf.Clamp(Mathf.RoundToInt(local.y),0,Side-1);
                    float curb=Mean(tile.walkField,4*(y*Aprons.Side+x),4*Aprons.Side,4)/255;
#if AMHERST_TESTS
                    if(curb>.1f)view132Survey.view133Gutter++;
#endif
                    scars+=(1-scars)*curb*(.34f+.56f*age);
                }
            }
#if AMHERST_TESTS
            view132Survey.Lane(p,stripe,strength-initial);
#endif
            return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(128+phase*32),0,255),
                (byte)Mathf.RoundToInt(pitch*64),(byte)Mathf.RoundToInt(255*strength),
                (byte)Mathf.RoundToInt(255*scars));
        }

        internal void Wear39(WorldData data,WorldData.Tile tile,Vector2 origin){
            wear39??=new List<Color32>(16384);
            bars39??=new List<Streets.Approach>(32);
            wear39.Clear();
            bars39.Clear();
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
                var district=data.controls.Get(tile.cell+new Vector2Int(i,j));
                if(district==null)continue;
                foreach(var bar in district.bars){
                    var d=bar.point-origin;
                    if(d.x>=-32&&d.x<=176&&d.y>=-32&&d.y<=176)bars39.Add(bar);
                }
            }
            var paint=tile.paint;
            if(paint!=null){
                if(paint.wear39==null)paint.wear39=new Color32[paint.p.Length];
                for(int i=0;i<paint.count;i++)paint.wear39[i]=Lane39(data,tile,paint.p[i],true);
            }
            for(int i=0;i<points.Count;i++)wear39.Add(default);
            foreach(int v in faces[(int)Kind.Asphalt]){
                if(wear39[v].g!=0)continue;
                wear39[v]=Lane39(data,tile,points[v].p,false);
            }
        }
        internal readonly SubMeshDescriptor[] ranges36=new SubMeshDescriptor[4];
        internal int indexCount36,parts36;

        // After the garage cut, each material has its final index span.
        internal void Collect36(){
            // The garage can append clipped vertices after the road survey.
            while(wear39!=null&&wear39.Count<points.Count)wear39.Add(default);
            indexCount36=parts36=0;
            foreach(var list in faces){
                if(list.Count==0)continue;
                int first=points.Count,last=0;
                Vector3 lo=Vector3.positiveInfinity,hi=Vector3.negativeInfinity;
                foreach(int i in list){
                    var p=points[i].p;
                    first=Math.Min(first,i);last=Math.Max(last,i);
                    lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
                }
                var box=new Bounds();box.SetMinMax(lo,hi);
                ranges36[parts36++]=new SubMeshDescriptor(indexCount36,list.Count){firstVertex=first,vertexCount=last-first+1,bounds=box};
                indexCount36+=list.Count;
            }
        }
        internal float took;
        readonly Neighborhood.StreetPoint[] grid=new Neighborhood.StreetPoint[49*49];

        static float[] Curve(){
            var t=new float[256];
            for(int i=0;i<256;i++)t[i]=Mathf.GammaToLinearSpace(i/255f);
            return t;
        }
        static float Noise(float x,float y)=>Mathf.PerlinNoise(x+913.7f,y+871.3f);
        // Match the green floor to the clumps above it without another control map.
        internal static float Plants147Band(float gap)=>Mathf.InverseLerp(.7f,1.9f,gap)*Mathf.InverseLerp(11,9,gap);
        internal static float Plants147Drift(Vector2 p)=>Plants147Drift(Noise(p.x*.14f,p.y*.14f),Noise(p.x*.5f,p.y*.5f));
        static float Plants147Drift(float broad,float detail)=>Step(.37f,.63f,.74f*broad+.26f*detail);
        static float Step(float from,float to,float v){v=Mathf.Clamp01((v-from)/(to-from));return v*v*(3-2*v);}
        static float Mean(byte[] page,int q,int row,int step)=>(page[q]+page[q+step]+page[q+row]+page[q+row+step])*.25f;

        // Surveys and maps, all of them read-only once the town has started.
        internal struct Sources{
            internal float forms;
            internal Neighborhood roadside125Town;
            internal WorldData.Tile plants147Tile;
            internal byte[] pixels,survey,lots,walks,mown,shoulder,trails,beds,fields,loose;
            internal Vector2[] bank;
            internal Vector2[] view133Approach;
            internal WorldData.Footprint[] view133Rails;
        }
        internal void Build(in Sources s,WorldData.Tile tile,Vector2 origin,Neighborhood.StreetPoint[] from,Neighborhood town){
            long clock=System.Diagnostics.Stopwatch.GetTimestamp();
            Classify(s,origin,Valley.Headless);
            if(hasLots32)TrimLots32(town.Data,tile,origin);
            if(Valley.Headless)return;
            Array.Copy(from,grid,grid.Length);
            town.ShareBorderNormals(grid,origin);
            MendRoad90(town.Data,tile,origin,s.loose);
            Cut();
            AsphaltUV(origin);
            took=(System.Diagnostics.Stopwatch.GetTimestamp()-clock)*1000f/System.Diagnostics.Stopwatch.Frequency;
        }

        internal static void Roadside125Sample(byte[] shoulder,int x,int z,out float gap,out float sure){
            const int band=2*Aprons.Side;
            int e=2*(z*Aprons.Side+x);
            gap=Mean(shoulder,e,band,2)/255*4.75f-1.75f;
            sure=Mean(shoulder,e+1,band,2)/255;
        }

        // A second road within the apron makes this a junction. The shared index sees across tile edges.
        static bool Roadside125Clear(Dictionary<Vector2Int,List<(WorldData.Road road,int index)>> roads,Vector2 p){
            if(!roads.TryGetValue(Vector2Int.FloorToInt(p/Kerb17.Grid),out var segments))return false;
            WorldData.Road found=null;
            float nearest=3;
            foreach(var (road,i) in segments){
                float distance=Kerb17.Away(p,road.points[i-1],road.points[i],out float t)-WorldData.HalfRoad(road,i,t);
                if(distance>4)continue;
                if(road.id==Aprons.Jeffrey||found!=null&&found!=road)return false;
                found=road;
                nearest=Mathf.Min(nearest,distance);
            }
            return nearest<2.5f&&nearest>-.5f;
        }

        static Color32 Roadside125Wear(Color32 w,float mx,float mz,float gap,float sure){
            // Long worn runs break into tufts. Keep the soil closest to the asphalt.
            float run=Noise(mx*.091f,mz*.091f);
            float tuft=Noise(.38f*mx+.21f*mz,.38f*mz-.21f*mx);
            float strength=Step(.39f,.62f,.72f*run+.28f*tuft);
            float grit=Noise(mx*.91f,mz*.91f);
            float width=.29f+.83f*strength+.59f*tuft;
            float lip=Step(.33f+.5f*grit,.03f,gap);
            float wear=Mathf.Max(lip*(.55f+.45f*grit),strength*Step(width,.08f,gap))*Step(.7f,.96f,sure);
            // Move whole control bytes so canopy shade and litter survive rounding.
            int take=Mathf.RoundToInt(w.r*.48f*wear);
            int soil=Mathf.RoundToInt(take*(.12f+.77f*Mathf.Max(lip,Step(width,0,gap))));
            return new Color32((byte)(w.r-take),(byte)(w.g+take-soil),w.b,(byte)(w.a+soil));
        }

        // The ramp ends on sand. Traffic fans out toward the swim and skipping spots.
        static float View133Traffic(in Sources s,Vector2 p){
            float gap=4;
            var line=s.view133Approach;
            if(line!=null)for(int i=1;i<line.Length;i++)
                gap=Mathf.Min(gap,Kerb17.Away(p,line[i-1],line[i],out _));
            if(s.view133Rails!=null)foreach(var rail in s.view133Rails){
                var d=p-rail.center;
                if(d.sqrMagnitude>100||Mathf.Min(rail.half.x,rail.half.y)>.24f)continue;
                float x=Mathf.Max(0,Mathf.Abs(d.x*rail.cos+d.y*rail.sin)-rail.half.x);
                float y=Mathf.Max(0,Mathf.Abs(d.y*rail.cos-d.x*rail.sin)-rail.half.y);
                gap=Mathf.Min(gap,Mathf.Sqrt(x*x+y*y));
            }
            var shore=new Vector2(-179,-2921);
            var run=new Vector2(.43f,.903f);
            float traffic=Kerb17.Away(p,shore-run*2,shore+run*13,out float t);
            float scatter=Noise(p.x*.57f,p.y*.57f);
            return Mathf.Max(Step(1.9f+scatter,.18f,gap),Step(3.6f-2*t+scatter,.3f,traffic))*(.68f+.32f*scatter);
        }

        // Signed distances in metres, above zero inside the paving; and the weights of the open ground.
        internal void Classify(in Sources s,Vector2 origin,bool physicsOnly=false){
#if AMHERST_TESTS
            painted43=s.forms;
            view132Survey=default;
#endif
            const int row=4*Aprons.Side;
            beach=false;
            hasLots32=false;
            // Servers need the same tire surface. Skip 8 m blocks beyond the tent and its contact ring.
            Span<int> blocks=stackalloc int[19];
            if(physicsOnly){
                if(s.pixels==null)return;
                blocks.Clear();
                bool any=false;
                for(int z=0;z<288;z++)for(int x=0;x<288;x++){
                    if(s.pixels[4*(z*288+x)+3]!=2)continue;
                    any=true;
                    int mask=(1<<(Math.Max(0,x-3)>>4))|(1<<((x+3)>>4));
                    blocks[Math.Max(0,z-3)>>4]|=mask;
                    blocks[(z+3)>>4]|=mask;
                }
                if(!any)return;
                Array.Clear(surface32,0,surface32.Length);
            }
            // Reuse the nearest road across each four-meter planting square.
            Span<Vector3> roads147=stackalloc Vector3[36];
            int row147=-1;
            ulong known147=0;
            bool campus139=!physicsOnly&&s.roadside125Town?.Data.groundwork?.View139Wear(origin,ref view139Wear)==true;
            bool rally=Rally21.In(WorldData.Cell(origin+Vector2.one*72))!=null;
            bool lakeside=s.pixels!=null&&Lake27Data.In(WorldData.Cell(origin+Vector2.one*72));
            bool pond=s.trails!=null&&origin.x>=-480&&origin.x<32&&origin.y>=-3264&&origin.y<-2752;
            bool home=s.beds!=null&&origin.x+144>552&&origin.x<774&&origin.y+144>-1176&&origin.y<-984;
            // Beach tiles use sand for the entire fourth layer.
            var roads125=!physicsOnly&&s.roadside125Town is not null&&s.shoulder!=null&&s.pixels!=null&&
                !rally&&!lakeside&&!pond&&(s.bank==null||s.bank[0].y>0)?Kerb17.Index(s.roadside125Town.Data):null;
            for(int z=0;z<Side;z++)for(int x=0;x<Side;x++){
                if(physicsOnly&&(blocks[z>>4]&(1<<(x>>4)))==0){x|=15;continue;}
                int k=z*Side+x,q=4*(z*Aprons.Side+x);
                float mx=origin.x+x*.5f,mz=origin.y+z*.5f;
                Vector3 colour=new Vector3(linear[146],linear[155],linear[67]);
                float lot=0,wood=0;                     // share of land cover "paved" and of trees
                if(s.pixels!=null){
                    colour=Vector3.zero;
                    for(int v=z-1;v<=z;v++)for(int u=x-1;u<=x;u++){
                        int p=4*(Mathf.Clamp(v,0,287)*288+Mathf.Clamp(u,0,287));
                        colour+=new Vector3(linear[s.pixels[p]],linear[s.pixels[p+1]],linear[s.pixels[p+2]]);
                    }
                    colour*=.25f;
                    for(int v=-2;v<=2;v+=2)for(int u=-2;u<=2;u+=2){
                        int px=Mathf.Clamp(x+u,0,287),pz=Mathf.Clamp(z+v,0,287);
                        int land=s.pixels[4*(pz*288+px)+3];
                        // C-CAP can mark compacted tracks as developed. Do not
                        // turn their pixels into parking along a dirt verge.
                        // Surveyed paving and walks have independent masks.
                        if(land==2){
                            if(s.loose==null||s.loose[pz*Side+px]==0)lot++;
                        }else if(land==9||land==10||land==13)wood++;
                    }
                    lot/=9;wood/=9;
                }
                bool own=s.survey!=null&&Mean(s.survey,q+3,row,4)>=128;
                // The darkest asphalt stripe passes the water test in linear light.
                // Clamping at a tile edge can repeat it across all four samples.
                bool water=colour.z>colour.x*1.65f&&!Near(colour,linear[79],linear[86],linear[101],.001f);
                bool field=Near(colour,.47932f,.36131f,.08022f,.055f);
                bool path=Near(colour,.61f,.462f,.266f,.122f)||Near(colour,.395f,.318f,.201f,.089f);
                float ratio=Mathf.Min(colour.z/(colour.x+.001f),colour.z/(colour.y+.001f));
                bool green=colour.y>colour.z*1.75f&&colour.x<colour.y*1.28f;
                if(own&&!water&&!field)green=true;
                float verge=0,walk=-1,black=-1;
                if(s.walks!=null){
                    verge=Mean(s.walks,q+1,row,4)/255;
                    black=(Mean(s.walks,q+2,row,4)-128)/120;walk=(Mean(s.walks,q+3,row,4)-128)/120;
                    if(path&&Mathf.Max(black,walk)>-1.06f){path=false;green=true;}     // the wide stroke of a mapped walk
                }
                float kept=0,bed=0;
                if(s.mown!=null){
                    int m=2*((z>>1)*Gardens.Side+(x>>1));
                    kept=Mean(s.mown,m,2*Gardens.Side,2)/255;bed=Mean(s.mown,m+1,2*Gardens.Side,2)/255;
                }
                float yard=Mathf.Max(0,1-Mathf.Max(0,Mathf.Sqrt(Sq((mx-663)/98)+Sq((mz+1077)/76))-1)*8);

                float asphalt,concrete=-1,gravel=-1,base32=0;
                float gap=0,sure=0,mapped=0;
                if(own){
                    asphalt=(Mean(s.survey,q,row,4)-128)/60;concrete=(Mean(s.survey,q+1,row,4)-128)/60;gravel=(Mean(s.survey,q+2,row,4)-128)/60;
                }else{
                    asphalt=water?-1:ratio-.82f;
                    if(path)gravel=.3f;
                    if(s.lots!=null){
                        float island=Mean(s.lots,q,row,4),drive=(Mean(s.lots,q+1,row,4)-128)/101.6f;
                        float loose=(Mean(s.lots,q+2,row,4)-128)/101.6f,slab=(Mean(s.lots,q+3,row,4)-128)/101.6f;
                        mapped=Mathf.Max(island>20?1:0,Mathf.Max(drive,Mathf.Max(loose,slab))>-1?1:0);
                        asphalt=Mathf.Max(asphalt,Mathf.Max(drive,(island-80)/50));
                        gravel=Mathf.Max(gravel,loose);concrete=Mathf.Max(concrete,slab);
                        if(island>168){float inside=(208-island)/38.4f;asphalt=Mathf.Min(asphalt,inside);gravel=Mathf.Min(gravel,inside);concrete=Mathf.Min(concrete,inside);}
                    }
                    // Parking the survey does not have: where the land cover says so and nobody keeps a lawn.
                    if(green&&lot>.3f&&verge<.3f&&mapped==0&&kept<.2f&&yard==0&&!Sport(mx,mz)){
                        base32=asphalt;
                        asphalt=Mathf.Max(asphalt,lot-.55f);
                    }
                    if(s.shoulder!=null){
                        Roadside125Sample(s.shoulder,x,z,out gap,out sure);
                        if(gap>-1.2f&&gap<2.2f){
                            asphalt=Mathf.Lerp(asphalt,-gap,sure);
                            if(sure>0)base32=0;
                        }
                    }
                    if(origin.x>13744&&origin.x<14436&&origin.y>11364&&origin.y<12166)Dam(mx,mz,ref asphalt);
                }

                // The open ground: how much forest floor, how much bare earth, how dry the grass.
                float woodland=green&&yard==0&&verge<.66f?Step(.3f,.85f,wood+.5f*(Noise(mx*.27f,mz*.27f)-.5f)):0;
                float leaves=verge<.3f?woodland:0;
                float soil=green?0:1;
                if(field)soil=Step(.35f,.65f,Noise(mx*.23f,mz*.064f));
                soil=Mathf.Max(soil,.85f*Step(.31f,.66f,bed));
                // A mud stretch of a rally lane (Rally21Track.cs) is bare earth.
                if(rally&&own&&s.survey[q+3]>=190&&s.survey[q+3]<=214){gravel=-1;soil=1;leaves=0;}
                if(home&&mx>552&&mx<767.7f&&mz>-1176&&mz<-984.3f){
                    int m=4*((int)((mz+1176)*4)*864+(int)((mx-552)*4));
                    leaves=Mathf.Max(leaves,s.beds[m+1]/255f);
                }
                bool sand=false,view133Beach=false;
                if(lakeside&&!own){
                    // Beach, lake bed and trodden earth have codes of their own (Lake27Data.Paint).
                    int land=s.pixels[4*(Mathf.Min(z,287)*288+Mathf.Min(x,287))+3];
                    if(land==Lake27Data.Sand||land==Lake27Data.Soil){soil=1;leaves=0;sand=land==Lake27Data.Sand;}
                }
                if(s.bank!=null){
                    int i=Mathf.Min(47,x/6),j=Mathf.Min(47,z/6),n=j*49+i;float u=x/6f-i,v=z/6f-j;
                    float shore=-Mathf.Lerp(Mathf.Lerp(s.bank[n].x,s.bank[n+1].x,u),Mathf.Lerp(s.bank[n+49].x,s.bank[n+50].x,u),v);
                    bool stony=s.bank[0].y>0;
                    bool shoal=!stony&&(mx>-195&&mx<-158&&mz>-2943||mx<-360&&mz>-3030&&mz<-3002);
                    float wide=stony?6:mx<-860?6.3f:shoal?10:17;
                    float near=1-Step(wide*.55f,wide,shore+1.2f*(Noise(mx*.4f,mz*.4f)-.5f));
                    soil=Mathf.Max(soil,near);sand|=shoal&&near>.1f;
                    // A tile has one texture for all its bare earth. Every tile with water of Puffer's Pond takes
                    // the sand: one without a beach had a dark bed, which showed through the water as a square.
                    beach|=!stony&&mx>-860&&shore<0;
                    if(near>.5f&&!own){asphalt=Mathf.Min(asphalt,.5f-near);concrete=Mathf.Min(concrete,.5f-near);gravel=Mathf.Min(gravel,.5f-near);}
                }
                if(pond){
                    int m=4*(Mathf.Min(1023,(int)((mz+3264)*2))*1024+Mathf.Min(1023,(int)((mx+480)*2)));
                    gravel=Mathf.Max(gravel,s.trails[m]/255f-.45f);
                    asphalt=Mathf.Max(asphalt,s.trails[m+2]/255f-.5f);
                    float dune=Step(.09f,.83f,s.trails[m+1]/255f);
                    view133Beach=s.trails[m+1]>=128&&mx> -202&&mx< -143&&mz> -2940&&mz< -2890;
                    if(dune>.5f){sand=true;asphalt=gravel=concrete=-1;}
                    soil=Mathf.Max(soil,Mathf.Max(dune,s.trails[m+3]/255f));
                }
                beach|=sand;
                if(!own&&s.walks!=null){asphalt=Mathf.Max(asphalt,black);concrete=Mathf.Max(concrete,walk);}
                if(field&&s.fields!=null&&s.pixels!=null){
                    int p=4*(Math.Min(z,287)*288+Math.Min(x,287));
                    byte land=s.pixels[p+3];
                    if(land==6){
                        float bandWeight=RuralGround.Row(s.fields,new Vector2(x*.5f,z*.5f),new Vector2(mx,mz));
                        if(bandWeight>=0)soil=.84f-.72f*bandWeight;
                    }else if(land==7||land==8)soil*=.2f;
                    else if(wood>.5f){leaves=wood;soil*=.15f;}
                }
                // Blend the existing earth and hay layers across the verge.
                // Leave paved walks and the independent beach material alone.
                if(s.loose!=null&&s.loose[k]>0&&!water&&!sand&&concrete<=0){
                    int mark=s.loose[k];
                    float patch=Noise(mx*.54f,mz*.54f);
                    float blend=Step(26,128,mark+14*(patch-.5f));
                    float wear=Mathf.Max(0,mark-128)/127f;
                    if(mark>=128){
                        asphalt=gravel=-1;
                        soil=.54f+.17f*patch+.29f*wear;
                        leaves=0;
                    }else{
                        soil=Mathf.Lerp(soil,.54f+.17f*patch,blend);
                        leaves*=1-blend;
                    }
                }
                a[k]=asphalt;c[k]=concrete;g[k]=gravel;
                surface32[k]=(byte)(Mathf.Max(asphalt,Mathf.Max(concrete,gravel))<=0?Kind.Open:gravel>asphalt&&gravel>concrete?Kind.Gravel:
                    concrete>asphalt?Kind.Concrete:Kind.Asphalt);
                if(base32<0&&asphalt==lot-.55f&&black<0&&concrete<0&&gravel<0){
                    if(!hasLots32){LotRows32(s);hasLots32=true;}
                    underLot32[k]=Mathf.Max(base32,black);
                    a[k]=Mathf.Max(underLot32[k],LotWeight32(x,z)-.55f);
                    // Negative samples also move the cut between the lawn and a paved neighbor.
                    surface32[k]=Lot32;
                }

                if(physicsOnly)continue;
                // Inferred lots need the ground underneath if the island is removed.
                bool openCover=surface32[k]==0||surface32[k]==Lot32;
                // Keep the grass tint independent of the bare patches under trees.
                float plantSoil=soil;
                float broad=0,detail=0;
                if(leaves>0&&!field&&!sand&&!(own&&rally)){
                    broad=Noise(mx*.14f,mz*.14f);
                    detail=Noise(mx*.5f,mz*.5f);
                    float bare=Step(.42f,.74f,.65f*broad+.35f*detail);
                    soil=Mathf.Max(soil,.5f*bare*leaves);
                }
                float hayish=1;
                bool lawn132=!field&&openCover&&green&&woodland==0&&soil==0&&!sand&&!path&&!rally&&bed==0;
                if(!field){
                    float dry=Noise(mx*.085f,mz*.085f);
                    float tuft=lawn132?Noise(.48f*mx-.31f*mz,.48f*mz+.31f*mx):Noise(mx*.31f,mz*.31f);
                    hayish=.7f*Step(.42f,.72f,dry*.7f+tuft*.3f)*(1-.5f*kept);
                    // Mix both grass scales even on green lawns. Blades use the same mix.
                    if(lawn132){
                        hayish=.08f+.13f*hayish+(.44f-.14f*kept)*Step(.57f,.79f,tuft+.45f*(dry-.5f));
#if AMHERST_TESTS
                        view132Survey.Lawn(hayish);
#endif
                    }
                }
                float grass=(1-leaves)*(1-soil);
                float w0=grass*(1-hayish),w1=grass*hayish,w2=leaves*(1-soil),w3=soil;
                Color weights=new Color(w0,w1,w2,w3);
                if(woodland>0&&!field&&!sand&&!(own&&rally)&&openCover){
                    // Keep plant placement independent of the litter reaching into the verge.
                    if(leaves==0){broad=Noise(mx*.14f,mz*.14f);detail=Noise(mx*.5f,mz*.5f);}
                    float edge=verge+.38f*(detail-.5f);
                    float litter=verge<.3f?leaves:woodland*(1-Step(26,128,s.loose==null?0:s.loose[k]));
                    litter*=1-Step(.04f,.54f,edge);
                    float open=1-plantSoil;
                    float mat=litter*open;
                    // Overlapping, differently oriented stands break up the half-meter survey grid.
                    float damp=Noise(.19f*mx+.13f*mz,.19f*mz-.13f*mx);
                    bool woods156=wood>=.99f&&!water&&!path&&!rally&&bed==0&&kept==0&&yard==0&&verge<.04f&&
                        (s.loose==null||s.loose[k]==0)&&
                        (new Vector2(mx,mz)-new Vector2(Shelter28Site.MapX,Shelter28Site.MapY)).sqrMagnitude>324;
                    float moss=.66f*Step(.49f,.71f,damp+.36f*(detail-.5f));
                    if(s.plants147Tile!=null&&!water&&!path&&bed==0&&mat>0){
                        int col=Math.Min(35,x>>3),rowIndex=Math.Min(35,z>>3);
                        if(row147!=rowIndex){row147=rowIndex;known147=0;}
                        if((known147&(1UL<<col))==0){
                            var center=origin+new Vector2(col*4+2,rowIndex*4+2);
                            var road=s.roadside125Town.Data.Nearest(s.plants147Tile,center);
                            var dir=(center-road.point).normalized;
                            roads147[col]=new Vector3(dir.x,dir.y,road.distance-road.width);
                            known147|=1UL<<col;
                        }
                        var line=roads147[col];
                        float depth=line.z+line.x*(x*.5f-col*4-2)+line.y*(z*.5f-rowIndex*4-2);
                        moss=Mathf.Lerp(moss,.84f,Plants147Band(depth)*Plants147Drift(broad,detail)*.83f);
                    }
                    if(woods156)moss=Mathf.Lerp(moss,.87f,Step(.36f,.65f,.68f*damp+.32f*detail));
                    float humus=.63f*Step(.44f,.68f,broad+.44f*(detail-.5f))*(1-moss);
                    float turf=open-mat;
                    // Terrain Lit restores the sum of the weights after lighting. Keep the leaf detail in deep shade.
                    float shade=1-mat*(.14f*wood+.33f*Step(.32f,.68f,.7f*broad+.3f*damp));
                    if(woods156)shade*=1-mat*(.13f+.16f*broad);
                    var mix=new Color(turf*(1-hayish)+mat*moss,turf*hayish,mat*(1-moss-humus),plantSoil+mat*humus);
                    weights=Color.LerpUnclamped(weights,mix*shade,s.forms);
                }
                cover[k]=weights;
                if(campus139&&view139Wear[k]>0&&openCover&&!sand&&!water&&!field)
                    cover[k]=Roadside125Wear(cover[k],mx,mz,.48f*(1-view139Wear[k]/255f),1);
                if(view133Beach&&openCover&&!water){
                    float traffic=View133Traffic(s,new Vector2(mx,mz));
                    // A little fine dry cover breaks up the coarse stone. Keep blade placement independent.
                    float compact=traffic*weights.a;
                    weights.a-=.38f*compact;
                    weights.g+=.22f*compact;
                    cover[k]=weights;
#if AMHERST_TESTS
                    if(compact>.45f)view132Survey.view133Sand++;
#endif
                }
                if(roads125!=null&&gap>0&&gap<1.75f&&sure>.75f&&surface32[k]==(byte)Kind.Open&&
                   green&&!water&&!sand&&!field&&!path&&plantSoil==0&&mapped==0&&lot<=.55f&&bed==0&&yard==0&&!Sport(mx,mz)&&
                   (s.loose==null||s.loose[k]==0)&&(s.walks==null||verge<.3f&&black<-.55f&&walk<-.55f&&Mean(s.walks,q,row,4)==0)){
                    byte land=s.pixels[4*(Math.Min(z,287)*288+Math.Min(x,287))+3];
                    var p=new Vector2(mx,mz);
                    if(land!=2&&(land<6||land>8)&&Roadside125Clear(roads125,p)&&s.roadside125Town.Roadside125Open(p)){
                        cover[k]=Roadside125Wear(cover[k],mx,mz,gap,sure);
#if AMHERST_TESTS
                        view132Survey.Shoulder(p,(Color32)weights,cover[k],gap);
#endif
                    }
                }
                if(x<288&&z<288){
                    float blades=(1-leaves)*(1-plantSoil);
                    var fresh=lawn132?new Vector3(.069f,.118f,.026f):lawn;
                    var t=fresh*(blades*(1-hayish))+hay*(blades*hayish)+floor*(leaves*(1-plantSoil))+earth*plantSoil;
                    tint[z*288+x]=!openCover?new Color32(96,96,98,255):(Color32)new Color(t.x,t.y,t.z,1).gamma;
                }
            }
        }
        // Separable 2.5 m tent. Reuse the lattice until the mesh needs its vertex indices.
        void LotRows32(in Sources s){
            for(int z=0;z<288;z++){
                int row=z*Side,alpha=4*z*288+3;
                int v0=0,v1=0,v2=0,v3=0;
                for(int x=-2;x<Side;x++){
                    int col=Mathf.Min(x+2,287);
                    int v4=s.pixels[alpha+4*col]==2&&(s.loose==null||s.loose[row+col]==0)?1:0;
                    if(x==-2)v2=v3=v4;
                    if(x>=0)lattice[row+x]=v0+2*v1+3*v2+2*v3+v4;
                    v0=v1;v1=v2;v2=v3;v3=v4;
                }
            }
        }
        float LotWeight32(int x,int z){
            int Row(int j)=>lattice[Mathf.Clamp(j,0,287)*Side+x];
            return (Row(z-2)+2*Row(z-1)+3*Row(z)+2*Row(z+1)+Row(z+2))/81f;
        }

        void TrimLots32(WorldData data,WorldData.Tile tile,Vector2 origin){
            // Tires and footsteps also read the original parking mask.
            void ClearLot96(int k,bool forest=false,bool restore=true){
                if(restore)a[k]=underLot32[k];
                surface32[k]=(byte)Kind.Open;
                int x=k%Side,z=k/Side;
                if(x>=288||z>=288)return;
                int alpha=4*(z*288+x)+3;
                if(tile.pixels[alpha]==2)tile.pixels[alpha]=forest?(byte)9:(byte)4;
            }
            // Developed land includes the road itself. Reserve one parking depth along its profile.
            // The curb index includes segments across tile boundaries, even on a tile with no road IDs.
            const float depth=5;
            const int step=2*Kerb17.Grid;
            var near=Kerb17.Index(data);
            for(int j=0;j<Side;j+=step)for(int i=0;i<Side;i+=step){
                var key=new Vector2Int((int)(origin.x+i*.5f)/Kerb17.Grid,(int)(origin.y+j*.5f)/Kerb17.Grid);
                if(!near.TryGetValue(key,out var segments))continue;
                int endX=Mathf.Min(Side,i+step),endZ=Mathf.Min(Side,j+step);
                for(int z=j;z<endZ;z++)for(int x=i;x<endX;x++){
                    int k=z*Side+x;
                    if(surface32[k]!=Lot32)continue;
                    var p=origin+new Vector2(x*.5f,z*.5f);
                    foreach(var (road,n) in segments){
                        float d=Kerb17.Away(p,road.points[n-1],road.points[n],out float t);
                        float gap=d-WorldData.HalfRoad(road,n,t);
                        if(gap<0||gap>=depth)continue;
                        ClearLot96(k);
                        break;
                    }
                }
            }
            // Reuse the mesh index buffer before Cut. Each sample represents a quarter square meter.
            for(int start=0;start<surface32.Length;start++){
                if(surface32[start]!=Lot32)continue;
                if(a[start]<=0){ClearLot96(start,restore:false);continue;}
                int count=1,perimeter=0,contact=-1;
                int left=Side,right=0,top=Side,bottom=0;
                bool linked=false;
                int woods=0,rim=0;
                lattice[0]=start;surface32[start]=Visiting96;
                for(int i=0;i<count;i++){
                    int k=lattice[i],x=k%Side,z=k/Side;
                    left=Math.Min(left,x);right=Math.Max(right,x);
                    top=Math.Min(top,z);bottom=Math.Max(bottom,z);
                    if(x==0||z==0||x>=288||z>=288)rim++;
                    if(z>0)Visit(k-Side);
                    if(z<Side-1)Visit(k+Side);
                    if(x>0)Visit(k-1);
                    if(x<Side-1)Visit(k+1);
                }
                // Keep compact yards. A long thin strip or a broken outline can exceed 150 square meters.
                int span=Math.Max(right-left,bottom-top)+1;
                bool ragged=span>=24&&count<span*16&&(span*span>count*5||(long)perimeter*perimeter>count*48);
                // Keep compact lots across seams. A thin strip touching the tile edge has no driveway.
                if(rim>3&&(!ragged||contact>=0))linked=true;
                bool remove=count<24;
                if(!remove&&!linked&&(count<600||ragged)){
                    var mid=origin+new Vector2(left+right,top+bottom)*.25f;
                    bool campus=(mid-new Vector2(-1155,83)).sqrMagnitude<=760*760;
                    remove=!campus&&!AtHouse96(tile,origin,count,mid,span*.36f);
                    if(remove&&contact>=0){
                        // A single tip on a road is not a destination. Keep even narrow walks and drives.
                        var road=data.Nearest(tile,origin+new Vector2(contact%Side,contact/Side)*.5f);
                        remove=road.distance<=road.width+.75f;
                    }
                }
                for(int i=0;i<count;i++){
                    int k=lattice[i],x=k%Side,z=k/Side;
                    if(remove){
                        float lotDepth=a[k];
                        bool forest=woods*2>perimeter;
                        ClearLot96(k,forest);
                        if(x<288&&z<288){
                            if(forest&&!Valley.Headless){
                                // Carry litter across a canopy shadow without replacing the grass at its edge.
                                float mix=Step(.15f,.45f,lotDepth);
                                cover[k]=Color32.Lerp(cover[k],new Color32(0,0,255,0),mix);
                                tint[z*288+x]=Color32.Lerp(tint[z*288+x],(Color32)new Color(floor.x,floor.y,floor.z,1).gamma,mix);
                            }
                        }
                    }else{
                        surface32[k]=(byte)Kind.Asphalt;
                        if(x<288&&z<288)tint[z*288+x]=new Color32(96,96,98,255);
                    }
                }
                void Visit(int k){
                    byte kind=surface32[k];
                    if(kind==Lot32&&a[k]>0){
                        lattice[count++]=k;surface32[k]=Visiting96;
                        return;
                    }
                    if(kind==Visiting96)return;
                    perimeter++;
                    if(kind==Lot32||kind==0){
                        int x=k%Side,z=k/Side;
                        if(x<288&&z<288){
                            byte land=tile.pixels[4*(z*288+x)+3];
                            if(land==9||land==10||land==13)woods++;
                        }
                        return;
                    }
                    if(kind!=(byte)Kind.Asphalt)linked=true;
                    else if(contact<0)contact=k;
                    else if(Math.Abs(k%Side-contact%Side)>3||Math.Abs(k/Side-contact/Side)>3)linked=true;
                }
            }
        }
        bool AtHouse96(WorldData.Tile tile,Vector2 origin,int count,Vector2 mid,float radius){
            foreach(var house in tile.houses){
                if(house.low||house.rally)continue;
                float reach=radius+house.half.x+house.half.y+2;
                if((house.center-mid).sqrMagnitude>reach*reach)continue;
                for(int i=0;i<count;i++){
                    int k=lattice[i];
                    var d=origin+new Vector2(k%Side,k/Side)*.5f-house.center;
                    if(Mathf.Abs(d.x*house.cos+d.y*house.sin)<=house.half.x+2&&
                       Mathf.Abs(d.y*house.cos-d.x*house.sin)<=house.half.y+2)return true;
                }
            }
            return false;
        }
        // Close small material holes only where asphalt surrounds a paved travel lane.
        // Reuse the cut buffers before tessellation. Leave shoulders and dirt tracks intact.
        const byte Seen90=5;
        void MendRoad90(WorldData data,WorldData.Tile tile,Vector2 origin,byte[] loose){
#if AMHERST_TESTS
            tile.mended90=0;
#endif
            if(tile.roadIds.Length==0)return;
            for(int start=Side+1;start<surface32.Length-Side-1;start++){
                if(surface32[start]!=(byte)Kind.Open||surface32[start-1]!=(byte)Kind.Asphalt||
                   surface32[start-Side]!=(byte)Kind.Asphalt)continue;
                int count=1;
                lattice[0]=start;surface32[start]=Seen90;
                bool enclosed=true;
                for(int i=0;i<count&&enclosed;i++){
                    int k=lattice[i],x=k%Side,z=k/Side;
                    if(x==0||x==Side-1||z==0||z==Side-1||loose!=null&&loose[k]>=128){enclosed=false;break;}
                    Visit(k-1);Visit(k+1);Visit(k-Side);Visit(k+Side);
                }
                for(int i=0;i<count&&enclosed;i++){
                    int k=lattice[i];
                    var p=origin+new Vector2(k%Side,k/Side)*.5f;
                    var road=data.Nearest(tile,p);
                    if(road.distance>road.width-.75f||data.spans.At(p)!=null)enclosed=false;
                }
                for(int i=0;i<count;i++){
                    int k=lattice[i];
                    surface32[k]=(byte)(enclosed?Kind.Asphalt:Kind.Open);
                    if(enclosed)a[k]=1;
                }
#if AMHERST_TESTS
                if(enclosed)tile.mended90+=count;
#endif
                void Visit(int k){
                    byte kind=surface32[k];
                    if(kind==Seen90||kind==(byte)Kind.Asphalt)return;
                    if(kind!=(byte)Kind.Open||count>=16){enclosed=false;return;}
                    surface32[k]=Seen90;lattice[count++]=k;
                }
            }
        }
        static float Sq(float v)=>v*v;
        static bool Near(Vector3 v,float r,float g,float b,float reach)=>Sq(v.x-r)+Sq(v.y-g)+Sq(v.z-b)<reach*reach;
        // Courts, tracks and pitches have drawn surfaces of their own.
        static bool Sport(float x,float z){
            float u=x+50.95f,v=z-1047.02f;
            if(Mathf.Abs(u*.97732f-v*.21178f)<104&&Mathf.Abs(u*.21178f+v*.97732f)<62)return true;
            u=x-199.43f;v=z-467.5f;
            if(Mathf.Abs(u*.99001f+v*.14103f)<25.5f&&Mathf.Abs(v*.99001f-u*.14103f)<74)return true;
            return x>52&&x<112&&z>1140&&z<1324||x>230&&x<304&&z>440&&z<520;
        }
        // The road along the top of Winsor Dam and its turning circle.
        static void Dam(float x,float z,ref float asphalt){
            if(x<13930||x>14428)return;
            var p=new Vector2(x,z);float apart=90;
            for(int i=1;i<Winsor.Line.Length;i++){
                Vector2 from=Winsor.Line[i-1],along=Winsor.Line[i]-from;
                apart=Mathf.Min(apart,(p-from-along*Mathf.Clamp01(Vector2.Dot(p-from,along)/along.sqrMagnitude)).magnitude);
            }
            float radius=(p-Winsor.Circle).magnitude,edge=Mathf.Min(x<14416?apart-4.58f:90,radius-14.14f);
            if(edge<9)asphalt=Mathf.Min(-edge,radius-1.47f);
        }

        // A point of the square on its two triangles.
        int Add(float x,float z){
            int i=Mathf.Min(47,(int)(x/3)),j=Mathf.Min(47,(int)(z/3));
            float u=x/3-i,v=z/3-j;int k=j*49+i,r=k+1,d=k+49,e=d+1;
            float wa,wr,wd,we;
            if(u+v<=1){wa=1-u-v;wr=u;wd=v;we=0;}else{wa=0;wr=1-v;wd=1-u;we=u+v-1;}
            var m=new Neighborhood.StreetPoint{uv=new Vector2(x/144,z/144)};
            m.p=grid[k].p*wa+grid[r].p*wr+grid[d].p*wd+grid[e].p*we;
            m.normal=(grid[k].normal*wa+grid[r].normal*wr+grid[d].normal*wd+grid[e].normal*we).normalized;
            Vector3 east=(Vector3.right-m.normal*m.normal.x).normalized;
            m.tangent=new Vector4(east.x,east.y,east.z,1);
            points.Add(m);return points.Count-1;
        }
        int Node(int x,int z){ref int at=ref lattice[z*Side+x];if(at<0)at=Add(x*.5f,z*.5f);return at;}
        Point Sample(int x,int z){int k=z*Side+x;return new Point{x=x*.5f,z=z*.5f,a=a[k],c=c[k],g=g[k],at=k};}
        // How far a point is inside one kind: above zero in all three measures.
        static float Inside(in Point p,Kind kind,int test)=>kind switch{
            Kind.Open=>test==0?-p.a:test==1?-p.c:-p.g,
            Kind.Asphalt=>test==0?p.a:test==1?p.a-p.c:p.a-p.g,
            Kind.Concrete=>test==0?p.c:test==1?p.c-p.a:p.c-p.g,
            _=>test==0?p.g:test==1?p.g-p.a:p.g-p.c};
        static Point Cross(Point p,Point q,float vp,float vq){
            // The same end first from both sides of an edge, so that neighbours meet in the same point.
            if(p.x>q.x||p.x==q.x&&p.z>q.z){(p,q)=(q,p);(vp,vq)=(vq,vp);}
            float t=vp/(vp-vq);
            return new Point{x=p.x+(q.x-p.x)*t,z=p.z+(q.z-p.z)*t,a=p.a+(q.a-p.a)*t,c=p.c+(q.c-p.c)*t,g=p.g+(q.g-p.g)*t,at=-1};
        }
        void Triangle(Point p,Point q,Point r){
            for(int kind=0;kind<4;kind++){
                ins.Clear();ins.Add(p);ins.Add(q);ins.Add(r);
                for(int test=0;test<3&&ins.Count>2;test++){
                    outs.Clear();
                    for(int i=0;i<ins.Count;i++){
                        var m=ins[i];var n=ins[(i+1)%ins.Count];
                        float vm=Inside(m,(Kind)kind,test),vn=Inside(n,(Kind)kind,test);
                        if(vm>=0)outs.Add(m);
                        if(vm>0&&vn<0||vm<0&&vn>0)outs.Add(Cross(m,n,vm,vn));
                    }
                    ins.Clear();ins.AddRange(outs);
                }
                if(ins.Count<3)continue;
                var o=ins[0];int first=-1,last=-1;
                for(int i=2;i<ins.Count;i++){
                    var m=ins[i-1];var n=ins[i];
                    if(Mathf.Abs((m.x-o.x)*(n.z-o.z)-(m.z-o.z)*(n.x-o.x))<1e-6f){last=-1;continue;}
                    if(first<0)first=At(o);
                    if(last<0)last=At(m);
                    int next=At(n);
                    faces[kind].Add(first);faces[kind].Add(last);faces[kind].Add(next);last=next;
                }
            }
        }
        int At(in Point p)=>p.at>=0?Node(p.at%Side,p.at/Side):Add(p.x,p.z);
        bool Uniform(int x0,int z0,int size){
            byte kind=surface32[z0*Side+x0];
            for(int z=0;z<=size;z++)for(int x=0;x<=size;x++)if(surface32[(z0+z)*Side+x0+x]!=kind)return false;
            return true;
        }
        // Whether the 1.5 m quad beside this one is cut finely. Over the border nobody knows, and both sides then
        // place every half-metre point, so no gap opens.
        bool Fine(int i,int j)=>(uint)i>=Half||(uint)j>=Half||split[j*Half+i];
        bool Whole(int i,int j)=>(uint)i<48&&(uint)j<48&&whole[j*48+i];
        // Break up the repeated grain of URP Lit asphalt in world space. Six-metre
        // knots fall on existing triangle edges. The same phase at either side
        // of a tile boundary keeps both the albedo and the normal map continuous.
        static float AsphaltShift(int knot,uint seed){
            unchecked{
                uint v=(uint)knot*0x9e3779b9u+seed;
                v^=v>>16;v*=0x7feb352du;v^=v>>15;
                return ((v&65535u)/65535f-.5f)*.84f;
            }
        }
        static float AsphaltAxis(float uv,int first,uint seed){
            float t=uv*24;
            int k=Mathf.FloorToInt(t);
            return Mathf.Lerp(AsphaltShift(first+k,seed),AsphaltShift(first+k+1,seed),t-k)/144f;
        }
        void AsphaltUV(Vector2 origin){
            var asphalt=faces[(int)Kind.Asphalt];
            if(asphalt.Count==0)return;
            // Cut no longer needs its node table. Reuse it as a vertex map.
            // Split only vertices shared with non-asphalt materials.
            int count=points.Count;
            var map=count<=lattice.Length?lattice:new int[count];
            if(map==lattice)Array.Clear(map,0,count);
            for(int i=0;i<faces.Length;i++)if(i!=(int)Kind.Asphalt)
                foreach(int v in faces[i])map[v]=-1;
            int x=Mathf.RoundToInt(origin.x/6),z=Mathf.RoundToInt(origin.y/6);
            for(int j=0;j<asphalt.Count;j++){
                int v=asphalt[j];
                if(map[v]<=0){
                    var p=points[v];
                    // Shift across both axes so the grain can't line up in long rows.
                    float u=AsphaltAxis(p.uv.x,x,1817u),w=AsphaltAxis(p.uv.y,z,912732u);
                    p.uv+=new Vector2(u+.68f*w,w-.68f*u);
                    if(map[v]<0){map[v]=points.Count+1;points.Add(p);}
                    else{map[v]=v+1;points[v]=p;}
                }
                asphalt[j]=map[v]-1;
            }
        }
        void Cut(){
            points.Clear();foreach(var f in faces)f.Clear();
            Array.Fill(lattice,-1);
            for(int j=0;j<Half;j++)for(int i=0;i<Half;i++)split[j*Half+i]=!Uniform(i*3,j*3,3);
            for(int j=0;j<48;j++)for(int i=0;i<48;i++)whole[j*48+i]=Uniform(i*6,j*6,6);
            for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                if(whole[j*48+i]){Fan(i*6,j*6,6);continue;}
                for(int v=0;v<2;v++)for(int u=0;u<2;u++){
                    int x0=i*6+u*3,z0=j*6+v*3;
                    if(!split[(j*2+v)*Half+i*2+u]){Fan(x0,z0,3);continue;}
                    for(int z=z0;z<z0+3;z++)for(int x=x0;x<x0+3;x++){
                        var p=Sample(x,z);var r=Sample(x+1,z);var d=Sample(x,z+1);var e=Sample(x+1,z+1);
                        Triangle(p,r,d);Triangle(d,r,e);
                    }
                }
            }
        }
        // One quad of a single kind: two triangles, or a fan from its middle where a neighbour has more points.
        readonly List<int> ring=new List<int>(28);
        void Fan(int x,int z,int size){
            var f=faces[surface32[z*Side+x]];
            ring.Clear();
            Edge(x,z,1,0,0,-1,size);Edge(x+size,z,0,1,0,0,size);Edge(x+size,z+size,-1,0,0,0,size);Edge(x,z+size,0,-1,-1,0,size);
            if(ring.Count==4){
                f.Add(ring[0]);f.Add(ring[1]);f.Add(ring[3]);f.Add(ring[3]);f.Add(ring[1]);f.Add(ring[2]);
                return;
            }
            int middle=Add((x+size*.5f)*.5f,(z+size*.5f)*.5f);
            for(int i=0;i<ring.Count;i++){f.Add(middle);f.Add(ring[i]);f.Add(ring[(i+1)%ring.Count]);}
        }
        // The points along one side, the far corner left to the next side. ox, oz: from a side to the quad beyond it.
        void Edge(int x,int z,int dx,int dz,int ox,int oz,int size){
            for(int s=0;s<size;s+=3){
                // The lower corner of this 1.5 m stretch, then the quad on the other side of it.
                int lx=Mathf.Min(x+dx*s,x+dx*(s+3)),lz=Mathf.Min(z+dz*s,z+dz*(s+3));
                int i=lx/3+(dz!=0?ox:0),j=lz/3+(dx!=0?oz:0);
                bool outside=lx+(dz!=0?ox:0)<0||lz+(dx!=0?oz:0)<0||i>=Half||j>=Half;
                if(s==0||outside||!Whole(i/2,j/2))ring.Add(Node(x+dx*s,z+dz*s));
                if(outside||Fine(i,j)){ring.Add(Node(x+dx*(s+1),z+dz*(s+1)));ring.Add(Node(x+dx*(s+2),z+dz*(s+2)));}
            }
        }
    }

    public sealed partial class Neighborhood
    {
        Material[] groundLooks;                         // open ground, asphalt, concrete, gravel
        Material[] paving32,dryGround32;
        MaterialPropertyBlock groundLayers;
        Texture2D groundSoil,groundSand;
        Color groundWet=Color.white;                    // how much rain darkens the ground; the plants on it follow
        float groundWorst,groundTotal;
        int groundSquares;
        static readonly string[] groundNames={"Turf","Asphalt","Concrete","Gravel"};

        internal volatile float floorForms43=1;
        internal float floorTone43=1;
        Vector4 LeafTone43()=>Vector4.Lerp(new Vector4(.66f,.66f,.70f,1),new Vector4(.43f,.53f,.65f,1),floorTone43);
#if AMHERST_TESTS
        // Terrain Lit takes its mix from a texture. Repaint only on an explicit live order.
        internal void PaintFloor43(float forms,float tone){
            bool repaint=forms!=floorForms43;
            floorForms43=forms;floorTone43=tone;
            groundLayers.SetVector("_DiffuseRemapScale2",LeafTone43());
            var props=new MaterialPropertyBlock();
            var cut=repaint?new GroundCut():null;
            foreach(var block in active.Values){
                if(!block.cover)continue;
                var view=block.root.transform.Find("Ground").GetComponent<MeshRenderer>();
                view.GetPropertyBlock(props,0);
                props.SetVector("_DiffuseRemapScale2",LeafTone43());
                if(repaint){
                    var origin=WorldData.Origin(block.tile.cell);
                    cut.Classify(GroundSources43(block.tile),origin);
                    RootField43(block,origin);
                    ShadeRoots(cut.cover);
                    Destroy(block.cover);
                    block.cover=Control43(cut.cover);
                    props.SetTexture("_Control",block.cover);
                }
                view.SetPropertyBlock(props,0);
            }
        }
#endif
        static Texture2D Control43(Color32[] weights){
            var map=new Texture2D(GroundCut.Side,GroundCut.Side,TextureFormat.RGBA32,true,true){name="Ground control",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            map.SetPixelData(weights,0);map.Apply(true,true);
            return map;
        }
        internal bool Roadside125Open(Vector2 p)=>!MownField(p)&&!NorthGround(p)&&!InsideIsland(p)&&
            !HandPaved(p,.4f)&&Lots10Walk(p,0,0)==0&&!RiverOpening(p)&&Data.lakes.Distance(p)<-.6f;

        GroundCut.Sources GroundSources43(WorldData.Tile tile){
            shoulders.TryGetValue(tile.cell,out var shoulder);
            return new GroundCut.Sources{forms=floorForms43,roadside125Town=this,plants147Tile=tile,pixels=FitBendEdge(tile),fields=tile.fields,loose=tile.loose,survey=tile.ground,lots=tile.aprons,walks=tile.walkField,
                // The Mill Street square has never shown its garden beds.
                mown=tile.cell==millBridge?null:tile.garden?.bed,shoulder=shoulder,trails=trailMap,beds=yardBeds,bank=tile.bank,
                view133Approach=cutoff,view133Rails=shoreProps};
        }
        // On a reading thread, once the pages of the square are in.
        void CutGround(WorldData.Tile tile,Vector2 origin,ReadBuffers packet){
            packet.cut.Build(GroundSources43(tile),tile,origin,packet.grid,this);
            if(!Valley.Headless)packet.cut.Wear39(Data,tile,origin);
        }
        static readonly VertexAttributeDescriptor[] pavingLayout39={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1)
        };
        void LayGround(Block block,Vector2 origin){
            var packet=block.tile.scratch;var cut=packet.cut;
#if AMHERST_TESTS
            // A live order may have arrived while the worker was cutting this tile.
            if(cut.painted43!=floorForms43)cut.Classify(GroundSources43(block.tile),origin);
#endif
            ShadeRoots(cut.cover);
            long start=Load13.Begin();
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
#if AMHERST_TESTS
            int flight233GC=GC.CollectionCount(0);
            Load13.Hitch130Begin(Load13.Flight233Paving);
#endif
            var mesh=block.paving=new Mesh{name="Ground",indexFormat=IndexFormat.UInt32,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertexBufferParams(cut.points.Count,pavingLayout39);
            mesh.SetVertexBufferData(cut.points,0,0,cut.points.Count,0,flags);
            mesh.SetVertexBufferData(cut.wear39,0,0,cut.points.Count,1,flags);
            // One allocation for the entire buffer instead of resizing after each material.
            mesh.SetIndexBufferParams(cut.indexCount36,IndexFormat.UInt32);
            var looks=new Material[cut.parts36];
            for(int k=0,part=0;k<cut.faces.Length;k++){
                var faces=cut.faces[k];
                if(faces.Count==0)continue;
                mesh.SetIndexBufferData(faces,0,cut.ranges36[part].indexStart,faces.Count,flags);
                looks[part++]=paving32[k];
            }
            mesh.SetSubMeshes(cut.ranges36,0,cut.parts36,flags);
            mesh.bounds=packet.gridBounds;
#if AMHERST_TESTS
            Load13.Hitch130End(Load13.Flight233Paving);
#endif
#if AMHERST_TESTS
            if(GC.CollectionCount(0)!=flight233GC)Hitch36.Current?.Flight233Collection("buffers");
            flight233GC=GC.CollectionCount(0);
            Load13.Hitch130Begin(Load13.Flight233Renderer);
#endif
            var view=Make(block.root.transform,"Ground",mesh,looks[0]).GetComponent<MeshRenderer>();
            view.sharedMaterials=looks;view.shadowCastingMode=ShadowCastingMode.Off;
#if AMHERST_TESTS
            Load13.Hitch130End(Load13.Flight233Renderer);
            if(GC.CollectionCount(0)!=flight233GC)Hitch36.Current?.Flight233Collection("renderer");
#endif
#if AMHERST_TESTS
            View132Upload(cut,block);
#endif

            Load13.Next(Load13.GroundMesh,ref start);
            block.tint=new Texture2D(288,288,TextureFormat.RGBA32,true,false){name="Ground tint",wrapMode=TextureWrapMode.Clamp};
            block.tint.SetPixelData(cut.tint,0);block.tint.Apply(true,true);
            if(cut.faces[0].Count>0){
                block.cover=Control43(cut.cover);
                groundLayers.SetTexture("_Control",block.cover);
                groundLayers.SetTexture("_Splat3",cut.beach?groundSand:groundSoil);
                groundLayers.SetVector("_DiffuseRemapScale3",(cut.beach?new Vector4(2.4f,2.7f,3.2f,1):new Vector4(.74f,.76f,.83f,1)));
                view.SetPropertyBlock(groundLayers,0);
            }
            Load13.End(Load13.GroundMaps,start);
            groundWorst=Mathf.Max(groundWorst,cut.took);groundTotal+=cut.took;
            if(++groundSquares%49==0)Debug.Log(FormattableString.Invariant(
                $"AMHERST ground {groundSquares} squares cut off the main thread, mean {groundTotal/groundSquares:F1} ms, worst {groundWorst:F1} ms, last {cut.points.Count} points"));
        }
        // Leaves gather and grass thins at the foot of trees and shrubs.
        void ShadeRoots(Color32[] cover){
            float strength=floorForms43;
            for(int z=0;z<288;z++)for(int x=0;x<288;x++){
                int root=contactField[z*288+x];
                if(root<8)continue;
                ref var w=ref cover[z*GroundCut.Side+x];
                // Preserve canopy shade and deepen the litter at the trunk.
                int sum=w.r+w.g+w.b+w.a;
                int light=255-(int)(strength*(255-sum+root*.21f));
                int keep=255-root*180/255;
                w.r=(byte)(w.r*keep/255);w.g=(byte)(w.g*keep/255);w.a=(byte)(w.a*keep/255);
                w.b=(byte)Mathf.Clamp(light-w.r-w.g-w.a,0,255);
            }
        }
        Texture2D scars39;
        Shader walkShader39;
        static readonly int[] walks39={12,19,22,30};
        int level39=-1;

        void Finish39(Material material,Shader graph,string label){
            material.shader=graph;
            material.name="Road39"+label;
            material.SetTexture("_ScarsMap",scars39);
            material.SetFloat("_Visible",QualitySettings.GetQualityLevel()==0?0:1);
        }

        // Raised walks load after the ground. Their materials also serve the far meshes.
        void Quality39(){
            if(Valley.Headless)return;
            int level=QualitySettings.GetQualityLevel();
            if(level39==level)return;
            if(level39<0){
                foreach(int k in walks39)Finish39(fronts[k],walkShader39,"Walk"+k);
                fronts[19].SetFloat("_View133Curb",1);
            }
            level39=level;
            float visible=level==0?0:1;
            paving32[1].SetFloat("_Visible",visible);
            paving32[2].SetFloat("_Visible",visible);
            foreach(int k in walks39)fronts[k].SetFloat("_Visible",visible);
        }

        // The four open layers, as a Terrain hands them to its shader.
        void InitGround(){
            ReadBendEdge();
            groundLooks=new Material[4];
            paving32=new Material[4];
            dryGround32=new Material[4];
            for(int k=0;k<4;k++){
                var dry=dryGround32[k]=Resources.Load<Material>("GroundLayers/"+groundNames[k]);
                groundLooks[k]=new Material(dry);
                // The garage shell and Mill Street mesh keep their own rain response.
                paving32[k]=k==1||k==2?new Material(dry):groundLooks[k];
            }
            if(!Valley.Headless){
                scars39=Resources.Load<Texture2D>("GroundLayers/Scars39");
                walkShader39=Resources.Load<Shader>("GroundLayers/Walk39");
                Finish39(paving32[1],Resources.Load<Shader>("GroundLayers/Road39"),"Asphalt");
                Finish39(paving32[2],Resources.Load<Shader>("GroundLayers/Slab39"),"Concrete");
            }
            Texture2D grass=Resources.Load<Texture2D>("leafy_grass"),bumps=Resources.Load<Texture2D>("GroundLayers/turf_normal");
            groundSoil=groundSand=Resources.Load<Texture2D>("forest_ground_04");
            Shader.SetGlobalTexture("_GroundGrass",grass);      // the blades of YardCover.hlsl
            var looks=new[]{grass,grass,Resources.Load<Texture2D>("forest_leaves_32"),groundSoil};
            looks[2].anisoLevel=8;
            var colours=new[]{new Vector4(.32f,.54f,.44f,1),new Vector4(.5f,.62f,.62f,1),LeafTone43(),new Vector4(.74f,.76f,.83f,1)};
            // Coprime repeats meet at the page boundary instead of every 7.2 meters.
            float[] tiles={1.8f,144f/61,3f,2.4f},smooth={.07f,.07f,.08f,.1f},bump={.8f,.8f,.5f,.5f};
            var b=groundLayers=new MaterialPropertyBlock();
            for(int k=0;k<4;k++){
                b.SetTexture("_Splat"+k,looks[k]);b.SetTexture("_Normal"+k,bumps);
                b.SetVector($"_Splat{k}_ST",new Vector4(144/tiles[k],144/tiles[k],0,0));
                b.SetVector("_DiffuseRemapScale"+k,colours[k]);
                b.SetFloat("_NormalScale"+k,bump[k]);b.SetFloat("_Metallic"+k,0);
                b.SetFloat("_Smoothness"+k,smooth[k]);b.SetFloat("_SmoothnessSource"+k,2);      // a constant
                b.SetFloat("_DiffuseHasAlpha"+k,0);b.SetFloat("_LayerHasMask"+k,0);
                b.SetVector("_MaskMapRemapOffset"+k,new Vector4(0,1,0,0));b.SetVector("_MaskMapRemapScale"+k,Vector4.zero);
            }
            b.SetFloat("_NumLayersCount",4);
        }
        int day155Step;
        internal void Day155Road(float noon){
            int step=Mathf.RoundToInt(noon*32);
            if(step==day155Step||dryGround32==null||damp<0)return;
            day155Step=step;
            Day155Tint(damp);
            day155Paint.SetPixel(2,0,Day155Edge(step/32f));
            day155Paint.Apply(false);
        }
        void Day155Tint(float wet){
            // Road39 and Lit share the same grain. Wear changes brightness alone.
            float noon=day155Step/32f;
            var tint=Color.Lerp(Color.white,new Color(1,1.034f,.969f),noon);
            var asphalt=dryGround32[1].GetColor("_BaseColor")*tint;
            groundLooks[1].SetColor("_BaseColor",asphalt*groundWet);
            paving32[1].SetColor("_BaseColor",asphalt*Color.Lerp(Color.white,new Color(.50f,.53f,.57f),wet));
            asphaltWork.SetColor("_BaseColor",tint*Color.Lerp(Color.white,new Color(.58f,.61f,.65f),wet));
            fronts[30].SetColor("_BaseColor",Color.Lerp(new Color(.98f,.99f,1.024f),new Color(1,1,.98f),noon)*(1.08f-.48f*wet));
            fronts[8].SetColor("_BaseColor",Color.Lerp(new Color(.86f,.98f,1.13f),new Color(.96f,.98f,.97f),noon)*(1.12f-.47f*wet));
        }
        // Rain softens the paving normals for longer reflections without puddles.
        void WetGround(float wet){
            if(stripes39)stripes39.SetFloat("_Smoothness",.31f+wet*.32f);
            groundWet=Color.Lerp(Color.white,new Color(.66f,.70f,.74f),wet);
            Day155Tint(wet);
            for(int k=1;k<4;k++){
                var dry=dryGround32[k];
                float smooth=dry.GetFloat("_Smoothness");
                if(k!=1){
                    var color=dry.GetColor("_BaseColor")*groundWet;
                    groundLooks[k].SetColor("_BaseColor",color);
                    if(k==2)paving32[k].SetColor("_BaseColor",color);
                }
                groundLooks[k].SetFloat("_Smoothness",Mathf.Lerp(smooth,k==3?.3f:.55f,wet));
                if(k==3)continue;
                paving32[k].SetFloat("_Smoothness",Mathf.Lerp(smooth,k==1?.86f:.68f,wet));
                paving32[k].SetFloat("_BumpScale",Mathf.Lerp(dry.GetFloat("_BumpScale"),k==1?.08f:.14f,wet));
            }
        }
        void ReleaseGround(){
            if(groundLooks==null)return;
            foreach(var look in groundLooks)Destroy(look);
            Destroy(paving32[1]);Destroy(paving32[2]);
        }
    }
}
