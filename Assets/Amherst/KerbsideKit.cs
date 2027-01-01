using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Imported street furniture, plus the shared paint atlas and pumpkin builder.
    internal static class KerbsideKit
    {
        public enum Kind{
            Hydrant,Mailbox,CollectionBox,BinGrey,BinBlue,Crate,Bench,LitterBin,Meter,BikeRack,Bollard,
            Planter,NewsRed,NewsYellow,Cabinet,CafeSet,AFrame,Pumpkins,CornStalks,HoseReel,LawnChair,Firewood,Count
        }
        // radius: clearance circle on the ground. reach: draw distance in metres. loose: a car could knock it over.
        public static readonly (string name,float radius,float reach,bool loose)[] Info={
            ("hydrant",.22f,105,false),("mailbox",.26f,110,true),("collectionbox",.38f,120,false),("bin",.42f,115,true),
            ("recyclebin",.42f,115,true),("crate",.3f,70,true),("bench",.72f,120,false),("litterbin",.34f,110,true),
            ("meter",.14f,85,false),("bikerack",.85f,100,false),("bollard",.1f,80,false),("planter",.6f,110,false),
            ("newsbox",.3f,85,true),("newsboxy",.3f,85,true),("cabinet",.6f,120,false),("cafeset",.72f,90,true),
            ("aframe",.32f,70,true),("pumpkins",.34f,75,true),("cornstalks",.3f,100,true),("hosereel",.3f,55,true),
            ("lawnchair",.45f,80,true),("firewood",.7f,90,false)
        };
        const int Cols=8,Rows=4,TilePx=64;
        internal enum Paint{
            Red,Silver,Iron,Black,MailBlue,MailDark,FlagRed,Wood,OldWood,BinGreen,BinBlue,BinLid,Rubber,Concrete,Soil,Orange,
            Purple,Leaf,NewsRed,NewsYellow,Newsprint,Glass,Cabinet,Pumpkin,Straw,Hose,ChairTeal,White,Chalk,MeterFace,BikeRed,Bark
        }
        static readonly Color32[] Colors={
            C(176,42,32),C(172,176,178),C(52,55,57),C(30,30,32),C(36,70,132),C(40,58,50),C(200,38,30),C(148,104,64),
            C(122,104,84),C(52,78,58),C(40,94,140),C(96,100,100),C(34,34,35),C(160,156,146),C(72,54,40),C(214,118,26),
            C(122,68,138),C(70,112,46),C(150,40,36),C(214,170,36),C(206,202,190),C(34,46,54),C(100,116,100),C(218,112,24),
            C(186,156,92),C(54,126,66),C(58,122,124),C(214,212,204),C(38,46,42),C(196,204,190),C(170,48,40),C(108,78,52)
        };
        static Color32 C(int r,int g,int b)=>new Color32((byte)r,(byte)g,(byte)b,255);

        public static Texture2D Atlas(){
            var tex=new Texture2D(Cols*TilePx,Rows*TilePx,TextureFormat.RGBA32,true,false){
                name="KerbsideAtlas",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            var px=new Color32[tex.width*tex.height];
            for(int t=0;t<Cols*Rows;t++){
                var paint=(Paint)t;
                for(int y=0;y<TilePx;y++)for(int x=0;x<TilePx;x++){
                    float u=x/(TilePx-1f),v=y/(TilePx-1f);
                    float shade=Mathf.Lerp(.62f,1.04f,Mathf.SmoothStep(0,1,v*1.7f));
                    float grain=(Valley.Hash01(x+t*97,y)-.5f)*.1f+(Mathf.PerlinNoise(x*.11f+t*3.1f,y*.11f)-.5f)*.16f;
                    var c=(Color)Colors[t];
                    switch(paint){
                        case Paint.Wood:case Paint.OldWood:case Paint.Bark:
                            grain+=(Mathf.PerlinNoise(x*.04f,y*.5f+t)-.5f)*.5f;break;
                        case Paint.Concrete:grain*=1.8f;break;
                        case Paint.Cabinet:if(v>.5f&&v<.82f&&(y%5)<2&&u>.2f&&u<.8f)grain-=.4f;break;
                        case Paint.Pumpkin:grain+=Mathf.Abs(Mathf.Sin(u*Mathf.PI*7))*.22f-.14f;break;
                        case Paint.Straw:grain+=(Mathf.PerlinNoise(x*.6f,y*.05f)-.5f)*.55f;break;
                        case Paint.Newsprint:
                            if(y>48&&y<57&&x>5&&x<59)c*=.25f;
                            else if(y<44&&(y%5)<2&&x>5&&x<59&&(x<30||x>34))c*=.55f;
                            break;
                        case Paint.Chalk:
                            if(x>7&&x<57&&y>7&&y<57&&(y%11)<3&&Valley.Hash01(x/3,y/11)<.6f)c=new Color(.82f,.84f,.8f);
                            break;
                        case Paint.MeterFace:{
                            float dx=u-.5f,dy=v-.6f,d=Mathf.Sqrt(dx*dx+dy*dy);
                            if(d<.3f&&d>.26f)c*=.3f;
                            if(Mathf.Abs(dx)<.025f&&dy>0&&dy<.22f)c=new Color(.7f,.1f,.08f);
                            if(v<.25f)c*=.35f;
                            break;}
                    }
                    float k=shade*(1+grain);
                    px[(t/Cols*TilePx+y)*tex.width+(t%Cols)*TilePx+x]=new Color(c.r*k,c.g*k,c.b*k,1);
                }
            }
            tex.SetPixels32(px);tex.Apply(true,true);
            return tex;
        }

        internal sealed class Builder{
            readonly List<Vector3> v=new List<Vector3>(2048);
            readonly List<Vector3> n=new List<Vector3>(2048);
            readonly List<Vector2> uv=new List<Vector2>(2048);
            readonly List<int> tri=new List<int>(4096);
            public bool far;
            // Assemble several pieces into a single draw while retaining each piece's local atlas UVs.
            internal int VertexCount=>v.Count;
            internal void PlaceFrom(int first,Vector3 at,Quaternion turn){
                for(int i=first;i<v.Count;i++){v[i]=at+turn*v[i];n[i]=turn*n[i];}
            }
            public int Sides(int near)=>far?Mathf.Max(4,near/2):near;
            static Vector2 UV(Paint paint,Vector3 p,Vector3 normal){
                int t=(int)paint;
                float u,h;
                if(Mathf.Abs(normal.y)>.7f){u=p.x*.9f+p.z*.37f;h=normal.y>0?.85f:.08f;}
                else{u=Mathf.Abs(normal.x)>Mathf.Abs(normal.z)?p.z:p.x;u=u*1.3f+.5f;h=Mathf.Clamp01(p.y/1.15f);}
                if(paint==Paint.Newsprint||paint==Paint.Chalk||paint==Paint.MeterFace){
                    // Printed swatches are laid out by Quad with explicit corners.
                    u=.5f;h=.5f;
                }
                u=Mathf.PingPong(u,1);
                return new Vector2((t%Cols+.08f+u*.84f)/Cols,(t/Cols+.06f+h*.88f)/Rows);
            }
            void Put(Vector3 p,Vector3 normal,Vector2 t){v.Add(p);n.Add(normal);uv.Add(t);}
            void Wind(int a,int b,int c){
                var face=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                tri.Add(a);
                if(Vector3.Dot(face,n[a]+n[b]+n[c])>=0){tri.Add(b);tri.Add(c);}
                else{tri.Add(c);tri.Add(b);}
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 toward,Paint paint){
                var normal=Vector3.Cross(b-a,c-a).normalized;
                if(Vector3.Dot(normal,toward)<0)normal=-normal;
                int at=v.Count;
                Put(a,normal,UV(paint,a,normal));Put(b,normal,UV(paint,b,normal));Put(c,normal,UV(paint,c,normal));
                Wind(at,at+1,at+2);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 toward,Paint paint){
                Tri(a,b,c,toward,paint);Tri(a,c,d,toward,paint);
            }
            // A printed panel facing local direction 'toward'; a,b are the bottom corners, c,d the top ones.
            public void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 toward,Paint paint){
                int t=(int)paint;
                var normal=toward.normalized;
                int at=v.Count;
                Vector2 T(float u,float w)=>new Vector2((t%Cols+.04f+u*.92f)/Cols,(t/Cols+.04f+w*.92f)/Rows);
                Put(a,normal,T(0,0));Put(b,normal,T(1,0));Put(c,normal,T(1,1));Put(d,normal,T(0,1));
                Wind(at,at+1,at+2);Wind(at,at+2,at+3);
            }
            public void Box(Vector3 c,Vector3 size,Paint paint,Quaternion? turn=null,float topX=1,float topZ=1){
                var q=turn??Quaternion.identity;
                var h=size*.5f;
                Vector3 P(int x,int y,int z)=>c+q*new Vector3(x*h.x*(y>0?topX:1),y*h.y,z*h.z*(y>0?topZ:1));
                Quad(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),q*Vector3.forward,paint);
                Quad(P(-1,-1,-1),P(1,-1,-1),P(1,1,-1),P(-1,1,-1),q*Vector3.back,paint);
                Quad(P(1,-1,-1),P(1,-1,1),P(1,1,1),P(1,1,-1),q*Vector3.right,paint);
                Quad(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),q*Vector3.left,paint);
                Quad(P(-1,1,-1),P(1,1,-1),P(1,1,1),P(-1,1,1),q*Vector3.up,paint);
                if(c.y-h.y>.04f)Quad(P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),q*Vector3.down,paint);
            }
            static void Basis(Vector3 axis,out Vector3 x,out Vector3 y){
                x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
                y=Vector3.Cross(axis,x);
            }
            // A tapered round tube from a to b with smooth sides.
            public void Tube(Vector3 a,Vector3 b,float ra,float rb,Paint paint,int sides,bool capA=false,bool capB=true){
                var axis=(b-a).normalized;
                Basis(axis,out var x,out var y);
                for(int i=0;i<sides;i++){
                    float s=i*Mathf.PI*2/sides,e=(i+1)*Mathf.PI*2/sides;
                    Vector3 d0=x*Mathf.Cos(s)+y*Mathf.Sin(s),d1=x*Mathf.Cos(e)+y*Mathf.Sin(e);
                    Vector3 p0=a+d0*ra,p1=a+d1*ra,p2=b+d1*rb,p3=b+d0*rb;
                    int at=v.Count;
                    Put(p0,d0,UV(paint,p0,d0));Put(p1,d1,UV(paint,p1,d1));Put(p2,d1,UV(paint,p2,d1));Put(p3,d0,UV(paint,p3,d0));
                    Wind(at,at+1,at+2);Wind(at,at+2,at+3);
                    if(capA)Tri(a,p0,p1,-axis,paint);
                    if(capB&&rb>.001f)Tri(b,p3,p2,axis,paint);
                }
            }
            public void Cyl(float x,float z,float y0,float y1,float r,Paint paint,int sides,float top=-1)=>
                Tube(new Vector3(x,y0,z),new Vector3(x,y1,z),r,top<0?r:top,paint,Sides(sides),false,true);
            // A flattened ball; used for domes, pumpkins and flower heads.
            public void Ball(Vector3 c,float r,float h,Paint paint,int sides,int rings,bool upperOnly=false){
                sides=Sides(sides);rings=far?Mathf.Max(2,rings/2):rings;
                float from=upperOnly?0:-Mathf.PI*.5f;
                for(int j=0;j<rings;j++){
                    float a=Mathf.Lerp(from,Mathf.PI*.5f,j/(float)rings),b=Mathf.Lerp(from,Mathf.PI*.5f,(j+1)/(float)rings);
                    for(int i=0;i<sides;i++){
                        float s=i*Mathf.PI*2/sides,e=(i+1)*Mathf.PI*2/sides;
                        Vector3 D(float lat,float lon)=>new Vector3(Mathf.Cos(lat)*Mathf.Cos(lon),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(lon));
                        Vector3 P(Vector3 d)=>c+new Vector3(d.x*r,d.y*h,d.z*r);
                        Vector3 d0=D(a,s),d1=D(a,e),d2=D(b,e),d3=D(b,s);
                        int at=v.Count;
                        Put(P(d0),d0,UV(paint,P(d0),d0));Put(P(d1),d1,UV(paint,P(d1),d1));
                        Put(P(d2),d2,UV(paint,P(d2),d2));Put(P(d3),d3,UV(paint,P(d3),d3));
                        Wind(at,at+1,at+2);Wind(at,at+2,at+3);
                    }
                }
            }
            // A ring of tube segments in the plane spanned by x and y.
            public void Ring(Vector3 c,Vector3 x,Vector3 y,float r,float thick,Paint paint,int segments){
                segments=far?Mathf.Max(6,segments/2):segments;
                for(int i=0;i<segments;i++){
                    float s=i*Mathf.PI*2/segments,e=(i+1)*Mathf.PI*2/segments;
                    Tube(c+(x*Mathf.Cos(s)+y*Mathf.Sin(s))*r,c+(x*Mathf.Cos(e)+y*Mathf.Sin(e))*r,thick,thick,paint,far?3:4,false,false);
                }
            }
            public Mesh Make(string name,bool tangents=true){
                var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
                m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tri,0);
                if(tangents)m.RecalculateTangents();
                m.UploadMeshData(true);
                return m;
            }
        }

        internal static Material Import(Kind kind,out Mesh near,out Mesh far){
            string path="Props29/"+kind+"/"+kind;
            var model=Resources.Load<GameObject>(path);
            near=far=null;
            if(model)foreach(var part in model.GetComponentsInChildren<MeshFilter>(true)){
                if(part.name.EndsWith("_LOD0"))near=part.sharedMesh;
                else if(part.name.EndsWith("_LOD1"))far=part.sharedMesh;
            }
            var material=Resources.Load<Material>(path);
            if(!near||!far||!material)throw new InvalidOperationException("Incomplete town prop "+path);
            return material;
        }

        // The dedicated server uses only collision and placement. Preserve the original
        // simulated footprints without constructing the old geometry or loading FBXs.
        internal static Bounds HostBounds(Kind kind){
            if(Props32Town.Furniture(kind,out var box))return box;
            return kind switch{
                Kind.Hydrant=>new Bounds{center=V(0f,0.375f,0.0375f),extents=V(0.22f,0.375f,0.207500011f)},
                Kind.Mailbox=>new Bounds{center=V(0.00450000167f,0.5825f,0.06125f),extents=V(0.1105f,0.5825f,0.25125f)},
                Kind.CollectionBox=>new Bounds{center=V(0f,0.62f,0.025000006f),extents=V(0.29f,0.62f,0.275f)},
                Kind.BinGrey=>new Bounds{center=V(0f,0.5526919f,-0.0160000026f),extents=V(0.34f,0.547308147f,0.406f)},
                Kind.BinBlue=>new Bounds{center=V(0f,0.5526919f,-0.0160000026f),extents=V(0.34f,0.547308147f,0.406f)},
                Kind.Crate=>new Bounds{center=V(0f,0.22f,0f),extents=V(0.276f,0.210000008f,0.19600001f)},
                Kind.Meter=>new Bounds{center=V(0f,0.6895f,0.00299999863f),extents=V(0.099f,0.6895f,0.073f)},
                Kind.BikeRack=>new Bounds{center=V(-0.0150000155f,0.5066574f,0f),extents=V(0.8864484f,0.5066574f,0.45f)},
                Kind.Bollard=>new Bounds{center=V(-3.7252903E-09f,0.4675f,0f),extents=V(0.10461621f,0.4675f,0.11f)},
                Kind.Planter=>new Bounds{center=V(0f,0.360829234f,0f),extents=V(0.59f,0.360829234f,0.27f)},
                Kind.NewsRed=>new Bounds{center=V(0f,0.542499959f,0.00500000268f),extents=V(0.24f,0.542499959f,0.225f)},
                Kind.NewsYellow=>new Bounds{center=V(0f,0.542499959f,0.00500000268f),extents=V(0.24f,0.542499959f,0.225f)},
                Kind.Cabinet=>new Bounds{center=V(0f,0.616250038f,0f),extents=V(0.58f,0.616250038f,0.28f)},
                Kind.CafeSet=>new Bounds{center=V(0f,0.4498732f,0f),extents=V(0.7302167f,0.4502113f,0.33f)},
                Kind.AFrame=>new Bounds{center=V(0f,0.45f,0f),extents=V(0.29f,0.44794935f,0.257579744f)},
                Kind.LawnChair=>new Bounds{center=V(0f,0.486913979f,-0.12728925f),extents=V(0.385f,0.486913979f,0.427289248f)},
                _=>throw new ArgumentOutOfRangeException(nameof(kind))
            };
        }

        internal static Mesh Pumpkins(bool far){
            var b=new Builder{far=far};
            Pumpkin(b,-.08f,0,.2f);Pumpkin(b,.2f,.09f,.135f);Pumpkin(b,.12f,-.16f,.1f);
            return b.Make("Kerbside "+Info[(int)Kind.Pumpkins].name+(far?" far":""));
        }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Pumpkin(Builder b,float x,float z,float r){
            b.Ball(V(x,r*.74f,z),r,r*.76f,Paint.Pumpkin,12,6);
            b.Tube(V(x,r*1.45f,z),V(x+r*.15f,r*1.78f,z),r*.11f,r*.07f,Paint.Leaf,b.Sides(6));
        }
    }
}
