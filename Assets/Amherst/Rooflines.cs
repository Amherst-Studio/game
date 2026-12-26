using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Keep each residential shell independent of the 7x7 collision and
        // surface window. A change of block alone can never swap its model.
        const int HouseVariants=28;
        readonly struct HouseSite {
            internal readonly Matrix4x4 matrix;
            internal readonly int slot;
            internal readonly float radius2,reach;
            internal readonly Vector3 center;
            internal readonly bool custom;
            internal HouseSite(Matrix4x4 m,int i,bool custom,Bounds box){
                matrix=m;slot=i;this.custom=custom;
                center=m.MultiplyPoint3x4(box.center);
                var span=box.extents;
                float x=Mathf.Abs(m.m00)*span.x+Mathf.Abs(m.m02)*span.z;
                float y=Mathf.Abs(m.m11)*span.y;
                float z=Mathf.Abs(m.m20)*span.x+Mathf.Abs(m.m22)*span.z;
                reach=Mathf.Sqrt(x*x+y*y+z*z);
                // Wider houses need their projecting frames for longer. Spread
                // transitions along the street, independent of the direction.
                float extent=Mathf.Sqrt(Mathf.Max(m.m00*m.m00+m.m20*m.m20,m.m02*m.m02+m.m22*m.m22));
                float d=107+Mathf.Clamp(extent,.5f,2)*32+Mathf.Repeat(m.m03*7+m.m23*3,21);
                radius2=d*d;
            }
        }
        sealed class ResidentialCell {
            internal readonly List<HouseSite> sites=new();
            internal GameObject[] near;      // StandingHomes: the ones that stand as objects
            internal Bounds bounds;
        }
        static int HomeModel(int slot)=>slot+(slot<14?24:36);
        static bool SharedHouse(int id)=>id>=24&&id<38||SmallLanding(id);
        readonly Dictionary<Vector2Int,ResidentialCell> streetHomes=new();
        readonly Mesh[] houseShell=new Mesh[HouseVariants];
        readonly List<Matrix4x4>[] streetBatch=new List<Matrix4x4>[HouseVariants];
        readonly int[] fullFaces=new int[HouseVariants],shellFaces=new int[HouseVariants];
        int houseSites,closeCount,distantCount,skinFaces,oldFaces,sameBlock,farOnly,activeSwaps;
        internal int FullHomes=>closeCount;
        internal int LightHomes=>distantCount;
        internal int InsideHomes=>activeSwaps;
        internal int ResidentialFaces=>skinFaces;
        internal int ReferenceFaces=>oldFaces;
        readonly Vector4[] homePlanes=new Vector4[6];
        Material skin;
        void ReadShells(){
            var asset=Resources.Load<TextAsset>("HomeElevations");
            using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
                if(r.ReadInt32()!=0x314f4c48||r.ReadInt32()!=HouseVariants)throw new InvalidDataException("Expected HLO1");
                for(int slot=0;slot<HouseVariants;slot++){
                    int faces=r.ReadInt32();
                    if(faces<12||faces>260)throw new InvalidDataException("House model size");
                    var pos=new Vector3[faces*3];var uv=new Vector2[pos.Length];var order=new int[pos.Length];
                    for(int i=0;i<pos.Length;i++){
                        pos[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                        uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        order[i]=FlipIndex(i-i%3,i);
                    }
                    var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=pos,uv=uv,triangles=order};
                    m.RecalculateNormals();m.RecalculateBounds();m.UploadMeshData(true);
                    houseShell[slot]=m;shellFaces[slot]=faces;
                    var detail=models[HomeModel(slot)];
                    for(int layer=0;layer<detail.subMeshCount;layer++)
                        fullFaces[slot]+=(int)detail.GetIndexCount(layer)/3;
                    streetBatch[slot]=new List<Matrix4x4>(64);
                    visible[HomeModel(slot)]=new List<Matrix4x4>(12);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing HLO data");
            }
            Resources.UnloadAsset(asset);
            var atlas=Resources.Load<Texture2D>("HomePaint");
            atlas.filterMode=FilterMode.Trilinear;atlas.anisoLevel=8;atlas.mipMapBias=-.18f;
            skin=Lit(atlas,.15f);
        }
        void ReadHomes(HashSet<Vector2Int> occupied){
            ReadShells();
            var asset=Resources.Load<TextAsset>("HomeSites");
            using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
                if(r.ReadInt32()!=0x31455348)throw new InvalidDataException("Expected HSE1");
                houseSites=r.ReadInt32();
                if(houseSites!=Data.landings.entries.Count)throw new InvalidDataException("House and sill counts differ");
                int bendOwners=0;
                for(int i=0;i<houseSites;i++){
                    int id=(int)r.ReadSingle();float x=r.ReadSingle(),z=r.ReadSingle(),a=r.ReadSingle();
                    var scale=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    var key=Address(x,z);
                    if(!SharedHouse(id)||!occupied.Add(key)||!Data.landings.entries.TryGetValue(key,out var sill))
                        throw new InvalidDataException("Unexpected house at "+key);
                    // Keep HSE1 ownership so Skyline cannot resurrect the
                    // old 27 kit. The fitted mesh now covers both distances.
                    if(key==EastAddress){
                        if(id!=27||!loopHomes.Contains(key)||!eastShell)
                            throw new InvalidDataException("East house registration");
                        continue;
                    }
                    // HSE1 has reserved this footprint for Skyline. Keep
                    // the landing and suppress the alternate kit at all ranges.
                    if(bendHouses.TryGetValue(key,out var owner)){
                        if(owner.kit!=id||!owner.house)
                            throw new InvalidDataException("Bend house registration "+key);
                        bendOwners++;
                        continue;
                    }
                    if(FabricOwns(key))continue;
                    var pose=Matrix4x4.TRS(new Vector3(x,sill.datum,-z),Quaternion.Euler(0,a*Mathf.Rad2Deg,0),scale);
                    var cell=WorldData.Cell(new Vector2(x,z));
                    if(!streetHomes.TryGetValue(cell,out var group)){
                        group=streetHomes[cell]=new ResidentialCell();
                        group.bounds=new Bounds(new Vector3(x,sill.datum,-z),Vector3.zero);
                    }
                    float reach=9*Mathf.Max(scale.x,scale.z)*1.44f;
                    group.bounds.Encapsulate(new Vector3(x-reach,sill.datum-3,-z-reach));
                    group.bounds.Encapsulate(new Vector3(x+reach,sill.datum+13,-z+reach));
                    group.sites.Add(new HouseSite(pose,id-(id<38?24:36),loopHomes.Contains(key),models[id].bounds));
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing HSE data");
                if(bendOwners!=7||bendOwners!=bendHouses.Count)
                    throw new InvalidDataException("Bend owner count");
            }
            Resources.UnloadAsset(asset);
        }
        void BeginHomes(){
            closeCount=distantCount=skinFaces=oldFaces=sameBlock=farOnly=activeSwaps=0;
            for(int i=0;i<6;i++){
                Vector3 v=planes[i].normal;
                homePlanes[i]=new Vector4(v.x,v.y,v.z,planes[i].distance+.05f);
            }
            foreach(var list in streetBatch)list.Clear();
        }
        void GatherHomes(Vector2Int key,bool live,Vector3 eye){
            if(!streetHomes.TryGetValue(key,out var group)||!GeometryUtility.TestPlanesAABB(planes,group.bounds))return;
            for(int n=0;n<group.sites.Count;n++){
                var site=group.sites[n];
                if(site.custom&&cherry.activeSelf)continue;
                int slot=site.slot,id=HomeModel(slot);
                var m=site.matrix;
                float dx=m.m03-eye.x,dy=m.m13-eye.y,dz=m.m23-eye.z;
                bool close=dx*dx+dy*dy+dz*dz<site.radius2;
                var c=site.center;
                if(!Inside(close?objectPlanes:homePlanes,c.x,c.y,c.z,site.reach))continue;
                oldFaces+=live?fullFaces[slot]:14;
                if(close){
                    if(group.near==null||!group.near[n])visible[id].Add(m);
                    closeCount++;skinFaces+=fullFaces[slot];
                }else{
                    streetBatch[slot].Add(m);
                    distantCount++;skinFaces+=shellFaces[slot];
                    if(live)activeSwaps++;else farOnly++;
                }
                if(live)sameBlock++;
            }
        }
        void DrawHomes(){
            var args=new RenderParams(skin){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            for(int k=0;k<HouseVariants;k++){
                var list=streetBatch[k];
                for(int i=0;i<list.Count;i+=buffer.Length){
                    int n=Mathf.Min(buffer.Length,list.Count-i);
                    list.CopyTo(i,buffer,0,n);
                    Graphics.RenderMeshInstanced(args,houseShell[k],0,buffer,n);
                }
            }
        }
        internal void AuditHomes(string name){
            int tested=0;
            foreach(var pair in active){
                if(!streetHomes.TryGetValue(pair.Key,out var group))continue;
                foreach(var site in group.sites){
                    if(site.custom)continue;
                    if(!pair.Value.elements.TryGetValue(HomeModel(site.slot),out var list)||!list.Contains(site.matrix))
                       throw new InvalidDataException("Home alignment in "+pair.Key+" "+site.matrix.GetColumn(3));
                    tested++;
                }
            }
            if(sameBlock+farOnly!=closeCount+distantCount)throw new InvalidDataException("Residential count");
            if(land.mipmapCount<2||land.width!=8192)throw new InvalidDataException("Valley texture");
            Debug.Log($"AMHERST houses {name} sites={houseSites} aligned={tested} close={closeCount} shells={distantCount} inside={activeSwaps} beyond={farOnly} previous={oldFaces} submitted={skinFaces} ground={land.width} format={land.format} mips={land.mipmapCount}");
        }
        void ReleaseHomes(){
            ReleaseFar18();
            foreach(var m in houseShell)Destroy(m);
            Destroy(skin);
        }
    }
}
