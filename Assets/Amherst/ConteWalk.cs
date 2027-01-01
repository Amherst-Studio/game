using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Fort River, Hadley. Coordinates follow the town convention (east, south) in metres.
    public sealed partial class Neighborhood
    {
        struct ConteStop {
            internal Vector2 junction, forward;
            internal float height, start, depth;
            internal bool deck;
        }
        sealed class ContePage {
            public List<Tree> trees=new List<Tree>();
            public List<(long offset,int count,int material)> batches=new List<(long,int,int)>();
        }
        readonly Dictionary<Vector2Int,ContePage> contePages=new Dictionary<Vector2Int,ContePage>();
        readonly Dictionary<Vector2Int,List<int>> conteGrid=new Dictionary<Vector2Int,List<int>>();
        readonly Material[] conteMat=new Material[18];
        Texture2D conteWood,conteNormal;
        string conteDir;
        internal Vector2[] conteTrail,conteRoad,conteDrive;
        internal int conteFork;
        float[] conteLevel;
        bool[] conteRaised;
        ConteStop[] conteStops;
        static Vector2Int ConteBin(Vector2 p)=>Vector2Int.FloorToInt(p/10f);
        ContePage ConteCell(Vector2Int cell){
            if(!contePages.TryGetValue(cell,out var page))contePages.Add(cell,page=new ContePage());
            return page;
        }
        void ConteInit(){
            conteDir=Path.Combine(Application.streamingAssetsPath,"Conte");
            string file=Path.Combine(conteDir,"conte.dat");
            if(!File.Exists(file))return;
            using var r=new BinaryReader(File.OpenRead(file));
            if(r.ReadInt32()!=6282)throw new InvalidDataException("Fort River data version");
            Vector2 Point()=>new Vector2(r.ReadSingle(),r.ReadSingle());
            Vector2[] Line(){
                var line=new Vector2[r.ReadInt32()];
                for(int i=0;i<line.Length;i++){line[i]=Point();r.ReadSingle();}
                return line;
            }
            int n=r.ReadInt32();
            conteTrail=new Vector2[n];conteLevel=new float[n];conteRaised=new bool[n];
            for(int i=0;i<n;i++){
                var p=conteTrail[i]=Point();conteLevel[i]=r.ReadSingle();conteRaised[i]=r.ReadBoolean();
                if(i==0)continue;
                var bin=ConteBin(p);
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
                    var key=bin+new Vector2Int(x,y);
                    if(!conteGrid.TryGetValue(key,out var row))conteGrid.Add(key,row=new List<int>());
                    row.Add(i);
                }
            }
            conteStops=new ConteStop[r.ReadInt32()];
            for(int i=0;i<conteStops.Length;i++)conteStops[i]=new ConteStop{
                junction=Point(),height=r.ReadSingle(),forward=Point(),start=r.ReadSingle(),depth=r.ReadSingle(),deck=r.ReadInt32()!=0};
            conteDrive=Line();
            for(int i=r.ReadInt32();i>0;i--)Data.FortGradeNode(r.ReadInt32(),r.ReadInt32(),r.ReadSingle());
            for(int i=r.ReadInt32();i>0;i--){
                var p=Point();float angle=r.ReadSingle(),scale=r.ReadSingle();int id=r.ReadInt32();
                if(id>=24)scale*=.36f;
                var pose=Matrix4x4.TRS(Data.World(p,id>=24?-.04f:-.12f),Quaternion.Euler(0,angle,0),Vector3.one*scale);
                ConteCell(WorldData.Cell(p)).trees.Add(new Tree(id,pose,shrub:id<24?0:id==24?Evergreen13:Rhodo13));
            }
            conteRoad=Line();conteFork=r.ReadInt32();
            for(int i=r.ReadInt32();i>0;i--){
                var cell=new Vector2Int(r.ReadInt32(),r.ReadInt32());
                int m=r.ReadInt32(),vertices=r.ReadInt32();
                ConteCell(cell).batches.Add((r.BaseStream.Position,vertices,m));
                r.BaseStream.Position+=20L*vertices;
            }
            Debug.Log($"Fort River • {n} samples • {conteStops.Length} lookouts • {contePages.Count} streamed blocks");
        }
        static bool ConteLocal(Vector2 p)=>p.x>=-4440&&p.x<=-3900&&p.y>=4990&&p.y<=5620;
        bool ConteNear(Vector2 p,out float y,out bool wet,out float distance){
            y=0;wet=false;distance=100;
            if(!ConteLocal(p)||!conteGrid.TryGetValue(ConteBin(p),out var row))return false;
            float best=64;
            foreach(int i in row){
                var a=conteTrail[i-1];var delta=conteTrail[i]-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,delta)/Mathf.Max(.00001f,delta.sqrMagnitude));
                float sq=(p-a-delta*t).sqrMagnitude;
                if(sq>=best)continue;
                best=sq;y=Mathf.Lerp(conteLevel[i-1],conteLevel[i],t);wet=conteRaised[i-1];
            }
            distance=Mathf.Sqrt(best);
            return best<64;
        }
        static void ConteAxes(in ConteStop stop,Vector2 p,out float u,out float v){
            var d=p-stop.junction;u=Vector2.Dot(d,stop.forward);
            v=d.y*stop.forward.x-d.x*stop.forward.y;
        }
        bool ConteSurface(Vector2 p,float margin,out float y,out bool blocked){
            blocked=false;
            if(!ConteNear(p,out y,out bool wet,out float distance))return false;
            if(distance<.45f){blocked=wet&&margin>=.6f;return true;}
            for(int i=0;i<conteStops.Length;i++){
                var stop=conteStops[i];
                if((stop.junction-p).sqrMagnitude>85)continue;
                ConteAxes(stop,p,out float u,out float v);
                float end=stop.start+stop.depth;
                if(u<.28f||u>end+.2f)continue;
                bool ramp=i==5&&u<stop.start;
                float width=ramp?1f:2.19f;
                if(Mathf.Abs(v)>width+.16f)continue;
                y=Mathf.Lerp(y,stop.height,Mathf.Clamp01((u-.3f)/.6f));
                if(!stop.deck)return true;
                bool bench=!ramp&&Mathf.Abs(u-stop.start-stop.depth*.5f)<1.03f+margin&&
                    (i==5?Mathf.Abs(v):i%2==1||i==8?-v:v)>1.37f-margin;
                blocked=margin>=.6f||bench||u>end-.17f-margin||Mathf.Abs(v)>width-.08f-margin;
                return true;
            }
            if(distance>(wet?1.24f:1.01f))return false;
            blocked=wet&&(distance>.91f-margin||margin>=.6f);
            return true;
        }
        internal Vector2 ConteDeck(int i,float t){
            var stop=conteStops[i];return stop.junction+stop.forward*((stop.start+stop.depth-.68f)*t);
        }
        bool ConteClear(Vector2 p){
            if(conteTrail==null||!ConteLocal(p))return false;
            if(p.y>5368){
                if(p.y<=5494&&Mathf.Abs(p.x+4105-(p.y-5375)*.25f)<9.8f)return true;
                if(p.x> -4137&&p.x< -4064)foreach(var q in conteDrive)if((p-q).sqrMagnitude<22)return true;
            }
            if((p-new Vector2(-4094.5f,5353)).sqrMagnitude<31)return true;
            if(ConteNear(p,out _,out _,out float d)&&d<2.85f)return true;
            foreach(var stop in conteStops){
                ConteAxes(stop,p,out float u,out float v);
                if(u>=0&&u<stop.start+stop.depth+2&&Mathf.Abs(v)<4.2f)return true;
            }
            return false;
        }
        bool ConteSightline(Vector2 p){
            if(!ConteLocal(p)||p.y>5340)return false;
            for(int i=0;i<conteStops.Length;i++){
                var stop=conteStops[i];
                ConteAxes(stop,p,out float u,out float v);
                float reach=i==7?72:i==1||i==4?24:i==5?16:i==8?18:7;
                if(u>-.6f&&u<reach&&Mathf.Abs(v)<4.8f+u*.38f)return true;
            }
            return false;
        }
        Material ConteFinish(int index){
            if(index==0)return lake;
            if(conteMat[index]!=null)return conteMat[index];
            Texture2D Load(string file,bool linear){
                var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name=file,anisoLevel=8};
                if(!t.LoadImage(File.ReadAllBytes(Path.Combine(conteDir,file)),true))throw new InvalidDataException(file);
                return t;
            }
            bool wood=index>=10;
            if(wood&&conteWood==null){conteWood=Load("diff.jpg",false);conteNormal=Load("nor_gl.jpg",true);}
            Texture baseMap=wood?conteWood:Texture2D.whiteTexture;
            if(index<=4){
                var gravel=Resources.Load<Material>("GroundLayers/Gravel");
                if(gravel&&gravel.HasProperty("_BaseMap"))baseMap=gravel.GetTexture("_BaseMap");
            }
            Material m=Lit(baseMap??Texture2D.whiteTexture,index==5?.32f:.17f);
            m.name="Fort River "+index;m.SetFloat("_Cull",0);
            if(wood){
                // Tint already-brown CC0 timber back toward weathered, silver grain.
                float value=new[]{.69f,.81f,.94f,1.03f,1.12f,1.2f,1.27f,1.35f}[index-10];
                m.SetColor("_BaseColor",new Color(value*1.23f,value*1.53f,value*1.79f));
                m.SetTexture("_BumpMap",conteNormal);m.SetFloat("_BumpScale",.64f);m.EnableKeyword("_NORMALMAP");
            }else{
                int rgb=new[]{0,0x655e51,0x877d70,0xa29885,0xb4a995,0x655e59,0x403930,0xdfd9bc,0x719581,0x365643}[index];
                Color tone=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                m.SetColor("_BaseColor",index<=4?Color.Lerp(tone,Color.white,.49f):tone);
            }
            if((wood||index==7)&&m.HasProperty("_EmissionMap")){
                m.SetTexture("_EmissionMap",wood?conteWood:Texture2D.whiteTexture);
                m.EnableKeyword("_EMISSION");
            }
            conteMat[index]=m;
            ConteDaylight();
            return m;
        }
        // Very dark tree canopy on the no-bounce graphics preset. Keep a grain detail floor
        // in daylight only. Scale it out with the same dusk curve as the rest of town.
        float conteSky=-1;
        void ConteDaylight(){
            float light=1-Mathf.Clamp01(Valley.Night);
            for(int i=7;i<conteMat.Length;i++){
                var m=conteMat[i];
                if(!m||i==8||i==9||!m.HasProperty("_EmissionColor"))continue;
                var fill=i==7?new Color(.26f,.24f,.2f):new Color(.39f,.56f,.68f)*Mathf.Lerp(.46f,1f,(i-10)/7f);
                m.SetColor("_EmissionColor",fill*light);
            }
            conteSky=light;
        }
        void ConteAttach(Block block){
            if(!contePages.TryGetValue(block.tile.cell,out var page))return;
            block.grove.RemoveAll(t=>{
                var p=new Vector2(t.pose.m03,-t.pose.m23);
                return ConteClear(p)||ConteSightline(p);
            });
            foreach(var t in page.trees){
                var p=new Vector2(t.pose.m03,-t.pose.m23);
                if(ConteSightline(p)||ConteClear(p))continue;
                block.grove.Add(t);
            }
            if(Valley.Headless||page.batches.Count==0)return;
            using var r=new BinaryReader(File.OpenRead(Path.Combine(conteDir,"conte.dat")));
            foreach(var part in page.batches){
                int n=part.count;
                var v=new Vector3[n];var uv=new Vector2[n];var indices=new int[n];
                r.BaseStream.Position=part.offset;
                for(int j=0;j<n;j++){
                    v[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());indices[j]=j;
                }
                var mesh=new Mesh{name="Fort River • "+block.tile.cell,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                if(n>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=v;mesh.uv=uv;mesh.triangles=indices;
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                (block.bridgeMeshes??=new List<Mesh>()).Add(mesh);
                Make(block.root.transform,mesh.name,mesh,ConteFinish(part.material));
            }
        }
    }
}
