using System.Collections.Generic;
using UnityEngine;

// Our own shapes of the nine found weapons, made in code: no file, nobody else's art.
// Metres; x right, y up, z forward; the origin is the middle of the right hand. Muzzle and tool head
// point +Z, edges, hammer faces and hooks point -Y. Each weapon has two materials and a few parts.
// Only managed math in here, so that the shapes can be written out and looked at without Unity.
namespace Amherst
{
    internal static class Arms29Models
    {
        internal enum Paint { Steel, Bright, Wood, Ash, Black, Red }
        // Red, green, blue, metallic, smoothness.
        internal static readonly float[][] Paints={
            new[]{.050f,.053f,.060f,.75f,.55f},   // blued steel
            new[]{.420f,.435f,.450f,.85f,.55f},   // bare steel
            new[]{.230f,.110f,.045f,0,.38f},      // walnut
            new[]{.600f,.420f,.220f,0,.40f},      // ash
            new[]{.020f,.020f,.022f,0,.22f},      // tape and rubber
            new[]{.330f,.030f,.020f,.20f,.42f}    // red paint
        };

        internal struct Points
        {
            public Vector3 left,muzzle,sight,eject,hinge; // left=zero: one hand only
            public float butt;                            // z of the end of a shoulder stock, 0 without one
            public Paint a,b;
        }
        // By row of Arms29.Rows. Rows without an own shape are empty.
        internal static readonly Points[] Of={
            default,
            default,                                                                             // knife: today's
            new Points {left=V(0,0,-.10f),muzzle=V(0,0,.67f),a=Paint.Ash,b=Paint.Black},           // bat
            new Points {muzzle=V(0,0,.269f),a=Paint.Bright,b=Paint.Wood},                          // hammer
            new Points {left=V(0,.004f,-.10f),muzzle=V(0,0,.457f),a=Paint.Red,b=Paint.Bright},     // crowbar
            new Points {left=V(0,-.004f,-.09f),muzzle=V(0,0,.551f),a=Paint.Bright,b=Paint.Ash},    // ax
            new Points {left=V(0,0,-.23f),muzzle=V(0,0,.534f),a=Paint.Steel,b=Paint.Ash},          // sledgehammer
            new Points {muzzle=V(0,.053f,.133f),sight=V(0,.075f,-.036f),a=Paint.Steel,b=Paint.Black}, // pistol: today's
            new Points {left=V(-.006f,-.019f,.008f),muzzle=V(0,.055f,.235f),sight=V(0,.079f,.060f),
                eject=V(0,.048f,.068f),hinge=V(0,.027f,.105f),a=Paint.Steel,b=Paint.Wood},         // revolver
            new Points {left=V(0,.005f,.253f),muzzle=V(0,.033f,.852f),sight=V(0,.065f,.086f),
                eject=V(0,.045f,.142f),hinge=V(0,.005f,.190f),butt=-.30f,a=Paint.Steel,b=Paint.Wood}, // shotgun
            new Points {left=V(0,.034f,.255f),muzzle=V(0,.073f,.839f),sight=V(0,.117f,-.016f),
                eject=V(.020f,.080f,.120f),hinge=V(0,.074f,.120f),butt=-.30f,a=Paint.Steel,b=Paint.Wood}, // rifle
            new Points {left=V(0,.056f,.295f),muzzle=V(0,.092f,.447f),sight=V(0,.122f,-.125f),
                eject=V(.022f,.091f,.045f),butt=-.36f,a=Paint.Steel,b=Paint.Wood}                  // submachine gun
        };

        internal sealed class Part
        {
            public string name;
            public readonly List<Vector3> v=new();
            public readonly List<int> a=new(),b=new();   // the two materials
            internal Part(string name)=>this.name=name;
        }

        static Vector3 V(float x,float y,float z)=>new(x,y,z);

        // Parts of one weapon: "Body" first, then what moves ("Barrels", "Cylinder", "Bolt", "Magazine").
        // Far: everything in "Body", fewer sides, small things left out.
        internal static List<Part> Make(int row,bool far){
            var s=new Shape(far,Of[row].a);
            switch(row){
                case 2:Bat(s);break;
                case 3:Hammer(s);break;
                case 4:Crowbar(s);break;
                case 5:Ax(s);break;
                case 6:Sledge(s);break;
                case 8:Revolver(s);break;
                case 9:Shotgun(s);break;
                case 10:Rifle(s);break;
                case 11:Submachine(s);break;
                default:return null;
            }
            return s.parts;
        }

