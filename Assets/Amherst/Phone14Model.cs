using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The real model of a friend's car, when there is one: StreamingAssets/Amherst/cars/<name>.bin and .json, laid out as
    // town/phone/highlander/README.md says. It fills the table of Phone14Body.cs and is drawn in place of the town's own
    // body; without the files the stand-in stays. The three doors a passenger uses open; hood and
    // tailgate are drawn shut, their pivots are in the file for the day they are needed.
    public sealed class Model14
    {
        [Serializable] class Spec {public float length,width,height,wheelbase,track_front,tyre_radius;}
        [Serializable] class Seat {public string name;public float[] point,eye;}
        [Serializable] class View {public float[] eye;}
        [Serializable] class Spot {public string name,kind,side;public float[] point;}
        [Serializable] class Part {public string name,group;public float[] pivot,axis;public float openAngle;}
        [Serializable] class Piece {public string part,slot;public int vertexStart,vertexCount,indexStart,indexCount;}
        [Serializable] class Lod {public int vertexOffset,vertexCount,indexOffset,indexCount;public Piece[] submeshes;}
        [Serializable] class Sheet {public int trimOffset;public Spec spec;public Seat[] seats;public View playerCamera;public Spot[] handholds,lamps;public Part[] parts;public Lod[] lods;public float[] lodDistances;public int vertexStride;}

        const int Entries=512,Stride=12;
        // What a piece is drawn as.
        enum Group {Body,Inside,Running,Brake,Left,Right,Cabin,Glass,DriverPane,Steering,Wheel0,Wheel1,Wheel2,Wheel3,Hub0,Hub1,Hub2,Hub3,Door0,Door1,Door2,Pane0,Pane1,Pane2,Trim0,Trim1,Trim2,Count}
        static readonly string[] wheelNames={"wheel_fr","wheel_fl","wheel_rr","wheel_rl"};
        // The doors a passenger uses: front right, rear right, rear left.
        static readonly string[] doorNames={"fr","rr","rl"};
        readonly Vector3[] hinge=new Vector3[3],hingeAxis={Vector3.up,Vector3.up,Vector3.up};readonly float[] hingeAngle=new float[3];
        public readonly float[] open=new float[3];readonly float[] openWas=new float[3];
        sealed class Level {public readonly Mesh[] mesh=new Mesh[(int)Group.Count];}

        static string Folder=>Path.Combine(Application.streamingAssetsPath,"Amherst","cars");
        public readonly string name;
        public Vector3 head,tail;               // lamp centres, right side
        public string about="";
        Level[] levels;
        float[] reach={18,60,400};
        readonly Vector3[] hubs=new Vector3[4];
        Vector3 steeringAt,steeringAxis=Vector3.back;
        float radius=.36f;
        Material plain,running,brake,left,right,clear;      // clear: the panes seen from the seats
        Material upholstery;
        Texture2D hide,grain,polish;
        Texture2D colours,finish,glow,coats18;
        float runningNow=-1;int brakeNow=-1,leftNow=-1,rightNow=-1;
        // Set by the game each frame.
        public bool driverWindowDown,shown,inside,braking,blinkLeft,blinkRight;
        public float travel,steer,wheelTurn,night;
        public Matrix4x4 pose;
        Matrix4x4 was,bodyWas;float travelWas,steerWas;bool had,leant;
        public Motion18 motion;                 // lean, while nobody sits inside (Motion18.cs)
        public int submitted;

        Model14(string name){this.name=name;}
        static Vector3 V(float[] a)=>new Vector3(a[0],a[2],a[1]);

        // Null when there is no model of that name, or it cannot be read.
        public static Model14 Load(Body14 body,Color paint){
            string bin=Path.Combine(Folder,body.name+".bin"),text=Path.Combine(Folder,body.name+".json");
            if(!File.Exists(bin)||!File.Exists(text))return null;
            var m=new Model14(body.name);
            try{
                var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(text));
                var data=File.ReadAllBytes(bin);
                if(data.Length<16||data[0]!='A'||data[1]!='C'||data[2]!='A'||data[3]!='R'||BitConverter.ToUInt32(data,4)!=1||sheet.vertexStride!=Stride*4)
                    throw new InvalidDataException("not a car file of version 1");
                m.Build(sheet,data,paint);
                m.Fill(sheet,body);
                return m;
            }catch(Exception e){
                Debug.LogWarning("AMHERST phone14: the model "+body.name+" was not used, "+e.Message);
                m.Release();return null;
            }
        }
        void Fill(Sheet sheet,Body14 b){
            var s=sheet.spec;
            b.length=s.length;b.width=s.width;b.height=s.height;b.wheelbase=s.wheelbase;b.track=s.track_front;b.wheelRadius=radius=s.tyre_radius;
            foreach(var seat in sheet.seats){
                if(seat.name=="driver")b.driverSeat=V(seat.point);
                if(seat.name=="front_right"){b.frontSeat=V(seat.point);b.frontEye=V(seat.eye);}
                if(seat.name=="rear_right"){b.rearSeat=V(seat.point);b.rearEye=V(seat.eye);}
            }
            if(sheet.playerCamera?.eye?.Length==3)b.rearEye=V(sheet.playerCamera.eye);
            b.driverSize=1;
            b.wheel=steeringAt;b.wheelTilt=Mathf.Atan2(steeringAxis.y,-steeringAxis.z)*Mathf.Rad2Deg;
            foreach(var h in sheet.handholds){
                var p=V(h.point);
                if(h.name=="steering_right")b.wheelSize=Mathf.Abs(p.x-steeringAt.x);
                if(h.name=="handle_out_fr")b.frontDoor=new Vector3(p.x+.6f,0,p.z+.1f);
                if(h.name=="handle_out_rr")b.rearDoor=new Vector3(p.x+.6f,0,p.z+.1f);
            }
            foreach(var l in sheet.lamps){
                if(l.side!="right")continue;
                var p=V(l.point);
                if(l.kind=="turn"){if(p.z>0)b.turnFront=p+Vector3.forward*.06f;else b.turnRear=p-Vector3.forward*.06f;}
                if(l.kind=="low")head=p+Vector3.forward*.12f;
                if(l.kind=="tail")tail=p-Vector3.forward*.08f;
            }
        }

        // ------------------------------------------------------------ surfaces
        // Metal, smoothness: what each kind of surface is like. The colour stands in the points.
        static (float metal,float smooth) Finish(string slot){
            switch(slot){
                case "paint":return (.35f,.6f);             // under a clear coat
                case "chrome":case "mirror":return (1,.93f);
                case "reflector":return (.9f,.84f);
                case "alloy":return (.85f,.70f);
                case "steel":return (.8f,.45f);
                case "satin":return (.55f,.55f);
                case "gloss":case "lens_red":case "lens_amber":return (0,.9f);
                case "wood":return (0,.86f);
                case "plate":return (0,.55f);
                case "leather":return (0,.42f);
                case "plastic":return (0,.36f);
                case "fabric":case "under":return (0,.08f);
                case "tyre":case "rubber":return (0,.24f);
                default:return slot.StartsWith("glow_")?(0,.8f):slot.StartsWith("lamp_")?(0,.9f):(0,.3f);
            }
        }
        // Share of the full lamp strength, in linear light. Black where nothing shines.
        static Color Shine(string slot,Color c){
            switch(slot){
                case "lamp_low":return new Color(.8f,.74f,.62f);
                case "lamp_tail":case "lens_red":return new Color(.085f,.001f,.0005f);
                case "lamp_brake":return new Color(.09f,.001f,.0005f);
                case "lamp_turn":case "lens_amber":return new Color(1,.33f,.02f);
                case "glow_dials":case "glow_shift":return c*.011f;
                case "glow_radio":case "glow_compass":return c*.014f;
                default:return Color.black;
            }
        }
        Group Where(Piece p,Part part,int level,float x,float y,float z,List<Vector3> stops){
            bool pane=p.slot=="glass"||p.slot=="glass_dark"||p.slot=="glass_band";
            if(level<2)for(int i=0;i<3;i++)if(p.part=="door_"+doorNames[i]||p.part=="door_"+doorNames[i]+"_in"||p.part=="window_"+doorNames[i])return (pane?Group.Pane0:Group.Door0)+i;
            if(pane)return p.part=="window_fl"?Group.DriverPane:Group.Glass;
            for(int i=0;i<4;i++){if(p.part==wheelNames[i])return Group.Wheel0+i;if(p.part==wheelNames[i]+"_hub")return Group.Hub0+i;}
            if(p.part=="steering"&&level==0)return Group.Steering;
            switch(p.slot){
                case "lamp_brake":return Group.Brake;
                case "lens_amber":case "lamp_turn":return x>0?Group.Right:Group.Left;
                case "lens_red":
                    foreach(var s in stops)if(Mathf.Abs(s.x-x)<.16f&&Mathf.Abs(s.y-y)<.09f)return Group.Brake;
                    return Group.Running;
                case "lamp_low":case "lamp_tail":case "glow_dials":case "glow_radio":case "glow_compass":case "glow_shift":return Group.Running;
            }
            return part.group=="interior"&&level==0?Group.Inside:Group.Body;
        }
        sealed class Builder {
            public readonly List<Vector3> p=new List<Vector3>(),n=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();
            public readonly List<int> ids=new List<int>();public readonly Dictionary<long,int> seen=new Dictionary<long,int>();
        }
        // The colour most of the bodywork has in the file: the friend's own paint takes its place.
        static Color FilePaint(Sheet sheet,byte[] data){
            var count=new Dictionary<Color,int>();var most=Color.clear;int top=0;
            var lod=sheet.lods[0];
            foreach(var piece in lod.submeshes){
                if(piece.slot!="paint")continue;
                for(int i=piece.vertexStart;i<piece.vertexStart+piece.vertexCount;i++){
                    int at=lod.vertexOffset+(i*Stride+8)*4;
                    var c=new Color(BitConverter.ToSingle(data,at),BitConverter.ToSingle(data,at+4),BitConverter.ToSingle(data,at+8));
                    count.TryGetValue(c,out int n);count[c]=++n;
                    if(n>top){top=n;most=c;}
                }
            }
            return most;
        }
        // Read by the probe: the paint as it stands in the palette on the graphics card.
        int paintCell=-1;
        internal Color32 PaintNow(){
            var small=RenderTexture.GetTemporary(Entries,1,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var was=RenderTexture.active;Graphics.Blit(colours,small);RenderTexture.active=small;
            var t=new Texture2D(Entries,1,TextureFormat.RGBA32,false);t.ReadPixels(new Rect(0,0,Entries,1),0,0);
            var c=paintCell<0?default(Color32):t.GetPixels32()[paintCell];
            RenderTexture.active=was;RenderTexture.ReleaseTemporary(small);UnityEngine.Object.Destroy(t);
            return c;
        }
        // Optional near-cabin extension. Per-corner UVs keep seams off the shared body palette.
        // Three length-prefixed PNGs follow the UVs: base colour, tangent normal and URP mask.
        void LoadCabin(byte[] data,int at){
            Texture2D Read(string label,bool linear){
                int size=BitConverter.ToInt32(data,at);at+=4;
                if(size<=0||size>data.Length-at)throw new InvalidDataException("incomplete "+label);
                var bytes=new byte[size];Buffer.BlockCopy(data,at,bytes,0,size);at+=size;
                var map=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){
                    name=name+" "+label,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
                if(!ImageConversion.LoadImage(map,bytes,true)){
                    UnityEngine.Object.Destroy(map);throw new InvalidDataException("invalid "+label);
                }
                return map;
            }
            hide=Read("cabin colour",false);
            grain=Read("cabin normal",true);
            polish=Read("cabin finish",true);
            upholstery=Valley.NewMaterial("FabricLit");
            upholstery.name=name+" interior";
            upholstery.SetColor("_BaseColor",Color.white);
            upholstery.SetTexture("_BaseMap",hide);
            upholstery.SetTexture("_BumpMap",grain);
            upholstery.SetFloat("_BumpScale",1);
            upholstery.EnableKeyword("_NORMALMAP");
            upholstery.EnableKeyword("_METALLICSPECGLOSSMAP");
            upholstery.EnableKeyword("_OCCLUSIONMAP");
            upholstery.SetTexture("_MetallicGlossMap",polish);
            upholstery.SetTexture("_OcclusionMap",polish);
            upholstery.SetFloat("_OcclusionStrength",1);
            upholstery.SetFloat("_Smoothness",1);
        }

        void Build(Sheet sheet,byte[] data,Color paint){
            // In linear light, like the colours in the file. Darker shades of the paint stay darker by the same share.
            Color own=FilePaint(sheet,data),mine=paint.linear;
            var tint=new Color(mine.r/Mathf.Max(own.r,.0005f),mine.g/Mathf.Max(own.g,.0005f),mine.b/Mathf.Max(own.b,.0005f));
            bool pearl=mine.grayscale>.5f;           // white paint: pearl, not metal, which would turn it grey
            var parts=new Dictionary<string,Part>();
            foreach(var p in sheet.parts)parts[p.name]=p;
            for(int i=0;i<4;i++)hubs[i]=V(parts[wheelNames[i]].pivot);
            if(parts.TryGetValue("steering",out var wheel)){steeringAt=V(wheel.pivot);if(wheel.axis?.Length==3)steeringAxis=V(wheel.axis).normalized;}
            for(int i=0;i<3;i++)if(parts.TryGetValue("door_"+doorNames[i],out var door)){
                hinge[i]=V(door.pivot);hingeAngle[i]=-door.openAngle;      // the swapped space turns the other way
                if(door.axis?.Length==3)hingeAxis[i]=V(door.axis);
            }
            var stops=new List<Vector3>();
            foreach(var l in sheet.lamps)if(l.kind=="brake")stops.Add(V(l.point));
            var baseCells=new Color32[Entries];var mask=new Color32[Entries];var light=new Color32[Entries];var coat18=new Color32[Entries];
            var palette=new Dictionary<(string,int),int>();
            var dust=new Color(.36f,.32f,.27f);
            int Cell(string slot,Color c,float dirt){
                bool main=slot=="paint"&&dirt<.01f&&Mathf.Abs(c.r-own.r)+Mathf.Abs(c.g-own.g)+Mathf.Abs(c.b-own.b)<.001f;
                if(slot=="paint")c=new Color(c.r*tint.r,c.g*tint.g,c.b*tint.b,c.a);
                c=Color.Lerp(c,dust,Mathf.Clamp01(dirt)*.55f);
                int Q(float v)=>Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(Mathf.Clamp01(v))*63),0,63);
                int r=Q(c.r),g=Q(c.g),b=Q(c.b);
                if(palette.TryGetValue((slot,r<<12|g<<6|b),out int at))return at;
                if(palette.Count>=Entries){
                    int best=0,least=int.MaxValue;
                    foreach(var e in palette){
                        if(e.Key.Item1!=slot)continue;
                        int k=e.Key.Item2,dr=(k>>12)-r,dg=(k>>6&63)-g,db=(k&63)-b,d=dr*dr+dg*dg+db*db;
                        if(d<least){least=d;best=e.Value;}
                    }
                    return best;
                }
                at=palette.Count;palette[(slot,r<<12|g<<6|b)]=at;
                if(main&&paintCell<0)paintCell=at;
                if(slot=="glass_band"){int g3=(r+g+b)/9;r=(r+6*g3)/8;g=(g+6*g3)/8;b=(b+6*g3)/8;}     // a dark strip, only just blue
                baseCells[at]=new Color32((byte)(r*255/63),(byte)(g*255/63),(byte)(b*255/63),(byte)(slot=="glass"?14:slot=="glass_dark"?70:slot=="glass_band"?105:255));
                var f=Finish(slot);
                if(slot=="paint"&&pearl)f.metal=.1f;
                // Dust takes the shine off.
                if(slot=="paint")coat18[at]=new Color32((byte)(204*(1-.8f*Mathf.Clamp01(dirt))),242,0,255);
                mask[at]=new Color32((byte)(f.metal*255*(1-dirt)),255,0,(byte)(f.smooth*255*(1-.6f*Mathf.Clamp01(dirt))));
                var s=Shine(slot,c);
                light[at]=new Color(Mathf.LinearToGammaSpace(s.r),Mathf.LinearToGammaSpace(s.g),Mathf.LinearToGammaSpace(s.b),1);
                return at;
            }
            levels=new Level[sheet.lods.Length];
            if(sheet.lodDistances?.Length>=levels.Length)reach=sheet.lodDistances;
            int triangles=0,trimFaces=0;
            if(sheet.trimOffset>0)LoadCabin(data,checked(sheet.trimOffset+sheet.lods[0].indexCount*4));
            for(int q=0;q<levels.Length;q++){
                var lod=sheet.lods[q];
                var v=new float[lod.vertexCount*Stride];Buffer.BlockCopy(data,lod.vertexOffset,v,0,v.Length*4);
                var ids=new int[lod.indexCount];Buffer.BlockCopy(data,lod.indexOffset,ids,0,ids.Length*4);
                var made=new Builder[(int)Group.Count];
                foreach(var piece in lod.submeshes){
                    // The clear covers over the lamps would only grey them.
                    if(piece.slot=="lens"||piece.slot=="clear")continue;
                    var part=parts[piece.part];var pivot=V(part.pivot);
                    for(int t=piece.indexStart;t<piece.indexStart+piece.indexCount;t+=3){
                        Color c=default;float dirt=0,x=0,y=0,z=0;
                        for(int k=0;k<3;k++){int i=ids[t+k]*Stride;c+=new Color(v[i+8],v[i+9],v[i+10])/3;dirt+=v[i+11]/3;x+=v[i]/3;y+=v[i+2]/3;z+=v[i+1]/3;}
                        var group=Where(piece,part,q,x+pivot.x,y+pivot.y,z+pivot.z,stops);
                        bool turns=group>=Group.Steering;      // these stay about their own pivot
                        int door=group>=Group.Pane0?group-Group.Pane0:group>=Group.Door0?group-Group.Door0:-1;
                        int uvAt=sheet.trimOffset+t*4;
                        bool mapped=q==0&&upholstery!=null&&BitConverter.ToUInt16(data,uvAt)!=0;
                        if(mapped){
                            group=door<0?Group.Cabin:Group.Trim0+door;
                            trimFaces++;
                        }
                        int cell=mapped?0:Cell(piece.slot,c,dirt);
                        var b=made[(int)group]??=new Builder();
                        // Swapping two axes mirrors the space: the corners go the other way round, or every face looks inward.
                        for(int turn=0;turn<3;turn++){
                            int k=turn==0?0:3-turn;
                            uint coord=mapped?BitConverter.ToUInt32(data,uvAt+k*4):0;
                            long key=mapped?((long)ids[t+k]<<32)|coord:(long)ids[t+k]*Entries+cell;
                            if(!b.seen.TryGetValue(key,out int at)){
                                int i=ids[t+k]*Stride;
                                b.seen[key]=at=b.p.Count;
                                var p=new Vector3(v[i],v[i+2],v[i+1]);
                                b.p.Add(door>=0?p+pivot-hinge[door]:turns?p:p+pivot);b.n.Add(new Vector3(v[i+3],v[i+5],v[i+4]));
                                b.uv.Add(mapped?new Vector2((coord&65535)/65535f,(coord>>16)/65535f)
                                               :new Vector2((cell+.5f)/Entries,.5f));
                            }
                            b.ids.Add(at);
                        }
                        if(q==0)triangles++;
                    }
                }
                levels[q]=new Level();
                for(int g=0;g<made.Length;g++){
                    var b=made[g];if(b==null)continue;
                    var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=name+" "+q+" "+(Group)g};
                    if(b.p.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
                    mesh.SetVertices(b.p);mesh.SetNormals(b.n);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.ids,0,true);
                    if(g==(int)Group.Cabin||g>=(int)Group.Trim0)mesh.RecalculateTangents();
                    mesh.UploadMeshData(true);levels[q].mesh[g]=mesh;
                }
            }
            Texture2D Table(Color32[] cells,bool linear){
                var t=new Texture2D(Entries,1,TextureFormat.RGBA32,false,linear){name=name+" palette",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                t.SetPixels32(cells);t.Apply(false,true);return t;
            }
            colours=Table(baseCells,false);finish=Table(mask,true);glow=Table(light,false);
            var template=Resources.Load<Material>("AutoFinish");
            Material Make(Material from){
                var m=new Material(from);
                m.SetTexture("_BaseMap",colours);m.SetTexture("_MetallicGlossMap",finish);m.SetTexture("_OcclusionMap",finish);m.SetTexture("_EmissionMap",glow);LitGlow.Set(m,Color.black);
                return m;
            }
            clear=TownPane.Clear();
            clear.SetFloat("_Cull",0);
            clear.SetColor("_BaseColor",Color.white);
            clear.SetTexture("_BaseMap",colours);
            // The body has the clear coat of the town's cars (Complex Lit), where the palette says it is paint.
            coats18=Table(coat18,true);
            plain=Make(Resources.Load<Material>("FleetPaint"));plain.SetTexture("_ClearCoatMap",coats18);
            running=Make(template);brake=Make(template);left=Make(template);right=Make(template);
            about=$"{triangles} triangles near, {palette.Count} colours";
            if(upholstery!=null)about+=$", {trimFaces} textured cabin faces, {hide.width}px";
        }

        // ------------------------------------------------------------ drawing
        static void Glow(Material m,float level){LitGlow.Set(m,Color.white*level);}
        public void Draw(Camera cam,Plane[] planes,Material glass){
            submitted=0;
            if(!shown){had=leant=false;return;}
            if(!had){was=pose;travelWas=travel;steerWas=steer;had=true;}
            Vector3 at=pose.GetColumn(3);
            // The town's car glass is made to be seen from outside. With the eye in the cabin the panes are clear.
            var eye=pose.inverse.MultiplyPoint3x4(cam.transform.position);
            if(Mathf.Abs(eye.x)<.95f&&eye.y>.5f&&eye.y<1.9f&&eye.z>-2.2f&&eye.z<1.3f)glass=clear;
            float d=Vector3.Distance(cam.transform.position,at);
            if(d<reach[reach.Length-1]&&GeometryUtility.TestPlanesAABB(planes,new Bounds(at+Vector3.up*.85f,new Vector3(7,4,7)))){
                // The lamps are set only when they change.
                float run=night>.12f?6200:0;
                if(run!=runningNow)Glow(running,runningNow=run);
                int b=braking?2:night>.12f?1:0;
                if(b!=brakeNow){brakeNow=b;Glow(brake,b==2?68000:b==1?6200:0);}
                if((blinkLeft?1:0)!=leftNow){leftNow=blinkLeft?1:0;Glow(left,leftNow*6200);}
                if((blinkRight?1:0)!=rightNow){rightNow=blinkRight?1:0;Glow(right,rightNow*6200);}
                int q=inside||d<reach[0]?0:d<reach[1]?1:2;
                q=Mathf.Min(q,levels.Length-1);
                var set=levels[q].mesh;
                bool cast=q<2;
                Matrix4x4 body=inside?pose:motion.Body(in pose);
                if(!leant){bodyWas=body;leant=true;}
                Put(set[(int)Group.Body],plain,cast,body,bodyWas);
                Put(set[(int)Group.Inside],plain,false,body,bodyWas);
                Put(set[(int)Group.Cabin],upholstery,false,body,bodyWas);
                Put(set[(int)Group.Running],running,false,body,bodyWas);
                Put(set[(int)Group.Brake],brake,false,body,bodyWas);
                Put(set[(int)Group.Left],left,false,body,bodyWas);
                Put(set[(int)Group.Right],right,false,body,bodyWas);
                if(set[(int)Group.Steering]!=null){
                    var turn=Matrix4x4.TRS(steeringAt,Quaternion.AngleAxis(wheelTurn,steeringAxis),Vector3.one);
                    Put(set[(int)Group.Steering],plain,false,body*turn,bodyWas*turn);
                }
                for(int i=0;i<4;i++){
                    Quaternion lead=i<2?Quaternion.AngleAxis(steer,Vector3.up):Quaternion.identity,leadWas=i<2?Quaternion.AngleAxis(steerWas,Vector3.up):Quaternion.identity;
                    var roll=Quaternion.AngleAxis(travel/radius*Mathf.Rad2Deg,Vector3.right);var rollWas=Quaternion.AngleAxis(travelWas/radius*Mathf.Rad2Deg,Vector3.right);
                    Put(set[(int)Group.Wheel0+i],plain,cast,pose*Matrix4x4.TRS(hubs[i],lead*roll,Vector3.one),was*Matrix4x4.TRS(hubs[i],leadWas*rollWas,Vector3.one));
                    Put(set[(int)Group.Hub0+i],plain,false,pose*Matrix4x4.TRS(hubs[i],lead,Vector3.one),was*Matrix4x4.TRS(hubs[i],leadWas,Vector3.one));
                }
                for(int i=0;i<3;i++){
                    var swing=Matrix4x4.TRS(hinge[i],Quaternion.AngleAxis(hingeAngle[i]*open[i],hingeAxis[i]),Vector3.one);
                    var swung=Matrix4x4.TRS(hinge[i],Quaternion.AngleAxis(hingeAngle[i]*openWas[i],hingeAxis[i]),Vector3.one);
                    Put(set[(int)Group.Door0+i],plain,cast,body*swing,bodyWas*swung);
                    Put(set[(int)Group.Trim0+i],upholstery,false,body*swing,bodyWas*swung);
                    Pane(set[(int)Group.Pane0+i],glass,body*swing);
                }
                Pane(set[(int)Group.Glass],glass,body);
                if(!driverWindowDown)Pane(set[(int)Group.DriverPane],glass,body);
            }
            bodyWas=inside?pose:motion.Body(in pose);was=pose;travelWas=travel;steerWas=steer;
            for(int i=0;i<3;i++)openWas[i]=open[i];
        }
        void Pane(Mesh mesh,Material glass,in Matrix4x4 now){
            if(mesh==null||glass==null)return;
            Graphics.RenderMesh(new RenderParams(glass){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true},mesh,0,now);submitted++;
        }
        void Put(Mesh mesh,Material material,bool shadows,in Matrix4x4 now,in Matrix4x4 before){
            if(mesh==null)return;
            Graphics.RenderMesh(new RenderParams(material){shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,
                motionVectorMode=MotionVectorGenerationMode.Object},mesh,0,now,before);
            submitted++;
        }
        public void Release(){
            if(levels!=null)foreach(var l in levels)if(l!=null)foreach(var m in l.mesh)if(m!=null)UnityEngine.Object.Destroy(m);
            foreach(var m in new UnityEngine.Object[]{plain,running,brake,left,right,clear,upholstery,hide,grain,polish,colours,finish,glow,coats18})if(m!=null)UnityEngine.Object.Destroy(m);
            levels=null;
        }
    }

    public sealed partial class Neighborhood
    {
        internal Model14 model14;               // the one that is drawn this frame, null for none
        partial void ErrandsDraw(Camera cam){if(model14!=null)model14.Draw(cam,Frustum,fleet.WindowMaterial);}
        sealed partial class StreetFleet {
            // The dark patch under a car that is drawn elsewhere.
            public void Under14(in Matrix4x4 pose,Body14 b)=>contact.Add(pose*Matrix4x4.TRS(new Vector3(0,.042f,0),Quaternion.identity,new Vector3(b.width*.5f,1,b.length*.5f)));
        }
    }
    public sealed partial class Homecoming
    {
        readonly Dictionary<string,Model14> models14=new Dictionary<string,Model14>();
        // The door the player uses: 0 front right, 1 rear right, 2 rear left. Out, a moment, and shut again.
        int doorSide14=-1;float doorTime14=9;
        const float DoorLong14=1.35f;
        float Swing14=>Mathf.SmoothStep(0,1,doorTime14/.42f)*(1-Mathf.SmoothStep(0,1,(doorTime14-.78f)/(DoorLong14-.78f)));
        void Swing14Start(int side){doorSide14=side;doorTime14=0;if(rideCar14!=null)rideCar14.holdFor=Mathf.Max(rideCar14.holdFor,DoorLong14+.1f);}
        // Two friends may drive the same car in different colours.
        static string ModelKey14(Body14 b,Friends14.Friend14 f)=>b.name+" "+ColorUtility.ToHtmlStringRGB(f.paint);
        int modelFor14;string modelKey14;
        void ModelStart14(){
            foreach(var f in Friends14.All){
                var b=Body14.Named(f.drives.car);
                if(b==null||models14.ContainsKey(ModelKey14(b,f)))continue;
                var m=models14[ModelKey14(b,f)]=Model14.Load(b,f.paint);
                if(m!=null)Debug.Log("AMHERST phone14 model "+b.name+": "+m.about);
            }
        }
        void ModelDispose14(){foreach(var m in models14.Values)m?.Release();models14.Clear();town.model14=null;}
        // Asked while the cars of this frame are gathered. True when the friend's car draws itself.
        bool plainCar14;                        // for the test: the town's own body instead, to tell what the model costs
        bool ModelOwn14(Neighbor car,in Matrix4x4 pose){
            if(plainCar14||!car.ride14||car!=rideCar14||car.color>=0)return false;
            // By the car's own paint, not by who is called: a car that is only leaving keeps its colour.
            if(modelFor14!=car.color){modelFor14=car.color;modelKey14=ModelKey14(body14,Friends14.All[-1-car.color]);}
            if(!models14.TryGetValue(modelKey14,out var m)||m==null)return false;
            Blink14(out m.blinkRight,out m.blinkLeft);
            m.driverWindowDown=driverId14==Danny14;
            m.shown=true;m.inside=aboard14;m.pose=pose;m.motion.Step(in pose,body14.wheelbase,Valley.Dt);m.travel=car.traveled;m.braking=car.braking;
            m.night=Mathf.Max(Valley.Night,Valley.Rain>.3f?.45f:0);
            m.wheelTurn=wheelTurn14;m.steer=Mathf.Clamp(wheelTurn14*.36f,-32,32);
            for(int i=0;i<3;i++)m.open[i]=i==doorSide14?Swing14:0;
            town.model14=m;return true;
        }
    }
}
