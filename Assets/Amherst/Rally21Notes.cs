using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Pace notes made from a stage's own line: corners from its bend, crests and jumps from the ground under it,
// mud and narrow from its sections. Every string is built here, once: calling a note allocates nothing.
namespace Amherst
{
    public enum Rally21Icon { Corner, Hairpin, Square, Crest, Jump, Mud, Narrow }

    public struct Rally21Note
    {
        public float at,end;             // metres along the line
        public Rally21Icon icon;
        public int grade,side;           // grade 1..6 (1 tightest), side -1 left, 1 right
        public bool tightens,opens,cut,crest;
        public bool linked;              // the next one follows too closely for a call of its own
        public string text,call;         // call: this note and those linked to it
        public int covers;               // how many notes the call speaks for
    }

    public static class Rally21Notes
    {
        const float Turn=1f/120;         // bend that counts as a corner

        public static int Grade(float radius)=>radius<16?1:radius<24?2:radius<34?3:radius<48?4:radius<70?5:6;

        // height: the ground at a map point.
        public static Rally21Note[] Make(Rally21Stage s,Func<Vector2,float> height){
            var list=new List<Rally21Note>(96);
            float step=Rally21.Step;
            int n=s.line.Length;
            int first=Mathf.Clamp(Mathf.RoundToInt(s.start/step),0,n-1),last=Mathf.Clamp(Mathf.RoundToInt(s.finish/step),first,n-1);

            // corners: runs of one hand
            var runs=new List<Vector3Int>();     // from, to, side
            for(int i=first;i<=last;i++){
                int side=Mathf.Abs(s.bend[i])>Turn?(s.bend[i]>0?1:-1):0;
                if(side==0)continue;
                int k=runs.Count-1;
                if(k>=0&&runs[k].z==side&&i-runs[k].y<=5)runs[k]=new Vector3Int(runs[k].x,i,side);
                else runs.Add(new Vector3Int(i,i,side));
            }
            foreach(var run in runs){
                float angle=0,k1=0,k2=0;
                int mid=(run.x+run.y)/2;
                for(int i=run.x;i<=run.y;i++){
                    float k=Mathf.Abs(s.bend[i]);
                    angle+=k*step*Mathf.Rad2Deg;
                    if(i<=mid)k1=Mathf.Max(k1,k);
                    if(i>=mid)k2=Mathf.Max(k2,k);
                }
                if(angle<12)continue;
                float radius=1/Mathf.Max(k1,k2),length=(run.y-run.x+1)*step;
                var note=new Rally21Note{at=run.x*step,end=(run.y+1)*step,icon=Rally21Icon.Corner,grade=Grade(radius),side=run.z};
                if(angle>=135&&radius<30)note.icon=Rally21Icon.Hairpin;
                else if(angle>=70&&angle<=115&&radius<19)note.icon=Rally21Icon.Square;
                else if(length>=20){note.tightens=k2>1.4f*k1;note.opens=k1>1.4f*k2;}
                // woods: something solid waits on the inside
                note.cut=(s.key=="north"||s.key=="south")&&note.grade<=3&&s.Section(note.at).soil!=Rally21Soil.None&&!s.Section(note.at).drive;
                list.Add(note);
            }

            // crests and jumps: how sharply the ground falls away, at the pace driven there
            var h=new float[n];
            for(int i=0;i<n;i++)h[i]=height(s.line[i]);
            const int w=4;
            float best=0;int top=-1;
            for(int i=first;i<=last+1;i++){
                float c=0;
                if(i>=w&&i<n-w&&i<=last)c=-(h[i-w]-2*h[i]+h[i+w])/(w*step*w*step);
                float lift=c>.006f?c*s.pace[i]*s.pace[i]:0;      // m/s2 the ground drops away
                if(lift>3.5f){if(lift>best){best=lift;top=i;}}
                else if(top>=0){
                    var icon=best>8.8f?Rally21Icon.Jump:Rally21Icon.Crest;
                    float at=top*step;
                    bool within=false;
                    for(int k=0;k<list.Count;k++){
                        var o=list[k];
                        if(at<o.at-6||at>o.end+6||o.icon>Rally21Icon.Square)continue;
                        if(icon==Rally21Icon.Crest){o.crest=true;list[k]=o;within=true;}
                        break;
                    }
                    if(!within)list.Add(new Rally21Note{at=at,end=at+8,icon=icon});
                    best=0;top=-1;
                }
            }

            // the ground itself
            for(int i=0;i<s.sections.Length;i++){
                var part=s.sections[i];
                if(part.from<=s.start||part.from>=s.finish)continue;
                var before=s.sections[i-1];
                if(part.soil==Rally21Soil.Mud&&before.soil!=Rally21Soil.Mud)list.Add(new Rally21Note{at=part.from,end=part.from+10,icon=Rally21Icon.Mud});
                if(before.drive&&!part.drive&&part.soil!=Rally21Soil.None)list.Add(new Rally21Note{at=part.from,end=part.from+10,icon=Rally21Icon.Narrow});
            }

            list.Sort((a,b)=>a.at.CompareTo(b.at));
            var made=list.ToArray();
            var text=new StringBuilder();
            for(int i=0;i<made.Length;i++){
                ref var m=ref made[i];
                text.Length=0;
                string hand=m.side<0?"left":"right",Hand=m.side<0?"Left":"Right";
                switch(m.icon){
                    case Rally21Icon.Hairpin:text.Append("Hairpin ").Append(hand);break;
                    case Rally21Icon.Square:text.Append("Square ").Append(hand);break;
                    case Rally21Icon.Corner:text.Append(Hand).Append(' ').Append(m.grade);break;
                    case Rally21Icon.Crest:text.Append("Crest");break;
                    case Rally21Icon.Jump:text.Append("Jump");break;
                    case Rally21Icon.Mud:text.Append("Mud");break;
                    default:text.Append("Narrow");break;
                }
                if(m.tightens)text.Append(" tightens");
                if(m.opens)text.Append(" opens");
                if(m.crest)text.Append(" over crest");
                if(m.cut)text.Append(", don't cut");
                m.text=text.ToString();
            }
            for(int i=0;i+1<made.Length;i++)made[i].linked=made[i+1].at-made[i].end<Mathf.Max(20,s.Pace(made[i].end)*1.2f);
            for(int i=0;i<made.Length;i++){
                text.Length=0;text.Append(made[i].text);
                int k=i;
                while(k-i<2&&k+1<made.Length&&made[k].linked){
                    k++;
                    text.Append(made[k].at-made[k-1].end<8?" into ":", ").Append(char.ToLowerInvariant(made[k].text[0])).Append(made[k].text,1,made[k].text.Length-1);
                }
                made[i].covers=k-i+1;
                if(k+1<made.Length){
                    float gap=made[k+1].at-made[k].end;
                    if(gap>=60)text.Append(", ").Append(Mathf.RoundToInt(gap/10)*10);
                }
                made[i].call=text.ToString();
            }
            return made;
        }

