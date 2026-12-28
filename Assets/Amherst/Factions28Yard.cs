using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using YardPaint=Amherst.KerbsideKit.Paint;
using YardMesh=Amherst.KerbsideKit.Builder;

// Factions28: the yards, their things and bikes. The things are data (where, how large); they are drawn and lit only
// while the camera is near a yard. Nothing of the town is changed: no tree, building or road.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        const float Factions28Seen=220;                        // metres from the camera to a yard's centre
        enum Factions28Thing{Chair,Crate,Cafe,Planter,Board,Bin,Count}
        static readonly string[] factions28ThingNames={"LawnChair","Crate","CafeSet","Planter","AFrame","BinGrey"};
        // Where the things stand, in the yard's own frame (Factions28Ground.cs): a along U, b along V towards the road.
        // face: the point (a,b) a thing looks at. y: how far above the ground.
        readonly struct Factions28Spot{
            public readonly int yard;public readonly Factions28Thing thing;public readonly float a,b,faceA,faceB,y;
            public Factions28Spot(int yard,Factions28Thing thing,float a,float b,float faceA,float faceB,float y=0){
                this.yard=yard;this.thing=thing;this.a=a;this.b=b;this.faceA=faceA;this.faceB=faceB;this.y=y;
            }
        }
        static readonly Factions28Spot[] factions28Spots={
            new(0,Factions28Thing.Crate,6,-2,6,0),                                  // the table
            new(0,Factions28Thing.Chair,4.8f,-2,6,-2),new(0,Factions28Thing.Chair,7.2f,-2,6,-2),
            new(0,Factions28Thing.Crate,-10.21f,-8,-10.21f,0),new(0,Factions28Thing.Crate,-9.79f,-8,-9.79f,0),
            new(0,Factions28Thing.Crate,-10,-8,-9,0,.264f),
            new(0,Factions28Thing.Board,0,17,0,40),
            new(0,Factions28Thing.Bin,-6.5f,-9.5f,-6.5f,0),new(0,Factions28Thing.Bin,-5.6f,-9.7f,-5,0),
            new(0,Factions28Thing.Crate,1.7f,-8.7f,3,-6),new(0,Factions28Thing.Crate,2.2f,-8.4f,2,0),
            new(0,Factions28Thing.Crate,1.9f,-8.55f,0,0,.264f),new(0,Factions28Thing.Chair,3,-6.2f,6,-2),
            new(0,Factions28Thing.Chair,-9,1.6f,-6,3),new(0,Factions28Thing.Crate,-8.8f,3.2f,-6,3),
            new(1,Factions28Thing.Cafe,-4,-6,-4,0),new(1,Factions28Thing.Crate,6.1f,-6,6.1f,0),
            new(1,Factions28Thing.Chair,4.9f,-6,6.1f,-6),new(1,Factions28Thing.Chair,7.3f,-6,6.1f,-6),
            new(1,Factions28Thing.Planter,-10,-4,-10,0),
            new(1,Factions28Thing.Board,0,16,0,40),
            new(1,Factions28Thing.Crate,6.7f,7.6f,4.5f,7),new(1,Factions28Thing.Crate,7.15f,7.9f,7,0),
            new(1,Factions28Thing.Crate,6.9f,7.75f,0,0,.264f),new(1,Factions28Thing.Crate,-7,6.3f,-4.5f,7),
            new(1,Factions28Thing.Bin,8.8f,-10,8,0),new(1,Factions28Thing.Chair,-2.6f,-2.2f,0,-1),
            new(1,Factions28Thing.Chair,2.6f,-2.4f,0,-1),new(1,Factions28Thing.Crate,2,.2f,0,-1),
        };
        static readonly Predicate<Neighborhood.PassingCar> factions28Van=c=>c.paint==Factions28VanPaint;
        const int Factions28VanPaint=10808;                    // slate grey (paint % 12 = 8), and nobody else's number

        sealed class Factions28Model{public Mesh near,far;public Material material;}
        readonly Factions28Model[] factions28Models=new Factions28Model[(int)Factions28Thing.Count];
        readonly Matrix4x4[] factions28Poses=new Matrix4x4[factions28Spots.Length];
        readonly Street20Props factions28Props=new();
        readonly List<Object> factions28Made=new List<Object>(32);
        readonly GameObject[] factions28BikeObjects=new GameObject[4];
        readonly Solid8Shape[][] factions28Fixed=new Solid8Shape[2][];
        readonly Solid8Shape[] factions28BikeShapes=new Solid8Shape[4];
        Mesh factions28Words;Material factions28Ink;
        Light factions28Lamp;
        readonly Mesh[] factions28Shop=new Mesh[2],factions28Glow=new Mesh[2];
        readonly Light[] factions28Lights=new Light[3];
        readonly Vector3[,] factions28LightsAt=new Vector3[2,3];
        Material factions28Finish,factions28Amber;
        Matrix4x4 factions28VanPose;
        readonly TriumphModel.ClubBike[] wheels32Bikes=new TriumphModel.ClubBike[2];
        readonly MeshFilter[] wheels32Filters=new MeshFilter[4];
        readonly MeshRenderer[] wheels32Views=new MeshRenderer[4];
        readonly bool[] wheels32Close=new bool[4];
        Texture2D wheels32BikeAtlas;
        bool wheels32DetailDone;
#if AMHERST_TESTS
        double wheels32BikePeakMs;
