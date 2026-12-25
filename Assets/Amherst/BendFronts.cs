using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        readonly Mesh[] bendEnds=new Mesh[2],garageEnds=new Mesh[2];

        // These runs belong exclusively to the six remaining paved drives
        // and seven private paths. The path sides follow their tops in the
        // source packet, in the RGB swatch group. Preserve the contact copy
        // and every other face, including all entrance stairs and thresholds.
        static void TransferBendFronts(int packet,SurfaceBuffers b){
            void Drive(int first,int count)=>TakeStrollRun(b.groups[8],first,count);
            void Walk(int first,int count,int sides){
                TakeStrollRun(b.groups[22],first,count);
                TakeStrollRun(b.groups[0],first+count,sides);
            }
            switch(packet){
                case 1: Drive(3178,165);Walk(4991,67,82);break;
                case 3: Drive(3376,266);Walk(5290,67,42);break;
                case 4: Drive(3555,252);Walk(5455,142,138);break;
                case 5: Drive(3058,194);Walk(4900,69,58);break;
                case 6: Drive(3050,168);Walk(4866,76,52);break;
                case 7: Walk(4544,162,152);break; // SXR1 owns drive 1083
                case 8: Drive(29130,217);Walk(30995,46,52);break;
            }
        }

        // Near ownership follows the ground cell. Far meshes use the
        // published Horizon grid, including changes during asynchronous
        // loads, through the existing StrollPart draw and release paths.
        void LoadBendFronts(){
            var asset=Resources.Load<TextAsset>("BendFronts");
            if(!asset)throw new InvalidDataException("Missing BendFronts");
            try{
                using var r=new BinaryReader(new MemoryStream(asset.bytes));
                if(r.ReadInt32()!=0x32524642||r.ReadInt32()!=14)
                    throw new InvalidDataException("Expected BFR2");
                int seen=0;
                for(int i=0;i<14;i++){
                    int cx=r.ReadInt32(),cz=r.ReadInt32(),hx=r.ReadInt32(),hz=r.ReadInt32(),tag=r.ReadInt32();
                    // Half-cell 9,-15 is reserved for existing Porch and
                    // East property meshes. Only the following slots exist.
                    int bucket=(hx,hz) switch{
                        (8,-15)=>0,(8,-16)=>1,(9,-16)=>2,(10,-15)=>3,(10,-16)=>4,_=>-1
                    };
                    int layer=tag switch{-2=>8,-17=>22,0=>0,_=>-1};
                    if(bucket<0||layer<0||(tag==-2&&bucket==3)||cx!=(hx>>1)||cz!=-8)
                        throw new InvalidDataException("Bend surface owner");
                    int bit=1<<(bucket+(tag==-2?0:tag==-17?5:10));
                    if((seen&bit)!=0)throw new InvalidDataException("Duplicate Bend surface");
                    seen|=bit;
                    var near=StrollMesh(r,tag);
                    int expected=tag switch{
                        -2=>bucket switch{0=>305,1=>569,2=>386,_=>2},
                        -17=>bucket switch{0=>142,1=>169,2=>131,3=>162,_=>25},
                        _=>bucket switch{0=>322,1=>358,2=>284,3=>320,_=>60}
                    };
                    if(near.vertexCount!=3*expected)
                        throw new InvalidDataException("Stale Bend surface geometry");
                    var row=new StrollPart{cell=new Vector2Int(cx,cz),x=hx*72+36,z=hz*72+36,layer=layer};
                    row.close=Make(transform,tag==-2?"Cherry driveway":tag==-17?"Private path":"Path sides",
                        near,fronts[layer]);
                    for(int g=0;g<9;g++)row.far[g]=StrollMesh(r,tag);
                    stroll.Add(row);
                }
                // Five buckets per material, except asphalt in bucket 3.
                if(seen!=0x7ff7)throw new InvalidDataException("Incomplete BFR2 slots");
                // At x=720 only one wall per material faces the lowered
                // ground, and only while the two terrain owners disagree.
                for(int side=0;side<2;side++){
                    bendEnds[side]=StrollMesh(r,-17);
                    if(bendEnds[side].vertexCount!=12)throw new InvalidDataException("Path 2454 ends");
                }
                for(int side=0;side<2;side++){
                    garageEnds[side]=StrollMesh(r,-2);
                    if(garageEnds[side].vertexCount!=6)throw new InvalidDataException("Drive 1090 ends");
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing BendFronts");
            }finally{Resources.UnloadAsset(asset);}
        }
    }
}
