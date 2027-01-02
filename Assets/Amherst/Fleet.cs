using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The map and its colliders continue to own every parked transform.
        // All moving and parked cars use the same immutable body and wheel set.
        sealed partial class StreetFleet {
            const int Shapes=Cars18.Count,Levels=3;
            sealed class Parts {
                public Mesh shell,windows,tire;
                public bool sheet;                           // sheet: wheels and trim are on the texture sheet
                public Material alloy;                       // wheels of a car with its own palette (Rally21Cars.cs)
                public readonly List<Matrix4x4>[] parkedWheels=new List<Matrix4x4>[4];
            }
            struct Size {
                public float width,length,radius,track,front,back;
            }
            readonly Size[] sizes=new Size[Shapes];
            readonly Parts[] parts=new Parts[Levels*Shapes];
            const float MovingNear=24,MovingMiddle=68,FleetReach=520;
            static readonly Vector3 FlatWheel18=new Vector3(1.3f,.72f,1.08f);
            static readonly Quaternion LeftWheel18=Quaternion.Euler(0,180,0);
            Transform home18;
            Transform Home18=>home18?home18:home18=new GameObject("Street cars").transform;
            FarStore18 parked18;
            // Key on the complete pose, independent of collection order. A unique dent mesh follows its car instead.
            Dictionary<(Mesh,Matrix4x4,bool),(FarPiece18 part,Material paint,Material trim)> last18=new(),shown18=new();
            readonly Material[] single18=new Material[1],pair18=new Material[2];
            public Mesh Crash8Shell(int type)=>parts[Cars18.Have21(type%Shapes)*Levels].shell;
            readonly List<Object> owned=new List<Object>();
            readonly Material[] colors;
            readonly Material glass;
            internal readonly Material paint165Alloy;
            readonly Vector3[] paint165Bodies=new Vector3[256];
            int paint165Count;
            Material wreck31Char;
            // Lamps, grilles, wheels and cabins of the ready-made cars: standing, rolling, braking.
            readonly Material[] trims=new Material[3];
            public Material Trim18(int state)=>trims[state];
            public bool Sheet18(int id)=>parts[Cars18.Have21(id%Shapes)*Levels].sheet;
            public Material WindowMaterial=>glass;
            readonly Texture2D lamps,stopped;
            readonly int[] own18=new int[Shapes];readonly int friends18;
            readonly int garageStart78;
            int Finish18(int body,int color)=>Homecoming.FleetFinish78(color,out int shade78)?GarageFinish124(body,shade78):own18[body]>=0?own18[body]+(own18n[body]>1?Mathf.Abs(color)%own18n[body]:0):color<0?stock+(-1-color)%Mathf.Max(1,friends18):color%stock;
            readonly int liveries,stock;         // stock: the town's own paints; those of the phone's friends come after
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
                            var paint=colors[k*liveries+j]=Keep(new Material(painted){enableInstancing=true});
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
                        var trim=trims[k]=Keep(new Material(template){enableInstancing=true});
                        trim.SetTexture("_BaseMap",page[0]);
                        trim.SetTexture("_MetallicGlossMap",page[1]);trim.SetTexture("_OcclusionMap",page[1]);
                        trim.SetTexture("_EmissionMap",page[k==2?3:2]);
                        LitGlow.Set(trim,k==0?Color.black:Color.white*6200);
                    }
                    for(int i=0;i<Cars18.Town;i++)
                        for(int k=0;k<Levels;k++)ImportStreet124(input,i,k);
                    if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Fleet length");
                    Load21();
                    // Wheels share the first palette of each family. Leave their materials intact.
                    paint165Alloy=colors[0];
                    colors[0]=Keep(new Material(paint165Alloy));
                    for(int i=Cars18.Town;Cars18.Rally21Head!=null&&i<Cars18.Juniper124;i++){
                        int first=own18[i];
                        colors[first]=Keep(new Material(colors[first]));
                    }
                    for(int i=0;i<colors.Length;i++)
                        if(colors[i])Paint165.Surface(colors[i],i%liveries>=liveries-rally21?4:0);
                }
                Car10Motion();
                paint165Start=Paint165Prepare();
                glass=Keep(Paint165.Surface(TownPane.Clear(),0,true));glass.SetColor("_BaseColor",Color.white);glass.SetTexture("_BaseMap",Keep(Cars18.Tint18()));
            }
            void ImportStreet124(BinaryReader input,int i,int k){
                var car=Cars18.Body(i);
                if(k==0)sizes[i]=new Size{width=car.width,length=car.length,radius=car.radius,track=car.track,front=-car.front,back=-car.back};
                var label="Amherst "+car.name+" / "+k;
                // The near shell stays readable: a struck car is dented on a copy, a door is cut out of it.
                parts[i*Levels+k]=new Parts{shell=Keep(Cars18.Import(input,label,k==0,k==0?car:null)),sheet=car.sheet,
                  windows=Keep(Cars18.Import(input,label+" glazing",k==0)),tire=Keep(Cars18.Import(input,label+" wheel",false))};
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
                    cars128Kit=new Cars128Kit(Home18,owned);
                    yield return true;
                    cars128Kit.Prepare();
                    for(int id=0;id<Shapes;id++){
                        var pane=parts[id*Levels]?.windows;
                        if(pane&&pane.isReadable)cars128Kit.rainFleet501[id].Fit501(pane);
                    }
                    yield return true;
                }
                Tailor64(Resources.Load<Material>("AutoFinish"));
            }
            // A finish of its own colour, for the cars of a race.
            readonly Color32[] cells18,mask18;readonly Texture2D coat18;
            public Material Coat18(Color32 paint,bool braking,bool paint165Body=true){
                var cells=(Color32[])cells18.Clone();Cars18.Coat(cells,paint,null);
                var made=Keep(new Material(Resources.Load<Material>("FleetPaint")){enableInstancing=true});
                var finish=Metal18(0);
                made.SetTexture("_BaseMap",Shaded18(cells,Rows18.Colour));
                made.SetTexture("_ClearCoatMap",coat18);made.SetTexture("_MetallicGlossMap",finish);made.SetTexture("_OcclusionMap",finish);
                made.SetTexture("_EmissionMap",braking?stopped:lamps);LitGlow.Set(made,Color.white*6200);
                return paint165Body?Paint165.Surface(made,0):made;
            }
            internal Material Paint165Original(int id)=>parts[Cars18.Have21(id)*Levels].alloy??paint165Alloy;
            public Material[] Paints=>colors;
            public void Sizes(float[] length,float[] width){
                // The file stores half extents; callers want whole body sizes.
                for(int i=0;i<Shapes&&i<length.Length&&i<width.Length;i++){length[i]=sizes[i].length*2;width[i]=sizes[i].width*2;}
            }
            public void Reset(Vector3 eye){
                cars128Kit?.Begin(eye);
                paint165Count=0;
                Paint165Tick();
                Homecoming.Game?.BeginBodies78();
                near=middle=far=rolling=lit=0;opened18.Clear();
                requested38=Player18.preparing38=false;
                foreach(var m in pieces18)m.wanted=false;
                Car10Turn();
                foreach(var part in parts)
                    if(part!=null)foreach(var wheels in part.parkedWheels)wheels?.Clear();
            }
            public void Add(int id,Matrix4x4 pose,int color,bool moving,bool braking,float travel,Vector3 eye,Plane[] planes,Mesh dent=null,byte flat=0,float lift=0,float? rack79=null,int cars128Id=0){
                Vector3 pos=pose.GetColumn(3);
                float d=(pos-eye).sqrMagnitude;
                id=Cars18.Have21(id);
                if(d>FleetReach*FleetReach||!GeometryUtility.TestPlanesAABB(planes,new Bounds(pos+Vector3.up*.85f,new Vector3(6.6f,3.6f,6.6f))))return;
#if AMHERST_TESTS
                Hitch36.Current?.Vehicle(id);
#endif
                float adjust=Mathf.Repeat(color*3.73f,8);
                float close=(moving?MovingNear:34)+adjust,middling=(moving?MovingMiddle:89)+adjust;
                // Moving LOD here only estimates the counters. The camera's LODGroup picks the renderers.
                int lod=d<close*close?0:d<middling*middling?1:2;
                float reach=moving?gfx15CarShade:Mathf.Max(97,gfx15CarShade*1.3f);
                bool shadows=d<=reach*reach;
                if(lod==0)near++;else if(lod==1)middle++;else far++;
                if(moving)rolling++;
                if(braking)lit++;
                int state=moving?braking?2:1:0,finish=Finish18(id,color)+state*liveries;
                var q=parts[id*Levels+lod];
                var prior=moving?FindTraffic18(id,color,cars128Id,pos):default;
                var now=prior.motion;
                if(moving){
                    Motion18Now(id,in pose,ref now);
                    if(rack79.HasValue)now.steer=rack79.Value*Mathf.Rad2Deg;
                }
                Matrix4x4 body=now.Body(in pose);
                // Raised springs move the body alone.
                body.m13+=lift;
                if(moving&&paint165Count<paint165Bodies.Length)paint165Bodies[paint165Count++]=body.GetPosition();
                bool aisle=Homecoming.BoltwoodAisle(pos);
                var open52=moving||lod==0?OpenAt52(pos):null;
                bool pieces=open52!=null;
                // A dented car is cut while somebody walks up to it, before its door swings.
                if(pieces&&dent!=null&&open52.Wide<=0){pieces=false;Prepare38(id,dent)?.root.gameObject.SetActive(false);}
                var damage=Homecoming.Game?.Wreck31Finish(pos);
                int styleId=cars128Id!=0?cars128Id:Homecoming.Cars128Park(new Vector2(pos.x,-pos.z));
                uint style128=Cars128Kit.Style(styleId);
                int fabric128=(int)((style128>>12)%3);
                bool wreck=damage?.exploded==true;
                float show128=wreck||cars128Kit==null?0:Mathf.Clamp01((48-Mathf.Sqrt(d))*.1f);
                int rare78=Homecoming.RareModel78(id,color);
                if(rare78>=0&&Homecoming.Game!=null){
                    if(show128>0){
                        cars128Kit.Sport(body,rare78,style128,show128);
                        if(moving)Homecoming.Game.RainGarageWipers501(cars128Kit,body,rare78,style128,show128);
                    }
                    Homecoming.Game.StreetModel78(rare78,body,now,travel,wreck);
                    if(moving)RememberTraffic18(id,color,cars128Id,pos,now,null);
                    return;
                }
                if(show128>0){
                    cars128Kit.Body(id,body,style128,show128);
                    if(moving)cars128Kit.RainBlades501(body,cars128Kit.rainFleet501[id],style128,show128);
                }
                if(damage!=null)flat|=(byte)damage.Flats;

                bool open=false,closedCabin=false;
                if(wreck){
                    if(!wreck31Char){
                        wreck31Char=Keep(new Material(paint165Alloy));
                        wreck31Char.SetColor("_BaseColor",new Color(.045f,.036f,.032f));
                        wreck31Char.SetFloat("_Smoothness",.12f);
                        wreck31Char.SetColor("_EmissionColor",Color.black);
                    }
                    if(!moving)Stand18(q.shell,body,shadows,wreck31Char,wreck31Char);
                }
                else if(pieces&&Prepare38(id,dent) is Pieces18 ready){
                    opened18.Add((id,finish,state,body,ready,open52,fabric128));
                    open=true;
                    closedCabin=open52.Wide<=0;
                }
                else{
                    if(pieces)open52.preparing38=true;
                    closedCabin=d<196||open52!=null;
                    if(!moving){
                        Stand18(dent?dent:q.shell,body,shadows||dent,colors[finish],trims[state],dent:dent);
                        // Cars18 packs missing glass as one corner.
                        if(q.windows.vertexCount>1)Stand18(q.windows,body,false,glass);
                    }
                }

                TrafficView18 view=null;
                if(moving){
                    view=Traffic18(id,prior);
                    view.Pose(pose,body);
                    TrafficFinish18(view,adjust,finish,state,dent,open,wreck,shadows,aisle);
                    RememberTraffic18(id,color,cars128Id,pos,now,view);
                    CountTraffic18(q,dent,open,wreck);
                }
                if(closedCabin)ClosedCabin64(view,id,fabric128,body,open52==Player18,aisle);

                var size=sizes[id];
                var rotation=Quaternion.AngleAxis(travel/size.radius*Mathf.Rad2Deg,Vector3.right);
                int parkedMode=(shadows?0:1)|(aisle?2:0);
                List<Matrix4x4> parkedWheels=moving?null:(q.parkedWheels[parkedMode]??=new List<Matrix4x4>());
                for(int wheel=0;wheel<4;wheel++){
                    bool right=wheel%2==0;
                    var center=new Vector3(right?size.track:-size.track,size.radius,wheel<2?-size.front:-size.back);
                    var spin=now.Lead(wheel)*(right?rotation:rotation*LeftWheel18);
                    // The tire bits start on the left. Scale a slashed tire before its steering and spin.
                    bool deflated=(flat&(1<<(wheel^1)))!=0;
                    if(!deflated)center.y+=now.lift[wheel];
                    var scale=deflated?FlatWheel18:Vector3.one;
                    view?.Wheel(wheel,center,spin,scale);
                    if(moving&&show128<=0)continue;
                    var tire=pose*Matrix4x4.TRS(center,Quaternion.identity,scale)*Matrix4x4.Rotate(spin);
                    if(show128>0)cars128Kit.Wheel(id,tire,style128,show128);
                    parkedWheels?.Add(tire);
                }
            }

            // The static parking lots share a large, prebuilt set of wheel and body poses.
            void Render(List<Matrix4x4> batch,Material material,Mesh mesh,bool shadows,int part=0,bool aisle=false,bool countCars=false){
                if(batch==null||batch.Count==0)return;
                var rp=new RenderParams(material){
                    shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,
                    receiveShadows=true,motionVectorMode=MotionVectorGenerationMode.Camera};
                if(aisle)rp.renderingLayerMask|=LitMesh.Aisle;
                const int limit=511;
                for(int at=0;at<batch.Count;at+=limit){
                    int count=Math.Min(limit,batch.Count-at);
                    if(countCars)Car10Count(mesh,count,part);
                    Graphics.RenderMeshInstanced(rp,mesh,part,batch,count,at);
                }
            }
            // sharedMaterials copies the slots. Neither a change of finish nor a new renderer needs its own materials.
            Material[] FinishSlots18(Mesh mesh,Material paint,Material trim){
                if(trim==null||mesh.subMeshCount==1){single18[0]=paint;return single18;}
                pair18[0]=paint;pair18[1]=trim;return pair18;
            }
            public MeshRenderer Dented(Transform home,Mesh shell,int finish,int state)=>
                Doors18.Stand(home,shell,ShadowCastingMode.On,FinishSlots18(shell,colors[finish],trims[state]));

            void Stand18(Mesh mesh,in Matrix4x4 pose,bool shadows,Material paint,Material trim=null,bool dent=false,bool? aisle=null){
                var key=(mesh,dent?default:pose,shadows);
                if(!last18.Remove(key,out var car)){
                    if(shown18.ContainsKey(key))return;
                    parked18??=new FarStore18(Home18,"Parked cars",int.MaxValue);
                    var lot=new FarLot18{mesh=mesh,coat=FinishSlots18(mesh,paint,trim)};
                    car.part=parked18.Take(lot,pose,shadows?ShadowCastingMode.On:ShadowCastingMode.Off,true,true);
                    if(dent)car.part.view.transform.localScale=Vector3.one;
                    Doors18.Moves(car.part.view,false);
                }else{
                    if(car.paint!=paint||car.trim!=trim)car.part.view.sharedMaterials=FinishSlots18(mesh,paint,trim);
                    if(dent){
                        Doors18.Moves(car.part.view,true);
                        car.part.view.transform.SetPositionAndRotation(pose.GetPosition(),pose.rotation);
                    }
                }
                car.part.view.AisleLight(aisle??Homecoming.BoltwoodAisle(pose.GetPosition()));
                shown18.Add(key,(car.part,paint,trim));
                Car10Count(mesh,1);
                if(!dent&&trim!=null&&mesh.subMeshCount>1)Car10Count(mesh,1,1);
            }
            public void Draw(){
                Homecoming.Game?.EndBodies78();
                if(cars128Kit!=null){
                    Homecoming.Game?.Cars128Garage(cars128Kit);
                    cars128Kit.Flush();
                    if(cars128Kit.Triangles>0){car10Parts++;car10Triangles+=cars128Kit.Triangles;}
                }
                Homecoming.Game?.Paint165Seats(paint165Bodies,paint165Count);
                FinishTraffic18();
                foreach(var q in parts){
                    if(q==null)continue;
                    var alloy=q.sheet?trims[0]:q.alloy??paint165Alloy;
                    for(int k=0;k<q.parkedWheels.Length;k++)
                        Render(q.parkedWheels[k],alloy,q.tire,(k&1)==0,aisle:(k&2)!=0,countCars:true);
                }
                foreach(var car in last18.Values)parked18.Give(car.part);
                last18.Clear();
                (last18,shown18)=(shown18,last18);
                Open18Pose();
            }
            public void Release(){Clear38();if(home18){home18.gameObject.SetActive(false);Object.Destroy(home18.gameObject);}foreach(var obj in owned)Object.Destroy(obj);}
        }
        public struct PassingCar {
            public int type,paint;
            internal int cars128Id;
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
        internal Material Paint165Original(int id)=>fleet.Paint165Original(id);
        internal Material Rival18Glass=>fleet.WindowMaterial;
        internal Material Rival18Trim(bool braking)=>fleet.Trim18(braking?2:1);
        internal bool Rival18Sheet(int body)=>fleet.Sheet18(body);
        internal Material Rival18Paint(Color paint,bool braking,bool paint165Body=true)=>fleet.Coat18(paint,braking,paint165Body);
        internal void Rival18(int body,out Mesh pane,out Mesh wheel)=>fleet.Lots10Parts(body,0,out _,out pane,out wheel);
        internal void FleetSizes(float[] length,float[] width)=>fleet.Sizes(length,width);
        void Parked(int id,Matrix4x4 pose,Vector3 eye)=>fleet.Add(Cars18.Stand(pose),pose,Cars18.StandPaint(id,pose),false,false,0,eye,planes);
    }
}
