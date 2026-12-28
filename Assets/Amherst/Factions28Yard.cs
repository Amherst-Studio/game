using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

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
        Matrix4x4 factions28VanPose;
        float factions28BikeLean,factions28BikeLift;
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
                for(int y=0;y<2;y++)factions28Fixed[y]=solids[y].ToArray();
                for(int i=0;i<4;i++)factions28BikeShapes[i]=Factions28Box(factions28Bikes[i].map,Factions28Page.V[1],.3f,1.1f,1.1f);
                factions28YardBuilt=true;
                if(!Valley.Headless)Factions28YardArt();
            }catch(Exception e){Factions28YardFail(e);}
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
            var atlas=Resources.Load<Texture2D>("Factions28/bike");
            if(!atlas){factions28BikeState=-1;Debug.LogError("AMHERST factions28: Resources/Factions28/bike is missing");return;}
            int state=TriumphModel.Factions28Club(atlas,4,factions28Made,out var mesh,out var materials,out factions28BikeLean,out factions28BikeLift);
            if(state==0)return;
            factions28BikeState=state;
            if(state<0)return;
            for(int i=0;i<4;i++){
                var go=new GameObject("LooseGravel bike "+(i+1));
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>().Unbounced();
                renderer.sharedMaterials=materials[i];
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
            if(factions28BikeState==0)Factions28BikesMake();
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

            for(int i=0;i<4;i++){
                var bike=factions28BikeObjects[i];
                if(!bike)continue;
                if(bike.activeSelf!=(yard==1))bike.SetActive(yard==1);
                if(yard!=1)continue;
                var b=factions28Bikes[i];
                float e=b.fall*b.fall;                         // it gathers speed
                Vector2 way=WorldData.Direction(b.yaw);
                var forward=data.World(b.map+way)-data.World(b.map-way);
                var turn=Quaternion.LookRotation(forward.normalized,Vector3.up)*
                    Quaternion.AngleAxis(Mathf.Lerp(factions28BikeLean,TriumphModel.Factions28Lying,e),Vector3.forward);
                bike.transform.SetPositionAndRotation(data.World(b.map,factions28BikeLift*e),turn);
            }
            Factions28Headlamp(yard);
        }
        // Bats hang from the right hand and follow the arm; pistols are held as the town holds them.
        void Factions28Weapons(int yard,float dt){
            if(!folkReady)return;
            for(int i=yard*6;i<yard*6+6;i++){
                var m=factions28Members[i];
                if(m.arm==Faction28Arm.None||(uint)m.slot>=(uint)folks.Length||m.down||m.dead)continue;
                var f=folks[m.slot];
                if(!f.alive||f.rag!=null||f.near<0||f.faction28!=i+1)continue;
                var rig=folkPool[f.near];
                var ahead=rig.body.forward;
                if(m.arm==Faction28Arm.Bat){
                    if(!street13BatMesh||!street13Wood)continue;
                    var hand=rig.right;
                    var fore=(hand.wrist.position-hand.lower.position).normalized;
                    var axis=fore.y>-.6f?(fore+ahead*.25f).normalized:(ahead*.8f-Vector3.up*.45f).normalized;
                    factions28Props.Put(street13BatMesh,street13Wood,Matrix4x4.TRS(hand.wrist.position+fore*.06f-axis*.08f,
                        Quaternion.FromToRotation(Vector3.up,axis),Vector3.one),cast:true,receive:true);
                }else{
                    var aim=ahead;
                    if((uint)m.target<(uint)factions28Who.Length){
                        var to=data.World(factions28Who[m.target].map,1.2f)-(rig.body.position+Vector3.up*1.34f);
                        if(to.sqrMagnitude>.04f)aim=to.normalized;
                    }
                    if(dt>0)Guns27Pose(rig,aim);
                    Guns27InHand(rig,aim);
                }
            }
        }
        // One headlamp stays on at night: the van's, or the first standing bike's.
        void Factions28Headlamp(int yard){
            factions28Dark=Valley.Night>(factions28Dark?.14f:.22f);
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
        bool Factions28Stops(Vector3 from,Vector3 dir,float least,ref float best){
            if(!factions28YardBuilt||factions28YardBroken||Valley.Failed("factions28"))return false;
            var at=new Vector2(from.x,-from.z);
            bool stopped=false;
            for(int y=0;y<2;y++){
                float far=best+40;
                if((at-Factions28Page.Centre[y]).sqrMagnitude>far*far)continue;
                var own=factions28Fixed[y];
                for(int i=0;i<own.Length;i++)stopped|=Factions28Meets(own[i],from,dir,least,ref best);
                if(y==1&&factions28BikeState>=0)for(int i=0;i<4;i++)
                    if(!factions28Bikes[i].fallen)stopped|=Factions28Meets(Factions28BikeShape(i),from,dir,least,ref best);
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
            return Factions28Stops(from,to/far,0,ref best);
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
