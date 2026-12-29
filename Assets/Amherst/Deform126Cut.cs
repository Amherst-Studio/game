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
        internal NativeList<Deform126Vertex> black,steel,hood,left,right,bulbL,bulbR;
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
                black=new NativeList<Deform126Vertex>(3072,Allocator.Persistent);
                steel=new NativeList<Deform126Vertex>(1536,Allocator.Persistent);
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
            black.Clear();steel.Clear();hood.Clear();left.Clear();right.Clear();bulbL.Clear();bulbR.Clear();
            deform127Glass.Clear();deform127Lens.Clear();
        }
        internal void Dispose(){
            if(!black.IsCreated)return;
            cars128Surface.pins.Dispose();deform129Limits.Dispose();
            black.Dispose();steel.Dispose();hood.Dispose();left.Dispose();right.Dispose();
            bulbL.Dispose();bulbR.Dispose();order.Dispose();
            deform127Glass.Dispose();deform127Lens.Dispose();
        }
        internal NativeList<Deform126Vertex> Loose(int bit)=>bit==S.LeftMirror?left:bit==S.RightMirror?right:
            bit==S.DropL126?bulbL:bulbR;
        static void Face(NativeList<Deform126Vertex> list,Deform126Vertex a,Deform126Vertex b,Deform126Vertex c){
            list.Add(a);list.Add(b);list.Add(c);
        }
        // Intersect the scratch with this triangle. A stroke crossing an edge follows
        // both facets, even where a door has only two big triangles below its trim.
        static void Line(NativeList<Deform126Vertex> list,Deform126Vertex a,Deform126Vertex b,Deform126Vertex c,
            float u,float v,float w,float thickness,float lift){
            if((u<0)==(v<0)&&(u<0)==(w<0))return;
            if((u<0)==(v<0)){var tmp=a;a=c;c=b;b=tmp;float t=u;u=w;w=v;v=t;}
            else if((u<0)==(w<0)){var tmp=a;a=b;b=c;c=tmp;float t=u;u=v;v=w;w=t;}
            var ab=b.point-a.point;var ac=c.point-a.point;
            float s=u/(u-v),t0=u/(u-w);
            float l=thickness/Math.Max(.0001f,Math.Abs(u-v)),r=thickness/Math.Max(.0001f,Math.Abs(u-w));
            var start=a.point+a.normal*lift;
            var p=a.At(start+ab*Math.Max(0,s-l));var q=a.At(start+ab*Math.Min(1,s+l));
            var x=a.At(start+ac*Math.Max(0,t0-r));var y=a.At(start+ac*Math.Min(1,t0+r));
            Face(list,p,q,y);Face(list,p,y,x);
        }
        internal bool Cut(in Deform126Steel form,Vector3 a,Vector3 b,Vector3 c,
            Deform126Vertex x,Deform126Vertex y,Deform126Vertex z,bool lens,bool paint,bool flap){
            var mid=(a+b+c)/3;
            int torn=form.Tear(mid,lens);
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
            var n=Vector3.Cross(b-a,c-a).normalized;
            if(form.Bar(mid)){
                // Keep the slats rigid between breaks. No face spans two broken slats.
                var recess=new Vector3(0,0,.062f);
                Face(black,x.At(x.point-recess),y.At(y.point-recess),z.At(z.point-recess));
                float lo=Math.Min(a.x,Math.Min(b.x,c.x)),hi=Math.Max(a.x,Math.Max(b.x,c.x));
                int strip=(int)((mid.x+1)*6);
                if(hi-lo<.26f&&strip%5!=1&&Math.Abs(n.z)>.34f){
                    float pivot=(strip+.5f)/6-1;
                    float amount=Deform126Steel.Unit(1.07f-Math.Abs(pivot-form.bend.nose126.x)*.91f);
                    var delta=new Vector3((strip%3-1)*.012f,-.021f*(strip%3),-.58f*amount*form.bend.front);
                    var tilt=new Vector3(0,(strip%3-1)*.32f,.23f);
                    var u0=x.At(a+delta+tilt*(a.x-pivot));
                    var u1=y.At(b+delta+tilt*(b.x-pivot));
                    var u2=z.At(c+delta+tilt*(c.x-pivot));
                    Face(black,u0,u1,u2);
                    // Only the ripped edge catches light. The rest is black plastic.
                    for(int j=0;j<4;j++){
                        float h=form.lamp.y+.022f-.064f*j;
                        Line(steel,u0,u1,u2,a.y-h,b.y-h,c.y-h,.006f,.004f);
                    }
                }
                return true;
            }
            if(flap&&paint!=form.trim&&form.Bonnet(mid,n)){
                var inset=new Vector3(0,.056f,0);
                Face(black,x.At(x.point-inset),y.At(y.point-inset),z.At(z.point-inset));
                Face(hood,x,y,z);return true;
            }
            bool flank=Math.Abs(mid.z)<form.length*.69f;
            if(!flank&&(form.flags&(mid.z>0?S.Front:S.Back))!=0&&Math.Abs(mid.z)>form.length-.4f){
                var at=mid.z>0?form.bend.nose126:form.bend.tail126;
                float side=at.x<-.025f?-1:1;
                if(side*mid.x>.1f){
                    float seam=form.lamp.y-.15f;
                    Line(black,x,y,z,a.y-seam,b.y-seam,c.y-seam,.013f,.006f);
                }
            }
            if(flank&&(form.flags&(mid.x<0?S.LeftDoor:S.RightDoor))!=0&&n.x*mid.x>.31f&&
                mid.y>.25f&&mid.y<form.height*.72f&&Math.Abs(mid.x)>.72f*form.width){
                float edge=form.latch+.018f;
                Line(black,x,y,z,a.z-edge,b.z-edge,c.z-edge,.009f,.005f);
            }
            if(form.deck&&(form.flags&S.Lid126)!=0&&n.y>.35f&&mid.z< -form.length*.63f){
                float edge=form.width*.73f;
                Line(black,x,y,z,Math.Abs(a.x)-edge,Math.Abs(b.x)-edge,Math.Abs(c.x)-edge,.009f,.005f);
            }
            var hit=flank?(mid.x<0?form.bend.doorL126:form.bend.doorR126):
                mid.z>0?form.bend.nose126:form.bend.tail126;
            float depth=flank?(mid.x<0?form.bend.left:form.bend.right):
                mid.z>0?form.bend.front:form.bend.rear;
            if(depth<.058f||(mid-hit).sqrMagnitude>.59f)return false;
            if(flank?Math.Abs(mid.x)<form.width*.72f||n.x*mid.x<.2f:n.z*mid.z<.42f)return false;
            float across=flank?mid.z-hit.z:mid.x-hit.x;
            float distance=Math.Abs(across);
            if(distance>.61f)return false;
            var direction=flank?new Vector3(0,1,.112f):new Vector3(.092f,1,0);
            float u=Vector3.Dot(a-hit,direction),v=Vector3.Dot(b-hit,direction),w=Vector3.Dot(c-hit,direction);
            float strength=Deform126Steel.Unit((depth-.058f)*7);
            for(int i=0;i<8;i++){
                float h=(i-4)*.025f+.006f*((i*13)%5);
                float amount=Deform126Steel.Unit((.25f+(i*7%4)*.094f-distance)*5)*strength;
                if(amount<=0)continue;
                float thick=amount*(i==3||i==5?.008f:.0025f);
                Line(black,x,y,z,u-h,v-h,w-h,thick*1.45f,.0026f);
                Line(steel,x,y,z,u-h,v-h,w-h,thick,.004f);
            }
            return false;
        }
    }

    [BurstCompile]
    internal struct Deform126Cut : IJob
    {
        [ReadOnly] internal NativeArray<Vector3> rest,work,normals;
        [ReadOnly] internal NativeArray<Vector2> uv;
        [ReadOnly] internal NativeArray<int> triangles;
        [WriteOnly] internal NativeArray<int> visible;
        [WriteOnly] internal NativeArray<int> deform127Split;
        internal Bounds deform127Bounds;
        internal Matrix4x4 frame;
        internal Deform126Steel form;
        internal Deform126Cuts output;
        internal bool pane,lens,flap;
        internal int coat;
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
                bool gone;
                if(pane)gone=form.Gone((a+b+c)/3,Vector3.Cross(b-a,c-a).normalized);
                else{
                    int hoodStart=output.hood.Length;
                    var x=Vertex(i);var y=Vertex(j);var z=Vertex(k);
                    gone=output.Cut(form,a,b,c,x,y,z,lens,t<coat,flap);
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
            int size=Math.Max(output.black.Length,Math.Max(output.hood.Length,output.steel.Length));
            size=Math.Max(size,Math.Max(Math.Max(output.left.Length,output.right.Length),Math.Max(output.bulbL.Length,output.bulbR.Length)));
            size=Math.Max(size,Math.Max(output.deform127Glass.Length,output.deform127Lens.Length));
            while(output.order.Length<size)output.order.Add(output.order.Length);
        }
    }
}