        // ---- pictures: white on clear, drawn once
        public const int Size=64;

        public static Texture2D Picture(Rally21Icon icon,int grade,int side){
            var tex=new Texture2D(Size,Size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            var px=tex.GetPixelData<Color32>(0);
            px.AsSpan().Clear();
            void Dot(float x,float y,float r){
                for(int j=Mathf.Max(0,(int)(y-r-1));j<=Mathf.Min(Size-1,(int)(y+r+1));j++)
                    for(int i=Mathf.Max(0,(int)(x-r-1));i<=Mathf.Min(Size-1,(int)(x+r+1));i++){
                        byte a=(byte)(255*Mathf.Clamp01(r+.5f-Mathf.Sqrt((i-x)*(i-x)+(j-y)*(j-y))));
                        if(a>px[j*Size+i].a)px[j*Size+i]=new Color32(255,255,255,a);
                    }
            }
            void Stroke(float ax,float ay,float bx,float by,float r=4){
                for(int k=0;k<=40;k++)Dot(Mathf.Lerp(ax,bx,k/40f),Mathf.Lerp(ay,by,k/40f),r);
            }
            // texture rows run upward: y is up
            if(icon<=Rally21Icon.Square){
                float turn=icon==Rally21Icon.Hairpin?180:icon==Rally21Icon.Square?90:Mathf.Lerp(105,22,(grade-1)/5f);
                float x=32-side*(icon==Rally21Icon.Hairpin?11:8),y=6,way=0,len=icon==Rally21Icon.Hairpin?56:30;
                for(int k=0;k<14;k++){float nx=x,ny=y+1.6f;Stroke(x,y,nx,ny);x=nx;y=ny;}
                int parts=icon==Rally21Icon.Square?1:24;
                for(int k=0;k<parts;k++){
                    way+=turn/parts;
                    float seg=icon==Rally21Icon.Square?22:len/parts;
                    float nx=x+side*Mathf.Sin(way*Mathf.Deg2Rad)*seg,ny=y+Mathf.Cos(way*Mathf.Deg2Rad)*seg;
                    Stroke(x,y,nx,ny);x=nx;y=ny;
                }
                float dx=side*Mathf.Sin(way*Mathf.Deg2Rad),dy=Mathf.Cos(way*Mathf.Deg2Rad);
                Stroke(x+dx*5,y+dy*5,x-dx*6-dy*8,y-dy*6+dx*8);
                Stroke(x+dx*5,y+dy*5,x-dx*6+dy*8,y-dy*6-dx*8);
            }else if(icon==Rally21Icon.Crest||icon==Rally21Icon.Jump){
                for(int k=0;k<40;k++){
                    float a=k/40f,b=(k+1)/40f;
                    Stroke(6+52*a,14+22*Mathf.Sin(a*Mathf.PI),6+52*b,14+22*Mathf.Sin(b*Mathf.PI),3);
                }
                if(icon==Rally21Icon.Jump){Stroke(22,46,34,56,3);Stroke(34,56,46,46,3);}
            }else if(icon==Rally21Icon.Mud){
                Dot(32,24,13);Dot(18,20,8);Dot(47,21,9);Dot(14,40,4);Dot(38,46,6);Dot(52,40,3);
            }else{
                Stroke(8,6,8,20);Stroke(8,20,24,42);Stroke(24,42,24,58);
                Stroke(56,6,56,20);Stroke(56,20,40,42);Stroke(40,42,40,58);
            }
            tex.Apply(false,true);
            return tex;
        }
    }
}
