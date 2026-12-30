using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Amherst
{
    // Things people wear and carry, made in code: a few small meshes in a
    // dozen colours, each a pooled renderer that is moved to its wearer every frame. No files.
    internal sealed class StreetKit
    {
        public enum Item {Backpack,Shoulder,Tote,Beanie,Hood,Scarf,Umbrella,Phone,Straps,Coffee,Lid,Count}
        // Linear albedo. Autumn cloth first, then the dark ones used for phones.
        static readonly Color[] palette={
            new Color(.012f,.012f,.015f),new Color(.015f,.04f,.13f),new Color(.19f,.02f,.025f),new Color(.02f,.075f,.035f),
            new Color(.34f,.19f,.02f),new Color(.30f,.07f,.012f),new Color(.13f,.14f,.16f),new Color(.36f,.33f,.27f),
            new Color(.14f,.085f,.04f),new Color(.012f,.11f,.13f)};
        public static int Colours=>palette.Length;
        const int Batch=96;
        readonly Mesh[] meshes=new Mesh[(int)Item.Count];
        readonly Material[] cloth=new Material[palette.Length];
        // One pool for each mesh and colour, so a renderer never changes what it shows.
        readonly List<MeshRenderer>[] pools=new List<MeshRenderer>[(int)Item.Count*palette.Length];
        readonly int[] used=new int[(int)Item.Count*palette.Length],shown=new int[(int)Item.Count*palette.Length];
        Transform root;
        int frame;                  // the frame Draw last ran
        public int drawn;
        internal int blur129Wearer;
#if AMHERST_TESTS
        internal System.Action<int,MeshRenderer> smear203Wear;
#endif
        internal MeshRenderer smear180Hat;
        internal bool smear180HatValid;
        readonly Blur129.Slot[][] blur129Slots=new Blur129.Slot[(int)Item.Count*palette.Length][];
        public bool Build(){
            root=new GameObject("Street kit").transform;
            Application.onBeforeRender+=HideStale;
            for(int i=0;i<cloth.Length;i++){
                var m=Valley.NewMaterial("Lit");
                if(m==null)return false;
                Blur129.MaterialPass(m);
                m.SetColor("_BaseColor",palette[i]);m.SetFloat("_Smoothness",.22f);
                m.SetFloat("_Metallic",0);m.enableInstancing=true;
                cloth[i]=m;
            }
            var v=new List<Vector3>();var t=new List<int>();
            // Metres round the anchor; x right, y up, z forward.
            void Ball(Vector3 c,Vector3 r,int around,int rings,float from=-1,float to=1){
                int first=v.Count;
                for(int j=0;j<=rings;j++){
                    float a=Mathf.Lerp(from,to,j/(float)rings)*Mathf.PI*.5f;
                    for(int i=0;i<=around;i++){
                        float b=i*Mathf.PI*2/around;
                        v.Add(c+Vector3.Scale(r,new Vector3(Mathf.Cos(a)*Mathf.Sin(b),Mathf.Sin(a),Mathf.Cos(a)*Mathf.Cos(b))));
                    }
                }
                for(int j=0;j<rings;j++)for(int i=0;i<around;i++){
                    int a0=first+j*(around+1)+i,a1=a0+around+1;
                    t.Add(a0);t.Add(a1+1);t.Add(a1);t.Add(a0);t.Add(a0+1);t.Add(a1+1);
                }
            }
            void Box(Vector3 c,Vector3 size,float round){
                // A rounded box: a sphere pushed out to the corners.
                int first=v.Count;
                Ball(Vector3.zero,Vector3.one,12,8);
                var h=size*.5f;
                for(int i=first;i<v.Count;i++){
                    var p=v[i];
                    float S(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),round);
                    v[i]=c+new Vector3(S(p.x)*h.x,S(p.y)*h.y,S(p.z)*h.z);
                }
            }
            void Make(Item item){
                var mesh=new Mesh{name="Street "+item,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                mesh.UploadMeshData(true);meshes[(int)item]=mesh;v.Clear();t.Clear();
            }
            // Backpack: anchored on the skin of the back at shoulder height, hanging down from there.
            Box(new Vector3(0,-.255f,-.075f),new Vector3(.29f,.45f,.15f),.55f);
            Box(new Vector3(0,-.345f,-.16f),new Vector3(.22f,.21f,.06f),.5f);
            Box(new Vector3(0,-.15f,-.152f),new Vector3(.20f,.10f,.035f),.5f);
            foreach(int s in new[]{-1,1})Box(new Vector3(s*.15f,-.38f,-.075f),new Vector3(.035f,.17f,.10f),.5f);
            Box(new Vector3(0,-.02f,-.045f),new Vector3(.07f,.035f,.014f),.4f);
            Make(Item.Backpack);
            // Its two straps: loops over the shoulders, 1 high and 1 deep, stretched to each body.
            foreach(int s in new[]{-1,1}){
                const int turns=28;int first=v.Count;
                for(int i=0;i<=turns;i++){
                    float a=i*Mathf.PI*2/turns,c=Mathf.Cos(a),n=Mathf.Sin(a);
                    float z=Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.6f)*.5f,y=Mathf.Sign(n)*Mathf.Pow(Mathf.Abs(n),.6f)*.5f-.5f;
                    // Closer together over the shoulder than under the arm.
                    float x=s*Mathf.Lerp(.135f,.10f,y+1);
                    foreach(var (side,thick) in new[]{(-.024f,1f),(.024f,1f),(.024f,.94f),(-.024f,.94f)})v.Add(new Vector3(x+side,(y+.5f)*thick-.5f,z*thick));
                }
                for(int i=0;i<turns;i++)for(int k=0;k<4;k++){
                    int a0=first+i*4+k,a1=first+i*4+(k+1)%4,b0=a0+4,b1=a1+4;
                    t.Add(a0);t.Add(a1);t.Add(b1);t.Add(a0);t.Add(b1);t.Add(b0);
                }
            }
            Make(Item.Straps);
            // Shoulder bag at the right hip with its strap.
            Box(new Vector3(.20f,-.31f,-.02f),new Vector3(.08f,.20f,.26f),.65f);
            Box(new Vector3(.195f,-.04f,0),new Vector3(.018f,.33f,.034f),.4f);
            Box(new Vector3(.16f,.165f,0),new Vector3(.07f,.018f,.04f),.4f);
            Make(Item.Shoulder);
            // Tote or shopping bag: anchored at the hand.
            Box(new Vector3(0,-.27f,0),new Vector3(.09f,.27f,.26f),.3f);
            foreach(int s in new[]{-1,1})Box(new Vector3(0,-.07f,s*.055f),new Vector3(.012f,.15f,.016f),.4f);
            // Join the two straps so there is a handle through the fist.
            Box(Vector3.zero,new Vector3(.014f,.014f,.12f),.55f);
            Make(Item.Tote);
            // Knitted hat: anchored at the head joint (top of the neck).
            Ball(new Vector3(0,.125f,.012f),new Vector3(.098f,.10f,.116f),14,5,0,1);
            Ball(new Vector3(0,.125f,.012f),new Vector3(.104f,.03f,.122f),14,2,-.4f,.6f);
            Make(Item.Beanie);
            // Hood up: a shell open at the face.
            {
                const int around=16,rings=7;
                for(int j=0;j<=rings;j++){
                    float a=Mathf.Lerp(-.55f,1,j/(float)rings)*Mathf.PI*.5f;
                    for(int i=0;i<=around;i++){
                        float b=Mathf.Lerp(52,308,i/(float)around)*Mathf.Deg2Rad;
                        v.Add(new Vector3(Mathf.Cos(a)*Mathf.Sin(b)*.128f,.085f+Mathf.Sin(a)*.152f,Mathf.Cos(a)*Mathf.Cos(b)*.142f));
                    }
                }
                for(int j=0;j<rings;j++)for(int i=0;i<around;i++){
                    int a0=j*(around+1)+i,a1=a0+around+1;
                    t.Add(a0);t.Add(a1+1);t.Add(a1);t.Add(a0);t.Add(a0+1);t.Add(a1+1);
                    t.Add(a0);t.Add(a1);t.Add(a1+1);t.Add(a0);t.Add(a1+1);t.Add(a0+1);
                }
                Make(Item.Hood);
            }
            // Scarf: a roll round the neck and one end down the front.
            Ball(new Vector3(0,.005f,.008f),new Vector3(.082f,.04f,.086f),14,4);
            Make(Item.Scarf);
            // Umbrella: anchored at the hand, canopy over the head.
            {
                const int around=8;
                float cx=-.17f,cz=-.11f,top=.86f;
                int hub=v.Count;v.Add(new Vector3(cx,top,cz));
                for(int ring=1;ring<=2;ring++)for(int i=0;i<around;i++){
                    float a=i*Mathf.PI*2/around,r=ring==1?.31f:.56f,y=ring==1?top-.07f:top-.22f;
                    v.Add(new Vector3(cx+Mathf.Sin(a)*r,y,cz+Mathf.Cos(a)*r));
                }
                for(int i=0;i<around;i++){
                    int n=(i+1)%around,a=hub+1+i,b=hub+1+n,c=a+around,d=b+around;
                    foreach(var tri in new[]{(hub,a,b),(a,c,d),(a,d,b)}){
                        t.Add(tri.Item1);t.Add(tri.Item2);t.Add(tri.Item3);
                        t.Add(tri.Item1);t.Add(tri.Item3);t.Add(tri.Item2);
                    }
                }
                // The shaft, leaning from the hand to the hub.
                Vector3 low=new Vector3(0,-.04f,0),high=new Vector3(cx,top,cz);
                int first=v.Count;
                for(int j=0;j<2;j++)for(int i=0;i<=5;i++){
                    float a=i*Mathf.PI*2/5;
                    v.Add((j==0?low:high)+new Vector3(Mathf.Sin(a)*.009f,0,Mathf.Cos(a)*.009f));
                }
                for(int i=0;i<5;i++){
                    int a0=first+i,a1=a0+6;
                    t.Add(a0);t.Add(a1+1);t.Add(a1);t.Add(a0);t.Add(a0+1);t.Add(a1+1);
                }
                Make(Item.Umbrella);
            }
            Box(new Vector3(0,.035f,.035f),new Vector3(.072f,.142f,.011f),.25f);
            Make(Item.Phone);
            // Taper the paper cup so the lid sits above the fingers.
            void Cup(float bottom,float top,float low,float high,Item item,int color){
                const int sides=12;
                for(int i=0;i<sides;i++){
                    float a=i*2*Mathf.PI/sides;
                    var edge=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    v.Add(edge*bottom+Vector3.up*low);
                    v.Add(edge*top+Vector3.up*high);
                    int b=i*2,c=(b+2)%(sides*2);
                    t.Add(b);t.Add(c);t.Add(b+1);t.Add(b+1);t.Add(c);t.Add(c+1);
                    if(i>0&&i<sides-1){
                        t.Add(1);t.Add(b+1);t.Add(c+1);
                        t.Add(0);t.Add(c);t.Add(b);
                    }
                }
                Make(item);
                int key=(int)item*palette.Length+color;
                var pool=pools[key]=new List<MeshRenderer>(8);
                for(int i=0;i<8;i++)this.Make(key,pool);
            }
            Cup(.032f,.045f,-.062f,.076f,Item.Coffee,7);
            Cup(.048f,.046f,.073f,.088f,Item.Lid,0);
            return true;
        }
        public void Begin(){System.Array.Clear(used,0,used.Length);drawn=0;}
        public void Add(Item item,int colour,in Matrix4x4 pose){
            int k=(int)item*palette.Length+colour%palette.Length;
            var pool=pools[k]??=new List<MeshRenderer>(Batch);
            int n=used[k];
            if(n>=Batch)return;
            var view=n<pool.Count?pool[n]:Make(k,pool);
            if(item is Item.Beanie or Item.Hood){
                smear180Hat=view;
                smear180HatValid=view.enabled&&blur129Slots[k][n].Smear180Same(this,blur129Wearer);
            }
            blur129Slots[k][n].Pose(view,pose,view.enabled,this,blur129Wearer);
            var t=view.transform;
            t.SetPositionAndRotation(pose.GetColumn(3),pose.rotation);t.localScale=pose.lossyScale;
            if(!view.enabled)view.enabled=true;
#if AMHERST_TESTS
            smear203Wear?.Invoke(blur129Wearer,view);
#endif
            used[k]=n+1;drawn++;
        }
        // Only when more of one mesh and colour are worn at once than ever before.
        // Room hands stay with the room even when the street pool is hidden.
        internal Transform Rooms128Carry(Item item,int color,Transform parent){
            var view=Make((int)item*palette.Length+color,null);
            view.transform.SetParent(parent,false);
            view.motionVectorGenerationMode=MotionVectorGenerationMode.Object;
            view.enabled=true;
            return view.transform;
        }
        MeshRenderer Make(int k,List<MeshRenderer> pool){
            var go=new GameObject("Worn");
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=meshes[k/palette.Length];
            var view=go.AddComponent<MeshRenderer>().Unbounced();           // it moves with its wearer
            // Keep the probe's worn props out of the GPU Resident Drawer for same-frame layer changes.
            if(Valley.Probe("-grip77Probe"))view.sortingOrder=1;
            view.sharedMaterial=cloth[k%palette.Length];view.enabled=false;
            view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=true;
            view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
            view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
            if(pool!=null)blur129Slots[k]??=new Blur129.Slot[Batch];
            pool?.Add(view);
            return view;
        }
        // Hides what was worn last frame and not in this one.
        public void Draw(){
            frame=Time.frameCount;
            for(int k=0;k<used.Length;k++){
                for(int i=used[k];i<shown[k];i++)pools[k][i].enabled=false;
                shown[k]=used[k];
            }
        }
        // A frame without people drawn at all: nothing is left standing.
        void HideStale(){
            if(frame==Time.frameCount)return;
            System.Array.Clear(used,0,used.Length);
            Draw();frame=0;
        }
        public void Dispose(){
            Application.onBeforeRender-=HideStale;
            if(root)Object.Destroy(root.gameObject);
            foreach(var m in meshes)if(m)Object.Destroy(m);
            foreach(var m in cloth)if(m)Object.Destroy(m);
        }
    }
}
