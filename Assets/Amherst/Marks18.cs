using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug=UnityEngine.Debug;

// Marks on the ground as URP decals (workspace issue 117): the arrows, stop bars, wheelchair marks, sealed cracks and
// oil of the parking lots, the marks of the two school drives, the stains, patches, drains and manholes of downtown
// (invented by the generator of issue 47, not surveyed), and the skid marks of the player's car.
// All marks share one sheet and one shader. tools/marks18.py draws the sheet and writes marks18.bin.
// The decal feature in TownRenderer.asset uses the screen space technique. The other one, DBuffer, needs up to three
// more full size targets, which the memory of an Apple chip is spared here, and every lit shader would read them.
// Lane lines, bay lines and the crosswalks in paint.bin stay meshes until their cost as decals has been measured.
namespace Amherst
{
    sealed class Marks18:MonoBehaviour
    {
        // First tiles on the sheet and how many there are of each, in the order of tools/marks18.py.
        const int Oil=0,Oils=8,Crack=20,Cracks=6,Arrow=28,Arrows=2,Bar=30,Bars=2,Access=32,Tyre=38;
        const int Patches=0,Stains=1,Paint=2,Tyres=3,Layers=4;       // drawn in this order, one material each
        // A decal is a thin box in the ground. It ends below the bumpers and the ankles, and what stands
        // steeper than the ground fades out, so nothing lands on cars or people.
        const float Above=.06f,Depth=.3f;
        const float Span=32,Piece=4.5f;                              // squares of the map, longest piece of a crack
        const int Ring=512;                                          // pieces of skid mark, the oldest goes first
        const float Longest=1.5f;                                    // metres of one of them

        struct Tile{public Vector2 scale,bias;public float far;public byte layer;}
        struct Mark{public byte tile;public Vector2 p;public float a,w,l;}
        sealed class Square{
            public Vector2Int key;public float far,distance;
            public readonly List<Mark> marks=new List<Mark>();
            public readonly List<DecalProjector> up=new List<DecalProjector>();
            public int at;public bool standing;
        }
        struct Skid{public DecalProjector decal;public float born,strength;}
        struct Wheel{public bool live;public Vector3 from,last,along;public float half,strength;public int kind,slot;}

        static Marks18 live;
        internal static bool Live=>live;
        internal static void Stain80(DecalProjector decal,int index,bool track){
            var tile=live.tiles[track?Tyre:Oil+index%Oils];
            decal.uvScale=tile.scale;decal.uvBias=tile.bias;
            decal.startAngleFade=Steep(40);decal.endAngleFade=Steep(65);
        }

        WorldData data;
        Tile[] tiles;
        readonly Material[] inks=new Material[Layers];
        // The squares of the map, apart for each distance the marks are seen from.
        readonly Dictionary<float,Dictionary<Vector2Int,Square>> fields=new Dictionary<float,Dictionary<Vector2Int,Square>>();
        readonly List<Square> standing=new List<Square>(),pending=new List<Square>();
        readonly Stack<DecalProjector> spare=new Stack<DecalProjector>();
        readonly Skid[] skids=new Skid[Ring];
        readonly Wheel[] wheels=new Wheel[4*(1+Net16.Net16Session.MaxPeers)];
        int nextSkid,sweep,made;
        bool shown;
        Vector3 seen=new Vector3(1e9f,0,0);
        DecalProjector first;

