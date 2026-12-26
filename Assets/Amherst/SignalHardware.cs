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
            public WalkSign18 sign18;       // null: drawn the old way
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
                var m=lamps[i]=Valley.NewMaterial("LitEmissive");
                var c=i==0?new Color(1,.008f,.002f):i==1?new Color(1,.48f,.008f):new Color(.008f,1,.26f);
                m.SetTexture("_BaseMap",lensGrid);
                m.SetFloat("_Metallic",.07f);m.SetFloat("_Smoothness",.45f);
                m.SetColor("_BaseColor",new Color(.093f,.09f,.084f));
                m.SetTexture("_EmissionMap",lensGrid);
                LitGlow.Set(m,c*(i==2?13500:20000));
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
            LitGlow.Set(amber,new Color(1,.162f,.004f)*7900);
            white=Solid(Color.white);LitGlow.Set(white,new Color(.93f,.982f,1)*6900);
        }
        void ReleaseSignals(){
            Destroy(amber);Destroy(white);
            foreach(var m in hardware.Values)Destroy(m);
        }
        // Signal heads, posts, buttons and walk signs as ordinary renderers (issue 118), under the block's root so that they
        // go with it. Called when a block loads, after its roads; the switch is read here. The poses also stay in
        // block.elements, because SolidWorld.cs makes the collision shapes from them.
        void StandSignals18(Block b){
            for(int i=signalsLeft18.Count-1;i>=0;i--)if(!signalsLeft18[i].block.root)signalsLeft18.RemoveAt(i);
            var pieces=new List<(int id,Matrix4x4 pose)>();
            for(int id=Overhead;id>=Post;id--)
                if(b.elements.TryGetValue(id,out var poses))foreach(var pose in poses)pieces.Add((id,pose));
            if(pieces.Count==0&&b.indicators.Count==0)return;
            Solid18.Part part=null;
            if(Solid18.New){
                var signs=new List<(WalkSign18 sign,Matrix4x4 face)>(b.indicators.Count);
                for(int i=0;i<b.indicators.Count;i++){
                    var post=b.indicators[i];post.sign18=new WalkSign18();b.indicators[i]=post;
                    signs.Add((post.sign18,post.face));
                }
                part=Solid18.Load(b.root.transform,"Signals",pieces.Count+3*signs.Count,(home,i)=>{
                    if(i<pieces.Count)return Solid18.Stand(home,"Signal "+pieces[i].id,hardware[pieces[i].id],walls,pieces[i].pose,
                        ShadowCastingMode.On).gameObject;
                    int k=(i-pieces.Count)%3;var at=signs[(i-pieces.Count)/3];
                    var r=Solid18.Stand(home,"Walk sign",hardware[k==0?Palm:Digit],amber,
                        at.face*Matrix4x4.Translate(new Vector3(k==0?-.164f:k==1?.048f:.203f,0,0)),ShadowCastingMode.Off);
                    r.enabled=false;            // until the sign shows something
                    if(k==0)at.sign.figure=r;else if(k==1)at.sign.tens=r;else at.sign.ones=r;
                    return r.gameObject;
                });
                signalsStand18=true;
            }
            signalsLeft18.Add((b,part));
        }
        // Blocks whose signals are not all made yet, or stand the old way. Empty while driving in a loaded street.
        readonly List<(Block block,Solid18.Part part)> signalsLeft18=new List<(Block,Solid18.Part)>();
        bool signalsStand18;
        void DrawSignalsLeft18(int id,in RenderParams rp){
            for(int i=signalsLeft18.Count-1;i>=0;i--){
                var (block,part)=signalsLeft18[i];
                if(!block.root||part!=null&&part.Done){signalsLeft18.RemoveAt(i);continue;}
                if(!block.elements.TryGetValue(id,out var poses)||!GeometryUtility.TestPlanesAABB(planes,block.bounds))continue;
                // They are made in this order: all of one id, then the next.
                int stands=part!=null?part.Made:0;
                for(int k=Overhead;k>id;k--)if(block.elements.TryGetValue(k,out var before))stands-=before.Count;
                stands=Mathf.Clamp(stands,0,poses.Count);
                if(stands<poses.Count)Graphics.RenderMeshInstanced(rp,hardware[id],0,poses,poses.Count-stands,stands);
            }
        }
        // A walk sign blinks and counts down, so its hand and its two digits stay separate objects. They are touched only
        // when what the sign shows changes, about twice a second.
        sealed class WalkSign18 {
            public MeshRenderer figure,tens,ones;
            Mesh symbol,ten,one;
            public bool Ready=>ones;            // the last one made
            public void Show(Mesh a,Material paint,Mesh b,Mesh c){
                if(symbol!=a){symbol=a;Swap(figure,a);if(a!=null)figure.sharedMaterial=paint;}
                if(ten!=b){ten=b;Swap(tens,b);}
                if(one!=c){one=c;Swap(ones,c);}
            }
            static void Swap(MeshRenderer r,Mesh mesh){
                if(mesh!=null)r.GetComponent<MeshFilter>().sharedMesh=mesh;
                r.enabled=mesh!=null;
            }
        }
        void ShowWalk18(WalkSign18 sign,Streets.Cycle c){
            var state=c.At(RoadTime);
            Mesh symbol=null,ten=null,one=null;
            if(state==Streets.Indication.Clearance){
                if(Mathf.Repeat(RoadTime-c.CountAt,1)<.6f)symbol=hardware[Palm];
                int n=c.Left(RoadTime);
                if(n>=10)ten=hardware[Digit-n/10];
                one=hardware[Digit-n%10];
            }else symbol=hardware[state==Streets.Indication.Walk?Person:Palm];
            sign.Show(symbol,state==Streets.Indication.Walk?white:amber,ten,one);
        }
        void DrawSignalSet(int id,int count){
            var rp=new RenderParams(id>Person?walls:id==Person?white:amber){
                shadowCastingMode=id>Person?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true
            };
            if(signalsStand18&&id>Person){DrawSignalsLeft18(id,rp);return;}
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
            if(post.sign18!=null&&post.sign18.Ready){ShowWalk18(post.sign18,c);return;}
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
