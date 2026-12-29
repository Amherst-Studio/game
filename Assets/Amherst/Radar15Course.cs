using UnityEngine;

// The course on the radar, from the countdown until the player finishes or leaves: the circuit race, the timed lap and
// the rally stages. It is drawn into the radar's picture under the player's arrow: a dark casing, the whole way thin and
// pale, the next 170 m wide and pink with white chevrons that point the way to drive, and the next line across it
// (white: lap, yellow: split, chequered: finish), held at the edge of the radar while it is out of sight.
// While it is on, the normal routes and the town's marks are left off the radar. No garbage per frame.
namespace Amherst
{
    // line: a point every 2 m. closed: the last point is the first again. along and next: metres along it, running on
    // over the laps. mark: 0 lap line, 1 split, 2 finish.
    internal struct Course29 { public Vector2[] line;public bool closed;public float length,along,next;public int mark; }

    public sealed partial class Radar15
    {
        const float Course29Ahead=170,Course29Behind=80,Course29Piece=4;
        const int Course29Most=400;                             // pieces in one layer
        static readonly Color Course29Casing=new Color(0,0,0,1);
        static readonly Color Course29Pale=new Color(.86f,.9f,.94f,1);
        static readonly Color Course29Pink=new Color(1,.14f,.62f,1);
        static readonly Color Course29Yellow=new Color(1,.86f,.1f,1);
        bool course29On;
        Mesh course29Mesh;
        readonly Vector3[] course29At=new Vector3[Course29Most*4];
        readonly Vector2[] course29Uv=new Vector2[Course29Most*4];
        readonly Color[] course29Tint=new Color[Course29Most*4];
        int[] course29Index;
        int course29Count;
        float course29Sx,course29Rh;

        void Course29Make(){
            course29Mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name="Radar15 course",hideFlags=HideFlags.HideAndDontSave};
            course29Mesh.MarkDynamic();
            course29Index=new int[Course29Most*6];
            for(int i=0;i<Course29Most;i++){
                int v=i*4,t=i*6;
                course29Index[t]=v;course29Index[t+1]=v+1;course29Index[t+2]=v+2;
                course29Index[t+3]=v;course29Index[t+4]=v+2;course29Index[t+5]=v+3;
            }
            for(int i=0;i<course29Tint.Length;i++)course29Tint[i]=Color.white;
        }

        // A map point in the radar's picture, pixels from its lower left corner.
        Vector2 Course29Pixel(Vector2 map,bool clamp){
            var p=Radar15Project(map,Valley.PlayerMap,radar15ViewHeading,0,0,Radar15Wide,Radar15High,clamp);
            return new Vector2(p.x*course29Sx,course29Rh-p.y*course29Sx);
        }
        static Vector2 Course29Point(in Course29 c,float along){
            if(c.closed){along%=c.length;if(along<0)along+=c.length;}
            float f=Mathf.Clamp(along/2,0,c.line.Length-1.001f);int i=(int)f;
            return Vector2.LerpUnclamped(c.line[i],c.line[i+1],f-i);
        }

        // One straight piece, wide pixels across, reaching half as far past both ends so that bends close.
        void Course29Add(Vector2 a,Vector2 b,float wide,bool round){
            if(course29Count>=Course29Most)return;
            var d=b-a;float length=d.magnitude;
            if(length<1e-3f)return;
            d*=wide*.5f/length;
            var side=new Vector2(-d.y,d.x);
            if(round){a-=d*.7f;b+=d*.7f;}
            int v=course29Count++*4;
            course29At[v]=a+side;course29At[v+1]=b+side;course29At[v+2]=b-side;course29At[v+3]=a-side;
        }
        void Course29Flush(Color tint){
            if(course29Count==0)return;
            course29Mesh.Clear();
            course29Mesh.SetVertices(course29At,0,course29Count*4);
            course29Mesh.SetUVs(0,course29Uv,0,course29Count*4);
            course29Mesh.SetColors(course29Tint,0,course29Count*4);
            course29Mesh.SetIndices(course29Index,0,course29Count*6,MeshTopology.Triangles,0);
            course29Count=0;
            radar15Blit.SetTexture("_BaseMap",Texture2D.whiteTexture);
            radar15Blit.SetColor("_BaseColor",tint);
            if(radar15Blit.SetPass(0))Radar15Now(course29Mesh);
        }
        void Course29Stretch(in Course29 c,float from,float to,float wide,Color tint){
            var a=Course29Pixel(Course29Point(in c,from),false);
            for(float at=from;at<to-.01f;){
                at=Mathf.Min(to,at+Course29Piece);
                var b=Course29Pixel(Course29Point(in c,at),false);
                Course29Add(a,b,wide,true);
                a=b;
            }
            Course29Flush(tint);
        }