        // ---------------------------------------------------------------- loading
        internal static void Begin(Transform town,WorldData data,Lots10 lots){
            try{
                var ink=Resources.Load<Material>("Marks18/Marks18Look");
                var path=Path.Combine(Application.streamingAssetsPath,"Amherst","marks18.bin");
                if(!ink){Debug.LogError("AMHERST marks18 missing decal material Marks18/Marks18Look");return;}
                if(!ink.shader||!ink.shader.isSupported){Debug.LogError("AMHERST marks18 needs a supported decal shader");return;}
                if(!File.Exists(path)){Debug.LogError("AMHERST marks18 missing marks18.bin");return;}
                // Without the picture every mark is a solid white shape.
                if(!ink.GetTexture("_BaseMap")){Debug.LogError("AMHERST marks18 material without its picture");return;}
                if(!Feature()){Debug.LogError("AMHERST marks18 needs an active URP Decal Renderer Feature");return;}
                var go=new GameObject("Marks on the ground");go.transform.SetParent(town,false);
                var marks=go.AddComponent<Marks18>();marks.data=data;
                int own=marks.Read(File.ReadAllBytes(path)),ours=lots==null?0:marks.Adopt(lots);
                for(int i=0;i<Layers;i++){
                    marks.inks[i]=new Material(ink){name="Marks "+i,enableInstancing=true};
                    marks.inks[i].SetFloat("_DrawOrder",i);
                }
                // An invisible one that is always drawn: the shader is made ready while the town loads and not at the
                // first skid mark. All layers have the same shader and state.
                marks.first=marks.Take();
                marks.Put(marks.first,Oil,Vector3.zero,Vector3.forward,Vector3.up,1,1,Depth,0,1000);
                // A long slide must never build projectors on the driving thread.
                for(int i=0;i<Ring;i++)marks.skids[i].decal=marks.Take(true);
                live=marks;
                Debug.Log($"AMHERST marks18 ready: {own} marks of downtown and the schools, {ours} of the parking lots");
            }catch(Exception e){Debug.LogError("AMHERST marks18 disabled: "+e.Message);}
        }
        static bool Feature(){
            if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe))return false;
            foreach(var renderer in pipe.rendererDataList)
                if(renderer&&renderer.TryGetRendererFeature<DecalRendererFeature>(out var feature)&&feature.isActive)return true;
            return false;
        }
        int Read(byte[] raw){
            using var r=new BinaryReader(new MemoryStream(raw));
            if(r.ReadUInt32()!=0x314b524d)throw new InvalidDataException("Expected MRK1");
            tiles=new Tile[r.ReadInt32()];int n=r.ReadInt32();
            if(tiles.Length!=Tyre+3)throw new InvalidDataException("marks18.bin belongs to another sheet");
            for(int i=0;i<tiles.Length;i++)
                tiles[i]=new Tile{scale=new Vector2(r.ReadSingle(),r.ReadSingle()),bias=new Vector2(r.ReadSingle(),r.ReadSingle()),
                    far=r.ReadSingle(),layer=r.ReadByte()};
            for(int i=0;i<n;i++)
                Add(r.ReadByte(),new Vector2(r.ReadSingle(),r.ReadSingle()),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            return n;
        }
        // The marks of the parking lots. Their bay lines stay in the mesh of the tile.
        int Adopt(Lots10 lots){
            int n=0;
            foreach(var r in lots.records){
                float chance=Valley.Hash01(r.p.x,r.p.y,18);
                switch(r.kind){
                    case Lots10.Kind.Arrow:Add(Arrow+(int)(chance*Arrows),r.p,r.a,r.c,r.b);break;
                    case Lots10.Kind.StopBar:Add(Bar+(int)(chance*Bars),r.p,r.a,r.c,r.b);break;
                    case Lots10.Kind.Access:Add(Access,r.p,r.a,1.2f,1.2f);break;
                    case Lots10.Kind.Seal when r.v>=200:
                        float size=.42f+.34f*Valley.Hash01(r.p.x,r.p.y,1);
                        Add(Oil+(int)(chance*Oils),r.p,Mathf.PI*2*Valley.Hash01(r.p.x,r.p.y,2),size,size*1.2f);break;
                    case Lots10.Kind.Seal:
                        int parts=Mathf.Max(1,Mathf.CeilToInt(r.b/Piece));
                        for(int i=0;i<parts;i++)
                            Add(Crack+((int)(chance*Cracks)+i)%Cracks,r.p+Lots10.U(r.a)*(r.b*((i+.5f)/parts-.5f)),r.a,.25f,r.b/parts);
                        break;
                    default:continue;
                }
                n++;
            }
            return n;
        }
        // a: angle in the map of the direction that is up on the sheet, l metres along it and w across.
        void Add(int tile,Vector2 p,float a,float w,float l){
            float far=tiles[tile].far;
            if(!fields.TryGetValue(far,out var field))fields[far]=field=new Dictionary<Vector2Int,Square>();
            var key=new Vector2Int(Mathf.FloorToInt(p.x/Span),Mathf.FloorToInt(p.y/Span));
            if(!field.TryGetValue(key,out var square))field[key]=square=new Square{key=key,far=far};
            square.marks.Add(new Mark{tile=(byte)tile,p=p,a=a,w=w,l=l});
        }
        // Only test the two nearby decal grids that contain covers and paint.
        internal static int Contact83(Vector2 at){
            if(!live)return 0;
            int x=Mathf.FloorToInt(at.x/Span),y=Mathf.FloorToInt(at.y/Span);
            for(int layer=0;layer<2;layer++){
                if(!live.fields.TryGetValue(layer==0?95:150,out var field))continue;
                int nx=Mathf.RoundToInt(at.x/Span),ny=Mathf.RoundToInt(at.y/Span);
                int x1=Mathf.Abs(at.x-nx*Span)<4?2*nx-x-1:x;
                int y1=Mathf.Abs(at.y-ny*Span)<4?2*ny-y-1:y;
                for(int i=Mathf.Min(x,x1);i<=Mathf.Max(x,x1);i++)
                for(int j=Mathf.Min(y,y1);j<=Mathf.Max(y,y1);j++){
                    if(!field.TryGetValue(new Vector2Int(i,j),out var square))continue;
                    foreach(var m in square.marks){
                        if(m.tile<26||m.tile>=Access)continue;
                        var delta=at-m.p;
                        if(delta.sqrMagnitude>16)continue;
                        var u=Lots10.U(m.a);
                        if(Mathf.Abs(Vector2.Dot(u,delta))<=m.l*.5f+.08f&&
                            Mathf.Abs(u.x*delta.y-u.y*delta.x)<=m.w*.5f+.08f)return m.tile<Arrow?1:2;
                    }
                }
            }
            return 0;
        }
        void OnDestroy(){
            if(live==this)live=null;
            foreach(var ink in inks)if(ink)Destroy(ink);
        }

        // ---------------------------------------------------------------- the decals round the eye
        // Marks stand up a few at a time, well before they can be seen. After a jump more time is allowed.
        internal static void Follow(Vector3 eye,float paint,float asphalt,Color damp){
            if(!live)return;
            live.Wet(paint,asphalt,damp);
            live.Step(eye);
            live.Age();
        }
        void Step(Vector3 eye){
            long began=Stopwatch.GetTimestamp();
            bool jumped=!shown||(eye-seen).sqrMagnitude>60*60;
            shown=true;
            if(jumped||(eye-seen).sqrMagnitude>5*5){seen=eye;Scan(new Vector2(eye.x,-eye.z));first.transform.position=eye;first.gameObject.SetActive(true);}
            double budget=jumped?8:.3;
            bool Time()=>(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency<budget;
            while(pending.Count>0&&Time()){
                var square=pending[pending.Count-1];
                while(square.at<square.marks.Count&&Time()){
                    var mark=square.marks[square.at++];
                    // Contact83 still needs the original surface records.
                    if(!BackLane.CastInMesh(mark.tile,mark.p))square.up.Add(Stand(mark));
                }
                if(square.at>=square.marks.Count)pending.RemoveAt(pending.Count-1);
            }
            // A few spare ones, so that a crowded street does not have to make them.
            if(pending.Count==0&&made<384+Ring)spare.Push(Take(true));
        }
        void Scan(Vector2 eye){
            float Away(Square s){
                float x=Mathf.Max(0,Mathf.Abs(eye.x-(s.key.x+.5f)*Span)-Span*.5f),y=Mathf.Max(0,Mathf.Abs(eye.y-(s.key.y+.5f)*Span)-Span*.5f);
                return Mathf.Sqrt(x*x+y*y);
            }
            for(int i=standing.Count-1;i>=0;i--){
                var s=standing[i];
                if(Away(s)<s.far+38)continue;
                Release(s);standing[i]=standing[standing.Count-1];standing.RemoveAt(standing.Count-1);
            }
            foreach(var field in fields){
                float reach=field.Key+22;
                int left=Mathf.FloorToInt((eye.x-reach)/Span),right=Mathf.FloorToInt((eye.x+reach)/Span);
                int top=Mathf.FloorToInt((eye.y-reach)/Span),bottom=Mathf.FloorToInt((eye.y+reach)/Span);
                for(int i=left;i<=right;i++)for(int j=top;j<=bottom;j++)
                    if(field.Value.TryGetValue(new Vector2Int(i,j),out var s)&&!s.standing&&Away(s)<reach){s.standing=true;standing.Add(s);}
            }
            pending.Clear();
            foreach(var s in standing)if(s.at<s.marks.Count){s.distance=Away(s);pending.Add(s);}
            pending.Sort(Nearest);
        }
        static readonly Comparison<Square> Nearest=(a,b)=>b.distance.CompareTo(a.distance);      // the nearest is last
        void Release(Square s){
            foreach(var decal in s.up){decal.gameObject.SetActive(false);spare.Push(decal);}
            s.up.Clear();s.at=0;s.standing=false;
        }
        DecalProjector Stand(in Mark m){
            Vector2 u=Lots10.U(m.a),w=new Vector2(-u.y,u.x);
            Vector3 middle=data.World(m.p);
            // The slope under the whole mark, and at least 80 cm of it.
            float half=Mathf.Max(m.l*.5f,.4f),side=Mathf.Max(m.w*.5f,.4f);
            Vector3 from=data.World(m.p-u*half),to=data.World(m.p+u*half);
            Vector3 along=to-from,across=data.World(m.p+w*side)-data.World(m.p-w*side);
            // Where the ground dips or bulges under a long mark, the box gets that much thicker.
            float ends=(from.y+to.y)*.5f,bend=Mathf.Abs(ends-middle.y);
            middle.y=Mathf.Max(middle.y,ends);
            var decal=Take();
            Put(decal,m.tile,middle,along,Vector3.Cross(along,across),m.w,m.l,Depth+bend,1,
                tiles[m.tile].far);
            return decal;
        }
        DecalProjector Take(bool fresh=false){
            if(!fresh&&spare.Count>0)return spare.Pop();
            made++;
            var go=new GameObject("Mark");
            go.SetActive(false);                                     // a decal without a material would show an error
            go.transform.SetParent(transform,false);
            var decal=go.AddComponent<DecalProjector>();
            decal.startAngleFade=Steep(40);decal.endAngleFade=Steep(65);decal.fadeScale=.75f;
            return decal;
        }
        // URP divides these two by 180 and compares them with ((1-cos)/2) squared, not with the angle itself.
        static float Steep(float degrees){float x=.5f-.5f*Mathf.Cos(degrees*Mathf.Deg2Rad);return 180*x*x;}
        // Every setter of a standing decal tells the renderer, so it lies down first and stands up once.
        void Put(DecalProjector decal,int tile,Vector3 at,Vector3 along,Vector3 normal,float w,float l,float depth,float strength,float far){
            var go=decal.gameObject;go.SetActive(false);
            normal=normal.normalized;
            decal.transform.SetPositionAndRotation(at+normal*Above,Quaternion.LookRotation(-normal,along));
            decal.material=inks[tiles[tile].layer];
            decal.uvScale=tiles[tile].scale;decal.uvBias=tiles[tile].bias;
            decal.pivot=new Vector3(0,0,depth*.5f);decal.size=new Vector3(w,l,depth);
            decal.fadeFactor=strength;decal.drawDistance=far;
            go.SetActive(true);
        }
        // Paint shines like the lane lines beside it, the rest like the asphalt it lies on, which also gets darker.
        float paintNow=-1,asphaltNow=-1;
        void Wet(float paint,float asphalt,Color damp){
            if(paint==paintNow&&asphalt==asphaltNow)return;
            paintNow=paint;asphaltNow=asphalt;
            for(int i=0;i<Layers;i++){
                inks[i].SetFloat("_Smoothness",i==Paint?paint:asphalt);
                inks[i].SetColor("_BaseColor",i==Paint?Color.white:damp);
            }
        }

        // ---------------------------------------------------------------- skid marks
        // Called at the physics rate for a sliding wheel. The newest piece grows with the wheel; a new one begins when
        // the wheel turns off, or slides harder, or the piece is long enough. kind: 0 asphalt, 1 grass, 2 other ground.
        internal static bool Slide(int wheel,Vector3 at,Vector3 normal,float half,int kind,float strength){
            int before=live.nextSkid;
            live.Lay(ref live.wheels[wheel],at,normal,half,kind,Mathf.Clamp01(strength));
            return before!=live.nextSkid;
        }
        internal static void Lift(int wheel){if(live)live.wheels[wheel].live=false;}
        void Lay(ref Wheel w,Vector3 at,Vector3 normal,float half,int kind,float strength){
            var step=at-w.last;
            if(!w.live||step.sqrMagnitude>4){w=new Wheel{live=true,from=at,last=at,slot=-1};return;}
            float far=step.magnitude;
            if(far<(w.slot<0?.3f:.15f))return;
            if(w.slot>=0&&(kind!=w.kind||(at-w.from).sqrMagnitude>Longest*Longest||Vector3.Dot(step/far,w.along)<.9945f
                ||Mathf.Abs(half-w.half)>.025f||Mathf.Abs(strength-w.strength)>.15f)){w.from=w.last;w.slot=-1;}
            var whole=at-w.from;float length=whole.magnitude;
            if(length<.05f)return;
            w.along=whole/length;w.last=at;
            var middle=(at+w.from)*.5f;
            if(w.slot<0){
                w.slot=nextSkid;nextSkid=(nextSkid+1)%Ring;
                w.kind=kind;w.half=half;w.strength=strength;
                ref var skid=ref skids[w.slot];
                skid.strength=strength;skid.born=Valley.Time;
                int tile=Tyre+kind;
                Put(skid.decal,tile,middle,w.along,normal,half*2,length+.02f,Depth,strength,tiles[tile].far);
            }else{
                ref var skid=ref skids[w.slot];
                skid.born=Valley.Time;
                normal=normal.normalized;
                skid.decal.transform.SetPositionAndRotation(middle+normal*Above,Quaternion.LookRotation(-normal,w.along));
                skid.decal.size=new Vector3(half*2,length+.02f,Depth);
            }
        }
        // They fade a minute after they were laid and are gone 90 seconds later, as before. A few are looked at each frame.
        void Age(){
            for(int k=0;k<24;k++){
                sweep=(sweep+1)%Ring;
                ref var skid=ref skids[sweep];
                if(!skid.decal||!skid.decal.gameObject.activeSelf)continue;
                float now=skid.strength*Mathf.SmoothStep(1,0,(Valley.Time-skid.born-60)/90);
                if(now<=.004f)skid.decal.gameObject.SetActive(false);
                else if(Mathf.Abs(now-skid.decal.fadeFactor)>.015f)skid.decal.fadeFactor=now;
            }
        }
    }
    public sealed partial class Neighborhood
    {
        bool triedMarks18;
        // Once a frame, from Lots10Draw.
        void FollowMarks18(Vector3 eye){
            Quality39();
            if(!triedMarks18){triedMarks18=true;Marks18.Begin(transform,Data,Lots10Data());}
            Marks18.Follow(eye,stripeFinish.GetFloat("_Smoothness"),asphaltWork.GetFloat("_Smoothness"),asphaltWork.GetColor("_BaseColor"));
        }
    }
}
