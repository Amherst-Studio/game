using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Each pair uses the fleet's packed vertex format. V identifies a tailoring panel.
        sealed class Lord124Kit{
            internal readonly Props32Dress.Pair[] parts=new Props32Dress.Pair[7];
            internal Texture2D swatch;
            internal Material cloth,flare;
            internal bool ready;
        }
        Lord124Kit lord124Kit;
        internal void Lord124Load(){
            if(lord124Kit!=null||Valley.Headless||coop16ServerOn)return;
            lord124Kit=new Lord124Kit();
            StartCoroutine(Lord124Read(lord124Kit));
        }
        IEnumerator Lord124Read(Lord124Kit kit){
            string path=Path.Combine(Application.streamingAssetsPath,"Lord124.bytes");
            using var input=new BinaryReader(File.OpenRead(path));
            kit.swatch=new Texture2D(16,1,TextureFormat.RGB24,false){filterMode=FilterMode.Point};
            kit.swatch.LoadRawTextureData(input.ReadBytes(48));kit.swatch.Apply(false,true);
            kit.cloth=Street13Paint(Color.white,.25f);
            kit.cloth.SetTexture("_BaseMap",kit.swatch);kit.cloth.SetFloat("_Cull",0);
            kit.flare=Street13Paint(new Color(5,3.8f,1.9f),.1f);
            kit.flare.EnableKeyword("_EMISSION");kit.flare.SetColor("_EmissionColor",new Color(7,5,3));
            for(int level=0;level<2;level++)for(int i=0;i<7;i++){
                yield return null;
                if(lord124Kit!=kit)yield break;
                var mesh=Cars18.Import(input,"Lord124 "+i+" LOD"+level,i==0);
                if(level==0)kit.parts[i]=new Props32Dress.Pair{near=mesh};
                else kit.parts[i].far=mesh;
            }
            kit.ready=true;
        }
        void Lord124Dispose(){
            Lord124Clear();
            for(int i=0;i<lord124Caps.Length;i++)Lord124Remove(i);
            if(lord124Kit==null)return;
            foreach(var p in lord124Kit.parts)if(p!=null){Destroy(p.near);Destroy(p.far);}
            Destroy(lord124Kit.swatch);Destroy(lord124Kit.cloth);Destroy(lord124Kit.flare);
            lord124Kit=null;
        }
        MeshFilter Lord124Piece(string label,Transform parent=null){
            var part=new GameObject(label);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=lord124Kit.cloth;
            return part.AddComponent<MeshFilter>();
        }
        Props32Dress.Gear Lord124Cap(CastRig rig,int piece){
            return new Props32Dress.Gear{model=lord124Kit.parts[piece],fit=props32Dress.Measure(rig.person.skin),
                filter=Lord124Piece(piece==1?"Powdered wig":"Tricorn",rig.head),crown=piece==1?0:-.014f};
        }

        // Lay the sleeve and breech panels along the actual bind limbs before animation.
        static Mesh Lord124Fit(Mesh pattern,CastRig rig,Transform[] bones){
            var bind=rig.person.skin.sharedMesh.bindposes;
            int Bone(Transform t)=>Array.IndexOf(bones,t);
            var joints=new Vector3[bind.Length];
            for(int j=0;j<bind.Length;j++)joints[j]=bind[j].inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 Joint(int i)=>joints[i];
            int hip=Bone(rig.pelvis),spine=Bone(rig.spine),head=Bone(rig.head);
            var l=rig.left;var r=rig.right;
            var thigh=new[]{Bone(l.thigh),Bone(r.thigh)};
            var knee=new[]{Bone(l.knee),Bone(r.knee)};
            var foot=new[]{Bone(l.ankle),Bone(r.ankle)};
            var arm=new[]{Bone(l.upper),Bone(r.upper)};
            var elbow=new[]{Bone(l.lower),Bone(r.lower)};
            var hand=new[]{Bone(l.wrist),Bone(r.wrist)};
            var right=(Joint(thigh[1])-Joint(thigh[0])).normalized;
            var up=Vector3.ProjectOnPlane(Joint(head)-Joint(hip),right).normalized;
            var front=Vector3.Cross(right,up).normalized;
            bool flip=Vector3.Dot(front,Joint(Bone(l.toe))-Joint(foot[0]))<0;
            if(flip)front=-front;
            float unit=(Joint(head)-Joint(hip)).magnitude/.61f;
            var mesh=Instantiate(pattern);
            var points=mesh.vertices;var uv=mesh.uv;
            var weights=new BoneWeight[points.Length];
            for(int i=0;i<points.Length;i++){
                Vector3 p=points[i];
                int panel=Mathf.RoundToInt(uv[i].y*8);
                int side=(panel+1)%2;
                float sign=side==0?-1:1;
                int a=hip,b=spine;
                float mix=Mathf.InverseLerp(1.01f,1.36f,p.y);
                Vector3 center=Joint(hip)+up*((p.y-.99f)*unit);
                Vector3 across=right,along=front;
                if(panel is >=1 and <=4){
                    bool sleeve=panel<=2;
                    int top=sleeve?arm[side]:thigh[side],mid=sleeve?elbow[side]:knee[side],bottom=sleeve?hand[side]:foot[side];
                    float hinge=sleeve?1.16f:.526f;
                    float y0=sleeve?1.43f:.94f,y1=sleeve?.884f:.092f;
                    float t=(hinge-p.y)/(p.y>hinge?y0-hinge:hinge-y1);
                    var dir=(Joint(top)-Joint(bottom)).normalized;
                    across=Vector3.Cross(dir,front).normalized;
                    if(Vector3.Dot(across,right)<0)across=-across;
                    along=Vector3.ProjectOnPlane(front,dir).normalized;
                    center=Vector3.LerpUnclamped(Joint(mid),Joint(t<0?top:bottom),Mathf.Abs(t));
                    p.x-=sign*(sleeve?.266f:.11f);
                    a=top;b=mid;mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.27f,.27f,t));
                    if(sleeve&&p.y>1.4f){b=spine;mix=.36f*Mathf.InverseLerp(1.4f,1.49f,p.y);}
                }else if(panel>=5&&panel<=6){
                    p.x-=sign*.11f;
                    a=b=foot[side];center=Joint(a)+up*((p.y-.092f)*unit);
                }else if(panel==7)mix=0;
                else if(p.y<.97f){
                    b=thigh[p.x<0?0:1];
                    mix=Mathf.InverseLerp(.97f,.65f,p.y)*.72f;
                }
                points[i]=center+(across*p.x+along*p.z)*unit;
                weights[i]=new BoneWeight{boneIndex0=a,weight0=1-mix,boneIndex1=b,weight1=mix};
            }
            mesh.vertices=points;mesh.bindposes=bind;mesh.boneWeights=weights;
            // The fleet export reverses the triangle order for its mirrored coordinates.
            if(!flip){
                var triangles=mesh.triangles;
                Array.Reverse(triangles);mesh.triangles=triangles;
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
            return mesh;
        }

        CastRig lord124Actor;
        SkinnedMeshRenderer lord124Skin;
        Mesh lord124Near,lord124Far;
        Props32Dress.Gear lord124Hair,lord124Hat;
        MeshFilter lord124Gun,lord124Ash,lord124Watch,lord124Book,lord124Flash;
        float lord124Start=-1;
        int lord124Last=-1;
        bool lord124Clicked;
        Vector3 lord124Grip;
        void Lord124Undress(){
            if(lord124Actor!=null&&lord124Actor.body)Mugger20Hair(lord124Actor,true);
            if(lord124Skin)Destroy(lord124Skin.gameObject);
            if(lord124Hair?.filter)Destroy(lord124Hair.filter.gameObject);
            if(lord124Hat?.filter)Destroy(lord124Hat.filter.gameObject);
            Destroy(lord124Near);Destroy(lord124Far);
            lord124Actor=null;lord124Hat=lord124Hair=null;
        }
        internal void Lord124Clear(){
            Lord124Undress();
            if(lord124Ash)Destroy(lord124Ash.gameObject);
            lord124Start=-1;lord124Last=-1;lord124Clicked=false;
        }
        void Lord124Dress(CastRig rig,float d){
            if(lord124Actor!=rig){
                Lord124Undress();lord124Actor=rig;
                var body=rig.person.skin;
                var part=new GameObject("Regimental coat"){layer=body.gameObject.layer};
                part.transform.SetParent(body.transform,false);
                lord124Skin=part.AddComponent<SkinnedMeshRenderer>();
                lord124Skin.sharedMaterial=lord124Kit.cloth;
                lord124Skin.rootBone=body.rootBone;lord124Skin.bones=body.bones;
                lord124Skin.localBounds=body.localBounds;
                lord124Hair=Lord124Cap(rig,1);lord124Hat=Lord124Cap(rig,2);
                Mugger20Hair(rig,false);
                lord124Far=Lord124Fit(lord124Kit.parts[0].far,rig,body.bones);
            }else if(!lord124Near&&d<900)lord124Near=Lord124Fit(lord124Kit.parts[0].near,rig,rig.person.skin.bones);
            var model=d<625&&lord124Near?lord124Near:lord124Far;
            if(lord124Skin.sharedMesh!=model)lord124Skin.sharedMesh=model;
            props32Dress.Step();lord124Hair.Show(d);lord124Hat.Show(d);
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
            Lord124Place(lord124Flash,5,ground+Vector3.up*(age*4+.04f),Quaternion.identity,lord124Start>=0&&age<.42f);
            if(age<.42f)lord124Flash.transform.localScale=Vector3.one*(1.6f-age*3.6f);
        }
    }
}
