using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using static Amherst.WorldData;

namespace Amherst
{
    // All directions in this data are geographic (east, south) vectors.
    public sealed partial class Streets
    {
        // Sampled along eastings through the Main Street bend. The
        // geographic node graph is independent of the painted lane axes.
        Vector3[] mainGuide;
        public float MainLane(float x,bool east,bool turn){
            float t=Mathf.Clamp(x+399,0,mainGuide.Length-1);
            int i=Mathf.Min((int)t,mainGuide.Length-2);
            var lanes=Vector3.LerpUnclamped(mainGuide[i],mainGuide[i+1],t-i);
            if(east)return lanes.y;
            // Change into the left pocket before the solid white line.
            return turn?Mathf.Lerp(lanes.x,lanes.z,Mathf.SmoothStep(0,1,(-x-318)/36)):lanes.x;
        }
        // The loading pass assigns crossing rectangles to the inbound
        // controls by OSM source id. The axes are in survey coordinates.
        public readonly struct CrossingHold {
            readonly Vector2 center,along,half;
            internal CrossingHold(JArray row){
                center=ReadPair(row,0);
                float slope=(float)row[2];
                along=new Vector2(1,slope).normalized;
                half=ReadPair(row,3);
            }
            public bool Contains(Vector2 person){
                var d=person-center;
                return Mathf.Abs(Vector2.Dot(d,along))<=half.x&&
                       Mathf.Abs(d.y*along.x-d.x*along.y)<=half.y;
            }
        }
        public class Approach{
            public CrossingHold[] crossings;
            public bool Occupied(Vector2 person){
                if(crossings!=null)foreach(var c in crossings)if(c.Contains(person))return true;
                return false;
            }
            public Vector2 point,forward;
            public Vector2? companion;
            public int kind,group,phase,road;
            public long source;
            public float width,span,reach;
            public bool allWay;
            public Cycle cycle;
            public int Aspect(float clock){
                if(kind!=3||cycle!=null&&cycle.Hold(ref clock))return 0;
                float elapsed=Mathf.Repeat(clock+group*4.71f-phase*19,38);
                return elapsed<14.5f?2:elapsed<18?1:0;
            }
        }
        public class District{
            public int offset,length;
            public readonly List<Station> buttons=new List<Station>();
            public readonly List<Approach> bars=new List<Approach>();
            public readonly List<JArray> streets=new List<JArray>(),limits=new List<JArray>(),oneWay=new List<JArray>();
        }
        readonly Dictionary<Vector2Int,District> network=new Dictionary<Vector2Int,District>();
        readonly string file;
        public int[] direction,lanes,limit;
        public float[][] pavement;
        readonly Dictionary<int,float[][]> zones=new Dictionary<int,float[][]>();
        public int Speed(int road,Vector2 position,Vector2 heading){
            if(!zones.TryGetValue(road,out var samples))return limit[road];
            float best=30*30;
            int result=limit[road];
            foreach(var s in samples){
                float x=s[0]-position.x,z=s[1]-position.y;
                float d=x*x+z*z;
                if(d>=best)continue;
                best=d;
                result=(int)s[s[2]*heading.x+s[3]*heading.y>=0?4:5];
            }
            return result;
        }
        readonly Footprint pond;
        // Nine 144 m tiles share one extra row and column of terrain nodes.
        // Compute exact polygon distances on the world loader thread. Reuse
        // them for wheel, terrain, shrub and grass samples on the 3 m grid.
        const int BankX=-432,BankZ=-3168,BankSide=145;
        readonly float[] distanceGrid=new float[BankSide*BankSide];
        public float ShoreNode(int x,int z){
            int i=x-BankX,j=z-BankZ;
            if((uint)i>432||(uint)j>432||i%3!=0||j%3!=0)
                return WaterDepth(new Vector2(x,z));
            return distanceGrid[i/3+(j/3)*BankSide];
        }
        public bool Pond(Vector2 p)=>pond.Contains(p,0);
        public float WaterDepth(Vector2 p){
            float nearest=35f*35f;
            for(int j=pond.poly.Length-1,k=0;k<pond.poly.Length;j=k++){
                Vector2 a=pond.poly[j],v=pond.poly[k]-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/Mathf.Max(.0001f,v.sqrMagnitude));
                nearest=Mathf.Min(nearest,(a+t*v-p).sqrMagnitude);
            }
            return Mathf.Sqrt(nearest)*(Pond(p)?1:-1);
        }
        // Form a gently sloping bank on both sides of the waterline. The
        // collision field shares this transition with the visible sand.
        // Interleaved terrain heights and signed distances to Campus Pond.
        readonly float[] college=new float[97*145*2];
        public float CampusDepth(int x,int z)=>college[((x+1152)/3+97*((z+144)/3))*2+1];
        readonly float[] mill=new float[115*45];
        // Local triangle heights for Jackson Trail and the Cushman Brook delta.
        readonly float[] inlet=new float[151*94];
        public float Bank(int x,int z,float y){
            if(x>=-1152&&x<=-864&&z>=-144&&z<=288)
                return college[((x+1152)/3+97*((z+144)/3))*2];
            if(x>=-486&&x<=-144&&z>=-2892&&z<=-2760){
                float grade=mill[(x+486)/3+115*((z+2892)/3)];
                if(grade!=0)return grade;
            }
            if(x>=-450&&x<=0&&z>=-3168&&z<=-2889){
                float grade=inlet[(x+450)/3+151*((z+3168)/3)];
                if(grade!=0)return grade;
            }
            if(x< -372||x> -9||z< -3141||z> -2811)return y;
            float d=ShoreNode(x,z);
            if(d< -28)return y;
            float beach=Mathf.SmoothStep(0,1,(x+214f)/15f)*Mathf.SmoothStep(0,1,(-134f-x)/14f)*Mathf.SmoothStep(0,1,(-2889f-z)/17f);
            float slope=Mathf.Lerp(.38f,.175f,beach);
            if(d>=0)return -28.96f-Mathf.Min(1.25f,d*slope);
            float u=(-d-1.5f)/Mathf.Lerp(2.7f,26.5f,beach);
            return Mathf.Lerp(-28.96f-d*slope,Mathf.Max(-28.89f,y),Mathf.SmoothStep(0,1,u));
        }
        public static Vector2 ReadPair(JArray a,int i)=>new Vector2((float)a[i],(float)a[i+1]);
        public District Get(Vector2Int key)=>network.TryGetValue(key,out var found)?found:null;
        public Streets(string root,string json){
            var yard=File.ReadAllBytes(Path.Combine(root,"college.bin"));
            if(yard.Length!=college.Length*4)throw new InvalidDataException("Campus survey grid");
            System.Buffer.BlockCopy(yard,0,college,0,yard.Length);
            var delta=File.ReadAllBytes(Path.Combine(root,"inlet.bin"));
            if(delta.Length!=inlet.Length*4)throw new InvalidDataException("Cushman Brook grid");
            System.Buffer.BlockCopy(delta,0,inlet,0,delta.Length);
            var channel=File.ReadAllBytes(Path.Combine(root,"mill.bin"));
            if(channel.Length!=mill.Length*4)throw new InvalidDataException("Mill River grid");
            System.Buffer.BlockCopy(channel,0,mill,0,channel.Length);
            file=Path.Combine(root,"paint.bin");
            rungs=PaintClean.Load(root);
            var rule=JObject.Parse(json);
            var shore=rule["pond"].ToObject<float[]>();
            pond=new Footprint{center=new Vector2(-190,-2976),half=new Vector2(176,160),cos=1,poly=new Vector2[shore.Length/2]};
            for(int i=0;i<shore.Length;i+=2)pond.poly[i/2]=new Vector2(shore[i],shore[i+1]);
            for(int j=0;j<BankSide;j++)for(int i=0;i<BankSide;i++)
                distanceGrid[j*BankSide+i]=WaterDepth(new Vector2(BankX+i*3,BankZ+j*3));
            foreach(JArray zone in rule["zones"])zones.Add((int)zone[0],zone[1].ToObject<float[][]>());
            var guides=(JArray)rule["mainGuide"];
            if(guides==null||guides.Count!=247)throw new InvalidDataException("Main Street guide");
            mainGuide=new Vector3[guides.Count];
            for(int i=0;i<guides.Count;i++){
                JToken row=guides[i];
                if((int)row[0]!=i-399)throw new InvalidDataException("Main Street station order");
                mainGuide[i]=new Vector3((float)row[1],(float)row[2],(float)row[3]);
            }
            var profile=(JArray)rule["profile"];
            pavement=new float[profile.Count][];direction=new int[profile.Count];lanes=new int[profile.Count];limit=new int[profile.Count];
            for(int i=0;i<profile.Count;i++){
                direction[i]=(int)profile[i][0];lanes[i]=(int)profile[i][1];limit[i]=(int)profile[i][2];
                if(profile[i][3] is JArray widths)pavement[i]=widths.ToObject<float[]>();
            }
            District Entry(Vector2Int k){
                if(!network.TryGetValue(k,out var d))network[k]=d=new District();
                return d;
            }
            foreach(JArray a in rule["index"]){
                var cell=Entry(new Vector2Int((int)a[0],(int)a[1]));
                cell.offset=(int)a[2];cell.length=(int)a[3];
            }
            var holds=new Dictionary<long,CrossingHold[]>();
            if(rule["crossingHolds"] is JArray entries)foreach(JArray entry in entries){
                var rectangles=new CrossingHold[entry.Count-1];
                for(int j=0;j<rectangles.Length;j++)rectangles[j]=new CrossingHold((JArray)entry[j+1]);
                holds.Add((long)entry[0],rectangles);
            }
            foreach(JArray a in rule["bars"]){
                var b=new Approach{point=ReadPair(a,0),forward=ReadPair(a,2),width=(float)a[4],kind=(int)a[5],
                    group=(int)a[6],phase=(int)a[7],road=(int)a[8],source=(long)a[9],span=(float)a[10],allWay=(int)a[11]!=0,reach=(float)a[12]};
                if(a.Count==15)b.companion=ReadPair(a,13);
                if(b.kind==1)holds.TryGetValue(b.source,out b.crossings);
                Entry(Cell(b.point)).bars.Add(b);
            }
            foreach(JArray a in rule["signs"])Entry(Cell(ReadPair(a,0))).streets.Add(a);
            foreach(JArray a in rule["oneWay"])Entry(Cell(ReadPair(a,0))).oneWay.Add(a);
            foreach(JArray a in rule["marker"])Entry(Cell(ReadPair(a,0))).limits.Add(a);
        }
        readonly int[] rungs;
        internal FileStream OpenPaint()=>File.OpenRead(file);
        internal ReadOnlySpan<byte> Paint(Vector2Int key,byte[] buffer=null,FileStream shared=null){
            var area=Get(key);if(area==null||area.length==0)return default;
            if(area.length<0||area.length%13!=0)throw new InvalidDataException("Invalid markings at "+key);
            if(buffer==null||area.length>buffer.Length)buffer=new byte[area.length];
            using var owned=shared==null?OpenPaint():null;
            var input=shared??owned;
            input.Position=area.offset;
            for(int i=0;i<area.length;){
                int n=input.Read(buffer,i,area.length-i);
                if(n==0)throw new EndOfStreamException("Truncated markings at "+key);
                i+=n;
            }
            PaintClean.Apply(rungs,buffer,area.offset,area.length);
            return buffer.AsSpan(0,area.length);
        }
        // A queue belongs to one driver. Consumption of a stop cannot give a
        // following car permission to move. Signal phase is shared globally.
        public sealed class Driver {
            Approach passed,waiting;
#if AMHERST_TESTS
            internal string Light86(float clock)=>waiting?.kind==3?
                waiting.Aspect(clock) switch{2=>"green",1=>"yellow",_=>"red"}:"none";
#endif
            float dwell;
            internal float reaction71,green71,yellow71;
            internal bool rolls71;
            internal void Fresh71(){reaction71=0;rolls71=false;Reset();}
            public void Reset(){passed=waiting=null;dwell=green71=yellow71=0;}
            public float Limit(Streets network,Vector2 p,Vector2 f,float speed,float clock,float dt,Vector2? walker=null){
                yellow71=Mathf.Max(0,yellow71-dt);
                if(passed!=null&&(passed.point-p).sqrMagnitude>24*24)passed=null;
                // Recheck just after release only while the car can still
                // brake before the line, with 2.55 m reserved for its nose.
                if(passed!=null&&walker.HasValue&&passed.Occupied(walker.Value)&&
                   Vector2.Dot(passed.point-p,passed.forward)>2.55f+speed*speed/14f){
                    passed=null;dwell=0;
                    return 0;
                }
                var k=Cell(p);Approach first=null;float ahead=52;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    var area=network.Get(k+new Vector2Int(i,j));if(area==null)continue;
                    foreach(var b in area.bars){
                        if(b==passed||Vector2.Dot(f,b.forward)<.72f)continue;
                        Vector2 d=b.point-p;
                        float dist=Vector2.Dot(d,b.forward);
                        if(dist<.25f||dist>=ahead||Mathf.Abs(d.x*b.forward.y-d.y*b.forward.x)>b.width+.4f)continue;
                        first=b;ahead=dist;
                    }
                }
                if(first!=waiting){waiting=first;dwell=green71=0;}
                if(first==null)return float.PositiveInfinity;
                var aspect=first.Aspect(clock);
                if(aspect==2){
                    if(green71<0)green71=-green71;
                    if(green71>0&&(green71-=dt)>0)return 0;
                    green71=0;
                    return float.PositiveInfinity;
                }
                // Only the stopped front car has to notice the light change.
                if(first.kind==3&&ahead<6&&speed<.25f)green71=-reaction71;
                if(aspect==1&&ahead<3+speed*speed/10){passed=first;yellow71=1.6f;return float.PositiveInfinity;}
                if(first.kind==2)return 4.3f;
                if(first.kind==1&&ahead<4.2f&&speed<(rolls71?1.35f:.4f)){
                    // Keep the approach stopped until the crossing and
                    // its lips clear. Never arrest a committed vehicle.
                    if(walker.HasValue&&first.Occupied(walker.Value)){dwell=0;return 0;}
                    if(rolls71&&ahead<=3.3f){passed=first;return float.PositiveInfinity;}
                    dwell+=dt;
                    if(dwell>1.45f){passed=first;return float.PositiveInfinity;}
                }
                return Mathf.Sqrt(7.4f*Mathf.Max(0,ahead-3.05f));
            }
        }
    }
}
