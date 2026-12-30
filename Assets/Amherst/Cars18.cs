using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Both street packs use the fleet palette. Axles, lamps, seats and hinge ranges travel with each model.
    [Serializable] public sealed class Cars18Piece
    {
        public string part,seat,kind;            // door_fl, driver, turn or slide; the last piece is the steering wheel
        public float[] pivot,axis;
        [NonSerialized] internal Doors18.Panel52 panel52;
        public float open;                       // degrees, or metres for a sliding door
        public int shell,trim,glass;             // indices it takes in the near shell's paint and trim, and in the near glass
        public Vector3 Pivot=>Cars18.V(pivot);
        public Vector3 Axis=>Cars18.V(axis);
    }
    [Serializable] public sealed class Cars18Lamp { public string kind;public float[] at; }
    [Serializable] public sealed class Cars18Body
    {
        public string name;
        public int price124;
        public float width,length;               // half sizes, without the mirrors
        public float height,radius,tread,track,front,back,wheelSize,floor,roofInside;
        public bool own;                         // a livery of its own: taxi, police
        public bool sheet;                       // trim and wheels are on the texture sheet; else all colours are in the palette
        [NonSerialized] internal int[] dent152Ranges;
        public int bodyIndices,trimIndices,glassIndices;
        public Cars18Piece[] pieces;
        public Cars18Lamp[] flash;
        public float[] seat,passenger,wheel,wheelAxis,stand,head,tail;
        public Vector3 Seat=>Cars18.V(seat);
        public Vector3 Wheel=>Cars18.V(wheel);
        public Vector3 Stand=>Cars18.V(stand);
    }
    [Serializable] public sealed class Cars18Livery { public int body;public int[] paint,second; }
    [Serializable] public sealed class Cars18Head
    {
        public int cells;
        public int[] color,surface,paints,flake;     // flake: metal in each paint, in per cent
        public Cars18Livery[] own;
        public Cars18Body[] bodies;
    }

    public static partial class Cars18
    {
        // The first file ends at 12. Rally IDs 13 through 15 stay reserved even without the rally file.
        public const int Town=13,Juniper124=16,Granite124=17,Orchard124=18,Count=19;
        public const int Sedan=0,Wagon=1,Hatchback=2,Pickup=3,Muscle=4,Suv=5,Van=6,Taxi=7,Police=8,Sedan2=9,Ambulance=10,BoxTruck=11,
            WhiteSedan=12;                          // a friend's; not in traffic, one stands in the town centre (Lots10.cs)
        // Of a hundred cars on a New England road, and of a hundred parked ones.
        static readonly int[] Share={18,6,14,7,0,15,4,1,0,14,1,4,0,0,0,0,9,5,2},
            Resting={19,6,17,4,0,18,3,0,0,18,0,0,0,0,0,0,10,3,2},
        // In the marked places of the map, which are 4.86 m long and so too short for the long ones.
            Marked={24,0,24,0,0,21,0,0,0,20,0,0,0,0,0,0,11,0,0};
        static int Draw(int[] share,int seed){
            // The seeds come in even steps; mixed first, or some cars would never be drawn.
            uint h=unchecked((uint)seed*2654435761u);h^=h>>15;h=unchecked(h*2246822519u);h^=h>>13;
            if(Every&&share==Share){
                int id=(int)(h%(Town+Count-Juniper124));
                return id<Town?id:id+Juniper124-Town;
            }
            int n=(int)(h%100);
            for(int i=0;i<share.Length;i++)if((n-=share[i])<0)return i;
            return 0;
        }
        internal static bool Every;                     // a check wants to see each of them in traffic
        public static int Pick(int seed)=>Draw(Share,seed);
        public static int PickParked(int seed)=>Draw(Resting,seed);
        // Cars standing on the map: their place decides which car and which paint, wherever that is asked.
        static int Key(in Matrix4x4 pose)=>
            unchecked(Mathf.RoundToInt(pose.m03*10)*73856093^Mathf.RoundToInt(pose.m23*10)*19349663)&int.MaxValue;
        public static int Stand(in Matrix4x4 pose)=>Draw(Marked,Key(pose));
        public static int StandPaint(int id,in Matrix4x4 pose){
            int key=Key(pose);
            return key%3==0?6+key%5:key%3==1?id:(id+6)%12;
        }

        internal static float RowGap124(int type)=>type==Granite124?.928f:type>=Juniper124?.865f:.82f;
        internal static Vector3 Passenger124(int type,int seat){
            var p=V(Body(type).passenger);
            if(seat==1)p.x=-p.x;
            if(seat!=0)p.z-=RowGap124(type);
            return p+new Vector3(0,.11f,-.04f);
        }

        static Cars18Head head;
        static Vector3[] heads,tails;
        public static Cars18Body Body(int type){
            if(head==null)Open(out _).Dispose();
            return head.bodies[Mathf.Clamp(Have21(type),0,Loaded-1)];
        }
        static Vector3[] Places(Func<Cars18Body,float[]> of){
            var all=new Vector3[Count];
            for(int i=0;i<Count;i++){all[i]=V(of(Body(i)));all[i].x=Mathf.Abs(all[i].x);}
            return all;
        }
        public static Vector3[] Heads=>heads??=Places(b=>b.head);
        public static Vector3[] Tails=>tails??=Places(b=>b.tail);
        internal static Vector3 V(float[] a)=>a!=null&&a.Length==3?new Vector3(a[0],a[1],a[2]):default;

        // Leaves the reader at the first mesh.
        public static BinaryReader Open(out Cars18Head found){
            var input=new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Cars18/fleet.bytes"))));
            if(input.ReadUInt32()!=0x47383143)throw new InvalidDataException("Unknown car file");
            var text=Encoding.UTF8.GetString(input.ReadBytes(input.ReadInt32()));
            if(head==null){
                head=JsonUtility.FromJson<Cars18Head>(text);
                if(head.bodies==null||head.bodies.Length!=Town)throw new InvalidDataException("The car file does not hold "+Town+" cars");
                Array.Resize(ref head.bodies,Count);
                Merge21();
                using var extra=Open124(true);
            }
            found=head;return input;
        }
        internal static BinaryReader Open124(bool readHeader){
            var input=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Cars18/cars124.bytes")));
            try{
                if(input.ReadUInt32()!=0x47383143)throw new InvalidDataException("Unknown street car file");
                int length=input.ReadInt32();
                if(readHeader){
                    var more=JsonUtility.FromJson<Cars18Head>(Encoding.UTF8.GetString(input.ReadBytes(length)));
                    if(more.cells!=head.cells||more.bodies?.Length!=Count-Juniper124)
                        throw new InvalidDataException("Wrong street car palette or count");
                    more.bodies.CopyTo(head.bodies,Juniper124);
                }else input.BaseStream.Seek(length,SeekOrigin.Current);
                return input;
            }catch{input.Dispose();throw;}
        }
        // The first three cells of the palette: paint, second colour, and a colour that stands out from the paint.
        public static void Coat(Color32[] cells,Color32 paint,Color32? second){
            cells[0]=paint;cells[1]=second??paint;
            float light=paint.r*.3f+paint.g*.59f+paint.b*.11f;
            cells[2]=light>105?new Color32(23,24,26,255):new Color32(222,220,210,255);
        }

        // town/vehicles/shade.py has measured how much of the sky each corner of the paint sees; that is its height in the palette.
        // So the palette is Shades18 rows high: low rows are sills, gaps between panels, wheel arches and the underside.
        public const int Shades18=32;
        static float Rise(float from,float to,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,x));
        // The share of its colour, in linear light, that dirt and shade leave a corner seeing this much sky.
        public static float Tone18(float sky)=>.45f+.55f*Rise(.1f,.7f,sky);
        public static float Gloss18(float sky)=>Rise(0,.35f,sky);
        // The metal map of the palette for a paint with this much flake. Paint without flake has no gloss under the coat: the clear
        // coat is what mirrors, and a second mirror below it washed the colour out.
        public static void Flake18(Color32[] mask,int percent){
            for(int i=0;i<3;i++){mask[i].r=(byte)(percent*255/100);mask[i].a=(byte)(percent>0?158:56);}
        }
        // Car glass for the panes of the fleet: cooler and darker behind the driver. The height is what shade.py wrote.
        public static Texture2D Tint18(){
            var tex=new Texture2D(1,16,TextureFormat.RGBA32,false){name="Car glass",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var row=new Color32[16];
            for(int i=0;i<16;i++)row[i]=new Color32(19,29,31,(byte)(255*(.47f+.35f*(i+.5f)/16)));
            tex.SetPixels32(row);tex.Apply(false,true);return tex;
        }
        // The same measure for the player's two cars, which are not in that file: from the height above the road and the slope.
        public static float Sky18(in Vector3 at,in Vector3 normal)=>
            Mathf.Lerp(.5f,1,Rise(.12f,.62f,at.y))*Mathf.Clamp01(1+.8f*Mathf.Min(normal.y,0))*.97f;

        [StructLayout(LayoutKind.Sequential,Pack=1)] struct Corner { public ushort x,y,z;public short a,b;public ushort u,v; }
        // Split each long edge once. The two sides get separate normals for a sharp fold.
        static void Dent152Divide(Cars18Body body,ref Vector3[] points,ref Vector3[] normals,ref Vector2[] uv,
            ref int[] indices,ref int coat,ref int trim){
            int ranges=body.pieces.Length+1;
            var source=body.dent152Ranges;
            if(source==null){
                source=body.dent152Ranges=new int[ranges*2];
                source[0]=body.bodyIndices;source[ranges]=body.trimIndices;
                for(int i=1;i<ranges;i++){
                    source[i]=body.pieces[i-1].shell;
                    source[i+ranges]=body.pieces[i-1].trim;
                }
            }
            var sizes=(int[])source.Clone();
            Dent152Divide(sizes,ref points,ref normals,ref uv,ref indices,65535);
            body.bodyIndices=coat=sizes[0];
            body.trimIndices=trim=sizes[ranges];
            for(int i=1;i<ranges;i++){
                body.pieces[i-1].shell=sizes[i];
                body.pieces[i-1].trim=sizes[i+ranges];
                coat+=sizes[i];trim+=sizes[i+ranges];
            }
        }
        internal static void Dent152Divide(int[] sizes,ref Vector3[] points,ref Vector3[] normals,ref Vector2[] uv,
            ref int[] ids,int capacity){
            float limit=.29f;
            var p=points;
            bool Long(int a,int b)=>(p[a]-p[b]).sqrMagnitude>limit*limit;
            int extra;
            // Keep the stock 16-bit index format even on dense models.
            do{
                extra=0;
                for(int i=0;i<ids.Length;i+=3){
                    int a=ids[i],b=ids[i+1],c=ids[i+2];
                    if(Long(a,b))extra++;
                    if(Long(b,c))extra++;
                    if(Long(c,a))extra++;
                }
                if(p.Length+extra<=capacity)break;
                limit*=1.5f;
            }while(true);
            if(extra==0)return;
            int next=p.Length;
            Array.Resize(ref p,next+extra);
            Array.Resize(ref normals,next+extra);
            Array.Resize(ref uv,next+extra);
            var n=normals;var tex=uv;
            var output=new int[ids.Length+3*extra];
            int at=0,start=0;
            int Mid(int a,int b){
                if(!Long(a,b))return -1;
                p[next]=(p[a]+p[b])*.5f;
                n[next]=(n[a]+n[b]).normalized;tex[next]=(tex[a]+tex[b])*.5f;
                return next++;
            }
            void Face(int a,int b,int c){
                output[at++]=a;output[at++]=b;output[at++]=c;
            }
            for(int r=0;r<sizes.Length;r++){
                int first=at,end=start+sizes[r];
                for(;start<end;start+=3){
                    int a=ids[start],b=ids[start+1],c=ids[start+2];
                    int x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
                    if(x<0&&y<0&&z<0){Face(a,b,c);continue;}
                    if(x>=0&&y>=0&&z>=0){
                        Face(a,x,z);Face(x,b,y);Face(z,y,c);Face(x,y,z);continue;
                    }
                    while(x<0||y<0&&z>=0){(a,b,c)=(b,c,a);(x,y,z)=(y,z,x);}
                    if(y<0){Face(a,x,c);Face(x,b,c);continue;}
                    Face(x,b,y);
                    if((p[a]-p[y]).sqrMagnitude<(p[x]-p[c]).sqrMagnitude){
                        Face(a,x,y);Face(a,y,c);
                    }else{Face(a,x,c);Face(x,y,c);}
                }
                sizes[r]=at-first;
            }
            points=p;ids=output;
        }
        // A part a level does not have (the glass of the far cars) comes as one empty triangle on a single corner.
        // The second submesh, where there is one, is the trim: lamps, grilles, cabin, on the texture sheet.
        public static Mesh Import(BinaryReader input,string name,bool keep,Cars18Body doors52=null,float paint133Rotor=0){
            int n=input.ReadInt32(),coat=input.ReadInt32(),trim=input.ReadInt32(),len=coat+trim;
            if(n<1||n>65535||coat<0||coat%3!=0||trim<0||len<3||len%3!=0||len>500000)throw new InvalidDataException("Car mesh "+name);
            var lo=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            var size=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle())/65535f;
            var data=MemoryMarshal.Cast<byte,Corner>(input.ReadBytes(n*14));
            int rotor133=paint133Rotor>0&&n<=65502?32:0;
            int total133=n+(rotor133>0?rotor133+1:0);
            var p=new Vector3[total133];var normals=new Vector3[total133];var uv=new Vector2[total133];
            for(int i=0;i<n;i++){
                var c=data[i];
                p[i]=new Vector3(lo.x+c.x*size.x,lo.y+c.y*size.y,lo.z+c.z*size.z);
                float x=c.a/32767f,y=c.b/32767f,z=1-Mathf.Abs(x)-Mathf.Abs(y);
                if(z<0){float t=x;x=(1-Mathf.Abs(y))*(t>=0?1:-1);y=(1-Mathf.Abs(t))*(y>=0?1:-1);}
                normals[i]=new Vector3(x,y,z).normalized;
                uv[i]=new Vector2(c.u/65535f,c.v/65535f);
            }
            var ids=new ushort[len+rotor133*3];Buffer.BlockCopy(input.ReadBytes(len*2),0,ids,0,len*2);
            // Keep the rotor behind the rim, in the wheel's existing index range and material.
            if(rotor133>0){
                p[n]=Vector3.right*(paint133Rotor*.042f);
                normals[n]=Vector3.right;uv[n]=Vector2.left;
                for(int j=0;j<rotor133;j++){
                    float angle=j*(Mathf.PI*2/rotor133);
                    int v=n+1+j;
                    p[v]=p[n]+new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle))*(paint133Rotor*.49f);
                    normals[v]=Vector3.right;uv[v]=Vector2.left;
                    ids[len+j*3]=(ushort)n;ids[len+j*3+1]=(ushort)v;ids[len+j*3+2]=(ushort)(n+1+(j+1)%rotor133);
                }
            }
            int[] dent152Indices=null;
            // Only the first cell clamps all the way to zero. Shared seam vertices keep their sky row.
            if(doors52!=null){
                dent152Indices=Array.ConvertAll(ids,v=>(int)v);
                Dent152Divide(doors52,ref p,ref normals,ref uv,ref dent152Indices,ref coat,ref trim);
                int start=doors52.bodyIndices;
                foreach(var piece in doors52.pieces){
                    if(piece.part=="door_fl")for(int j=start;j<start+piece.shell;j++){
                        int v=dent152Indices[j];
                        if(uv[v].x<.005f)uv[v].x=-Mathf.Abs(uv[v].x);
                    }
                    start+=piece.shell;
                }
            }
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name};
            Deform124Skin.Dent208Stock(mesh,p,normals,uv);
            if(doors52!=null){
                int index=doors52.bodyIndices,dress=coat+doors52.trimIndices;
                foreach(var piece in doors52.pieces){
                    if(piece.shell>0)piece.panel52=Doors18.Measure52(p,dent152Indices,index,piece.shell,dress,piece.trim);
                    index+=piece.shell;dress+=piece.trim;
                }
            }
            if(dent152Indices!=null)mesh.SetIndices(dent152Indices,MeshTopology.Triangles,0);
            else mesh.SetIndices(ids,MeshTopology.Triangles,0);
            if(trim>0)mesh.SetSubMeshes(new[]{new SubMeshDescriptor(0,coat),new SubMeshDescriptor(coat,trim)});
            // Raw vertex uploads leave single-range glass and shells without a bounds refresh.
            else mesh.RecalculateBounds();
            mesh.UploadMeshData(!keep);
            return mesh;
        }
        // The texture sheet: colour, surface (metal, shade, smoothness), and what shines with the lights on and when braking.
        public static Texture2D[] Sheet(){
            var file=File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Cars18/sheet.bytes"));
            if(BitConverter.ToUInt32(file,0)!=0x54383143)throw new InvalidDataException("Unknown car texture");
            int w=BitConverter.ToInt32(file,4),h=BitConverter.ToInt32(file,8),mips=BitConverter.ToInt32(file,12),at=16;
            var made=new Texture2D[4];
            for(int i=0;i<4;i++){
                bool lamp=i>1,rich=i==1;int small=lamp?2:i,x=w>>small,y=h>>small,levels=Mathf.Max(1,mips-small),size=0;
                for(int k=0;k<levels;k++)size+=(Mathf.Max(1,x>>k)+3)/4*((Mathf.Max(1,y>>k)+3)/4)*(rich?16:8);
                var tex=made[i]=new Texture2D(x,y,rich?TextureFormat.BC7:TextureFormat.DXT1,levels,i>0){
                    name="Cars "+i,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=lamp?1:4};
                var raw=new Unity.Collections.NativeArray<byte>(size,Unity.Collections.Allocator.Temp);
                Unity.Collections.NativeArray<byte>.Copy(file,at,raw,0,size);at+=size;
                tex.LoadRawTextureData(raw);raw.Dispose();tex.Apply(false,true);
            }
            if(at!=file.Length)throw new InvalidDataException("Car texture length");
            return made;
        }
    }
}
