using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Procedural street furniture. Every mesh stands on y=0, its front faces local +Z
    // and its long side runs along X. All of them share one generated atlas: a grid of
    // paint swatches with grain and a darkening toward the ground, so faces do not
    // read flat. The far level of detail has fewer sides and no trim.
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
            public Mesh Make(string name){
                var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
                m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tri,0);
                m.RecalculateBounds();m.RecalculateTangents();m.UploadMeshData(true);
                return m;
            }
        }

        public static Mesh Build(Kind kind,bool far){
            var b=new Builder{far=far};
            switch(kind){
                case Kind.Hydrant:Hydrant(b);break;
                case Kind.Mailbox:Mailbox(b);break;
                case Kind.CollectionBox:Collection(b);break;
                case Kind.BinGrey:Wheelie(b,Paint.BinGreen,Paint.BinLid);break;
                case Kind.BinBlue:Wheelie(b,Paint.BinBlue,Paint.BinBlue);break;
                case Kind.Crate:Crate(b);break;
                case Kind.Bench:Bench(b);break;
                case Kind.LitterBin:Litter(b);break;
                case Kind.Meter:Meter(b);break;
                case Kind.BikeRack:Rack(b);break;
                case Kind.Bollard:Bollard(b);break;
                case Kind.Planter:Planter(b);break;
                case Kind.NewsRed:News(b,Paint.NewsRed);break;
                case Kind.NewsYellow:News(b,Paint.NewsYellow);break;
                case Kind.Cabinet:Utility(b);break;
                case Kind.CafeSet:Cafe(b);break;
                case Kind.AFrame:Sandwich(b);break;
                case Kind.Pumpkins:Pumpkins(b);break;
                case Kind.CornStalks:Corn(b);break;
                case Kind.HoseReel:Hose(b);break;
                case Kind.LawnChair:Chair(b);break;
                case Kind.Firewood:Wood(b);break;
            }
            return b.Make("Kerbside "+Info[(int)kind].name+(far?" far":""));
        }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static void Hydrant(Builder b){
            b.Cyl(0,0,0,.06f,.17f,Paint.Red,12);
            b.Cyl(0,0,.06f,.52f,.115f,Paint.Red,12);
            b.Cyl(0,0,.5f,.56f,.15f,Paint.Red,12);
            b.Ball(V(0,.56f,0),.128f,.13f,Paint.Silver,12,3,true);
            b.Cyl(0,0,.66f,.75f,.033f,Paint.Silver,6);
            foreach(int s in new[]{-1,1}){
                b.Tube(V(s*.09f,.4f,0),V(s*.19f,.4f,0),.062f,.062f,Paint.Red,b.Sides(8));
                b.Tube(V(s*.18f,.4f,0),V(s*.22f,.4f,0),.072f,.072f,Paint.Silver,b.Sides(8));
            }
            b.Tube(V(0,.36f,.09f),V(0,.36f,.19f),.085f,.085f,Paint.Red,b.Sides(10));
            b.Tube(V(0,.36f,.185f),V(0,.36f,.225f),.096f,.096f,Paint.Silver,b.Sides(10));
            if(b.far)return;
            b.Tube(V(0,.36f,.22f),V(0,.36f,.245f),.028f,.028f,Paint.Silver,6);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3;
                b.Box(V(Mathf.Cos(a)*.145f,.07f,Mathf.Sin(a)*.145f),V(.028f,.025f,.028f),Paint.Silver);
            }
        }
        static void Mailbox(Builder b){
            b.Box(V(0,.45f,-.02f),V(.095f,.9f,.095f),Paint.OldWood);
            b.Box(V(0,.89f,.04f),V(.11f,.05f,.4f),Paint.OldWood);
            b.Box(V(0,.975f,.05f),V(.2f,.12f,.48f),Paint.MailDark);
            // Rounded lid along the box.
            b.Tube(V(0,1.035f,-.19f),V(0,1.035f,.29f),.1f,.1f,Paint.MailDark,b.Sides(12),true,true);
            b.Box(V(.108f,1.05f,-.05f),V(.014f,.2f,.025f),Paint.FlagRed);
            b.Box(V(.108f,1.13f,.01f),V(.014f,.07f,.11f),Paint.FlagRed);
            if(b.far)return;
            b.Box(V(0,1.075f,.3f),V(.05f,.025f,.025f),Paint.Silver);
            b.Box(V(.102f,.98f,.06f),V(.008f,.05f,.2f),Paint.White);
            b.Box(V(-.102f,.98f,.06f),V(.008f,.05f,.2f),Paint.White);
            b.Tube(V(0,.62f,-.02f),V(0,.87f,.18f),.025f,.025f,Paint.OldWood,4);
        }
        static void Collection(Builder b){
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                b.Box(V(x*.24f,.11f,z*.2f),V(.06f,.22f,.06f),Paint.MailBlue);
            b.Box(V(0,.6f,0),V(.58f,.78f,.5f),Paint.MailBlue);
            b.Tube(V(-.29f,.99f,0),V(.29f,.99f,0),.25f,.25f,Paint.MailBlue,b.Sides(16),true,true);
            b.Box(V(0,1.11f,.235f),V(.4f,.11f,.05f),Paint.Black);
            b.Box(V(0,1.175f,.255f),V(.44f,.03f,.09f),Paint.MailBlue);
            if(b.far)return;
            b.Box(V(0,.78f,.253f),V(.34f,.17f,.008f),Paint.White);
            b.Box(V(0,.73f,.258f),V(.26f,.018f,.006f),Paint.MailBlue);
            b.Box(V(0,.79f,.258f),V(.26f,.035f,.006f),Paint.MailBlue);
            b.Box(V(0,.45f,.252f),V(.46f,.012f,.006f),Paint.Black);
            b.Box(V(.17f,.4f,.26f),V(.06f,.03f,.03f),Paint.Silver);
        }
        static void Wheelie(Builder b,Paint body,Paint lid){
            b.Box(V(0,.53f,0),V(.6f,.92f,.68f),body,null,1,1);
            b.Box(V(0,.09f,.04f),V(.5f,.1f,.52f),body,null,1.15f,1.15f);
            b.Box(V(0,1.02f,.015f),V(.66f,.07f,.75f),lid);
            b.Box(V(0,1.075f,.03f),V(.54f,.05f,.58f),lid,null,.85f,.85f);
            foreach(int s in new[]{-1,1})b.Tube(V(s*.25f,.11f,-.3f),V(s*.34f,.11f,-.3f),.11f,.11f,Paint.Rubber,b.Sides(10),true,true);
            b.Tube(V(-.27f,1.05f,-.4f),V(.27f,1.05f,-.4f),.022f,.022f,Paint.Black,b.Sides(6),true,true);
            if(b.far)return;
            foreach(int s in new[]{-1,1}){
                b.Box(V(s*.24f,1.02f,-.38f),V(.05f,.05f,.07f),Paint.Black);
                b.Box(V(s*.22f,.55f,.345f),V(.04f,.7f,.014f),body);
            }
            b.Box(V(0,.93f,.35f),V(.56f,.06f,.03f),body);
            b.Box(V(0,.67f,.344f),V(.24f,.2f,.008f),Paint.White);
        }
        static void Crate(Builder b){
            b.Box(V(0,.03f,0),V(.52f,.04f,.36f),Paint.BinBlue);
            foreach(int s in new[]{-1,1}){
                b.Box(V(0,.18f,s*.185f),V(.55f,.3f,.022f),Paint.BinBlue);
                b.Box(V(s*.265f,.18f,0),V(.022f,.3f,.37f),Paint.BinBlue);
            }
            b.Box(V(-.08f,.26f,.02f),V(.24f,.12f,.26f),Paint.Newsprint,Quaternion.Euler(8,20,6));
            b.Cyl(.13f,-.06f,.05f,.37f,.042f,Paint.Leaf,8);
            b.Cyl(.15f,.07f,.05f,.33f,.048f,Paint.Silver,8);
            if(b.far)return;
            b.Cyl(.13f,-.06f,.37f,.43f,.015f,Paint.Leaf,6);
        }
        static void Bench(Builder b){
            foreach(int s in new[]{-1,1}){
                float x=s*.8f;
                b.Box(V(x,.23f,.2f),V(.065f,.46f,.065f),Paint.Iron);
                b.Box(V(x,.45f,-.2f),V(.065f,.92f,.065f),Paint.Iron,Quaternion.Euler(-9,0,0));
                b.Box(V(x,.4f,0),V(.065f,.055f,.46f),Paint.Iron);
                b.Box(V(x,.66f,.02f),V(.08f,.04f,.5f),Paint.Iron);
                b.Box(V(x,.55f,.24f),V(.045f,.2f,.045f),Paint.Iron);
            }
            int slats=b.far?2:5;
            for(int i=0;i<slats;i++)b.Box(V(0,.45f,.22f-i*(.42f/(slats-.99f))),V(1.8f,.035f,b.far?.2f:.074f),Paint.Wood);
            int backs=b.far?1:4;
            for(int i=0;i<backs;i++){
                float h=b.far?.71f:.57f+i*.098f;
                b.Box(V(0,h,-.215f-(h-.57f)*.17f),V(1.8f,b.far?.34f:.074f,.03f),Paint.Wood,Quaternion.Euler(-9,0,0));
            }
        }
        static void Litter(Builder b){
            b.Cyl(0,0,0,.06f,.27f,Paint.Iron,12);
            b.Cyl(0,0,.06f,.86f,.245f,Paint.Black,12,.275f);
            b.Cyl(0,0,.86f,.92f,.305f,Paint.BinGreen,12);
            b.Ball(V(0,.92f,0),.29f,.12f,Paint.BinGreen,12,3,true);
            b.Box(V(0,.975f,.215f),V(.2f,.07f,.05f),Paint.Black,Quaternion.Euler(-35,0,0));
            if(b.far)return;
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                b.Tube(V(Mathf.Cos(a)*.262f,.05f,Mathf.Sin(a)*.262f),V(Mathf.Cos(a)*.292f,.87f,Mathf.Sin(a)*.292f),.022f,.022f,Paint.BinGreen,4);
            }
            b.Ring(V(0,.3f,0),Vector3.right,Vector3.forward,.278f,.018f,Paint.BinGreen,12);
        }
        static void Meter(Builder b){
            b.Cyl(0,0,0,1.02f,.033f,Paint.Silver,8);
            b.Cyl(0,0,0,.05f,.07f,Paint.Iron,8);
            b.Box(V(0,1.15f,0),V(.19f,.27f,.13f),Paint.Iron,null,1.04f,1);
            b.Tube(V(0,1.28f,-.065f),V(0,1.28f,.065f),.099f,.099f,Paint.Iron,b.Sides(12),true,true);
            b.Panel(V(-.065f,1.17f,.068f),V(.065f,1.17f,.068f),V(.065f,1.34f,.068f),V(-.065f,1.34f,.068f),Vector3.forward,Paint.MeterFace);
            b.Panel(V(.065f,1.17f,-.068f),V(-.065f,1.17f,-.068f),V(-.065f,1.34f,-.068f),V(.065f,1.34f,-.068f),Vector3.back,Paint.MeterFace);
            if(b.far)return;
            b.Box(V(0,1.075f,.07f),V(.07f,.012f,.012f),Paint.Silver);
        }
        static void Bike(Builder b,float z,Paint paint,float shift){
            Vector3 rear=V(shift-.52f,.33f,z),front=V(shift+.52f,.33f,z),crank=V(shift-.08f,.3f,z),
                seat=V(shift-.2f,.82f,z),head=V(shift+.34f,.8f,z);
            foreach(var hub in new[]{rear,front}){
                b.Ring(hub,Vector3.right,Vector3.up,.31f,.022f,Paint.Rubber,14);
                if(b.far)continue;
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI/4;
                    var d=V(Mathf.Cos(a),Mathf.Sin(a),0)*.3f;
                    b.Tube(hub-d,hub+d,.005f,.005f,Paint.Silver,3);
                }
            }
            void T(Vector3 p,Vector3 q,float r,Paint c)=>b.Tube(p,q,r,r,c,b.far?3:5);
            T(rear,crank,.015f,paint);T(crank,seat,.019f,paint);T(rear,seat,.013f,paint);
            T(seat+V(0,-.07f,0),head,.019f,paint);T(crank,head+V(.02f,-.09f,0),.022f,paint);
            T(head+V(-.02f,.08f,0),head+V(.04f,-.14f,0),.022f,paint);T(head+V(.04f,-.12f,0),front,.015f,paint);
            T(seat,seat+V(-.03f,.11f,0),.012f,Paint.Silver);
            b.Box(seat+V(-.04f,.13f,0),V(.24f,.04f,.11f),Paint.Black,null,.8f,.7f);
            T(head+V(-.02f,.08f,0),head+V(.0f,.2f,0),.012f,Paint.Silver);
            T(head+V(0,.2f,-.24f),head+V(0,.2f,.24f),.014f,Paint.Black);
        }
        static void Rack(Builder b){
            foreach(int s in new[]{-1,1}){
                float x=s*.42f;
                b.Tube(V(x,0,-.34f),V(x,.82f,-.34f),.03f,.03f,Paint.Silver,b.Sides(8));
                b.Tube(V(x,0,.34f),V(x,.82f,.34f),.03f,.03f,Paint.Silver,b.Sides(8));
                b.Tube(V(x,.81f,-.35f),V(x,.81f,.35f),.03f,.03f,Paint.Silver,b.Sides(8),true,true);
            }
            Bike(b,-.21f,Paint.BikeRed,.02f);
            Bike(b,.21f,Paint.BinBlue,-.05f);
        }
        static void Bollard(Builder b){
            b.Cyl(0,0,0,.05f,.11f,Paint.Iron,10);
            b.Cyl(0,0,.05f,.86f,.072f,Paint.Iron,10,.065f);
            b.Ball(V(0,.86f,0),.082f,.075f,Paint.Iron,10,3,true);
            b.Cyl(0,0,.7f,.77f,.076f,Paint.White,10);
        }
        static void Planter(Builder b){
            b.Box(V(0,.21f,0),V(1.08f,.42f,.46f),Paint.Concrete,null,1.05f,1.08f);
            b.Box(V(0,.445f,0),V(1.18f,.05f,.54f),Paint.Concrete);
            b.Box(V(0,.48f,0),V(1.04f,.03f,.4f),Paint.Soil);
            int blooms=b.far?7:26;
            for(int i=0;i<blooms;i++){
                float x=(Valley.Hash01(i,11)-.5f)*.94f,z=(Valley.Hash01(i,12)-.5f)*.34f,h=.54f+Valley.Hash01(i,13)*.13f;
                float r=(b.far?.13f:.075f)*(.8f+Valley.Hash01(i,14)*.5f);
                var paint=i%5==0?Paint.Leaf:x<-.12f?Paint.Orange:x>.22f?Paint.Orange:Paint.Purple;
                b.Ball(V(x,h,z),r,r*.7f,paint,7,3);
                if(!b.far&&i%2==0)b.Ball(V(x*1.06f,h-.07f,z*1.1f),.09f,.05f,Paint.Leaf,6,2);
            }
        }
        static void News(Builder b,Paint body){
            b.Box(V(0,.16f,0),V(.12f,.32f,.12f),Paint.Iron);
            b.Box(V(0,.025f,0),V(.34f,.05f,.3f),Paint.Iron);
            b.Box(V(0,.66f,0),V(.46f,.7f,.4f),body);
            b.Box(V(0,1.045f,-.01f),V(.48f,.08f,.42f),body,null,.9f,.75f);
            b.Box(V(0,.79f,.204f),V(.39f,.34f,.012f),Paint.Black);
            b.Panel(V(-.17f,.64f,.213f),V(.17f,.64f,.213f),V(.17f,.94f,.213f),V(-.17f,.94f,.213f),Vector3.forward,Paint.Newsprint);
            if(b.far)return;
            b.Box(V(0,.55f,.215f),V(.2f,.03f,.03f),Paint.Silver);
            b.Box(V(.14f,.45f,.207f),V(.08f,.1f,.016f),Paint.Silver);
        }
        static void Utility(Builder b){
            b.Box(V(0,.04f,0),V(1.16f,.08f,.56f),Paint.Concrete);
            b.Box(V(0,.63f,0),V(1.0f,1.1f,.42f),Paint.Cabinet);
            b.Box(V(0,1.205f,0),V(1.07f,.055f,.49f),Paint.Cabinet);
            if(b.far)return;
            b.Box(V(0,.63f,.213f),V(.014f,1.02f,.008f),Paint.Black);
            foreach(int s in new[]{-1,1})b.Box(V(s*.06f,.68f,.225f),V(.025f,.13f,.025f),Paint.Silver);
            b.Box(V(.3f,.94f,.213f),V(.16f,.11f,.006f),Paint.White);
        }
        static void CafeChair(Builder b,float x,float turn){
            var q=Quaternion.Euler(0,turn,0);
            Vector3 P(float a,float y,float c)=>V(x,0,0)+q*V(a,y,c);
            b.Box(P(0,.455f,0),V(.4f,.035f,.4f),Paint.Iron,q);
            b.Box(P(0,.82f,-.215f),V(.4f,.14f,.028f),Paint.Iron,q);
            foreach(int s in new[]{-1,1}){
                b.Tube(P(s*.17f,0,.18f),P(s*.17f,.45f,.17f),.016f,.016f,Paint.Iron,b.far?3:5);
                b.Tube(P(s*.17f,0,-.21f),P(s*.17f,.9f,-.215f),.016f,.016f,Paint.Iron,b.far?3:5);
            }
            if(!b.far)b.Box(P(0,.65f,-.213f),V(.06f,.28f,.012f),Paint.Iron,q);
        }
        static void Cafe(Builder b){
            b.Cyl(0,0,.715f,.745f,.33f,Paint.Silver,14);
            b.Cyl(0,0,0,.72f,.025f,Paint.Iron,8);
            b.Cyl(0,0,0,.035f,.22f,Paint.Iron,10);
            CafeChair(b,-.5f,90);CafeChair(b,.5f,-90);
            if(b.far)return;
            b.Cyl(.08f,.06f,.745f,.85f,.035f,Paint.White,8);
        }
        static void Sandwich(Builder b){
            foreach(int s in new[]{-1,1}){
                var q=Quaternion.Euler(-s*15,0,0);
                var c=V(0,.45f,s*.125f);
                b.Box(c,V(.58f,.92f,.028f),Paint.Wood,q);
                Vector3 P(float x,float y)=>c+q*V(x,y,s*.018f);
                b.Panel(P(-.24f*s,-.3f),P(.24f*s,-.3f),P(.24f*s,.38f),P(-.24f*s,.38f),q*V(0,0,s),Paint.Chalk);
            }
        }
        static void Pumpkin(Builder b,float x,float z,float r){
            b.Ball(V(x,r*.74f,z),r,r*.76f,Paint.Pumpkin,12,6);
            b.Tube(V(x,r*1.45f,z),V(x+r*.15f,r*1.78f,z),r*.11f,r*.07f,Paint.Leaf,b.Sides(6));
        }
        static void Pumpkins(Builder b){
            Pumpkin(b,-.08f,0,.2f);Pumpkin(b,.2f,.09f,.135f);Pumpkin(b,.12f,-.16f,.1f);
        }
        static void Corn(Builder b){
            int stalks=b.far?6:14;
            for(int i=0;i<stalks;i++){
                float a=i*2.4f,r=.04f+.07f*Valley.Hash01(i,21),h=1.45f+.4f*Valley.Hash01(i,22);
                Vector3 foot=V(Mathf.Cos(a)*r*2,0,Mathf.Sin(a)*r*2),waist=V(Mathf.Cos(a)*r*.6f,.75f,Mathf.Sin(a)*r*.6f),
                    tip=V(Mathf.Cos(a)*r*3.4f,h,Mathf.Sin(a)*r*3.4f);
                b.Tube(foot,waist,.018f,.016f,Paint.Straw,b.far?3:4,false,false);
                b.Tube(waist,tip,.016f,.006f,Paint.Straw,b.far?3:4,false,false);
                var side=V(-Mathf.Sin(a),0,Mathf.Cos(a));
                var from=Vector3.Lerp(waist,tip,.3f+.5f*Valley.Hash01(i,23));
                var mid=from+V(Mathf.Cos(a)*.17f,.14f,Mathf.Sin(a)*.17f);
                b.Tri(from-side*.012f,mid+side*.04f,from+side*.012f,Vector3.up,Paint.Straw);
                b.Tri(mid+side*.04f,mid+V(Mathf.Cos(a)*.14f,-.16f,Mathf.Sin(a)*.14f),mid-side*.02f,Vector3.up,Paint.Straw);
            }
            b.Cyl(0,0,.72f,.78f,.09f,Paint.OldWood,10);
        }
        static void Hose(Builder b){
            foreach(int s in new[]{-1,1}){
                b.Tube(V(s*.2f,0,.2f),V(s*.2f,.36f,0),.018f,.018f,Paint.Iron,b.far?3:5);
                b.Tube(V(s*.2f,0,-.2f),V(s*.2f,.36f,0),.018f,.018f,Paint.Iron,b.far?3:5);
                b.Tube(V(s*.17f,.36f,0),V(s*.19f,.36f,0),.2f,.2f,Paint.Iron,b.Sides(12),true,true);
            }
            b.Tube(V(-.17f,.36f,0),V(.17f,.36f,0),.11f,.11f,Paint.Hose,b.Sides(10));
            int turns=b.far?2:5;
            for(int i=0;i<turns;i++)b.Ring(V(-.12f+i*(.24f/(turns-1)),.36f,0),Vector3.forward,Vector3.up,.14f,.028f,Paint.Hose,12);
            b.Tube(V(.05f,.22f,.08f),V(.22f,.025f,.3f),.018f,.018f,Paint.Hose,4);
            b.Tube(V(.22f,.025f,.3f),V(-.05f,.025f,.34f),.018f,.018f,Paint.Hose,4);
        }
        static void Chair(Builder b){
            var seat=Quaternion.Euler(-12,0,0);
            foreach(int s in new[]{-1,1}){
                b.Box(V(s*.3f,.26f,.24f),V(.05f,.52f,.09f),Paint.ChairTeal);
                b.Box(V(s*.27f,.22f,-.1f),V(.035f,.1f,.82f),Paint.ChairTeal,Quaternion.Euler(-22,0,0));
                b.Box(V(s*.32f,.535f,-.02f),V(.13f,.028f,.64f),Paint.ChairTeal);
                b.Box(V(s*.3f,.4f,-.31f),V(.05f,.26f,.06f),Paint.ChairTeal);
            }
            int boards=b.far?2:5;
            for(int i=0;i<boards;i++)b.Box(V(0,.31f-i*(.1f/boards),.24f-i*(.45f/boards)),V(.54f,.022f,b.far?.2f:.075f),Paint.ChairTeal,seat);
            int back=b.far?1:5;
            for(int i=0;i<back;i++){
                float x=b.far?0:(i-2)*.105f,tall=b.far?.74f:.82f-Mathf.Abs(i-2)*.06f;
                b.Box(V(x,.22f+tall*.45f,-.25f-tall*.17f),V(b.far?.5f:.09f,tall,.025f),Paint.ChairTeal,Quaternion.Euler(-22,0,0));
            }
        }
        static void Wood(Builder b){
            int i=0;
            for(int row=0;row<5;row++){
                for(int k=0;k<7-(row&1);k++,i++){
                    float x=-.51f+k*.17f+(row&1)*.085f,y=.085f+row*.148f,r=.075f+.012f*Valley.Hash01(i,31),z=(Valley.Hash01(i,32)-.5f)*.06f;
                    b.Tube(V(x,y,-.21f+z),V(x,y,.21f+z),r,r,Paint.Bark,b.Sides(8),false,false);
                    for(int end=-1;end<=1;end+=2){
                        int sides=b.Sides(8);
                        var c=V(x,y,end*.21f+z);
                        for(int s=0;s<sides;s++){
                            float a0=s*Mathf.PI*2/sides,a1=(s+1)*Mathf.PI*2/sides;
                            b.Tri(c,c+V(Mathf.Cos(a0),Mathf.Sin(a0),0)*r,c+V(Mathf.Cos(a1),Mathf.Sin(a1),0)*r,V(0,0,end),Paint.Wood);
                        }
                    }
                }
            }
            foreach(int s in new[]{-1,1})b.Box(V(s*.65f,.43f,0),V(.07f,.86f,.07f),Paint.OldWood);
        }
    }
}
