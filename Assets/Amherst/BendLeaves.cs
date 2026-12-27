using System;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Cherry already decoded these swatches and normals. Transfer each
        // triangle once, reuniting blades divided between nearest-house packets.
        struct BendLeafRun {
            public int first,faces,group,to;
        }
        BendLeafRun[][] bendLeafRuns;
        SurfaceBuffers[] bendLeafUpload;
        (int mask, Mesh mesh)[] bendLeaves;
        void LoadBendLeaves(byte[] raw){
            var file=Resources.Load<TextAsset>("BendLeaves");
            if(!file)throw new InvalidDataException("Missing Bend leaf index");
            try{
                using var r=new BinaryReader(new MemoryStream(file.bytes));
                if(r.ReadInt32()!=0x314c4442||r.ReadInt32()!=raw.Length||
                   r.ReadInt32()!=17||r.ReadInt32()!=59280)
                    throw new InvalidDataException("Bend leaf source");
                bendLeaves=new (int,Mesh)[17];
                bendLeafUpload=new SurfaceBuffers[bendLeaves.Length];
                int total=0;
                for(int i=0;i<bendLeaves.Length;i++){
                    int mask=r.ReadInt32(),faces=r.ReadInt32();
                    if((mask!=2&&mask!=4&&mask!=6)||faces<=0||faces%8!=0||faces>8000)
                        throw new InvalidDataException("Bend leaf cluster");
                    bendLeaves[i].mask=mask;
                    int n=faces*3;
                    bendLeafUpload[i]=new SurfaceBuffers{
                        vertices=new Vector3[n],normals=new Vector3[n],uv=new Vector2[n],order=new int[n]
                    };
                    total+=faces;
                }
                bendLeafRuns=new BendLeafRun[10][];
                for(int i=0;i<10;i++){
                    int rows=r.ReadInt32(),end=0;
                    if(rows<0||rows>1600)throw new InvalidDataException("Bend leaf runs");
                    var list=bendLeafRuns[i]=new BendLeafRun[rows];
                    for(int j=0;j<rows;j++){
                        int first=r.ReadUInt16(),n=r.ReadUInt16(),group=r.ReadUInt16(),to=r.ReadUInt16();
                        if(first<end||n==0||group>=bendLeaves.Length||3*(to+n)>bendLeafUpload[group].vertices.Length)
                            throw new InvalidDataException("Bend leaf address");
                        list[j]=new BendLeafRun{first=first,faces=n,group=group,to=to};
                        end=first+n;
                        total-=n;
                    }
                }
                if(total!=0||r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Incomplete Bend leaf index");
            }finally{Resources.UnloadAsset(file);}
        }

        static void CopyBendLeafRange(SurfaceBuffers src,int from,SurfaceBuffers dst,int to,int count){
            Array.Copy(src.vertices,from,dst.vertices,to,count);
            Array.Copy(src.normals,from,dst.normals,to,count);
            Array.Copy(src.uv,from,dst.uv,to,count);
        }

        // Last transfer, after East, Porch, stones and fronts. Contact data
        // has already been copied out. All surviving indices keep their
        // original material, winding and order within that material.
        void TransferBendLeaves(int packet,SurfaceBuffers b){
            var runs=bendLeafRuns[packet];
            if(runs.Length==0)return;
            var shifts=new int[b.vertexCount/3];
            int moved=0;
            foreach(var run in runs){
                if(run.first+run.faces>shifts.Length)throw new InvalidDataException("Bend leaf source range");
                var dst=bendLeafUpload[run.group];
                CopyBendLeafRange(b,run.first*3,dst,run.to*3,run.faces*3);
                for(int j=0;j<run.faces;j++){
                    shifts[run.first+j]=-1;
                    int p=(run.to+j)*3;
                    if(dst.order[p+1]!=0)throw new InvalidDataException("Duplicate Bend leaf");
                    dst.order[p]=p;dst.order[p+1]=p+2;dst.order[p+2]=p+1;
                }
                moved+=run.faces;
                dst.vertexCount+=3*run.faces;
            }
            // Array.Copy supports overlapping source and destination. Pack
            // retained contiguous spans once instead of uploading holes.
            int used=0;
            for(int first=0;first<shifts.Length;){
                if(shifts[first]<0){first++;continue;}
                int end=first,shift=3*(first-used);
                while(end<shifts.Length&&shifts[end]>=0)shifts[end++]=shift;
                if(shift!=0)CopyBendLeafRange(b,first*3,b,used*3,3*(end-first));
                used+=end-first;
                first=end;
            }
            if(used+moved!=shifts.Length)throw new InvalidDataException("Bend vertex count");
            b.vertexCount=used*3;
            for(int group=0;group<b.groupCount;group++){
                var list=b.groups[group];
                int to=0;
                for(int j=0;j<list.Count;j+=3){
                    int first=list[j],shift=shifts[first/3];
                    if(shift<0){
                        if(group!=0||first%3!=0||list[j+1]!=first+2||list[j+2]!=first+1)
                            throw new InvalidDataException("Bend leaf material or winding");
                        moved--;
                    }else{
                        list[to++]=first-shift;
                        list[to++]=list[j+1]-shift;
                        list[to++]=list[j+2]-shift;
                    }
                }
                if(to!=list.Count)list.RemoveRange(to,list.Count-to);
            }
            if(moved!=0)throw new InvalidDataException("Missing Bend leaf faces");
            if(packet!=bendLeafRuns.Length-1)return;
            for(int i=0;i<bendLeaves.Length;i++){
                var upload=bendLeafUpload[i];
                if(upload.vertexCount!=upload.vertices.Length)
                    throw new InvalidDataException("Incomplete Bend leaf cluster");
                var mesh=UploadSurface(upload,-3);
                loopMeshes.Add(mesh);
                bendLeaves[i].mesh=mesh;
            }
            bendLeafUpload=null;
            bendLeafRuns=null;
        }
        // Seventeen meshes, one kept object each. args: what DrawSkyline still hands to the others it calls.
        Shown18 bendShown;
        void DrawBendLeaves(Vector3 eye,RenderParams args){
            if((strollMask&6)==0)return;
            if(!bendShown)bendShown=Shown18.New("Bend leaves",transform);
            foreach(var band in bendLeaves){
                // A blade spanning x=720 is drawn only over two live cells.
                bool shown=(strollMask&band.mask)==band.mask;
                if(shown){var bounds=band.mesh.bounds;shown=bounds.SqrDistance(eye)<=92*92&&GeometryUtility.TestPlanesAABB(planes,bounds);}
                bendShown.Put(shown?band.mesh:null,walls,Matrix4x4.identity,0,UnityEngine.Rendering.ShadowCastingMode.Off);
            }
        }
    }
}
