using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Amherst
{
    // var board = Props124.Place(Props124.Kind.Used, world, yawDegrees, "LOW MILES");
    // Props124.SetText(board, "SOLD"); Props124.Remove(board);
    // Fourth argument may also be a Color tint. Zero yaw faces -Z. Positions are
    // ground centers except Sticker, Tag and KeyBox (face center) and Flags
    // (midpoint between anchors, 12 m apart along local X, 6 m up on Lamp).
    // Parent the returned Transform to move labels with a car. Ground props
    // stay fixed. Place/remove on all peers, including the server, from the
    // same site data. Solid8 shares impacts. Art arrives over subsequent frames.
    internal static class Props124
    {
        internal enum Kind
        {
            Sticker,Tag,PoleSign,Monument,Flags,Dancer,Feather,Desk,Brochures,Chair,
            Turntable,KeyBox,Tires,Bucket,Sold,Used,Lamp,WheelStop,Curb,Mailboxes,
            Shelter,Propane,Ice,Picnic,Rack,Utility,Enclosure
        }

        const int Count=(int)Kind.Enclosure+1;
        internal const int Element=-124;
        static readonly Mesh[] meshes=new Mesh[2*Count];
        static readonly Dictionary<Color32,Material> paints=new();
        static Material letters;
        static Texture2D paint,finish;
        static BinaryReader file;
        static readonly int[] offset=new int[2*Count];
        static readonly List<Entry> placed=new();
        static bool failed;

        internal sealed class Entry
        {
            internal Kind kind;
            internal Transform root,visual;
            internal Transform[] bones;
            internal Vector2 map;
            internal Quaternion turn;
            internal Vector3 origin;
            internal Color32 tint;
            internal string text;
            internal Mesh label;
            internal MeshFilter labelFilter;
            internal Material surface;
            internal float strength;
            internal Vector3 size;
            internal long key;
            internal bool broken;
        }

        static Texture2D Palette(Color32[] colors,bool linear)
        {
            var t=new Texture2D(colors.Length,1,TextureFormat.RGBA32,false,linear)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(colors);
            t.Apply(false,true);
            return t;
        }

        static void Open()
        {
            file=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Props124.bytes")));
            if(file.ReadUInt32()!=0x34323150||file.ReadInt32()!=Count)throw new InvalidDataException("Props124 mesh table");
            int n=file.ReadInt32();
            var rgb=new Color32[n];
            var mask=new Color32[n];
            for(int i=0;i<n;i++){
                rgb[i]=new Color32(file.ReadByte(),file.ReadByte(),file.ReadByte(),255);
                mask[i]=new Color32(file.ReadByte(),255,0,file.ReadByte());
            }
            for(int i=0;i<offset.Length;i++)offset[i]=file.ReadInt32();
            paint=Palette(rgb,false);
            finish=Palette(mask,true);
            letters=Resources.Load<Material>("Props32Races/Circuit");
        }

        static Material Paint(Color32 color)
        {
            if(paints.TryGetValue(color,out var result))return result;
            result=Valley.NewMaterial("Lit");
            result.SetColor("_BaseColor",color);
            result.SetTexture("_BaseMap",paint);
            result.SetTexture("_MetallicGlossMap",finish);
            result.SetFloat("_Smoothness",1);
            result.EnableKeyword("_METALLICSPECGLOSSMAP");
            paints.Add(color,result);
            return result;
        }

        static Mesh Read(Kind kind,int level)
        {
            int i=(int)kind+level*Count;
            if(meshes[i])return meshes[i];
            if(file==null)Open();
            file.BaseStream.Position=offset[i];
            bool skin=kind==Kind.Dancer;
            var m=Cars18.Import(file,"Props124 "+kind+" LOD"+level,skin);
            if(skin){
                // The fan stays rigid. Blend adjacent hoops along the fabric.
                var vertices=m.vertices;
                var weights=new BoneWeight[vertices.Length];
                for(int v=0;v<weights.Length;v++){
                    float row=Mathf.Clamp((vertices[v].y-.44f)/.88f,0,4);
                    int j=Mathf.Min(3,(int)row);
                    weights[v]=new BoneWeight{boneIndex0=j,boneIndex1=j+1,weight0=1-(row-j),weight1=row-j};
                }
                var bind=new Matrix4x4[5];
                for(int j=0;j<5;j++)bind[j]=Matrix4x4.Translate(Vector3.down*(.44f+j*.88f));
                m.bindposes=bind;
                m.boneWeights=weights;
                m.UploadMeshData(true);
            }
            return meshes[i]=m;
        }

        static Transform Child(Transform parent,string name)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            return child;
        }

        static Renderer Model(Entry e,Mesh mesh)
        {
            var go=Child(e.visual,mesh.name).gameObject;
            Renderer renderer;
            if(e.kind==Kind.Dancer){
                if(e.bones==null){
                    e.bones=new Transform[5];
                    for(int i=0;i<5;i++){
                        var bone=e.bones[i]=Child(i==0?e.visual:e.bones[i-1],"Hoop");
                        bone.localPosition=Vector3.up*(i==0?.44f:.88f);
                    }
                }
                var skin=go.AddComponent<SkinnedMeshRenderer>();
                skin.renderingLayerMask=LitMesh.Receives;
                skin.sharedMesh=mesh;
                skin.bones=e.bones;
                skin.rootBone=e.visual;
                skin.localBounds=new Bounds(Vector3.up*2.2f,new Vector3(8,5,6));
                renderer=skin;
            }else{
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>().Unbounced();
            }
            renderer.sharedMaterial=e.surface;
            return renderer;
        }

        static void Label(Entry e)
        {
            (string copy,float x,float y,float z,float width,float height,bool both) spec=e.kind switch{
                Kind.Sticker=>("$16900",0,0,-.009f,.39f,.108f,false),
                Kind.Tag=>("A-12",0,-.042f,-.008f,.116f,.044f,false),
                Kind.PoleSign=>("MOTORS",0,5.585f,-.23f,3.18f,.76f,true),
                Kind.Monument=>("SERVICE",0,.965f,-.23f,2.34f,.45f,true),
                Kind.Sold or Kind.Used=>(e.kind==Kind.Sold?"SOLD":"USED",0,.747f,-.146f,.735f,.26f,true),
                Kind.Ice=>("ICE",0,1.432f,-.485f,1.44f,.275f,false),
                Kind.Propane=>("PROPANE",0,1.26f,-.431f,.95f,.185f,false),
                Kind.Shelter=>("THE VALLEY",.773f,1.865f,.265f,.63f,.147f,false),
                _=>default
            };
            if(spec.copy==null)return;
            if(e.label)Object.Destroy(e.label);
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var ids=new List<int>();
            Props32Letters.Append(e.text??spec.copy,new Vector3(spec.x,spec.y,spec.z),spec.width,spec.height,v,uv,ids);
            if(spec.both){
                int count=v.Count;
                for(int i=0;i<count;i++){
                    var p=v[i];
                    v.Add(new Vector3(-p.x,p.y,-p.z));
                    uv.Add(uv[i]);
                }
                for(int i=0,n=ids.Count;i<n;i++)ids.Add(ids[i]+count);
            }
            var mesh=e.label=new Mesh{name="Lot lettering",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ids,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.UploadMeshData(true);
            if(!e.labelFilter){
                var go=Child(e.visual,"Lettering").gameObject;
                e.labelFilter=go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=letters;
            }
            e.labelFilter.sharedMesh=mesh;
        }

        static void Build(Entry e)
        {
            var near=Read(e.kind,0);
            var far=Read(e.kind,1);
            e.surface=Paint(e.tint);
            e.visual=Child(e.root,"Display");
            var a=Model(e,near);
            var b=Model(e,far);
            Label(e);
            var group=e.visual.gameObject.AddComponent<LODGroup>();
            var words=e.labelFilter?e.labelFilter.GetComponent<MeshRenderer>():null;
            group.SetLODs(new[]{new LOD(.103f,words?new Renderer[]{a,words}:new[]{a}),
                new LOD(.005f,words?new Renderer[]{b,words}:new[]{b})});
            group.localReferencePoint=near.bounds.center;
            group.size=2*near.bounds.extents.magnitude;
        }

        internal static Transform Place(Kind kind,Vector3 position,float heading,string text=null)
            =>Place(kind,position,heading,text,Color.white);
        internal static Transform Place(Kind kind,Vector3 position,float heading,Color color)
            =>Place(kind,position,heading,null,color);
        static Transform Place(Kind kind,Vector3 position,float heading,string text,Color color)
        {
            var root=new GameObject("Lot "+kind).transform;
            var turn=Quaternion.Euler(0,heading,0);
            root.SetPositionAndRotation(position,turn);
            var center=kind==Kind.Bucket?position+turn*Vector3.left*.186f:position;
            var map=new Vector2(center.x,-center.z);
            var entry=new Entry{kind=kind,root=root,origin=position,turn=turn,map=map,text=text,tint=color,
                key=Solid8Shape.KeyAt(map,(int)Solid8Source.Prop)};
            // Only the base of a fabric display can catch a bumper.
            (float width,float height,float depth,float strength) box=kind switch{
                Kind.PoleSign=>(.58f,4.6f,.58f,0),
                Kind.Monument=>(3.14f,1.42f,.82f,0),
                Kind.Dancer=>(.75f,.43f,.75f,280),
                Kind.Feather=>(.54f,1.44f,.54f,145),
                Kind.Desk=>(1.86f,.78f,.83f,0),
                Kind.Brochures=>(.5f,1.36f,.4f,230),
                Kind.Chair=>(.59f,.9f,.53f,270),
                Kind.Tires=>(.71f,.91f,.71f,760),
                Kind.Bucket=>(.41f,.44f,.37f,135),
                Kind.Sold or Kind.Used=>(.94f,1.07f,.54f,195),
                Kind.Turntable=>(5.82f,.15f,5.82f,0),
                Kind.Lamp=>(.62f,6,.62f,0),
                Kind.WheelStop=>(1.79f,.14f,.22f,0),
                Kind.Curb=>(2.4f,.17f,.22f,0),
                Kind.Mailboxes=>(2.17f,1.28f,.57f,0),
                Kind.Shelter=>(2.55f,2.29f,1.01f,0),
                Kind.Propane=>(1.83f,1.61f,.79f,0),
                Kind.Ice=>(1.81f,1.67f,1.03f,0),
                Kind.Picnic=>(1.91f,.79f,1.58f,0),
                Kind.Rack=>(2.18f,.9f,.66f,0),
                Kind.Utility=>(1.41f,1.58f,.87f,0),
                Kind.Enclosure=>(2.4f,1.56f,1.53f,0),
                _=>default
            };
            entry.size=new Vector3(box.width,box.height,box.depth);
            entry.strength=box.strength;
            placed.Add(entry);
            Homecoming.Game?.Props124Changed(entry,true);
            return root;
        }

        internal static void SetText(Transform handle,string text)
        {
            foreach(var e in placed)if(e.root==handle){
                if(e.text==text)return;
                e.text=text;
                if(e.visual)Label(e);
                return;
            }
        }

        internal static void Remove(Transform handle)
        {
            for(int i=placed.Count-1;i>=0;i--)if(placed[i].root==handle){Release(i);return;}
        }
        static void Release(int i)
        {
            var e=placed[i];
            placed.RemoveAt(i);
            Homecoming.Game?.Props124Changed(e,false);
            if(e.root){e.root.gameObject.SetActive(false);Object.Destroy(e.root.gameObject);}
            if(e.label)Object.Destroy(e.label);
        }

        internal static void Gather(Solid8World world,Vector2Int cell,Solid8World.CellShapes into)
        {
            foreach(var e in placed)
                if(e.size.x>0&&WorldData.Cell(e.map)==cell)Register(e,world,into);
        }

        static Solid8Shape Shape(Entry e,float shift=0)
        {
            var x=e.turn*Vector3.right;
            var axis=new Vector2(x.x,-x.z);
            return new Solid8Shape{
                source=Solid8Source.Prop,element=Element,cell=WorldData.Cell(e.map),
                pose=Matrix4x4.TRS(e.origin,e.turn,Vector3.one),c=e.map+axis*shift,axis=axis,
                hx=e.size.x*.5f,hz=e.size.z*.5f,y0=e.origin.y-.16f,y1=e.origin.y+e.size.y,
                circle=e.kind==Kind.Turntable,r=e.size.x*.5f,walk=e.size.y<.25f?0:.22f,strength=e.strength};
        }

        internal static void Register(Entry e,Solid8World world,Solid8World.CellShapes into)
        {
            if(e.strength>0&&world.broken.Contains(e.key))return;
            if(e.kind==Kind.PoleSign){
                world.Add(into,Shape(e,-1.23f));
                world.Add(into,Shape(e,1.23f));
            }else world.Add(into,Shape(e));
        }

        // A guest may hit a display outside the host's streamed cells.
        internal static Solid8Shape Remote(Vector2 at,Solid8World world)
        {
            foreach(var e in placed)
                if(e.strength>0&&(at-e.map).sqrMagnitude<.001f&&!world.broken.Contains(e.key))return Shape(e);
            return null;
        }

        internal static bool Take(Solid8Shape s,out Mesh mesh,out Material material,out Mesh words,out Material ink)
        {
            mesh=words=null;
            material=ink=null;
            foreach(var e in placed)if(e.strength>0&&e.key==s.Key){
                e.broken=true;
                if(e.visual){
                    e.visual.gameObject.SetActive(false);
                    mesh=meshes[(int)e.kind];material=e.surface;ink=letters;
                    if(e.label){words=e.label;e.label=null;e.labelFilter.sharedMesh=null;}
                }
                return true;
            }
            return false;
        }

        static void Animate(Entry e,float t)
        {
            if(e.kind==Kind.Flags){
                e.visual.localRotation=Quaternion.Euler(17*Mathf.Sin(t*2.15f)+8*Mathf.Sin(t*4.3f),0,0);
            }else if(e.kind==Kind.Turntable){
                e.visual.localRotation=Quaternion.Euler(0,t*5,0);
            }else if(e.bones!=null){
                for(int j=1;j<5;j++){
                    float phase=t*3.52f-j*1.03f;
                    float bend=22*Mathf.Sin(phase)+12*Mathf.Sin(phase*.54f);
                    e.bones[j].localRotation=Quaternion.Euler(14*Mathf.Sin(phase*1.23f),6*Mathf.Cos(phase),bend);
                }
            }
        }

        internal static void Tick(Vector2 player,Solid8World world,bool server)
        {
            bool built=server||failed;
            for(int i=placed.Count-1;i>=0;i--){
                var e=placed[i];
                if(!e.root){Release(i);continue;}
                if(e.strength>0&&world!=null){
                    bool down=world.broken.Contains(e.key);
                    if(e.broken&&!down){
                        Homecoming.Game.Props124Changed(e,false);
                        Homecoming.Game.Props124Changed(e,true);
                        if(e.visual&&e.labelFilter&&!e.label)Label(e);
                    }
                    e.broken=down;
                }
                if(server)continue;
                var at=e.size.x>0?e.origin:e.root.position;
                float d=(player-new Vector2(at.x,-at.z)).sqrMagnitude;
                bool show=!e.broken&&d<280*280;
                if(!e.visual&&show&&!built){
                    built=true;
                    try{Build(e);}
                    catch(Exception ex){failed=true;Debug.LogException(ex);}
                }
                if(!e.visual)continue;
                if(e.visual.gameObject.activeSelf!=show)e.visual.gameObject.SetActive(show);
                if(show&&d<155*155)Animate(e,Valley.Time+e.map.x*.26f);
            }
        }

        internal static void Dispose()
        {
            for(int i=placed.Count-1;i>=0;i--){
                var e=placed[i];
                if(e.root)Object.Destroy(e.root.gameObject);
                if(e.label)Object.Destroy(e.label);
            }
            placed.Clear();
            foreach(var m in meshes)if(m)Object.Destroy(m);
            Array.Clear(meshes,0,meshes.Length);
            foreach(var m in paints.Values)Object.Destroy(m);
            paints.Clear();
            if(paint)Object.Destroy(paint);
            if(finish)Object.Destroy(finish);
            file?.Dispose();file=null;failed=false;
        }
    }

    public sealed partial class Homecoming
    {
        internal void Props124Changed(Props124.Entry e,bool add)
        {
            if(solid8==null||e.size.x==0)return;
            var key=WorldData.Cell(e.map);
            if(solid8.next!=null&&solid8.nextKey==key)solid8.next=null;
            if(!solid8.cells.TryGetValue(key,out var cell))return;
            if(add)Props124.Register(e,solid8,cell);
            else for(int i=cell.shapes.Count-1;i>=0;i--){
                var s=cell.shapes[i];
                if(s.element!=Props124.Element||s.source!=Solid8Source.Prop||
                   s.pose.m03!=e.origin.x||s.pose.m23!=e.origin.z)continue;
                solid8.Kill(s);
                if(s.slot>=0){
                    int kind=Solid8Kind(s);
                    var slot=solid8Pool[kind][s.slot];
                    if(slot.shape==s)Solid8Release(slot,kind);
                }
                cell.shapes.RemoveAt(i);
            }
            solid8Since=1;
        }

        // Lots10 island centers, short-axis bearings and clear ends along the long axis.
        // Each bed is 10.5 by 2.25 m. Nothing extends into the adjacent bays or aisle.
        static readonly (Props124.Kind kind,float x,float y,float angle,float along)[] props124Sites={
            (Props124.Kind.Shelter,-3173.73f,3839.398f,145.96f,-3.55f),
            (Props124.Kind.Rack,-3173.73f,3839.398f,145.96f,3.55f),
            (Props124.Kind.Picnic,-3171.233f,3767.852f,145.96f,3.51f),
            (Props124.Kind.Ice,-3093.747f,3426.93f,-9.02f,-3.52f),
            (Props124.Kind.Propane,-3093.747f,3426.93f,-9.02f,3.52f),
            (Props124.Kind.Mailboxes,-3061.155f,3421.758f,-9.02f,-3.55f),
            (Props124.Kind.Utility,-4085.25f,4169.007f,-4.13f,3.51f),
            (Props124.Kind.Enclosure,-4054.972f,4130.125f,-4.13f,-3.54f)
        };

        static Vector2 Props124Island(int i)
        {
            var site=props124Sites[i];
            var dir=Lots10.U(site.angle*Mathf.Deg2Rad);
            return new Vector2(site.x,site.y)+new Vector2(-dir.y,dir.x)*site.along;
        }

        int props124Next;
        void Props124Site(int i)
        {
            if(i<props124Sites.Length){
                var site=props124Sites[i];
                Props124.Place(site.kind,data.World(Props124Island(i),.15f),site.angle+90);
                return;
            }
            if(!town.DealerFound78)return;
            var center=DealerLot78.Center78;
            Vector3 Floor(float x,float z)=>new(center.x+x,town.Floor78+.003f,-center.y+z);
            Vector3 Apron(float x,float z)=>data.World(new Vector2(center.x+x,center.y-z));
            switch(i-props124Sites.Length){
                case 0:Props124.Place(Props124.Kind.Lamp,Apron(-8.32f,12.47f),180);break;
                case 1:Props124.Place(Props124.Kind.Lamp,Apron(3.68f,12.47f),180);break;
                case 2:
                    var left=Apron(-8.32f,12.47f);
                    var right=Apron(3.68f,12.47f);
                    var rope=Props124.Place(Props124.Kind.Flags,(left+right)*.5f+Vector3.up*6,0);
                    rope.rotation=Quaternion.FromToRotation(Vector3.right,(right-left).normalized);
                    rope.localScale=new Vector3((right-left).magnitude/12,1,1);
                    break;
                case 3:Props124.Place(Props124.Kind.Dancer,Apron(.51f,10.86f),180);break;
                case 4:Props124.Place(Props124.Kind.Feather,Apron(-8.08f,7.24f),180);break;
                case 5:Props124.Place(Props124.Kind.Brochures,Floor(-.65f,-3.39f),180);break;
                case 6:Props124.Place(Props124.Kind.Chair,Floor(-7.84f,-4.15f),-90);break;
                case 7:Props124.Place(Props124.Kind.Chair,Floor(-7.84f,-5.04f),-90);break;
                case 8:Props124.Place(Props124.Kind.KeyBox,Floor(-2.6f,-6.29f)+Vector3.up*1.53f,180);break;
                case 9:Props124.Place(Props124.Kind.Tires,Floor(7.73f,4.67f),0);break;
                case 10:Props124.Place(Props124.Kind.Bucket,Floor(3.74f,4.96f),180);break;
                case 11:Props124.Place(Props124.Kind.Used,Apron(-.62f,7.32f),181);break;
            }
        }

        void Props124Tick()
        {
#if AMHERST_TESTS
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            if(props124Next<props124Sites.Length+12)Props124Site(props124Next++);
            Props124.Tick(player,solid8,Valley.Headless||coop16ServerOn);
#if AMHERST_TESTS
            Props124Sample(start);
#endif
        }
    }
}

