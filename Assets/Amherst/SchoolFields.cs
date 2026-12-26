using System;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        struct FieldLayer {
            public GameObject model;
            public Mesh surface;
            public Vector2 center;
            public float range;
        }
        FieldLayer[] fields;
        // The school sidewalk uses the same floor test as the other streets.
        readonly System.Collections.Generic.List<Vector3> schoolWalk=new();
        WorldData.Footprint[] rails;
        Vector2[] schoolCurb;
        bool OverSchoolWalk(Vector2 p){
            if(p.x<253||p.x>280||p.y<1033||p.y>1125)return false;
            for(int j=1;j<schoolCurb.Length;j++){
                Vector2 q=schoolCurb[j-1],d=schoolCurb[j]-q;
                var nearest=q+d*Mathf.Clamp01(Vector2.Dot(p-q,d)/d.sqrMagnitude);
                if((p-nearest).sqrMagnitude<2.91f*2.91f)return true;
            }
            return false;
        }
        void KeepWalkOpen(Block block){
            if(block.tile.cell!=new Vector2Int(1,7))return;
            // The older canopy survey sees crowns above the sidewalk.
            // Prevent branches and understory from rooting in concrete.
            block.grove.RemoveAll(t=>OverSchoolWalk(new Vector2(t.pose.m03,-t.pose.m23)));
        }
        Material[] fieldMats;
        Texture2D fieldWireMask;
        Material FieldWireMaterial(){
            // Sample one diamond repeat. Mips converge to the average wire coverage.
            const int size=128;
            fieldWireMask=new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
            var pixels=new Color32[size*size];
            for(int i=0;i<pixels.Length;i++){
                int x=i%size,y=i/size;
                bool wire=(x+y+1)%size<12||(x-y+size)%size<12;
                pixels[i]=new Color32(0,0,0,wire?(byte)240:(byte)0);
            }
            fieldWireMask.SetPixels32(pixels);fieldWireMask.Apply(true,true);
            var wireMat=new Material(Resources.Load<Material>("FieldWire"));
            wireMat.SetTexture("_BaseMap",fieldWireMask);
            return wireMat;
        }
        static readonly string[] fieldSkin={"Cinder","CourtPair","Infield","Softball"};
        void LoadFields(){
            var file=Resources.Load<TextAsset>("SchoolFields");
            fieldMats=new Material[10];fieldMats[0]=walls;
            var source=Resources.Load<Material>("Roadbed");
            for(int j=0;j<fieldSkin.Length;j++){
                var tex=Resources.Load<Texture2D>(fieldSkin[j]);
                tex.anisoLevel=14;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
                tex.mipMapBias=-.28f;
                var mat=new Material(source);
                mat.SetTexture("_BaseColorMap",tex);
                mat.SetTextureScale("_DetailMap",j==0?new Vector2(36,18):j==1?new Vector2(7,8):new Vector2(12,12));
                mat.SetFloat("_DetailAlbedoScale",.84f);mat.SetFloat("_DetailNormalScale",.56f);
                fieldMats[j+1]=mat;
            }
            fieldMats[5]=FieldWireMaterial();
            fieldMats[6]=fleet.WindowMaterial;fieldMats[8]=fleet.ShadeMaterial;
            fieldMats[7]=Lit(Resources.Load<Texture2D>("SchoolLettering"),.34f);
            fieldMats[9]=Lit(swatches,.37f);
            FieldsWet(0);
            using(var input=new BinaryReader(new MemoryStream(file.bytes))){
                var info=JObject.Parse(Encoding.UTF8.GetString(input.ReadBytes(input.ReadInt32())));
                rails=Array.ConvertAll(info["barriers"].ToObject<float[][]>(),b=>
                  new WorldData.Footprint{center=new Vector2(b[0],b[1]),half=new Vector2(b[3]*.5f,b[4]*.5f),
                      sin=Mathf.Sin(b[2]),cos=Mathf.Cos(b[2]),poly=Array.Empty<Vector2>()});
                schoolCurb=Array.ConvertAll(info["schoolEdge"].ToObject<float[][]>(),q=>new Vector2(q[0],q[1]));
                var buses=info["buses"].ToObject<float[][]>();
                var list=(JArray)info["inventory"];
                fields=new FieldLayer[list.Count];
                for(int j=0;j<fields.Length;j++){
                    var part=list[j];int slot=(int)part["tex"],n=(int)part["count"]*3;
                    var raw=input.ReadBytes(n*24);
                    if(raw.Length!=n*24)throw new InvalidDataException("Playing field size");
                    Mesh mesh;
                    if((bool)part["walk"]){
                        var buffers=DecodeSurface(raw,-1);
                        var points=buffers.vertices;
                        for(int i=0;i<n;i+=3){
                            var a=points[i];var b=points[i+1]-a;var c=points[i+2]-a;
                            if(Mathf.Abs(b.x*c.z-b.z*c.x)<1e-6f)continue;
                            schoolWalk.Add(a);schoolWalk.Add(points[i+1]);schoolWalk.Add(points[i+2]);
                        }
                        mesh=UploadSurface(buffers,-1);
                    }
                    else if(slot==0||slot==9)mesh=ToMesh(raw);
                    else {
                        var buffers=DecodeSurface(raw,-1);
                        for(int i=0;i<n;i++){
                            int k=(n+i)*12;
                            buffers.uv[i]=new Vector2(BitConverter.ToSingle(raw,k+4),BitConverter.ToSingle(raw,k+8));
                        }
                        mesh=UploadSurface(buffers,-1);
                    }
                    var p=mesh.bounds.center;
                    GameObject model;
                    if(slot>=6){
                        // Reuse the wheel, frame, glass and label vertices across the yard.
                        model=new GameObject((string)part["name"]);
                        model.transform.SetParent(transform,false);
                        foreach(var b in buses){
                            var child=Make(model.transform,"Bus",mesh,fieldMats[slot]);
                            var slope=Quaternion.AngleAxis(Mathf.Atan(b[4])*Mathf.Rad2Deg,Vector3.right);
                            child.transform.SetPositionAndRotation(new Vector3(b[0],b[1],-b[2]),
                                Quaternion.AngleAxis(b[3]*Mathf.Rad2Deg,Vector3.up)*slope);
                            child.transform.localScale=new Vector3(1,1,b[5]);
                        }
                        p=new Vector3(270,0,-570);
                    }else model=Make(transform,(string)part["name"],mesh,fieldMats[slot]);
                    fields[j]=new FieldLayer{model=model,surface=mesh,center=new Vector2(p.x,-p.z),range=(float)part["range"]};
                    model.SetActive(false);
                }
                if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Playing field pack");
            }
            Resources.UnloadAsset(file);
        }
        void FieldsWet(float wet){
            for(int i=1;i<=4;i++){
                bool court=i==2;
                fieldMats[i].SetFloat("_Smoothness",court?.245f+.36f*wet:.093f+.225f*wet);
                fieldMats[i].SetColor("_BaseColor",Color.Lerp(Color.white,new Color(.63f,.68f,.72f),wet));
            }
        }
        void FieldRange(Vector2 player){
            foreach(var f in fields){
                float d=f.range+(f.model.activeSelf?38:0);
                bool show=(player-f.center).sqrMagnitude<d*d;
                if(show!=f.model.activeSelf)f.model.SetActive(show);
            }
        }
        bool FieldBlocked(Vector2 p,float margin){
            if(p.x< -155||p.x>365||p.y<385||p.y>1340||p.y>600&&p.y<820)return false;
            foreach(var r in rails)if(r.Contains(p,margin))return true;
            return false;
        }
        static bool MownField(Vector2 p){
            if(p.y<396||p.y>1321||p.x< -145||p.x>350)return false;
            if(p.y<537)return p.x>79&&p.x<332;
            if(p.y>1132)return p.x>38&&p.x<138;
            if(p.y<856||p.y>1103)return false;
            return p.y<941?p.x> -16&&p.x<225:p.x<66;
        }
        void ReleaseFields(){
            Destroy(fieldWireMask);
            if(fields!=null)foreach(var f in fields)Destroy(f.surface);
            if(fieldMats!=null)for(int j=1;j<fieldMats.Length;j++)if(j!=6&&j!=8)Destroy(fieldMats[j]);
        }
    }
}
