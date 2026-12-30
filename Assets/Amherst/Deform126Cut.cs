using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    internal struct Deform126Vertex
    {
        internal Vector3 point,normal;
        internal Vector2 uv;
        internal Deform126Vertex At(Vector3 p)=>new Deform126Vertex{point=p,normal=normal,uv=uv};
    }

    // Only the crash worker keeps the staging buffers. The next car reuses them.
    internal struct Deform126Cuts
    {
        internal NativeList<Deform126Vertex> dent152Steel,black,hood,left,right,bulbL,bulbR;
        internal NativeList<Deform126Vertex> deform127Glass,deform127Lens;
        internal NativeList<int> order;
        internal NativeArray<Vector3> deform129Limits;
        static int Deform129Index(int bit)=>bit==S.LeftMirror?0:bit==S.RightMirror?2:bit==S.DropL126?4:6;
        internal Bounds Deform129Bounds(int bit){
            int i=Deform129Index(bit);
            var box=new Bounds();
            box.SetMinMax(deform129Limits[i],deform129Limits[i+1]);
            return box;
        }
        internal Cars128Surface cars128Surface;
        internal void Clear(){
            if(!black.IsCreated){
                cars128Surface.pins=new NativeArray<Cars128Pin>(50,Allocator.Persistent);
                deform129Limits=new NativeArray<Vector3>(8,Allocator.Persistent);
                dent152Steel=new NativeList<Deform126Vertex>(3072,Allocator.Persistent);
                black=new NativeList<Deform126Vertex>(3072,Allocator.Persistent);
                hood=new NativeList<Deform126Vertex>(3072,Allocator.Persistent);
                left=new NativeList<Deform126Vertex>(512,Allocator.Persistent);
                right=new NativeList<Deform126Vertex>(512,Allocator.Persistent);
                bulbL=new NativeList<Deform126Vertex>(512,Allocator.Persistent);
                bulbR=new NativeList<Deform126Vertex>(512,Allocator.Persistent);
                order=new NativeList<int>(3072,Allocator.Persistent);
                deform127Glass=new NativeList<Deform126Vertex>(4096,Allocator.Persistent);
                deform127Lens=new NativeList<Deform126Vertex>(2048,Allocator.Persistent);
            }
            cars128Surface.rear=cars128Surface.front=default;
            for(int i=0;i<50;i++)cars128Surface.pins[i]=default;
            dent152Steel.Clear();black.Clear();hood.Clear();left.Clear();right.Clear();bulbL.Clear();bulbR.Clear();
            deform127Glass.Clear();deform127Lens.Clear();
        }
        internal void Dispose(){
            if(!black.IsCreated)return;
            cars128Surface.pins.Dispose();deform129Limits.Dispose();
            dent152Steel.Dispose();black.Dispose();hood.Dispose();left.Dispose();right.Dispose();
            bulbL.Dispose();bulbR.Dispose();order.Dispose();
            deform127Glass.Dispose();deform127Lens.Dispose();
        }
        internal NativeList<Deform126Vertex> Loose(int bit)=>bit==S.LeftMirror?left:bit==S.RightMirror?right:
            bit==S.DropL126?bulbL:bulbR;
        static void Face(NativeList<Deform126Vertex> list,Deform126Vertex a,Deform126Vertex b,Deform126Vertex c){
            list.Add(a);list.Add(b);list.Add(c);
        }
        // Clip a narrow scuff to the actual folded face so it follows the crease.
        static void Dent152Line(NativeList<Deform126Vertex> layer,Deform126Vertex a,Deform126Vertex b,
            Deform126Vertex c,float u,float v,float w,float width,float lift){
            float f=u/(u-v),g=u/(u-w);
            var left=a.At(a.point+(b.point-a.point)*f);
            var right=a.At(a.point+(c.point-a.point)*g);
            var normal=Vector3.Cross(b.point-a.point,c.point-a.point).normalized;
            if(Vector3.Dot(normal,a.normal)<0)normal=-normal;
            var offset=normal*lift;
            left.point+=offset;right.point+=offset;
            var inset=Math.Min(.65f,width/Math.Max(.001f,Math.Abs(u)));
            var l=left.At(left.point+(a.point+offset-left.point)*inset);
            var r=right.At(right.point+(a.point+offset-right.point)*inset);
            Face(layer,left,right,l);Face(layer,l,right,r);
        }
        void Dent156Lens(Deform126Vertex v,Vector3 rest,Vector3 lamp){
            v.uv=new Vector2((Math.Abs(rest.x)-lamp.x)/.34f+.5f,(rest.y-lamp.y)/.2f+.5f);
            v.point+=v.normal*.005f;
            deform127Glass.Add(v);
        }
        internal void Dent152Wear(in Deform126Steel form,Vector3 a,Vector3 b,Vector3 c,
            Deform126Vertex x,Deform126Vertex y,Deform126Vertex z,int index,bool painted){
            var mid=(a+b+c)/3;
            bool front=mid.z>0;
            float load=front?form.bend.front:form.bend.rear;
            float side=mid.x<0?-1:1;
            var tail=form.dent152Tail;
            bool rearLamp=!front&&form.bend.rear>.17f&&side==(form.bend.tail126.x>.05f?1:-1)
                &&Math.Abs(mid.z-tail.z)<.16f&&Math.Abs(mid.y-tail.y)<.095f&&Math.Abs(Math.Abs(mid.x)-tail.x)<.155f;
            bool headLamp=front&&mid.z>form.lamp.z-.105f&&Math.Abs(mid.y-form.lamp.y)<.096f
                &&Math.Abs(Math.Abs(mid.x)-form.lamp.x)<.162f&&(form.flags&(side<0?S.LeftLamp:S.RightLamp))!=0;
            // Fleet lenses share the trim mesh and the window crack material.
            if(headLamp&&!painted&&form.Dent152Corner(true)>.25f&&mid.x*form.bend.nose126.x>0&&
                (x.normal.z+y.normal.z+z.normal.z)>1.5f&&Math.Max(a.y,Math.Max(b.y,c.y))<form.lamp.y+.096f){
                Dent156Lens(x,a,form.lamp);Dent156Lens(y,b,form.lamp);Dent156Lens(z,c,form.lamp);
                return;
            }
            // Keep the dark overlay on the lens face, below the top lip.
            if(!painted&&(rearLamp||headLamp&&Math.Max(a.y,Math.Max(b.y,c.y))<form.lamp.y+.096f)){
                Face(black,x.At(x.point+x.normal*.003f),y.At(y.point+y.normal*.003f),z.At(z.point+z.normal*.003f));
                return;
            }
            float u,v,w;
            if(load>.11f&&Math.Abs(mid.z)>form.length-1.1f&&mid.y>form.lamp.y-.08f&&mid.y<form.Cap+.39f){
                float ridge=form.length-(front?.59f:.48f);
                float skew=.12f/form.width;
                float tilt=.13f*form.Dent152Corner(front);
                u=ridge-Math.Abs(a.z)+skew*Math.Abs(a.x)+tilt*a.x;
                v=ridge-Math.Abs(b.z)+skew*Math.Abs(b.x)+tilt*b.x;
                w=ridge-Math.Abs(c.z)+skew*Math.Abs(c.x)+tilt*c.x;
            }else if((side<0?form.bend.left:form.bend.right)>.11f&&Math.Abs(mid.x)>form.width*.86f&&mid.y<form.height*.68f){
                float line=(side<0?form.bend.doorL126:form.bend.doorR126).z+.092f;
                u=a.z-line;v=b.z-line;w=c.z-line;
            }else return;
            if((u<0)==(v<0)&&(v<0)==(w<0))return;
            if((u<0)==(v<0)){(x,y,z)=(z,x,y);(u,v,w)=(w,u,v);}
            else if((u<0)==(w<0)){(x,y,z)=(y,z,x);(u,v,w)=(v,w,u);}
            float width=.006f+.002f*(index%5);
            Dent152Line(black,x,y,z,u,v,w,width,.002f);
            if(index%7!=0)Dent152Line(dent152Steel,x,y,z,u,v,w,width*.39f,.0035f);
        }
        internal bool Cut(in Deform126Steel form,Vector3 a,Vector3 b,Vector3 c,
            Deform126Vertex x,Deform126Vertex y,Deform126Vertex z,int torn,bool flap){
            // A lamp socket must never take a slice of the surrounding body with it.
            if(torn!=0){
                // The same extrema locate the loose box and its render mesh.
                var vertices=Loose(torn);
                int index=Deform129Index(torn);
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                deform129Limits[index]=vertices.Length==0?lo:Vector3.Min(deform129Limits[index],lo);
                deform129Limits[index+1]=vertices.Length==0?hi:Vector3.Max(deform129Limits[index+1],hi);
                Face(vertices,x.At(a),y.At(b),z.At(c));
                if(torn==S.DropL126||torn==S.DropR126)Face(black,x,y,z);
                return true;
            }
            // Only a separately authored lid can swing without tearing welded edges.
            if(flap&&(form.flags&S.Hood)!=0){
                Face(hood,x,y,z);return true;
            }
            return false;
        }
    }

    [BurstCompile]
    internal struct Deform126Cut : IJob
    {
        [ReadOnly] internal NativeArray<Vector3> rest,work,normals;
        [ReadOnly] internal NativeArray<Vector2> uv;
        [ReadOnly] internal NativeArray<int> triangles,dent151Island,dent152Outboard;
        [WriteOnly] internal NativeArray<int> visible;
        [WriteOnly] internal NativeArray<int> deform127Split;
        internal Bounds deform127Bounds;
        internal Matrix4x4 frame;
        internal Deform126Steel form;
        internal Deform126Cuts output;
        internal bool pane,lens,flap;
        internal int dent154PaintEnd;
        Deform126Vertex Vertex(int i)=>new Deform126Vertex{point=frame.MultiplyPoint3x4(work[i]),
            normal=frame.MultiplyVector(normals[i]).normalized,uv=uv.Length>0?uv[i]:default};
        void Deform127Crack(int i,Vector3 center,bool side,float sign){
            var v=Vertex(i);
            v.normal*=sign;
            v.point+=v.normal*.004f;
            var d=v.point-center;
            v.uv=new Vector2((side?d.z:d.x)/1.15f+.5f,d.y/.75f+.5f);
            output.deform127Glass.Add(v);
        }
        void Deform127Bulb(int i){
            var v=Vertex(i);
            float x=(deform127Bounds.max.x+Math.Max(0,deform127Bounds.min.x))*.5f;
            v.uv=new Vector2((Math.Abs(v.point.x)-Math.Abs(x))/.34f+.5f,(v.point.y-deform127Bounds.center.y)/.2f+.5f);
            v.point+=v.normal*.005f;
            output.deform127Lens.Add(v);
        }
        public void Execute(){
            int good=0,bad=triangles.Length;
            var crack=form.bend.crack;
            for(int t=0;t<triangles.Length;t+=3){
                int i=triangles[t],j=triangles[t+1],k=triangles[t+2];
                var a=frame.MultiplyPoint3x4(rest[i]);var b=frame.MultiplyPoint3x4(rest[j]);var c=frame.MultiplyPoint3x4(rest[k]);
                bool gone=false;
                int face=dent151Island[i],torn=0;
                if(pane||face>=0){
                    if(face<0)face=~face;
                    var u=frame.MultiplyPoint3x4(rest[triangles[face]]);
                    var v=frame.MultiplyPoint3x4(rest[triangles[face+1]]);
                    var w=frame.MultiplyPoint3x4(rest[triangles[face+2]]);
                    if(pane)gone=form.Gone((u+v+w)/3,Vector3.Cross(v-u,w-u).normalized);
                    else{
                        torn=form.Tear((u+v+w)/3,lens);
                        // The largest mirror face can be the stalk inside the window frame.
                        if(torn==0){
                            int tip=form.Tear(frame.MultiplyPoint3x4(rest[dent152Outboard[i]]),lens);
                            if(tip==S.LeftMirror||tip==S.RightMirror)torn=tip;
                        }
                    }
                }
                // Some cars weld the lamp and mirror to the shell. Only release the outboard cap.
                if(!pane&&dent151Island[i]<0){
                    int cap=form.Tear(a,lens);
                    if(cap!=0&&cap==form.Tear(b,lens)&&cap==form.Tear(c,lens))torn=cap;
                }
                if(!pane){
                    int hoodStart=output.hood.Length;
                    var x=Vertex(i);var y=Vertex(j);var z=Vertex(k);
                    // A long hood triangle can have its center inside the lamp socket.
                    bool painted=t<dent154PaintEnd;
                    if(painted&&(torn==S.DropL126||torn==S.DropR126))torn=0;
                    gone=output.Cut(form,a,b,c,x,y,z,torn,flap);
                    if(!gone&&!lens)output.Dent152Wear(form,a,b,c,x,y,z,t/3,painted);
                    if(!lens)output.cars128Surface.Bind(a,b,c,x.point,y.point,z.point,gone,output.hood.Length!=hoodStart);
                }
                if(!gone&&pane&&(form.flags&S.Glass)!=0){
                    var mid=frame.MultiplyPoint3x4((work[i]+work[j]+work[k])/3);
                    bool side=Math.Abs(mid.x)>.57f&&Math.Abs(mid.z)<.95f;
                    if(mid.y>=.58f&&(mid-crack).sqrMagnitude<=1.25f&&(!side||Math.Abs(crack.x)>=.47f)){
                        // The driver sees the inside face of the same crack.
                        Deform127Crack(i,crack,side,1);Deform127Crack(j,crack,side,1);Deform127Crack(k,crack,side,1);
                        Deform127Crack(i,crack,side,-1);Deform127Crack(k,crack,side,-1);Deform127Crack(j,crack,side,-1);
                    }
                }
                // Only a lens splits into two materials. Boarding needs the other ranges intact.
                bool dead=lens&&(form.flags&((a.x+b.x+c.x)>0?S.RightLamp:S.LeftLamp))!=0;
                int at=dead?(bad-=3):good;
                if(!dead)good+=3;
                else if(!gone){Deform127Bulb(i);Deform127Bulb(j);Deform127Bulb(k);}
                visible[at]=i;visible[at+1]=gone?i:j;visible[at+2]=gone?i:k;
            }
            deform127Split[0]=bad;
            int size=Math.Max(output.black.Length,output.hood.Length);
            size=Math.Max(size,Math.Max(Math.Max(output.left.Length,output.right.Length),Math.Max(output.bulbL.Length,output.bulbR.Length)));
            size=Math.Max(size,Math.Max(output.deform127Glass.Length,output.deform127Lens.Length));
            size=Math.Max(size,output.dent152Steel.Length);
            while(output.order.Length<size)output.order.Add(output.order.Length);
        }
    }
}