#endif
        int factions28BikeState;                               // 0: the pack is being read, 1: made, -1: none
        bool factions28YardBuilt,factions28YardShown,factions28YardBroken,factions28Dark;

        void Factions28YardStart(){                            // during loading: props, van, bikes
            if(factions28YardBuilt||data==null)return;
            try{
                for(int i=0;i<4;i++){
                    var b=factions28Bikes[i];
                    b.map=Factions28Page.At(1,-4.5f+3*i,7);b.yaw=WorldData.Heading(Factions28Page.V[1]);
                }
                // The van: nose along U, side on to the road.
                Vector2 van=Factions28Page.At(0,-2,-7),along=Factions28Page.U[0];
                factions28VanPose=Matrix4x4.TRS(data.World(van,.012f),data.Orientation(van,WorldData.Heading(along)),Vector3.one);
                var solids=new List<Solid8Shape>[]{new List<Solid8Shape>(8),new List<Solid8Shape>(8)};
                solids[0].Add(Factions28Box(van,along,.99f,2.44f,1.95f));
                for(int i=0;i<factions28Spots.Length;i++){
                    var spot=factions28Spots[i];
                    Vector2 at=Factions28Page.At(spot.yard,spot.a,spot.b),to=(Factions28Page.At(spot.yard,spot.faceA,spot.faceB)-at).normalized;
                    var forward=new Vector3(to.x,0,-to.y);
                    factions28Poses[i]=Matrix4x4.TRS(data.World(at,spot.y),Quaternion.LookRotation(forward,Vector3.up),Vector3.one);
                    // Chairs are sat on; they are not solid.
                    switch(spot.thing){
                        case Factions28Thing.Crate:if(spot.y==0)solids[spot.yard].Add(Factions28Box(at,to,.21f,.16f,spot.a< -9?.53f:.27f));break;
                        case Factions28Thing.Cafe:solids[spot.yard].Add(Factions28Box(at,to,.88f,.38f,.88f));break;
                        case Factions28Thing.Planter:solids[spot.yard].Add(Factions28Box(at,to,.63f,.3f,.87f));break;
                        case Factions28Thing.Bin:solids[spot.yard].Add(Factions28Box(at,to,.34f,.37f,1.1f));break;
                        case Factions28Thing.Board:solids[spot.yard].Add(Factions28Box(at,to,.31f,.31f,1));break;
                    }
                }
                for(int y=0;y<2;y++){
                    Factions28Workshop(y,solids[y]);
                    factions28Fixed[y]=solids[y].ToArray();
                }
                for(int i=0;i<4;i++)factions28BikeShapes[i]=Factions28Box(factions28Bikes[i].map,Factions28Page.V[1],.3f,1.1f,1.1f);
                factions28YardBuilt=true;
                if(!Valley.Headless)Factions28YardArt();
            }catch(Exception e){Factions28YardFail(e);}
        }
        // The server builds the very same footprints, without making render assets.
        // The road is in the +V direction. The open gate leaves room for the run to the bikes.
        void Factions28Workshop(int yard,List<Solid8Shape> solids){
            var u=Factions28Page.U[yard];var v=Factions28Page.V[yard];
            var metal=Valley.Headless?null:new YardMesh();
            var glow=Valley.Headless?null:new YardMesh();
            var coat=yard==0?YardPaint.ChairTeal:YardPaint.NewsRed;
            Vector2 At(float a,float b)=>Factions28Page.At(yard,a,b);
            void Place(float a,float b,Vector2 face,float wide,float deep,float high,Action<YardMesh> draw){
                var p=At(a,b);
                solids.Add(Factions28Box(p,face,wide,deep,high));
                if(metal==null)return;
                int start=metal.VertexCount,lit=glow.VertexCount;
                draw(metal);
                var rotation=Quaternion.LookRotation(new Vector3(face.x,0,-face.y));
                metal.PlaceFrom(start,data.World(p),rotation);
                glow.PlaceFrom(lit,data.World(p),rotation);
            }
            Place(2,-10.5f,v,1.18f,.44f,1.53f,Factions28Bench);
            Place(3.85f,-10.3f,v,.48f,.32f,1.02f,b=>Factions28Tools(b,coat));
            Place(6.25f,-10,u,.37f,1.14f,1.26f,b=>Factions28Frame(b,coat));
            Place(8.2f,-8.4f,v,.41f,.41f,1.04f,b=>Factions28Tyres(b,4));
            Place(9.05f,-8.55f,v,.41f,.41f,.52f,b=>Factions28Tyres(b,2));
            Place(-10.7f,-9.55f,v,.31f,.31f,.88f,b=>Factions28Drum(b,coat));
            Place(-9.98f,-9.7f,v,.31f,.31f,.88f,b=>Factions28Drum(b,YardPaint.MailBlue));
            Place(-9.1f,-5.65f,u,.42f,.4f,1.02f,Factions28Grill);
            Place(-9.55f,-.85f,u,1.24f,.5f,.95f,b=>Factions28Sofa(b,coat));
            float fireA=yard==0?-4.15f:-2.8f,fireB=yard==0?3:1.25f;
            Place(fireA,fireB,v,.32f,.32f,.91f,b=>Factions28Drum(b,YardPaint.Bark,glow));
            factions28LightsAt[yard,0]=data.World(At(fireA,fireB),1.18f);
            // Back screens, short returns, and two braced gate leaves folded open.
            for(int side=-1;side<=1;side+=2){
                Place(7.5f*side,-12.2f,v,5.4f,.13f,1.84f,b=>Factions28Fence(b,10.8f,true));
                Place(12.8f*side,-9.2f,-side*u,3,.13f,1.84f,b=>Factions28Fence(b,6,true));
                Place(9.9f*side,13,-v,3.2f,.13f,1.18f,b=>Factions28Fence(b,6.4f,false));
                Place(6.7f*side,11.5f,side*u,1.5f,.08f,1.18f,b=>Factions28Gate(b,coat));
            }
            // Cable anchors and collision use the same ground samples. No terminal floats on a slope.
            Vector3 Anchor(float a,float b){
                Place(a,b,v,.095f,.095f,4.6f,m=>{
                    m.Cyl(0,0,-.04f,4.56f,.068f,YardPaint.Iron,8);
                    m.Cyl(0,0,0,.38f,.095f,YardPaint.Concrete,8);
                    m.Cyl(0,0,4.5f,4.63f,.085f,coat,8);
                });
                return data.World(At(a,b),4.52f);
            }
            var left=Anchor(-11.7f,-7.4f);var front=Anchor(-9.7f,6.1f);
            var right=Anchor(10,2);var back=Anchor(11,-8.25f);
            if(metal==null)return;
            void Cable(Vector3 a,Vector3 z,int lamp){
                const int steps=12;
                Vector3 prev=a;
                for(int i=1;i<=steps;i++){
                    float t=i/(float)steps;
                    var p=Vector3.Lerp(a,z,t)-Vector3.up*(3.3f*t*(1-t));
                    metal.Tube(prev,p,.014f,.014f,YardPaint.Black,4,false,false);
                    if(i<steps){
                        metal.Tube(p,p-Vector3.up*.13f,.024f,.032f,YardPaint.Iron,5,false,false);
                        glow.Ball(p-Vector3.up*.18f,.068f,.086f,YardPaint.White,6,3);
                    }
                    if(lamp>0&&i==steps/2)factions28LightsAt[yard,lamp]=p-Vector3.up*.23f;
                    prev=p;
                }
            }
            Cable(left,front,0);Cable(front,right,1);Cable(right,back,0);Cable(back,left,2);
            // Neither the paint nor the lights use a normal map.
            factions28Shop[yard]=metal.Make("Yard workshop",tangents:false);
            factions28Glow[yard]=glow.Make("Yard bulbs and coals",tangents:false);
            factions28Made.Add(factions28Shop[yard]);factions28Made.Add(factions28Glow[yard]);
        }

        static void Factions28Fence(YardMesh b,float length,bool screen){
            int spans=Mathf.CeilToInt(length/2.8f);
            for(int i=0;i<=spans;i++){
                float x=length*(i/(float)spans-.5f);
                b.Cyl(x,0,-.1f,screen?1.82f:1.16f,.078f,YardPaint.Iron,8);
                b.Cyl(x,0,screen?1.8f:1.14f,screen?1.86f:1.2f,.085f,YardPaint.Silver,8,.04f);
            }
            for(int i=0;i<3;i++){
                float h=.28f+(screen?.61f:.39f)*i;
                b.Tube(new Vector3(-length/2,h,0),new Vector3(length/2,h,0),.038f,.038f,YardPaint.Iron,6);
            }
            if(!screen)return;
            int boards=Mathf.FloorToInt(length/.29f);
            for(int i=0;i<boards;i++){
                float x=((i+.5f)/boards-.5f)*length,h=1.53f+.17f*Valley.Hash01(i,920);
                b.Box(new Vector3(x,.12f+h*.5f,.077f),new Vector3(length/boards-.014f,h,.055f),
                    i%5==1?YardPaint.Wood:YardPaint.OldWood,topX:.98f);
            }
        }
        static void Factions28Gate(YardMesh b,YardPaint coat){
            for(int i=0;i<5;i++){
                float h=.21f+.22f*i;
                b.Tube(new Vector3(-1.47f,h,0),new Vector3(1.47f,h,0),.032f,.032f,coat,8);
            }
            for(int s=-1;s<=1;s+=2){
                b.Cyl(s*1.47f,0,.18f,1.13f,.038f,YardPaint.Silver,8);
                b.Tube(new Vector3(0,.21f,0),new Vector3(s*1.47f,1.09f,0),.024f,.024f,coat,6);
                b.Box(new Vector3(s*1.23f,1.09f,0),new Vector3(.22f,.07f,.072f),YardPaint.White);
            }
        }
        static void Factions28Bench(YardMesh b){
            for(int s=-1;s<=1;s+=2){
                for(int z=-1;z<=1;z+=2)b.Box(new Vector3(s, .44f,z*.32f),new Vector3(.082f,.94f,.082f),YardPaint.Iron);
                b.Box(new Vector3(s,1.2f,-.34f),new Vector3(.065f,.7f,.065f),YardPaint.Iron);
            }
            b.Box(new Vector3(0,.26f,0),new Vector3(2,.064f,.64f),YardPaint.OldWood);
            b.Box(new Vector3(0,.92f,0),new Vector3(2.35f,.085f,.86f),YardPaint.Wood);
            b.Box(new Vector3(0,1.26f,-.35f),new Vector3(2,.53f,.04f),YardPaint.Bark);
            // Hanging combination spanners, paint tins, a vice with a cross handle.
            for(int i=0;i<7;i++){
                float x=-.84f+i*.155f;
                b.Tube(new Vector3(x,1.15f+i*.024f,-.305f),new Vector3(x,1.42f,-.305f),.015f,.015f,YardPaint.Silver,6);
                b.Ring(new Vector3(x,1.45f,-.305f),Vector3.right,Vector3.up,.031f,.01f,YardPaint.Silver,7);
            }
            for(int i=0;i<3;i++){
                float x=.36f+i*.21f;
                b.Cyl(x,-.06f,.96f,1.19f,.087f,i==0?YardPaint.MailBlue:YardPaint.NewsRed,12);
                b.Cyl(x,-.06f,1.19f,1.21f,.09f,YardPaint.Silver,12);
            }
            b.Box(new Vector3(-.7f,1.03f,.25f),new Vector3(.32f,.14f,.22f),YardPaint.MailBlue);
            for(int s=-1;s<=1;s+=2)b.Box(new Vector3(-.7f+s*.096f,1.15f,.25f),new Vector3(.08f,.11f,.24f),YardPaint.Iron);
            b.Cyl(-.91f,.25f,.94f,1.16f,.012f,YardPaint.Silver,6);
        }
        static void Factions28Tools(YardMesh b,YardPaint coat){
            for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2)
                b.Tube(new Vector3(.36f*s,.07f,.21f*z),new Vector3(.36f*s+.045f,.07f,.21f*z),.077f,.077f,YardPaint.Rubber,10,true);
            b.Box(new Vector3(0,.55f,0),new Vector3(.91f,.82f,.56f),YardPaint.Iron);
            for(int i=0;i<6;i++){
                float h=.21f+.13f*i;
                b.Box(new Vector3(0,h,.276f),new Vector3(.87f,.118f,.056f),coat);
                b.Box(new Vector3(0,h+.027f,.31f),new Vector3(.69f,.02f,.032f),YardPaint.Silver);
            }
            b.Box(new Vector3(0,.98f,0),new Vector3(.95f,.055f,.59f),YardPaint.Rubber);
        }
        // Revolve a rounded tyre profile with an open centre. The same section stands on the bike.
        static void Factions28Tyre(YardMesh b,Vector3 centre,bool wheel){
            const int n=16;
            Vector3 P(int i,float r,float h){
                float angle=2*Mathf.PI*i/n,x=r*Mathf.Cos(angle),z=r*Mathf.Sin(angle);
                return centre+(wheel?new Vector3(h*.75f,z,x)*.9f:new Vector3(x,h,z));
            }
            void Band(float r,float h,float end,float y,YardPaint finish){
                for(int i=0;i<n;i++){
                    var a=P(i,r,h);var d=P(i,end,y);
                    var normal=P(i,y-h,r-end)-centre;
                    b.Quad(a,P(i+1,r,h),P(i+1,end,y),d,normal,finish);
                }
            }
            Band(.203f,-.12f,.31f,-.12f,YardPaint.Rubber);
            Band(.31f,-.12f,.37f,-.08f,YardPaint.Iron);
            Band(.37f,-.08f,.37f,.08f,YardPaint.Rubber);
            Band(.37f,.08f,.31f,.12f,YardPaint.Iron);
            Band(.31f,.12f,.203f,.12f,YardPaint.Rubber);
            Band(.203f,.12f,.203f,-.12f,YardPaint.Black);
        }
        static void Factions28Tyres(YardMesh b,int count){
            for(int i=0;i<count;i++)Factions28Tyre(b,new Vector3(.026f*(i%2),.12f+.24f*i,0),false);
        }
        static void Factions28Drum(YardMesh b,YardPaint coat,YardMesh fire=null){
            b.Tube(Vector3.zero,Vector3.up*.88f,.292f,.292f,coat,20,false,false);
            for(int i=0;i<4;i++){
                float h=.012f+i*.28f;
                b.Tube(Vector3.up*h,Vector3.up*(h+.032f),.306f,.306f,YardPaint.Iron,20,false,false);
            }
            b.Cyl(0,0,.35f,fire==null?.877f:.81f,.291f,fire==null?coat:YardPaint.Black,20);
            if(fire==null){
                b.Cyl(.17f,0,.875f,.91f,.042f,YardPaint.Silver,10);
                b.Cyl(-.17f,0,.875f,.9f,.025f,YardPaint.Iron,8);
                return;
            }
            fire.Ball(Vector3.up*.84f,.262f,.055f,YardPaint.Orange,12,3);
            for(int i=0;i<7;i++){
                var q=new Vector3(.14f*Mathf.Sin(i*2.7f),.88f,.14f*Mathf.Cos(i*2.7f));
                var tip=q+new Vector3(.05f,.14f+.23f*Valley.Hash01(i,10),.032f);
                fire.Tube(q,tip,.086f,.002f,YardPaint.Orange,7);
            }
        }
        static void Factions28Grill(YardMesh b){
            for(int i=0;i<3;i++){
                var dir=Quaternion.Euler(0,120*i,0)*Vector3.forward;
                b.Tube(dir*.34f,Vector3.up*.72f+dir*.16f,.02f,.02f,YardPaint.Silver,7);
            }
            b.Cyl(0,0,.54f,.67f,.13f,YardPaint.Black,16,.31f);
            b.Cyl(0,0,.67f,.8f,.31f,YardPaint.Black,20,.36f);
            b.Ring(Vector3.up*.81f,Vector3.right,Vector3.forward,.355f,.02f,YardPaint.Silver,20);
            for(int i=-6;i<=6;i++){
                float z=i*.05f,x=Mathf.Sqrt(.125f-z*z);
                b.Tube(new Vector3(-x,.82f,z),new Vector3(x,.82f,z),.007f,.007f,YardPaint.Silver,4);
            }
            for(int i=-1;i<=1;i++)b.Cyl(i*.16f,.05f,.825f,.87f,.067f,YardPaint.Soil,10);
        }
        static void Factions28Sofa(YardMesh b,YardPaint coat){
            for(int s=-1;s<=1;s+=2){
                for(int z=-1;z<=1;z+=2)b.Cyl(s*1.02f,z*.36f,-.02f,.19f,.052f,YardPaint.Bark,8);
                b.Box(new Vector3(s*1.085f,.42f,0),new Vector3(.26f,.56f,.91f),coat);
                b.Tube(new Vector3(s*1.085f,.69f,-.45f),new Vector3(s*1.085f,.69f,.45f),.137f,.137f,coat,12,true);
            }
            b.Box(new Vector3(0,.22f,0),new Vector3(2.38f,.22f,.92f),YardPaint.Iron);
            for(int i=-1;i<=1;i++){
                float x=.635f*i;
                b.Box(new Vector3(x,.386f,.058f),new Vector3(.624f,.17f,.63f),coat,topX:.95f);
                b.Tube(new Vector3(x-.31f,.386f,.37f),new Vector3(x+.31f,.386f,.37f),.086f,.086f,coat,10,true);
                b.Box(new Vector3(x,.655f,-.317f),new Vector3(.624f,.56f,.25f),coat,Quaternion.Euler(-10,0,0),.95f);
                b.Tube(new Vector3(x-.292f,.92f,-.364f),new Vector3(x+.292f,.92f,-.364f),.124f,.124f,coat,12,true);
                b.Ball(new Vector3(x,.685f,-.192f),.025f,.025f,YardPaint.Straw,6,3);
            }
        }
        // Stripped motorcycle on a service stand. Rear wheel fitted, forks empty, engine fins exposed.
        static void Factions28Frame(YardMesh b,YardPaint coat){
            var hub=new Vector3(0,.34f,-.7f);
            Factions28Tyre(b,hub,true);
            for(int i=0;i<10;i++)b.Tube(hub,hub+Quaternion.Euler(36*i,0,0)*Vector3.up*.185f,.013f,.013f,YardPaint.Silver,5);
            b.Tube(hub-Vector3.right*.105f,hub+Vector3.right*.105f,.079f,.079f,YardPaint.Iron,12,true);
            for(int s=-1;s<=1;s+=2){
                var side=Vector3.right*(.125f*s);
                var neck=side+new Vector3(0,.91f,.4f);var pivot=side+new Vector3(0,.33f,-.09f);
                var seat=side+new Vector3(0,.69f,-.31f);
                b.Tube(hub+side,pivot,.03f,.03f,YardPaint.Iron,7);
                b.Tube(hub+side,seat,.037f,.037f,YardPaint.Silver,7);
                b.Tube(pivot,seat,.03f,.03f,coat,7);
                b.Tube(seat,neck,.027f,.027f,coat,7);
                b.Tube(pivot,neck,.035f,.035f,coat,7);
                b.Tube(new Vector3(0,.18f,.82f)+side,neck+new Vector3(0,.19f,-.1f),.034f,.024f,YardPaint.Silver,10);
                b.Tube(new Vector3(0,1.1f,.3f)+side,new Vector3(.34f*s,1.17f,.25f),.024f,.025f,YardPaint.Black,8);
            }
            b.Box(new Vector3(0,.14f,.09f),new Vector3(.54f,.31f,.5f),YardPaint.Red,topX:.82f);
            for(int i=0;i<6;i++)b.Cyl(0,.08f,.32f+.05f*i,.358f+.05f*i,.182f,YardPaint.Iron,14);
            b.Ball(new Vector3(0,.85f,.09f),.224f,.13f,coat,14,6);
            b.Cyl(0,.1f,.97f,1,.046f,YardPaint.Silver,10);
        }

        // A box by its place, the way it faces, half width, half length and height.
        Solid8Shape Factions28Box(Vector2 at,Vector2 forward,float wide,float deep,float high){
            float ground=data.Height(at);
            return new Solid8Shape{c=at,axis=new Vector2(-forward.y,forward.x),hx=wide,hz=deep,y0=ground-.2f,y1=ground+high,
                walk=.22f,source=Solid8Source.Prop};
        }
        // Brought up to date when asked. A lying bike is low, and lies over to its left, the side of the stand.
        Solid8Shape Factions28BikeShape(int i){
            var b=factions28Bikes[i];var s=factions28BikeShapes[i];
            var forward=WorldData.Direction(b.yaw);
            bool down=b.fallen;
            s.c=b.map+(down?new Vector2(forward.y,-forward.x)*.55f:Vector2.zero);
            s.axis=new Vector2(-forward.y,forward.x);
            s.hx=down?.55f:.3f;
            s.y1=s.y0+.2f+(down?.5f:1.1f);
            return s;
        }
        void Factions28YardArt(){
            factions28Finish=kerbside?.field.material;
            if(!factions28Finish){
                var paint=KerbsideKit.Atlas();
                factions28Finish=Neighborhood.NewLit(paint,.34f);
                factions28Made.Add(paint);factions28Made.Add(factions28Finish);
            }
            factions28Amber=Street13Glow(new Color(1,.43f,.11f),3600);
            factions28Made.Add(factions28Amber);
            for(int i=0;i<factions28Lights.Length;i++){
                var go=new GameObject(i==0?"Yard barrel":"Yard string lights");
                factions28Made.Add(go);
                var light=factions28Lights[i]=go.AddComponent<Light>();
                light.enabled=false;light.type=LightType.Point;light.shadows=LightShadows.None;
                light.range=i==0?6:14;
                light.color=i==0?new Color(1,.44f,.14f):new Color(1,.82f,.56f);
                light.intensity=LampLight(i==0?4600:17500);
            }
            for(int i=0;i<(int)Factions28Thing.Count;i++){
                string name="Props29/"+factions28ThingNames[i]+"/"+factions28ThingNames[i];
                var model=Resources.Load<GameObject>(name);
                var made=factions28Models[i]=new Factions28Model{material=Resources.Load<Material>(name)};
                if(!model){Debug.LogError("AMHERST factions28: Resources/"+name+" is missing");continue;}
                foreach(var part in model.GetComponentsInChildren<MeshFilter>()){
                    if(part.name.EndsWith("_LOD0"))made.near=part.sharedMesh;else if(part.name.EndsWith("_LOD1"))made.far=part.sharedMesh;
                }
            }
            // The words lie on both sloping faces of the A-frame.
            var words=Resources.Load<Texture2D>("Factions28/board");
            var ink=words?Valley.NewMaterial("Lit"):null;
            if(!ink)return;
            ink.name="Factions28 board";ink.SetTexture("_BaseMap",words);ink.SetColor("_BaseColor",Color.white);ink.SetFloat("_Smoothness",.2f);
            var v=new Vector3[8];var uv=new Vector2[8];var t=new int[12];
            for(int face=0;face<2;face++){
                float side=face==0?1:-1;
                int k=face*4;
                v[k]=new Vector3(-.23f*side,.19f,.246f*side);v[k+1]=new Vector3(.23f*side,.19f,.246f*side);
                v[k+2]=new Vector3(.23f*side,.93f,.047f*side);v[k+3]=new Vector3(-.23f*side,.93f,.047f*side);
                // Seen from outside, +x of this face is on the reader's left.
                uv[k]=new Vector2(1,0);uv[k+1]=new Vector2(0,0);uv[k+2]=new Vector2(0,1);uv[k+3]=new Vector2(1,1);
                int n=face*6;
                t[n]=k;t[n+1]=k+1;t[n+2]=k+2;t[n+3]=k;t[n+4]=k+2;t[n+5]=k+3;
                for(int i=k;i<k+4;i++)v[i]+=new Vector3(0,.001f,.005f*side);
            }
            var quad=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Factions28 words",vertices=v,uv=uv,triangles=t};
            quad.RecalculateNormals();quad.RecalculateBounds();
            factions28Words=quad;factions28Ink=ink;
            factions28Made.Add(quad);factions28Made.Add(ink);
        }
        // Once, as soon as the Triumph pack is read, wherever the player is.
        void Factions28BikesMake(){
            if(!wheels32BikeAtlas)wheels32BikeAtlas=Resources.Load<Texture2D>("Factions28/bike");
            if(!wheels32BikeAtlas){factions28BikeState=-1;Debug.LogError("Missing Factions28/bike");return;}
            int level=factions28BikeState==0?1:0;
            var data=wheels32Bikes[level]??=new TriumphModel.ClubBike();
#if AMHERST_TESTS
            double began=Time.realtimeSinceStartupAsDouble;
#endif
            int state=TriumphModel.Factions28Club(wheels32BikeAtlas,4,factions28Made,data,level);
#if AMHERST_TESTS
            if(level==0)wheels32BikePeakMs=Math.Max(wheels32BikePeakMs,1000*(Time.realtimeSinceStartupAsDouble-began));
#endif
            if(state==0)return;
            if(state<0)Debug.LogError("Missing club bike LOD"+level+" "+data.error);
            if(level==0){wheels32DetailDone=true;return;}
            factions28BikeState=state;
            if(state<0)return;
            for(int i=0;i<4;i++){
                var go=new GameObject("LooseGravel bike "+(i+1));
                wheels32Filters[i]=go.AddComponent<MeshFilter>();
                wheels32Filters[i].sharedMesh=data.mesh;
                var renderer=wheels32Views[i]=go.AddComponent<MeshRenderer>().Unbounced();
                renderer.sharedMaterials=data.materials[i];
                renderer.shadowCastingMode=ShadowCastingMode.On;
                go.SetActive(false);
                factions28BikeObjects[i]=go;
            }
        }
        void Factions28YardReset(){}                                           // any teleport
        void Factions28YardDispose(){                                          // free what Start made
            Factions28YardHide();
            factions28Props.Dispose();
            foreach(var made in factions28Made)if(made)Destroy(made);
            factions28Made.Clear();
            for(int i=0;i<4;i++){if(factions28BikeObjects[i])Destroy(factions28BikeObjects[i]);factions28BikeObjects[i]=null;}
            wheels32BikeAtlas=null;
            wheels32DetailDone=false;
#if AMHERST_TESTS
            wheels32BikePeakMs=0;
#endif
            System.Array.Clear(wheels32Bikes,0,2);
            System.Array.Clear(wheels32Close,0,4);
            System.Array.Clear(wheels32Filters,0,4);
            System.Array.Clear(wheels32Views,0,4);
            if(factions28Lamp)Destroy(factions28Lamp.gameObject);
            factions28Lamp=null;factions28Words=null;factions28Ink=null;
            factions28YardBuilt=false;factions28BikeState=0;factions28YardBroken=false;
        }
        void Factions28YardHide(){
            if(!factions28YardShown)return;
            factions28YardShown=false;
            factions28Props.Finish();                                          // nothing was put: everything goes off
            town?.passing.RemoveAll(factions28Van);
            foreach(var bike in factions28BikeObjects)if(bike)bike.SetActive(false);
            if(factions28Lamp)factions28Lamp.enabled=false;
            foreach(var light in factions28Lights)if(light)light.enabled=false;
        }
        void Factions28YardFail(Exception e){
            factions28YardBroken=true;
            Debug.LogException(e);
            try{Factions28YardHide();}catch(Exception again){Debug.LogException(again);}
            Factions28Fault(e);
        }
        void Factions28YardLate(float dt){                     // props, van, bikes, bats and pistols in hands
            if(!factions28YardBuilt||factions28YardBroken||Valley.Headless)return;
            try{Factions28YardDraw(dt);}
            catch(Exception e){Factions28YardFail(e);}
        }
        void Factions28YardDraw(float dt){
            if(factions28BikeState>=0&&!wheels32DetailDone)Factions28BikesMake();
            // The fall goes on wherever the camera is, so that nobody watches an old one.
            for(int i=0;i<4;i++){
                var b=factions28Bikes[i];
                b.fall=Mathf.MoveTowards(b.fall,b.fallen?1:0,dt/.7f);
            }
            if(!lens)return;
            var eye=lens.transform.position;
            var map=new Vector2(eye.x,-eye.z);
            int yard=(map-Factions28Page.Centre[0]).sqrMagnitude<(map-Factions28Page.Centre[1]).sqrMagnitude?0:1;
            if((map-Factions28Page.Centre[yard]).sqrMagnitude>Factions28Seen*Factions28Seen){Factions28YardHide();return;}
            factions28YardShown=true;

            // One shared atlas pass for the yard, one for the coals and bulbs.
            factions28Props.Put(factions28Shop[yard],factions28Finish,Matrix4x4.identity,cast:true);
            factions28Props.Put(factions28Glow[yard],factions28Amber,Matrix4x4.identity,receive:false);
            for(int i=0;i<factions28Spots.Length;i++){
                var spot=factions28Spots[i];
                if(spot.yard!=yard)continue;
                var model=factions28Models[(int)spot.thing];
                if(model==null)continue;
                var pose=factions28Poses[i];
                bool close=((Vector3)pose.GetColumn(3)-eye).sqrMagnitude<30*30;
                factions28Props.Put(close||!model.far?model.near:model.far,model.material,pose,cast:close);
                if(spot.thing==Factions28Thing.Board)factions28Props.Put(factions28Words,factions28Ink,pose);
            }
            Factions28Weapons(yard,dt);
            factions28Props.Finish();

            town.passing.RemoveAll(factions28Van);             // the list stays as it is while the game is paused
            if(yard==0)town.passing.Add(new Neighborhood.PassingCar{type=Cars18.Van,paint=Factions28VanPaint,parked=true,pose=factions28VanPose});

            int closest=-1,next=-1;
            float first=64,second=64;
            if(yard==1&&wheels32Bikes[0]?.mesh){
                for(int i=0;i<4;i++){
                    float d=(data.World(factions28Bikes[i].map)-eye).sqrMagnitude;
                    if(d<first){second=first;next=closest;first=d;closest=i;}
                    else if(d<second){second=d;next=i;}
                }
            }
            for(int i=0;i<4;i++){
                var bike=factions28BikeObjects[i];
                if(!bike)continue;
                if(bike.activeSelf!=(yard==1))bike.SetActive(yard==1);
                if(yard!=1)continue;
                var b=factions28Bikes[i];
                bool close=i==closest||i==next;
                var model=wheels32Bikes[close?0:1];
                if(wheels32Close[i]!=close){
                    wheels32Filters[i].sharedMesh=model.mesh;
                    wheels32Views[i].sharedMaterials=model.materials[i];
                    wheels32Close[i]=close;
                }
                float e=b.fall*b.fall;                         // it gathers speed
                Vector2 way=WorldData.Direction(b.yaw);
                var forward=data.World(b.map+way)-data.World(b.map-way);
                var turn=Quaternion.LookRotation(forward.normalized,Vector3.up)*
                    Quaternion.AngleAxis(Mathf.Lerp(model.lean,TriumphModel.Factions28Lying,e),Vector3.forward);
                bike.transform.SetPositionAndRotation(data.World(b.map,model.lift*e),turn);
            }
            Factions28Headlamp(yard);
        }
        // Bats hang from the right hand and follow the arm; pistols are held as the town holds them.
        void Factions28Weapons(int yard,float dt){
            if(!folkReady)return;
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if((uint)m.slot>=(uint)folks.Length||m.down||m.dead)continue;
                var f=folks[m.slot];
                if(!f.alive||f.rag!=null||f.near<0||f.faction28!=i+1)continue;
                var rig=folkPool[f.near];
                var ahead=rig.body.forward;
                var steps=rig.steps48;
                bool pistol=m.arm==Faction28Arm.Pistol;
                if(steps.visible48&&dt>0&&(pistol||steps.aim48>0)){
                    // Let the arms come down even after the prop is gone.
                    if(pistol){
                        var aim=ahead;
                        if((uint)m.target<(uint)factions28Who.Length){
                            var to=data.World(factions28Who[m.target].map,1.2f)-(rig.body.position+Vector3.up*1.34f);
                            if(to.sqrMagnitude>.04f)aim=to.normalized;
                        }
                        steps.target48=steps.aim48==0?aim:Vector3.RotateTowards(steps.target48,aim,9*dt,0);
                    }
                    steps.aim48=Mathf.MoveTowards(steps.aim48,pistol?1:0,dt*5);
                    Life21Upper arms=default;arms.Capture(rig);
                    Guns27Pose(rig,steps.target48);
                    arms.Blend(rig,Mathf.SmoothStep(0,1,steps.aim48));
                }
                if(m.arm==Faction28Arm.Bat){
                    if(!street13BatMesh||!street13Wood)continue;
                    var hand=rig.right;
                    var fore=(hand.wrist.position-hand.lower.position).normalized;
                    var axis=fore.y>-.6f?(fore+ahead*.25f).normalized:(ahead*.8f-Vector3.up*.45f).normalized;
                    factions28Props.Put(street13BatMesh,street13Wood,Matrix4x4.TRS(hand.wrist.position+fore*.06f-axis*.08f,
                        Quaternion.FromToRotation(Vector3.up,axis),Vector3.one),cast:true,receive:true);
                }else if(pistol){
                    var aim=steps.aim48>0?steps.target48:ahead;
                    if(!steps.visible48&&dt>0)Guns27Pose(rig,aim);
                    Guns27InHand(rig,aim);
                }
            }
        }
        // One headlamp stays on at night: the van's, or the first standing bike's.
        void Factions28Headlamp(int yard){
            if(yard==0&&Wreck31Van(out var van)&&Wreck31Dead(van.key)){
                if(factions28Lamp)factions28Lamp.enabled=false;
                return;
            }
            factions28Dark=Valley.Night>(factions28Dark?.14f:.22f);
            for(int i=0;i<factions28Lights.Length;i++){
                var light=factions28Lights[i];
                if(light.enabled!=factions28Dark)light.enabled=factions28Dark;
                if(factions28Dark)light.transform.position=factions28LightsAt[yard,i];
            }
            Transform bike=null;
            if(yard==1)for(int i=0;i<4&&!bike;i++)if(factions28BikeObjects[i]&&!factions28Bikes[i].fallen)bike=factions28BikeObjects[i].transform;
            bool on=factions28Dark&&(yard==0||bike);
            if(!on){if(factions28Lamp)factions28Lamp.enabled=false;return;}
            if(!factions28Lamp){
                var go=new GameObject("Factions28 headlamp");
                factions28Lamp=go.AddComponent<Light>();
                factions28Lamp.type=LightType.Spot;factions28Lamp.shadows=LightShadows.None;
                factions28Lamp.spotAngle=64;factions28Lamp.innerSpotAngle=34;factions28Lamp.range=24;
                factions28Lamp.color=new Color(1,.93f,.82f);factions28Lamp.intensity=LampLight(9000);
            }
            var dip=Quaternion.Euler(6,0,0);
            if(yard==0){
                Quaternion turn=factions28VanPose.rotation;
                factions28Lamp.transform.SetPositionAndRotation(factions28VanPose.MultiplyPoint3x4(new Vector3(.62f,.78f,2.47f)),turn*dip);
            }else factions28Lamp.transform.SetPositionAndRotation(bike.TransformPoint(new Vector3(0,.9f,.95f)),bike.rotation*dip);
            factions28Lamp.enabled=true;
        }
        // Puts lasting shapes into 'to' from n on and returns the new count. Asked at every walking step: no garbage.
        // Leave a few places free at the end of 'to': the player's car follows in Move10Gather.
        // Solid8Cars copies source, walk, circle, c, axis, hx, hz, r, y0 and y1 for the car colliders.
        int Factions28Shapes(Vector2 p,float reach,Solid8Shape[] to,int n){
            if(!factions28YardBuilt||factions28YardBroken||Valley.Failed("factions28"))return n;
            for(int y=0;y<2;y++){
                float far=reach+40;
                if((p-Factions28Page.Centre[y]).sqrMagnitude>far*far)continue;
                var own=factions28Fixed[y];
                for(int i=0;i<own.Length;i++)n=Factions28Add(own[i],p,reach,to,n);
                if(y==1&&factions28BikeState>=0)for(int i=0;i<4;i++)n=Factions28Add(Factions28BikeShape(i),p,reach,to,n);
            }
            return n;
        }
        static int Factions28Add(Solid8Shape s,Vector2 p,float reach,Solid8Shape[] to,int n){
            float far=s.Reach+reach;
            if(n<to.Length-4&&(s.c-p).sqrMagnitude<=far*far)to[n++]=s;
            return n;
        }
        // Solid for a member: inside a thing of the yard, with a body's width. Works without loaded streets.
        bool Factions28Bars(Vector2 to,int yard){
            if(!factions28YardBuilt||factions28YardBroken||(uint)yard>1||Valley.Failed("factions28"))return false;
            var own=factions28Fixed[yard];
            for(int i=0;i<own.Length;i++)if(own[i].Distance(to,out _)<own[i].walk)return true;
            if(yard==1&&factions28BikeState>=0)
                for(int i=0;i<4;i++){var s=Factions28BikeShape(i);if(s.Distance(to,out _)<s.walk)return true;}
            return false;
        }
        // A shot stopped by a thing of a yard: the van, a crate, the cafe set, the planter, the board or a standing
        // bike. True: it goes no farther than 'best', which is made shorter.
        bool Factions28Stops(Vector3 from,Vector3 dir,float least,ref float best,out bool van){
            van=false;
            if(!factions28YardBuilt||factions28YardBroken||Valley.Failed("factions28"))return false;
            var at=new Vector2(from.x,-from.z);
            bool stopped=false;
            for(int y=0;y<2;y++){
                float far=best+40;
                if((at-Factions28Page.Centre[y]).sqrMagnitude>far*far)continue;
                var own=factions28Fixed[y];
                for(int i=0;i<own.Length;i++)if(Factions28Meets(own[i],from,dir,least,ref best)){
                    stopped=true;van=y==0&&i==0; // first solid added by Factions28YardStart
                }
                if(y==1&&factions28BikeState>=0)for(int i=0;i<4;i++)
                    if(!factions28Bikes[i].fallen&&Factions28Meets(Factions28BikeShape(i),from,dir,least,ref best)){stopped=true;van=false;}
            }
            return stopped;
        }
        // The shape as a box in the world.
        static bool Factions28Meets(Solid8Shape s,Vector3 from,Vector3 dir,float least,ref float best){
            float x=from.x-s.c.x,y=-from.z-s.c.y,dx=dir.x,dy=-dir.z;           // on the map
            float near=0,far=best;
            if(!Guns27Slab(x*s.axis.x+y*s.axis.y,dx*s.axis.x+dy*s.axis.y,-s.hx,s.hx,ref near,ref far))return false;
            if(!Guns27Slab(y*s.axis.x-x*s.axis.y,dy*s.axis.x-dx*s.axis.y,-s.hz,s.hz,ref near,ref far))return false;
            if(!Guns27Slab(from.y,dir.y,s.y0,s.y1,ref near,ref far))return false;
            if(near<least||near>=best)return false;
            best=near;return true;
        }
        // Whether a thing stands between a pistol held at a and the body of somebody at b.
        bool Factions28Cover(Vector2 a,Vector2 b){
            var from=data.World(a,town.WalkLift(a)+1.38f);
            var to=data.World(b,town.WalkLift(b)+1.2f)-from;
            float far=to.magnitude;
            if(far<1)return false;
            float best=far-.3f;
            return Factions28Stops(from,to/far,0,ref best,out _);
        }
