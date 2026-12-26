using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// The shrubs (town/flora/out3), and which tree stands where. They stand in for the generated thickets at draw time:
// every record keeps its pose, height, trunk collision and seed. The trees themselves are in Trees18.cs.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Models 0..7 are trees, 8..13 shrubs. Tree.model13 is the model plus one; 0 keeps the old mesh.
        internal const int Hedge13=9,Evergreen13=10,Rhodo13=11,Burning13=12,Hydrangea13=13,Bare13=14;
        const int Models13=14,Trees13=8;
        static bool plants13;
        // Level switches of the shrubs in metres.
        float shrubNear13=6,shrubMid13=22;
        const float HandHomeX=662,HandHomeZ=1016,HandHomeKeep=40;

        // Which tree stands for an old crown. Pure function of the place, so read jobs may call it.
        static byte Pick13(int species,float x,float z,int trim){
            if(!plants13||species<0||species>=18)return 0;
            // Lifted pines (YardTrees.cs).
            if(trim>8&&species>=15)return (byte)7;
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

        static byte Shrub13(int shrub,float x,float z)=>
            plants13&&(x-HandHomeX)*(x-HandHomeX)+(z-HandHomeZ)*(z-HandHomeZ)>=HandHomeKeep*HandHomeKeep?(byte)shrub:(byte)0;
        // Columns of the fallen-leaf colours (YardCover.cs) for the new trees; 15 and up are needles.
        static readonly int[] LeafFamily13={4,4,2,4,1,3,15,16};

        sealed class Model13 {
            internal readonly Mesh[] wood=new Mesh[3],leaves=new Mesh[3];
            internal Material bark,leaf;
            internal float height,width;
        }
        Model13[] flora;
        readonly List<Matrix4x4>[] seen13=new List<Matrix4x4>[(Models13-Trees13)*3];
        readonly List<Material> made13=new List<Material>();
        MaterialPropertyBlock[] band13;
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
            try{ReadFlora13();LoadTrees18();plants13=true;}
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
            shrubNear13=Arg13("-f13snear",shrubNear13);shrubMid13=Arg13("-f13smid",shrubMid13);
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Flora13/flora13.bytes")))){
                if(r.ReadUInt32()!=0x33316c46||r.ReadInt32()!=Models13-Trees13)throw new InvalidDataException("plant file version");
                flora=new Model13[Models13];
                string Text()=>System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                var layout=new[]{
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                    new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2)};
                const int stride=28;
                for(int k=Trees13;k<Models13;k++){
                    var m=flora[k]=new Model13();
                    string name=Text(),bark=Text(),atlas=Text();
                    m.height=r.ReadSingle();r.ReadSingle();r.ReadSingle();
                    m.bark=Textured(bark,false);m.leaf=Textured(atlas,true);
                    for(int lod=0;lod<3;lod++){
                        int count=r.ReadInt32(),woodIndices=r.ReadInt32(),leafIndices=r.ReadInt32();
                        var verts=r.ReadBytes(count*stride);
                        var index=new ushort[woodIndices+leafIndices];
                        var raw=r.ReadBytes(index.Length*2);Buffer.BlockCopy(raw,0,index,0,raw.Length);
                        int split=count;
                        for(int i=woodIndices;i<index.Length;i++)split=Mathf.Min(split,index[i]);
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
                    }
                }
            }
            for(int i=0;i<seen13.Length;i++)seen13[i]=new List<Matrix4x4>(16);
            MaterialPropertyBlock Block(float inAt,float outAt,float inHalf,float outHalf){
                var b=new MaterialPropertyBlock();
                b.SetVector("_Flora13Band",new Vector4(inAt,outAt,inHalf,outHalf));
                b.SetFloat("_Flora13Lift",0);
                return b;
            }
            band13=new[]{Block(0,shrubNear13,1,1),Block(shrubNear13,shrubMid13,1,3),Block(shrubMid13,0,3,1)};
            var old=new Vector2[9];
            for(int i=0;i<9;i++){
                var mesh=models[i<3?brushStart+i:frondStart+i-3];
                old[i]=new Vector2(mesh.bounds.max.y,Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.z));
            }
            oldBush13=old;
            Debug.Log($"AMHERST plants13 ready: models {Models13} materials {made13.Count} mesh bytes {bytes} shrubs {shrubNear13}/{shrubMid13} ms {clock.Elapsed.TotalMilliseconds:F0}");
        }
        void Flora13Release(){
            plants13=false;
            if(flora!=null)for(int k=0;k<flora.Length;k++){
                var m=flora[k];if(m==null)continue;
                for(int i=0;i<3;i++){if(m.wood[i])Destroy(m.wood[i]);if(m.leaves[i])Destroy(m.leaves[i]);}
            }
            foreach(var m in made13)if(m)Destroy(m);
        }
        void Flora13Clear(){
            if(!plants13)return;
            foreach(var list in seen13)list.Clear();
            foreach(var k in kinds18)k.far.Clear();
        }

        // The pose of the new crown: the old one's height and root, its breadth kept within the model's natural shape.
        static Matrix4x4 Stretch13(Matrix4x4 m,float across,float up){
            m.m00*=across;m.m10*=across;m.m20*=across;
            m.m01*=up;m.m11*=up;m.m21*=up;
            m.m02*=across;m.m12*=across;m.m22*=across;
            return m;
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
            k=3*(k-Trees13);
            if(d<(shrubNear13+1)*(shrubNear13+1))seen13[k].Add(m);
            if(d>(shrubNear13-1)*(shrubNear13-1)&&d<(shrubMid13+3)*(shrubMid13+3))seen13[k+1].Add(m);
            if(d>(shrubMid13-3)*(shrubMid13-3))seen13[k+2].Add(m);
        }
        // From GatherGrove, for every record that has a new model.
        void Flora13Add(in Tree tree,Matrix4x4 m,float d,float dx,float dz,float range){
            int k=tree.model13-1;
            if(k<Trees13)Tree18(tree,m,range);
            else{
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
                // By the true distance, as the shader fades: the vegetation option's stretch would leave gaps.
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
        void Flora13Draw(){
            if(!plants13)return;
            Trees18Draw();
            // Bark first: it hides what lies behind it.
            for(int pass=0;pass<2;pass++)for(int k=Trees13;k<Models13;k++){
                var model=flora[k];
                for(int lod=0;lod<3;lod++){
                    var list=seen13[3*(k-Trees13)+lod];
                    if(list.Count==0)continue;
                    Flora13Batch(list,pass==0?model.wood[lod]:model.leaves[lod],pass==0?model.bark:model.leaf,lod==2?ShadowCastingMode.Off:ShadowCastingMode.On,band13[lod]);
                }
            }
            if(Valley.Testing&&++frames13==300){
                frames13=0;
                var n=new int[3];
                for(int i=0;i<seen13.Length;i++)n[i%3]+=seen13[i].Count;
                Debug.Log($"AMHERST plants13 drawn shrubs {n[0]}/{n[1]}/{n[2]}");
            }
        }
    }
}