        void Course29Draw(in Course29 c,float sx,float rh){
            if(course29Mesh==null)Course29Make();
            course29Sx=sx;course29Rh=rh;course29Count=0;
            float from=c.along-Course29Behind,to=c.along+Course29Ahead,end=c.along+420;
            if(c.closed){from=0;end=c.length;}                  // the whole lap, pale
            else{from=Mathf.Max(0,from);to=Mathf.Min(to,c.length);end=Mathf.Min(end,c.length);}
            Course29Stretch(in c,from,end,9,Course29Casing);
            Course29Stretch(in c,from,end,4.5f,Course29Pale);
            Course29Stretch(in c,c.along,to,15,Course29Casing);
            Course29Stretch(in c,c.along,to,10,Course29Pink);
            // chevrons, standing on the road and pointing on
            for(float at=c.along+20;at<to;at+=26){
                var tip=Course29Pixel(Course29Point(in c,at+3),false);
                var d=(tip-Course29Pixel(Course29Point(in c,at-3),false)).normalized;
                var side=new Vector2(-d.y,d.x);
                Course29Add(tip-d*6+side*6,tip,3.2f,true);
                Course29Add(tip-d*6-side*6,tip,3.2f,true);
            }
            Course29Flush(Color.white);
            Course29Line(in c);
        }

        void Course29Line(in Course29 c){
            var on=Course29Pixel(Course29Point(in c,c.next),false);
            var at=Course29Pixel(Course29Point(in c,c.next),true);
            var way=Course29Pixel(Course29Point(in c,c.next+3),false)-Course29Pixel(Course29Point(in c,c.next-3),false);
            var d=way.sqrMagnitude>1e-4f?way.normalized:Vector2.up;
            var side=new Vector2(-d.y,d.x);
            float half=(at-on).sqrMagnitude<1?17:11;            // smaller while it is only a sign at the edge
            Course29Add(at-side*(half+2.5f),at+side*(half+2.5f),13,false);
            Course29Flush(Course29Casing);
            if(c.mark<2){
                Course29Add(at-side*half,at+side*half,8,false);
                Course29Flush(c.mark==1?Course29Yellow:Color.white);
                return;
            }
            const int Squares=6;
            float each=half*2/Squares;
            for(int i=0;i<Squares*2;i++){
                int column=i%Squares,row=i/Squares;
                if((column+row&1)!=0)continue;
                var mid=at+side*(-half+each*(column+.5f))+d*(row==0?-2.2f:2.2f);
                Course29Add(mid-side*each*.5f,mid+side*each*.5f,4.4f,false);
            }
            Course29Flush(Color.white);
        }
    }

    public sealed partial class Homecoming
    {
        // The course the player is racing on right now, or false: then the radar shows the ways it always does.
        internal bool Radar15Course(out Course29 c){
            c=default;
            if(Rally21.Running>=0&&event21!=null){
                var s=Rally21.Stages[Rally21.Running];
                int gate=event21.Gate;
                c=new Course29{line=s.line,length=s.length,along=event21.Along,next=gate<2?s.splits[gate]:s.finish,mark=gate<2?1:2};
                return true;
            }
            return live23!=null&&live23.Course(out c);
        }

        sealed partial class Live23
        {
            internal bool Course(out Course29 c){
                c=default;
                if(Now!=State.Count&&Now!=State.Run)return false;
                float next=Timed?L*LapNow:L*(Mathf.Floor(Along/L)+1);
                c=new Course29{line=line,closed=true,length=L,along=Along,next=next,mark=next>L*Race23.Laps-1?2:0};
                return true;
            }
        }
    }
}
