using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;
using static Amherst.Streets;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        sealed class SignalLamp {
            public Matrix4x4 pose;
            public Approach approach;
            public int color;
            public MeshRenderer u5Renderer;
            public bool u5Lit;
        }
        readonly Dictionary<int,Mesh> plates=new Dictionary<int,Mesh>();
        readonly Mesh[] solids=new Mesh[3];
        Material stripes39;
        Texture2D day155Paint;
        Material metal,black,print,stripeFinish;
        readonly Material[] lamps=new Material[3];
        Material Solid(Color color,float gloss=.34f){
            var m=Lit(Texture2D.whiteTexture,gloss);
            m.SetColor("_BaseColor",color.linear);return m;
        }
        void InitRoads(){
            LoadSignals();
            // Pigment colour from the palette in UV0.
            // Keep the dusty edge independent of matching colors on buildings.
            day155Paint=new Texture2D(4,1,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Point};
            day155Paint.SetPixel(0,0,new Color32(197,197,180,255));
            day155Paint.SetPixel(1,0,new Color32(213,148,41,255));
            day155Paint.SetPixel(2,0,Day155Edge(0));
            day155Paint.SetPixel(3,0,new Color32(164,156,139,255));
            day155Paint.Apply(false);
            stripeFinish=Lit(day155Paint,.3f);
            // Garage and lot paint has no lane survey.
            if(!Valley.Headless){
                stripes39=new Material(Resources.Load<Shader>("GroundLayers/Stripe39")){name="Stripe39"};
                stripes39.SetTexture("_BaseMap",day155Paint);
                stripes39.SetFloat("_Smoothness",.3f);
            }
            print=Lit(Resources.Load<Texture2D>("RoadPlates"),.21f);
            metal=Solid(new Color(.51f,.52f,.51f),.5f);
            black=Solid(new Color(.087f,.094f,.088f));
            MakeLenses();
            for(int i=0;i<2;i++){
                var primitive=GameObject.CreatePrimitive(i==0?PrimitiveType.Cube:PrimitiveType.Cylinder);
                solids[i]=primitive.GetComponent<MeshFilter>().sharedMesh;
                primitive.SetActive(false);Destroy(primitive);
            }
        }
        void ReleaseRoads(){
            ReleaseSignals();
            Destroy(day155Paint);
            Destroy(stripes39);Destroy(print);Destroy(stripeFinish);Destroy(metal);Destroy(black);Destroy(unlitLens);Destroy(lensGrid);Destroy(solids[2]);
            foreach(var l in lamps)Destroy(l);
            foreach(var sign in plates.Values)Destroy(sign);
        }
        Mesh Face(int id){
            if(plates.TryGetValue(id,out var found))return found;
            int n=id==0?8:id==1?3:4;
            var pts=new List<Vector3>{Vector3.zero};
            var uv=new List<Vector2>();var tris=new List<int>();
            for(int j=0;j<n;j++){
                float theta=Mathf.PI*((j*2+1f)/n);
                if(id==1)pts.Add(new Vector3(j==0?-.5f:j==1?.5f:0,j==2?-.5f:.5f,0));
                else pts.Add(new Vector3(Mathf.Cos(theta),Mathf.Sin(theta),0)*(.5f/Mathf.Cos(Mathf.PI/n)));
                tris.Add(0);tris.Add((j+1)%n+1);tris.Add(j+1);
            }
            foreach(var p in pts)uv.Add(new Vector2((id%4+.5f+p.x*.989f)*.25f,1-(id/4+.5f-p.y*.989f)*.25f));
            var m=new Mesh();m.SetVertices(pts);m.SetUVs(0,uv);m.SetTriangles(tris,0);
            m.RecalculateNormals();m.RecalculateBounds();plates[id]=m;return m;
        }
        static long Sign30Key(Vector3 p)=>Homecoming.Key30(new Vector2(p.x,-p.z),Solid8Source.Post);
        Transform Frame(Transform parent,Vector3 p,Vector2 f){
            var root=new GameObject("Road control").transform;root.SetParent(parent,false);
            if(Broken30!=null&&Broken30.broken.Contains(Sign30Key(p)))root.gameObject.SetActive(false);
            root.SetPositionAndRotation(p,Quaternion.LookRotation(new Vector3(f.x,0,-f.y)));return root;
        }
        Block fitting;
        void Shape(Transform parent,int id,Material surface,float x,float y,float z,float w,float h,float d,bool crossbar=false){
            var rot=crossbar?Quaternion.Euler(0,0,90):Quaternion.identity;
            var pose=parent.localToWorldMatrix*Matrix4x4.TRS(new Vector3(x,y,z),rot,new Vector3(w,id==1?h*.5f:h,d));
            fitting.Add(id==1?-1:surface==metal?-2:-3,pose);
        }
        // Posts, arms and cables (-1 and -2 metal, -3 black; -1 round) as ordinary renderers under the block's root. The
        // poses stay in elements for SolidWorld, which takes a struck one out through PropGone18. Signal heads, lenses and
        // walk signs stand in SignalHardware.cs.
        Solid18.Part StandHardware18(Block block,int id,List<Matrix4x4> poses){
            var mesh=solids[id==-1?1:0];var surface=id==-3?black:metal;
            return Solid18.Load(block.root.transform,"Road hardware",poses.Count,(home,i)=>{
                var go=Solid18.Stand(home,"Hardware",mesh,surface,poses[i],ShadowCastingMode.On).gameObject;
                if(id!=-3&&Broken30!=null&&Broken30.broken.Contains(Sign30Key(poses[i].GetPosition())))go.SetActive(false);
                return go;
            });
        }
        void Plate(Transform parent,int id,float y,float width,float height){
            var go=Make(parent,"Plate",Face(id),print);
            go.transform.localPosition=new Vector3(0,y,-.085f);
            go.transform.localScale=new Vector3(width,height,1);
            var back=Make(parent,"Back",Face(id),metal);
            back.transform.localScale=go.transform.localScale;back.transform.localPosition=new Vector3(0,y,-.066f);
        }
        static Vector2 CableBase(Approach a)=>a.point+a.forward*a.span+new Vector2(-a.forward.y,a.forward.x)*a.reach;
        float CableHeight(Approach a)=>Mathf.Max(7.21f,Data.Height(a.point+a.forward*a.span)-Data.Height(CableBase(a))+7.38f);
        void Cord(Transform mast,Vector3 a,Vector3 b,float diameter){
            var pose=Matrix4x4.TRS((a+b)*.5f,Quaternion.LookRotation(b-a),new Vector3(diameter,diameter,(b-a).magnitude+.01f));
            fitting.Add(-3,mast.localToWorldMatrix*pose);
        }
        // The historic downtown poles are part of the streetscape mesh.
        // Heads on opposite curbs share the same live traffic approach.
        void SideSignal(Transform parent,Approach bar,Vector2 point,float hand){
            var t=Frame(parent,Data.World(point),bar.forward);
            float x=hand*.512f;
            for(int j=0;j<2;j++)Shape(t,0,black,x*.5f,3.195f+j*.974f,.09f,.533f,.062f,.08f);
            Head(t,bar,new Vector3(x,3.681f,0),true);
        }
        internal sealed class PaintData {
            public int count;
            public Vector3[] p,normals;
            public Vector4[] tangents;
            public Vector2[] uv,grit;
            internal Color32[] wear39;
            public int[] faces;
            public PaintData(int n){
                p=new Vector3[n];normals=new Vector3[n];uv=new Vector2[n];grit=new Vector2[n];
                tangents=new Vector4[n];faces=new int[n];
                for(int i=0;i<n;i++){faces[i]=i;tangents[i]=new Vector4(1,0,0,1);}
            }
        }
        // A loan lasts through Mesh.UploadMeshData, including delayed jobs.
        // Exceptional intersections get their own storage, never retained.
        internal sealed class StripeStaging {
            internal const int Limit=12288;
            internal readonly byte[] raw=new byte[Limit/3*13];
            internal PaintData cached;
            internal int hits,reads;
            internal long avoided;
            internal PaintData Get(int n){
                reads++;
                if(n>Limit)return new PaintData(n);
                if(cached==null)cached=new PaintData(Limit);
                else {hits++;avoided+=60L*n+13L*(n/3);}
                return cached;
            }
        }
        // The same 49 x 49 ground nodes already belong to this reader.
        // Only markings extending past its boundary require new samples.
        static Vector2 PaintUV(int kind)=>new Vector2((kind+.5f)/4,.5f);
        static Color32 Day155Edge(float noon)=>Color32.Lerp(new Color32(90,82,82,255),new Color32(70,70,68,255),noon);
        internal static PaintData DecodePaint(ReadOnlySpan<byte> raw,Vector2Int cell,WorldData data,
            StripeStaging packet=null,Vector3[] terrain=null){
            if(raw.IsEmpty)return null;
            if(raw.Length%13!=0)throw new System.IO.InvalidDataException("Incomplete paint tile");
            int n=raw.Length/13*3;
            var output=packet?.Get(n)??new PaintData(n);
            output.count=n;
            var p=output.p;var uv=output.uv;var grit=output.grit;
            var origin=Origin(cell);
            // Exact piecewise planar height on the same diagonal as the
            // rendered road, including at the boundary of two tiles.
            for(int i=0,k=0;i<n;){
                int kind=raw[k++];
                Vector2 swatch=PaintUV(kind);
                for(int t=0;t<3;t++,i++){
                    float x=(raw[k]+256*raw[k+1])*.0025f-4,z=(raw[k+2]+256*raw[k+3])*.0025f-4;k+=4;
                    int col=Mathf.FloorToInt(x/3),row=Mathf.FloorToInt(z/3);
                    float u=x/3-col,v=z/3-row;
                    bool top=u+v>1;
                    float a,b,c;
                    if(terrain!=null&&(uint)col<48&&(uint)row<48){
                        int at=col+row*49;
                        a=terrain[at+1].y;b=terrain[at+49].y;c=terrain[at+(top?50:0)].y;
                    }else{
                        Vector2 corner=origin+new Vector2(col*3,row*3);
                        a=data.Height(corner+Vector2.right*3);b=data.Height(corner+Vector2.up*3);
                        c=data.Height(top?corner+Vector2.one*3:corner);
                    }
                    float y=top?a*(1-v)+b*(1-u)+c*(u+v-1):a*u+b*v+c*(1-u-v);
                    p[i]=new Vector3(origin.x+x,y+(kind==3?.05f:kind==2&&PaintClean.On?.012f-PaintClean.StripDrop:.012f),-origin.y-z);
                    uv[i]=swatch;grit[i]=new Vector2(x/Size,z/Size);
                }
            }
            var normals=output.normals;
            for(int i=0;i<n;i+=3){
                Vector3 normal=Vector3.Cross(p[i+1]-p[i],p[i+2]-p[i]);
                float len=normal.magnitude;
                normals[i]=normals[i+1]=normals[i+2]=len>0?normal/len:Vector3.up;
            }
            return output;
        }
        void AttachRoads(Block block){
            fitting=block;
            var tile=block.tile;
            var area=Data.controls.Get(tile.cell);
            if(area==null)return;
            Transform parent=block.root.transform;
            foreach(var s in area.buttons)Corner(parent,s);
            var buffers=tile.paint;
            if(buffers!=null&&!Valley.Headless){
                int n=buffers.count;
                var paintMesh=block.striping=new Mesh{indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                paintMesh.SetVertices(buffers.p,0,n);
                paintMesh.SetUVs(0,buffers.uv,0,n);paintMesh.SetColors(buffers.wear39,0,n);
                paintMesh.SetTangents(buffers.tangents,0,n);paintMesh.SetNormals(buffers.normals,0,n);
                paintMesh.SetTriangles(buffers.faces,0,n,0,true);
                paintMesh.UploadMeshData(true);
                Make(parent,"Pavement markings",paintMesh,stripes39).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                tile.paint=null;
            }
            foreach(var a in area.streets){
                var point=ReadPair(a,0);
                var pole=Frame(parent,Data.World(point),Vector2.up);
                Shape(pole,1,metal,0,1.52f,0,.075f,3.23f,.075f);
                for(int i=0;i<2;i++){
                    string name=(string)a[6+i];
                    if(!signIndex.ContainsKey(name))continue;
                    var d=ReadPair(a,2+i*2);
                    var axis=Frame(parent,Data.World(point,2.57f+.34f*i),new Vector2(-d.y,d.x));
                    float w=Mathf.Clamp(name.Length*.121f,1.39f,2.63f);
                    Shape(axis,0,metal,0,0,0,w,.313f,.079f);
                    for(int s=-1;s<=1;s+=2){
                        var board=Label(name,axis,w,.305f);
                        board.localPosition=Vector3.forward*(s*.045f);
                        board.localRotation=Quaternion.Euler(0,s>0?180:0,0);
                    }
                }
            }
            long previousPost=-1;
            foreach(var a in area.limits){
                var t=Frame(parent,Data.World(ReadPair(a,0)),ReadPair(a,2));
                long post=a.Count>5?(long)a[5]:0;
                if(post==0||post!=previousPost)Shape(t,0,metal,0,1.27f,0,.072f,2.77f,.067f);
                previousPost=post;
                Plate(t,(int)a[4]/5+1,2.27f,.722f,.925f);
            }
            foreach(var a in area.oneWay){
                int id=(int)a[4];
                var t=Frame(parent,Data.World(ReadPair(a,0)),ReadPair(a,2));
                Shape(t,0,metal,0,1.27f,0,.072f,2.77f,.067f);
                if(id==13)Plate(t,id,2.48f,.813f,.813f);
                else Plate(t,id,2.38f,1.175f,.416f);
            }
            foreach(var bar in area.bars){
                var f=bar.forward;var s=new Vector2(-f.y,f.x);
                if(bar.kind!=3){
                    var q=bar.PostBase;
                    var t=Frame(parent,Data.World(q),f);
                    Shape(t,0,metal,0,1.33f,0,.084f,2.92f,.061f);
                    if(bar.kind==1){
                        Plate(t,0,2.49f,.813f,.813f);
                        if(bar.allWay)Plate(t,2,1.92f,.637f,.22f);
                    }else{
                        Plate(t,1,2.45f,.967f,.85f);
                        if(bar.companion is Vector2 opposite){
                            var second=Frame(parent,Data.World(opposite),f);
                            Shape(second,0,metal,0,1.33f,0,.084f,2.92f,.061f);
                            Plate(second,1,2.45f,.967f,.85f);
                        }
                    }
                }else{
                    if(bar.companion is Vector2 otherPost){
                        SideSignal(parent,bar,CableBase(bar),-1);
                        SideSignal(parent,bar,otherPost,1);
                        continue;
                    }
                    var q=bar.point+f*bar.span;
                    float span=bar.reach;
                    var post=bar.PostBase;
                    if(bar.surveyBase.HasValue){
                        // Local +X is geographic right. Keep the heads over
                        // their lanes and sample grade at the new arm station.
                        var right=s.normalized;
                        span=Vector2.Dot(post-bar.point,right);
                        q=post-right*span;
                    }
                    Vector3 ground=Data.World(post);
                    var mast=Frame(parent,ground,f);
                    bool wire=bar.EastmanCable;
                    float h=wire?CableHeight(bar):Mathf.Max(6.76f,Data.Height(q)-ground.y+6.93f);
                    Shape(mast,1,metal,0,h/2,0,.198f,h+.46f,.198f);
                    block.Add(Footing,mast.localToWorldMatrix);
                    if(!wire)block.Add(Bracket,mast.localToWorldMatrix*Matrix4x4.Translate(Vector3.up*h));
                    bool twoWay=Data.controls.direction[bar.road]==0;
                    float length=span+bar.ArmExtra(twoWay);
                    Vector3 far=default;
                    Vector3 Mount(float x){
                        if(!wire)return new Vector3(x,h,0);
                        float t=x/far.x;
                        return new Vector3(x,Mathf.Lerp(h,far.y,t)-1.77f*t*(1-t),far.z*t);
                    }
                    if(wire){
                        // Use the neighbouring approach's actual mast, including
                        // terrain height. One suspended span per side of the box.
                        var other=area.bars.Find(a=>a.source==bar.source&&Vector2.Dot(a.forward,-s)>.83f);
                        if(other==null)throw new InvalidOperationException("Missing adjacent Eastman mast");
                        far=mast.InverseTransformPoint(Data.World(CableBase(other),CableHeight(other)));
                        if(far.x> -length)throw new InvalidOperationException("Short Eastman cable");
                        for(int j=0;j<12;j++){
                            Vector3 a=Mount(far.x*j/12),b=Mount(far.x*(j+1)/12);
                            Cord(mast,a,b,.037f);
                            Cord(mast,a-Vector3.up*.34f,b-Vector3.up*.34f,.022f);
                        }
                        if(bar.phase==0){
                            string road=bar.forward.y<0?"Eastman Lane":"Tillson Farm Road";
                            if(signIndex.ContainsKey(road)){
                                var p=Mount(-span-1.87f);
                                Shape(mast,0,metal,p.x,p.y-.457f,p.z-.105f,2.634f,.488f,.057f);
                                Shape(mast,0,metal,p.x,p.y-.14f,p.z,.074f,.32f,.074f);
                                var blade=Label(road,mast,2.61f,.47f);
                                blade.localPosition=p+new Vector3(0,-.457f,-.15f);
                            }
                        }
                    }else Shape(mast,1,metal,-length/2,h,0,.134f,length,.134f,true);
                    for(int j=0;j<2;j++){
                        float u=-length+.47f+j*bar.HeadSpacing(twoWay);
                        var pin=Mount(u);
                        block.Add(Hanger,mast.localToWorldMatrix*Matrix4x4.Translate(pin));
                        Head(mast,bar,pin+new Vector3(0,-.865f,0),false);
                    }
                }
            }
        }
        public float RoadTime {get;private set;}
        public void TickRoads(float dt){
            RoadTime+=dt;
            if(Valley.Headless)return;
            foreach(var block in active.Values)
                foreach(var lamp in block.lights)U5UpdateLens(lamp);
        }
    }
}
