using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed class Lord124Kit{
            internal readonly Props32Dress.Pair[] parts=new Props32Dress.Pair[7];
            internal Texture2D swatch;
            internal Material props,flare;
            internal Material[] lord126Trim;
            internal bool ready;
        }
        Lord124Kit lord124Kit;
        internal void Lord124Load(){
            if(lord124Kit!=null||Valley.Headless||coop16ServerOn)return;
            lord124Kit=new Lord124Kit();
            StartCoroutine(Lord124Read(lord124Kit));
        }
        IEnumerator Lord124Read(Lord124Kit kit){
            var cloth=Resources.LoadAsync<Material>("Props32People/Cloth");
            yield return cloth;
            while(lord124Kit==kit&&!Events16FolkReady)yield return null;
            if(lord124Kit!=kit)yield break;
            var fabric=(Material)cloth.asset;
            var brass=new Material(fabric){name="Aged brass"};
            brass.DisableKeyword("_METALLICSPECGLOSSMAP");
            brass.SetFloat("_Metallic",.67f);
            brass.SetFloat("_Smoothness",.61f);
            kit.lord126Trim=new[]{fabric,brass};
            string path=Path.Combine(Application.streamingAssetsPath,"Lord124.bytes");
            using var input=new BinaryReader(File.OpenRead(path));
            var skin=folk9Prefabs[Lord124Officer].GetComponent<People20Rig>().skin;
            var bones=skin.bones;
            var bind=skin.sharedMesh.bindposes;
            var map=new int[input.ReadByte()];
            for(int i=0;i<map.Length;i++)map[i]=Index(input.ReadString());
            int Index(string name){
                for(int i=0;i<bones.Length;i++)if(bones[i]&&bones[i].name==name)return i;
                throw new InvalidDataException("Missing Lord bone "+name);
            }
            Vector3 Rest(string name)=>bind[Index(name)].inverse.MultiplyPoint3x4(Vector3.zero);
            // Recover the FBX axes and units without depending on the actor's current pose.
            Vector3 hip=Rest("pelvis"),height=Rest("head")-hip;
            var right=(Rest("thigh_r")-Rest("thigh_l")).normalized;
            var up=Vector3.ProjectOnPlane(height,right).normalized;
            var front=Vector3.Cross(right,up);
            bool mirror=Vector3.Dot(front,Rest("ball_l")-Rest("foot_l"))<0;
            if(mirror)front=-front;
            float scale=height.magnitude/input.ReadSingle();
            Vector3 Rotate(Vector3 p)=>p.x*right+p.y*up+p.z*front;
            for(int i=0;i<7;i++)kit.parts[i]=new Props32Dress.Pair();
            for(int level=0;level<2;level++)for(int i=0;i<3;i++){
                yield return null;
                if(lord124Kit!=kit)yield break;
                var mesh=Cars18.Import(input,"Lord126 "+i+" LOD"+level,true);
                if(level==0)kit.parts[i].near=mesh;
                else kit.parts[i].far=mesh;
                if(i<2){
                    var p=mesh.vertices;
                    var normals=mesh.normals;
                    var weights=new BoneWeight[p.Length];
                    var data=input.ReadBytes(p.Length*8);
                    for(int j=0;j<p.Length;j++){
                        if(j%4096==0){
                            yield return null;
                            if(lord124Kit!=kit)yield break;
                        }
                        p[j]=hip+Rotate(p[j])*scale;
                        normals[j]=Rotate(normals[j]);
                        int k=j*8;
                        weights[j]=new BoneWeight{
                            boneIndex0=map[data[k]],boneIndex1=map[data[k+1]],
                            boneIndex2=map[data[k+2]],boneIndex3=map[data[k+3]],
                            weight0=data[k+4]/255f,weight1=data[k+5]/255f,
                            weight2=data[k+6]/255f,weight3=data[k+7]/255f
                        };
                    }
                    if(mirror)for(int sub=0;sub<mesh.subMeshCount;sub++){
                        var indices=mesh.GetTriangles(sub);
                        Array.Reverse(indices);
                        mesh.SetTriangles(indices,sub,false);
                    }
                    mesh.vertices=p;mesh.normals=normals;mesh.bindposes=bind;mesh.boneWeights=weights;
                    mesh.RecalculateBounds();
                }
                mesh.RecalculateTangents();
                mesh.UploadMeshData(i!=1||level!=0); // The close skin still needs its facial shapes.
            }
            kit.swatch=new Texture2D(16,1,TextureFormat.RGB24,false){filterMode=FilterMode.Point};
            kit.swatch.LoadRawTextureData(input.ReadBytes(48));kit.swatch.Apply(false,true);
            kit.props=Street13Paint(Color.white,.25f);
            kit.props.SetTexture("_BaseMap",kit.swatch);kit.props.SetFloat("_Cull",0);
            kit.flare=Street13Paint(new Color(5,3.8f,1.9f),.1f);
            kit.flare.EnableKeyword("_EMISSION");kit.flare.SetColor("_EmissionColor",new Color(7,5,3));
            for(int level=0;level<2;level++)for(int i=3;i<7;i++){
                yield return null;
                if(lord124Kit!=kit)yield break;
                var mesh=Cars18.Import(input,"Lord124 "+i+" LOD"+level,false);
                if(level==0)kit.parts[i].near=mesh;
                else kit.parts[i].far=mesh;
            }
            kit.ready=true;
        }
        void Lord124Dispose(){
            Lord124Clear();
            for(int i=0;i<lord124Caps.Length;i++)Lord124Remove(i);
            if(lord124Kit==null)return;
            foreach(var p in lord124Kit.parts)if(p!=null){Destroy(p.near);Destroy(p.far);}
            if(lord124Kit.lord126Trim!=null)Destroy(lord124Kit.lord126Trim[1]);
            Destroy(lord124Kit.swatch);Destroy(lord124Kit.props);Destroy(lord124Kit.flare);
            lord124Kit=null;
        }
        MeshFilter Lord124Piece(string label,Transform parent=null){
            var part=new GameObject(label);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=lord124Kit.props;
            return part.AddComponent<MeshFilter>();
        }
        Props32Dress.Gear Lord124Cap(CastRig rig){
            var filter=Lord124Piece("Tricorn",rig.head);
            filter.GetComponent<MeshRenderer>().sharedMaterials=lord124Kit.lord126Trim;
            return new Props32Dress.Gear{model=lord124Kit.parts[2],fit=props32Dress.Measure(rig.person.skin),
                filter=filter,crown=-.014f};
        }
        CastRig lord124Actor;
        SkinnedMeshRenderer lord124Skin;
        Mesh lord126Original;
        Props32Dress.Gear lord124Hat;
        MeshFilter lord124Gun,lord124Ash,lord124Watch,lord124Book,lord124Flash;
        float lord124Start=-1;
        int lord124Last=-1;
        bool lord124Clicked;
        Vector3 lord124Grip;
        void Lord124Undress(){
            if(lord124Actor!=null&&lord124Actor.body){
                lord124Actor.person.skin.sharedMesh=lord126Original;
                Mugger20Hair(lord124Actor,true);
            }
            if(lord124Skin)Destroy(lord124Skin.gameObject);
            if(lord124Hat?.filter)Destroy(lord124Hat.filter.gameObject);
            lord124Actor=null;lord124Hat=null;lord126Original=null;
        }
        internal void Lord124Clear(){
            Lord124Undress();
            if(lord124Ash)Destroy(lord124Ash.gameObject);
            lord124Start=-1;lord124Last=-1;lord124Clicked=false;
        }
        void Lord124Dress(CastRig rig,float d){
            var body=rig.person.skin;
            if(lord124Actor!=rig){
                Lord124Undress();lord124Actor=rig;
                lord126Original=body.sharedMesh;
                lord124Hat=Lord124Cap(rig);
                var part=new GameObject("Regimental coat and wig"){layer=body.gameObject.layer};
                part.transform.SetParent(body.transform,false);
                lord124Skin=part.AddComponent<SkinnedMeshRenderer>();
                lord124Skin.sharedMaterials=lord124Kit.lord126Trim;
                lord124Skin.rootBone=body.rootBone;lord124Skin.bones=body.bones;
                Mugger20Hair(rig,false);
            }
            // Keep Walter's skin material and remove the shirt and shoes under the coat.
            var cloth=lord124Kit.parts[0];
            var skin=lord124Kit.parts[1];
            var model=d<625?cloth.near:cloth.far;
            if(lord124Skin.sharedMesh!=model){
                body.sharedMesh=d<625?skin.near:skin.far;
                lord124Skin.sharedMesh=model;
                lord124Skin.localBounds=body.localBounds;
            }
            props32Dress.Step();lord124Hat.Show(d);
        }
        void Lord124Pose(CastRig rig,int folk,byte act){
            if(act==0)return;
            if(folk==0&&act is 3 or 6){
                var f=rig.body.forward;
                lord124Grip=rig.right.upper.position+f*(act==3?.51f:.31f);
                if(act==6)lord124Grip-=Vector3.up*.16f;
                Grip77(rig.right,lord124Grip,rig.body.right-Vector3.up,f,Vector3.up,.018f);
                return;
            }
            var pose=act==1?Life21Pose.Point:act==4?Life21Pose.Winded:Life21Pose.Speak;
            Life21Gesture(rig,rig.left,pose,1,0);
            Life21Gesture(rig,rig.right,pose,1,0);
        }
        void Lord124Place(MeshFilter item,int piece,Vector3 p,Quaternion turn,bool show){
            if(item.gameObject.activeSelf!=show)item.gameObject.SetActive(show);
            if(!show)return;
            var pair=lord124Kit.parts[piece];
            var mesh=(p-Valley.CamPos).sqrMagnitude<625?pair.near:pair.far;
            if(item.sharedMesh!=mesh)item.sharedMesh=mesh;
            item.transform.SetPositionAndRotation(p,turn);
        }
        internal void Lord124Draw(Vector2 origin,int phase,Vector2 mark,bool library){
            if(lord124Kit==null||!lord124Kit.ready)return;
            var ground=data.World(origin,town.WalkLift(origin));
            if(!lord124Ash){
                lord124Ash=Lord124Piece("Scorched grass");
                var parent=lord124Ash.transform;
                lord124Watch=Lord124Piece("Pocket watch",parent);
                lord124Gun=Lord124Piece("Flintlock",parent);
                lord124Book=Lord124Piece("Town history",parent);
                lord124Flash=Lord124Piece("Time flash",parent);
                lord124Flash.GetComponent<MeshRenderer>().sharedMaterial=lord124Kit.flare;
            }
            float dx=data.World(origin+Vector2.right,town.WalkLift(origin+Vector2.right)).y-ground.y;
            float dz=data.World(origin+Vector2.down,town.WalkLift(origin+Vector2.down)).y-ground.y;
            Lord124Place(lord124Ash,5,ground,Quaternion.FromToRotation(Vector3.up,new Vector3(-dx,1,-dz)),true);
            var rig=PerformerOdd84(0,-1);
            if(rig!=null)Lord124Dress(rig,(rig.body.position-Valley.CamPos).sqrMagnitude);
            Events16Host.Live.Who84(0,out _,out _,out byte act);
            bool pistol=rig!=null&&act is 3 or 6;
            if(pistol&&act==6&&!lord124Clicked){
                lord124Clicked=true;LifeFx82("fx.posttap82",lord124Grip,.38f,1.6f);
            }
            Lord124Place(lord124Gun,3,lord124Grip+(pistol?rig.body.forward*.031f+Vector3.up*.04f:default),
                pistol?rig.body.rotation*Quaternion.Euler(act==6?28:0,0,0):Quaternion.identity,pistol);
            bool watch=phase==Events16Host.Lord124.Search;
            Lord124Place(lord124Watch,4,watch?data.World(mark,town.WalkLift(mark)+.018f):default,Quaternion.identity,watch);
            Lord124Place(lord124Book,6,rig!=null?rig.left.wrist.position:ground,rig!=null?rig.body.rotation:Quaternion.identity,library&&rig!=null);
            if(lord124Last!=phase&&phase==Events16Host.Lord124.Vanish||lord124Start<0&&phase==Events16Host.Lord124.Arrival){
                lord124Start=Time.time;LifeFx82("fx.rackslide82",ground,.48f,.66f);
            }
            lord124Last=phase;
            float age=Time.time-lord124Start;
            var flashAt=phase==Events16Host.Lord124.Vanish?data.World(mark,town.WalkLift(mark)):ground;
            Lord124Place(lord124Flash,5,flashAt+Vector3.up*(age*4+.04f),Quaternion.identity,lord124Start>=0&&age<.42f);
            if(age<.42f)lord124Flash.transform.localScale=Vector3.one*(1.6f-age*3.6f);
        }
    }
}
