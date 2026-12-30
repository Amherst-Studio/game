using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Amherst
{
    internal struct Deform124Contact
    {
        public Vector3 point,inward;
        public float dv;
    }

    internal struct Deform124Patch
    {
        public int count;
        public Deform124Contact a,b,c,d;
        public Deform124Contact this[int i] {
            get=>i==0?a:i==1?b:i==2?c:d;
            set {if(i==0)a=value;else if(i==1)b=value;else if(i==2)c=value;else d=value;}
        }
        public static Deform124Patch Single(Vector3 point,Vector3 inward,float dv)=>
            new Deform124Patch{count=1,a=new Deform124Contact{point=point,inward=inward,dv=dv}};
    }

    // Position and velocity are relative to the rigid chassis. The rigid body already took
    // the net impulse, so only a fraction of its lost energy enters these short-lived modes.
    [BurstCompile(FloatMode=FloatMode.Strict,FloatPrecision=FloatPrecision.Standard)]
    internal struct Deform124Solver : IJob
    {
        internal const int Count=180,Steps=20;
        const float Dt=.002f;
        internal struct Node {
            internal Vector3 start,v,force,plastic;
            internal float mass,limit,hardness,yield;
        }
        internal struct Link {
            internal int a,b;
            internal Vector3 axis,plastic;
            internal float stiffness,yield;
        }
        internal struct Result {
            internal float initial,remaining,peak,ratio,cage,front,rear,left,right,top;
            internal int parts;
            internal Vector3 crack;
            internal float rf,lf,rr,lr;
            internal Vector3 doorL126,doorR126,nose126,tail126;
        }
        internal NativeArray<Vector3> offsets;
        internal NativeArray<byte> deform129Mm;
        internal bool deform129Load;
        internal NativeArray<Node> nodes;
        internal NativeArray<Link> links;
        internal NativeArray<Result> result;
        internal Bounds bounds;
        internal Deform124Patch patch;
        int used;
        Vector3 pitch;
        internal const int LeftLamp=1,RightLamp=2,Glass=4,Hood=8,Front=16,Back=32,
            LeftDoor=64,RightDoor=128,LeftMirror=256,RightMirror=512,
            Roof126=1024,Grille126=2048,Lid126=4096,DropL126=8192,DropR126=16384;
        internal static Vector3 Position(Bounds box,int i){
            var s=box.size;
            return box.min+new Vector3(i%5*s.x*.25f,i/5%4*s.y/3,i/20*s.z*.125f);
        }
        internal static int Dent154Mirror(in Deform124Patch hit,Bounds box){
            float speed=0,across=0,x=0;
            for(int i=0;i<hit.count;i++){
                var contact=hit[i];
                speed+=contact.dv;
                across+=contact.dv*contact.inward.x;
                x+=contact.dv*(contact.point.x-box.center.x);
            }
            if(speed<=35f/3.6f||Math.Abs(x)<box.extents.x*.55f*speed||Math.Abs(across)<.71f*speed||x*across>=0)return 0;
            return x<0?LeftMirror:RightMirror;
        }
        static float Length(Vector3 v)=>(float)Math.Sqrt(v.x*v.x+v.y*v.y+v.z*v.z);
        static Vector3 Limit(Vector3 v,float length){
            float q=v.sqrMagnitude;
            return q>length*length?v*(length/(float)Math.Sqrt(q)):v;
        }
        static float Round(float m)=>(int)(m*1000+(m<0?-.5f:.5f))*.001f;
        void Connect(int a,int b,Vector3 axis,float stiffness){
            var n=nodes[a];var m=nodes[b];
            float material=Math.Min(n.hardness,m.hardness);
            links[used++]=new Link{a=a,b=b,axis=axis/Length(axis),stiffness=stiffness*material,
                yield=Math.Min(n.yield,m.yield)*1.4f};
        }
        void Frame(){
            pitch=new Vector3(bounds.size.x*.25f,bounds.size.y/3,bounds.size.z*.125f);
            used=0;
            for(int i=0;i<Count;i++){
                int x=i%5,y=i/5%4,z=i/20;
                bool end=z<=1||z>=7;
                bool roof=y==3&&!end;
                bool side=(x==0||x==4)&&!end;
                bool cage=!end&&!roof&&!side;
                float limit=cage?.028f:roof?Math.Min(.24f,pitch.y*.65f):side?Math.Min(.235f,pitch.x*.59f):
                    Math.Min(z==0||z==8?.92f:.47f,pitch.z*(z==0||z==8?1.59f:.8f));
                // The wheel well is backed by the suspension tower. Keep the arch off the tire.
                if(end&&(x==0||x==4)&&(y==0||y==1&&pitch.y<.71f))
                    limit=Math.Min(limit,z==0||z==8?.21f:.069f);
                var previous=deform129Load?new Vector3(Deform129Read(6*i),Deform129Read(6*i+2),Deform129Read(6*i+4)):default;
                var start=Limit(previous,limit);
                offsets[i]=start;
                nodes[i]=new Node{start=start,limit=limit,mass=cage?14:end?5:7,
                    hardness=cage?3.8f:end?1:roof?1.15f:1.4f,yield=cage?.025f:end? .012f:roof?.009f:.013f};
            }
            for(int i=0;i<Count;i++){
                int x=i%5,y=i/5%4,z=i/20;
                var w=new Vector3(pitch.x,0,0);var h=new Vector3(0,pitch.y,0);var l=new Vector3(0,0,pitch.z);
                if(x<4)Connect(i,i+1,w,44000);
                if(y<3)Connect(i,i+5,h,46000);
                if(z<8)Connect(i,i+20,l,64000);
                // Cross braces resist shear. Slanted hood rails kick upward as the nose shortens.
                if(x<4&&y<3){Connect(i,i+6,w+h,22000);Connect(i+1,i+5,h-w,22000);}
                if(x<4&&z<8){Connect(i,i+21,w+l,27000);Connect(i+1,i+20,l-w,27000);}
                if(y<3&&z<8){
                    Connect(i,i+25,h+l,z<2?41000:18000);
                    Connect(i+5,i+20,l-h,z>=6?41000:18000);
                }
            }
        }
        float Load(){
            float dv=0,kinetic=0;
            for(int k=0;k<patch.count;k++)dv+=patch[k].dv;
            float speed=Math.Min(40,dv);
            for(int i=0;i<Count;i++){
                var node=nodes[i];
                var pos=Position(bounds,i)+node.start;
                for(int k=0;k<patch.count;k++){
                    var hit=patch[k];
                    var delta=pos-hit.point;
                    float depth=Vector3.Dot(delta,hit.inward);
                    var tangent=delta-hit.inward*depth;
                    float q=tangent.sqrMagnitude/(.182f+.003f*speed)+depth*depth/.112f;
                    float weight=1/(1+q);
                    node.v+=hit.inward*(hit.dv*weight*weight/node.mass);
                }
                kinetic+=.5f*node.mass*node.v.sqrMagnitude;
                nodes[i]=node;
            }
            float fraction=Math.Min(.42f,.009f+.00042f*speed*speed);
            float target=.5f*1450*speed*speed*fraction;
            float scale=kinetic>1e-9f?(float)Math.Sqrt(target/kinetic):0;
            float energy=0;
            for(int i=0;i<Count;i++){
                var n=nodes[i];n.v=Limit(n.v*scale,102);
                energy+=.5f*n.mass*n.v.sqrMagnitude;
                nodes[i]=n;
            }
            return energy;
        }
        // Return the elastic strain to the yield surface. The excess becomes permanent set.
        static Vector3 Return(Vector3 strain,float yield,ref Vector3 plastic){
            var elastic=Limit(strain,yield);
            plastic+=strain-elastic;
            return elastic;
        }
        float Step(){
            float energy=0;
            for(int i=0;i<Count;i++){
                var n=nodes[i];
                var delta=offsets[i]-n.start-n.plastic;
                int row=i/5%4;
                // A stamped panel yields across its ribs before it stretches along them.
                int weak=i/20<2||i/20>6?2:row==3?1:i%5==0||i%5==4?0:-1;
                if(weak>=0){
                    float stop=n.yield*.65f;
                    float excess=delta[weak]-Math.Max(-stop,Math.Min(stop,delta[weak]));
                    delta[weak]-=excess;n.plastic[weak]+=excess;
                }
                var strain=Return(delta,n.yield,ref n.plastic);
                float k=47000*n.hardness;
                n.force=-k*strain;
                energy+=.5f*(n.mass*n.v.sqrMagnitude+k*strain.sqrMagnitude);
                nodes[i]=n;
            }
            for(int j=0;j<used;j++){
                var link=links[j];
                var a=nodes[link.a];var b=nodes[link.b];
                // A torn mounting tab ceases to carry tension.
                if(link.stiffness<=0)continue;
                var delta=offsets[link.b]-b.start-(offsets[link.a]-a.start);
                if(link.yield<.03f&&Vector3.Dot(delta,link.axis)>.095f){
                    link.stiffness=0;links[j]=link;continue;
                }
                var e=Return(delta-link.plastic,link.yield,ref link.plastic);
                var axial=link.axis*Vector3.Dot(e,link.axis);
                var force=(axial*.82f+e*.18f)*link.stiffness;
                energy+=.5f*Vector3.Dot(force,e);
                a.force+=force;b.force-=force;
                nodes[link.a]=a;nodes[link.b]=b;links[j]=link;
            }
            for(int i=0;i<Count;i++){
                var n=nodes[i];
                n.v=(n.v+n.force*(Dt/n.mass))*.877f;
                // The diagonal hood stays ride up under axial compression. Rotate the
                // velocity without adding energy, only after the latch has yielded.
                int z=i/20;
                if(i/5%4==2&&(z==7||z==1)){
                    int sign=z==7?1:-1;
                    float crush=(offsets[i].z-offsets[i+20*sign].z)*sign;
                    if(crush>.06f&&n.v.z*sign<0){
                        float vz=n.v.z;
                        n.v.z=.98f*vz+sign*.1989975f*n.v.y;
                        n.v.y=.98f*n.v.y-sign*.1989975f*vz;
                    }
                }
                var current=offsets[i];
                var at=Limit(current+n.v*Dt,n.limit);
                n.v=(at-current)/Dt;
                offsets[i]=at;nodes[i]=n;
            }
            return energy;
        }
        // Leave a finite thickness between adjacent sections, even after repeated impacts.
        void Space(int i,int j,int axis,float gap){
            var a=offsets[i];var b=offsets[j];
            float overlap=a[axis]-b[axis]-gap;
            if(overlap<=0)return;
            float share=nodes[i].limit>nodes[j].limit?.86f:nodes[i].limit<nodes[j].limit?.14f:.5f;
            // A compressed bumper pushes the second rail toward the firewall.
            if(axis==2&&i%5!=0&&i%5!=4){
                if(i/20==7)share=.74f;
                if(i/20==0)share=.26f;
            }
            a[axis]-=overlap*share;b[axis]+=overlap*(1-share);
            offsets[i]=Limit(a,nodes[i].limit);offsets[j]=Limit(b,nodes[j].limit);
        }
        // The intrusion bar carries the load to both jambs. The roof bows shear together
        // when a pillar folds. Only the outer shell can take this permanent set.
        void Buckle126(){
            float side=0,roof=0;
            Vector3 at=default,top=default;
            for(int k=0;k<patch.count;k++){
                var h=patch[k];
                float lateral=h.dv*h.inward.x;
                if(h.inward.x*h.inward.x>.49f){side+=lateral;at+=h.point*lateral;}
                if(h.inward.y<-.7f&&h.point.y>bounds.min.y+pitch.y*2.2f){
                    float load=-h.dv*h.inward.y;roof+=load;top+=h.point*load;
                }
            }
            if(Math.Abs(side)>5){
                at/=side;
                float sign=side>0?1:-1;
                float depth=Math.Min(.232f,(Math.Abs(side)-5)*.029f);
                int last=pitch.y>.71f?8:7;
                for(int z=1;z<=last;z++)for(int y=1;y<=2;y++){
                    int i=z*20+5*y+(sign>0?0:4);
                    var p=Position(bounds,i);
                    float dz=Math.Abs(p.z-at.z);
                    float spread=Math.Max(0,1-Math.Max(0,dz-pitch.z*.73f)*1.6f);
                    float height=Math.Max(0,1-Math.Max(0,Math.Abs(p.y-at.y)-pitch.y*.58f)*1.35f);
                    var v=offsets[i];
                    v.x=sign*Math.Max(sign*v.x,depth*spread*height);
                    offsets[i]=Limit(v,nodes[i].limit);
                }
            }
            if(roof<=4)return;
            top/=roof;
            float drop=Math.Min(.217f,(roof-4)*.038f);
            float shear=top.x<0?1:-1;
            for(int z=2;z<=6;z++)for(int x=0;x<5;x++){
                int i=z*20+15+x;
                var p=Position(bounds,i);
                float along=Math.Max(.22f,1-.43f*Math.Abs(p.z-top.z));
                float across=Math.Max(.34f,1-.45f*Math.Abs(p.x-top.x));
                var v=offsets[i];
                v.y=Math.Min(v.y,-drop*along*across);
                v.x=shear*Math.Max(shear*v.x,drop*.44f*along);
                offsets[i]=Limit(v,nodes[i].limit);
            }
        }
        void Settle(){
            for(int i=0;i<Count;i++){
                var n=nodes[i];
                offsets[i]=Limit(n.start+n.plastic,n.limit);
            }
            // Buckling ribs convert shortening into lift at the first free hood joint.
            for(int i=0;i<Count;i++){
                if(i/5%4!=2||i/20!=1&&i/20!=7)continue;
                int sign=i/20==7?1:-1;
                var v=offsets[i];
                float crush=sign*(v.z-offsets[i+sign*20].z);
                float before=sign*(nodes[i].start.z-nodes[i+sign*20].start.z);
                if(crush>Math.Max(.09f,before)){
                    float rise=(crush-Math.Max(.09f,before))*.44f;
                    v.y+=rise;
                    offsets[i]=Limit(v,nodes[i].limit);
                }
            }
            Buckle126();
            for(int pass=0;pass<6;pass++)for(int i=0;i<Count;i++){
                if(i%5<4)Space(i,i+1,0,pitch.x*.71f);
                if(i/5%4<3)Space(i,i+5,1,pitch.y*.71f);
                if(i<160)Space(i,i+20,2,pitch.z*.78f);
            }
        }
        float Deform129Read(int i)=>(short)(deform129Mm[i]|deform129Mm[i+1]<<8)*.001f;
        void Deform129Write(int i,float v){
            int mm=Mathf.RoundToInt(v*1000);
            deform129Mm[i]=(byte)mm;deform129Mm[i+1]=(byte)(mm>>8);
        }
        void Measure(ref Result r){
            float frame=0,wl=0,wr=0,wf=0,wb=0;
            for(int i=0;i<Count;i++){
                var p=offsets[i];
                var rounded=new Vector3(Round(p.x),Round(p.y),Round(p.z));
                if(rounded.sqrMagnitude>nodes[i].limit*nodes[i].limit)
                    rounded=new Vector3((int)(p.x*1000)*.001f,(int)(p.y*1000)*.001f,(int)(p.z*1000)*.001f);
                offsets[i]=rounded;
                Deform129Write(6*i,rounded.x);Deform129Write(6*i+2,rounded.y);Deform129Write(6*i+4,rounded.z);
            }
            // Glass stress reads the next row. Use the same millimeters a snapshot restores.
            for(int i=0;i<Count;i++){
                int x=i%5,y=i/5%4,z=i/20;
                var p=offsets[i];
                float m=Length(p);
                var pos=Position(bounds,i);
                if((z==0||z==8)&&y<3){
                    float wt=p.z*p.z;
                    if(z==8){wf+=wt;r.nose126+=pos*wt;}
                    else{wb+=wt;r.tail126+=pos*wt;}
                }
                if((x==0||x==4)&&z>=1&&z<=7&&y>0&&y<3){
                    float side=x==0?p.x:-p.x;
                    if(side>.003f){
                        float wt=side*side;
                        if(x==0){r.left=Math.Max(r.left,side);wl+=wt;r.doorL126+=pos*wt;}
                        else{r.right=Math.Max(r.right,side);wr+=wt;r.doorR126+=pos*wt;}
                        if(side>.115f)r.parts|=x==0?LeftDoor:RightDoor;
                    }
                }
                r.peak=Math.Max(r.peak,m);r.ratio=Math.Max(r.ratio,m/nodes[i].limit);
                if(z>=2&&z<=6&&y<3&&x>0&&x<4)r.cage=Math.Max(r.cage,m);
                if(z==8&&y<3){
                    r.front=Math.Max(r.front,-p.z);
                    if(-p.z>.108f&&x!=2)r.parts|=x<2?LeftLamp:RightLamp;
                    if(-p.z>.26f&&x!=2)r.parts|=x<2?DropL126:DropR126;
                    if(-p.z>.225f&&y<=1)r.parts|=Front;
                    if(-p.z>.175f&&y==2)r.parts|=Hood;
                }
                if(z==0&&y<3){r.rear=Math.Max(r.rear,p.z);if(m>.24f)r.parts|=Back;}
                if((x==0||x==4)&&(y==0||y==1&&pitch.y<.71f)&&(z==1||z==7)){
                    if(z==7){if(x==0)r.lf=Math.Max(r.lf,m);else r.rf=Math.Max(r.rf,m);}
                    else {if(x==0)r.lr=Math.Max(r.lr,m);else r.rr=Math.Max(r.rr,m);}
                }
                if(z<2||z>6)continue;
                if(y==3)r.top=Math.Max(r.top,-p.y);
                if(y>=2&&(z==2||z==6||x==0||x==4||y==3)){
                    float bend=Math.Max(m,z==6?Length(p-offsets[i+20])*.68f:0);
                    if(bend>frame){frame=bend;r.crack=Position(bounds,i);}
                }
            }
            // A bent rail can move both mounts. Only a predominantly lateral blow can shear one off.
            r.parts|=Dent154Mirror(patch,bounds);
            if(wl>0)r.doorL126/=wl;
            if(wr>0)r.doorR126/=wr;
            if(wf>0)r.nose126/=wf;
            if(wb>0)r.tail126/=wb;
            if(r.front>.34f)r.parts|=Grille126|Hood;
            if(r.rear>.29f)r.parts|=Lid126;
            if(r.top>.095f)r.parts|=Roof126|Glass;
            if(frame>.046f||(r.parts&(LeftDoor|RightDoor))!=0)r.parts|=Glass;
        }
#if AMHERST_TESTS
        internal static Deform124Patch Case(int test,Bounds box){
            var c=box.min+box.size*.5f;
            var nose=new Vector3(c.x,box.min.y+box.size.y*.34f,box.min.z+box.size.z);
            if(test==1)return Deform124Patch.Single(new Vector3(box.min.x,c.y,0),new Vector3(1,0,0),50/3.6f);
            if(test==5)return Deform124Patch.Single(new Vector3(.28f,nose.y,box.min.z),new Vector3(0,0,1),16);
            if(test==3)return Deform124Patch.Single(new Vector3(-.25f,box.min.y+box.size.y,.12f),new Vector3(0,-1,0),10);
            if(test!=2)return Deform124Patch.Single(nose,new Vector3(0,0,-1),test==0?50/3.6f:3.5f);
            var p=new Deform124Patch{count=4};
            for(int i=0;i<4;i++)p[i]=new Deform124Contact{
                point=nose+new Vector3((i-1.5f)*box.size.x*.275f,0,0),inward=new Vector3(0,0,-1),dv=6.25f};
            return p;
        }
#endif
        public void Execute(){
            Frame();
            var r=new Result();
            if(patch.count>0){
                r.initial=Load();
                for(int step=0;step<Steps;step++)r.remaining=Step();
                Settle();
            }
            Measure(ref r);result[0]=r;
        }
    }
}
