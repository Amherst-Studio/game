using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // Created in the budgeted paint pass. Both page distances share this pane.
        void Fronts128Glazing(int slot){
            if(fabricMats[slot]||fabric.slots[slot]!=Shops12Book.Fronts128Slot)return;
            var pane=Valley.NewMaterial("LitTransparent");
            pane.name="Fronts128 display glass";
            pane.SetColor("_BaseColor",new Color(.28f,.39f,.43f,.095f));
            pane.SetFloat("_Smoothness",.91f);
            pane.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);
            fabricMats[slot]=fabricDayMats[slot]=pane;
        }
    }

    sealed partial class FabricReader {
        byte[] fronts128Data;

        // Only the surveyed Fabric cells have displays. Never infer a shop from a wall.
        void Fronts128Fit(FabricBuilt built,int building,Shops12Building shop,List<Shops12Pane> panes,
            Vector3 shift,List<FabricVertex> vertices,List<uint> paint,List<uint> glass){
            var cell=built.cell;
            if(!(cell.y==7&&(cell.x==-3||cell.x==-2)||cell.x==0&&cell.y==11))return;
            if(Skip68(set.buildings[set.cells[cell].first+building]))return;
            fronts128Data??=File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(set.path),"Fronts128.bin"));
            using var r=new BinaryReader(new MemoryStream(fronts128Data,false));
            if(r.ReadUInt32()!=0x38323146)throw new InvalidDataException("Fronts128 header");
            int count=r.ReadUInt16();
            for(int i=0;i<count;i++){
                var key=new Vector2(r.ReadSingle(),r.ReadSingle());
                var mid=new Vector2(r.ReadSingle()-shop.origin.x,r.ReadSingle()+shop.origin.y);
                var outward=new Vector2(r.ReadSingle(),r.ReadSingle());
                float baseY=r.ReadSingle(),width=r.ReadSingle(),height=r.ReadSingle();
                int faces=r.ReadUInt16(),bytes=r.ReadInt32();
                long next=r.BaseStream.Position+bytes;
                if((key-shop.key).sqrMagnitude<.001f){
                    foreach(var pane in panes){
                        // Doors, inward faces and different revisions of this opening stay clear.
                        if(pane.fronts128Fitted||pane.tris!=2||Vector2.Dot(pane.n,outward)<.999f||
                            Mathf.Abs(pane.low-baseY)>.012f||Mathf.Abs(pane.high-pane.low-height)>.015f||
                            Mathf.Abs(pane.b-pane.a-width)>.015f)continue;
                        var center=pane.t*((pane.a+pane.b)*.5f)+pane.n*pane.o;
                        if((center-mid).sqrMagnitude>.0009f)continue;
                        var origin=new Vector3(center.x,pane.low,center.y)-shift;
                        var normal=new Vector3(pane.n.x,0,pane.n.y);
                        Fronts128Append(r,faces,origin,normal,built.vertexCount,vertices,paint,glass);
                        pane.fronts128Fitted=true;
                        break;
                    }
                }
                r.BaseStream.Position=next;
            }
        }

        // F128 stores flat faces in millimeters from the sill. Black marks clear glass.
        void Fronts128Append(BinaryReader r,int faces,Vector3 origin,Vector3 normal,int first,
            List<FabricVertex> vertices,List<uint> paint,List<uint> glass){
            Vector3 right=Vector3.Cross(normal,Vector3.up);
            Vector3 Point()=>right*r.ReadInt16()+Vector3.up*r.ReadInt16()+normal*r.ReadInt16();
            for(int f=0;f<faces;f++){
                int count=r.ReadByte();
                var rgb=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                bool clear=(rgb.r|rgb.g|rgb.b)==0;
                int color=clear?0:Shops12Colour(rgb);
                var indices=clear?glass:paint;
                var a=Point();var b=Point();var c=Point();
                // The outward axis reverses the model's winding.
                var n=Vector3.Cross(c-a,b-a).normalized*127;
                uint start=(uint)(first+vertices.Count);
                void Add(Vector3 v){
                    vertices.Add(FabricVertex.Make(origin+v*.001f,(sbyte)Mathf.RoundToInt(n.x),
                        (sbyte)Mathf.RoundToInt(n.y),(sbyte)Mathf.RoundToInt(n.z),color,Vector2.zero));
                }
                Add(a);Add(b);Add(c);
                indices.Add(start);indices.Add(start+2);indices.Add(start+1);
                if(count==4){
                    Add(Point());
                    indices.Add(start);indices.Add(start+3);indices.Add(start+2);
                }
            }
        }
    }
}