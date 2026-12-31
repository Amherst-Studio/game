using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The occupied shell can be a whole car, a set of moving doors or a dented mesh.
        internal sealed class Seat124View {
            internal Transform shell;
            internal Material glass;
        }
        // The map and its colliders continue to own every parked transform.
        // All moving and parked cars use the same immutable body and wheel set.
        sealed partial class StreetFleet {
            const int Shapes=Cars18.Count,Levels=3;
            sealed class Parts {
                public Mesh shell,windows,tire;
                public bool sheet;                    // sheet: wheels and trim are on the texture sheet
                public Material alloy;                       // wheels of a car with its own palette (Rally21Cars.cs)
                public readonly List<Car10Pose>[] trim={new List<Car10Pose>(),new List<Car10Pose>(),new List<Car10Pose>()};    // standing, rolling, braking
                public readonly List<Car10Pose> burnt=new List<Car10Pose>();
                public readonly List<Car10Pose> panes=new List<Car10Pose>();
                public readonly List<Car10Pose> tires=new List<Car10Pose>(),blur129Parked=new List<Car10Pose>();
                public readonly Dictionary<int,List<Car10Pose>> paint=new Dictionary<int,List<Car10Pose>>(16);
                internal bool blur129Loose;
                public void Clear(){
                    blur129Loose=false;
                    blur129Parked.Clear();burnt.Clear();panes.Clear();tires.Clear();foreach(var items in trim)items.Clear();
                    foreach(var items in paint.Values)items.Clear();
                }
            }
            struct Size {
                public float width,length,radius,track,front,back;
            }
            readonly Size[] sizes=new Size[Shapes];
            // The second half holds cars beyond shadow range at every detail level.
            readonly Parts[] parts=new Parts[Levels*Shapes*2];
            // Moving car detail distances in meters.
            const float MovingNear=24,MovingMiddle=68;
            readonly List<Matrix4x4> contact=new List<Matrix4x4>();
            // Keep individual renderers for friends, damaged cars and moving doors.
            Transform home18;
            Transform Home18=>home18?home18:home18=new GameObject("Street cars").transform;
            internal sealed class Dented18 {
                public Mesh shell,deform124Pane;
                public int finish=-1,state=-1;
                public bool wanted,deform124Dark;
                public MeshRenderer view,deform124Window;
            }
            readonly List<(Mesh shell,Mesh pane,int finish,int state,Matrix4x4 pose,bool dark,bool open126,Seat124View driver,int model133,Vector4 film133)> dented=new(8);
            readonly List<Dented18> dents18=new List<Dented18>(8);
            public Mesh Crash8Shell(int type)=>parts[Cars18.Have21(type%Shapes)*Levels].shell;
            public Mesh Deform124Glass(int type)=>parts[Cars18.Have21(type%Shapes)*Levels].windows;
            readonly List<Material> deform124Wear=new List<Material>(2);
            readonly MaterialPropertyBlock[,] deform124Bulbs=new MaterialPropertyBlock[2,2];
            readonly List<Object> owned=new List<Object>();
            readonly Material[] colors;
            readonly Material glass,shade;
            Material wreck31Char;
            // Lamps, grilles, wheels and cabins of the ready-made cars: standing, rolling, braking.
            readonly Material[] trims=new Material[3];
            public Material Trim18(int state)=>trims[state];
            public bool Sheet18(int id)=>parts[Cars18.Have21(id%Shapes)*Levels].sheet;
            float shadeContact18=1;
            public Material WindowMaterial=>glass;
            public Material ShadeMaterial=>shade;
            readonly Texture2D lamps,stopped;
            readonly Mesh ground;
            readonly int[] own18=new int[Shapes];readonly int friends18;
            readonly int garageStart78;
            int Finish18(int body,int color)=>Homecoming.FleetFinish78(color,out int shade78)?GarageFinish124(body,shade78):own18[body]>=0?own18[body]+(own18n[body]>1?Mathf.Abs(color)%own18n[body]:0):color<0?stock+(-1-color)%Mathf.Max(1,friends18):color%stock;
            readonly int liveries,stock;         // stock: the town's own paints; those of the phone's friends come after
            readonly Matrix4x4[] matrices=new Matrix4x4[511];
            readonly Car10Pose[] poses=new Car10Pose[200];
            public int near,middle,far,rolling,lit;
            T Keep<T>(T asset) where T:Object {owned.Add(asset);return asset;}
            Texture2D Table(Color32[] cells,bool linear){
                var tex=Keep(new Texture2D(cells.Length,1,TextureFormat.RGBA32,false,linear){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp});
                tex.SetPixels32(cells);tex.Apply(false,true);return tex;
            }
            // A palette with the shade of Cars18.Shades18: colour gets darker, a mask loses its green (occlusion), a coat its red.
            enum Rows18 { Colour,Mask,Coat }
            Texture2D Shaded18(Color32[] cells,Rows18 kind){
                const int rows=Cars18.Shades18;
                var all=new Color32[cells.Length*rows];
                for(int r=0,at=0;r<rows;r++){
                    float sky=(r+.5f)/rows,tone=Mathf.LinearToGammaSpace(Cars18.Tone18(sky)),gloss=Cars18.Gloss18(sky);
                    for(int i=0;i<cells.Length;i++,at++){
                        var c=cells[i];
                        if(kind==Rows18.Colour){c.r=(byte)(c.r*tone);c.g=(byte)(c.g*tone);c.b=(byte)(c.b*tone);}
                        else if(kind==Rows18.Mask)c.g=(byte)(c.g*sky);
                        else c.r=(byte)(c.r*gloss);
                        all[at]=c;
                    }
                }
                // Corners lie on the middle of their cell, so that smooth steps between the rows never mix two cells.
                var tex=Keep(new Texture2D(cells.Length,rows,TextureFormat.RGBA32,false,kind!=Rows18.Colour){
                    filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp});
                tex.SetPixels32(all);tex.Apply(false,true);return tex;
            }
            readonly Dictionary<int,Texture2D> flakes18=new Dictionary<int,Texture2D>();
            Texture2D Metal18(int flake){
                if(flakes18.TryGetValue(flake,out var made))return made;
                var mask=(Color32[])mask18.Clone();Cars18.Flake18(mask,flake);
                return flakes18[flake]=Shaded18(mask,Rows18.Mask);
            }
            public StreetFleet(){
                using(var input=Cars18.Open(out var head)){
                    int entries=head.cells;stock=head.paints.Length/3;
                    // After the town's own paints one for each friend in the phone (Phone14Friends.cs), then the
                    // liveries of the bodies that have one of their own: taxi and police.
                    friends18=Friends14.All.Count;
                    int rally21=Cars18.Rally21Head==null?0:Cars18.Rally21Head.own.Length+Homecoming.PaintCount78;
                    garageStart78=stock+friends18+head.own.Length;
                    liveries=garageStart78+Homecoming.PaintCount78+rally21;
                    for(int i=0;i<Shapes;i++)own18[i]=-1;
                    for(int i=0;i<head.own.Length;i++)own18[head.own[i].body]=stock+friends18+i;
                    var baseColors=new Color32[entries];var mask=new Color32[entries];
                    var lights=new Color32[entries];var brakes=new Color32[entries];
                    Color32 Cell(int[] from,int i)=>new Color32((byte)from[i*3],(byte)from[i*3+1],(byte)from[i*3+2],255);
                    for(int i=0;i<entries;i++){
                        baseColors[i]=Cell(head.color,i);
                        mask[i]=new Color32((byte)head.surface[i*3],(byte)head.surface[i*3+1],0,(byte)head.surface[i*3+2]);
                    }
                    // The first three cells are paint (Cars18.Coat): colour without metal under a clear coat, as Unity's Complex Lit
                    // has it. Coat map: red is how much coat, green its smoothness.
                    var coat=new Color32[entries];
                    for(int i=0;i<3;i++)coat[i]=new Color32(255,240,0,255);
                    mask18=mask;cells18=baseColors;coat18=Shaded18(coat,Rows18.Coat);
                    // Last three cells: brake lamps, headlamps, tail lamps.
                    lights[entries-3]=new Color32(6,0,0,255);brakes[entries-3]=new Color32(255,3,1,255);
                    lights[entries-2]=brakes[entries-2]=new Color32(168,160,146,255);
                    lights[entries-1]=new Color32(19,0,0,255);brakes[entries-1]=new Color32(60,1,0,255);
                    lamps=Table(lights,true);stopped=Table(brakes,true);
                    var template=Resources.Load<Material>("AutoFinish");var painted=Resources.Load<Material>("FleetPaint");
                    colors=new Material[liveries*3];
                    for(int j=0;j<liveries-rally21;j++){
                        int mine=j-stock-friends18;
                        Cars18.Coat(baseColors,j>=garageStart78?Homecoming.GarageColor78(j-garageStart78):mine>=0?Cell(head.own[mine].paint,0):j<stock?Cell(head.paints,j):Friends14.Paint(j-stock),
                            mine>=0&&j<garageStart78?Cell(head.own[mine].second,0):(Color32?)null);
                        var palette=Shaded18(baseColors,Rows18.Colour);
                        var finish=Metal18(head.flake!=null&&j<head.flake.Length&&j<stock?head.flake[j]:0);
                        for(int k=0;k<3;k++){
                            var paint=colors[k*liveries+j]=Keep(Paint133.Surface(new Material(painted),0));
                            paint.SetTexture("_BaseMap",palette);
                            paint.SetTexture("_ClearCoatMap",coat18);paint.SetTexture("_MetallicGlossMap",finish);paint.SetTexture("_OcclusionMap",finish);
                            paint.SetTexture("_EmissionMap",k==2?stopped:lamps);
                            LitGlow.Set(paint,k==0?Color.black:Color.white*6200);
                        }
                    }
                    Paint21(template,liveries-rally21);
                    var page=Cars18.Sheet();
                    foreach(var tex in page)Keep(tex);
                    for(int k=0;k<3;k++){
                        var trim=trims[k]=Keep(Paint133.Surface(new Material(template),1));
                        trim.SetTexture("_BaseMap",page[0]);
                        trim.SetTexture("_MetallicGlossMap",page[1]);trim.SetTexture("_OcclusionMap",page[1]);
                        trim.SetTexture("_EmissionMap",page[k==2?3:2]);
                        LitGlow.Set(trim,k==0?Color.black:Color.white*6200);
                    }
                    for(int i=0;i<Cars18.Town;i++)
                        for(int k=0;k<Levels;k++)ImportStreet124(input,i,k);
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Fleet length");
                    Load21();
                }
                Car10Motion();
                glass=Keep(Paint133.Surface(TownPane.Clear(),0,true));glass.SetColor("_BaseColor",Color.white);glass.SetTexture("_BaseMap",Keep(Cars18.Tint18()));
                shade=Keep(new Material(Resources.Load<Material>("TireShade")){enableInstancing=true});
                const float w=1.49f,l=1.19f;
                // All contacts, including the school buses, use signed local UVs.
                const int side=128;
                var contactMask=Keep(new Texture2D(side,side,TextureFormat.RGBA32,true,true){
                    wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear});
                var pixels=new Color32[side*side];
                for(int i=0;i<pixels.Length;i++){
                    float x=w*Mathf.Abs(2*((i%side+.5f)/side)-1),y=l*Mathf.Abs(2*((i/side+.5f)/side)-1);
                    float body=new Vector2(Mathf.Max(x-.51f,0)*1.1f,Mathf.Max(y-.69f,0)*2.1f).magnitude;
                    float wheel=new Vector2(x-.849f,(y-.595f)*1.61f).magnitude;
                    float alpha=.48f*Mathf.SmoothStep(1,0,(body-.11f)/.78f)+.42f*Mathf.SmoothStep(1,0,(wheel-.052f)/.192f);
                    pixels[i]=new Color(0,0,0,alpha);
                }
                contactMask.SetPixels32(pixels);contactMask.Apply(true,true);
                shade.SetTexture("_BaseMap",contactMask);
                shade.SetTextureScale("_BaseMap",new Vector2(.5f/w,.5f/l));
                shade.SetTextureOffset("_BaseMap",new Vector2(.5f,.5f));
                ground=Keep(new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Contact",vertices=new[]{new Vector3(-w,0,-l),new Vector3(-w,0,l),
                    new Vector3(w,0,l),new Vector3(w,0,-l)},
                    uv=new[]{new Vector2(-w,-l),new Vector2(-w,l),new Vector2(w,l),new Vector2(w,-l)},triangles=new[]{0,1,2,2,3,0}});
                ground.UploadMeshData(true);
            }
            void ImportStreet124(BinaryReader input,int i,int k){
                var car=Cars18.Body(i);
                if(k==0)sizes[i]=new Size{width=car.width,length=car.length,radius=car.radius,track=car.track,front=-car.front,back=-car.back};
                var label="Amherst "+car.name+" / "+k;
                // The near shell stays readable: a struck car is dented on a copy, a door is cut out of it.
                var made=parts[i*Levels+k]=new Parts{shell=Keep(Cars18.Import(input,label,k==0,k==0?car:null)),sheet=car.sheet,
                  windows=Keep(Cars18.Import(input,label+" glazing",k==0)),tire=Keep(Cars18.Import(input,label+" wheel",false,paint133Rotor:k==0?car.radius:0))};
                parts[Shapes*Levels+i*Levels+k]=new Parts{shell=made.shell,windows=made.windows,tire=made.tire,sheet=made.sheet};
            }
            // Finish one level per frame before the cabin fitter reads the near shells.
            internal IEnumerable<bool> Cars124(){
                using(var input=Cars18.Open124(false)){
                    for(int i=Cars18.Juniper124;i<Shapes;i++)for(int k=0;k<Levels;k++){
                        ImportStreet124(input,i,k);
                        yield return true;
                    }
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Street fleet length");
                }
                if(!Valley.Headless){
                    foreach(var step in Paint133Prepare())yield return step;
                    cars128Kit=new Cars128Kit(Home18,owned);
                    yield return true;
                    cars128Kit.Prepare();
                    yield return true;
                    foreach(var step in cars128Kit.Blur129Prepare(owned))yield return step;
                }
                Tailor64(Resources.Load<Material>("AutoFinish"));
            }
            // A finish of its own colour, for the cars of a race.
            readonly Color32[] cells18,mask18;readonly Texture2D coat18;
            public Material Coat18(Color32 paint,bool braking){
                var cells=(Color32[])cells18.Clone();Cars18.Coat(cells,paint,null);
                var made=Keep(Paint133.Surface(new Material(Resources.Load<Material>("FleetPaint")),0));
                var finish=Metal18(0);
                made.SetTexture("_BaseMap",Shaded18(cells,Rows18.Colour));
                made.SetTexture("_ClearCoatMap",coat18);made.SetTexture("_MetallicGlossMap",finish);made.SetTexture("_OcclusionMap",finish);
                made.SetTexture("_EmissionMap",braking?stopped:lamps);LitGlow.Set(made,Color.white*6200);
                return made;
            }
            public Material[] Paints=>colors;
            public void Sizes(float[] length,float[] width){
                // The file stores half extents; callers want whole body sizes.
                for(int i=0;i<Shapes&&i<length.Length&&i<width.Length;i++){length[i]=sizes[i].length*2;width[i]=sizes[i].width*2;}
            }
            // Only moving shells that passed fleet culling can carry a seated driver.
            readonly Vector3[] gloss152Bodies=new Vector3[256];
            int gloss152Count;
            public void Reset(Vector3 eye){
                gloss152Count=0;
                Paint133Begin();
                cars128BayCount=0;
                cars128Kit?.Begin(eye);
                Homecoming.Game?.BeginBodies78();
                near=middle=far=rolling=lit=0;contact.Clear();dented.Clear();opened18.Clear();
                requested38=Player18.preparing38=false;
                foreach(var m in pieces18)m.wanted=false;
                Car10Turn();
                foreach(var part in parts)part.Clear();
            }
            public void Add(int id,Matrix4x4 pose,int color,bool moving,bool braking,float travel,Vector3 eye,Plane[] planes,Mesh dent=null,byte flat=0,float lift=0,float? rack79=null,int cars128Id=0,bool cars128Bay=false,Seat124View seat124=null,bool loose129=false){
                Vector3 pos=pose.GetColumn(3);
                float d=(pos-eye).sqrMagnitude;
                id=Cars18.Have21(id);
                if(d<45*45)Homecoming.Game?.Deform129Near(id,d);
                // A friend's car stays active behind the camera just like the driver. Unity culls its renderers.
                if(d>520*520)return;
                if(seat124==null&&!GeometryUtility.TestPlanesAABB(planes,new Bounds(pos+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f)))){
                    // Keep the driver's trail when looking away from the car.
                    if(moving&&cars128Id!=0&&Homecoming.Game&&!Homecoming.Game.Coop16Runs)
                        Homecoming.Game.Paint133Film(cars128Id,Cars128Kit.Style(cars128Id),pos,true,Paint133.Cowl[id]);
                    return;
                }
