using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// The round 3/4 trees and shrubs (town/flora/out3). They stand in for the generated crowns and thickets at draw time:
// every record keeps its pose, height, trunk collision and seed. -noplants13 brings the old plants back.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Models 0..7 are trees, 8..13 shrubs. Tree.model13 is the model plus one; 0 keeps the old mesh.
        internal const int Hedge13=9,Evergreen13=10,Rhodo13=11,Burning13=12,Hydrangea13=13,Bare13=14;
        const int Models13=14,Trees13=8;
        // Street trees are the six broadleaf models again with clumps of the crown cut out and the rest pushed
        // about, so that they do not stand like eggs on sticks. They are models 14..19; model13 carries Open13.
        const int Open13=128,Sets13=20;
        static bool IsTree13(int k)=>k<Trees13||k>=Models13;
        static int Index13(int model13)=>(model13&Open13)!=0?Models13+(model13&127)-1:(model13&127)-1;
        static bool plants13;
        // Level switches in metres: trees near|middle|far|horizon, shrubs near|middle|far.
        float treeNear13=20,treeMid13=38,treeFar13=48,shrubNear13=6,shrubMid13=22;
        // The tree switches by graphics preset, Low to Ultra. The command line still wins.
        static readonly Vector3[] Pace17Reach={new Vector3(12,24,32),new Vector3(20,38,48),new Vector3(30,56,72),new Vector3(40,76,96)};
        internal void Pace17Trees(int level){
            var reach=Pace17Reach[Mathf.Clamp(level,0,3)];
            float near=Arg13("-f13near",reach.x),mid=Arg13("-f13mid",reach.y),far=Mathf.Max(mid,Arg13("-f13far",reach.z));
            if(near==treeNear13&&mid==treeMid13&&far==treeFar13)return;
            treeNear13=near;treeMid13=mid;treeFar13=far;
            if(band13==null)return;
            // The cross-fade in the shader reads the same distances.
            void Band(MaterialPropertyBlock b,float inAt,float outAt){
                var v=b.GetVector("_Flora13Band");v.x=inAt;v.y=outAt;b.SetVector("_Flora13Band",v);
            }
            Band(band13[0],0,near);Band(band13[1],near,mid);Band(band13[2],mid,far);Band(band13[3],far,0);
            Band(lift13[0],mid,far);Band(lift13[1],far,0);
        }
        internal Vector3 Pace17TreeBands()=>band13==null?Vector3.zero:new Vector3(
            band13[0].GetVector("_Flora13Band").y,band13[1].GetVector("_Flora13Band").y,band13[2].GetVector("_Flora13Band").y);
        // The horizon level is made at load: one leaf card in thinKeep13 of the far level, made that much larger.
        int thinKeep13=4;
        float thinGrow13=1.7f;
        int castLod13=3;   // the level that casts the nearest shadows
        float castReach13=60;  // how near a tree's swept shadow must come to the camera to be drawn
        const float HandHomeX=662,HandHomeZ=1016,HandHomeKeep=40;

        // Which tree stands for an old crown. Pure function of the place, so read jobs may call it.
        static byte Pick13(int species,float x,float z,int trim){
            if(!plants13||species<0||species>=18)return 0;
            // The owner's garden keeps its own trees.
            if((x-HandHomeX)*(x-HandHomeX)+(z-HandHomeZ)*(z-HandHomeZ)<HandHomeKeep*HandHomeKeep)return 0;
            // Crowns shaped round wires and the stair pine keep their shape (slots 1..8). Higher slots are lifted pines.
            if(trim>0)return species>=15&&trim>8?(byte)7:(byte)0;
            float h=Valley.Hash01(x,z,1301);
            int sugar=Valley.Hash01(x,z,1302)<.5f?0:1;
            if(species>=15)return (byte)((h<.58f?6:7)+1);
            const int oak=2,red=3,birch=4,elm=5;
            if(species>=9){
                // The Common and the older streets round it (world z is north).
                float cx=x+380,cz=z+1650;
                if(cx*cx+cz*cz<520*520)return (byte)((h<.46f?elm:h<.8f?sugar:h<.9f?red:oak)+1);
                return (byte)((h<.45f?sugar:h<.69f?oak:h<.9f?red:elm)+1);
            }
            // Birch comes in small groups.
            if(Mathf.PerlinNoise(x*.047f+19.3f,z*.047f+71.7f)>.68f&&h<.75f)return birch+1;
            return (byte)((h<.34f?sugar:h<.62f?oak:h<.94f?red:elm)+1);
        }

        static byte Street13(byte model,int species,bool planted)=>
            model>0&&model<=6&&(planted||species>=9&&species<15)?(byte)(model|Open13):model;
        static byte Shrub13(int shrub,float x,float z)=>
            plants13&&(x-HandHomeX)*(x-HandHomeX)+(z-HandHomeZ)*(z-HandHomeZ)>=HandHomeKeep*HandHomeKeep?(byte)shrub:(byte)0;
        // Columns of the fallen-leaf colours (YardCover.cs) for the new trees; 15 and up are needles.
        static readonly int[] LeafFamily13={4,4,2,4,1,3,15,16};

        sealed class Model13 {
            internal readonly Mesh[] wood=new Mesh[4],leaves=new Mesh[4];
            internal Material bark,leaf;
            internal float height,width;
            internal bool conifer;
        }
        Model13[] flora;
        readonly List<Matrix4x4>[] seen13=new List<Matrix4x4>[Sets13*4],cast13=new List<Matrix4x4>[Sets13*2];
        readonly List<Material> made13=new List<Material>();
        MaterialPropertyBlock[] band13,lift13;
        MaterialPropertyBlock plain13;
        Vector2[] oldBush13;       // height and width of the old brush and frond meshes
        int frames13;
        readonly HashSet<Vector2>[] told13={new(),new(),new(),new(),new(),new()};

        static float Arg13(string name,float fallback){
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,name);
            return at>=0&&at+1<args.Length&&float.TryParse(args[at+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float v)?v:fallback;
        }
        void LoadFlora13(){
            plants13=false;
            if(Valley.Off("plants13"))return;
            try{ReadFlora13();plants13=true;}
            catch(Exception e){Debug.LogWarning("AMHERST plants13 disabled: "+e.Message);}
        }
        void ReadFlora13(){
            var clock=System.Diagnostics.Stopwatch.StartNew();
            Shader.SetGlobalFloat("_TreeSway",Arg13("-f13sway",Valley.Off("treesway")?0:1));
            var leafBase=Resources.Load<Material>("Flora13/Flora13Leaf");
            var barkBase=Resources.Load<Material>("Flora13/Flora13Bark");
            if(!leafBase||!barkBase||!leafBase.shader.isSupported)throw new InvalidDataException("no plant material");
            var sets=new Dictionary<string,Material>();
            Material Textured(string name,bool isLeaf){
                if(sets.TryGetValue(name,out var mat))return mat;
                var albedo=Resources.Load<Texture2D>("Flora13/"+name+"_albedo");
                var normal=Resources.Load<Texture2D>("Flora13/"+name+"_normal");
                if(!albedo||!normal)throw new InvalidDataException("no texture "+name);
                mat=new Material(isLeaf?leafBase:barkBase){name="Flora13 "+name,enableInstancing=true};
                mat.SetTexture("_BaseMap",albedo);mat.SetTexture("_BumpMap",normal);
                // Albedo stays in the range of real leaves (soft ceiling), and little sky is mirrored in the cards:
                // their backs keep the front's normal, so they would otherwise gleam near white.
                float turn13=isLeaf?Arg13("-f13turn",.6f):0;
                float smooth13=Arg13("-f13smooth",-1);if(isLeaf&&smooth13>=0)mat.SetFloat("_Smoothness",smooth13);
                // z is the share of the sky mirrored (PlantSurface turns it into the Specular colour); -f13mirror 1 gives every card and trunk the full share.
                var ceil13=!isLeaf?new Vector4(.30f,.45f,.3f,turn13):name.StartsWith("conifer",StringComparison.Ordinal)?new Vector4(.09f,.16f,.08f,turn13):
                    name.StartsWith("shrub",StringComparison.Ordinal)?new Vector4(.22f,.40f,.2f,turn13):new Vector4(.34f,.55f,.2f,turn13);
                float mirror13=Arg13("-f13mirror",-1);if(mirror13>=0)ceil13.z=mirror13;
                mat.SetVector("_Flora13Ceil",ceil13);
                sets.Add(name,mat);made13.Add(mat);
                return mat;
            }
            long bytes=0;
            treeNear13=Arg13("-f13near",treeNear13);treeMid13=Arg13("-f13mid",treeMid13);treeFar13=Mathf.Max(treeMid13,Arg13("-f13far",treeFar13));
            shrubNear13=Arg13("-f13snear",shrubNear13);shrubMid13=Arg13("-f13smid",shrubMid13);
            thinKeep13=Mathf.Max(1,(int)Arg13("-f13keep",thinKeep13));thinGrow13=Arg13("-f13grow",thinGrow13);castLod13=Mathf.Clamp((int)Arg13("-f13cast",castLod13),1,3);castReach13=Arg13("-f13reach",castReach13);
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Flora13/flora13.bytes")))){
                if(r.ReadUInt32()!=0x33316c46||r.ReadInt32()!=Models13)throw new InvalidDataException("plant file version");
                flora=new Model13[Sets13];
                string Text()=>System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                var layout=new[]{
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                    new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2)};
                const int stride=28;
                for(int k=0;k<Models13;k++){
                    var m=flora[k]=new Model13();
                    string name=Text(),bark=Text(),atlas=Text();
                    m.height=r.ReadSingle();r.ReadSingle();r.ReadSingle();
                    m.conifer=atlas.StartsWith("conifer",StringComparison.Ordinal);
                    m.bark=Textured(bark,false);m.leaf=Textured(atlas,true);
                    for(int lod=0;lod<3;lod++){
                        int count=r.ReadInt32(),woodIndices=r.ReadInt32(),leafIndices=r.ReadInt32();
                        var verts=r.ReadBytes(count*stride);
                        var index=new ushort[woodIndices+leafIndices];
                        var raw=r.ReadBytes(index.Length*2);Buffer.BlockCopy(raw,0,index,0,raw.Length);
                        int split=count;
                        for(int i=woodIndices;i<index.Length;i++)split=Mathf.Min(split,index[i]);
                        if(k<6){
                            var open=flora[Models13+k]??(flora[Models13+k]=new Model13{bark=m.bark,leaf=m.leaf,height=m.height});
                            var crown=Cards13(verts,stride,split,index,woodIndices,1,1,k+1,out int opened);
                            crown.name=name+" open leaves"+lod;open.leaves[lod]=crown;bytes+=opened;
                            if(lod==2){
                                var thin=Cards13(verts,stride,split,index,woodIndices,thinKeep13,thinGrow13,k+1,out int size);
                                thin.name=name+" open leaves3";open.leaves[3]=thin;bytes+=size;
                            }
                        }
                        Mesh Part(int first,int vertices,int from,int indices,string label){
                            var mesh=new Mesh{name=name+" "+label+lod};
                            mesh.SetVertexBufferParams(vertices,layout);
                            mesh.SetVertexBufferData(verts,first*stride,0,vertices*stride);
                            var own=new ushort[indices];
                            for(int i=0;i<indices;i++)own[i]=(ushort)(index[from+i]-first);
                            mesh.SetTriangles(own,0);
                            mesh.RecalculateBounds();
                            if(lod==0&&label=="leaves")m.width=Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.z);
                            mesh.UploadMeshData(true);
                            bytes+=vertices*stride+indices*2;
                            return mesh;
                        }
                        m.wood[lod]=Part(0,split,0,woodIndices,"wood");
                        m.leaves[lod]=Part(split,count-split,woodIndices,leafIndices,"leaves");
                        if(k<6){flora[Models13+k].wood[lod]=m.wood[lod];if(lod==2)flora[Models13+k].wood[3]=m.wood[2];}
                        if(lod==2&&k<Trees13){
                            m.wood[3]=m.wood[2];
                            var mesh=Cards13(verts,stride,split,index,woodIndices,thinKeep13,thinGrow13,0,out int size);
                            mesh.name=name+" leaves3";m.leaves[3]=mesh;bytes+=size;
                        }
                    }
                }
            }
            for(int i=0;i<seen13.Length;i++)seen13[i]=new List<Matrix4x4>(16);
            for(int i=0;i<cast13.Length;i++)cast13[i]=new List<Matrix4x4>(16);
            MaterialPropertyBlock Block(float inAt,float outAt,float inHalf,float outHalf,float lift){
                var b=new MaterialPropertyBlock();
                b.SetVector("_Flora13Band",new Vector4(inAt,outAt,inHalf,outHalf));
                b.SetFloat("_Flora13Lift",lift);
                return b;
            }
            band13=new[]{Block(0,treeNear13,1,2,0),Block(treeNear13,treeMid13,2,4,0),Block(treeMid13,treeFar13,4,4,0),Block(treeFar13,0,4,1,0),
                         Block(0,shrubNear13,1,1,0),Block(shrubNear13,shrubMid13,1,3,0),Block(shrubMid13,0,3,1,0)};
            // The two far pine levels are a little darker than the middle one.
            lift13=new[]{Block(treeMid13,treeFar13,4,4,.14f),Block(treeFar13,0,4,1,.14f)};
            plain13=Block(0,0,1,1,0);
            var old=new Vector2[9];
            for(int i=0;i<9;i++){
                var mesh=models[i<3?brushStart+i:frondStart+i-3];
                old[i]=new Vector2(mesh.bounds.max.y,Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.z));
            }
            oldBush13=old;
            Debug.Log($"AMHERST plants13 ready: models {Models13} materials {made13.Count} mesh bytes {bytes} switches {treeNear13}/{treeMid13}/{treeFar13} keep {thinKeep13} shrubs {shrubNear13}/{shrubMid13} ms {clock.Elapsed.TotalMilliseconds:F0}");
        }
        static float Lump13(int x,int y,int z,int salt){
            uint h=unchecked((uint)(x*73856093)^(uint)(y*19349663)^(uint)(z*83492791)^(uint)(salt*2654435761u));
            h^=h>>13;h*=0x5bd1e995u;h^=h>>15;
            return (h&0xffff)/65535f;
        }
        // The leaf cards (connected pieces of the leaf triangles) again: every keep-th one, grown about its own middle.
        // With a seed, the crown is opened: it is cut into clumps about 2 m across, a quarter of them go and the rest
        // move out or in from the trunk. The rule reads only the place, so all levels of a tree lose the same clumps.
        static Mesh Cards13(byte[] verts,int stride,int first,ushort[] index,int from,int keep,float grow,int seed,out int size){
            int count=verts.Length/stride-first;
            var root=new int[count];
            for(int i=0;i<count;i++)root[i]=i;
            int Find(int a){while(root[a]!=a)a=root[a]=root[root[a]];return a;}
            for(int i=from;i<index.Length;i+=3){
                int a=Find(index[i]-first);
                root[Find(index[i+1]-first)]=a;root[Find(index[i+2]-first)]=a;
            }
            var card=new Dictionary<int,int>();
            var middle=new List<Vector4>();
            var of=new int[count];
            for(int i=0;i<count;i++){
                int r=Find(i);
                if(!card.TryGetValue(r,out int c)){card.Add(r,c=middle.Count);middle.Add(Vector4.zero);}
                of[i]=c;
                int at=(first+i)*stride;
                middle[c]+=new Vector4(BitConverter.ToSingle(verts,at),BitConverter.ToSingle(verts,at+4),BitConverter.ToSingle(verts,at+8),1);
            }
            var shift=new Vector3[middle.Count];
            var gone=new bool[middle.Count];
            var taken=0;
            for(int c=0;c<middle.Count;c++){
                if(seed==0){gone[c]=c%keep!=0;continue;}
                Vector4 at=middle[c]/middle[c].w;
                int cx=Mathf.FloorToInt(at.x/2.1f+.5f),cy=Mathf.FloorToInt(at.y/1.8f),cz=Mathf.FloorToInt(at.z/2.1f+.5f);
                if(Lump13(cx,cy,cz,seed)<.28f){gone[c]=true;continue;}
                var clump=new Vector3(cx*2.1f,0,cz*2.1f);
                float push=(Lump13(cx,cy,cz,seed+101)-.42f)*.5f;
                shift[c]=clump*push+Vector3.up*((Lump13(cx,cy,cz,seed+202)-.5f)*.7f);
                if(taken++%keep!=0)gone[c]=true;
            }
            var moved=new byte[count*stride];
            var kept=new int[count];
            int used=0;
            for(int i=0;i<count;i++){
                int c=of[i];kept[i]=-1;
                if(gone[c])continue;
                Buffer.BlockCopy(verts,(first+i)*stride,moved,used*stride,stride);
                Vector4 m=middle[c]/middle[c].w;
                for(int axis=0;axis<3;axis++){
                    float centre=axis==0?m.x:axis==1?m.y:m.z;
                    float v=centre+shift[c][axis]+(BitConverter.ToSingle(verts,(first+i)*stride+axis*4)-centre)*grow;
                    BitConverter.TryWriteBytes(new Span<byte>(moved,used*stride+axis*4,4),v);
                }
                kept[i]=used++;
            }
            var tris=new List<ushort>();
            for(int i=from;i<index.Length;i+=3)if(kept[index[i]-first]>=0)
                for(int j=0;j<3;j++)tris.Add((ushort)kept[index[i+j]-first]);
            var mesh=new Mesh();
            mesh.SetVertexBufferParams(used,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2));
            mesh.SetVertexBufferData(moved,0,0,used*stride);
            mesh.SetTriangles(tris,0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            size=used*stride+tris.Count*2;
            return mesh;
        }
        void Flora13Release(){
            plants13=false;
            if(flora!=null)for(int k=0;k<flora.Length;k++){
                var m=flora[k];if(m==null)continue;
                for(int i=0;i<4;i++){if(k<Models13&&i<3&&m.wood[i])Destroy(m.wood[i]);if(m.leaves[i])Destroy(m.leaves[i]);}
            }
            foreach(var m in made13)if(m)Destroy(m);
        }
        void Flora13Clear(){
            if(!plants13)return;
            foreach(var list in seen13)list.Clear();
            foreach(var list in cast13)list.Clear();
        }

        // The pose of the new crown: the old one's height and root, its breadth kept within the model's natural shape.
        static Matrix4x4 Stretch13(Matrix4x4 m,float across,float up){
            m.m00*=across;m.m10*=across;m.m20*=across;
            m.m01*=up;m.m11*=up;m.m21*=up;
            m.m02*=across;m.m12*=across;m.m22*=across;
            return m;
        }
        Matrix4x4 TreePose13(int k,int species,Matrix4x4 m){
            float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20),tall=Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            float up=Canopy.Heights[species]/flora[k].height;
            float shape=breadth/Mathf.Max(.01f,tall);
            return Stretch13(m,up*Mathf.Clamp(shape,.72f,1.3f)/Mathf.Max(.01f,shape)*1.1f,up);
        }
        // A shrub the size of the old thicket 'bush' (0..2 brush, 3..8 frond) that stood there.
        Matrix4x4 ShrubPose13(int k,int bush,Matrix4x4 m){
            float breadth=Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20),tall=Mathf.Sqrt(m.m01*m.m01+m.m11*m.m11+m.m21*m.m21);
            float deep=Mathf.Sqrt(m.m02*m.m02+m.m12*m.m12+m.m22*m.m22);
            var model=flora[k];
            float across,up,through;
            if(k==Hedge13-1){
                // One clipped section for each of the old plants; they stand 1.36 m apart.
                across=up=through=.7f;
            }else{
                float high=oldBush13[bush].x*tall,wide=oldBush13[bush].y*breadth;
                up=high/model.height;
                across=through=Mathf.Clamp(wide/model.width,up*.6f,up*1.2f);
                up=Mathf.Clamp(up,across*.85f,across*1.35f);
            }
            return Stretch13(m,across/Mathf.Max(.001f,breadth),up/Mathf.Max(.001f,tall))*Matrix4x4.Scale(new Vector3(1,1,breadth/Mathf.Max(.001f,deep)));
        }
        // Into the level lists by distance, into both where one dissolves into the next.
        void Levels13(int k,in Matrix4x4 m,float d){
            if(!IsTree13(k)){
                if(d<(shrubNear13+1)*(shrubNear13+1))seen13[4*k].Add(m);
                if(d>(shrubNear13-1)*(shrubNear13-1)&&d<(shrubMid13+3)*(shrubMid13+3))seen13[4*k+1].Add(m);
                if(d>(shrubMid13-3)*(shrubMid13-3))seen13[4*k+2].Add(m);
                return;
            }
            if(d<(treeNear13+2)*(treeNear13+2))seen13[4*k].Add(m);
            if(d>(treeNear13-2)*(treeNear13-2)&&d<(treeMid13+4)*(treeMid13+4))seen13[4*k+1].Add(m);
            if(d>(treeMid13-4)*(treeMid13-4)&&d<(treeFar13+4)*(treeFar13+4))seen13[4*k+2].Add(m);
            if(d>(treeFar13-4)*(treeFar13-4))seen13[4*k+3].Add(m);
        }
        // From GatherGrove, for every record that has a new model.
        void Flora13Add(in Tree tree,Matrix4x4 m,float d,float dx,float dz,float range){
            int k=Index13(tree.model13);
            if(IsTree13(k)){
                if(Street18(tree,k,range))return;
                var pose=TreePose13(k,tree.species,m);
                if(d<tree.middle2){
                    bool shades=true;
                    // As AddCaster, with a shorter reach: the new crowns are dearer to draw into the cascades.
                    if(range>castReach13*castReach13){
                        float f=Mathf.Clamp01(-(dx*castSweep.x+dz*castSweep.y)*inverseSweep);
                        float x=dx+f*castSweep.x,z=dz+f*castSweep.y;
                        shades=x*x+z*z<=castReach13*castReach13;
                    }
                    if(shades){
                        float limit=26+Mathf.Repeat(m.m03*.53f+m.m23*1.3f,8);
                        cast13[2*k+(range>limit*limit?1:0)].Add(pose);
                    }
                }
                // By the true distance, as the shader fades: the vegetation option's stretch would leave gaps.
                if(Inside(canopyPlanes,m.m03,m.m13,m.m23))Levels13(k,pose,d/gfx15Leaf);
            }else{
                if(tree.brushRange>0){
                    float grown=Mathf.Clamp01((tree.brushRange-Mathf.Sqrt(d))/(k==Bare13-1?25:49));
                    if(k==Bare13-1)grown=Mathf.Clamp01((95-Mathf.Sqrt(d))/25);
                    if(grown<=0)return;
                    m.m11*=grown;
                }
                int bush=tree.species>=18?3+tree.species-18:tree.species%3;
                // The hedge and shrubs round houses were sunk for the old leaf cards' sake.
                if(tree.species<18)m.m13+=.06f;
                if(Valley.Testing&&d<300*300&&told13[k-Trees13].Count<6&&told13[k-Trees13].Add(new Vector2(m.m03,m.m23)))
                    Debug.Log($"AMHERST plants13 shrub {k+1} at {m.m03:F1} {-m.m23:F1} pose {m.m13:F1}");
                Levels13(k,ShrubPose13(k,bush,m),d/gfx15Leaf);
            }
        }
        // Foundation beds (YardCover.cs): kind 0..2 is the house's own shrub.
        void Flora13Bed(int brush,Vector2 p,in Matrix4x4 m,float d){
            int k=brush==0?Hydrangea13:brush==1?Rhodo13:Evergreen13;
            if(Campus10.Lawn(Data,p))k=brush==1?Evergreen13:Burning13;
            if(Valley.Testing&&d<60*60&&told13[k-1-Trees13].Count<6&&told13[k-1-Trees13].Add(new Vector2(m.m03,m.m23)))
                Debug.Log($"AMHERST plants13 bed {k} at {p.x:F1} {p.y:F1}");
            var pose=m;pose.m13+=.03f;
            Levels13(k-1,ShrubPose13(k-1,brush,pose),d);
        }
        void Flora13Batch(List<Matrix4x4> list,Mesh mesh,Material material,ShadowCastingMode shadows,MaterialPropertyBlock props){
            var args=new RenderParams(material){shadowCastingMode=shadows,receiveShadows=shadows!=ShadowCastingMode.ShadowsOnly,matProps=props};
            for(int start=0;start<list.Count;start+=buffer.Length){
                int count=Mathf.Min(buffer.Length,list.Count-start);
                list.CopyTo(start,buffer,0,count);
                Graphics.RenderMeshInstanced(args,mesh,0,buffer,count);
            }
        }
        int cut13=-1;      // testing: parts left out, to time them
        void Flora13Draw(){
            if(!plants13)return;
            if(cut13<0){
                var a=Environment.GetCommandLineArgs();
                cut13=(Array.IndexOf(a,"-f13noshadow")>=0?1:0)|(Array.IndexOf(a,"-f13nofar")>=0?2:0)|(Array.IndexOf(a,"-f13noleaf")>=0?4:0)|
                    (Array.IndexOf(a,"-f13nodraw")>=0?8:0)|(Array.IndexOf(a,"-f13noshrub")>=0?16:0)|
                    (Array.IndexOf(a,"-f13noshrubshadow")>=0?32:0);
            }
            if((cut13&8)!=0)return;
            // Bark first: it hides what lies behind it.
            for(int pass=0;pass<2;pass++)for(int k=0;k<Sets13;k++){
                if((cut13&16)!=0&&!IsTree13(k))continue;
                var model=flora[k];
                for(int lod=0;lod<(IsTree13(k)?4:3);lod++){
                    var list=seen13[4*k+lod];
                    if(list.Count==0||(lod>=2&&(cut13&2)!=0)||(pass==1&&(cut13&4)!=0))continue;
                    var props=lod>=2&&IsTree13(k)&&model.conifer?lift13[lod-2]:band13[(IsTree13(k)?0:4)+lod];
                    // Trees cast from their own lists; shrubs cast themselves, near and middle only.
                    var shadows=IsTree13(k)||lod==2||(cut13&32)!=0?ShadowCastingMode.Off:ShadowCastingMode.On;
                    Flora13Batch(list,pass==0?model.wood[lod]:model.leaves[lod],pass==0?model.bark:model.leaf,shadows,props);
                }
                if(!IsTree13(k))continue;
                for(int far=0;far<2;far++){
                    var list=cast13[2*k+far];
                    if(list.Count==0||(cut13&1)!=0||(pass==1&&(cut13&4)!=0))continue;
                    int lod=far==0?castLod13:3;
                    Flora13Batch(list,pass==0?model.wood[lod]:model.leaves[lod],pass==0?model.bark:model.leaf,ShadowCastingMode.ShadowsOnly,plain13);
                }
            }
            if(Valley.Testing&&++frames13==300){
                frames13=0;
                var n=new int[7];int shade=0;
                for(int i=0;i<seen13.Length;i++)n[IsTree13(i/4)?i%4:4+i%4%3]+=seen13[i].Count;
                foreach(var list in cast13)shade+=list.Count;
                Debug.Log($"AMHERST plants13 drawn trees {n[0]}/{n[1]}/{n[2]}/{n[3]} casters {shade} shrubs {n[4]}/{n[5]}/{n[6]}");
            }
        }
    }
}
