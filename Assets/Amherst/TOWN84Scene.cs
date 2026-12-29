using UnityEngine;
using System.Collections.Generic;

namespace Amherst
{
    public sealed partial class Events16Host
    {
        internal int LeaderTown84=>coop29Mirror;
        internal static Texture2D PaperTown84(bool sign=false){
            const int w=256,h=144;
            var ink=new Color32(49,48,54,255);var red=new Color32(148,47,34,255);
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float ring=Mathf.Abs(new Vector2(x-215,y-27).magnitude-35);
                int t=236-(int)(Valley.Hash01(y*w+x,91)*11)-(ring<3?46:0)-(x%85<2?28:0);
                pixels[y*w+x]=new Color32((byte)t,(byte)(t-12),(byte)(t-39),255);
                if(x>14&&x<240&&y==92)pixels[y*w+x]=ink;
                if(x>=151&&x<=226&&y>=37&&y<=68&&(x<=153||x>=224||y<40||y>65))pixels[y*w+x]=red;
                if(x>22&&x<124&&Mathf.Abs(y-42-8*Mathf.Sin(x*.13f)-5*Mathf.Sin(x*.42f))<1.5f)pixels[y*w+x]=ink;
            }
            void Write(string text,int x,int y,int size,Color32 color){
                foreach(char c in text){Events20BlitGlyph(pixels,w,h,c,x,y,size,color);x+=6*size;}
            }
            Write("SPECIAL ORDER",12,103,3,ink);Write("PAID",165,46,2,red);Write("GUN COUNTER",18,70,2,ink);
            if(sign){
                System.Array.Fill(pixels,new Color32(236,226,199,255));
                Write("BACK IN",46,85,4,ink);Write("5",108,14,8,red);
            }
            var paper=new Texture2D(w,h,TextureFormat.RGBA32,true);
            paper.SetPixels32(pixels);paper.Apply(true,true);return paper;
        }
    }

    sealed partial class Rooms19Host
    {
        internal Rooms19Live RoomTown84=>inside?.room.name==Store30.Room?inside:null;
    }

    public sealed partial class Homecoming
    {
        CastRig styledTown84;
        internal int BodyTown84(int role)=>folk9Prefabs.Length+Mathf.Clamp(role-20,0,3);
        internal byte LikenessTown84=>(byte)(20+traveler);
        Transform coatTown84,cartTown84;

        // The jacket shares Walter's shoulder, sleeve and head weights.
        internal int CyclistTown84(){
            for(int i=0;i<folk9Prefabs.Length;i++)if(folk9Prefabs[i]&&folk9Prefabs[i].name=="Walter")return i;
            return Events16Body(475,false);
        }
        void UndressTown84(){
            if(coatTown84)Destroy(coatTown84.gameObject);
            if(fitted89)Destroy(fitted89);
            if(styledTown84!=null&&styledTown84.body)Mugger20Hair(styledTown84,true);
            coatTown84=null;
        }
        Mesh fitted89;
        // The coat was exported with its own scale and bone axes. Both skeletons rest in the same pose,
        // so pelvis, head and left hand tell how to lay one over the other.
        static Mesh Fitted89(Mesh coat,Transform[] bones,SkinnedMeshRenderer skin){
            var mesh=Instantiate(coat);
            var bind=mesh.bindposes;var body=skin.sharedMesh.bindposes;var frame=skin.bones;
            Vector3 Rest(Matrix4x4[] binds,Transform[] of,string name){
                for(int i=0;i<of.Length;i++)if(of[i]&&of[i].name==name)return binds[i].inverse.GetColumn(3);
                return default;
            }
            Matrix4x4 Frame(Matrix4x4[] binds,Transform[] of){
                var hip=Rest(binds,of,"pelvis");var up=Rest(binds,of,"head")-hip;var side=Rest(binds,of,"hand_l")-hip;
                return Matrix4x4.TRS(hip,Quaternion.LookRotation(up,side),Vector3.one*up.magnitude);
            }
            var lay=Frame(body,frame)*Frame(bind,bones).inverse;
            for(int i=0;i<bind.Length;i++){
                int k=System.Array.IndexOf(frame,bones[i]);
                bind[i]=k<0?bones[i].worldToLocalMatrix*skin.transform.localToWorldMatrix*lay:body[k]*lay;
            }
            mesh.bindposes=bind;
#if AMHERST_TESTS
            var size=lay.lossyScale;
            Debug.Log($"PROBE NOTE town84 coat scale={size.x:F4} coat={coat.bounds.size:F3} body={skin.sharedMesh.bounds.size:F3} bones={bones.Length}");
#endif
            return mesh;
        }
        void DressTown84(CastRig rig){
            if(styledTown84==rig)return;
            UndressTown84();
            styledTown84=rig;
            var model=Resources.Load<GameObject>("Props32Town/Rider88");
            var source=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var bones=source.bones;
            var names=new Dictionary<string,Transform>();
            foreach(var t in rig.person.animator.GetComponentsInChildren<Transform>(true))names.TryAdd(t.name,t);
            for(int i=0;i<bones.Length;i++)bones[i]=names[bones[i].name];
            var skin=rig.person.skin;
            coatTown84=new GameObject("Field coat").transform;
            coatTown84.SetParent(skin.transform.parent,false);
            coatTown84.SetLocalPositionAndRotation(skin.transform.localPosition,skin.transform.localRotation);
            coatTown84.localScale=skin.transform.localScale;
            var outfit=coatTown84.gameObject.AddComponent<SkinnedMeshRenderer>();
            outfit.sharedMesh=fitted89=Fitted89(source.sharedMesh,bones,skin);
            outfit.bones=bones;
            outfit.rootBone=skin.rootBone;
            outfit.localBounds=skin.localBounds;
            var cloth=PaintTown84(Color.white);
            cloth.SetTexture("_BaseMap",Resources.Load<Texture2D>("Props32Town/Rider88Cloth"));
            cloth.SetFloat("_Smoothness",.09f);
            cloth.SetFloat("_Cull",0);
            outfit.sharedMaterial=cloth;
            Mugger20Hair(rig,false);
        }
        float readStart88=-1;
        Rect receipt88;

        // Keep the paper in the gap between the objective, phone and subtitle.
        void ReadSlip88(){
            var host=Events16Host.Live;
            if(host==null||!host.Who84(0,out int kind,out _,out byte act)||kind!=25||act!=14){
                readStart88=-1;receipt88=default;return;
            }
            if(readStart88<0)readStart88=Time.time;
            float age=Time.time-readStart88;
            float t=Mathf.SmoothStep(0,1,Mathf.Min(age,4-age)/.28f);
            receipt88=new Rect(W*.5f-176,H*.34f-99+26*(1-t),352,198);
            Slip88(i4Layer,receipt88,t);
        }

        static void Slip88(ScreenLayer layer,Rect r,float alpha){
            float x=r.x,y=r.y,u=r.width/200;
            var ink=new Color(.16f,.16f,.19f,alpha);
            var stamp=new Color(.62f,.15f,.1f,alpha);
            layer.Block(x+2*u,y+4*u,r.width,r.height,2,new Color(0,0,0,.35f*alpha));
            layer.Block(x,y,r.width,r.height,2,new Color(.96f,.91f,.79f,alpha));
            layer.Word("SPECIAL ORDER",x+12*u,y+7*u,176*u,27*u,21*u,ink,"heavy");
            layer.Block(x+12*u,y+36*u,176*u,u,0,ink);
            layer.Word("GUN COUNTER",x+12*u,y+40*u,176*u,19*u,13*u,ink,"heavy");
            layer.Word("Special order rifle",x+12*u,y+62*u,107*u,18*u,11*u,ink);
            layer.Word("30 rounds",x+12*u,y+80*u,105*u,17*u,11*u,ink);
            layer.Block(x+123*u,y+64*u,64*u,31*u,2,stamp,null,2*u);
            layer.Word("PAID",x+123*u,y+64*u,64*u,31*u,18*u,stamp,"heavy",TextAnchor.MiddleCenter);
        }

        Transform caseTown84,lidTown84,signTown84;
        Transform setTown84,slipTown84,ballTown84;
        Bike29Model cycleTown84;
        readonly Transform[] cupsTown84=new Transform[3],coinsTown84=new Transform[12];
        readonly List<Material> paintsTown84=new();
        Texture2D paperTown84;
        Vector3 lastTown84;
        float rollTown84;
        Material PaintTown84(Color c){
            var paint=Street13Paint(c,.38f);paintsTown84.Add(paint);return paint;
        }
        static Transform PieceTown84(Transform parent,Material mat,Vector3 at,Vector3 size,PrimitiveType type=PrimitiveType.Cube){
            var go=GameObject.CreatePrimitive(type);
            var collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            var t=go.transform;t.SetParent(parent,false);t.localPosition=at;t.localScale=size;
            return t;
        }
        void SetTown84(int kind){
            if(setTown84)return;
            setTown84=new GameObject("Street encounter").transform;
            var dark=PaintTown84(new Color(.16f,.13f,.1f));
            var red=PaintTown84(new Color(.87f,.11f,.034f));
            if(kind==25){
                if(Bike29Prefab){
                    cycleTown84=new Bike29Model(Bike29Prefab,setTown84);
                    var bike=cycleTown84.Bike29Root;
                    var wax=PaintTown84(new Color(.29f,.28f,.18f));
                    var crate=PaintTown84(new Color(.12f,.25f,.24f));
                    PieceTown84(bike,dark,new(0,.827f,-.62f),new(.43f,.025f,.38f));
                    for(int s=-1;s<=1;s+=2){
                        PieceTown84(bike,wax,new(.19f*s,.62f,-.62f),new(.19f,.33f,.36f));
                        PieceTown84(bike,dark,new(.19f*s,.785f,-.62f),new(.2f,.05f,.38f));
                        for(int z=-1;z<=1;z+=2){
                            PieceTown84(bike,dark,new(.289f*s,.65f,-.62f+.105f*z),new(.014f,.31f,.026f));
                            PieceTown84(bike,crate,new(.202f*s,.942f,-.62f+.179f*z),new(.028f,.227f,.029f));
                        }
                        for(int i=0;i<4;i++){
                            float y=.86f+.058f*i;
                            PieceTown84(bike,crate,new(.2f*s,y,-.62f),new(.022f,.036f,.37f));
                            PieceTown84(bike,crate,new(0,y,-.62f+.18f*s),new(.4f,.036f,.022f));
                        }
                    }
                    PieceTown84(bike,dark,new(.14f,1.25f,-.76f),new(.013f,1.37f,.013f));
                    PieceTown84(bike,red,new(.14f,1.85f,-.9f),new(.009f,.18f,.29f));
                }
                var paper=PaintTown84(Color.white);
                paperTown84=Events16Host.PaperTown84();paper.SetTexture("_BaseMap",paperTown84);
                slipTown84=PieceTown84(setTown84,paper,default,new(.22f,.124f,1),PrimitiveType.Quad);slipTown84.gameObject.SetActive(false);
            }else if(kind==28){
                var stone=PaintTown84(new Color(.44f,.42f,.39f));
                var tin=PaintTown84(new Color(.23f,.45f,.51f));
                PieceTown84(setTown84,stone,new(0,.38f,.58f),new(.34f,.38f,.34f),PrimitiveType.Cylinder);
                PieceTown84(setTown84,stone,new(0,.82f,.58f),new(1.22f,.12f,.67f));
                for(int i=0;i<3;i++)cupsTown84[i]=PieceTown84(setTown84,tin,default,new(.13f,.085f,.13f),PrimitiveType.Cylinder);
                ballTown84=PieceTown84(setTown84,red,new(0,.92f,.62f),Vector3.one*.078f,PrimitiveType.Sphere);
            }else if(kind==27){
                var brass=PaintTown84(new Color(.9f,.63f,.14f));
                for(int i=0;i<coinsTown84.Length;i++)coinsTown84[i]=PieceTown84(setTown84,brass,default,new(.068f,.006f,.068f),PrimitiveType.Cylinder);
                cartTown84=new GameObject("Parking cart").transform;
                PieceTown84(cartTown84,dark,new(0,.45f,0),new(.47f,.49f,.4f));
                PieceTown84(cartTown84,brass,new(0,.71f,0),new(.49f,.04f,.42f));
                for(int i=-1;i<=1;i+=2){
                    PieceTown84(cartTown84,dark,new(.25f*i,.14f,0),new(.25f,.03f,.25f),PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
                    PieceTown84(cartTown84,dark,new(.19f*i,.76f,-.2f),new(.025f,.46f,.025f));
                }
                PieceTown84(cartTown84,dark,new(0,.99f,-.2f),new(.46f,.029f,.029f));
                setTown84.gameObject.SetActive(false);
            }
        }
        internal void CounterTown84(Rooms19Live room,int step){
            if(room==null)return;
            if(!setTown84){
                SetTown84(26);MakeTown84();
                var shell=PaintTown84(new Color(.06f,.08f,.07f));
                var lining=PaintTown84(new Color(.31f,.28f,.21f));
                var paper=PaintTown84(Color.white);
                paperTown84=Events16Host.PaperTown84(true);paper.SetTexture("_BaseMap",paperTown84);
                signTown84=PieceTown84(setTown84,paper,default,new(.46f,.26f,.01f));
                signTown84.SetPositionAndRotation(room.World(0,.3f,1.5f),room.root.rotation);
                caseTown84=new GameObject("Rifle case").transform;caseTown84.SetParent(setTown84,false);
                PieceTown84(caseTown84,shell,default,new(1.22f,.09f,.48f));
                PieceTown84(caseTown84,lining,new(0,.049f,0),new(1.18f,.012f,.44f));
                lidTown84=new GameObject("Hinge").transform;lidTown84.SetParent(caseTown84,false);
                lidTown84.localPosition=new(0,.05f,.24f);
                PieceTown84(lidTown84,shell,new(0,.045f,-.24f),new(1.22f,.09f,.48f));
                foreach(var part in ProfileTown84()){
                    var gun=new GameObject("Special").transform;gun.SetParent(caseTown84,false);
                    gun.localPosition=new(-.15f,.087f,.025f);
                    gun.localRotation=Quaternion.LookRotation(Vector3.right,Vector3.forward);
                    gun.gameObject.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                    gun.gameObject.AddComponent<MeshRenderer>().sharedMaterial=part.mesh==woodTown84?walnutTown84:guns27Steel;
                }
            }
            signTown84.gameObject.SetActive(step>=5);
            caseTown84.gameObject.SetActive(step>=10);
            float u=Mathf.SmoothStep(0,1,(step-10)/5f);
            float x=0;
            foreach(var action in room.room.actions)if(action.service=="guns"){x=action.x;break;}
            caseTown84.SetPositionAndRotation(room.World(x,Mathf.Lerp(16.3f,15.25f,u),Mathf.Lerp(1.34f,1.14f,u)),room.root.rotation);
            lidTown84.localRotation=Quaternion.Euler(105*Mathf.SmoothStep(0,1,(step-16)/4f),0,0);
            foreach(var guest in room.guests){
                if(!guest.spot.staff||guest.spot.y<14||guest.rig is not CastRig rig)continue;
                if(step<9)Life21Gesture(rig,rig.right,Life21Pose.Look,1,0);
                else if(step<16){
                    ArmTo(rig.right,caseTown84.TransformPoint(.33f,0,0),rig.body.right-Vector3.up);
                    ArmTo(rig.left,caseTown84.TransformPoint(-.33f,0,0),-rig.body.right-Vector3.up);
                }else if(step<=20)ArmTo(rig.right,lidTown84.TransformPoint(.32f,0,-.45f),rig.body.right-Vector3.up);
            }
        }
        internal void ClearTown84(){
            if(coatTown84)UndressTown84();
            if(cartTown84)Destroy(cartTown84.gameObject);
            if(setTown84)Destroy(setTown84.gameObject);
            foreach(var m in paintsTown84)Destroy(m);
            paintsTown84.Clear();if(paperTown84)Destroy(paperTown84);
            styledTown84=null;setTown84=null;cycleTown84=null;rollTown84=0;
        }
        partial void PoseTown84(CastRig rig,int kind,int folk,byte role,byte act,float dt){
            if(kind==27&&folk==1&&cartTown84){
                var t=rig.body.parent;
                cartTown84.SetPositionAndRotation(t.position+t.forward*.68f,t.rotation);
                ArmTo(rig.left,cartTown84.TransformPoint(-.19f,1,-.2f),-t.right-Vector3.up);
                ArmTo(rig.right,cartTown84.TransformPoint(.19f,1,-.2f),t.right-Vector3.up);
            }
            if(folk!=0)return;
            if(kind==29){
                if(styledTown84!=rig){
                    styledTown84=rig;
                    if(act==1){
                        int leader=Events16Host.Live.LeaderTown84;
                        int look;
                        if(leader<0)Shops15Host.Coop29ReadStyle((role-20)%4,out look,out _,out _);
                        else Coop29LookOf(leader,out look);
                        Shops15Host.Coop29Wear(rig.body,look&63,look>>6&63,look>>12&63,look>>18&63,look>>24);
                    }else rig.person.Wear(0);
                }
                return;
            }
            SetTown84(kind);
            var root=rig.body.parent;
            if(kind==25){
                DressTown84(rig);
                if(act==1&&cycleTown84!=null){
                    var bike=cycleTown84.Bike29Root;
                    bike.SetPositionAndRotation(root.position,root.rotation);
                    rollTown84+=Mathf.Min(.4f,(root.position-lastTown84).magnitude)*166;
                    lastTown84=root.position;
                    cycleTown84.Bike29Pose(0,rollTown84,rollTown84,rollTown84*.42f,false);
                    cycleTown84.Bike29Seat(rig,false,.25f);
                }
                if(act is 2 or 3 or 14 or 15){
                    Life21Gesture(rig,rig.right,Life21Pose.Shove,1,0);
                    slipTown84.gameObject.SetActive(act!=14);
                    var hand=rig.right;
                    bool mine=Events16Host.Live.LeaderTown84<0;
                    if(act>=14&&mine&&activePerson!=null)hand=activePerson.right;
                    var turn=Valley.Cam.transform.rotation;
                    if(hand==rig.right)Grip77(hand,hand.wrist.position+root.forward*.065f,root.right-Vector3.up,turn*Vector3.up,turn*Vector3.right,.009f);
                    var grip=Center77(hand,.01f);
                    slipTown84.SetPositionAndRotation(grip+turn*Vector3.right*.09f,turn);
                }
            }else if(kind==27&&act==4)Street13Arm(rig,1,Mathf.Repeat(Valley.Time,1));
            else if(kind==28){
                setTown84.SetPositionAndRotation(root.position,root.rotation);
                // The two moving cups pass on opposite sides of the third one.
                int slot=Mathf.Clamp(act-6,0,5);
                float u=act>=6&&act<=11?Mathf.SmoothStep(0,1,((role&127)-32)/80f):0;
                int side=role>=128?-1:1;
                int a=slot==1||slot==2||slot==4?1:0,b=slot==0||slot==3?1:2;
                for(int i=0;i<3;i++){
                    float lane=i==a?u:i==b?-u:0;
                    var pos=new Vector3(side*(i-1+lane*(b-a))*.25f,.965f,.56f+Mathf.Sin(lane*Mathf.PI)*.17f);
                    if(i==1&&act==5||i==0&&act==12)pos.y+=.17f;
                    cupsTown84[i].localPosition=pos;
                }
                ballTown84.gameObject.SetActive(act==5||act==12);
                ballTown84.localPosition=act==12?new(-.19f,1.09f,.44f):new(0,.92f,.56f);
                if(act>=5&&act<=13){
                    var near=cupsTown84[side>0?b:a].position+Vector3.up*.085f;
                    var far=cupsTown84[side>0?a:b].position+Vector3.up*.085f;
                    ArmTo(rig.right,act==5?cupsTown84[1].position+Vector3.up*.09f:near,root.right-Vector3.up);
                    ArmTo(rig.left,act==12?ballTown84.position:far,-root.right-Vector3.up);
                }
            }
        }
        internal void DrawTown84(int kind,int phase,byte role,Vector2 home,Vector2 goal){
            if(!setTown84)return;
            if(kind==25&&phase>=2&&cycleTown84!=null){
                var bike=cycleTown84.Bike29Root;
                bike.SetPositionAndRotation(data.World(home,town.WalkLift(home)+.2f)+Vector3.right*.74f,Quaternion.Euler(0,90,82));
            }
            if(kind==27&&phase==2){
                setTown84.gameObject.SetActive(true);
                setTown84.position=data.World(goal,town.WalkLift(goal));
                float burstTown84=Mathf.Max(0,role-32)/30f;
                for(int i=0;i<coinsTown84.Length;i++){
                    float t=Mathf.Min(1.3f,burstTown84),v=2.5f+.21f*i;
                    coinsTown84[i].localPosition=new Vector3(Mathf.Cos(i*4)*t*v*.54f,Mathf.Max(.014f,1+t*(v-4.9f*t)),Mathf.Sin(i*4)*t*v*.54f);
                }
            }
        }
    }
}