#if AMHERST_TESTS
                Hitch36.Current?.Vehicle(id);
#endif
                float adjust=Mathf.Repeat(color*3.73f,8);
                float close=(moving?MovingNear:34)+adjust,middling=(moving?MovingMiddle:89)+adjust;
                int lod=d<close*close?0:d<middling*middling?1:2;
                if(car10Level>=0)lod=car10Level;
                float reach=moving?gfx15CarShade:Mathf.Max(97,gfx15CarShade*1.3f);
                bool far2cast=d>reach*reach;
                if(lod==0)near++;else if(lod==1)middle++;else far++;
                if(moving)rolling++;
                if(braking)lit++;
                int state=moving?braking?2:1:0,finish=Finish18(id,color)+state*liveries;
                var q=parts[id*Levels+lod+(far2cast?Shapes*Levels:0)];
                if(!q.paint.TryGetValue(finish,out var group))q.paint[finish]=group=new List<Car10Pose>();
                Motion18 now=default;
                int slot129=-1;
                // A parked car knocked loose keeps its paint and the rigid pose from physics.
                bool rolling129=moving||loose129;
                q.blur129Loose|=loose129;
                int old129=rolling129?Car10Previous(id,cars128Id,lod,pose,ref now,rack79,out slot129,loose129):-1;
                var body=now.Body(in pose);
                if(lift!=0)body=Matrix4x4.Translate(Vector3.up*lift)*body;
                if(moving&&gloss152Count<gloss152Bodies.Length)gloss152Bodies[gloss152Count++]=body.GetPosition();
                if(slot129>=0){car10Now[slot129].body=body;car10Now[slot129].blur129Travel=travel;}
                var at=new Car10Pose{objectToWorld=body,prevObjectToWorld=old129<0?body:car10Was[old129].body};
                var damage=Homecoming.Game?.Wreck31Finish(pos);
                Mesh pane=null;
                int broken=0;
                if(damage!=null){
                    var shell=Homecoming.Game.Deform124Fleet(pos,id,out pane,out broken);
                    if(shell)dent=shell;
                }
                var bend128=dent?Homecoming.Game?.Cars128Shell(pos,dent,ref damage):null;
                if(damage!=null)flat|=(byte)damage.Flats;
                bool burnt=damage?.exploded==true;
                var open52=lod==0?OpenAt52(pos):null;
                bool pieces=open52!=null&&!burnt;
                // A dented car is cut while somebody walks up to it, not when the door already swings. Shut, it is drawn
                // whole: its dents may still change.
                if(pieces&&dent!=null&&open52.Wide<=0){pieces=false;Prepare38(id,dent,pane)?.root.gameObject.SetActive(false);}
                if(cars128Id==0)cars128Id=Homecoming.Cars128Park(new Vector2(pos.x,-pos.z));
                uint style128=Cars128Kit.Style(cars128Id);
                var film133=at.paint133Film=Homecoming.Game.Paint133Film(cars128Id,style128,pos,moving,Paint133.Cowl[id]);
                int fabric128=(int)((style128>>12)%3);
                float show128=burnt||cars128Kit==null?0:Mathf.Clamp01((48-Mathf.Sqrt(d))*.1f);
                int rare78=Homecoming.RareModel78(id,color);
                if(rare78>=0&&Homecoming.Game!=null){
                    var hubs129=Homecoming.Game.StreetModel78(rare78,body,now,travel,damage?.exploded==true,cars128Id,film133,out var rare);
                    if(seat124!=null)seat124.shell=rare;
                    if(show128>0)Homecoming.Game.Blur129Sport(cars128Kit,body,rare78,style128,show128,null,hubs129);
                    contact.Add(body*Matrix4x4.Scale(new Vector3(1.1f,1,2.3f)));
                    return;
                }
                // The extra upholstery is a rigid insert. Keep its outside edges behind both doors.
                var dent152Cabin=Matrix4x4.identity;
                if(bend128!=null){
                    var steel=bend128.steel;
                    float left=Mathf.Min(.31f,steel.bend.left*1.42f),right=Mathf.Min(.31f,steel.bend.right*1.42f);
                    dent152Cabin.m00=1-(left+right)/(1.55f*steel.width);
                    dent152Cabin.m03=(left-right)*.5f;
                    at.objectToWorld*=dent152Cabin;at.prevObjectToWorld*=dent152Cabin;
                }
                Transform[] panels128=null;
                if(burnt){
                    if(dent)dented.Add((dent,pane,finish,-1,body,false,false,seat124,id,film133));
                    else q.burnt.Add(at);
                }
                else if(pieces&&Prepare38(id,dent,pane) is Pieces18 ready){
                    panels128=ready.parts;
                    if(seat124!=null)seat124.shell=ready.root;
                    opened18.Add((id,finish,state,body,ready,open52,fabric128,film133,dent152Cabin));
                    // The open model borrows the shell, but its sprung hood still needs a parent.
                    if(dent)dented.Add((dent,pane,finish,state,body,false,true,null,id,film133));
                    if(open52.Wide<=0)Queue64(id,fabric128,at,open52==Player18);
                }
                else{
                    if(pieces)open52.preparing38=true;
                    if(d<196||open52!=null)Queue64(id,fabric128,at,open52==Player18);
                    const int bulbs=Deform124Solver.LeftLamp|Deform124Solver.RightLamp;
                    if(dent||seat124!=null){
                        // Use the same car and glass mounts for a driver before and after a dent.
                        dented.Add((dent?dent:q.shell,pane?pane:seat124!=null?q.windows:null,finish,state,body,(broken&bulbs)==bulbs,false,seat124,id,film133));
                    }else{group.Add(at);if(q.shell.subMeshCount>1)q.trim[state].Add(at);}
                    if(seat124==null&&(!dent||!pane))q.panes.Add(at);
                }
                int slot128=show128>0?cars128Kit.Body(id,body,style128,show128,bend128,panels128,rolling129):-1;
                var size=sizes[id];
                if(lod<2&&!cars128Bay)contact.Add(pose*Matrix4x4.TRS(new Vector3(0,.042f,0),Quaternion.identity,new Vector3(size.width,1,size.length)));
                var rotation=Quaternion.AngleAxis(travel/size.radius*Mathf.Rad2Deg,Vector3.right);
                for(int wheel=0;wheel<4;wheel++){
                    bool right=wheel%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,wheel<2?-size.front:-size.back);
                    var spin=right?rotation:rotation*Quaternion.Euler(0,180,0);
                    if(damage!=null&&damage.wheel[wheel]>0){
                        var align=Homecoming.Deform124Alignment(damage,wheel);
                        spin=align*spin;
                    }
                    var tire=pose*Matrix4x4.TRS(center+Vector3.up*now.lift[wheel],now.Lead(wheel)*spin,Vector3.one);
                    // A slashed tire (wheels here run right, left: the other way round from the bits) is squat and bulging.
                    if((flat&(1<<(wheel^1)))!=0)tire=pose*Matrix4x4.TRS(center,Quaternion.identity,new Vector3(1.3f,.72f,1.08f))*Matrix4x4.Rotate(now.Lead(wheel)*spin);
                    if(slot128>=0&&(damage==null||damage.wheel[wheel]<1)){
                        // Unwrapped travel also catches complete turns between two frames.
                        float radians=old129<0?0:(travel-car10Was[old129].blur129Travel)/size.radius+
                            (now.slip[wheel]-car10Was[old129].motion.slip[wheel])*Mathf.Deg2Rad;
                        cars128Kit.Wheel(slot128,wheel,tire,Mathf.Abs(radians));
                    }
                    // Save the final axle, including suspension, bends, spin and flat tires.
                    if(slot129>=0)blur129New[slot129*4+wheel]=tire;
                    (rolling129?q.tires:q.blur129Parked).Add(new Car10Pose{objectToWorld=tire,
                        prevObjectToWorld=old129<0?tire:blur129Old[old129*4+wheel]});
                }
            }
            void Render(List<Matrix4x4> batch,Material material,Mesh mesh,bool shadows,int part=0,int paint133Id=-1,bool wheel133=false){
                var rp=new RenderParams(material){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true};
                for(int at=0;at<batch.Count;at+=matrices.Length){
                    int count=Math.Min(matrices.Length,batch.Count-at);
                    batch.CopyTo(at,matrices,0,count);
                    if(cars128BayCount>0)count=Cars128Filter(batch,at,count);
                    if(count==0)continue;
                    if(paint133Id>=0)rp.matProps=Paint133Batch(paint133Id,count,wheel133,true);
                    Graphics.RenderMeshInstanced(rp,mesh,part,matrices,count);
                }
            }
            // Cars: each instance carries last frame's pose too. Parked ones repeat their own.
            void Render(List<Car10Pose> batch,Material material,Mesh mesh,bool shadows,bool moving,int part=0,int paint133Id=-1,bool wheel133=false){
                var rp=new RenderParams(material){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,
                    motionVectorMode=moving?MotionVectorGenerationMode.Object:MotionVectorGenerationMode.Camera};
                for(int at=0;at<batch.Count;at+=poses.Length){
                    int count=Math.Min(poses.Length,batch.Count-at);
                    batch.CopyTo(at,poses,0,count);
                    Car10Count(mesh,count,part);
                    if(paint133Id>=0)rp.matProps=Paint133Batch(paint133Id,count,wheel133,false);
                    Graphics.RenderMeshInstanced(rp,mesh,part,poses,count);
                }
            }
            Material Deform124Char(){
                if(!wreck31Char){
                    wreck31Char=Keep(new Material(colors[0]));
                    wreck31Char.SetColor("_BaseColor",new Color(.045f,.036f,.032f));
                    wreck31Char.SetFloat("_Smoothness",.12f);
                    wreck31Char.SetColor("_EmissionColor",Color.black);
                }
                return wreck31Char;
            }
            // The palette shares one cell between both headlights. Leave the brake and
            // tail cells lit. Trim uses a separate atlas and keeps its original UVs.
            MaterialPropertyBlock Deform124Dark(Material paint,int state){
                int n=paint.GetTexture("_EmissionMap").width;
                int set=n==cells18.Length?0:1,brake=state==2?1:0;
                var block=deform124Bulbs[set,brake];
                if(block!=null)return block;
                var map=new Color32[n];
                map[n-3]=new Color32((byte)(brake==1?255:6),0,0,255);
                map[n-1]=new Color32((byte)(brake==1?60:19),0,0,255);
                block=deform124Bulbs[set,brake]=new MaterialPropertyBlock();
                block.SetTexture("_EmissionMap",Table(map,true));
                return block;
            }
            void Wear18(MeshRenderer view,Mesh shell,int finish,int state){
                var paint=state<0?Deform124Char():colors[finish];
                deform124Wear.Clear();deform124Wear.Add(paint);
                if(shell.subMeshCount>1)deform124Wear.Add(state<0?paint:trims[state]);
                view.SetSharedMaterials(deform124Wear);
                if(state<0)view.SetPropertyBlock(null,0);
            }
            internal Dented18 Deform129Stand(Mesh shell,Mesh pane){
                var d=new Dented18{shell=shell,deform124Pane=pane};
                d.view=Doors18.Stand(Home18,shell,ShadowCastingMode.On);
                d.view.gameObject.SetActive(false);
                // Bind the stand while it is still a spare. The first live paint still owns its pane.
                if(dents18.Count==0)Wear18(d.view,shell,0,0);
                if(pane)d.deform124Window=Doors18.Stand(d.view.transform,pane,ShadowCastingMode.Off,glass);
                dents18.Add(d);
                return d;
            }
            void Dented18Pose(){
                foreach(var d in dents18)d.wanted=false;
                foreach(var car in dented){
                    Car10Count(car.shell,1);
                    Dented18 d=null;
                    // Two players can drive identical stock meshes.
                    foreach(var one in dents18)if(!one.wanted&&one.shell==car.shell){d=one;break;}
                    d??=Deform129Stand(car.shell,car.pane);
                    d.wanted=true;
                    var view=d.view;
                    if(!view.gameObject.activeSelf||d.finish!=car.finish||d.state!=car.state||d.deform124Dark!=car.dark){
                        Wear18(view,car.shell,d.finish=car.finish,d.state=car.state);
                        d.deform124Dark=car.dark;
                        Homecoming.Game?.Deform124Pane(car.shell,view.transform,car.state<0?Deform124Char():trims[car.state]);
                    }
                    if(car.state>=0){
                        var dark=car.dark&&car.state>0?Deform124Dark(colors[car.finish],car.state):null;
                        Paint133View(view,car.model133,car.film133,dark,0);
                        if(car.shell.subMeshCount>1)Paint133View(view,car.model133,car.film133,null,1);
                    }
                    bool glazed129=d.deform124Pane!=car.pane;
                    if(glazed129){
                        d.deform124Pane=car.pane;
                        if(d.deform124Window)Object.Destroy(d.deform124Window.gameObject);
                        if(car.pane)d.deform124Window=Doors18.Stand(view.transform,car.pane,ShadowCastingMode.Off,glass);
                    }
                    bool first=!view.gameObject.activeSelf;
                    bool continuous=!first&&view.enabled&&(view.transform.position-car.pose.GetPosition()).sqrMagnitude<16;
                    if(view.enabled==car.open126)view.enabled=!car.open126;
                    Doors18.Moves(view,continuous&&!car.open126);
                    if(car.pane&&d.deform124Window){
                        var window=car.state<0?Deform124Char():car.driver?.glass??glass;
                        Paint133View(d.deform124Window,car.model133,car.film133);
                        if(d.deform124Window.sharedMaterial!=window)d.deform124Window.sharedMaterial=window;
                        if(d.deform124Window.enabled==car.open126)d.deform124Window.enabled=!car.open126;
                        Doors18.Moves(d.deform124Window,continuous&&!glazed129&&!car.open126);
                        Car10Count(car.pane,1);
                    }
                    view.transform.SetPositionAndRotation(car.pose.GetPosition(),car.pose.rotation);
                    if(first)view.gameObject.SetActive(true);
                    if(car.driver!=null)car.driver.shell=view.transform;
                }
                for(int i=dents18.Count-1;i>=0;i--){
                    var d=dents18[i];if(d.wanted)continue;
                    if(d.view.gameObject.activeSelf)d.view.gameObject.SetActive(false);
                    // Its dents went with the wreck.
                    if(!d.shell){Object.Destroy(d.view.gameObject);dents18.RemoveAt(i);}
                }
            }
            public void Draw(Matrix4x4 playerContact){
                Homecoming.Game?.EndBodies78();
                Homecoming.Game?.Gloss152Seats(gloss152Bodies,gloss152Count);
                if(playerContact.m33!=0)contact.Add(playerContact*Matrix4x4.TRS(
                    new Vector3(0,0,.087f),Quaternion.identity,new Vector3(1.15f,1,2.35f)));
                for(int i=0;i<parts.Length;i++){
                    var q=parts[i];
                    if(q.tires.Count+q.blur129Parked.Count==0)continue;
                    bool shadows=i<Shapes*Levels;
                    if(q.burnt.Count!=0){
                        var ash=Deform124Char();
                        for(int part=0;part<q.shell.subMeshCount;part++)Render(q.burnt,ash,q.shell,shadows,q.blur129Loose,part);
                    }
                    int model133=i/Levels%Shapes;
                    foreach(var entry in q.paint)if(entry.Value.Count>0)
                        Render(entry.Value,colors[entry.Key],q.shell,shadows,entry.Key>=liveries||q.blur129Loose,0,model133);
                    for(int k=0;k<3;k++)if(q.trim[k].Count>0)Render(q.trim[k],trims[k],q.shell,shadows,k!=0||q.blur129Loose,1);
                    var rubber=q.sheet?trims[0]:q.alloy??colors[0];
                    if(q.tires.Count>0)Render(q.tires,rubber,q.tire,shadows,true,0,model133,true);
                    if(q.blur129Parked.Count>0)Render(q.blur129Parked,rubber,q.tire,shadows,false,0,model133,true);
                    Render(q.panes,glass,q.windows,false,false,0,model133);
                }
#if AMHERST_TESTS
                long deform129Start=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                Paint133End();
                Dented18Pose();
#if AMHERST_TESTS
                if(dented.Count>0)Homecoming.Game?.Deform129FleetTime(deform129Start);
#endif
#if AMHERST_TESTS
                long begin64=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                Draw64();
#if AMHERST_TESTS
                ticks64+=System.Diagnostics.Stopwatch.GetTimestamp()-begin64;
#endif
                Open18Pose();
                if(cars128Kit!=null){
                    Homecoming.Game?.Cars128Garage(cars128Kit);
                    cars128Kit.Flush();
                    car10Draws+=cars128Kit.blur129Draws;car10Triangles+=cars128Kit.Triangles;
                }
                // Weaker while URP's ambient occlusion does part of the work (Ao28.cs).
                // Also counts for parked cars and buses.
                float painted=Homecoming.ao28On?.7f:1;
                if(shadeContact18!=painted)shade.SetColor("_BaseColor",new Color(0,0,0,shadeContact18=painted));
                if(shadeContact18>0)Render(contact,shade,ground,false);
            }
            public void Release(){Clear38();if(home18)Object.Destroy(home18.gameObject);foreach(var obj in owned)Object.Destroy(obj);}

            // Shared standing materials per model and paint so static parked cars enter the GPU Resident Drawer
            // without MaterialPropertyBlock or per-car material copies.
            readonly Dictionary<int,Material> standBodyMat316=new Dictionary<int,Material>(128);
            readonly Dictionary<int,Material[]> standShellMats316=new Dictionary<int,Material[]>(128);
            readonly Material[] standTrimMat344=new Material[Shapes];
            readonly Material[] standCabinMat344=new Material[3];
            readonly Material[] standWheelMat316=new Material[Shapes];
            readonly Material[] standGlassMat316=new Material[Shapes];
            static readonly List<Renderer> standLodA316=new List<Renderer>(8),standLodB316=new List<Renderer>(8),
                standLodC316=new List<Renderer>(8),standLodD316=new List<Renderer>(8),standLodE316=new List<Renderer>(4);

            Material StandBodyMat316(int id,int finish){
                int key=(id<<16)|finish;
                if(standBodyMat316.TryGetValue(key,out var mat))return mat;
                mat=Keep(new Material(colors[finish]){enableInstancing=true});
                mat.SetVector(Paint133.Shape,Paint133.Dimensions(id));
                mat.SetVector(Paint133.State,new Vector4(.19f,.5f,Paint133.Cowl[id],0));
                return standBodyMat316[key]=mat;
            }
            // Separate trim and cabin copies keep standing cars isolated from instanced and open-door draws.
            Material StandTrimMat344(int id){
                var mat=standTrimMat344[id];
                if(mat)return mat;
                mat=Keep(new Material(trims[0]){enableInstancing=true});
                mat.SetVector(Paint133.Shape,Paint133.Dimensions(id));
                mat.SetVector(Paint133.State,new Vector4(.19f,.5f,Paint133.Cowl[id],0));
                return standTrimMat344[id]=mat;
            }
            Material StandCabinMat344(int fabric){
                var mat=standCabinMat344[fabric];
                if(mat)return mat;
                return standCabinMat344[fabric]=Keep(new Material(upholstery64[fabric]){enableInstancing=true});
            }
            Material[] StandShellMats316(int id,int finish){
                int key=(id<<16)|finish;
                if(standShellMats316.TryGetValue(key,out var mats))return mats;
                return standShellMats316[key]=new[]{StandBodyMat316(id,finish),StandTrimMat344(id)};
            }
            Material StandWheelMat316(int id){
                var mat=standWheelMat316[id];
                if(mat)return mat;
                var q=parts[id*Levels];
                var src=q.sheet?trims[0]:q.alloy??colors[0];
                mat=Keep(new Material(src){enableInstancing=true});
                mat.SetVector(Paint133.Shape,new Vector4(-1,sizes[id].radius,0,0));
                mat.SetVector(Paint133.State,new Vector4(.19f,.5f,Paint133.Cowl[id],0));
                return standWheelMat316[id]=mat;
            }
            Material StandGlassMat316(int id){
                var mat=standGlassMat316[id];
                if(mat)return mat;
                mat=Keep(new Material(glass){enableInstancing=true});
                mat.SetVector(Paint133.Shape,Paint133.Dimensions(id));
                mat.SetVector(Paint133.State,new Vector4(.19f,.5f,Paint133.Cowl[id],0));
                return standGlassMat316[id]=mat;
            }
            static bool HasGlass316(Mesh mesh)=>mesh!=null&&mesh.bounds.size.sqrMagnitude>1e-6f;
            static MeshRenderer CarChild316(Transform parent,string title,Mesh mesh,Material material,
                ShadowCastingMode shadows,Vector3 localPos,Quaternion localRot,Vector3 localScale){
                var go=new GameObject(title);
                go.transform.SetParent(parent,false);
                go.transform.localPosition=localPos;
                go.transform.localRotation=localRot;
                go.transform.localScale=localScale;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=material;
                r.shadowCastingMode=shadows;
                r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                return r.Unbounced();
            }
            void ApplyShellMats316(MeshRenderer r,Mesh mesh,int id,int finish,Material bodyMat){
                if(mesh.subMeshCount>1)r.sharedMaterials=StandShellMats316(id,finish);
                else r.sharedMaterial=bodyMat;
            }
            // Build one standing parked car with shared meshes, shared materials and a LODGroup matching today's distances.
            public GameObject StandCar316(Transform home,int id,in Matrix4x4 pose,int color){
                float adjust=Mathf.Repeat(color*3.73f,8);
                // Drop wheels and glass past 250 m on street, map, curb and garage cars just like lot cars.
                return StandCar316(home,id,in pose,color,34+adjust,89+adjust,520,250f);
            }
            public GameObject StandCar316(Transform home,int id,in Matrix4x4 pose,int color,
                float closeTo,float midTo,float farTo,float wheelFarTo=0){
                id=Cars18.Have21(id);
                int finish=Finish18(id,color);
                var q0=parts[id*Levels];
                var q1=parts[id*Levels+1];
                var q2=parts[id*Levels+2];
                var size=sizes[id];
                var bodyMat=StandBodyMat316(id,finish);
                var glassMat=StandGlassMat316(id);
                var wheelMat=StandWheelMat316(id);
                var shell0=Solid18.Stand(home,"Car",q0.shell,bodyMat,in pose,ShadowCastingMode.On);
                ApplyShellMats316(shell0,q0.shell,id,finish,bodyMat);
                var root=shell0.transform;
                var top=root.parent!=home?root.parent.gameObject:shell0.gameObject;

                standLodA316.Clear();standLodB316.Clear();standLodC316.Clear();standLodD316.Clear();standLodE316.Clear();
                standLodA316.Add(shell0);standLodB316.Add(shell0);
                if(HasGlass316(q0.windows)){
                    var g0=CarChild316(root,"Glass0",q0.windows,glassMat,ShadowCastingMode.Off,Vector3.zero,Quaternion.identity,Vector3.one);
                    standLodA316.Add(g0);standLodB316.Add(g0);
                }
                var contact=CarChild316(root,"Contact",ground,shade,ShadowCastingMode.Off,
                    new Vector3(0,.042f,0),Quaternion.identity,new Vector3(size.width,1,size.length));
                standLodA316.Add(contact);standLodB316.Add(contact);standLodC316.Add(contact);

                var shell1=CarChild316(root,"Shell1",q1.shell,bodyMat,ShadowCastingMode.On,Vector3.zero,Quaternion.identity,Vector3.one);
                ApplyShellMats316(shell1,q1.shell,id,finish,bodyMat);
                standLodC316.Add(shell1);
                if(HasGlass316(q1.windows))
                    standLodC316.Add(CarChild316(root,"Glass1",q1.windows,glassMat,ShadowCastingMode.Off,Vector3.zero,Quaternion.identity,Vector3.one));

                var shell2=CarChild316(root,"Shell2",q2.shell,bodyMat,ShadowCastingMode.Off,Vector3.zero,Quaternion.identity,Vector3.one);
                ApplyShellMats316(shell2,q2.shell,id,finish,bodyMat);
                standLodD316.Add(shell2);standLodE316.Add(shell2);
                if(HasGlass316(q2.windows)){
                    var g2=CarChild316(root,"Glass2",q2.windows,glassMat,ShadowCastingMode.Off,Vector3.zero,Quaternion.identity,Vector3.one);
                    standLodD316.Add(g2);
                }

                for(int w=0;w<4;w++){
                    bool right=w%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,w<2?-size.front:-size.back);
                    var turn=right?Quaternion.identity:Quaternion.Euler(0,180,0);
                    var w0=CarChild316(root,"Wheel0",q0.tire,wheelMat,ShadowCastingMode.On,center,turn,Vector3.one);
                    standLodA316.Add(w0);standLodB316.Add(w0);
                    // Only the shell casts shadows at LOD1; contact shade and shell cover wheel shadows at mid range.
                    standLodC316.Add(CarChild316(root,"Wheel1",q1.tire,wheelMat,ShadowCastingMode.Off,center,turn,Vector3.one));
                    standLodD316.Add(CarChild316(root,"Wheel2",q2.tire,wheelMat,ShadowCastingMode.Off,center,turn,Vector3.one));
                }

                // Interior upholstery only appears inside 14 m, matching Queue64 (d < 196).
                var cabinMesh=closed64[id];
                bool hasCabin=cabinMesh!=null&&closeTo>14.5f;
                if(hasCabin){
                    int key128=Homecoming.Cars128Park(new Vector2(pose.m03,-pose.m23));
                    int fabric=(int)((Cars128Kit.Style(key128)>>12)%3);
                    standLodA316.Add(CarChild316(root,"Cabin",cabinMesh,StandCabinMat344(fabric),ShadowCastingMode.Off,Vector3.zero,Quaternion.identity,Vector3.one));
                }

                var group=shell0.gameObject.AddComponent<LODGroup>();
                var scale=root.lossyScale;
                float maxScale=Mathf.Max(1e-4f,Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z))));
                group.fadeMode=LODFadeMode.None;
                group.localReferencePoint=new Vector3(0,.85f,0);
                group.size=1f/maxScale;

                bool splitWheel=wheelFarTo>midTo+1f&&wheelFarTo<farTo-1f;
                int count=(hasCabin?1:0)+3+(splitWheel?1:0);
                var lods=new LOD[count];
                int at=0;
                float prev=1f;
                float Cut(float metres){
                    float h=Mathf.Min(prev-1e-5f,Solid18.Share(metres));
                    prev=Mathf.Max(1e-5f,h);
                    return prev;
                }
                if(hasCabin)lods[at++]=new LOD(Cut(14f),standLodA316.ToArray());
                lods[at++]=new LOD(Cut(closeTo),standLodB316.ToArray());
                lods[at++]=new LOD(Cut(midTo),standLodC316.ToArray());
                if(splitWheel){
                    lods[at++]=new LOD(Cut(wheelFarTo),standLodD316.ToArray());
                    lods[at++]=new LOD(Cut(farTo),standLodE316.ToArray());
                }else lods[at++]=new LOD(Cut(farTo),standLodD316.ToArray());
                group.SetLODs(lods);
                standLodA316.Clear();standLodB316.Clear();standLodC316.Clear();standLodD316.Clear();standLodE316.Clear();
                return top;
            }
            // Feed close-up plates, side trim, roof racks and hubcaps for standing parked cars without instancing their shells.
            public void StandTrim316(int id,in Matrix4x4 pose,Vector3 pos,Vector3 eye,Plane[] planes,Matrix4x4[] preWheels=null){
                float d=(pos-eye).sqrMagnitude;
                id=Cars18.Have21(id);
                if(d<45*45)Homecoming.Game?.Deform129Near(id,d);
                if(d>=48*48||cars128Kit==null)return;
                if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(pos+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f))))return;
                float show128=Mathf.Clamp01((48-Mathf.Sqrt(d))*.1f);
                if(show128<=0)return;
                int key128=Homecoming.Cars128Park(new Vector2(pos.x,-pos.z));
                uint style128=Cars128Kit.Style(key128);
                int slot128=cars128Kit.Body(id,pose,style128,show128,null,null,false);
                if(slot128<0)return;
                if(preWheels!=null){
                    for(int w=0;w<4;w++)cars128Kit.Wheel(slot128,w,preWheels[w],0);
                    return;
                }
                var size=sizes[id];
                for(int w=0;w<4;w++){
                    bool right=w%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,w<2?-size.front:-size.back);
                    var tire=pose*Matrix4x4.TRS(center,right?Quaternion.identity:Quaternion.Euler(0,180,0),Vector3.one);
                    cars128Kit.Wheel(slot128,w,tire,0);
                }
            }
        }
        public struct PassingCar {
            public int type,paint;
            internal int cars128Id;
            internal Seat124View seat124;
            internal bool blur129Loose;
            public Matrix4x4 pose;
            public bool braking,parked,own;      // own: draws itself (Phone14Model.cs)
            public float travel;
            public bool reverse79;
            public float? rack79;
            public Mesh dent;
            public byte flat;             // slashed tires: bit 0 front left, 1 front right, 2 and 3 behind (Knife20.cs)
            public float lift;            // unpowered: body higher than as built, m (Upgrades20.cs)
        }
        internal readonly List<PassingCar> passing=new List<PassingCar>(6);
        StreetFleet fleet;
        public string FleetStats=>$"near={fleet.near} middle={fleet.middle} far={fleet.far} moving={fleet.rolling} braking={fleet.lit}";
        internal Material Rival18Glass=>fleet.WindowMaterial;
        internal Material Rival18Trim(bool braking)=>fleet.Trim18(braking?2:1);
        internal bool Rival18Sheet(int body)=>fleet.Sheet18(body);
        internal Material Rival18Paint(Color paint,bool braking)=>fleet.Coat18(paint,braking);
        internal void Rival18(int body,out Mesh pane,out Mesh wheel)=>fleet.Lots10Parts(body,0,out _,out pane,out wheel);
        internal void FleetSizes(float[] length,float[] width)=>fleet.Sizes(length,width);
        void Parked(int id,Matrix4x4 pose,Vector3 eye)=>fleet.Add(Cars18.Stand(pose),pose,Cars18.StandPaint(id,pose),false,false,0,eye,planes);

        // Per-car record for standing map-tile and kerbside parked cars.
        internal struct FleetCar316 {
            public int type,paint;
            public Vector2Int key316;
            public Matrix4x4 pose;
            public Vector3 pos;
            public byte flatMask316;
            public bool dynamic316,alwaysDynamic316,shown316,culled344;
            public int serial316;
        }
        struct KerbShown316 {
            public Block block;
            public int index;
        }
        readonly List<KerbShown316> kerbShown316=new List<KerbShown316>(192);
        int kerbSerial316,kerbDynamicCount316;
        Block kerbBuilding316;

        // Stand static map-tile parked cars (fixedCars + elements[44..49]) once per tile under block.root.
        void StandFleet316(Block block){
            if(!Solid18.New||fleet==null)return;
            int count=block.fixedCars?.Count??0;
            for(int id=44;id<50;id++)if(block.elements.TryGetValue(id,out var list))count+=list.Count;
            if(count==0)return;
            var cars=block.fleetCars316=new List<FleetCar316>(count);
            if(block.fixedCars!=null)foreach(var car in block.fixedCars){
                var p=car.pose.GetPosition();
                cars.Add(new FleetCar316{type=car.type,paint=car.paint,key316=Street13Key(new Vector2(p.x,-p.z)),
                    pose=car.pose,pos=p,alwaysDynamic316=Homecoming.RareModel78(car.type,car.paint)>=0});
            }
            for(int id=44;id<50;id++){
                if(!block.elements.TryGetValue(id,out var list))continue;
                int slot=id-44;
                foreach(var pose in list){
                    int type=Cars18.Stand(pose),paint=Cars18.StandPaint(slot,pose);
                    var p=pose.GetPosition();
                    cars.Add(new FleetCar316{type=type,paint=paint,key316=Street13Key(new Vector2(p.x,-p.z)),
                        pose=pose,pos=p,alwaysDynamic316=Homecoming.RareModel78(type,paint)>=0});
                }
            }
            block.fleet316=Solid18.Load(block.root.transform,"Parked cars",cars.Count,(home,i)=>{
                var c=cars[i];
                if(c.alwaysDynamic316)return null;
                var go=fleet.StandCar316(home,c.type,c.pose,c.paint);
                bool inView=StandInView344(c.pos,false);
                if(!inView){c.culled344=true;cars[i]=c;}
                if(go&&(!inView||c.dynamic316||c.flatMask316!=0||fleet.car10Level>=0))go.SetActive(false);
                return go;
            });
        }
        // Remove stolen or shoved map-tile cars from the standing set on the same frame.
        void FleetCull316(Block block){
            var cars=block.fleetCars316;
            if(cars==null)return;
            for(int i=cars.Count-1;i>=0;i--){
                if(!street13Taken.Contains(cars[i].key316))continue;
                if(cars[i].dynamic316)block.fleetDynamic316--;
                cars.RemoveAt(i);
                block.fleet316?.Remove(i);
            }
        }
        // Hide the standing map-tile copy on the same frame a tire is slashed so the tilted car draws immediately.
        void FleetTilt316(Block block,Vector2 center,in Matrix4x4 pose,byte flatMask){
            var cars=block.fleetCars316;
            if(cars==null)return;
            var key=Street13Key(center);
            for(int i=0;i<cars.Count;i++){
                if(cars[i].key316!=key)continue;
                var c=cars[i];
                c.pose=pose;c.pos=pose.GetPosition();c.flatMask316=flatMask;
                if(!c.dynamic316){c.dynamic316=true;block.fleetDynamic316++;}
                cars[i]=c;
                if(block.fleet316!=null&&i<block.fleet316.Made){
                    var go=block.fleet316[i];if(go&&go.activeSelf)go.SetActive(false);
                }
                return;
            }
        }
        void DrawStand316(Block block,Vector3 eye,bool forceDynamic,bool hasWrecks,bool hasOpen){
            var part=block.fleet316;
            var cars=block.fleetCars316;
            if(part==null||cars==null)return;
            if(part.Alive&&!part.root.activeSelf)part.root.SetActive(true);
            int made=part.Made,count=cars.Count;
            // Cars not yet built by Solid18 fall back to instanced drawing so nothing pops in late.
            for(int i=made;i<count;i++){
                var c=cars[i];
                fleet.Add(c.type,c.pose,c.paint,false,false,0,eye,planes,flat:c.flatMask316);
            }
            if(made==0)return;
            bool checkTrim=block.bounds.SqrDistance(eye)<48f*48f;
            bool checkState=forceDynamic||hasWrecks||hasOpen||block.fleetDynamic316>0;
            var game=Homecoming.Game;
            for(int i=0;i<made;i++){
                var c=cars[i];
                if(c.alwaysDynamic316){
                    fleet.Add(c.type,c.pose,c.paint,false,false,0,eye,planes,flat:c.flatMask316);
                    continue;
                }
                bool wantDynamic=checkState&&(forceDynamic||c.flatMask316!=0
                    ||(hasWrecks&&game.Wreck31Finish(c.pos)!=null)
                    ||(hasOpen&&OpenAt52(c.pos)!=null));
                bool wantCulled=!wantDynamic&&!StandInView344(c.pos,c.culled344);
                if(wantDynamic!=c.dynamic316||wantCulled!=c.culled344){
                    if(wantDynamic!=c.dynamic316)block.fleetDynamic316+=wantDynamic?1:-1;
                    c.dynamic316=wantDynamic;c.culled344=wantCulled;cars[i]=c;
                    var go=part[i];
                    bool show=!wantDynamic&&!wantCulled;
                    if(go&&go.activeSelf!=show)go.SetActive(show);
                }
                if(wantDynamic)fleet.Add(c.type,c.pose,c.paint,false,false,0,eye,planes,flat:c.flatMask316);
                else if(checkTrim&&!wantCulled)fleet.StandTrim316(c.type,c.pose,c.pos,eye,planes);
            }
        }

        // ---- Standing generated kerbside cars (StreetParking.cs) under their 144 m block.root.
        internal bool KerbNeed316(Vector2Int cell)=>
            Solid18.New&&fleet!=null&&active.TryGetValue(cell,out var b)&&!b.kerbBuilt316;
        internal void KerbStart316(Vector2Int cell,int capacity){
            kerbBuilding316=active.TryGetValue(cell,out var b)&&!b.kerbBuilt316?b:null;
            if(kerbBuilding316==null)return;
            kerbBuilding316.kerbBuilt316=true;
            if(capacity>0)kerbBuilding316.kerbCars316=new List<FleetCar316>(capacity);
        }
        internal void KerbAdd316(int type,int paint,in Matrix4x4 pose,Vector2 map){
            var b=kerbBuilding316;
            if(b==null||b.kerbCars316==null)return;
            b.kerbCars316.Add(new FleetCar316{type=type,paint=paint,key316=Street13Key(map),
                pose=pose,pos=pose.GetPosition()});
        }
        internal void KerbFinish316(){
            var b=kerbBuilding316;
            kerbBuilding316=null;
            if(b==null||b.kerbCars316==null||b.kerbCars316.Count==0)return;
            var cars=b.kerbCars316;
            b.kerb316=Solid18.Load(b.root.transform,"Kerb cars",cars.Count,(home,i)=>{
                var c=cars[i];
                var go=fleet.StandCar316(home,c.type,c.pose,c.paint);
                // Start inactive; ParkedSubmit activates it on the exact tick it leaves town.passing.
                if(go)go.SetActive(false);
                return go;
            });
        }
        internal void KerbBegin316(){kerbSerial316++;}
        // Returns true when the standing copy owns this car for the current tick (caller skips town.passing).
        internal bool KerbMark316(Vector2 map,int type,int paint){
            if(!Solid18.New||fleet==null||fleet.car10Level>=0)return false;
            var cell=WorldData.Cell(map);
            if(!active.TryGetValue(cell,out var b)||b.kerb316==null||b.kerbCars316==null)return false;
            var key=Street13Key(map);
            var cars=b.kerbCars316;
            int made=b.kerb316.Made;
            for(int i=0;i<cars.Count;i++){
                if(cars[i].key316!=key)continue;
                if(i>=made)return false;
                var c=cars[i];
                if(c.flatMask316!=0)return false;
                c.serial316=kerbSerial316;
                if(!c.shown316){
                    c.shown316=true;
                    // Let DrawKerb316 activate with the final frustum so off-screen kerb cars never flash active.
                    c.culled344=true;
                    kerbShown316.Add(new KerbShown316{block=b,index=i});
                }
                cars[i]=c;
                var go=b.kerb316[i];
                if(go&&!c.dynamic316&&!c.culled344&&!go.activeSelf)go.SetActive(true);
                return true;
            }
            return false;
        }
        internal void KerbEnd316(){
            for(int i=kerbShown316.Count-1;i>=0;i--){
                var entry=kerbShown316[i];
                var b=entry.block;
                var cars=b.kerbCars316;
                if(cars==null||entry.index>=cars.Count){
                    kerbShown316[i]=kerbShown316[kerbShown316.Count-1];kerbShown316.RemoveAt(kerbShown316.Count-1);
                    continue;
                }
                var c=cars[entry.index];
                if(c.serial316==kerbSerial316)continue;
                if(c.dynamic316){c.dynamic316=false;kerbDynamicCount316--;}
                c.shown316=false;c.culled344=false;cars[entry.index]=c;
                if(b.kerb316!=null&&entry.index<b.kerb316.Made){
                    var go=b.kerb316[entry.index];if(go&&go.activeSelf)go.SetActive(false);
                }
                kerbShown316[i]=kerbShown316[kerbShown316.Count-1];kerbShown316.RemoveAt(kerbShown316.Count-1);
            }
        }
        internal void KerbClear316(){
            for(int i=0;i<kerbShown316.Count;i++){
                var entry=kerbShown316[i];
                var b=entry.block;
                if(b.kerbCars316==null||entry.index>=b.kerbCars316.Count)continue;
                var c=b.kerbCars316[entry.index];
                c.shown316=false;c.dynamic316=false;c.culled344=false;b.kerbCars316[entry.index]=c;
                if(b.kerb316!=null&&entry.index<b.kerb316.Made){
                    var go=b.kerb316[entry.index];if(go&&go.activeSelf)go.SetActive(false);
                }
            }
            kerbShown316.Clear();
            kerbDynamicCount316=0;
        }
        void KerbRetire316(Block b){
            for(int i=kerbShown316.Count-1;i>=0;i--){
                if(kerbShown316[i].block!=b)continue;
                if(b.kerbCars316!=null&&kerbShown316[i].index<b.kerbCars316.Count&&b.kerbCars316[kerbShown316[i].index].dynamic316)
                    kerbDynamicCount316--;
                kerbShown316[i]=kerbShown316[kerbShown316.Count-1];kerbShown316.RemoveAt(kerbShown316.Count-1);
            }
        }
        // Immediately hide and remove a kerbside car when stolen or shoved loose.
        internal void KerbRemove316(Vector2 map){
            var cell=WorldData.Cell(map);
            if(!active.TryGetValue(cell,out var b)||b.kerbCars316==null)return;
            var key=Street13Key(map);
            var cars=b.kerbCars316;
            for(int i=cars.Count-1;i>=0;i--){
                if(cars[i].key316!=key)continue;
                if(cars[i].dynamic316)kerbDynamicCount316--;
                cars.RemoveAt(i);
                b.kerb316?.Remove(i);
                for(int j=kerbShown316.Count-1;j>=0;j--){
                    var e=kerbShown316[j];
                    if(e.block!=b)continue;
                    if(e.index==i){kerbShown316[j]=kerbShown316[kerbShown316.Count-1];kerbShown316.RemoveAt(kerbShown316.Count-1);}
                    else if(e.index>i){e.index--;kerbShown316[j]=e;}
                }
                return;
            }
        }
        // Immediately hide a kerbside car claimed by a co-op peer.
        internal void KerbHide316(Vector2 map){
            var cell=WorldData.Cell(map);
            if(!active.TryGetValue(cell,out var b)||b.kerbCars316==null||b.kerb316==null)return;
            var key=Street13Key(map);
            var cars=b.kerbCars316;
            for(int i=0;i<cars.Count;i++){
                if(cars[i].key316!=key)continue;
                var c=cars[i];
                if(c.dynamic316){c.dynamic316=false;kerbDynamicCount316--;}
                c.shown316=false;c.serial316=0;c.culled344=false;cars[i]=c;
                if(i<b.kerb316.Made){var go=b.kerb316[i];if(go&&go.activeSelf)go.SetActive(false);}
                for(int j=kerbShown316.Count-1;j>=0;j--)
                    if(kerbShown316[j].block==b&&kerbShown316[j].index==i){
                        kerbShown316[j]=kerbShown316[kerbShown316.Count-1];kerbShown316.RemoveAt(kerbShown316.Count-1);
                        break;
                    }
                return;
            }
        }
        // Hide the standing kerbside copy on the same frame its tire is slashed.
        internal void KerbTilt316(Vector2 map,in Matrix4x4 pose,byte flatMask){
            var cell=WorldData.Cell(map);
            if(!active.TryGetValue(cell,out var b)||b.kerbCars316==null)return;
            var key=Street13Key(map);
            var cars=b.kerbCars316;
            for(int i=0;i<cars.Count;i++){
                if(cars[i].key316!=key)continue;
                var c=cars[i];
                c.pose=pose;c.pos=pose.GetPosition();c.flatMask316=flatMask;
                if(c.shown316&&!c.dynamic316){c.dynamic316=true;kerbDynamicCount316++;}
                cars[i]=c;
                if(b.kerb316!=null&&i<b.kerb316.Made){
                    var go=b.kerb316[i];if(go&&go.activeSelf)go.SetActive(false);
                }
                return;
            }
        }
        void DrawKerb316(Vector3 eye,bool forceDynamic,bool hasWrecks,bool hasOpen){
            if(kerbShown316.Count==0)return;
            bool checkState=forceDynamic||hasWrecks||hasOpen||kerbDynamicCount316>0;
            var game=Homecoming.Game;
            for(int i=0;i<kerbShown316.Count;i++){
                var entry=kerbShown316[i];
                var b=entry.block;
                var cars=b.kerbCars316;
                var part=b.kerb316;
                if(cars==null||part==null||entry.index>=cars.Count||entry.index>=part.Made)continue;
                var c=cars[entry.index];
                bool wantDynamic=checkState&&(forceDynamic||c.flatMask316!=0
                    ||(hasWrecks&&game.Wreck31Finish(c.pos)!=null)
                    ||(hasOpen&&OpenAt52(c.pos)!=null));
                bool wantCulled=!wantDynamic&&!StandInView344(c.pos,c.culled344);
                if(wantDynamic!=c.dynamic316||wantCulled!=c.culled344){
                    if(wantDynamic!=c.dynamic316)kerbDynamicCount316+=wantDynamic?1:-1;
                    c.dynamic316=wantDynamic;c.culled344=wantCulled;cars[entry.index]=c;
                    var go=part[entry.index];
                    bool show=!wantDynamic&&!wantCulled;
                    if(go&&go.activeSelf!=show)go.SetActive(show);
                }
                if(wantDynamic){
                    fleet.Add(c.type,c.pose,c.paint,false,false,0,eye,planes,flat:c.flatMask316);
                    continue;
                }
                if(!wantCulled&&(c.pos-eye).sqrMagnitude<48f*48f)fleet.StandTrim316(c.type,c.pose,c.pos,eye,planes);
            }
        }
