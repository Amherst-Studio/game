using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Amherst {
    // The facade looks down local -Z. One paint strip, a soft falloff and the
    // town's street-furniture atlas. Meshes and renderer pools are made once.
    internal sealed class FrontArt22 {
        internal enum Part { Pole, Flag, Bracket, Banner, Vent, Bay, Bench, Line, Washing, Rake, Hose, Board, Table,
            Hours, Open, Closed, Mist, Warm, TV, Digit, Count=Digit+10 }
        readonly Mesh[] mesh=new Mesh[(int)Part.Count];
        readonly Material[] ink=new Material[(int)Part.Count];
        readonly Props22 fixtures=new Props22("Front22 fixtures",768,false);
        readonly Props22 air=new Props22("Front22 windows and smoke",512,false);
        readonly Props22 fabric=new Props22("Front22 cloth",64,false,joint:true);
        readonly List<FrontSite22>[] pages=new List<FrontSite22>[50];
        readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
        Material fadePaint,fadeStreet,fadeLetter;
        bool borrowed;
        internal float fade=1;
        Material lit,letter,furniture,mist,tv,warm;
        Texture2D paints,soft,street;
        internal int instances;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        enum Colour { Coal, Iron, Zinc, Birch, Oak, Rust, Canvas, Gold, Moss, Blue, Flannel, Navy, Skin, Leaf, Umber, Chalk, Mint, Tomato }
        static readonly int[] colours={0x131415,0x393938,0x9a9b96,0xc1a27b,0x79543c,0x993f2e,0xe2d9be,0xd39738,
            0x465a51,0x627c91,0x913d36,0x283746,0xb98361,0xb46025,0x593526,0xffe6b8,0x78e5ad,0xff937e};
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Colour colour){
            int i=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            var p=new Vector2(((int)colour+.5f)/colours.Length,.5f);
            for(int j=0;j<4;j++)uv.Add(p);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }
        void Cap(Vector3 a,Vector3 b,Vector3 c,Colour colour){
            int i=points.Count;
            points.Add(a);points.Add(b);points.Add(c);
            var p=new Vector2(((int)colour+.5f)/colours.Length,.5f);
            uv.Add(p);uv.Add(p);uv.Add(p);
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
        }
        void Box(Vector3 centre,Vector3 size,Colour c){
            var x=Vector3.right*(size.x*.5f);var y=Vector3.up*(size.y*.5f);var z=Vector3.forward*(size.z*.5f);
            void Face(Vector3 a,Vector3 b,Vector3 n)=>Quad(centre+n-a-b,centre+n+a-b,centre+n+a+b,centre+n-a+b,c);
            Face(y,x,-z);Face(x,y,z);Face(z,x,y);Face(x,z,-y);Face(y,z,x);Face(z,y,-x);
        }
        void Rod(Vector3 a,Vector3 b,float r,Colour c,float end=1,int n=6){
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)<.9f?Vector3.up:Vector3.right).normalized*r;
            var y=Vector3.Cross(axis,x);
            var prev=x;
            for(int i=1;i<=n;i++){
                float t=i*(2*Mathf.PI/n);
                var next=x*Mathf.Cos(t)+y*Mathf.Sin(t);
                Quad(a+prev,a+next,b+next*end,b+prev*end,c);
                // Close the ends of narrow timber, sleeves, jars and the cap.
                if(r>.03f){
                    Cap(a,a+next,a+prev,c);
                    Cap(b,b+prev*end,b+next*end,c);
                }
                prev=next;
            }
        }
        void Make(Part part,Material material){
            int k=(int)part;
            var m=mesh[k]=new Mesh{name="Front "+part,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertices(points);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateNormals();m.UploadMeshData(true);
            ink[k]=material;points.Clear();triangles.Clear();uv.Clear();
        }
        static Material MakeInk(string template,Texture map){
            var m=Valley.NewMaterial(template);
            if(!m)throw new InvalidOperationException("Front material missing "+template);
            m.SetTexture("_BaseMap",map);m.SetColor("_BaseColor",Color.white);
            return m;
        }
        internal void Build(KerbsideProps kerb=null){
            paints=new Texture2D(colours.Length,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for(int i=0;i<colours.Length;i++){
                int c=colours[i];paints.SetPixel(i,0,new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
            }
            paints.Apply(false,true);
            lit=MakeInk("Lit",paints);lit.SetFloat("_Smoothness",.23f);
            letter=MakeInk("LitEmissive",paints);letter.SetTexture("_EmissionMap",paints);
            LitGlow.Shown(letter,new Color(.78f,.78f,.78f));
            borrowed=kerb!=null;
            if(borrowed)furniture=kerb.field.material;
            else{street=KerbsideKit.Atlas();furniture=MakeInk("Lit",street);furniture.SetFloat("_Smoothness",.32f);}
            fadePaint=MakeInk("LitTransparent",paints);fadePaint.SetFloat("_Smoothness",.23f);
            fadeLetter=MakeInk("UnlitTransparent",paints);
            fadeStreet=MakeInk("LitTransparent",furniture.GetTexture("_BaseMap"));fadeStreet.SetFloat("_Smoothness",.32f);
            void Street(Part id,KerbsideKit.Kind kind){
                mesh[(int)id]=borrowed?kerb.field.Near((int)kind):KerbsideKit.Build(kind,false);
                ink[(int)id]=furniture;
            }
            Street(Part.Hose,KerbsideKit.Kind.HoseReel);Street(Part.Board,KerbsideKit.Kind.AFrame);Street(Part.Table,KerbsideKit.Kind.CafeSet);
            Cloth();Garage();Garden();Signs();
            soft=new Texture2D(64,64,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float u=(x-31.5f)/32,v=(y-31.5f)/32;
                float a=Mathf.Max(0,1-u*u-v*v);
                float cloud=.48f+.78f*Mathf.PerlinNoise(5+u*2,8+v*2)+.27f*Mathf.PerlinNoise(3+u*5,9+v*5);
                soft.SetPixel(x,y,new Color(1,1,1,a*a*cloud));
            }
            soft.Apply(true,true);
            mist=MakeInk("UnlitTransparent",soft);tv=MakeInk("UnlitTransparent",soft);warm=MakeInk("UnlitTransparent",soft);
            tv.SetColor("_BaseColor",new Color(.47f,.71f,1,.67f));
            warm.SetColor("_BaseColor",new Color(1,.73f,.39f,.49f));
            Quad(V(-.5f,-.5f,0),V(-.5f,.5f,0),V(.5f,.5f,0),V(.5f,-.5f,0),0);
            uv[0]=Vector2.zero;uv[1]=Vector2.up;uv[2]=Vector2.one;uv[3]=Vector2.right;
            Make(Part.Mist,mist);
            mesh[(int)Part.TV]=mesh[(int)Part.Warm]=mesh[(int)Part.Mist];
            ink[(int)Part.TV]=tv;ink[(int)Part.Warm]=warm;
        }

        void Cloth(){
            Box(V(0,0,-.04f),V(.095f,.18f,.09f),Colour.Iron);
            Rod(Vector3.zero,V(0,.65f,-1.23f),.018f,Colour.Birch);
            Rod(V(0,.65f,-1.23f),V(0,.68f,-1.29f),.034f,Colour.Gold,.4f);
            Make(Part.Pole,lit);
            // A vertical pennant hanging by its top seam. Increasing folds
            // towards the hem keep the attachment straight in the wind.
            void ClothPoint(float length,float drop,bool flag){
                Vector3 P(int x,int y){
                    float u=x/8f,v=y/6f;
                    return V(.052f*v*Mathf.Sin(10*u+3*v),u*(flag?.44f:0)-v*drop,-u*length);
                }
                for(int x=0;x<8;x++)for(int y=0;y<6;y++){
                    var c=flag?(x<3&&y<3?Colour.Navy:y%2==0?Colour.Flannel:Colour.Canvas):
                        y==0||y==5?Colour.Gold:x==3||x==4||y==2&&x>=2&&x<=5?Colour.Canvas:Colour.Moss;
                    Quad(P(x,y),P(x+1,y),P(x+1,y+1),P(x,y+1),c);
                }
            }
            ClothPoint(.84f,.56f,true);Make(Part.Flag,lit);
            Box(V(0,0,-.03f),V(.08f,.16f,.065f),Colour.Iron);
            Rod(Vector3.zero,V(0,0,-.8f),.021f,Colour.Iron);
            Rod(V(0,.15f,0),V(0,0,-.4f),.014f,Colour.Iron);
            Make(Part.Bracket,lit);
            ClothPoint(.55f,.83f,false);Make(Part.Banner,lit);
            Box(V(0,0,-.08f),V(.49f,.25f,.16f),Colour.Iron);
            for(int i=-2;i<=2;i++)Box(V(0,i*.045f,-.17f),V(.46f,.012f,.06f),Colour.Zinc);
            Make(Part.Vent,lit);
        }

        // A shallow workshop in relief. The dark backing fits the opening, but
        // the human figure and bench keep their proportions even on a double bay.
        void Garage(){
            Box(V(0,.5f,-.105f),V(1,1,.018f),Colour.Coal);
            Box(V(0,.936f,-.137f),V(1,.13f,.05f),Colour.Zinc);
            for(int i=0;i<3;i++)Box(V(0,.88f+i*.04f,-.167f),V(1,.005f,.009f),Colour.Iron);
            for(int s=-1;s<=1;s+=2)Box(V(.49f*s,.435f,-.128f),V(.02f,.87f,.06f),Colour.Iron);
            Make(Part.Bay,lit);
            Box(V(-.13f,.87f,-.34f),V(1.46f,.073f,.39f),Colour.Oak);
            Box(V(-.13f,.9f,-.34f),V(1.48f,.026f,.4f),Colour.Birch);
            Box(V(-.59f,.43f,-.33f),V(.47f,.83f,.36f),Colour.Rust);
            for(int i=0;i<4;i++)Box(V(-.59f,.18f+i*.18f,-.52f),V(.28f,.023f,.04f),Colour.Zinc);
            for(int s=-1;s<=1;s+=2)Box(V(.51f,.43f,-.34f+s*.14f),V(.067f,.86f,.064f),Colour.Oak);
            Box(V(-.2f,1.48f,-.19f),V(1.32f,.042f,.15f),Colour.Oak);
            for(int i=0;i<6;i++){
                float x=-.78f+i*.145f;
                Rod(V(x,1.5f,-.2f),V(x,1.62f+.05f*(i%3),-.2f),.056f,i%2==0?Colour.Moss:Colour.Zinc);
                if(i%2==0)Rod(V(x,1.16f,-.16f),V(x+.03f,1.39f,-.16f),.023f,Colour.Birch);
            }
            Box(V(-.39f,.963f,-.446f),V(.48f,.095f,.12f),Colour.Blue);
            // Cap, collar and flannel shirt. Bent elbows meet a board in the vice.
            for(int s=-1;s<=1;s+=2){
                float x=.19f+s*.136f;
                Box(V(x,.06f,-.71f),V(.14f,.12f,.27f),Colour.Iron);
                Rod(V(x,.09f,-.77f),V(.17f+s*.082f,.89f,-.68f),.073f,Colour.Navy,1.34f);
                Rod(V(.09f+s*.163f,1.33f,-.63f),V(.04f+s*.215f,1.095f,-.64f),.074f,Colour.Flannel,.81f);
                Rod(V(.04f+s*.215f,1.095f,-.64f),V(-.18f+s*.104f,.996f,-.46f),.049f,Colour.Skin,.77f);
            }
            Rod(V(.17f,.79f,-.695f),V(.08f,1.365f,-.63f),.166f,Colour.Flannel,1.17f,10);
            Rod(V(.083f,1.35f,-.64f),V(-.015f,1.45f,-.55f),.095f,Colour.Flannel,.74f);
            Rod(V(-.01f,1.4f,-.55f),V(-.05f,1.602f,-.52f),.094f,Colour.Skin,1.12f,10);
            Rod(V(-.03f,1.55f,-.524f),V(-.049f,1.66f,-.53f),.125f,Colour.Navy,.69f,10);
            Box(V(-.12f,1.546f,-.44f),V(.17f,.023f,.14f),Colour.Navy);
            Make(Part.Bench,lit);
        }
        void Garden(){
            for(int s=-1;s<=1;s+=2){
                Rod(V(s*1.47f,-.035f,0),V(s*1.47f,1.86f,0),.035f,Colour.Oak);
                Rod(V(s*1.47f,1.78f,0),V(0,1.7f,0),.008f,Colour.Canvas);
            }
            Make(Part.Line,lit);
            for(int i=-1;i<=1;i++){
                float x=i*.84f,h=1.7f+Mathf.Abs(x)*.0544f;
                var c=i<0?Colour.Blue:i>0?Colour.Flannel:Colour.Canvas;
                Vector3 P(int j,float v)=>V(x+(j-3)*.093f,h-v*(i==0?.93f:.65f),v*.038f*Mathf.Sin(j*1.7f+i));
                for(int j=0;j<6;j++){
                    Quad(P(j,0),P(j+1,0),P(j+1,.88f),P(j,.88f),c);
                    Quad(P(j,.88f),P(j+1,.88f),P(j+1,1),P(j,1),i==0?Colour.Blue:Colour.Canvas);
                }
                for(int s=-1;s<=1;s+=2)Box(V(x+s*.24f,h,0),V(.022f,.075f,.027f),Colour.Birch);
            }
            Make(Part.Washing,lit);
            // A half-raked windrow, still scattering out toward the tines.
            for(int i=0;i<186;i++){
                float a=Valley.Hash01(i,3)*6.283f,r=Mathf.Sqrt(Valley.Hash01(i,4));
                float high=.23f*(1-r*r)*Valley.Hash01(i,7);
                var p=V(-.2f+.54f*r*Mathf.Cos(a),.014f+high,.46f*r*Mathf.Sin(a));
                var u=V(.088f*Mathf.Cos(3*a),.009f,.088f*Mathf.Sin(3*a));
                var v=V(-u.z*.68f,-.012f,u.x*.68f);
                Quad(p-u,p+v,p+u,p-v,i%4==0?Colour.Gold:i%3==0?Colour.Umber:i%5==0?Colour.Rust:Colour.Leaf);
            }
            var neck=V(.31f,.19f,-.05f);
            Rod(neck,V(.67f,1.48f,.16f),.018f,Colour.Birch);
            for(int k=-8;k<=8;k++)Rod(neck,V(.30f+k*.029f,.007f,-.18f+.001f*k*k),.007f,Colour.Moss);
            Make(Part.Rake,lit);
        }

        // Three by five enamel lettering. Adjacent dots share an unbroken face.
        const string Letters="0123456789:-OPENC LSD";
        static readonly string[] rows={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717",
            "02020","00700","75557","75744","74647","57775","74447","00000","44447","74717","65556"};
        void Type(string word,float x,float y,float pitch,Colour colour){
            foreach(char ch in word){
                var mask=rows[Letters.IndexOf(ch)];
                for(int j=0;j<5;j++)for(int i=0;i<3;i++){
                    if(((mask[j]-'0')&(4>>i))==0)continue;
                    float u=x+i*pitch,v=y-j*pitch;
                    Quad(V(u,v,0),V(u+pitch,v,0),V(u+pitch,v-pitch,0),V(u,v-pitch,0),colour);
                }
                x+=4*pitch;
            }
        }
        void Signs(){
            Box(V(0,0,.014f),V(.64f,.344f,.022f),Colour.Navy);
            for(int s=-1;s<=1;s+=2)Box(V(0,s*.156f,-.001f),V(.61f,.008f,.004f),Colour.Birch);
            Type("07:00-",-.269f,-.045f,.012f,Colour.Canvas);
            Type(":",.115f,-.045f,.012f,Colour.Canvas);
            Make(Part.Hours,lit);
            for(int i=0;i<10;i++){
                Type(i.ToString(),0,0,.012f,Colour.Canvas);
                Make(Part.Digit+i,lit);
            }
            Type("OPEN",-.203f,.0675f,.027f,Colour.Mint);Make(Part.Open,letter);
            Type("CLOSED",-.253f,.055f,.022f,Colour.Tomato);Make(Part.Closed,letter);
        }
        internal void Begin(){
            instances=0;fade=1;
            var c=Color.Lerp(new Color(.76f,.76f,.73f,.24f),new Color(.41f,.46f,.52f,.18f),Valley.Night);
            mist.SetColor("_BaseColor",c);
        }

        // Two independent sources per street block. Tile identity matters:
        // the streamer can retire and replace a page at the same coordinates.
        internal void Track(int index,List<FrontSite22> page){
            var old=pages[index];
            if(ReferenceEquals(old,page))return;
            pages[index]=page;
            if(old==null)return;
            for(int n=0;n<old.Count;n++){
                var s=old[n];
                if(s.main==null)continue;
                fixtures.Return(ref s.main);fixtures.Return(ref s.second);
                fixtures.Return(ref s.tens);fixtures.Return(ref s.ones);
                fixtures.Return(ref s.minute);fixtures.Return(ref s.word);
                s.drawnScale=0;old[n]=s;
            }
        }
        void Paint(Props22.Slot slot,Part part){
            int i=(int)part;
            var mat=ink[i];
            if(fade>=1){slot.Bind(mesh[i],mat);return;}
            tint.SetColor("_BaseColor",new Color(1,1,1,fade));
            slot.Bind(mesh[i],mat==furniture?fadeStreet:mat==letter?fadeLetter:fadePaint,tint);
        }
        internal bool Exhausted=>fixtures.Exhausted||air.Exhausted||fabric.Exhausted;
        internal bool Room(FrontKind22 kind)=>fixtures.HasRoom(kind==FrontKind22.Shop?6:kind==FrontKind22.Workshop?2:1);
        internal void Keep(ref Props22.Slot slot,Part part,in Matrix4x4 m){
            slot??=fixtures.Rent();
            if(slot==null)return;
            Paint(slot,part);
            slot.Place(m);
        }
        internal void Add(Part part,in Matrix4x4 m){
            int i=(int)part;
            air.Next(mesh[i],ink[i],m);
        }
        internal void Wave(Part part,in Matrix4x4 matrix){
            var slot=fabric.Rent();
            if(slot==null)return;
            Paint(slot,part);
            slot.Place(matrix);
        }
        internal void Draw(){
            instances+=air.Count+fabric.Count;
            air.End();fabric.End();
        }
        internal void Release(){
            for(int i=0;i<pages.Length;i++)Track(i,null);
            fixtures.Dispose();air.Dispose();fabric.Dispose();
            for(int i=0;i<mesh.Length;i++){
                if(i==(int)Part.TV||i==(int)Part.Warm||borrowed&&ink[i]==furniture)continue;
                if(mesh[i])Object.Destroy(mesh[i]);
            }
            Object.Destroy(lit);Object.Destroy(letter);if(!borrowed)Object.Destroy(furniture);
            Object.Destroy(fadePaint);Object.Destroy(fadeStreet);Object.Destroy(fadeLetter);
            Object.Destroy(mist);Object.Destroy(tv);Object.Destroy(warm);
            Object.Destroy(paints);Object.Destroy(street);Object.Destroy(soft);
        }
    }
}
