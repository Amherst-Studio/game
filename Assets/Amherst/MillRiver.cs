using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        GameObject river;
        Material masonry,cascade;
        readonly Mesh[] riverMeshes=new Mesh[7];
        // Clip the upper pond to the weir so it cannot cover the lower reach.
        static void WaterTriangle(List<Vector3> bed,List<int> indices,int a,int b,int c){
            float Side(Vector3 p)=>p.x+352.3f-(2866.1f-p.z)*.08276f;
            if(bed[a].z<=2832||bed[a].z>=2867||Mathf.Min(Side(bed[a]),Mathf.Min(Side(bed[b]),Side(bed[c])))>=0){
                indices.Add(a);indices.Add(b);indices.Add(c);return;
            }
            int first=-1,last=-1;
            void Emit(int i){
                if(first<0)first=i;
                else if(last!=first){indices.Add(first);indices.Add(last);indices.Add(i);}
                last=i;
            }
            void Edge(int i,int j){
                float x=Side(bed[i]),y=Side(bed[j]);
                if(x>=0)Emit(i);
                if(x*y<0){
                    bed.Add(Vector3.Lerp(bed[i],bed[j],x/(x-y)));
                    Emit(bed.Count-1);
                }
            }
            Edge(a,b);Edge(b,c);Edge(c,a);
        }

        // The survey encodes travel time on the sheet and negative downstream distance on spray.
        Vector2[] cascadeUV,sprayUV;
        int[] sprayIndices;
        void MoveCascade(float time){
            if(!river||!river.activeInHierarchy||cascadeUV==null)return;
            if(!waterOn18)cascade.SetTextureOffset("_BaseMap",Vector2.down*time);
            // Particles/Unlit reads UV0 directly, without Lit's base-map transform.
            var drift=new Vector2(.04f,-.26f)*time;
            for(int i=0;i<sprayIndices.Length;i++)cascadeUV[sprayIndices[i]]=sprayUV[i]+drift;
            riverMeshes[3].uv=cascadeUV;
        }
        void CascadeFaces(Mesh mesh,int[] order,Vector2[] flow){
            var sheet=new List<int>();var spray=new List<int>();
            var colors=new Color[flow.Length];
            for(int i=0;i<order.Length;i+=3){
                bool foam=flow[i].y+flow[i+1].y+flow[i+2].y<0;
                for(int j=i;j<i+3;j++){
                    (foam?spray:sheet).Add(order[j]);
                    float u=flow[j].x,d=-flow[j].y;
                    float fade=Mathf.Clamp01((d-1)/1.1f)*Mathf.Clamp01((11-d)/6)
                        *Mathf.Clamp01((u+1.8f)/2.65f)*Mathf.Clamp01((17.6f-u)/3.3f);
                    colors[j]=new Color(1,1,1,foam?Mathf.Lerp(.12f,1,fade):1);
                    flow[j]=new Vector2(u/3,foam?d/3:-d);
                }
            }
            cascadeUV=flow;
            sprayIndices=spray.ToArray();
            sprayUV=new Vector2[sprayIndices.Length];
            for(int i=0;i<sprayIndices.Length;i++)sprayUV[i]=flow[sprayIndices[i]];
            mesh.MarkDynamic();
            mesh.uv=flow;mesh.colors=colors;mesh.subMeshCount=2;
            mesh.SetTriangles(sheet,0);mesh.SetTriangles(spray,1);
        }
        void LoadRiver(){
            course=Way("mill280487388");path=Way("beach545329497");
            river=new GameObject("Mill River · Puffer’s Pond");
            river.transform.SetParent(transform,false);
            var tex=Resources.Load<Texture2D>("MillMaterials");
            tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;
            masonry=Lit(tex,.217f);
            cascade=new Material(Resources.Load<Material>("Fx/Falls"));
            var stream=WaterStream18();     // looks like lake until Water18.cs gives it a current
            var file=Resources.Load<TextAsset>("MillRiver");
            using var input=new BinaryReader(new MemoryStream(file.bytes));
            string[] names={"Dressed stone and footbridge","Mill Street crossing","South Beach","Cascade","Mill River · lower reach","Deck"};
            for(int k=0;k<names.Length;k++){
                int size=input.ReadInt32();
                if(size<=0||size%60!=0)throw new InvalidDataException("Mill River triangle stream");
                int n=size/20;
                var v=new Vector3[n];var st=new Vector2[n];var order=new int[n];
                for(int j=0;j<n;j++){
                    v[j]=new Vector3(input.ReadSingle(),input.ReadSingle(),-input.ReadSingle());
                    order[j]=j+(j%3==0?0:j%3==1?1:-1);
                }
                for(int j=0;j<n;j++)st[j]=new Vector2(input.ReadSingle(),input.ReadSingle());
                var mesh=riverMeshes[k]=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,uv=st};
                if(k==3)CascadeFaces(mesh,order,st);
                else mesh.SetTriangles(order,0);
                if(k==4){WaterFrame(mesh,v);Swim21Keep(v,order);}
                else {mesh.RecalculateNormals();mesh.RecalculateTangents();}
                mesh.RecalculateBounds();
                if(k!=3)mesh.UploadMeshData(k!=4);
                if(k==5)continue;
                var part=Make(river.transform,names[k],mesh,k==4?stream:k==3?cascade:masonry);
                if(k==4)WaterRegister(part,new Vector2(-.72f,.12f));
                if(k==3)part.GetComponent<MeshRenderer>().sharedMaterials=new[]{cascade,Resources.Load<Material>("Fx/Spray")};
                if(k>=3)part.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            Resources.UnloadAsset(file);
            // Separate tailwater levels below the falls. The bed clips the edges.
            void Pool(int i,float x,float z,float X,float Z,float h){
                var mesh=riverMeshes[i]=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,
                    vertices=new[]{new Vector3(x,h,-z),new Vector3(x,h,-Z),new Vector3(X,h,-Z),new Vector3(X,h,-z)},
                };
                WaterFrame(mesh,mesh.vertices);Swim21Keep(mesh.vertices,new[]{0,1,2,2,3,0});
                mesh.SetTriangles(new[]{0,1,2,2,3,0},0);
                mesh.RecalculateBounds();
                var water=Make(river.transform,"Mill River",mesh,stream);
                WaterRegister(water,new Vector2(-.53f,.1f));
                water.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            Pool(6,-386,-2870,-348,-2827,-34.09f);

            river.SetActive(false);
        }
        static readonly Vector2Int millBridge=new Vector2Int(-3,-20);
        // Lower the visible riverbed only. The original, unbroken heightfield
        // remains the tyre collider and the baked deck uses identical triangles.
        // On a reading thread, so that the ground of this square is cut once.
        void LowerBridgeBed(Vector2Int cell,ReadBuffers packet){
            if(cell!=millBridge){FortLower(cell,packet);return;}
            var vertices=packet.terrain;
            packet.contact=(Vector3[])vertices.Clone();
            for(int j=0;j<vertices.Length;j++){
                var p=vertices[j];
                if(p.x>=-396&&p.x<=-384&&p.z>=2838&&p.z<=2856)vertices[j].y=-35.57f;
            }
            PrepareGrid(packet);
        }
        void BridgeBed(Block block,int[] triangles){
            if(block.tile.cell!=millBridge&&!fortCuts.Contains(block.tile.cell))return;
            block.bridgeContact=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,vertices=block.tile.scratch.contact,triangles=triangles};
            if(block.tile.cell==millBridge)Make(block.root.transform,"Mill Street · asphalt",riverMeshes[5],groundLooks[1]);
        }
        void ReleaseRiver(){
            foreach(var mesh in riverMeshes)Destroy(mesh);
            Destroy(cascade);Destroy(masonry);Destroy(stream18);
        }
        static float MillX(float z)=>-391.6f+(z+2859.7f)*(z< -2859.7f?3.6f/13.8f:3.3f/26.2f);
        // The geographic records contain centre lines. Sample them by axis
        // for both collision and the vegetation mask without per-frame allocation.
        static Vector2[] course,path;
        static Vector2[] Way(string key){
            var a=(Newtonsoft.Json.Linq.JArray)Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("MillSurvey").text)[key];
            var list=new Vector2[a.Count];
            for(int i=0;i<list.Length;i++)list[i]=new Vector2((float)a[i][0],(float)a[i][1]);
            return list;
        }
        static float Course(float x){
            int i=1;while(i<course.Length-1&&x<course[i].x)i++;
            var a=course[i-1];var b=course[i];
            return Mathf.Lerp(a.y,b.y,(x-a.x)/(b.x-a.x));
        }
        static float PathX(float z){
            int i=1;while(i<path.Length-1&&z<path[i].y)i++;
            var a=path[i-1];var b=path[i];
            return Mathf.Lerp(a.x,b.x,(z-a.y)/(b.y-a.y));
        }
        static float Radius(float x)=>6.25f+.65f*Mathf.Sin(x*.344f)+.45f*Mathf.Sin(x*.923f)+Mathf.Clamp((-x-452)*.74f,0,5);
        bool RiverOpening(Vector2 p){
            // Share the drawn river footprint with ground cover and tree
            // placement. Preserve reeds planted deliberately at the margin.
            if(fortQuads.ContainsKey(WorldData.Cell(p))&&FortSample(p,out float level,out float bed)&&bed<level+.09f)return true;
            if(RiverWetRoot(p))return true;
            if(p.y< -2919||p.y> -2770)return false;
            if(p.x> -475&&p.x< -344){
                if(p.x< -398)return Mathf.Abs(p.y-Course(p.x))<Radius(p.x)+1.35f;
                if(Mathf.Abs(p.x-MillX(p.y))<6.2f&&p.y>=-2872&&p.y<=-2822)return true;
                return Mathf.Abs(p.y-Course(p.x))<10.3f+Mathf.Max(0,p.x+385)*.263f;
            }
            return p.x> -197&&p.x< -146&&p.y< -2842&&(p.y> -2859||Mathf.Abs(p.x-PathX(p.y))<3);
        }
        void BankPlants(Block block,Vector2 origin){
            if(origin.y< -3024||origin.y> -2760||origin.x< -576||origin.x>=-144)return;
            var rng=new System.Random(8235+block.tile.cell.x*431+block.tile.cell.y);
            float R()=>(float)rng.NextDouble();
            void Plant(float x,float z,float scale,bool tree=false){
                var p=new Vector2(x,z);
                if(WorldData.Cell(p)!=block.tile.cell)return;
                var y=Data.Height(p);
                if(x< -395&&y< -34.47f+(x+395)*.016f||x>=-395&&y< -34.36f)return;
                float spin=360*R();
                float breadth=scale*(.91f+.5f*R());
                var root=Data.World(p,-.17f-.34f*scale);
                int id=tree?9+rng.Next(9):6+rng.Next(3);
                var size=tree?new Vector3(scale,1.15f+.47f*R(),scale):
                    new Vector3(breadth,Mathf.Min(.326f,scale*(.4f+.34f*R())),breadth);
                block.Add(id,Matrix4x4.TRS(root,Quaternion.Euler(0,spin,0),size));
            }
            if(origin.x<=-288){
                for(int i=0;i<630;i++){
                    float x=-472+R()*121;
                    if(x> -399&&x< -382)continue;
                    float width=x< -399?Radius(x):9.4f+.26f*(x+384);
                    float offset=width+R()*7.7f;
                    float z=Course(x)+(i%2==0?offset:-offset);
                    if(Mathf.Abs(x-MillX(z))<5.7f||Mathf.Abs(z+2824)<2)continue;
                    Plant(x,z,.115f+.318f*R());
                    if(i%17==1&&offset-width>2)Plant(x,z,.75f+R()*.52f,true);
                }
            }
            if(origin.x==-288){
                for(int i=0;i<141;i++){
                    float z=-2857-R()*30,x=PathX(z)+(i%2==0?1:-1)*(3.6f+R()*10);
                    if(Mathf.Abs(z+2862)<2||x> -152)continue;
                    Plant(x,z,.08f+R()*.19f);
                }
                for(int i=0;i<108;i++){
                    float x=-210+R()*65;
                    if(Mathf.Abs(x+168)<4)continue;
                    float z=x< -177?-2850-(x+177)*.2f:-2850-(x+177)*.166f;
                    Plant(x,z-R()*.95f,.059f+R()*.113f);
                }
            }
        }
        static bool RiverBlocked(Vector2 p,float margin){
            if(p.y< -2874||p.y> -2772)return false;
            if(p.x> -475&&p.x< -346){
                float w=p.x-MillX(p.y);
                float lead=Mathf.Max(0,Mathf.Abs(p.y+2846.6f)-13.1f);
                if(Mathf.Abs(w)<5.3f&&lead<=10){
                    float gap=w<0?2.18f+.113f*lead:4.11f;
                    if(Mathf.Abs(w)+margin>=gap)return true;
                }
                if(p.x< -395)return Mathf.Abs(p.y-Course(p.x))<Radius(p.x);
                if(p.x> -385)return Mathf.Abs(p.y-Course(p.x))<9+Mathf.Max(0,p.x+385)*.235f;
            }
            if(p.x> -216&&p.x< -142){
                if(Mathf.Abs(p.x+164.59f)<1.28f+margin&&Mathf.Abs(p.y+2855.1f-(p.x+164.59f)*.48f)<.34f+margin)return true;
                if(Mathf.Abs(p.x+170.38f)<.15f+margin&&p.y> -2855&&p.y< -2850.25f+margin)return true;
                float line=p.x< -177.2f?-2849.9f-(p.x+177.2f)*.204f:p.x< -166?-2849.9f-(p.x+177.2f)*.06f:-2850.6f-(p.x+165.76f)*.227f;
                if(Mathf.Abs(p.y-line)<.24f+margin&&(p.x< -170.5f+margin||p.x> -165.76f-margin||margin>.6f))return true;
            }
            return false;
        }
    }
}