        // ------------------------------------------------------------ the nine
        static void Bat(Shape s){
            // z, radius: knob, taped handle, taper, barrel, round end. 84 cm, held 17 cm from the knob.
            s.Lathe(Paint.Black,0,0, -.170f,.020f, -.163f,.0245f, -.148f,.0235f, -.140f,.0135f, .085f,.0140f);
            s.Lathe(Paint.Ash,0,0, .085f,.0132f, .200f,.0160f, .330f,.0240f, .460f,.0310f, .620f,.0322f, .655f,.0300f, .670f,.0200f);
        }
        static void Hammer(Shape s){
            s.Handle(Paint.Wood,-.075f,.0175f,.0130f, -.045f,.0150f,.0120f, .060f,.0125f,.0100f, .200f,.0135f,.0105f, .268f,.0150f,.0115f);
            // Eye, neck and face downwards, two claws curving back upwards.
            s.Slab(Paint.Bright,.0150f, .230f,.022f, .269f,.022f, .269f,-.030f, .230f,-.030f);
            s.Rod(Paint.Bright,.0110f,.0110f, V(0,-.028f,.2495f), V(0,-.060f,.2495f));
            s.Rod(Paint.Bright,.0170f,.0170f, V(0,-.058f,.2495f), V(0,-.100f,.2495f));
            for(int n=-1;n<=1;n+=2)
                s.Sweep(Paint.Bright, new[]{V(n*.008f,.018f,.249f),V(n*.009f,.040f,.243f),V(n*.010f,.052f,.226f),V(n*.011f,.055f,.208f)},
                    new[]{.0075f,.0062f,.0045f,.0018f},new[]{.015f,.012f,.008f,.0025f});
        }
        static void Crowbar(Shape s){
            // A hexagonal bar, the hook bent towards -Y, a flat tip behind.
            s.Sweep(Paint.Red,new[]{V(0,0,-.120f),V(0,0,.375f),V(0,-.004f,.410f),V(0,-.020f,.442f),V(0,-.045f,.455f),V(0,-.072f,.447f),V(0,-.092f,.425f)},
                new[]{.0100f,.0100f,.0100f,.0100f,.0100f,.0095f,.0085f},null,6);
            s.Sweep(Paint.Bright,new[]{V(0,-.092f,.425f),V(0,-.112f,.402f)},new[]{.0085f,.0100f},new[]{.0085f,.0022f},6);
            s.Sweep(Paint.Bright,new[]{V(0,0,-.120f),V(0,.006f,-.150f)},new[]{.0100f,.0105f},new[]{.0100f,.0018f},6);
        }
        static void Ax(Shape s){
            s.Handle(Paint.Ash,-.140f,.0240f,.0165f, -.110f,.0170f,.0130f, .100f,.0165f,.0122f, .380f,.0180f,.0130f, .540f,.0200f,.0140f);
            // Poll above the eye, the blade widening downwards to a bright edge.
            s.Slab(Paint.Bright,.0168f, .482f,.033f, .551f,.033f, .551f,-.040f, .482f,-.040f);
            s.Slab(Paint.Bright,.0100f, .484f,-.040f, .548f,-.040f, .551f,-.118f, .440f,-.130f, .470f,-.090f);
            s.Slab(Paint.Bright,.0035f, .551f,-.116f, .551f,-.138f, .500f,-.158f, .436f,-.152f, .440f,-.128f);
        }
        static void Sledge(Shape s){
            s.Handle(Paint.Ash,-.300f,.0230f,.0185f, -.262f,.0180f,.0150f, -.100f,.0165f,.0135f, .200f,.0175f,.0140f, .480f,.0215f,.0170f);
            // The head crosses the handle: two eight-sided faces up and down.
            s.Sweep(Paint.Steel,new[]{V(0,-.1015f,.478f),V(0,-.088f,.478f),V(0,.088f,.478f),V(0,.1015f,.478f)},
                new[]{.046f,.0555f,.0555f,.046f},new[]{.046f,.056f,.056f,.046f},8);
        }
        static void Revolver(Shape s){
            // Grip raked back, frame round the cylinder, barrel with a rib underneath.
            s.Sweep(Paint.Wood,new[]{V(0,-.068f,-.030f),V(0,-.048f,-.022f),V(0,-.010f,-.007f),V(0,.022f,.008f),V(0,.042f,.016f)},
                new[]{.0160f,.0170f,.0140f,.0140f,.0110f},new[]{.0240f,.0230f,.0175f,.0200f,.0160f},8);
            s.Slab(Paint.Steel,.0105f, .012f,.020f, .036f,.014f, .040f,.072f, .022f,.064f);                    // rear of the frame
            s.Slab(Paint.Steel,.0090f, .036f,.066f, .104f,.066f, .104f,.076f, .040f,.076f);                    // top strap
            s.Slab(Paint.Steel,.0100f, .012f,.014f, .100f,.018f, .100f,.026f, .020f,.030f);                    // under the cylinder
            s.Slab(Paint.Steel,.0100f, .096f,.018f, .110f,.022f, .110f,.072f, .096f,.076f);                    // front of the frame
            s.Rod(Paint.Steel,.0095f,.0095f, V(0,.055f,.104f), V(0,.055f,.235f));
            s.Slab(Paint.Steel,.0050f, .108f,.030f, .226f,.042f, .226f,.050f, .108f,.050f);                    // lug
            s.Slab(Paint.Steel,.0045f, .108f,.062f, .228f,.062f, .228f,.067f, .108f,.067f);                    // rib
            s.Slab(Paint.Steel,.0020f, .208f,.066f, .230f,.066f, .222f,.079f, .216f,.079f);                    // front sight
            if(!s.far){
                s.Slab(Paint.Steel,.0060f, .044f,.074f, .062f,.074f, .062f,.079f, .044f,.079f);                // rear sight
                s.Slab(Paint.Steel,.0050f, .012f,.052f, .028f,.060f, .024f,.074f, .006f,.070f);               // hammer
                s.Guard(Paint.Steel,.0040f, .014f,.078f, -.020f,.016f);
                s.Rod(Paint.Steel,.0028f,.0028f, V(0,.016f,.052f), V(0,-.002f,.047f), V(0,-.011f,.052f));     // trigger
            }
            s.Move("Cylinder");
            s.Rod(Paint.Steel,.0175f,.0175f, V(0,.044f,.044f), V(0,.044f,.092f));
            if(!s.far){
                for(int i=0;i<6;i++){                                                                          // the flutes
                    float t=i*Mathf.PI/3;float x=Mathf.Sin(t)*.0158f,y=.044f+Mathf.Cos(t)*.0158f;
                    s.Rod(Paint.Steel,.0036f,.0036f, V(x,y,.0435f), V(x,y,.0925f));
                }
                s.Rod(Paint.Steel,.0035f,.0035f, V(0,.027f,.105f), V(0,.044f,.094f));                          // crane
            }
        }
        static void Shotgun(Shape s){
            // Stock from the butt to the wrist, where the hand is, up into the action.
            s.Stock(Paint.Wood, -.310f,-.019f,.053f,.019f, -.200f,-.010f,.045f,.019f, -.080f,.002f,.030f,.017f, -.020f,.003f,.022f,.0155f, .030f,.012f,.024f,.017f, .065f,.022f,.029f,.022f);
            s.Slab(Paint.Steel,.0185f, -.317f,-.072f, -.306f,-.072f, -.306f,.034f, -.317f,.034f);              // butt plate
            s.Slab(Paint.Steel,.0245f, .060f,-.006f, .200f,-.006f, .192f,.046f, .075f,.052f);                 // action
            if(!s.far){
                for(int n=-1;n<=1;n+=2)s.Rod(Paint.Steel,.0045f,.0035f, V(n*.014f,.044f,.078f), V(n*.015f,.066f,.060f)); // hammers
                s.Guard(Paint.Steel,.0050f, .000f,.085f, -.038f,-.004f);
                for(int k=0;k<2;k++)s.Rod(Paint.Steel,.0026f,.0026f, V(0,-.004f,.030f+k*.022f), V(0,-.028f,.024f+k*.022f));
            }
            s.Move("Barrels");
            for(int n=-1;n<=1;n+=2){
                s.Rod(Paint.Steel,.0122f,.0112f, V(n*.0121f,.033f,.192f), V(n*.0121f,.033f,.852f));
            }
            s.Slab(Paint.Steel,.0050f, .192f,.042f, .846f,.042f, .846f,.047f, .192f,.047f);                    // rib
            s.Stock(Paint.Wood, .198f,.010f,.016f,.022f, .240f,.006f,.022f,.0265f, .380f,.014f,.018f,.0245f, .420f,.022f,.009f,.016f); // fore-end
            if(!s.far)s.Rod(Paint.Steel,.0028f,.0028f, V(0,.046f,.842f), V(0,.052f,.846f));                  // bead
        }
        static void Rifle(Shape s){
            s.Stock(Paint.Wood, -.298f,-.030f,.058f,.020f, -.180f,-.010f,.048f,.021f, -.070f,.010f,.030f,.018f, -.015f,.012f,.022f,.0165f, .035f,.030f,.030f,.020f,
                .150f,.042f,.030f,.026f, .330f,.048f,.022f,.024f, .580f,.060f,.017f,.020f, .610f,.064f,.012f,.015f);
            s.Slab(Paint.Steel,.0200f, -.309f,-.089f, -.296f,-.089f, -.296f,.029f, -.309f,.029f);              // butt plate
            s.Rod(Paint.Steel,.0165f,.0165f, V(0,.074f,.040f), V(0,.074f,.235f));                              // receiver
            s.Rod(Paint.Steel,.0122f,.0088f, V(0,.073f,.230f), V(0,.073f,.839f));                              // barrel
            s.Slab(Paint.Steel,.0100f, .085f,-.022f, .165f,-.012f, .165f,.020f, .085f,.020f);                  // magazine
            // Scope: tube, the two bells and its mounts.
            s.Sweep(Paint.Steel,new[]{V(0,.117f,-.016f),V(0,.117f,.030f),V(0,.117f,.045f),V(0,.117f,.215f),V(0,.117f,.245f),V(0,.117f,.300f)},
                new[]{.0180f,.0180f,.0125f,.0125f,.0185f,.0185f},null);
            for(int k=0;k<2;k++)s.Slab(Paint.Steel,.0080f, .062f+k*.130f,.084f, .080f+k*.130f,.084f, .080f+k*.130f,.108f, .062f+k*.130f,.108f);
            if(!s.far){
                s.Rod(Paint.Steel,.0085f,.0085f, V(0,.128f,.130f), V(0,.140f,.130f));                          // turrets
                s.Rod(Paint.Steel,.0085f,.0085f, V(.010f,.117f,.130f), V(.024f,.117f,.130f));
                s.Guard(Paint.Steel,.0045f, .010f,.082f, -.022f,.016f);
                s.Rod(Paint.Steel,.0028f,.0028f, V(0,.018f,.048f), V(0,-.004f,.042f));                        // trigger
                s.Slab(Paint.Steel,.0022f, .805f,.081f, .822f,.081f, .816f,.096f, .810f,.096f);                // front sight
                s.Rod(Paint.Steel,.0245f,.0245f, V(0,.058f,.470f), V(0,.058f,.488f));                          // band
            }
            s.Move("Bolt");
            s.Rod(Paint.Steel,.0095f,.0095f, V(0,.074f,-.004f), V(0,.074f,.130f));
            s.Rod(Paint.Steel,.0045f,.0045f, V(.008f,.072f,.030f), V(.032f,.052f,.026f));
            s.Rod(Paint.Steel,.0090f,.0090f, V(.030f,.054f,.026f), V(.040f,.045f,.025f));
        }
        static void Submachine(Shape s){
            s.Sweep(Paint.Wood,new[]{V(0,-.075f,-.042f),V(0,-.040f,-.028f),V(0,.015f,-.006f),V(0,.050f,.008f)},
                new[]{.0155f,.0160f,.0140f,.0150f},new[]{.0230f,.0210f,.0180f,.0220f},8);                      // pistol grip
            s.Stock(Paint.Wood, -.352f,-.010f,.052f,.020f, -.250f,.020f,.036f,.019f, -.150f,.052f,.022f,.016f, -.105f,.060f,.018f,.014f); // butt stock
            s.Slab(Paint.Steel,.0200f, -.362f,-.064f, -.350f,-.064f, -.350f,.044f, -.362f,.044f);
            s.Slab(Paint.Steel,.0220f, -.138f,.072f, .190f,.072f, .190f,.111f, -.132f,.111f);                  // upper receiver
            s.Slab(Paint.Steel,.0190f, -.095f,.045f, .150f,.045f, .150f,.074f, -.095f,.074f);                  // lower
            s.Rod(Paint.Steel,.0110f,.0110f, V(0,.092f,.188f), V(0,.092f,.425f));                              // barrel
            s.Rod(Paint.Steel,.0140f,.0140f, V(0,.092f,.420f), V(0,.092f,.447f));                              // muzzle
            s.Stock(Paint.Wood, .200f,.062f,.016f,.022f, .240f,.056f,.022f,.0275f, .360f,.060f,.019f,.025f, .385f,.072f,.010f,.016f); // fore-end
            s.Slab(Paint.Steel,.0080f, .186f,.070f, .220f,.070f, .220f,.086f, .186f,.086f);
            // Rear sight ears and front blade.
            s.Slab(Paint.Steel,.0120f, -.104f,.110f, -.076f,.110f, -.080f,.118f, -.100f,.118f);
            s.Slab(Paint.Steel,.0025f, -.132f,.108f, -.118f,.108f, -.120f,.126f, -.130f,.126f);
            s.Slab(Paint.Steel,.0025f, .420f,.100f, .444f,.100f, .436f,.122f, .428f,.122f);
            if(!s.far){
                s.Guard(Paint.Steel,.0045f, .012f,.095f, .010f,.046f);
                s.Rod(Paint.Steel,.0028f,.0028f, V(0,.046f,.052f), V(0,.022f,.046f));                         // trigger
            }
            s.Move("Bolt");
            s.Rod(Paint.Steel,.0050f,.0050f, V(.018f,.094f,.040f), V(.036f,.094f,.040f));
            s.Rod(Paint.Steel,.0085f,.0085f, V(.032f,.094f,.040f), V(.042f,.094f,.040f));
            s.Move("Magazine");
            s.Slab(Paint.Steel,.0120f, .100f,-.133f, .140f,-.133f, .140f,.060f, .100f,.060f);
        }

