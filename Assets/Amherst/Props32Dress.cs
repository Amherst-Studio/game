using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Amherst {
    public sealed partial class Homecoming {
        readonly Props32Dress props32Dress=new Props32Dress();

        // The parcel and pizza box both have their origin at the bottom center.
        static Vector3 BoxCarry77(CastRig rig,float spacing){
            var f=rig.body.forward;
            var r=rig.body.right;
            var u=Vector3.up;
            var at=(rig.left.upper.position+rig.right.upper.position)*.5f+(f*.39f-u*.28f)*rig.WorldSize;
            Vector3 Palm77(BodySide arm){
                var side=r*arm.sign;
                var along=(f-side*.38f).normalized;
                var goal=at+side*spacing;
                Palm64(arm,along,u);
                var turn=arm.wrist.rotation;
                var lift=u*Skin77(arm,2)*1.6f;
                ArmTo(arm,goal-lift-(arm.digits[2,0].position-arm.wrist.position),side*.6f-u-f*.25f);
                arm.wrist.rotation=turn;
                for(int i=1;i<=4;i++)for(int j=0;j<3;j++){
                    var bone=arm.digits[i,j];
                    var next=j==2?Pad77(arm,i):arm.digits[i,j+1].position;
                    bone.rotation=Quaternion.FromToRotation(next-bone.position,along)*bone.rotation;
                }
                return arm.digits[2,0].position+lift;
            }
            return (Palm77(rig.left)+Palm77(rig.right))*.5f;
        }

        sealed class Props32Dress {
            public sealed class Pair {
                public Mesh near,far;
                public bool coat;
                public int closeFrame=-2;
            }
            public sealed class Outfit {
                public Pair pair;
                public SkinnedMeshRenderer skin;
                public Gear gear,second;
                public string held;
                public void Hold(CastRig rig){
                    if(held==null||gear==null||!gear.filter)return;
                    var root=rig.body;
                    var item=gear.filter.transform;
                    if(held=="Pizza"){
                        item.SetPositionAndRotation(BoxCarry77(rig,.15f),root.rotation);
                        return;
                    }
                    if(held=="Folder"){
                        // Tuck the spine of the folder inside the bent left forearm.
                        var arm=rig.left;
                        var direction=root.forward*.93f-root.right*arm.sign*.38f+root.up*.24f;
                        arm.lower.rotation=Quaternion.FromToRotation(arm.wrist.position-arm.lower.position,direction)*arm.lower.rotation;
                        var center=(arm.wrist.position+arm.lower.position)*.5f;
                        item.SetPositionAndRotation(center-root.right*(arm.sign*.048f)-root.up*.044f,
                            Quaternion.LookRotation(Vector3.Cross(direction,root.up).normalized,root.up));
                        return;
                    }
                    void Lift(BodySide arm){
                        var upper=arm.lower.position-arm.upper.position;
                        arm.upper.rotation=Quaternion.FromToRotation(upper,root.forward*.42f-root.up)*arm.upper.rotation;
                        var lower=arm.wrist.position-arm.lower.position;
                        var direction=root.forward*.7f+root.up*.32f-root.right*(arm.sign*.61f);
                        arm.lower.rotation=Quaternion.FromToRotation(lower,direction)*arm.lower.rotation;
                    }
                    Lift(rig.left);Lift(rig.right);
                    var at=(rig.left.wrist.position+rig.right.wrist.position)*.5f;
                    item.SetPositionAndRotation(at+root.up*.035f+root.forward*.064f,root.rotation);
                }
                public void Show(float squared){
                    gear?.Show(squared);
                    second?.Show(squared);
                    if(!skin)return;
                    if(!pair.far&&squared<=40*40)pair.closeFrame=Time.frameCount;
                    var mesh=squared<625?pair.near:pair.coat||squared<3600?pair.far:null;
                    if(skin.sharedMesh!=mesh)skin.sharedMesh=mesh;
                    if(skin.enabled!=(mesh!=null))skin.enabled=mesh!=null;
                }
            }
            readonly Dictionary<(Mesh,int),Pair> cache=new Dictionary<(Mesh,int),Pair>();
            readonly Queue<(Pair pair,IEnumerator<int> steps)> work=new Queue<(Pair,IEnumerator<int>)>();
            public bool Pending=>work.Count!=0;
            Material cloth;
            bool missing;
            int frame=-1;
            public static int Fabric(string piece)=>piece switch {
                "old_woman_raincoat"=>0,"cook_apron"=>1,"man_big_apron"=>2,"student_overalls"=>3,
                "student_bathrobe"=>4,"student_robe"=>5,"man_star_coat"=>6,
                "professor_tweed"=>7,"man_cardigan"=>8,"man_suit_sneakers"=>9,
                "judge_sash"=>10,"vest"=>11,
                "old_woman_scarf" or "old_woman_knitting"=>12,"man_scarf_long"=>13,
                "student_cape"=>14,"student_facepaint"=>15,"pumpkin_suit"=>16,_=>-1
            };
            public Pair Reserve(SkinnedMeshRenderer body,int fabric){
                if(Valley.Headless||fabric<0||!body||!body.sharedMesh||missing)return null;
                if(!cloth)cloth=Resources.Load<Material>("Props32People/Cloth");
                if(!cloth){
                    missing=true;
                    Debug.LogError("Missing Props32People/Cloth. Run Props32People.Make during import.");
                    return null;
                }
                var key=(body.sharedMesh,fabric);
                if(cache.TryGetValue(key,out var ready))return ready;
                var pair=new Pair{coat=fabric==0||fabric==6};
                cache.Add(key,pair);
                work.Enqueue((pair,Sew(body.sharedMesh,body.bones,fabric,pair).GetEnumerator()));
                return pair;
            }
            public sealed class Scalp {
                public Vector3 center,up,forward;
                public float breadth,depth,unit;
                public bool ready;
            }
            public sealed class Gear {
                public Pair model;
                public Scalp fit;
                public MeshFilter filter;
                public float crown;
                public bool bird,headphones;
                bool placed;
                public void Show(float squared){
                    if(!filter)return;
                    if(fit==null){
                        var target=!bird&&squared>=3600?null:squared<625?model.near:model.far;
                        if(filter.sharedMesh!=target)filter.sharedMesh=target;
                        return;
                    }
                    if(!fit.ready)return;
                    if(!placed){
                        var t=filter.transform;
                        t.localRotation=Quaternion.LookRotation(fit.forward,fit.up);
                        t.localPosition=fit.center-fit.up*(crown*fit.unit);
                        t.localScale=new Vector3(Mathf.Clamp(fit.breadth/.185f,.91f,1.14f),1,
                            Mathf.Clamp(fit.depth/.215f,.94f,1.14f))*fit.unit;
                        placed=true;
                    }
                    var mesh=headphones&&squared>=3600?null:squared<625?model.near:model.far;
                    if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
                }
            }
            readonly Dictionary<Mesh,Scalp> heads=new Dictionary<Mesh,Scalp>();
            readonly Dictionary<string,Pair> models=new Dictionary<string,Pair>();
            Material trims;
            public static string Hat(string piece)=>piece switch {
                "farmer_hat"=>"Straw","old_man_captain"=>"Captain","driver_cap"=>"Driver",
                "old_man_beret"=>"Beret","cook_white"=>"Toque","bucket"=>"Bucket","vest"=>"Hardhat",
                "wig"=>"Wig","pumpkin"=>"LanternHead","pumpkin_suit"=>"StemCap",
                "student_headphones"=>"Phones",_=>null
            };
            Pair Model(string name){
                if(models.TryGetValue(name,out var model))return model;
                if(!trims)trims=Resources.Load<Material>("Props32People/Trims");
                model=new Pair();
                foreach(var mesh in Resources.LoadAll<Mesh>("Props32People/"+name)){
                    if(mesh.name==name+"_LOD0")model.near=mesh;
                    if(mesh.name==name+"_LOD1")model.far=mesh;
                }
                if(!model.near||!model.far||!trims){
                    Debug.LogError("Props32 needs both "+name+" LODs and Trims");
                    model=null;
                }
                models.Add(name,model);
                return model;
            }
            public Scalp Measure(SkinnedMeshRenderer skin){
                if(Valley.Headless||!skin||!skin.sharedMesh)return null;
                var mesh=skin.sharedMesh;
                if(heads.TryGetValue(mesh,out var fit))return fit;
                fit=new Scalp();
                heads.Add(mesh,fit);
                work.Enqueue((null,MeasureHead(mesh,skin.bones,fit).GetEnumerator()));
                return fit;
            }
            static IEnumerable<int> MeasureHead(Mesh mesh,Transform[] bones,Scalp fit){
                var bind=mesh.bindposes;
                int Index(string name)=>Array.FindIndex(bones,b=>b&&b.name==name);
                Vector3 Joint(string name)=>bind[Index(name)].inverse.MultiplyPoint3x4(Vector3.zero);
                int head=Index("head");
                if(!mesh.isReadable||Array.IndexOf(new[]{head,Index("thigh_l"),Index("thigh_r"),Index("pelvis"),
                    Index("foot_l"),Index("foot_r"),Index("ball_l")},-1)>=0){
                    Debug.LogError("Props32 needs head and leg bind poses on "+mesh.name);
                    yield break;
                }
                var origin=Joint("head");
                var left=(Joint("thigh_l")-Joint("thigh_r")).normalized;
                var forward=Vector3.Cross(left,Joint("pelvis")-(Joint("foot_l")+Joint("foot_r"))*.5f).normalized;
                var up=Vector3.Cross(forward,left);
                if(Vector3.Dot(forward,Joint("ball_l")-Joint("foot_l"))<0)forward=-forward;
                float unit=Mathf.Pow(10,Mathf.Round(Mathf.Log10((origin-Joint("pelvis")).magnitude)));
                var v=mesh.vertices;yield return 0;
                float wide=0,high=0,front=0,back=0;
                for(int i=0;i<v.Length;i++){
                    if(i%256==0)yield return 0;
                    var d=(v[i]-origin)/unit;
                    float h=Vector3.Dot(d,up),x=Mathf.Abs(Vector3.Dot(d,left)),z=Vector3.Dot(d,forward);
                    if(h<.049f||h>.29f||x>.122f||Mathf.Abs(z)>.169f)continue;
                    high=Mathf.Max(high,h);
                    if(h<.082f||z<-.132f)continue;
                    wide=Mathf.Max(wide,x);front=Mathf.Max(front,z);back=Mathf.Min(back,z);
                }
                if(high<.09f||wide<.035f){
                    Debug.LogError("Props32 could not measure "+mesh.name);
                    yield break;
                }
                fit.center=bind[head].MultiplyPoint3x4(origin+unit*(up*high+forward*((front+back)*.5f)));
                fit.unit=bind[head].MultiplyVector(up*unit).magnitude;
                fit.up=bind[head].MultiplyVector(up).normalized;
                fit.forward=bind[head].MultiplyVector(forward).normalized;
                fit.breadth=wide*2;fit.depth=front-back;fit.ready=true;
            }
            public Outfit Goose(Transform root){
                if(Valley.Headless)return null;
                var model=Model("Goose");
                if(model==null)return null;
                var filter=root.gameObject.AddComponent<MeshFilter>();
                root.gameObject.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=trims;
                return new Outfit{gear=new Gear{model=model,filter=filter,bird=true}};
            }
            public static string Carry(string piece)=>piece switch {
                "student_cello"=>"Cello","student_bigbag"=>"Pack","student_folder"=>"Folder",
                "teacher_whistle"=>"Whistle","old_woman_knitting"=>"Yarn","student_slippers"=>"Slipper",
                "box"=>"Pizza","placard"=>"Placard",_=>null
            };
            Gear Mount(CastRig rig,string piece,bool right=false){
                string name=Carry(piece);
                if(name==null)return null;
                var model=Model(name);
                if(model==null)return null;
                var part=new GameObject("Props32 "+name){layer=rig.person.skin.gameObject.layer};
                var t=part.transform;
                t.SetParent(rig.body,false);
                var bone=rig.spine;
                var at=rig.body.InverseTransformPoint(rig.named["Bip01 Neck"].position);
                switch(name){
                    case "Cello":at+=new Vector3(0,-.89f,-.297f);break;
                    case "Pack":at+=new Vector3(0,-.581f,-.252f);break;
                    case "Whistle":at+=new Vector3(0,-.292f,.173f);break;
                    case "Placard":at+=new Vector3(0,-.571f,.187f);break;
                    case "Pizza":bone=rig.left.wrist;at+=new Vector3(0,-.48f,.36f);break;
                    case "Folder":
                        bone=rig.left.lower;
                        at=rig.body.InverseTransformPoint(rig.left.wrist.position)+new Vector3(.054f,-.057f,.04f);
                        t.localRotation=Quaternion.Euler(-9,-69,0);
                        break;
                    case "Yarn":
                        bone=rig.left.wrist;
                        at=rig.body.InverseTransformPoint(bone.position)+new Vector3(.017f,.022f,.077f);
                        break;
                    case "Slipper":
                        var foot=right?rig.right:rig.left;
                        bone=foot.ankle;
                        at=rig.body.InverseTransformPoint(bone.position)-Vector3.up*(foot.heelHeight+.004f);
                        var aim=rig.body.InverseTransformDirection(foot.toe.position-bone.position);
                        aim.y=0;
                        if(aim.sqrMagnitude>.0001f)t.localRotation=Quaternion.LookRotation(aim);
                        break;
                }
                t.localPosition=at;
                t.SetParent(bone,true);
                var filter=part.AddComponent<MeshFilter>();
                var renderer=part.AddComponent<MeshRenderer>();
                renderer.Unbounced();renderer.sharedMaterial=trims;
                if(name=="Whistle"||name=="Yarn")renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return new Gear{filter=filter,model=model};
            }
            Gear Cap(CastRig rig,string piece){
                string name=Hat(piece);
                if(Valley.Headless||name==null||rig==null)return null;
                var model=Model(name);
                var fit=Measure(rig.person.skin);
                if(model==null||fit==null)return null;
                var part=new GameObject("Props32 "+name){layer=rig.person.skin.gameObject.layer};
                part.transform.SetParent(rig.head,false);
                var filter=part.AddComponent<MeshFilter>();
                part.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=trims;
                float crown=name switch {
                    "Beret"=>.042f,"Driver"=>.06f,"Straw"=>.065f,"Bucket"=>.099f,"Hardhat"=>.102f,
                    "Wig"=>.242f,"LanternHead"=>.285f,"StemCap"=>.068f,"Phones"=>.183f,_=>.079f
                };
                return new Gear{filter=filter,model=model,fit=fit,crown=crown,headphones=name=="Phones"};
            }
            readonly Dictionary<Material,Material> prints=new Dictionary<Material,Material>();
            bool printFailed;
            void Print(People20Rig person){
                if(printFailed)return;
                var source=person.skin.sharedMaterial;
                if(!source)return;
                if(!prints.TryGetValue(source,out var printed)){
                    var dye=Resources.Load<Texture2D>("Props32People/Print");
                    var sheet=source.GetTexture("_BaseMap");
                    if(!dye||!sheet){
                        Debug.LogError("Props32 printed shirt needs Print and a body atlas");
                        printFailed=true;
                        return;
                    }
                    // Composite on the GPU. No readback, mesh changes or character pixels on disk.
                    var target=new RenderTexture(1024,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                        name="Mission print",useMipMap=true,autoGenerateMips=false,filterMode=FilterMode.Trilinear
                    };
                    var previous=RenderTexture.active;
                    var tile=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                    try{
                        Graphics.Blit(sheet,target);
                        Graphics.Blit(dye,tile);
                        Graphics.CopyTexture(tile,0,0,0,0,512,512,target,0,0,512,512);
                        target.GenerateMips();
                    }finally{
                        RenderTexture.active=previous;
                        RenderTexture.ReleaseTemporary(tile);
                    }
                    printed=new Material(source){name="Props32 printed shirt"};
                    printed.SetTexture("_BaseMap",target);
                    if(printed.HasProperty("_MainTex"))printed.SetTexture("_MainTex",target);
                    prints.Add(source,printed);
                }
                foreach(var skin in new[]{person.skin,person.mid}){
                    if(!skin)continue;
                    var materials=skin.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)materials[i]=printed;
                    skin.sharedMaterials=materials;
                }
            }
            public Outfit Put(CastRig rig,string piece){
                if(Valley.Headless||rig==null)return null;
                if(piece=="bucket")Print(rig.person);
                string carry=Carry(piece);
                var outfit=new Outfit{gear=Cap(rig,piece)??Mount(rig,piece),
                    held=carry is "Pizza" or "Yarn" or "Folder"?carry:null};
                if(piece=="student_slippers")outfit.second=Mount(rig,piece,true);
                if(piece=="wig")piece="judge_sash";
                if(piece=="pumpkin_suit"&&!trims)return outfit;
                var body=rig.person.skin;
                var pair=Reserve(body,Fabric(piece));
                if(pair==null)return outfit;
                var part=new GameObject("Props32 "+piece){layer=body.gameObject.layer};
                part.transform.SetParent(body.transform,false);
                var skin=part.AddComponent<SkinnedMeshRenderer>();
                skin.lightProbeUsage=body.lightProbeUsage;
                if(piece=="student_facepaint")skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                skin.sharedMaterial=piece=="pumpkin_suit"?trims:cloth;skin.rootBone=body.rootBone;skin.bones=body.bones;
                skin.localBounds=body.localBounds;skin.updateWhenOffscreen=false;
                skin.enabled=false;
                outfit.skin=skin;outfit.pair=pair;return outfit;
            }
            public void Step(bool covered=false){
                if(work.Count==0||Time.frameCount==frame)return;
                frame=Time.frameCount;
                long end=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/800;
                // Show runs after Step. Carry its distance into the next frame.
                // Rotate past nearby actors without stalling unrelated cuts.
                int available=work.Count;
                do{
                    var task=work.Peek();
                    if(!covered&&task.pair!=null&&task.pair.closeFrame>=frame-1){
                        work.Enqueue(work.Dequeue());
                        available--;
                        continue;
                    }
                    bool more=false;
                    try{more=task.steps.MoveNext();}
                    catch(Exception e){Debug.LogError("Props32 clothing cut failed: "+e.Message);}
                    if(!more){
                        work.Dequeue().steps.Dispose();
                        available--;
                    }
                }while(available>0&&System.Diagnostics.Stopwatch.GetTimestamp()<end);
            }
            public void Clear(){
                while(work.Count>0)work.Dequeue().steps.Dispose();
                foreach(var pair in cache.Values){
                    if(pair.near)Object.Destroy(pair.near);
                    if(pair.far)Object.Destroy(pair.far);
                }
                cache.Clear();heads.Clear();models.Clear();cloth=null;trims=null;missing=false;
                foreach(var m in prints.Values){
                    if(!m)continue;
                    Object.Destroy(m.GetTexture("_BaseMap"));Object.Destroy(m);
                }
                prints.Clear();printFailed=false;
            }
            static IEnumerable<int> Sew(Mesh mesh,Transform[] bones,int fabric,Pair pair){
                int Find(string name)=>Array.FindIndex(bones,b=>b&&b.name==name);
                var bind=mesh.bindposes;
                var c=new People32Cut{
                    head=Find("head"),eye=Find("FACIAL_L_Eye"),hip=Find("pelvis"),chest=Find("spine_05"),neck=Find("neck_01"),
                    leftLeg=Find("thigh_l"),rightLeg=Find("thigh_r"),knee=Find("calf_l"),rightKnee=Find("calf_r"),
                    feet=new[]{Find("foot_l"),Find("foot_r")},
                    shoulders=new[]{Find("upperarm_l"),Find("upperarm_r")},
                    elbows=new[]{Find("lowerarm_l"),Find("lowerarm_r")},
                    hands=new[]{Find("hand_l"),Find("hand_r")},fabric=fabric
                };
                int ankle=c.feet[0],other=c.feet[1],toe=Find("ball_l");
                if(!mesh.isReadable||Array.IndexOf(new[]{c.head,c.hip,c.chest,c.neck,c.leftLeg,c.rightLeg,c.knee,c.rightKnee,
                    c.shoulders[0],c.shoulders[1],c.elbows[0],c.elbows[1],c.hands[0],c.hands[1],ankle,other,toe},-1)>=0){
                    Debug.LogError("Props32 needs a readable People20 body and skeleton: "+mesh.name);
                    yield break;
                }
                c.joint=new Vector3[bind.Length];
                for(int i=0;i<bind.Length;i++){
                    if((i&63)==0)yield return 0;
                    c.joint[i]=bind[i].inverse.MultiplyPoint3x4(Vector3.zero);
                }
                var origin=(c.joint[ankle]+c.joint[other])*.5f;
                var x=(c.joint[c.leftLeg]-c.joint[c.rightLeg]).normalized;
                var z=Vector3.Cross(x,c.joint[c.hip]-origin).normalized;
                var y=Vector3.Cross(z,x);
                bool flip=Vector3.Dot(z,c.joint[toe]-c.joint[ankle])<0;
                if(flip)z=-z;
                // FBX bind coordinates can be centimeters even when the rig is in meters.
                float scale=Mathf.Abs(Vector3.Dot(c.joint[c.hip]-origin,y));
                float unit=Mathf.Pow(10,Mathf.Round(Mathf.Log10(scale)));
                Vector3 Local(Vector3 v)=>new Vector3(Vector3.Dot(v,x),Vector3.Dot(v,y),Vector3.Dot(v,z));
                for(int i=0;i<bind.Length;i++)c.joint[i]=Local(c.joint[i]-origin)/unit;
                yield return 0;
                Mesh[] drape=null;
                int left=Find("clavicle_l"),right=Find("clavicle_r");
                string pattern=fabric==14?"Cape":"Gourd";
                if(fabric==14||fabric==16){
                    drape=Resources.LoadAll<Mesh>("Props32People/"+pattern);
                    if(left<0||right<0||drape.Length!=2){
                        Debug.LogError("Props32 needs both "+pattern+" LODs and collar bones");
                        yield break;
                    }
                }else{
                    c.p=mesh.vertices;yield return 0;
                    c.n=mesh.normals;yield return 0;
                    c.weights=mesh.boneWeights;yield return 0;
                    c.atlas=mesh.uv;yield return 0;
                    c.triangles=mesh.triangles;yield return 0;
                    for(int i=0;i<c.p.Length;i++){
                        if(i%256==0)yield return 0;
                        c.p[i]=Local(c.p[i]-origin)/unit;
                        c.n[i]=Local(c.n[i]);
                    }
                    foreach(int step in c.Prepare())yield return step;
                }
                for(int level=0;level<2;level++){
                    c.far=level==1;
                    if(drape!=null){
                        var part=Array.Find(drape,m=>m.name==pattern+"_LOD"+level);
                        if(!part||!part.isReadable){
                            Debug.LogError("Missing readable "+pattern+"_LOD"+level);
                            yield break;
                        }
                        part.GetVertices(c.points);part.GetUVs(0,c.uv);part.GetTriangles(c.faces,0);
                        for(int i=0;i<c.points.Count;i++){
                            if((i&255)==0)yield return 0;
                            var q=c.points[i];
                            if(fabric==16){
                                float w=Mathf.InverseLerp(.11f,.588f,q.y);
                                c.points[i]=new Vector3(-q.x,c.joint[c.hip].y-.175f+q.y,q.z);
                                c.skin.Add(People32Cut.Mix(c.hip,c.chest,w));
                                continue;
                            }
                            float t=Mathf.InverseLerp(1.23f,1.46f,q.y)*Mathf.Clamp01(Mathf.Abs(q.x)*4);
                            float height=(c.joint[c.neck].y-c.joint[c.knee].y)/1.024f;
                            c.points[i]=new Vector3(-q.x,c.joint[c.neck].y+(q.y-1.521f)*height,q.z+c.joint[c.neck].z+.032f);
                            c.skin.Add(People32Cut.Mix(c.chest,q.x<0?left:right,t));
                        }
                        c.faces.Reverse();
                    }else{
                        foreach(int step in c.Pattern())yield return step;
                        if(c.faces.Count==0){
                            Debug.LogError("Props32 empty garment on "+mesh.name);
                            yield break;
                        }
                    }
                    for(int i=0;i<c.points.Count;i++){
                        if(i%256==0)yield return 0;
                        var q=c.points[i];
                        c.points[i]=origin+unit*(x*q.x+y*q.y+z*q.z);
                    }
                    if(flip)c.faces.Reverse();
                    var result=new Mesh{name="Props32 "+mesh.name+" "+fabric+"_LOD"+level};
                    result.SetVertices(c.points);result.SetUVs(0,c.uv);
                    result.bindposes=bind;result.boneWeights=c.skin.ToArray();
                    result.SetTriangles(c.faces,0);
                    result.RecalculateNormals();result.RecalculateTangents();
                    if(c.far)pair.far=result;else pair.near=result;
                    c.points.Clear();c.uv.Clear();c.skin.Clear();c.faces.Clear();
                    yield return 0;
                }
            }
        }

        // All pattern measurements are meters in a bind-pose frame (+x left, +z forward).
        // Copy shirt and arm triangles into height bins. Recuts at fixed intervals keep
        // the budget independent of character topology and preserve skinning at the cuts.
        sealed class People32Cut {
            public Vector3[] p,n,joint;
            public Vector2[] atlas;
            public BoneWeight[] weights;
            public int[] triangles;
            public int hip,chest,neck,leftLeg,rightLeg,knee;
            public int rightKnee,head,eye;
            public int[] feet,shoulders,elbows,hands;
            readonly List<int>[] slices=new List<int>[80];
            public readonly List<Vector3> points=new List<Vector3>(2600);
            public readonly List<BoneWeight> skin=new List<BoneWeight>(2600);
            public readonly List<Vector2> uv=new List<Vector2>(2600);
            public readonly List<int> faces=new List<int>(14500);
            public int fabric;
            public bool far;
            float waist,top,hem,width;
            const float Pi=Mathf.PI;
            static int Bin(float y)=>Mathf.Clamp((int)(y*40),0,79);
            // Keep the strongest influence first, including on lower skin quality settings.
            public static BoneWeight Mix(int i,int j,float t)=>t<=.5f?
                new BoneWeight{boneIndex0=i,boneIndex1=j,weight0=1-t,weight1=t}:
                new BoneWeight{boneIndex0=j,boneIndex1=i,weight0=t,weight1=1-t};
            static Vector3 Radial(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            static Vector2 Cloth(float x,float y,int kind=0)=>new Vector2(340+680*kind+x*512,16+y*512)/2048;
            struct Stitch {
                public Vector3 at;
                public BoneWeight w;
                public Vector2 tex;
                public Stitch(Vector3 v,BoneWeight b,Vector2 t){at=v;w=b;tex=t;}
            }
            IEnumerable<int> Patch(int columns,int rows,Func<float,float,Stitch> sample,bool reverse=false){
                for(int row=0;row<=rows;row++)for(int col=0;col<=columns;col++){
                    if((col&7)==0)yield return 0;
                    var s=sample((float)col/columns,(float)row/rows);
                    int i=points.Count;
                    points.Add(s.at);skin.Add(s.w);uv.Add(s.tex);
                    if(col==0||row==0)continue;
                    int a=i-columns-2,b=reverse?i-1:a+1,c=reverse?a+1:i-1;
                    faces.Add(a);faces.Add(b);faces.Add(i);
                    faces.Add(a);faces.Add(i);faces.Add(c);
                }
            }
            bool Arm(int i)=>i==shoulders[0]||i==shoulders[1]||i==elbows[0]||i==elbows[1];
            public IEnumerable<int> Prepare(){
                waist=joint[hip].y;
                top=joint[neck].y;
                hem=joint[knee].y;
                width=Mathf.Abs(joint[shoulders[0]].x-joint[shoulders[1]].x)*.5f;
                for(int t=0;t<triangles.Length;t+=3){
                    if(t%384==0)yield return 0;
                    int i=triangles[t],j=triangles[t+1],k=triangles[t+2];
                    var u=atlas[i];
                    bool pants=fabric==3&&(u.x<.5f&&u.y<.325f||u.x>.5f&&u.x<.75f&&u.y>.25f&&u.y<.5f);
                    if(fabric!=15&&!pants&&!(u.x>=.5f&&u.y>=.5f)&&!(u.x<.5f&&u.y<.5f&&Arm(weights[i].boneIndex0)))continue;
                    int lo=Bin(Mathf.Min(p[i].y,Mathf.Min(p[j].y,p[k].y)));
                    int hi=Bin(Mathf.Max(p[i].y,Mathf.Max(p[j].y,p[k].y)));
                    for(int h=lo;h<=hi;h++)(slices[h]??=new List<int>()).Add(t);
                }
            }
            // Intersect in the shirt's own rest pose. Keep the dominant corner's
            // original four influences, including clavicle and twist joints.
            Stitch Surface(Vector3 origin,Vector3 dir,float limit,float ease,Stitch s,bool sleeve=false){
                var bin=slices[Bin(origin.y)];
                if(bin==null)return s;
                float best=0;
                foreach(int t in bin){
                    int a=triangles[t],b=triangles[t+1],c=triangles[t+2];
                    if(!sleeve&&Arm(weights[a].boneIndex0))continue;
                    var e=p[b]-p[a];var f=p[c]-p[a];var r=Vector3.Cross(dir,f);
                    float det=Vector3.Dot(e,r);
                    if(Mathf.Abs(det)<1e-9f)continue;
                    var d=origin-p[a];
                    float u=Vector3.Dot(d,r)/det;
                    if(u<0||u>1)continue;
                    var q=Vector3.Cross(d,e);
                    float v=Vector3.Dot(dir,q)/det;
                    if(v<0||v+u>1)continue;
                    float depth=Vector3.Dot(f,q)/det;
                    if(depth<=best||depth>limit)continue;
                    best=depth;
                    var normal=(n[a]*(1-u-v)+n[b]*u+n[c]*v).normalized;
                    var hit=origin+dir*depth+normal*ease;
                    if(Vector3.Dot(hit-s.at,dir)>0)s.at=hit;
                    s.w=weights[1-u-v>Mathf.Max(u,v)?a:u>v?b:c];
                }
                return s;
            }
            BoneWeight Skirt(float x,float y){
                float t=Mathf.InverseLerp(waist+.035f,hem,y);
                float l=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.12f,x));
                int a=hip,b=leftLeg,c=rightLeg;
                float wa=1-t,wb=t*l,wc=t*(1-l);
                if(wb<wc){(b,c)=(c,b);(wb,wc)=(wc,wb);}
                if(wa<wb){(a,b)=(b,a);(wa,wb)=(wb,wa);}
                if(wb<wc){(b,c)=(c,b);(wb,wc)=(wc,wb);}
                return new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,weight0=wa,weight1=wb,weight2=wc};
            }
            Stitch Body(float angle,float y){
                float h=Mathf.InverseLerp(waist,top,y),drop=Mathf.InverseLerp(waist,hem,y);
                var dir=Radial(angle);
                float shoulder=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.8f,1,h));
                float w=Mathf.Lerp(width*(1.04f-.19f*Mathf.Sin(h*Pi))+.025f+.045f*drop,.091f,shoulder);
                float d=Mathf.Lerp(.151f-.026f*Mathf.Sin(h*Pi)+.026f*drop,.1f,shoulder);
                float z=Mathf.Lerp(.008f,joint[neck].z,h*h);
                float fold=(.010f*Mathf.Sin(angle*9+y*3)+.007f*Mathf.Sin(angle*14-y*4))*(.36f+drop)
                    +.004f*Mathf.Sin(42*y+angle*3+Mathf.Sin(6*angle));
                var at=new Vector3((w+fold)*dir.x,y,z+(d+fold)*dir.z);
                var center=new Vector3(0,y,z);
                var s=new Stitch(at,y<waist?Skirt(at.x,y):Mix(hip,chest,Mathf.Clamp01(h*1.45f)),Cloth(angle*.19f,y-hem));
                if(y<waist-.075f||y>top-.015f)return s;
                return Surface(center,(at-center).normalized,(at-center).magnitude+.04f,.018f,s);
            }
            IEnumerable<int> Coat(){
                int cols=far?14:32,rows=far?11:26;
                var shell=new Stitch[rows+1,cols+1];
                for(int j=0;j<=rows;j++){
                    for(int i=0;i<=cols;i++){
                        if((i&7)==0)yield return 0;
                        float angle=Pi*(2f*i/cols-1);
                        float y=Mathf.Lerp(hem+.009f*Mathf.Cos(5*angle+.7f),top,(float)j/rows);
                        shell[j,i]=Body(angle,y);
                    }
                    yield return 0;
                }
                for(int j=1;j<rows;j++){
                    for(int i=0;i<=cols;i++){
                        if((i&7)==0)yield return 0;
                        var mean=(shell[j-1,i].at+shell[j+1,i].at)*.5f;
                        shell[j,i].at=Vector3.Lerp(shell[j,i].at,mean,.32f);
                    }
                }
                foreach(int step in Patch(cols,rows,(u,v)=>shell[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)]))yield return step;
                // Sample the finished facets again for applied details so they cannot
                // float away from a shallow fold.
                Stitch On(float a,float y,float lift){
                    float x=(a/Pi+1)*cols*.5f,z=Mathf.InverseLerp(hem,top,y)*rows;
                    int i=(int)x,j=Mathf.Min((int)z,rows-1);
                    var s=shell[Mathf.RoundToInt(z),Mathf.RoundToInt(x)];
                    s.at=Vector3.Lerp(Vector3.Lerp(shell[j,i].at,shell[j,i+1].at,x-i),
                        Vector3.Lerp(shell[j+1,i].at,shell[j+1,i+1].at,x-i),z-j)+Radial(a)*lift;
                    return s;
                }
                foreach(int step in Sleeves())yield return step;
                // Stand collar turns down into a gathered hood across the back.
                foreach(int step in Patch(far?14:32,far?2:5,(u,v)=>{
                    float f=(u*2-1)*Pi;
                    var s=On(f*.999f,top-.044f,0);
                    var target=joint[neck]+Radial(f)*(.11f+.008f*Mathf.Cos(3*f)+.012f*Mathf.Sin(v*Pi));
                    target.y+=.052f-.04f*Mathf.Cos(f);
                    s.at=Vector3.Lerp(s.at,target,v);s.tex=Cloth(f*.115f,2.48f+v*.125f);return s;
                }))yield return step;
                foreach(int step in Patch(far?12:26,far?5:11,(u,v)=>{
                    float f=(u-.5f)*Pi;
                    float gather=Mathf.Max(0,Mathf.Cos(f));
                    float billow=Mathf.Sin(v*Pi);
                    float y=top+.034f-.263f*v*gather+.013f*Mathf.Sin(5*f)*billow-.04f*(1-gather);
                    var at=new Vector3(Mathf.Sin(f)*(.089f+.055f*billow+.02f*v),y,
                        joint[neck].z-.019f-gather*(.085f+.067f*billow+.011f*v+.017f*Mathf.Sin(17*v+3*f)));
                    return new Stitch(at,Mix(chest,neck,.12f*(1-v)),Cloth(f*.155f,2.32f-.34f*v));
                }))yield return step;
                if(far)yield break;
                yield return 0;
                foreach(int step in Patch(4,26,(u,v)=>{
                    float y=Mathf.Lerp(hem+.012f,top-.018f,v);
                    var s=On((u-.5f)*.213f,y,.003f+.004f*Mathf.Sin(Pi*u));
                    s.tex=Cloth((u-.5f)*.058f,y-hem);return s;
                }))yield return step;
                for(int k=0;k<5;k++){
                    var stud=On(0,top-.09f-k*.154f,.009f);
                    foreach(int step in Patch(20,2,(u,v)=>{
                        float f=2*Pi*u,r=.0105f*(1-.985f*v);
                        var s=stud;s.at+=new Vector3(Mathf.Cos(f)*r,Mathf.Sin(f)*r,.004f*Mathf.Sin(v*1.8f));
                        s.tex=new Vector2(64+Mathf.Cos(f)*r*3550,1024+Mathf.Sin(f)*r*3550)/2048;
                        return s;
                    }))yield return step;
                }
                for(int side=-1;side<=1;side+=2){
                    foreach(int step in Patch(7,5,(u,v)=>{
                        float angle=side*.76f+(u-.5f)*.74f;
                        var s=On(angle,waist-.124f+.167f*v+.02f*side*u,.004f+.01f*Mathf.Sin(u*Pi)*v);
                        s.tex=Cloth(.24f+(u-.5f)*.15f,1.438f+v*.17f);return s;
                    }))yield return step;
                    foreach(int step in Patch(7,3,(u,v)=>{
                        var s=On(side*.76f+(u-.5f)*.79f,waist+.001f+.059f*v+.02f*side*u-.013f*Mathf.Sin(u*Pi),
                            .021f-.01f*v+.005f*Mathf.Sin(Pi*v));
                        s.tex=Cloth(.24f+(u-.5f)*.15f,1.438f+v*.06f);return s;
                    }))yield return step;
                }
            }
            IEnumerable<int> Sleeves(){
                for(int side=0;side<2;side++){
                    int arm=shoulders[side],elbow=elbows[side],hand=hands[side];
                    var a=joint[arm];var b=joint[elbow];var c=joint[hand];
                    var axis=(c-a).normalized;
                    var cross=Vector3.Cross(axis,Vector3.forward).normalized;
                    var front=Vector3.Cross(cross,axis);
                    int rings=far?6:14,around=far?8:20;
                    var sleeve=new Stitch[rings+1,around+1];
                    for(int j=0;j<=rings;j++){
                        float t=(float)j/rings;
                        var center=t<.5f?Vector3.LerpUnclamped(a,b,t*2.12f-.12f):Vector3.Lerp(b,c,t*1.94f-.97f);
                        for(int i=0;i<=around;i++){
                            if((i&7)==0)yield return 0;
                            float f=2*Pi*i/around;
                            var dir=front*Mathf.Cos(f)+cross*Mathf.Sin(f);
                            float r=.091f-.039f*t+.005f*Mathf.Sin(37*t+2*f)+.003f*Mathf.Cos(54*t-3*f);
                            if(fabric==5)r+=.098f*t*t;
                            else if(fabric==4)r+=.023f*t;
                            else if(fabric>=7)r+=.01f+.005f*t;
                            if(j==rings-1)r+=.008f;
                            if(j==0)r=.082f;
                            var w=t<.5f?Mix(arm,elbow,Mathf.SmoothStep(0,.5f,Mathf.InverseLerp(.32f,.5f,t))):
                                Mix(elbow,arm,.5f*(1-Mathf.InverseLerp(.5f,.66f,t)));
                            var s=new Stitch(center+dir*r,w,Cloth((f-Pi)*.073f,2.49f+(1-t)*.53f));
                            var cut=Surface(center,dir,r+.014f,.018f,s,true);
                            if(j<=2||fabric>=6&&cut.w.boneIndex0!=arm&&cut.w.boneIndex0!=elbow&&cut.w.boneIndex0!=hand)cut.w=w;
                            if(fabric>=4){
                                cut.tex=Swatch((f-Pi)*.087f,.046f+(1-t)*.54f);
                                if(fabric==5)cut.at.y-=t*t*.066f;
                            }
                            sleeve[j,i]=cut;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(around,rings,(u,v)=>sleeve[Mathf.RoundToInt(v*rings),Mathf.RoundToInt(u*around)]))yield return step;
                    // Raglan yoke overlaps the stand collar and the top sleeve ring.
                    foreach(int step in Patch(around,far?2:5,(u,v)=>{
                        var s=sleeve[0,Mathf.RoundToInt(u*around)];
                        var inner=joint[neck]+Vector3.down*.054f+Vector3.right*(side==0?.052f:-.052f);
                        float angle=u*Pi*2;
                        var q=inner+Vector3.forward*(.087f*Mathf.Cos(angle))+cross*(.066f*Mathf.Sin(angle));
                        s.at=Vector3.Lerp(q,s.at,v)+Vector3.up*(.015f*Mathf.Sin(v*Pi));
                        s.w=Mix(chest,arm,v);s.tex=fabric==0?Cloth((u-.5f)*.5f,2.24f+.132f*v):Swatch((u-.5f)*.5f,.1f+.132f*v);return s;
                    }))yield return step;
                    foreach(int step in Patch(around,1,(u,v)=>{
                        var s=sleeve[rings,Mathf.RoundToInt(u*around)];
                        s.at=Vector3.Lerp(s.at,c,.48f*v);s.tex.y-=v*.006f;return s;
                    }))yield return step;
                    if(!far&&fabric==7){
                        foreach(int step in Patch(20,4,(u,v)=>{
                            float angle=2*Pi*u,r=.02f+.98f*v;
                            float x=(.5f+.108f*Mathf.Cos(angle)*r)*around;
                            float y=(.5f+.16f*Mathf.Sin(angle)*r)*rings;
                            int i=(int)x,j=(int)y;
                            var s=sleeve[Mathf.RoundToInt(y),Mathf.RoundToInt(x)];
                            s.at=Vector3.Lerp(Vector3.Lerp(sleeve[j,i].at,sleeve[j,i+1].at,x-i),
                                Vector3.Lerp(sleeve[j+1,i].at,sleeve[j+1,i+1].at,x-i),y-j)-front*.005f;
                            s.tex=Cloth(.066f*Mathf.Cos(angle)*r,.45f+.09f*Mathf.Sin(angle)*r,2);
                            return s;
                        },true))yield return step;
                    }
                }
            }
            Vector2 Swatch(float x,float y,bool tape=false){
                int index=fabric-4;
                return new Vector2(680+340*(index%4)+(tape?10:180+Mathf.Clamp(x*512,-152,152)),
                    1144+448*(index/4)+12+Mathf.Clamp(y*512,0,421))/2048;
            }
            IEnumerable<int> Apron(){
                float belt=waist+.127f,bib=top-.148f,end=Mathf.Lerp(waist,hem,.55f);
                Stitch Canvas(float f,float y,float lift){
                    float h=Mathf.InverseLerp(waist,top,y),drop=Mathf.InverseLerp(belt,end,y);
                    float w=width*(.86f-.112f*Mathf.Sin(h*Pi))+.018f+.055f*drop;
                    float d=.155f+.019f*drop+.009f*Mathf.Sin(h*6+.8f);
                    float fold=.011f*Mathf.Sin(12*f+3*y)*drop+.004f*Mathf.Sin(24*y+5*f);
                    var center=new Vector3(0,y,joint[neck].z*h*h);
                    var at=center+new Vector3((w+fold)*Mathf.Sin(f),0,(d+fold)*Mathf.Cos(f));
                    var s=new Stitch(at,y<=waist?Skirt(at.x,y):Mix(hip,chest,Mathf.Clamp01(h*1.55f)),Cloth(.201f*f,y-end,fabric));
                    if(y>waist-.06f)s=Surface(center,(at-center).normalized,(at-center).magnitude+.062f,.008f,s);
                    // Bridge shirt buttons and the gathered fly instead of embossing them.
                    float bridge=Mathf.Max(0,1-1.4f*Mathf.Abs(f));
                    if(bridge>0)s.at.z=Mathf.Max(s.at.z,center.z+d*Mathf.Cos(f)+.019f*bridge);
                    s.at+=Radial(f)*lift;
                    return s;
                }
                int cols=far?12:32,rows=far?10:26;
                var panel=new Stitch[rows+1,cols+1];
                for(int j=0;j<=rows;j++){
                    float v=(float)j/rows;
                    for(int i=0;i<=cols;i++){
                        if((i&7)==0)yield return 0;
                        float u=2f*i/cols-1;
                        float y=Mathf.Lerp(end+.012f*Mathf.Cos(6*u+.3f),bib-.012f*(1-u*u),v);
                        float reach=Mathf.Lerp(1.43f,.56f,Mathf.Pow(Mathf.InverseLerp(belt,bib,y),.56f));
                        panel[j,i]=Canvas(u*reach,y,.002f);
                    }
                    yield return 0;
                }
                foreach(int step in Patch(cols,rows,(u,v)=>panel[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)]))yield return step;
                foreach(int step in Patch(far?18:48,far?1:4,(u,v)=>{
                    float f=Pi*(2*u-1);
                    var s=Canvas(f,belt+.041f*v+.005f*Mathf.Cos(3*f),.012f+.003f*Mathf.Sin(v*Pi));
                    s.tex=Cloth(.195f*f,1.434f+v*.057f,fabric);return s;
                }))yield return step;
                yield return 0;
                // Neck tape climbs the bib, passes over both shoulders and returns behind the neck.
                foreach(int step in Patch(far?1:4,far?14:36,(u,v)=>{
                    float f=Mathf.Lerp(0,2*Pi,v),side=v<.5f?1:-1;
                    float a=.48f*side+(u-.5f)*.16f;
                    var s=Canvas(a,bib-.017f,.008f);
                    var high=joint[neck]+new Vector3(side*.108f, .012f,-.002f);
                    if(v<.25f||v>.75f){
                        float t=Mathf.Min(v,1-v)*4;
                        var at=Vector3.Lerp(s.at,high+Vector3.right*(u-.5f)*.032f,t);
                        at.z+=.036f*Mathf.Sin(t*Pi);
                        s.at=at;
                    }else{
                        float turn=f-Pi*.5f;
                        s.at=joint[neck]+new Vector3(Mathf.Cos(turn)*.108f,.012f-.024f*Mathf.Sin(turn),-.102f*Mathf.Sin(turn))
                            +new Vector3(Mathf.Cos(turn),0,-Mathf.Sin(turn))*(u-.5f)*.032f;
                    }
                    s.w=Mix(chest,neck,.13f);s.tex=Cloth((u-.5f)*.035f,1.434f+v*.72f,fabric);return s;
                }))yield return step;
                if(far)yield break;
                yield return 0;
                for(int side=-1;side<=1;side+=2){
                    foreach(int step in Patch(3,12,(u,v)=>{
                        var s=Canvas(side*(Pi-.58f*v)-(u-.5f)*.18f,belt+.024f-v*(.255f+side*.032f),.024f);
                        s.at.z-=.009f*Mathf.Sin(v*Pi*3)+.013f*v;
                        s.tex=Cloth((u-.5f)*.044f,1.44f+v*.27f,fabric);return s;
                    }))yield return step;
                    foreach(int step in Patch(4,12,(u,v)=>{
                        var s=Canvas(side*(Pi-.52f*Mathf.Sin(Pi*v)),belt+.03f+.024f*Mathf.Sin(2*Pi*v)+(u-.5f)*.032f,.024f);
                        s.at.z-=.026f*v;s.tex=Cloth((u-.5f)*.035f,1.44f+v*.24f,fabric);return s;
                    }))yield return step;
                }
                foreach(int step in Patch(24,10,(u,v)=>{
                    var s=Canvas((u-.5f)*1.29f,belt-.192f+.161f*v-.009f*Mathf.Abs(Mathf.Sin(u*2*Pi))*v,.015f+.015f*v*Mathf.Abs(Mathf.Sin(2*Pi*u)));
                    s.tex=Cloth((u-.5f)*.27f,1.435f+v*.207f,fabric);return s;
                }))yield return step;
            }
            IEnumerable<int> Overalls(){
                float belt=waist+.096f,bib=top-.16f;
                Vector2 Denim(float u,float v)=>new Vector2(340+512*u,1597+512*v)/2048;
                Stitch Bib(float f,float y,float lift){
                    var s=Body(f,y);
                    s.at-=Radial(f)*.012f;
                    if(y>waist&&y<=belt+.02f)s.at.x*=.94f;
                    var center=new Vector3(0,y,joint[neck].z*Mathf.Pow(Mathf.InverseLerp(waist,top,y),2));
                    var dir=(s.at-center).normalized;
                    s=Surface(center,dir,(s.at-center).magnitude+.055f,.006f,s);
                    s.at+=Radial(f)*lift;
                    if(y<=belt+.02f)s.at.z-=.011f*Mathf.Pow(Mathf.Max(0,-Mathf.Cos(f)),2);
                    s.tex=Denim(f*.172f,y-waist+.174f);return s;
                }
                int count=far?16:32;
                var panel=new Stitch[count+1,13];
                for(int i=0;i<=count;i++){
                    float f=(i*2f/count-1)*Pi;
                    for(int j=0;j<=12;j++){
                        float y=Mathf.Lerp(waist+.006f,belt+.014f,j/12f);
                        panel[i,j]=Bib(f,y,.009f);
                    }
                    yield return 0;
                }
                foreach(int step in Patch(count,far?3:12,(u,v)=>panel[Mathf.RoundToInt(u*count),Mathf.RoundToInt(v*12)]))yield return step;
                int cols=far?8:20;
                for(int side=0;side<2;side++){
                    int leg=side==0?leftLeg:rightLeg;
                    int calf=side==0?knee:rightKnee;
                    float sign=side==0?1:-1;
                    int rings=far?7:18;
                    var tube=new Stitch[cols+1,rings+1];
                    for(int j=0;j<=rings;j++){
                        float t=j/(float)rings;
                        var center=t<.5f?Vector3.Lerp(joint[feet[side]],joint[calf],.11f+t*1.78f):Vector3.Lerp(joint[calf],joint[leg],(t-.5f)*1.95f);
                        for(int i=0;i<=cols;i++){
                            if((i&7)==0)yield return 0;
                            float angle=(2f*i/cols-1)*Pi;
                            var dir=Radial(angle);
                            float fold=.005f*Mathf.Sin(35*t+3*angle)+.004f*Mathf.Sin(58*t-2*angle);
                            float r=.079f+.025f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.99f,t))+fold;
                            var at=center+dir*r;
                            at.z+=dir.z*(.016f*t+.022f*Mathf.Max(0,t-.6f));
                            at.y+=.007f*Mathf.Sin(angle*3+.5f)*Mathf.Pow(1-t,3);
                            var s=new Stitch(at,Mix(calf,leg,Mathf.InverseLerp(.38f,.62f,t)),Denim(angle*.102f,t*.533f));
                            s=Surface(center,dir,r+.029f,.006f,s);
                            // Flatten the inseam to the fly and fan the outer half into the waistband.
                            float rise=Mathf.InverseLerp(.74f,1,t);
                            if(rise>0){
                                float theta=sign*angle;
                                float a=theta<0?(theta<-Pi*.5f?Pi:0):theta;
                                var seat=Bib(sign*a,waist+.006f,.009f);
                                if(theta<0){
                                    float k=-theta/Pi;
                                    seat.at.x=0;
                                    seat.at.z=Mathf.Lerp(.15f,-.181f,k);
                                    if(k<.001f||k>.999f)seat=Bib(sign*a,waist+.006f,.009f);
                                    seat.at.y-=.162f*Mathf.Sin(k*Pi);
                                }
                                s.at=Vector3.Lerp(s.at,seat.at,rise);
                                s.at.z-=.016f*rise*(1-rise)*4*Mathf.Max(0,-dir.z);
                                if(j==rings){
                                    if(i==0||i==cols)seat=Bib(sign*Pi,waist+.006f,.009f);
                                    s.at=seat.at;s.w=seat.w;
                                }
                            }
                            tube[i,j]=s;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(cols,rings,(u,v)=>tube[Mathf.RoundToInt(u*cols),Mathf.RoundToInt(v*rings)]))yield return step;
                    foreach(int step in Patch(far?2:5,far?12:30,(u,v)=>{
                        float f=sign*.54f+(u-.5f)*.26f;
                        var start=Bib(f,bib-.035f,.012f);
                        var stop=Bib(sign*(Pi-.18f)-(u-.5f)*.24f,belt,.007f);
                        var shoulder=joint[neck]+new Vector3(sign*.112f+.047f*(u-.5f),.022f,0);
                        var s=v<.34f?start:stop;
                        float t=v<.34f?v/.34f:(1-v)/.66f;
                        s.at=Vector3.Lerp(s.at,shoulder,t);
                        s.at.z+=(v<.34f?.046f:-.049f)*Mathf.Sin(t*Pi);
                        if(v>=.34f){
                            var rear=Bib(sign*(Pi-.18f-.74f*t)-(u-.5f)*.24f,s.at.y,.009f);
                            float edge=Mathf.Min(rear.at.z,shoulder.z-.118f);
                            s.at.z=Mathf.Min(s.at.z,Mathf.Lerp(edge,shoulder.z,Mathf.InverseLerp(.88f,1,t)));
                        }
                        s.w=Mix(hip,chest,Mathf.InverseLerp(waist,top-.15f,s.at.y));
                        s.tex=Denim((u-.5f)*.047f+.157f,.061f+.68f*v);
                        return s;
                    }))yield return step;
                    if(far)continue;
                    var stud=Bib(sign*.54f,bib-.018f,.018f);
                    foreach(int step in Patch(20,2,(u,v)=>{
                        var s=stud;
                        var r=.012f*(1-.98f*v);
                        float f=u*2*Pi;
                        s.at+=new Vector3(r*Mathf.Cos(f),r*Mathf.Sin(f),.004f*v-sign*.005f*Mathf.Cos(f)*(1-v));
                        s.tex=new Vector2(615+r*3100*Mathf.Cos(f),1970+r*3100*Mathf.Sin(f))/2048;
                        return s;
                    }))yield return step;
                    yield return 0;
                }
                foreach(int step in Patch(far?8:20,far?5:12,(u,v)=>{
                    float f=(u-.5f)*Mathf.Lerp(2.14f,1.49f,v);
                    var s=Bib(f,Mathf.Lerp(belt-.012f,bib,v),.004f);
                    s.tex=Denim((u-.5f)*.32f,.574f+(v-1)*(bib-belt));return s;
                }))yield return step;
                yield return 0;
                foreach(int step in Patch(count,far?1:4,(u,v)=>{
                    var s=Bib((2*u-1)*Pi,belt-.024f+.044f*v,.014f);
                    s.tex=Denim((u-.5f)*1.1f,.536f+v*.047f);return s;
                }))yield return step;
                if(far)yield break;
                yield return 0;
                foreach(int step in Patch(14,8,(u,v)=>{
                    var s=Bib((u-.5f)*1.03f,bib-.188f+.131f*v+.024f*Mathf.Abs(u-.5f)*(1-v),.011f+.006f*v);
                    s.tex=Denim((u-.5f)*.358f,.58f+(v-1)*.134f);return s;
                }))yield return step;
            }
            IEnumerable<int> Outerwear(){
                bool terry=fabric==4,choir=fabric==5,stars=fabric==6,jacket=fabric>=7,knit=fabric==8;
                if(choir)hem=Mathf.Lerp(joint[knee].y,joint[feet[0]].y,.49f);
                if(jacket)hem=waist-(knit?.128f:.162f);
                float belt=waist+.126f;
                float ease=terry?.016f:choir?.022f:stars?.016f:knit?.009f:fabric==7?.012f:.011f;
                float Opening(float y){
                    float v=Mathf.InverseLerp(belt-.034f,top,y);
                    if(choir)return .48f*Mathf.InverseLerp(top-.155f,top,y);
                    if(terry)return .67f*v;
                    return (stars?.194f:.114f)+.53f*v*v+.116f*Mathf.InverseLerp(belt,hem,y);
                }
                Stitch Outer(float a,float y,float lift){
                    var s=Body(a,y);
                    float drop=Mathf.InverseLerp(belt,hem,y);
                    float extra=ease-.018f;
                    if(choir)extra+=.012f+.044f*drop+(.004f+.009f*drop)*Mathf.Cos(13*a+.8f*y);
                    if(terry)extra+=.008f+.006f*Mathf.Sin(16*a+5*y)-.015f*Mathf.Exp(-900*(y-belt)*(y-belt));
                    if(jacket)extra+=.007f+.002f*Mathf.Sin(13*a+5*y)-.016f*drop;
                    if(jacket&&y<waist)extra+=.022f*drop*Mathf.Max(0,-Mathf.Cos(a));
                    if(jacket&&y>top-.2f)extra+=.012f;
                    if(y>top-.074f)extra+=.016f;
                    s.at+=Radial(a)*(extra+lift);
                    if(y<waist)s.w=Skirt(s.at.x,y);
                    return s;
                }
                // Two mirrored panels meet on the center back. Cut the front opening in
                // the pattern so both facings follow the same spine and skirt weights.
                for(int side=-1;side<=1;side+=2){
                    int cols=far?8:18,rows=far?12:terry?21:24;
                    var panel=new Stitch[rows+1,cols+1];
                    for(int j=0;j<=rows;j++){
                        for(int i=0;i<=cols;i++){
                            if((i&7)==0)yield return 0;
                            float t=(float)i/cols;
                            float y=Mathf.Lerp(hem+.008f*Mathf.Sin(t*18+.5f),top,(float)j/rows);
                            float a=side*Mathf.Lerp(Opening(y),Pi,t);
                            var s=Outer(a,y,0);
                            s.tex=Swatch(stars?(t*256-148)/512:(t-.5f)*.58f,(y-hem)*Mathf.Min(1,.8f/(top-hem)));
                            panel[j,i]=s;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(cols,rows,(u,v)=>panel[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)],side<0))yield return step;
                    foreach(int step in Patch(far?2:5,rows,(u,v)=>{
                        int j=Mathf.RoundToInt(v*rows);
                        var s=panel[j,0];
                        float y=s.at.y;
                        float lapel=Mathf.InverseLerp(belt,top-.08f,y);
                        if(jacket&&!knit&&y>top-.116f)lapel*=.42f;
                        float w=choir?.018f:knit?.032f:.036f+.061f*lapel;
                        var q=Outer(side*(Opening(y)+u*w*5.6f),y,.008f+.012f*Mathf.Sin(Pi*u));
                        if(jacket&&!knit)q.at.z+=lapel*u*.029f;
                        s.at=Vector3.Lerp(s.at+Radial(Opening(y)*side)*.007f,q.at,Mathf.Clamp01(u*4));
                        s.tex=Swatch(u*w,v*.772f,choir||knit);
                        if(jacket&&!knit&&u>.96f)s.tex=Swatch(0,v*.772f,true);
                        if(stars)s.tex=Swatch(-.21f+u*.065f,.105f+v*.024f);
                        return s;
                    },side<0))yield return step;
                    yield return 0;
                    if(!far&&(terry||jacket)){
                        foreach(int step in Patch(8,5,(u,v)=>{
                            float y=belt-.213f+.153f*v+.024f*u;
                            if(jacket&&!knit)y=belt-.093f+.043f*v+.013f*u;
                            var s=Outer(side*(.42f+u*.77f),y,.007f+.013f*Mathf.Sin(Pi*u)*v);
                            s.tex=Swatch(u*.15f,v*.166f);return s;
                        },side<0))yield return step;
                    }
                }
                foreach(int step in Sleeves())yield return step;
                // Shawl collar, folded back over the shoulder seams.
                foreach(int step in Patch(far?14:32,far?2:5,(u,v)=>{
                    float f=Mathf.Lerp(Opening(top),2*Pi-Opening(top),u);
                    var s=Outer(f,top-.062f,.005f);
                    var target=joint[neck]+Radial(f)*(.105f+.017f*Mathf.Sin(v*Pi));
                    target.y+=.033f-.029f*Mathf.Cos(f);
                    s.at=Vector3.Lerp(s.at,target,v);s.tex=Swatch((u-.5f)*.55f,.15f*v,choir||stars);return s;
                }))yield return step;
                if(jacket&&!far){
                    yield return 0;
                    int buttons=knit?5:2;
                    for(int k=0;k<buttons;k++){
                        float y=knit?waist-.058f+.092f*k:belt-.072f+.106f*k;
                        var at=Outer(Opening(y)+.084f,y,.018f);
                        foreach(int step in Patch(20,2,(u,v)=>{
                            var s=at;
                            float f=2*Pi*u,r=.0105f*(1-.98f*v);
                            s.at+=new Vector3(Mathf.Cos(f)*r,Mathf.Sin(f)*r,.004f*v);
                            s.tex=new Vector2(64+Mathf.Cos(f)*r*3500,1024+Mathf.Sin(f)*r*3500)/2048;
                            return s;
                        }))yield return step;
                    }
                }
                if(terry){
                    yield return 0;
                    foreach(int step in Patch(far?18:36,far?2:4,(u,v)=>{
                        float a=(u*2-1)*Pi;
                        var s=Outer(a,belt+.052f*(v-.5f)+.009f*Mathf.Sin(2*a),.013f+.006f*Mathf.Sin(3*Pi*v));
                        s.tex=Swatch((u-.5f)*.58f,.055f*v);return s;
                    }))yield return step;
                    if(!far){
                        for(int side=-1;side<=1;side+=2){
                            foreach(int step in Patch(5,12,(u,v)=>{
                                var s=Outer(.19f+side*.41f*v+(u-.5f)*.24f,belt-(.254f+.05f*side)*v,.03f+.009f*Mathf.Sin(v*12+u));
                                s.tex=Swatch(u*.05f,.31f*v);return s;
                            },true))yield return step;
                        }
                        foreach(int step in Patch(12,5,(u,v)=>{
                            var s=Outer(.19f+(u-.5f)*.4f,belt+(v-.5f)*.07f+.02f*(u-.5f),.036f+.02f*Mathf.Sin(u*Pi)*Mathf.Sin(v*Pi));
                            s.tex=Swatch(.08f*u,.07f*v);return s;
                        }))yield return step;
                    }
                }
            }
            IEnumerable<int> Sash(){
                // Signed distance from a shoulder-to-hip plane in bind space.
                // Intersect both faces of the same shirt, returning over the shoulder.
                float left=width*.64f,right=-width*.89f;
                float slope=(top-waist+.054f)/(left-right);
                float norm=Mathf.Sqrt(1+slope*slope);
                int cols=far?3:10,rows=far?15:42;
                for(int side=-1;side<=1;side+=2){
                    var band=new Stitch[rows+1,cols+1];
                    for(int j=0;j<=rows;j++){
                        float v=(float)j/rows;
                        for(int i=0;i<=cols;i++){
                            if((i&7)==0)yield return 0;
                            float u=(float)i/cols;
                            float off=(u-.5f)*.09f;
                            float y=Mathf.Lerp(waist-.048f,top+.006f,v);
                            float x=left+(y-top-.006f+off*norm)/slope;
                            float edge=Mathf.InverseLerp(top-.115f,top+.006f,y);
                            var center=new Vector3(x,y,Mathf.Lerp(0,joint[neck].z,v*v));
                            var dir=Vector3.forward*side;
                            float depth=Mathf.Sqrt(Mathf.Max(.08f,1-x*x/(width*width)))*.142f+.008f;
                            var s=new Stitch(center+dir*depth,Mix(hip,chest,Mathf.Clamp01(v*1.5f)),Swatch(off,v*.72f,i==0||i==cols));
                            s=Surface(center,dir,.231f,.006f,s);
                            s.at.z+=side*(.009f+.003f*Mathf.Sin(u*Pi));
                            s.at.z=Mathf.Lerp(s.at.z,center.z,Mathf.Pow(edge,2));
                            s.at.z=Mathf.Lerp(center.z,s.at.z,Mathf.Min(1,v*13));
                            s.at.x=Mathf.Lerp(-width-.021f+off*.28f,s.at.x,Mathf.Min(1,v*9));
                            s.at.y-=.028f*edge*edge*(u-.2f);
                            s.at.y-=off*Mathf.Max(0,1-v*10);
                            band[j,i]=s;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(cols,rows,(u,v)=>band[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)],side<0))yield return step;
                }
            }
            IEnumerable<int> Vest(){
                float bottom=waist-.071f;
                int rows=far?12:25,cols=far?6:15;
                for(int side=-1;side<=1;side+=2){
                    for(int face=-1;face<=1;face+=2){
                        var panel=new Stitch[rows+1,cols+1];
                        for(int j=0;j<=rows;j++){
                            float v=(float)j/rows;
                            float y=Mathf.Lerp(bottom,top+.013f,v);
                            float shoulder=Mathf.InverseLerp(top-.206f,top+.013f,y);
                            float join=Mathf.InverseLerp(top-.086f,top+.013f,y);
                            float opening=face==1?shoulder:join*join;
                            for(int i=0;i<=cols;i++){
                                if((i&7)==0)yield return 0;
                                float u=(float)i/cols;
                                float a=Mathf.Lerp(opening*.71f,Pi*.5f-.46f*Mathf.Sin(shoulder*Pi*.76f),u);
                                var s=Body(side*(face==1?a:Pi-a),y);
                                s.at-=new Vector3(side*Mathf.Sin(a),0,face*Mathf.Cos(a))*.007f;
                                float x=side*Mathf.Lerp(.084f,.169f,u);
                                s.at.x=Mathf.Lerp(s.at.x,x,shoulder*shoulder);
                                s.at.z=Mathf.Lerp(s.at.z,joint[neck].z,join*join);
                                s.at.y-=join*.017f*u;
                                if(shoulder>0){
                                    float limit=face==1?.123f:.148f;
                                    float depth=limit*Mathf.Sqrt(Mathf.Max(0,1-join*join));
                                    float z=joint[neck].z+face*depth;
                                    float blend=Mathf.Clamp01(shoulder*3);
                                    s.at.z=face*Mathf.Max(face*s.at.z,face*Mathf.Lerp(s.at.z,z,blend));
                                    if(j==rows)s.at.z=joint[neck].z;
                                }
                                if(y<waist+.04f)s.at.z+=face*.021f*(1-u*u);
                                s.at.z+=face*(1-join)*(.014f+.006f*shoulder)*(1-u*u*(1-shoulder));
                                s.tex=Swatch((u-.5f)*.3f,y-bottom,j==0||i==0&&face==1||i==cols&&shoulder>0);
                                if(j==rows)s.w=Mix(chest,shoulders[side==1?0:1],u*.38f);
                                panel[j,i]=s;
                            }
                            yield return 0;
                        }
                        foreach(int step in Patch(cols,rows,(u,v)=>panel[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)],side*face<0))yield return step;
                        if(far||face<0)continue;
                        foreach(int step in Patch(3,rows,(u,v)=>{
                            var s=panel[Mathf.RoundToInt(v*rows),0];
                            s.at+=new Vector3(side*u*.008f,0,.004f);
                            s.tex=Swatch(0,.1f*v,true);return s;
                        },side<0))yield return step;
                    }
                }
            }
            IEnumerable<int> Scarf(){
                float length=fabric==12?.3f:.8f;
                Vector2 Yarn(float x,float y)=>new Vector2(860+x*512,1604+y*512)/2048;
                int around=far?12:32;
                // Turned edges of a double wrap, four centimeters deep.
                for(int turn=0;turn<2;turn++){
                    foreach(int step in Patch(around,far?4:10,(u,v)=>{
                        float a=(u*2-1)*Pi;
                        float r=.088f+.041f*Mathf.Sin(Pi*v)+.009f*turn+.007f*Mathf.Cos(4*a+v*Pi);
                        var at=joint[neck]+Radial(a)*r;
                        at.y+=.021f-.061f*turn-.092f*Mathf.Cos(Pi*v)*.55f+.022f*Mathf.Sin(a+turn*2)-.024f*Mathf.Cos(a);
                        return new Stitch(at,Mix(chest,neck,.35f+.28f*v),Yarn((u-.5f)*.55f,.14f*v));
                    }))yield return step;
                }
                for(int side=-1;side<=1;side+=2){
                    int rows=far?8:26,cols=far?3:9;
                    var end=new Stitch[rows+1,cols+1];
                    for(int j=0;j<=rows;j++){
                        float v=(float)j/rows;
                        for(int i=0;i<=cols;i++){
                            if((i&7)==0)yield return 0;
                            float u=(float)i/cols;
                            float y=top-.02f-v*(length-(side<0?.055f:0))+.006f*Mathf.Sin(Pi*u*3);
                            float a=side*(.21f+.18f*v)+.14f*Mathf.Sin(4*v)+(u-.5f)*.56f;
                            var s=Body(a,y);
                            s.at.z+=.01f+.007f*Mathf.Cos(4*Pi*u+v)+.018f*v;
                            s.at=Vector3.Lerp(joint[neck]+Radial(a)*(.134f+.011f*side)-Vector3.up*.019f,s.at,Mathf.Min(1,v*length*10));
                            s.tex=Yarn((u-.5f)*.11f,v*length);
                            if(y<waist)s.w=Skirt(s.at.x,y);
                            end[j,i]=s;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(cols,rows,(u,v)=>end[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)],true))yield return step;
                    if(far)continue;
                    for(int k=0;k<cols;k++){
                        foreach(int step in Patch(1,3,(u,v)=>{
                            var s=end[rows,k];s.at=Vector3.Lerp(s.at,end[rows,k+1].at,u*.53f);
                            s.at+=new Vector3(.005f*Mathf.Sin(7*k+3*v),-.032f-.008f*Mathf.Cos(k),.008f*Mathf.Sin(k))*v;
                            s.tex.y+=.009f*v;s.tex.x+=.002f*u;return s;
                        },true))yield return step;
                    }
                }
            }
            IEnumerable<int> Paint(){
                int cols=far?4:15,rows=far?1:4;
                var anchor=joint[head];
                float eyeLine=eye>=0?joint[eye].y:anchor.y+.078f;
                for(int side=-1;side<=1;side+=2)for(int stripe=0;stripe<2;stripe++){
                    var line=new Stitch[rows+1,cols+1];
                    for(int i=0;i<=cols;i++){
                        if((i&7)==0)yield return 0;
                        float u=(float)i/cols;
                        for(int j=0;j<=rows;j++){
                            float v=(float)j/rows;
                            float y=eyeLine-.032f-.013f*stripe+.009f*v+.008f*u+.0005f*Mathf.Sin(31*u+v);
                            var origin=new Vector3(anchor.x+side*(.024f+.038f*u),y,anchor.z);
                            var ink=new Stitch(origin,Mix(head,head,0),new Vector2(1450+u*50,928+v*12)/2048);
                            var s=Surface(origin,Vector3.forward,.194f,.001f,ink,true);
                            if(s.at.z<=origin.z)yield break;
                            line[j,i]=s;
                        }
                        yield return 0;
                    }
                    foreach(int step in Patch(cols,rows,(u,v)=>line[Mathf.RoundToInt(v*rows),Mathf.RoundToInt(u*cols)],side<0))yield return step;
                }
            }
            public IEnumerable<int> Pattern()=>fabric==15?Paint():fabric>=12?Scarf():fabric==10?Sash():fabric==11?Vest():fabric>=4?Outerwear():fabric==3?Overalls():fabric==0?Coat():Apron();
        }
    }
}
