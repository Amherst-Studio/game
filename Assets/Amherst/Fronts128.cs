using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Amherst {
    static class Fronts129 {
        // Only stock behind the pane gets a second swatch. The same colors occur on awnings.
        internal static readonly Color32[] Stock={
            new(119,71,50,255),new(238,216,172,255),new(188,149,95,255),new(169,88,54,255),
            new(53,81,106,255),new(55,102,92,255),new(153,99,46,255),new(145,63,57,255)
        };
        // Walnut, rag paper, flax, clay, slate, juniper, umber and iron oxide.
        internal static readonly Color32[] View137Finish={
            new(91,70,57,255),new(201,191,169,255),new(168,151,124,255),new(145,104,83,255),
            new(73,88,96,255),new(79,99,91,255),new(118,108,88,255),new(113,76,69,255)
        };
    }

    public sealed partial class Neighborhood {
        Texture2D fronts129Base,fronts129Goods;
        Material fronts129Paint;
        float fronts129Level=-1;

        void Fronts129Daylight(){
            if(!fronts129Paint)return;
            float level=.54f*(1-Mathf.Clamp01(NightRig.Lamps));
            if(Mathf.Abs(fronts129Level-level)<.004f)return;
            fronts129Level=level;
            LitGlow.Shown(fronts129Paint,new Color(level,level,level));
        }

        // The shared palette stays untouched on pages without fitted displays.
        void Fronts129Finish(){
            Texture2D Map(Color32[] pixels){
                var map=new Texture2D(256,128,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                map.SetPixels32(pixels);map.Apply(false,true);
                return map;
            }
            var pixels=new Color32[256*128];
            int count=fabric.palette.Length;
            int colors=Fronts129.Stock.Length;
            for(int i=0;i<colors*4;i++){
                Color tint=Fronts129.View137Finish[i%colors];
                pixels[count+i]=(tint.linear*(.045f+.145f*(i/colors))).gamma;
            }
            fronts129Goods=Map(pixels);
            for(int i=0;i<4;i++)Array.Copy(Fronts129.View137Finish,0,pixels,count+i*colors,colors);
            Array.Copy(fabric.palette,pixels,count);
            fronts129Base=Map(pixels);
            fronts129Paint=Valley.NewMaterial("FabricGlow");
            fronts129Paint.name="Fronts129 display paint";
            fronts129Paint.SetTexture("_BaseMap",fronts129Base);
            fronts129Paint.SetTexture("_EmissionMap",fronts129Goods);
            fronts129Paint.SetColor("_BaseColor",Color.white);
            fronts129Paint.SetFloat("_Smoothness",FabricSmooth("paint"));
            fronts129Level=-1;
            Fronts129Daylight();
            int slot=Shops12Book.First+Shops12Book.Fronts129Paint;
            fabricMats[slot]=fabricDayMats[slot]=fronts129Paint;
        }

        // Created in the budgeted paint pass. Both page distances share this pane.
        void Fronts128Glazing(int slot){
            if(fabricMats[slot]||fabric.slots[slot]!=Shops12Book.Fronts128Slot)return;
            Fronts129Finish();
            var pane=Valley.NewMaterial("LitTransparent");
            pane.name="Fronts128 display glass";
            pane.SetColor("_BaseColor",new Color(.28f,.39f,.43f,.045f));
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
            bool pottery=false;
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
                        Fronts128Append(r,faces,origin,normal,built,vertices,paint,glass,width,height,i);
                        if((key-new Vector2(117.24f,1601.51f)).sqrMagnitude<.001f)View133Base(built,origin,pane.t,width,i,vertices,paint);
                        if((key-new Vector2(-337.63f,1025.66f)).sqrMagnitude<.001f)pottery=true;
                        pane.fronts128Fitted=true;
                        break;
                    }
                }
                r.BaseStream.Position=next;
            }
            if(pottery)Fronts129Block(built,building);
        }

        // Both block paints peak above .8 red after the wall texture gain. Keep the UVs and finish.
        void Fronts129Block(FabricBuilt built,int building){
            int buff=Shops12Colour(new Color32(143,128,98,255)),ochre=Shops12Colour(new Color32(130,111,72,255));
            var verts=built.vertices;
            foreach(var run in shops12Runs){
                if(run.building!=building||set.slots[built.slots[run.sub]]!=(built.near?"block":"paint"))continue;
                for(int i=run.from;i<run.from+run.count;i++){
                    int at=(int)built.indices[i];
                    var v=verts[at];
                    var c=set.palette[FabricVertex.Colour(v.at)];
                    int tone=c.r==211&&c.g==193&&c.b==141?buff:c.r==216&&c.g==189&&c.b==112?ochre:-1;
                    if(tone<0)continue;
                    v.at=new Vector2(((tone&255)+.5f)/256f,((tone>>8)+.5f)/128f);
                    verts[at]=v;
                }
            }
        }

        // The foundation follows the slope. Carry the skirt below the lowest exposed course.
        void View133Base(FabricBuilt built,Vector3 sill,Vector2 along,float width,int bay,List<FabricVertex> vertices,List<uint> paint){
            var right=new Vector3(along.x,0,along.y);
            var front=new Vector3(along.y,0,-along.x);
            int rail=Shops12Colour(new Color32(51,89,81,255)),field=Shops12Colour(new Color32(33,62,58,255));
            int stone=Shops12Colour(new Color32(150,139,120,255));
            float span=width+.15f;
            void Board(float x,float y,float depth,float w,float h,float thick,int color){
                Shops12AddBox(vertices,paint,built.vertexCount,built.cell,sill+right*x+Vector3.up*y+front*depth,
                    along,new Vector3(w,h,thick)*.5f,color);
            }
            Board(0,-.96f,.065f,span,1.84f,.17f,field);
            Board(0,-.050f,.128f,span,.10f,.24f,stone);
            Board(0,-.151f,.171f,span,.102f,.048f,rail);
            Board(0,-.846f,.171f,span,.128f,.048f,rail);
            Board(0,-.93f,.182f,span,.04f,.078f,stone);
            int panels=Mathf.RoundToInt(width/.90f);
            // A replaceable kick below each panel. The return at the end loses paint first.
            int boot=Shops12Colour(new Color32(47,71,63,255)),rub=Shops12Colour(new Color32(105,104,83,255));
            float pitch=(span-.1f)/panels;
            Board(0,-1.267f,.166f,span,.095f,.049f,rail);
            for(int j=0;j<=panels;j++){
                float x=(span-.10f)*(j/(float)panels-.5f);
                Board(x,-.492f,.171f,.10f,.58f,.048f,rail);
                if(j==panels)break;
                float wear=Valley.Hash01(bay,j,133);
                Board(x+pitch*.5f,-1.086f,.158f,pitch-.012f,.25f,.03f,wear<.42f?field:boot);
                float length=.042f+.162f*wear;
                float end=j==0?x+.012f+length*.5f:x+pitch-.012f-length*.5f;
                Board(end,-1.226f,.191f,length,.013f,.008f,rub);
            }
#if AMHERST_TESTS
            built.view133Kicks+=panels;
#endif
        }

        // Cut the sky and two ridges from one sheet so the ink can't flicker at a distance.
        // Five connected panels keep the old print budget of thirty triangles.
        void View137Print(int seed,Vector3 corner,Vector3 across,Vector3 up,Vector3 normal,
            int first,List<FabricVertex> vertices,List<uint> paint){
            var n=normal*127;
            int colors=Fronts129.Stock.Length;
            int sky=seed%3==0?2:1,far=seed%2==0?6:5,near=seed%3==1?0:4;
            float peak=.15f+.7f*Valley.Hash01(seed,17);
            float horizon=.33f+.31f*Valley.Hash01(seed,18);
            void Point(float x,float y,int tone){
                int exposure=tone==sky?2:tone==far?1:0;
                vertices.Add(FabricVertex.Make(corner+across*x+up*y,(sbyte)Mathf.RoundToInt(n.x),
                    (sbyte)Mathf.RoundToInt(n.y),(sbyte)Mathf.RoundToInt(n.z),
                    set.palette.Length+exposure*colors+tone,Vector2.zero));
            }
            for(int band=0;band<3;band++){
                int tone=band==0?near:band==1?far:sky;
                for(int i=0;i<=5;i++){
                    float x=i*.2f;
                    float ridge=horizon+.19f-.38f*Mathf.Abs(x-peak)+.055f*Valley.Hash01(seed,i);
                    float bank=Mathf.Min(ridge-.04f,.07f+horizon*.32f+.13f*Mathf.Abs(x-1+peak)+.035f*Valley.Hash01(seed,i+7));
                    uint k=(uint)(first+vertices.Count);
                    Point(x,band==0?0:band==1?bank:ridge,tone);
                    Point(x,band==0?bank:band==1?ridge:1,tone);
                    if(i==0)continue;
                    paint.Add(k-2);paint.Add(k-1);paint.Add(k);
                    paint.Add(k);paint.Add(k-1);paint.Add(k+1);
                }
            }
        }

        // F128 stores flat faces in millimeters from the sill. Black marks clear glass.
        void Fronts128Append(BinaryReader r,int faces,Vector3 origin,Vector3 normal,FabricBuilt built,
            List<FabricVertex> vertices,List<uint> paint,List<uint> glass,float width,float height,int pane){
            int first=built.vertexCount,print=-4,edition=0;
            int frame=-10,pot=-21;
            float center=0,baseY=0,depth=0,turn=0,lean=0,scale=1,waist=1;
            Vector3 Fit(Vector3 v,bool framed){
                if(framed){
                    v.z+=depth+(v.x-center)*turn-(v.y-baseY)*lean;
                }else{
                    float radius=v.y==baseY?1:waist;
                    v.x=center+(v.x-center)*radius;
                    v.z=125+depth+(v.z-125)*radius;
                    v.y=baseY+(v.y-baseY)*scale;
                }
                return v;
            }
            Vector3 right=Vector3.Cross(normal,Vector3.up);
            Vector3 Point()=>new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16());
            float edge=width*500-71;
            // Leave the high cabinet below the awning displays in the shade.
            float shelf=height>3?780:128;
            bool Stock(Vector3 v)=>Mathf.Abs(v.x)<=edge&&v.y>=shelf&&v.z>0&&v.z<253;
            Vector3 World(Vector3 v)=>right*v.x+Vector3.up*v.y+normal*v.z;
            for(int f=0;f<faces;f++){
                int count=r.ReadByte();
                var rgb=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                bool clear=(rgb.r|rgb.g|rgb.b)==0;
                // The two mortar beds start the final brick courses. Replace the whole surround.
                if(rgb.r==140&&rgb.g==119&&rgb.b==101){
                    int stone=Shops12Colour(new Color32(147,134,117,255));
                    var along=new Vector2(right.x,right.z);
                    for(int side=-1;side<=1;side+=2){
                        var at=origin+right*(side*(width*.5f+.237f))+Vector3.up*(height*.5f-.007f);
                        Shops12AddBox(vertices,paint,first,default,at+normal*.035f,along,new Vector3(.161f,height*.5f+.017f,.083f),stone);
                        Shops12AddBox(vertices,paint,first,default,at+normal*.131f,along,new Vector3(.115f,height*.5f+.017f,.013f),stone);
                    }
                    break;
                }
                int color=clear?0:Shops12Colour(rgb);
                var indices=clear?glass:paint;
                var a=Point();var b=Point();var c=Point();var d=count==4?Point():c;
                // Move the frame, mat and caption together. Keep the foot on the shelf.
                if(count==4&&a.z==157&&b.z==157&&Mathf.Abs(b.x-a.x-272)<=1&&d.y-a.y==388){
                    frame=f;
                    center=(a.x+b.x)*.5f;baseY=a.y;
                    turn=-.00025f*center;
                    depth=8+34*Valley.Hash01(pane,f);
                    lean=.04f+.055f*Valley.Hash01(f,pane);
                }
                // Each pot has seven sections with three faces apiece.
                if(count==4&&a.z==125&&b.z==125&&c.z>125&&b.x>a.x+5&&b.y>a.y+60){
                    pot=f;
                    center=a.x-(d.z-a.z)/Mathf.Sin(2*Mathf.PI/7);baseY=a.y;
                    depth=-14+33*Valley.Hash01(pane,f);
                    scale=.79f+.21f*Valley.Hash01(f,pane);
                    waist=.78f+.22f*Valley.Hash01(pane,f+1);
                }
                bool framed=f-frame<9,ceramic=f-pot<21;
                if(f==print+2&&a.z==165||f==print+3&&a.z==168)continue;
                if(framed||ceramic){
                    a=Fit(a,framed);b=Fit(b,framed);c=Fit(c,framed);d=Fit(d,framed);
                }
                if(f==frame+5){
                    print=f;
                    View137Print(pane*17+edition++,origin+World(a)*.001f,World(b-a)*.001f,World(d-a)*.001f,
                        World(Vector3.Cross(b-a,c-a).normalized),first,vertices,paint);
#if AMHERST_TESTS
                    built.view132Prints++;
#endif
                    continue;
                }
                // The outward axis reverses the model's winding.
                var local=Vector3.Cross(b-a,c-a).normalized;
                if(!clear&&Stock(a)&&Stock(b)&&Stock(c)&&Stock(d)){
                    int swatch=Array.IndexOf(Fronts129.Stock,rgb);
                    if(swatch>=0){
                        // Keep one palette address per face so UVs never cross unrelated inks.
                        var mid=(a+b+c+d)*.25f;
                        float light=.69f*local.z+.42f*local.y-.29f*local.x+.002f*(mid.z-150);
                        if(framed||ceramic)light+=.28f*Mathf.Clamp01((mid.y-baseY)/230)-.23f;
                        int step=Mathf.RoundToInt(3*Mathf.Clamp01(light));
                        color=set.palette.Length+swatch+step*Fronts129.Stock.Length;
                    }
                }
                uint start=(uint)(first+vertices.Count);
                void Add(Vector3 v){
                    var facing=local;
                    if(ceramic){
                        var radial=new Vector3(v.x-center,0,v.z-125-depth).normalized;
                        facing=(radial*Mathf.Sqrt(local.x*local.x+local.z*local.z)+Vector3.up*local.y).normalized;
                    }
                    var n=World(facing)*127;
                    vertices.Add(FabricVertex.Make(origin+World(v)*.001f,(sbyte)Mathf.RoundToInt(n.x),
                        (sbyte)Mathf.RoundToInt(n.y),(sbyte)Mathf.RoundToInt(n.z),color,Vector2.zero));
                }
                Add(a);Add(b);Add(c);
                indices.Add(start);indices.Add(start+2);indices.Add(start+1);
                if(count==4){
                    Add(d);
                    indices.Add(start);indices.Add(start+3);indices.Add(start+2);
                }
            }
        }
    }
}