#if AMHERST_TESTS
        // What the textures and meshes made or brought by this feature take, for check 45. The props, the people's
        // sheets and the motorcycle's normal map are the town's and are not counted.
        long Factions28OwnBytes{get{
            long sum=0;
            foreach(var o in factions28Clothes)sum+=Factions28Size(o);
            foreach(var o in factions28Made)sum+=Factions28Size(o);
            if(factions28BikeState==1)sum+=Factions28Size(Resources.Load<Texture2D>("Factions28/bike"));
            if(factions28Ink)sum+=Factions28Size(factions28Ink.GetTexture("_BaseMap"));
            return sum;
        }}
        static long Factions28Size(Object o){
            long sum=0;
            if(o is Texture2D t)
                for(int m=0;m<t.mipmapCount;m++)
                    sum+=UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1,t.width>>m),Mathf.Max(1,t.height>>m),t.format);
            else if(o is Mesh mesh){
                for(int i=0;i<mesh.vertexBufferCount;i++)sum+=(long)mesh.vertexCount*mesh.GetVertexBufferStride(i);
                for(int i=0;i<mesh.subMeshCount;i++)sum+=(long)mesh.GetIndexCount(i)*(mesh.indexFormat==IndexFormat.UInt32?4:2);
            }
            return sum;
        }
#endif
    }
}