        // ------------------------------------------------------------ the few shapes all nine are made of
        sealed class Shape
        {
            internal readonly List<Part> parts=new(){new Part("Body")};
            internal readonly bool far;
            readonly Paint first;
            Part at;
            internal Shape(bool far,Paint first){this.far=far;this.first=first;at=parts[0];}
            internal void Move(string name){
                if(far)return;
                at=new Part(name);parts.Add(at);
            }
            // Turn a closed piece outwards whatever order it was built in, then add it.
            void Close(Paint paint,List<Vector3> v,List<int> t){
                float volume=0;
                for(int i=0;i<t.Count;i+=3)volume+=Vector3.Dot(v[t[i]],Vector3.Cross(v[t[i+1]],v[t[i+2]]));
                if(volume<0)for(int i=0;i<t.Count;i+=3)(t[i+1],t[i+2])=(t[i+2],t[i+1]);
                int o=at.v.Count;at.v.AddRange(v);
                var into=paint==first?at.a:at.b;
                foreach(int i in t)into.Add(o+i);
            }
            // Elliptical rings along a path. Smooth sides, flat ends.
            internal void Sweep(Paint paint,Vector3[] path,float[] rx,float[] ry,int sides=12){
                if(ry==null)ry=rx;
                if(far)sides=Mathf.Min(sides,5);
                var v=new List<Vector3>();var t=new List<int>();
                int n=path.Length;
                for(int i=0;i<n;i++){
                    var along=(path[Mathf.Min(n-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized;
                    var reference=Mathf.Abs(along.x)<.9f?Vector3.right:Vector3.up;
                    var u=(reference-along*Vector3.Dot(reference,along)).normalized;
                    var w=Vector3.Cross(along,u);
                    for(int k=0;k<sides;k++){
                        float a=(k+.5f)*Mathf.PI*2/sides;
                        v.Add(path[i]+u*(Mathf.Cos(a)*rx[i])+w*(Mathf.Sin(a)*ry[i]));
                    }
                }
                for(int i=0;i+1<n;i++)for(int k=0;k<sides;k++){
                    int a=i*sides+k,b=i*sides+(k+1)%sides,c=a+sides,d=b+sides;
                    t.Add(a);t.Add(b);t.Add(d);t.Add(a);t.Add(d);t.Add(c);
                }
                for(int end=0;end<2;end++){
                    int from=end==0?0:(n-1)*sides,o=v.Count;
                    for(int k=0;k<sides;k++)v.Add(v[from+k]);
                    for(int k=1;k+1<sides;k++){t.Add(o);t.Add(o+(end==0?k+1:k));t.Add(o+(end==0?k:k+1));}
                }
                Close(paint,v,t);
            }
            internal void Rod(Paint paint,float r0,float r1,params Vector3[] path){
                var r=new float[path.Length];
                for(int i=0;i<r.Length;i++)r[i]=Mathf.Lerp(r0,r1,r.Length<2?0:(float)i/(r.Length-1));
                Sweep(paint,path,r,null,10);
            }
            // z, radius pairs along the axis through (x,y).
            internal void Lathe(Paint paint,float x,float y,params float[] zr){
                var path=new Vector3[zr.Length/2];var r=new float[path.Length];
                for(int i=0;i<path.Length;i++){path[i]=V(x,y,zr[i*2]);r[i]=zr[i*2+1];}
                Sweep(paint,path,r,null);
            }
            // z, half height, half width along the z axis.
            internal void Handle(Paint paint,params float[] s){
                var path=new Vector3[s.Length/3];var rx=new float[path.Length];var ry=new float[path.Length];
                for(int i=0;i<path.Length;i++){path[i]=V(0,0,s[i*3]);ry[i]=s[i*3+1];rx[i]=s[i*3+2];}
                Sweep(paint,path,rx,ry,10);
            }
            // z, middle height, half height, half width: stocks and fore-ends.
            internal void Stock(Paint paint,params float[] s){
                var path=new Vector3[s.Length/4];var rx=new float[path.Length];var ry=new float[path.Length];
                for(int i=0;i<path.Length;i++){path[i]=V(0,s[i*4+1],s[i*4]);ry[i]=s[i*4+2];rx[i]=s[i*4+3];}
                Sweep(paint,path,rx,ry);
            }
            // A side outline (z, y pairs) with a thickness of twice 'half'.
            internal void Slab(Paint paint,float half,params float[] zy){
                int n=zy.Length/2;
                var v=new List<Vector3>();var t=new List<int>();
                var order=new List<int>();float area=0;
                for(int i=0;i<n;i++){order.Add(i);int j=(i+1)%n;area+=zy[i*2]*zy[j*2+1]-zy[j*2]*zy[i*2+1];}
                if(area<0)order.Reverse();
                Vector2 P(int i)=>new(zy[i*2],zy[i*2+1]);
                static float Turn(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
                var cap=new List<int>();
                var left=new List<int>(order);
                while(left.Count>3){
                    bool cut=false;
                    for(int i=0;i<left.Count&&!cut;i++){
                        int a=left[(i+left.Count-1)%left.Count],b=left[i],c=left[(i+1)%left.Count];
                        if(Turn(P(a),P(b),P(c))<=0)continue;
                        bool clear=true;
                        foreach(int q in left)if(q!=a&&q!=b&&q!=c&&Turn(P(a),P(b),P(q))>=0&&Turn(P(b),P(c),P(q))>=0&&Turn(P(c),P(a),P(q))>=0){clear=false;break;}
                        if(!clear)continue;
                        cap.Add(a);cap.Add(b);cap.Add(c);left.RemoveAt(i);cut=true;
                    }
                    if(!cut)break;
                }
                cap.AddRange(left);
                for(int side=0;side<2;side++){
                    int o=v.Count;float x=side==0?-half:half;
                    for(int i=0;i<n;i++)v.Add(V(x,zy[i*2+1],zy[i*2]));
                    for(int i=0;i<cap.Count;i+=3){t.Add(o+cap[i]);t.Add(o+cap[i+(side==0?1:2)]);t.Add(o+cap[i+(side==0?2:1)]);}
                }
                for(int k=0;k<n;k++){
                    int i=order[k],j=order[(k+1)%n],o=v.Count;
                    v.Add(V(-half,zy[i*2+1],zy[i*2]));v.Add(V(half,zy[i*2+1],zy[i*2]));v.Add(V(half,zy[j*2+1],zy[j*2]));v.Add(V(-half,zy[j*2+1],zy[j*2]));
                    // The same hand as the caps, so the volume test turns the whole piece at once.
                    t.Add(o);t.Add(o+2);t.Add(o+1);t.Add(o);t.Add(o+3);t.Add(o+2);
                }
                Close(paint,v,t);
            }
            // A trigger guard: a bow under the frame from z0 to z1.
            internal void Guard(Paint paint,float r,float z0,float z1,float low,float high){
                float mid=(z0+z1)*.5f,edge=(z1-z0)*.18f;
                Rod(paint,r*.7f,r*.7f, V(0,high,z0), V(0,low+edge*.5f,z0+edge*.3f), V(0,low,z0+edge), V(0,low,mid), V(0,low,z1-edge), V(0,low+edge*.5f,z1-edge*.3f), V(0,high,z1));
            }
        }
    }
}
