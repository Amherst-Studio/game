using System.Collections.Generic;
using Amherst.Net16;
using UnityEngine;
using UnityEngine.Rendering;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        // Use the existing procedural dog and orchard crate, independently of
        // whether a chance encounter is running. The caller owns these copies.
        internal static Mesh[] Props22()
        {
            var v=new List<Vector3>(8);
            var t=new List<int>(36);
            Events16BoxAdd(v,t,Vector3.one*-.5f,Vector3.one*.5f);
            var corners=new List<Vector3>(36);
            for (int i=0;i<t.Count;i++) { corners.Add(v[t[i]]); t[i]=i; }
            var block=Events16Finish("Routine timber",corners,t);
            v.Clear(); t.Clear();
            Events16Ellipsoid(v,t,Vector3.zero,Vector3.one,10,6);
            return new[]{block,Events16Finish("Routine lens",v,t),Events16DogMeshMake(),
                Events16DogLegMeshMake(),Events16CrateMeshMake()};
        }
    }

    public sealed partial class Neighborhood
    {
        // SchoolFields already shares the body, glass, lettering and contact
        // meshes across its parked buses. Only the instancing materials are ours.
        internal int Coach22(Mesh[] meshes,Material[] paints)
        {
            int n=0;
            if (fields==null) return n;
            foreach (var layer in fields)
            {
                if (!layer.model || layer.model.transform.childCount==0 || n>=meshes.Length) continue;
                var part=layer.model.transform.GetChild(0);
                if (part.name!="Bus" || !part.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                meshes[n]=layer.surface;
                paints[n++]=new Material(renderer.sharedMaterial){enableInstancing=true};
            }
            return n;
        }
    }

    public sealed partial class Homecoming
    {
        // Keep a single small instance buffer per finish. Five stalls share
        // the same poles, boards, roof strips and striped valances.
        const int Pine22=0,Cream22=1,Green22=2,Brick22=3,Ochre22=4,Iron22=5,Red22=6,Amber22=7;
        sealed class KitDraw22
        {
            internal readonly Mesh[] parts=Events16Host.Props22(), coach=new Mesh[8];
            readonly Material[] paint=new Material[8], bus=new Material[8];
            readonly Matrix4x4[][] batches=new Matrix4x4[8][];
            readonly int[] used=new int[8];
            readonly Matrix4x4[] batch=new Matrix4x4[32];
            internal readonly int layers;
            int fruit;
            public KitDraw22(Neighborhood town)
            {
                layers=town.Coach22(coach,bus);
                var colours=new Color32[]{new Color32(151,96,52,255),new Color32(248,230,184,255),
                    new Color32(27,91,73,255),new Color32(164,48,27,255),new Color32(211,139,62,255),
                    new Color32(42,40,37,255),new Color32(240,21,7,255),new Color32(255,164,15,255)};
                for (int i=0;i<paint.Length;i++)
                {
                    batches[i]=new Matrix4x4[144];
                    var m=paint[i]=Valley.NewMaterial("Lit");
                    m.SetColor("_BaseColor",colours[i]);
                    m.SetFloat("_Smoothness",.26f);
                }
                LitGlow.Set(paint[Red22],new Color(11000,55,7));
                LitGlow.Set(paint[Amber22],new Color(8200,2450,45));
            }
            internal void Dispose()
            {
                foreach (var mesh in parts) if (mesh) Destroy(mesh);
                foreach (var m in paint) if (m) Destroy(m);
                foreach (var m in bus) if (m) Destroy(m);
            }
            static void Draw(Mesh mesh,Material mat,int sub,Matrix4x4[] poses,int count)
            {
                var rp=new RenderParams(mat){receiveShadows=true,shadowCastingMode=ShadowCastingMode.On,
                    motionVectorMode=MotionVectorGenerationMode.Camera};
                Graphics.RenderMeshInstanced(rp,mesh,sub,poses,count);
            }
            internal void Board(Matrix4x4 frame,int color,Vector3 at,Vector3 size,float angle=0)
            {
                if (used[color]<batches[color].Length)
                    batches[color][used[color]++]=frame*Matrix4x4.TRS(at,Quaternion.Euler(angle,0,0),size);
            }
            internal void Flush()
            {
                for (int i=0;i<used.Length;i++)
                {
                    if (used[i]>0) Draw(parts[0],paint[i],0,batches[i],used[i]);
                    used[i]=0;
                }
                if (fruit==0) return;
                Draw(parts[4],paint[Pine22],0,crates,fruit);
                Draw(parts[4],paint[Brick22],1,crates,fruit);
                fruit=0;
            }
            readonly Matrix4x4[] crates=new Matrix4x4[20];
            internal void Stall(Matrix4x4 m,int tint)
            {
                for (int i=-1;i<=1;i+=2)
                {
                    for (int j=-1;j<=1;j+=2)
                        Board(m,Iron22,new Vector3(1.15f*i,1,j*.77f),new Vector3(.045f,2.28f,.045f));
                    Board(m,Pine22,new Vector3(.91f*i,.33f,.42f),new Vector3(.09f,.94f,.46f));
                }
                Board(m,Pine22,new Vector3(0,.8f,.42f),new Vector3(2.25f,.085f,.65f));
                Board(m,tint,new Vector3(0,.56f,.738f),new Vector3(2.22f,.43f,.022f));
                for (int i=-3;i<=3;i++)
                {
                    int c=(i&1)==0 ? Cream22 : tint;
                    for (int j=-1;j<=1;j+=2)
                        Board(m,c,new Vector3(.38f*i,2.28f,j*.51f),new Vector3(.382f,.032f,1.09f),j*19);
                    Board(m,c,new Vector3(.38f*i,2.016f,1.015f),new Vector3(.38f,.19f,.03f));
                }
                for (int i=-1;i<=1;i++)
                    crates[fruit++]=m*Matrix4x4.Translate(new Vector3(i*.67f,.845f,.42f));
            }
            internal void Package(Matrix4x4 m)
            {
                Board(m,Ochre22,new Vector3(0,.117f,0),new Vector3(.34f,.234f,.275f));
                Board(m,Pine22,new Vector3(0,.117f,0),new Vector3(.052f,.238f,.278f));
                Board(m,Cream22,new Vector3(.091f,.237f,0),new Vector3(.088f,.003f,.125f));
            }
            internal void Coach(Matrix4x4 pose,bool blink,bool left)
            {
                // District coachwork faces -Z in the original school yard pack.
                batch[0]=pose*Matrix4x4.Rotate(Quaternion.Euler(0,180,0));
                for (int i=0;i<layers;i++) Draw(coach[i],bus[i],0,batch,1);
                if (!blink) return;
                float x=left?-1.03f:1.03f;
                var scale=new Vector3(.116f,.116f,.075f);
                batch[0]=pose*Matrix4x4.TRS(new Vector3(x,2.82f,4.07f),Quaternion.identity,scale);
                batch[1]=pose*Matrix4x4.TRS(new Vector3(x,2.82f,-5.67f),Quaternion.identity,scale);
                Draw(parts[1],paint[Red22],0,batch,2);
            }
            internal void Hopper(Matrix4x4 m,bool blink)
            {
                Board(m,Green22,new Vector3(0,1.12f,-2.91f),new Vector3(1.98f,1.22f,.21f));
                Board(m,Iron22,new Vector3(0,1.19f,-3.03f),new Vector3(1.71f,.8f,.06f));
                Board(m,Green22,new Vector3(0,.83f,-3.1f),new Vector3(1.82f,.19f,.24f),-16);
                for (int i=-1;i<=1;i+=2)
                {
                    Board(m,Ochre22,new Vector3(.61f*i,1.64f,-3.04f),new Vector3(.44f,.09f,.04f));
                    Board(m,Iron22,new Vector3(.52f*i,.61f,-3.14f),new Vector3(.1f,.57f,.1f));
                }
                Board(m,blink?Amber22:Ochre22,new Vector3(0,2.89f,-2.43f),new Vector3(.49f,.12f,.14f));
            }
            internal void Dog(Matrix4x4 m,Vector3 hand,float phase)
            {
                batch[0]=m;
                Draw(parts[2],paint[Pine22],0,batch,1);
                Draw(parts[2],paint[Cream22],1,batch,1);
                float swing=Mathf.Sin(phase)*26;
                for (int i=0;i<4;i++)
                {
                    int side=(i&1)==0?-1:1,end=i<2?1:-1;
                    batch[i]=m*Matrix4x4.TRS(new Vector3(side*.09f,.28f,end*.16f),
                        Quaternion.Euler(side*end*swing,0,0),Vector3.one);
                }
                Draw(parts[3],paint[Pine22],0,batch,4);
                Vector3 collar=m.MultiplyPoint3x4(new Vector3(0,.46f,.19f));
                var bend=(collar+hand)*.5f-Vector3.up*.12f;
                Lead(hand,bend); Lead(bend,collar);
            }
            void Lead(Vector3 a,Vector3 b)
            {
                var d=b-a;
                if (d.sqrMagnitude<.0001f) return;
                Board(Matrix4x4.TRS((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,d),Vector3.one),
                    Brick22,Vector3.zero,new Vector3(.014f,d.magnitude,.014f));
            }
        }

        KitDraw22 draw22;
        partial class Neighbor { internal Matrix4x4 routePose22; internal float grow22; }
        struct Stall22
        {
            public Vector2 map;
            public float height, growth;
            public bool open;
            public Folk vendor, buyer;
            public int seller, customer;
        }
        readonly Stall22[] market22=new Stall22[5];
        float marketWait22;
        int marketCheck22, drawnBuses22, blinkMask22, dogDrawn22, stallDrawn22;
        void RoutineStart22()
        {
            if (!Valley.Headless && !coop16ServerOn) draw22=new KitDraw22(town);
            Debug.Log("AMHERST routine22 ready: four rounds, five market pitches");
        }

        // North Common green, facing west towards the paved north-south path.
        // Sample all four feet and the counter before opening. A pitch that
        // cannot open safely waits until the next visit.
        bool Pitch22(Vector2 p,out float y)
        {
            y=data.Height(p)+Lift22(p);
            for (int x=-1;x<=1;x++) for (int z=-1;z<=1;z++)
            {
                var q=p+new Vector2(x*.8f,z*1.16f);
                if (!Clear22(q,.32f) || town.Paving(q)==1 || Mathf.Abs(data.Height(q)+Lift22(q)-y)>.125f) return false;
            }
            return true;
        }
        static bool AtStall22(Folk f,int id,Vector2 p) => f!=null && f.alive && f.id==id &&
            (f.wear&Worker22)!=0 && f.act==Doing.Bus && (f.map-p).sqrMagnitude<4;
        void CloseStall22(Folk f,int id,Vector2 p)
        {
            if (coop16Client || !AtStall22(f,id,p)) return;
            if (Interrupted22(f) || !Hidden22(f.map,2)) { Release22(f,id); return; }
            int index=System.Array.IndexOf(folks,f);
            if (index>=0) FolkRemove(index);
        }
        void TownStep22(float dt)
        {
            using var sample=Measure22();
            bool saturday=Now22.Market;
            bool check=(marketWait22-=dt)<=0;
            if (check) { marketWait22=.15f; marketCheck22=(marketCheck22+1)%market22.Length; }
            for (int i=0;i<market22.Length;i++)
            {
                ref var stall=ref market22[i];
                if (!stall.open && !saturday) continue;
                var p=new Vector2(-354,1642+i*4);
                float d=(p-FolkEye).sqrMagnitude;
                if (stall.open)
                {
                    if (d>220*220 || !town.Resident(Cell(p)) || !saturday && Hidden22(p,3))
                    {
                        CloseStall22(stall.vendor,stall.seller,p);
                        CloseStall22(stall.buyer,stall.customer,p);
                        stall=default; continue;
                    }
                    stall.growth=Mathf.Min(1,stall.growth+dt*1.25f);
                }
                if (!check || marketCheck22!=i || !saturday || d>185*185 || !town.Resident(Cell(p))) continue;
                if (!stall.open)
                {
                    bool hidden=Hidden22(p,3);
                    if (!hidden && d<65*65 || !Pitch22(p,out float height)) continue;
                    stall=new Stall22{map=p,height=height,growth=hidden?1:0,open=true};
                }
                if (coop16Client || d>88*88) continue;
                if (!AtStall22(stall.vendor,stall.seller,p))
                {
                    stall.vendor=PlaceFolk22(p+Vector2.right*.4f,p-Vector2.right,Worker22);
                    stall.seller=stall.vendor?.id??0;
                }
                if (!AtStall22(stall.buyer,stall.customer,p))
                {
                    stall.buyer=PlaceFolk22(p-Vector2.right*1.55f,p,Worker22|Bag22);
                    stall.customer=stall.buyer?.id??0;
                }
            }
            for (int i=0;i<drops22.Length;i++)
            {
                ref var drop=ref drops22[i];
                if (drop.until>0 && drop.until<Valley.Time && Hidden22(drop.map,1)) drop=default;
            }
        }
        bool Vehicle22(Neighbor c,ref Matrix4x4 pose,float dt)
        {
            using var sample=Measure22();
            c.grow22=Mathf.Min(1,c.grow22+dt*2);
            // TrafficLife retires distant vehicles at 300 m even in the frustum.
            float d2=Valley.CamDistance2(pose.GetColumn(3));
            float size=Mathf.SmoothStep(.01f,1,c.grow22);
            if (d2>235*235) size*=Mathf.SmoothStep(1,0,(Mathf.Sqrt(d2)-235)/48);
            if (size<1) pose*=Matrix4x4.Scale(Vector3.one*Mathf.Max(.001f,size));
            c.routePose22=pose;
            return c.duty22==Duty22.Bus && draw22!=null && draw22.layers>0;
        }

        void LeadDog22(Folk f,float dt)
        {
            var forward=Direction(f.heading);
            var goal=f.map+forward*.64f+RoutineRight22(forward)*.45f;
            float gap=(f.map-f.dog22).sqrMagnitude;
            if (f.dogOwner22!=f.id || gap>8*8 && Hidden22(f.dog22,2) && Hidden22(f.map,2))
            {
                f.dogOwner22=f.id; f.dog22=f.map; f.dogYaw22=f.heading; f.dogStride22=0;
            }
            // On a turn follow the walker's track first. If a post gets in
            // the way, try a small detour to either side before stopping.
            if (gap>1.4f*1.4f) goal=f.map-forward*.28f;
            for (int i=0;i<4;i++)
            {
                Vector2 aim=i==0?goal:f.map;
                if (i>=2) aim+=RoutineRight22((f.map-f.dog22).normalized)*(i==2?.52f:-.52f);
                var q=Vector2.MoveTowards(f.dog22,aim,dt*2.45f);
                if (folkWalks.Kind(q)==FolkWalks.None || FolkOnRoad(q) || ParkedAt(q,.14f) ||
                    FolkBumps(f.dog22,q) || town.KerbsideBarrier(q,.14f) || town.InBuilding(q)) continue;
                var delta=q-f.dog22;
                if (delta.sqrMagnitude>.00001f)
                {
                    f.dogYaw22=FolkTurn(f.dogYaw22,Heading(delta),dt*7);
                    f.dogStride22+=delta.magnitude*9.2f;
                    f.dog22=q;
                }
                break;
            }
        }
        Vector3 Palm22(Folk f,Vector3 at,Quaternion yaw)
        {
            if (f.near>=0) return folkPool[f.near].right.wrist.position;
            int frame=f.pace<.3f ? FolkLooks.FirstIdle+(int)(Mathf.Repeat(f.look2*.22f,1)*FolkLooks.IdleFrames) : f.jogger ?
                FolkLooks.FirstRun+(int)(f.phase*FolkLooks.RunFrames)%FolkLooks.RunFrames :
                (int)(f.phase*FolkLooks.WalkFrames)%FolkLooks.WalkFrames;
            return at+yaw*Vector3.Scale(wearHand[f.rig,frame],new Vector3(f.wide,f.scale,f.wide))*Range22(Valley.CamDistance2(at));
        }
        void RoutineLate22(float dt)
        {
            if (draw22==null) return;
            using var sample=Measure22();
            dogDrawn22=stallDrawn22=0;
            bool left=((int)(town.RoadTime*3.2f)&1)==0;
            if (!hiddenTraffic) foreach (var car in traffic)
            {
                if (car.duty22!=Duty22.Bus && car.duty22!=Duty22.Refuse) continue;
                if (!Valley.Visible(car.routePose22.GetColumn(3),7)) continue;
                if (car.duty22==Duty22.Refuse) draw22.Hopper(car.routePose22,left);
                else
                {
                    draw22.Coach(car.routePose22,car.flash22,left);
                    if (draw22.layers>0) drawnBuses22++;
                    if (car.flash22) blinkMask22|=left?1:2;
                }
            }
            if (coop16Client && coop16CarsHeard && !hiddenTraffic)
                for (int i=0;i<coop16CarCount;i++)
                {
                    ref var c=ref coop16Cars[i];
                    if (LooseCoach22(c) && Valley.Visible(c.at,7))
                        draw22.Coach(Matrix4x4.TRS(c.at,c.turn,Vector3.one),false,left);
                }
            foreach (var f in folks)
            {
                if (!f.alive || f.rag!=null || (f.wear & (Dog22|Parcel22))==0) continue;
                // Mirrored walkers skip the local FolkStep. Advance their dog
                // once here, from the same interpolated heading as the wrist.
                if ((f.wear & Dog22)!=0 && coop16Client && coop16FolkHeard &&
                    !coop16FolkLocal && Coop16Now-coop16FolkLast<=3) LeadDog22(f,dt);
                var at=data.World(f.map,f.lift);
                if (!Valley.Visible(at,2.6f)) continue;
                float size=Range22(Valley.CamDistance2(at));
                if (size<=0) continue;
                var yaw=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
                var hand=Palm22(f,at,yaw);
                if ((f.wear & Dog22)!=0)
                {
                    var point=data.World(f.dog22,Lift22(f.dog22)+.006f);
                    draw22.Dog(Matrix4x4.TRS(point,Quaternion.Euler(0,f.dogYaw22*Mathf.Rad2Deg,0),Vector3.one*size),
                        hand,f.dogStride22);
                    dogDrawn22++;
                }
                else
                {
                    var delivery=rounds22[3];
                    Vector3 pos=hand+yaw*new Vector3(.14f,-.21f,.07f);
                    float down=delivery.worker==f && delivery.leg==0 && (delivery.stop.first-f.map).sqrMagnitude<.01f ?
                        Mathf.SmoothStep(0,1,delivery.pause/.92f) : 0;
                    if (down>0) pos=Vector3.Lerp(pos,data.World(delivery.stop.box,Lift22(delivery.stop.box)),down);
                    draw22.Package(Matrix4x4.TRS(pos,Quaternion.Slerp(yaw,Quaternion.identity,down),Vector3.one*size*
                        (coop16Client?1:Mathf.SmoothStep(.01f,1,f.grow22))));
                }
            }
            for (int i=0;i<market22.Length;i++)
            {
                ref var stall=ref market22[i];
                if (!stall.open) continue;
                var pos=new Vector3(stall.map.x,stall.height,-stall.map.y);
                if (!Valley.Visible(pos,3)) continue;
                float k=Mathf.SmoothStep(.01f,1,stall.growth)*Mathf.SmoothStep(1,0,(Mathf.Sqrt(Valley.CamDistance2(pos))-155)/28);
                if (k<=0) continue;
                draw22.Stall(Matrix4x4.TRS(pos,Quaternion.Euler(0,-90,0),Vector3.one*k),Green22+i%3);
                stallDrawn22++;
            }
            foreach (var drop in drops22)
            {
                if (drop.until<=0 || !town.Resident(Cell(drop.map))) continue;
                var pos=data.World(drop.map,drop.lift);
                if (!Valley.Visible(pos,1)) continue;
                float k=Mathf.SmoothStep(1,0,(Mathf.Sqrt(Valley.CamDistance2(pos))-72)/35);
                if (k>0) draw22.Package(Matrix4x4.TRS(pos,Quaternion.identity,Vector3.one*k));
            }
            draw22.Flush();
        }

        readonly byte[] carRoles22=new byte[Coop16CarsMost];
        bool LooseCoach22(in Coop16Car c) => RoutineOn22 && draw22!=null && draw22.layers>0 &&
            (c.flags&2)!=0 && (c.duty&7)==(int)Duty22.Bus;

        // The clock packet has ample room. Old receivers ignore the optional tail.
        void SendClock22(Net16Writer w)
        {
            using var sample=Measure22();
            w.Byte(RoutineDay22);
            int count=w.Length; w.Byte(0);
            foreach (var box in drops22)
            {
                if (box.until<=0) continue;
                w.Data[count]++;
                w.Fixed32(box.map.x,100); w.Fixed32(box.map.y,100); w.Fixed16(box.lift,100);
            }
        }
        void HearClock22(Net16Reader r)
        {
            if (r.Left<2) return;
            using var sample=Measure22();
            int day=r.Byte(),n=r.Byte();
            if (day>6 || n>drops22.Length || r.Left<n*10) return;
            routineGuestDay22=day;
            for (int i=0;i<drops22.Length;i++)
            {
                if (i<n)
                {
                    var p=new Vector2(r.Fixed32(100,Coop16Edge),r.Fixed32(100,Coop16Edge));
                    float lift=r.Fixed16(100);
                    if (r.Ok) drops22[i]=new Drop22{map=p,lift=lift,until=Valley.Time+2};
                }
                else drops22[i]=default;
            }
        }
        void MirrorCar22(Neighbor car,int flags,bool fresh)
        {
            int kind=flags&7;
            car.duty22=kind<=4?(Duty22)kind:Duty22.None;
            car.flash22=car.duty22==Duty22.Bus && (flags&8)!=0;
            if (fresh) car.grow22=(car.lane-FolkEye).sqrMagnitude>65*65?0:1;
        }
    }
}
