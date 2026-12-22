using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        const int Overhead=-9,Side=-10,Hanger=-11,Footing=-12,Bracket=-13,
            Case=-14,Push=-15,Post=-16,Person=-17,Palm=-18,Digit=-19;
        readonly Dictionary<int,Mesh> hardware=new Dictionary<int,Mesh>();
        Material amber,white;
        struct Indicator {
            public Matrix4x4 face;
            public Streets.Cycle cycle;
        }
        Texture2D lensGrid;
        Material unlitLens;
        // A shallow polycarbonate dome in front of a regular array of
        // diodes. The mip chain integrates individual diodes at a distance.
        void MakeLenses(){
            const int steps=36,rings=6;
            var v=new Vector3[1+steps*rings];var uv=new Vector2[v.Length];
            var idx=new List<int>();v[0]=new Vector3(0,0,-.5f);uv[0]=new Vector2(.5f,.5f);
            for(int j=0;j<rings;j++)for(int i=0;i<steps;i++){
                int k=1+j*steps+i,next=1+j*steps+(i+1)%steps;
                float a=i*(2*Mathf.PI/steps),r=(j+1f)/rings;
                float x=Mathf.Cos(a)*r*.5f,y=Mathf.Sin(a)*r*.5f;
                v[k]=new Vector3(x,y,-.5f*(1-r*r));uv[k]=new Vector2(.5f+x,.5f+y);
                idx.Add(j==0?0:k-steps);idx.Add(next);idx.Add(k);
                if(j==0)continue;
                idx.Add(k-steps);idx.Add(next-steps);idx.Add(next);
            }
            solids[2]=new Mesh{name="Traffic lens",vertices=v,uv=uv};
            solids[2].SetTriangles(idx,0);solids[2].RecalculateNormals();solids[2].RecalculateTangents();
            const int width=192;
            var pixels=new Color32[width*width];
            for(int y=0;y<width;y++)for(int x=0;x<width;x++){
                var p=new Vector2(x+.5f,y+.5f);
                float r=(p-Vector2.one*(width*.5f)).magnitude/(width*.5f);
                float row=Mathf.Floor(p.y/12);
                var dot=new Vector2(Mathf.Repeat(p.x+6*(row%2),12)-6,Mathf.Repeat(p.y,12)-6);
                float edge=1-Mathf.SmoothStep(0,.96f,Mathf.InverseLerp(.76f,1,r));
                float light=Mathf.Clamp01(.265f+.95f*Mathf.Exp(-dot.sqrMagnitude*.056f));
                pixels[x+width*y]=Color.white*(.032f+edge*(1-.19f*r*r)*light);
            }
            lensGrid=new Texture2D(width,width,TextureFormat.RGBA32,true,true){filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            lensGrid.SetPixels32(pixels);lensGrid.Apply(true,true);
            unlitLens=Lit(lensGrid,.51f);
            unlitLens.SetColor("_BaseColor",new Color(.029f,.043f,.047f));
            for(int i=0;i<3;i++){
                var m=lamps[i]=new Material(Resources.Load<Material>("AutoFinish")){enableInstancing=true};
                var c=i==0?new Color(1,.008f,.002f):i==1?new Color(1,.48f,.008f):new Color(.008f,1,.26f);
                m.SetTexture("_BaseColorMap",lensGrid);
                m.SetTexture("_MaskMap",Texture2D.whiteTexture);
                m.SetFloat("_MetallicRemapMax",.07f);m.SetFloat("_SmoothnessRemapMax",.45f);
                m.SetColor("_BaseColor",new Color(.093f,.09f,.084f));
                m.SetTexture("_EmissiveColorMap",lensGrid);
                m.SetColor("_EmissiveColor",c*(i==2?13500:20000));
            }
        }
        void LoadSignals(){
            Data.controls.LoadWalks(Resources.Load<TextAsset>("WalkGrid").text);
            using(var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("SignalSet").bytes))){
                var list=JArray.Parse(System.Text.Encoding.UTF8.GetString(input.ReadBytes(input.ReadInt32())));
                int id=Overhead;
                foreach(var part in list){
                    var mesh=ToMesh(input.ReadBytes((int)part["n"]*72));
                    mesh.name=(string)part["name"];
                    hardware.Add(id,mesh);visible.Add(id,new List<Matrix4x4>());id--;
                }
            }
            amber=Solid(new Color(1,.42f,.02f));
            amber.SetColor("_EmissiveColor",new Color(1,.162f,.004f)*7900);
            white=Solid(Color.white);white.SetColor("_EmissiveColor",new Color(.93f,.982f,1)*6900);
        }
        void ReleaseSignals(){
            Destroy(amber);Destroy(white);
            foreach(var m in hardware.Values)Destroy(m);
        }
        void DrawSignalSet(int id,int count){
            var rp=new RenderParams(id>Person?walls:id==Person?white:amber){
                shadowCastingMode=id>Person?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true
            };
            Graphics.RenderMeshInstanced(rp,hardware[id],0,buffer,count);
        }
        void Head(Transform mast,Streets.Approach bar,Vector3 at,bool side){
            var root=mast.localToWorldMatrix*Matrix4x4.TRS(at,Quaternion.identity,Vector3.one*(side?.91f:1f));
            fitting.Add(side?Side:Overhead,root);
            for(int k=0;k<3;k++){
                var lens=root*Matrix4x4.TRS(new Vector3(0,(1-k)*.435f,-.123f),Quaternion.identity,new Vector3(.305f,.305f,.055f));
                fitting.lights.Add(new SignalLamp{pose=lens,color=k,approach=bar});
            }
        }
        void Corner(Transform parent,Streets.Station s){
            var t=Frame(parent,Data.World(s.pos),-s.dir);
            var m=t.localToWorldMatrix;
            if(!s.share){
                fitting.Add(Post,m);
                fitting.Add(Push,m*Matrix4x4.Translate(new Vector3(0,1.115f,-.092f)));
            }
            float depth=s.share?.423f:.239f;
            for(int j=0;j<2;j++)Shape(t,0,black,0,2.398f+.21f*j,-depth*.5f,.083f,.057f,depth);
            var box=m*Matrix4x4.Translate(new Vector3(0,2.503f,-depth));
            fitting.Add(Case,box);
            fitting.indicators.Add(new Indicator{cycle=s.cycle,face=box*Matrix4x4.Translate(new Vector3(0,0,-.18f))});
        }
        void DrawWalk(Indicator post){
            var c=post.cycle;
            var state=c.At(RoadTime);
            var symbol=post.face*Matrix4x4.Translate(new Vector3(-.164f,0,0));
            if(state==Streets.Indication.Walk)visible[Person].Add(symbol);
            else if(state==Streets.Indication.Clearance){
                if(Mathf.Repeat(RoadTime-c.CountAt,1)<.6f)visible[Palm].Add(symbol);
                int n=c.Left(RoadTime);
                if(n>=10)visible[Digit-n/10].Add(post.face*Matrix4x4.Translate(new Vector3(.048f,0,0)));
                visible[Digit-n%10].Add(post.face*Matrix4x4.Translate(new Vector3(.203f,0,0)));
            }else visible[Palm].Add(symbol);
        }
    }
}