#if AMHERST_TESTS
        // Count standing cars and active LOD triangles on the requested timing frame only.
        internal void LogStand344(Camera cam){
            if(!cam)return;
            var eye=cam.transform.position;
            float fovScale=QualitySettings.lodBias/(2f*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad));
            int cars=0,renderers=0,casting=0,lod0=0,lod1=0,lod2=0,farWheels=0;
            long triangles=0;
            void CountPart(Solid18.Part part){
                if(part==null||!part.Alive||!part.root.activeInHierarchy)return;
                int made=part.Made;
                for(int i=0;i<made;i++){
                    var go=part[i];
                    if(!go||!go.activeInHierarchy)continue;
                    cars++;
                    var group=go.TryGetComponent<LODGroup>(out var g)?g:go.GetComponentInChildren<LODGroup>(false);
                    if(!group)continue;
                    var t=group.transform;
                    var s=t.lossyScale;
                    float maxScale=Mathf.Max(1e-4f,Mathf.Max(Mathf.Abs(s.x),Mathf.Max(Mathf.Abs(s.y),Mathf.Abs(s.z))));
                    float dist=Mathf.Max(1e-4f,Vector3.Distance(eye,t.TransformPoint(group.localReferencePoint)));
                    float h=group.size*maxScale*fovScale/dist;
                    var lods=group.GetLODs();
                    int chosen=-1;
                    for(int k=0;k<lods.Length;k++)if(h>=lods[k].screenRelativeTransitionHeight){chosen=k;break;}
                    if(chosen<0)continue;
                    var list=lods[chosen].renderers;
                    if(list==null)continue;
                    int tier=-1;
                    for(int r=0;r<list.Length;r++){
                        var mr=list[r];
                        if(!mr||!mr.enabled)continue;
                        renderers++;
                        if(mr.shadowCastingMode!=ShadowCastingMode.Off)casting++;
                        string n=mr.name;
                        if(tier<0){
                            if(n=="Car")tier=0;
                            else if(n=="Shell1")tier=1;
                            else if(n=="Shell2")tier=2;
                        }
                        if(n=="Wheel2")farWheels++;
                        if(mr.TryGetComponent<MeshFilter>(out var mf)&&mf.sharedMesh){
                            var mesh=mf.sharedMesh;
                            for(int sub=0;sub<mesh.subMeshCount;sub++)triangles+=mesh.GetIndexCount(sub)/3;
                        }
                    }
                    if(tier==0)lod0++;
                    else if(tier==1)lod1++;
                    else if(tier==2)lod2++;
                }
            }
            foreach(var b in active.Values){
                CountPart(b.fleet316);
                CountPart(b.kerb316);
            }
            if(lots10!=null)foreach(var tile in lots10.built.Values)CountPart(tile.cars316);
            CountPart(deckCars316);
            Debug.Log(FormattableString.Invariant(
                $"AMHERST stand344 cars={cars} renderers={renderers} casting={casting} lod0={lod0} lod1={lod1} lod2={lod2} farWheels={farWheels} triangles={triangles}"));
        }
#endif
    }
}
