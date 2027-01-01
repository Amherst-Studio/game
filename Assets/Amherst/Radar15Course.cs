using UnityEngine;
using UnityEngine.UIElements;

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
        static readonly Color Course29Casing=new Color(0,0,0,1);
        static readonly Color Course29Pale=new Color(.86f,.9f,.94f,1);
        static readonly Color Course29Pink=new Color(1,.14f,.62f,1);
        static readonly Color Course29Yellow=new Color(1,.86f,.1f,1);
        bool course29On;

        sealed class Course29View:VisualElement
        {
            internal Radar15 radar;
            internal Course29 course;
            public Course29View(){generateVisualContent+=ctx=>radar.Course29Draw(ctx.painter2D,course);}
        }

        static Vector2 Course29Point(in Course29 c,float along){
            if(c.closed){along%=c.length;if(along<0)along+=c.length;}
            float f=Mathf.Clamp(along/2,0,c.line.Length-1.001f);int i=(int)f;
            return Vector2.LerpUnclamped(c.line[i],c.line[i+1],f-i);
        }

        void Course29Draw(Painter2D p,Course29 c){
            Vector2 Point(float metres,bool clamp=false)=>Project31(Course29Point(in c,metres),0,0,Radar15Wide,Radar15High,clamp);
            void Stroke(float width,Color color){
                p.lineWidth=width;p.strokeColor=color;p.Stroke();
            }
            void Stretch(float start,float stop,float casing,float width,Color color){
                if(stop-start<.01f)return;
                p.BeginPath();p.MoveTo(Point(start));
                for(float at=start;at<stop-.01f;){
                    at=Mathf.Min(stop,at+Course29Piece);
                    p.LineTo(Point(at));
                }
                Stroke(casing,Course29Casing);
                Stroke(width,color);
            }
            p.lineCap=LineCap.Round;
            p.lineJoin=LineJoin.Round;
            float from=c.along-Course29Behind,to=c.along+Course29Ahead,end=c.along+420;
            if(c.closed){from=0;end=c.length;}                  // the whole lap, pale
            else{from=Mathf.Max(0,from);to=Mathf.Min(to,c.length);end=Mathf.Min(end,c.length);}
            Stretch(from,end,4.5f,2.25f,Course29Pale);
            Stretch(c.along,to,7.5f,5,Course29Pink);

            p.BeginPath();
            for(float at=c.along+20;at<to;at+=26){
                var tip=Point(at+3);
                var d=(tip-Point(at-3)).normalized*3;
                var side=new Vector2(d.y,-d.x);
                p.MoveTo(tip-d+side);p.LineTo(tip);p.LineTo(tip-d-side);
            }
            Stroke(1.6f,Color.white);

            var gate=Point(c.next,true);
            var way=Point(c.next+3)-Point(c.next-3);
            var forward=way.sqrMagnitude>2.5e-5f?way.normalized:Vector2.down;
            var across=new Vector2(forward.y,-forward.x);
            float half=(gate-Point(c.next)).sqrMagnitude<.25f?8.5f:5.5f;
            p.lineCap=LineCap.Butt;
            p.BeginPath();p.MoveTo(gate-across*(half+1.25f));p.LineTo(gate+across*(half+1.25f));
            Stroke(6.5f,Course29Casing);
            p.BeginPath();
            if(c.mark<2){
                p.MoveTo(gate-across*half);p.LineTo(gate+across*half);
                Stroke(4,c.mark==1?Course29Yellow:Color.white);
                return;
            }
            const int Squares=6;
            float each=half*2/Squares;
            for(int column=0;column<Squares;column++){
                var start=gate+across*(-half+each*column)+forward*(column%2==0?-1.1f:1.1f);
                p.MoveTo(start);p.LineTo(start+across*each);
            }
            Stroke(2.2f,Color.white);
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
