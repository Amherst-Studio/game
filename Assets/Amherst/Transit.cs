using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // A small, sparse layer. Keep the parcels resident so approaching
        // a stop neither decodes a tile nor uploads glass on the main thread.
        sealed class Stop {
            public Mesh body,board,glass;
            public GameObject shown;
            public Vector2 pole,c,t;
            public float height;
            public int style;
            public Vector2 Local(Vector2 p){
                Vector2 q=p-c;
                return new Vector2(Vector2.Dot(q,t),q.y*t.x-q.x*t.y);
            }
        }
        Stop[] stops=System.Array.Empty<Stop>();
        Material shelterPane,stopBoard;
        static Mesh ReadPanel(BinaryReader r){
            int n=r.ReadInt32();
            if(n==0)return null;
            if(n<0||n>65535||n%3!=0)throw new InvalidDataException("Bad transit panel");
            var vs=new Vector3[n];var uv=new Vector2[n];var order=new int[n];
            for(int i=0;i<n;i++){
                vs[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                order[i]=FlipIndex(i-i%3,i);
            }
            var m=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=vs,uv=uv,triangles=order};
            m.RecalculateNormals();m.RecalculateTangents();m.UploadMeshData(true);
            return m;
        }
        // Four columns per repeat, four metres high. Mips merge distant dots.
        static Texture2D ShelterDots(){
            var map=new Texture2D(64,1280,TextureFormat.RGBA32,true);
            var pixels=new Color32[64*1280];
            for(int y=0;y<1280;y++){
                float h=(y+.5f)/320;
                float r=.095f+.21f*Mathf.InverseLerp(1.67f,1.34f,h);
                for(int x=0;x<64;x++){
                    var d=new Vector2(x%16-7.5f,y%16-7.5f)/16;
                    pixels[y*64+x]=h>1.08f&&h<1.65f&&d.sqrMagnitude<r*r
                        ?new Color32(207,216,212,175):new Color32(60,90,91,62);
                }
            }
            map.SetPixels32(pixels);map.Apply(true,true);return map;
        }
        void LoadTransit(){
            var file=Resources.Load<TextAsset>("Transit");
            using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                if(r.ReadInt32()!=1)throw new InvalidDataException("Transit format");
                stops=new Stop[r.ReadInt32()];
                for(int i=0;i<stops.Length;i++){
                    var s=stops[i]=new Stop();
                    s.pole=new Vector2(r.ReadSingle(),r.ReadSingle());
                    s.style=r.ReadInt32();
                    if(s.style>0){
                        s.c=new Vector2(r.ReadSingle(),r.ReadSingle());
                        s.height=r.ReadSingle();
                        s.t=new Vector2(r.ReadSingle(),r.ReadSingle());
                    }
                    s.body=ToMesh(r.ReadBytes(r.ReadInt32()));
                    s.glass=ReadPanel(r);s.board=ReadPanel(r);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing transit geometry");
            }
            Resources.UnloadAsset(file);
            // Alpha-blend the sky reflection with the dots instead of preserving full windshield highlights.
            var pane=Resources.Load<Material>("ShelterGlass");
            if(!pane)throw new MissingReferenceException("AMHERST missing ShelterGlass material");
            shelterPane=new Material(pane);
            shelterPane.SetFloat("_Cull",0);
            shelterPane.SetColor("_BaseColor",Color.white);
            shelterPane.SetTexture("_BaseMap",ShelterDots());
            shelterPane.SetTextureScale("_BaseMap",new Vector2(5,.25f));
            var cards=Resources.Load<Texture2D>("TransitCards");
            cards.filterMode=FilterMode.Trilinear;cards.anisoLevel=4;
            stopBoard=Lit(cards,.23f);
        }
        // Normal renderers, so that a shelter stops and bounces light; shown within 210 m.
        void DrawTransit(Vector3 eye){
            foreach(var s in stops){
                bool show=s.body.bounds.SqrDistance(eye)<=210*210;
                if(show&&s.shown==null){
                    s.shown=Make(transform,"Bus stop",s.body,walls);
                    if(s.board!=null)Make(s.shown.transform,"Cards",s.board,stopBoard).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                    if(s.glass!=null)Make(s.shown.transform,"Panes",s.glass,shelterPane).GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
                if(s.shown!=null&&s.shown.activeSelf!=show)s.shown.SetActive(show);
            }
        }
        float ShelterFloor(Vector2 p,float top){
            foreach(var s in stops){
                if(s.style==0||(p-s.c).sqrMagnitude>5)continue;
                Vector2 q=s.Local(p);
                if(Mathf.Abs(q.x)<=2&&Mathf.Abs(q.y)<=.98f)return Mathf.Max(top,s.height);
            }
            return top;
        }
        bool TransitBlocked(Vector2 p,float margin){
            if(p.x>-372&&p.x< -359&&p.y>1601&&p.y<1610){
                // Seven docks along the brick strip. Three hold bikes.
                int k=Mathf.Clamp(Mathf.RoundToInt((p.x+368.29f)/.987f),0,6);
                Vector2 d=p-new Vector2(-368.29f+.987f*k,1604.59f-.032f*.987f*k);
                bool bike=k==1||k==3||k==6;
                if(Mathf.Abs(d.x-.032f*d.y)<margin+(bike?.19f:.122f)&&
                   d.y>-.206f-margin&&d.y<(bike?1.56f:.214f)+margin)return true;
            }
            float near=margin+2.1f;
            foreach(var s in stops){
                if((p-s.pole).sqrMagnitude<(margin+.052f)*(margin+.052f))return true;
                if(s.style==0||(p-s.c).sqrMagnitude>near*near)continue;
                Vector2 q=s.Local(p);
                float u=Mathf.Abs(q.x),r=margin+.055f;
                if(u>1.8f+r||Mathf.Abs(q.y)>.778f+r)continue;
                if(u>1.8f-r||q.y>.778f-r)return true;
                if(s.style==2&&Mathf.Abs(q.x+.15f)<1.06f+margin&&q.y>.11f-margin)return true;
            }
            return false;
        }
        void ReleaseTransit(){
            foreach(var s in stops){
                if(s==null)continue;
                Destroy(s.body);Destroy(s.glass);Destroy(s.board);
            }
            if(shelterPane)Destroy(shelterPane.GetTexture("_BaseMap"));
            Destroy(shelterPane);Destroy(stopBoard);
        }
    }
}
