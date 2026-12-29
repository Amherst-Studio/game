using UnityEngine;
using System.Collections.Generic;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        sealed partial class Park100Seat
        {
            internal Vector3 hand;
            internal float groundError;
            internal bool grounded100,settled;
        }

        // Props have a stable owner even when the crowd changes detail levels.
        readonly Transform[,] park100Items=new Transform[3,16];
        readonly Transform[] park100Discs=new Transform[3];
        readonly Transform[,] park100Sheets=new Transform[3,3];
        readonly Dog81[] park100Dogs=new Dog81[3];
        readonly Material[] park100Fur=new Material[3];
        readonly List<Mesh> park100Meshes=new(12);
        Material park100Ink;
        Texture2D park100Palette;

        // The torso and neck have their own atlas tiles. Keep the plain neck band,
        // but discard the chest straps, metal tag, pack and both lettering panels.
        Mesh Park100Coat(Mesh source){
            var mesh=Instantiate(source);
            var v=mesh.vertices;var uv=mesh.uv;var indices=mesh.triangles;
            int count=0;
            for(int i=0;i<indices.Length;i+=3){
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                var tile=(uv[a]+uv[b]+uv[c])/3;
                var center=(v[a]+v[b]+v[c])/3;
                bool fur=tile.y>.62f&&tile.y<.88f&&tile.x<.75f;
                bool band=tile.x>.25f&&tile.x<.5f&&tile.y<.5f&&center.y>.55f&&center.z>.17f;
                if(!fur&&!band)continue;
                indices[count++]=a;indices[count++]=b;indices[count++]=c;
            }
            mesh.SetTriangles(indices,0,count,0);
            park100Meshes.Add(mesh);
            return mesh;
        }
        Mesh park100Box,park100Round;
        Transform park100Root;

        Transform Park100Disc(int site)=>park100Discs[site];

        void Park100ArtStart(){
            if(Valley.Headless)return;
            park100Root=new GameObject("Lawn games").transform;
            park100Root.SetParent(folkRoot,false);
            park100Box=Street13Box();
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.SetActive(false);
            park100Round=ball.GetComponent<MeshFilter>().sharedMesh;
            Destroy(ball);
            Color[] tones={new(.12f,.09f,.08f),new(.93f,.86f,.68f),new(.75f,.29f,.075f),
                new(.045f,.34f,.38f),new(.92f,.19f,.025f),new(.63f,.13f,.08f),
                new(.42f,.53f,.63f),new(.13f,.22f,.45f),new(.73f,.85f,.12f)};
            // URP Lit reads the vertex palette through UV0.
            park100Palette=new Texture2D(tones.Length,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            park100Palette.SetPixels(tones);park100Palette.Apply(false,true);
            park100Ink=Street13Paint(Color.white,.32f);
            park100Ink.SetTexture("_BaseMap",park100Palette);
            var pieces=new List<CombineInstance>(20);
            var colors=new List<Color32>();
            var coords=new List<Vector2>();
            var models=new Dictionary<string,Mesh>();
            Transform current=null;
            void Finish(){
                if(!current)return;
                if(!models.TryGetValue(current.name,out var mesh)){
                    mesh=new Mesh{name=current.name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                    mesh.CombineMeshes(pieces.ToArray());
                    mesh.SetColors(colors);mesh.SetUVs(0,coords);
                    models.Add(current.name,mesh);park100Meshes.Add(mesh);
                }
                current.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                current.gameObject.AddComponent<MeshRenderer>().Unbounced().sharedMaterial=park100Ink;
                pieces.Clear();colors.Clear();coords.Clear();
            }
            void Piece(Transform parent,int dye,Vector3 p,Vector3 size,bool oval=false,float pitch=0){
                if(models.ContainsKey(parent.name))return;
                var shape=oval?park100Round:park100Box;
                pieces.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,Quaternion.Euler(pitch,0,0),size)});
                for(int i=0;i<shape.vertexCount;i++){
                    colors.Add(tones[dye]);coords.Add(new Vector2((dye+.5f)/tones.Length,.5f));
                }
            }
            var dog=Resources.Load<GameObject>("Props32Town/Shepherd81");
            var fur=Resources.Load<Material>("Props32Town/Wild");
            if(!dog||!fur)Debug.LogError("Lawn dog or coat material missing");
            var parts=dog&&fur?dog.GetComponentsInChildren<MeshFilter>(true):null;
            Mesh coat=null;
            if(parts!=null)foreach(var part in parts)if(part.name=="Coat81"&&part.sharedMesh&&part.sharedMesh.isReadable)
                coat=Park100Coat(part.sharedMesh);
            if(!coat)Debug.LogError("Fetch coat needs a readable Shepherd81 import");
            for(int site=0;site<3;site++){
                if(coat){
                    var tint=park100Fur[site]=new Material(fur);
                    tint.SetColor("_BaseColor",site==0?new Color(1,.84f,.68f):site==1?new Color(.63f,.53f,.48f):new Color(.89f,.93f,1));
                    var view=new DogView81(park100Root,parts,tint,coat);
                    park100Dogs[site]=new Dog81{view81=view};
                }
                Transform Group(string label){
                    Finish();
                    current=new GameObject(label).transform;
                    current.SetParent(park100Root,false);
                    current.gameObject.SetActive(false);
                    return current;
                }
                var disc=park100Discs[site]=Group("Flying disc");
                Piece(disc,4,default,new(.27f,.029f,.27f),true);
                Piece(disc,1,new(0,.006f,0),new(.14f,.02f,.14f),true);
                Piece(disc,4,new(0,.008f,0),new(.112f,.019f,.112f),true);
                var toy=park100Items[site,2]=Group("Fetch");
                Piece(toy,8,default,Vector3.one*.095f,true);
                var g=park100Items[site,3]=Group("Acoustic");
                Piece(g,2,new(.1f,0,0),new(.355f,.365f,.136f),true);
                Piece(g,2,new(-.095f,0,0),new(.294f,.298f,.134f),true);
                Piece(g,0,new(-.035f,0,.061f),new(.108f,.108f,.016f),true);
                Piece(g,0,new(-.352f,0,.027f),new(.505f,.056f,.042f));
                Piece(g,2,new(-.65f,0,.024f),new(.135f,.075f,.036f));
                Piece(g,0,new(.135f,0,.067f),new(.03f,.126f,.018f));
                for(int j=0;j<6;j++){
                    Piece(g,1,new(-.235f,(j-2.5f)*.007f,.078f),new(.74f,.0018f,.0018f));
                    Piece(g,6,new(-.605f-j%3*.041f,j<3?.046f:-.046f,.027f),new(.014f,.028f,.015f));
                }
                for(int k=4;k<=6;k+=2){
                    var book=park100Items[site,k]=Group(k==4?"Paperback":"Textbook");
                    Piece(book,k==4?7:5,new(0,0,.008f),new(.303f,.207f,.009f));
                    for(int j=-1;j<=1;j+=2){
                        Piece(book,1,new(j*.075f,0,-.006f),new(.143f,.199f,.019f));
                        for(int line=0;line<4;line++)
                            Piece(book,6,new(j*.075f,.052f-.025f*line,-.016f),new(.108f,.004f,.002f));
                    }
                }
                var pc=park100Items[site,5]=Group("Notebook computer");
                Piece(pc,6,default,new(.337f,.016f,.223f));
                Piece(pc,0,new(0,.009f,.021f),new(.3f,.003f,.136f));
                Piece(pc,6,new(0,.109f,.144f),new(.337f,.223f,.012f),false,18);
                Piece(pc,7,new(0,.11f,.136f),new(.319f,.207f,.006f),false,18);
                Piece(pc,1,new(-.041f,.119f,.134f),new(.121f,.161f,.005f),false,18);
                for(int j=0;j<3;j++){
                    var mat=park100Sheets[site,j]=Group("Picnic "+j);
                    Piece(mat,j==0?3:j==1?5:7,new(0,.005f,0),new(2.58f,.009f,2.58f));
                    for(int side=-1;side<=1;side+=2){
                        Piece(mat,1,new(side*1.16f,.01f,0),new(.052f,.003f,2.57f));
                        Piece(mat,1,new(0,.011f,side*1.16f),new(2.57f,.003f,.052f));
                    }
                    Piece(mat,3,new(.87f,.16f,-.79f),new(.425f,.29f,.266f));
                    Piece(mat,1,new(.87f,.316f,-.79f),new(.444f,.044f,.281f));
                    Piece(mat,0,new(.87f,.343f,-.79f),new(.165f,.02f,.035f));
                    Piece(mat,2,new(.55f,.128f,-.75f),new(.153f,.23f,.13f));
                    Piece(mat,1,new(.55f,.23f,-.75f),new(.174f,.031f,.129f));
                    var snack=park100Items[site,7+3*j]=Group("Lunch");
                    Piece(snack,2,default,new(.139f,.085f,.123f),true);
                    Piece(snack,1,default,new(.141f,.022f,.129f),true);
                }
            }
            Finish();
        }

        readonly Vector4[] park100Clear=new Vector4[7];
        static readonly int park100ClearId=Shader.PropertyToID("_Park100Clear");
        static readonly int park100CountId=Shader.PropertyToID("_Park100Count");
        int park100Mask=-1;
        bool park100Dirty=true;

        void Park100Flatten(){
            var eye=new Vector2(Valley.CamPos.x,-Valley.CamPos.z);
            int index=-1;
            for(int i=0;i<park100.Length;i++)
                if((eye-Park100Center(i)).sqrMagnitude<165*165){index=i;break;}
            if(index==park100Mask&&!park100Dirty)return;
            park100Mask=index;park100Dirty=false;
            int count=0;
            if(index>=0)foreach(var s in park100[index].seats){
                if(s.role<3||s.role>=7&&(s.role-7)%3!=0)continue;
                Vector2 p;
                if(s.slot>=0){
                    var f=folks[s.slot];
                    p=f.map;
                    if(s.role>=7)p+=Direction(f.heading)*1.04f;
                }else if(s.role>=7&&park100Sheets[index,(s.role-7)/3].gameObject.activeSelf){
                    var pos=park100Sheets[index,(s.role-7)/3].position;
                    p=new Vector2(pos.x,-pos.z);
                }else continue;
                float r=s.role>=7?2.06f:s.role==4?1.36f:1.06f;
                park100Clear[count++]=new Vector4(p.x,p.y,r*r,0);
            }
            if(count>0)Shader.SetGlobalVectorArray(park100ClearId,park100Clear);
            Shader.SetGlobalInteger(park100CountId,count);
        }

        void Park100ArtDrop(){
            Shader.SetGlobalInteger(park100CountId,0);
            park100Dirty=true;
            if(park100Root)Destroy(park100Root.gameObject);
            if(park100Box)Destroy(park100Box);
            foreach(var mesh in park100Meshes)Destroy(mesh);
            park100Meshes.Clear();
            foreach(var ink in park100Fur)if(ink)Destroy(ink);
            if(park100Ink)Destroy(park100Ink);
            if(park100Palette)Destroy(park100Palette);
        }

        static void Park100Show(Transform prop,Vector3 p,Quaternion q){
            prop.SetPositionAndRotation(p,q);
            if(!prop.gameObject.activeSelf)prop.gameObject.SetActive(true);
        }

        void Park100Hide(Park100Seat s,bool drop){
            if(!park100Root)return;
            park100Dirty=true;
            int i=s.site,k=s.role;
            if(k==2)park100Dogs[i]?.view81.Show81(false);
            if(k>=7&&(k-7)%3==0&&!drop)park100Sheets[i,(k-7)/3].gameObject.SetActive(false);
            var prop=park100Items[i,k];
            if(!prop||!prop.gameObject.activeSelf)return;
            if(!drop){prop.gameObject.SetActive(false);return;}
            var pos=prop.position;
            pos.y=data.Height(new(pos.x,-pos.z))+(k==3?.082f:k==5?.015f:k==2||k>=7?.05f:.022f);
            prop.SetPositionAndRotation(pos,Quaternion.Euler(k==5?0:-90,prop.eulerAngles.y,0));
        }

        // Sample the actual terrain at each shoe. The bake is at the origin, on a flat floor.
        float Park100Floor(Vector3 p,bool bake)=>bake?0:data.Height(new(p.x,-p.z));

        float Park100Leg(BodySide limb,Vector3 basePoint,Quaternion face,float size,float settle,
            bool lie,bool fetch,bool bake){
            float forward=fetch?.095f:lie?.72f:limb.sign<0?.46f:.61f;
            float width=fetch?.21f:lie?.14f:.235f;
            var step=basePoint+face*new Vector3(width*limb.sign,0,forward)*size;
            float sole=limb.heelHeight*size;
            step.y=Park100Floor(step,bake)+sole;
            var foot=Quaternion.Slerp(limb.ankle.rotation,face*Quaternion.Euler(0,limb.sign*18,0)*limb.restFoot,settle);
            Reach(limb.thigh,limb.knee,limb.ankle,Vector3.Lerp(limb.ankle.position,step,settle),
                face*new Vector3(limb.sign*(lie?.16f:.49f),fetch?.35f:1,fetch?1:.15f));
            limb.ankle.rotation=foot;
            return Mathf.Abs(limb.ankle.position.y-step.y);
        }

        void Park100Bake(CastRig rig,int role){
            Park100Rest(rig,null,role,Vector3.zero,Quaternion.identity,1,1,0);
        }

        void Park100Rest(CastRig rig,Park100Seat seat,int k,Vector3 o,Quaternion q,float size,float mix,float time){
            bool lie=k==4,bake=seat==null;
            var u=Vector3.up;var r=q*Vector3.right;var f=q*Vector3.forward;
            float drift=Mathf.Sin(time*1.7f+k);
            float error=0;
            if(rig!=null){
                float hip=(lie?.128f:.142f)*size+(k>=7?.012f:0);
                rig.pelvis.position=Vector3.Lerp(rig.pelvis.position,o+u*hip,mix);
                var trunk=rig.head.position-rig.pelvis.position;
                var target=lie?u*.16f-f:u+f*(.14f+.04f*drift);
                var tilt=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(trunk,target),mix);
                rig.pelvis.rotation=tilt*rig.pelvis.rotation;
                rig.head.rotation=Quaternion.AngleAxis((lie?28:k<=6?16:4+drift*4)*mix,r)*rig.head.rotation;
                error=Mathf.Abs(rig.pelvis.position.y-o.y-hip);
                error=Mathf.Max(error,Park100Leg(rig.left,o,q,size,mix,lie,false,bake));
                error=Mathf.Max(error,Park100Leg(rig.right,o,q,size,mix,lie,false,bake));
            }
            Vector3 p=o;
            Quaternion turn=q;
            if(k==3){
                p=o+(u*.526f+f*.269f+r*.085f)*size;
                turn=q*Quaternion.Euler(-9,2,-16);
                if(rig!=null){
                    var neck=p+turn*new Vector3(-.415f,.0f,.03f);
                    Grip77(rig.left,neck,-r-u,f,turn*Vector3.right,.025f,mix);
                    p+=(Center77(rig.left,.025f)-neck)*mix;
                    var pick=p+turn*new Vector3(-.015f,.069f*Mathf.Sin(11*time),.089f);
                    Grip77(rig.right,pick,r-u,-r,u,.007f,mix);
                }
            }else if(k==4||k==6){
                turn=q*Quaternion.Euler(lie?-67:31,0,0);
                p=o+(u*(lie?.404f:.493f)+f*(lie?-.36f:.391f))*size;
                if(rig!=null){
                    for(int j=-1;j<=1;j+=2){
                        var hand=j<0?rig.left:rig.right;
                        var target=p+r*(j*.139f);
                        Grip77(hand,target,r*j*.5f-u,turn*Vector3.forward,turn*Vector3.up,.011f,mix);
                        if(!lie)continue;
                        // Pivot on the shoulder so the elbow rests on the lawn without stretching the arm.
                        var elbow=hand.lower.position;
                        var upper=hand.upper.position;
                        float h=Park100Floor(elbow,bake)+.046f*size;
                        var dir=elbow-upper;
                        float dy=h-upper.y;
                        var aim=Vector3.ProjectOnPlane(dir,u).normalized*Mathf.Sqrt(Mathf.Max(0,dir.sqrMagnitude-dy*dy))+u*dy;
                        var wrist=hand.wrist.position;var rotation=hand.wrist.rotation;
                        hand.upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(dir,aim),mix)*hand.upper.rotation;
                        hand.lower.rotation=Quaternion.FromToRotation(hand.wrist.position-hand.lower.position,wrist-hand.lower.position)*hand.lower.rotation;
                        hand.wrist.rotation=rotation;
                        error=Mathf.Max(error,Mathf.Abs(hand.lower.position.y-Park100Floor(hand.lower.position,bake)-.046f*size));
                    }
                    p=Vector3.Lerp(p,(Center77(rig.right,.011f)+Center77(rig.left,.011f))*.5f,mix);
                }
            }else if(k==5){
                p=o+(u*.385f+f*.356f)*size;
                if(rig!=null)for(int j=-1;j<=1;j+=2){
                    var hand=j<0?rig.left:rig.right;
                    var wrist=p+r*(j*.073f)+u*(.036f+.006f*Mathf.Sin(time*12+j))-f*.058f;
                    ArmTo(hand,Vector3.Lerp(hand.wrist.position,wrist,mix),r*j-u);
                }
            }else{
                bool eats=(k-7)%3==0;
                float bite=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,.96f,Mathf.Sin(time*1.4f+k)));
                p=o+size*(r*(.21f-.15f*bite)+u*(.432f+.267f*bite)+f*(.38f-.139f*bite));
                if(rig!=null){
                    var rest=o+size*(f*.217f+u*.329f);
                    ArmTo(rig.left,Vector3.Lerp(rig.left.wrist.position,rest-r*.23f*size,mix),-r-u);
                    if(eats){
                        Grip77(rig.right,p,r-u,f,u,.04f,mix);
                        p=Center77(rig.right,.04f);
                    }else ArmTo(rig.right,Vector3.Lerp(rig.right.wrist.position,rest+size*(r*.22f+f*.12f+u*(.11f+.088f*drift)),mix),r-u);
                }
            }
            if(bake)return;
            if(rig!=null&&mix>=.999f){seat.groundError=error;seat.grounded100=true;}
            int site=seat.site;
            var prop=park100Items[site,k];
            if(!prop)return;
            if(k>=7){
                var sheet=park100Sheets[site,(k-7)/3];
                var center=o+f*1.04f;
                center.y=Park100Floor(center,false);
                // Fold toward the person packing, rather than leaving the bag in midair.
                float fold=Mathf.SmoothStep(0,1,mix);
                Park100Show(sheet,center-f*(1.04f*(1-fold)),data.Orientation(new(center.x,-center.z),q.eulerAngles.y*Mathf.Deg2Rad));
                sheet.localScale=new Vector3(Mathf.Lerp(.19f,1,fold),1,Mathf.Max(.04f,fold));
            }
            if(mix<1&&rig!=null){
                var palm=Center77(k==3?rig.left:rig.right,.025f);
                p=Vector3.Lerp(palm,p,Mathf.SmoothStep(0,1,mix));
            }
            Park100Show(prop,p,turn);
            prop.localScale=Vector3.one*Mathf.Clamp01(mix*3);
        }

        void Park100Crouch(CastRig rig,Vector3 o,Quaternion q,float size,float depth){
            if(depth<=0)return;
            rig.pelvis.position=Vector3.Lerp(rig.pelvis.position,o+q*new Vector3(0,.476f,-.13f)*size,depth);
            rig.pelvis.rotation=Quaternion.AngleAxis(depth*67,q*Vector3.right)*rig.pelvis.rotation;
            rig.head.rotation=Quaternion.AngleAxis(-depth*28,q*Vector3.right)*rig.head.rotation;
            Park100Leg(rig.left,o,q,size,depth,false,true,false);
            Park100Leg(rig.right,o,q,size,depth,false,true,false);
        }

        void Park100Pose(Folk f,CastRig rig,Park100Seat s){
            if(!park100Root)return;
            if(rig==null&&s.role==2&&Valley.CamDistance2(data.World(f.map))>32*32&&
               park100Items[s.site,2].gameObject.activeSelf&&(Valley.Frame&1)!=0)return;
            if(s.role>=3){
                bool still=rig==null&&s.blend>=1;
                if(still&&s.settled)return;
                s.settled=still;
            }
            if(s.role>=3&&s.blend<=0){Park100Hide(s,false);return;}
            var o=data.World(f.map);
            var q=Quaternion.Euler(0,f.heading*Mathf.Rad2Deg,0);
            if(s.role>=3){
                Park100Rest(rig,s,s.role,o,q,f.scale,s.blend,s.time);
                return;
            }
            if(s.role==2){
                Park100Fetch(f,rig,s,o,q);
                return;
            }
            var r=q*Vector3.right;var ahead=q*Vector3.forward;
            if(rig==null)return;
            s.hand=Park100Hold(f,s);
            Park100Crouch(rig,o,q,f.scale,s.bend);
            rig.spine.rotation=Quaternion.AngleAxis((1-s.swing)*-15,Vector3.up)*rig.spine.rotation;
            // Hold the near rim. Report its measured center, including any reach limit.
            var rim=ahead*.109f;
            Grip77(rig.right,s.hand-rim,r-Vector3.up,ahead,r,.014f);
            s.hand=Center77(rig.right,.014f)+rim;
            var other=rig.left;
            ArmTo(other,other.upper.position+q*new Vector3(-.09f-.2f*s.swing,-.32f,.205f)*f.scale,-r-Vector3.up);
        }

        void Park100Fetch(Folk f,CastRig rig,Park100Seat s,Vector3 o,Quaternion q){
            float t=Mathf.Repeat(s.time,6.8f);
            float outbound=Mathf.Clamp01((t-.75f)/1.35f);
            float inbound=Mathf.Clamp01((t-2.68f)/1.48f);
            float turn=Mathf.SmoothStep(0,1,(t-2.27f)/.41f)-Mathf.SmoothStep(0,1,(t-5.46f)/.8f);
            float take=Mathf.SmoothStep(0,1,(t-4.1f)/.54f);
            float bend=take-Mathf.SmoothStep(0,1,(t-4.94f)/.61f);
            float toss=Mathf.SmoothStep(0,1,(t-.38f)/.37f)-Mathf.SmoothStep(0,1,(t-.82f)/.46f);
            var forward=Direction(f.heading);
            var side=new Vector2(-forward.y,forward.x);
            var d=park100Dogs[s.site];
            if(d==null)return;
            d.map81=f.map+forward*(1.09f+3.95f*(outbound-inbound))+side*.23f;
            d.yaw81=f.heading+Mathf.PI*turn;
            d.speed81=outbound>0&&outbound<1||inbound>0&&inbound<1?2.8f:0;
            d.time81=s.time;
            d.phase81=(outbound+inbound)*3.95f/1.24f;
            d.mode81=DogMode81.Run;
            DrawDog81(d,Time.deltaTime,default);
            var v=d.view81;
            var head=v.head81;
            var jaw=v.jaw81;
            float dip=Mathf.SmoothStep(0,1,(t-1.89f)/.27f)-Mathf.SmoothStep(0,1,(t-2.18f)/.27f);
            if(dip>0){
                // Bow through the front legs so the muzzle can reach the ball.
                var ground=DogFloor81(v,d.map81);
                var facing=Quaternion.Euler(0,d.yaw81*Mathf.Rad2Deg,0);
                var body=v.coat81.rotation*Quaternion.Euler(30*dip,0,0);
                var center=Vector3.Lerp(v.coat81.TransformPoint(0,.52f,0),ground+Vector3.up*.264f,dip);
                v.coat81.SetPositionAndRotation(center-body*Vector3.up*.52f,body);
                v.tail81.position=center+body*new Vector3(0,-.01f,-.355f);
                for(int i=0;i<4;i++)Leg81(v,i,d.map81,ground,center,body,facing,d.phase81,false,false,false,false,false,false);
                var p=center+body*new Vector3(0,.16f,.35f);
                head.SetPositionAndRotation(p,Quaternion.Slerp(head.rotation,facing*Quaternion.Euler(55,0,0),dip));
                jaw.SetPositionAndRotation(head.TransformPoint(0,.025f,.09f),head.rotation*Quaternion.Euler(20,0,0));
            }
            if(t>=2.16f&&t<=4.94f)jaw.rotation=head.rotation*Quaternion.Euler(22,0,0);
            var mouth=head.TransformPoint(0,-.009f,.211f);
            var launch=o+q*new Vector3(.23f,1.49f,.488f)*f.scale;
            var hand=Vector3.Lerp(o+q*new Vector3(.38f,1.02f,-.089f)*f.scale,launch,toss);
            hand=Vector3.Lerp(hand,mouth,bend);
            if(rig!=null){
                Park100Crouch(rig,o,q,f.scale,bend*.54f);
                Grip77(rig.right,hand,q*Vector3.right-Vector3.up,q*Vector3.forward,Vector3.up,.04f);
                hand=Center77(rig.right,.04f);
            }
            Vector3 pos=hand;
            if(t>=.75f&&t<2.16f){
                float age=Mathf.Clamp01((t-.75f)/1.07f);
                pos=Vector3.Lerp(launch,data.World(f.map+forward*5.59f+side*.23f,.048f),age);
                pos.y+=5.616f*age*(1-age);
                pos=Vector3.Lerp(pos,mouth,Mathf.SmoothStep(0,1,(t-2.05f)/.11f));
            }else if(t>=2.16f&&t<4.94f)pos=Vector3.Lerp(mouth,hand,take);
            Park100Show(park100Items[s.site,2],pos,Quaternion.identity);
        }
    }
}
