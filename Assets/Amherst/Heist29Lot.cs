using System.Collections.Generic;
using UnityEngine;
using A13=Amherst.Activities;
using P=Amherst.Heist29Page;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int heist29Job=-1;
        GameObject heist29Lot,heist29Spare,heist29Gate,heist29Load;
        Mesh heist29Lines,heist29Board,heist29Boom,heist29Meter,heist29Refund,heist29Speech;
        readonly Mesh[] heist29Prop=new Mesh[4];
        readonly Material[] heist29Finish=new Material[4];
        Material heist29Ink,heist29Paint;
        AudioSource heist29Sound,heist29Rain;
        AudioClip heist29Chime,heist29Ping,heist29Coin,heist29Heave,heist29Shower;
        bool heist29Broken,heist29Knocked,heist29Talking,heist29Muted;
        float heist29Lift,heist29Fall,heist29Rock,heist29Pour,heist29Loss=-1,heist29Clink,heist29Hush=-1;
        int heist29Caught,heist29Calls,heist29Coins;
        A13.Step heist29Last;
        Missions13Body heist29ArmBody,heist29BoxBody;
        bool Heist29MarkII=>heist29Job>=0&&missions13.Times[heist29Job]>0;
        bool Heist29Available=>!Heist29MarkII||missions13.Open[heist29Job];

        static Material Heist29Material(string path){
            var m=Valley.NewMaterial("Lit");
            m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Heist29/"+path));
            m.SetColor("_BaseColor",Color.white);
            m.SetFloat("_Smoothness",.27f);
            return m;
        }
        static Mesh Heist29Mesh(string name)=>Resources.Load<GameObject>("Heist29/"+name).GetComponentInChildren<MeshFilter>().sharedMesh;
        AudioSource Heist29Source(){
            var t=new GameObject("Change").transform;t.SetParent(missions13Root,false);
            var s=t.gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;s.spatialBlend=1;s.minDistance=5;s.maxDistance=42;s.dopplerLevel=0;
            s.rolloffMode=AudioRolloffMode.Linear;s.mute=mute;
            return s;
        }
        void Heist29LotStart(){
            if(Valley.Headless)return;
            try{
                foreach(var activity in missions13Book.Activities)if(activity.Id=="change_job")heist29Job=activity.Index;
                heist29Ink=Heist29Material("Enamel");heist29Paint=Heist29Material("Bays");
                heist29Meter=Heist29Mesh("Meter");heist29Refund=Heist29Mesh("Refund");
                heist29Speech=Heist29Mesh("Speech");heist29Boom=Heist29Mesh("Boom");
                string[] names={"Bollard","AFrame","LawnChair","Crate"};
                for(int i=0;i<4;i++){
                    string path="Props29/"+names[i]+"/"+names[i];
                    foreach(var part in Resources.Load<GameObject>(path).GetComponentsInChildren<MeshFilter>())
                        if(part.name.EndsWith("_LOD0"))heist29Prop[i]=part.sharedMesh;
                    heist29Finish[i]=i==0||i==3?heist29Ink:Resources.Load<Material>(path);
                }
                heist29Sound=Heist29Source();heist29Rain=Heist29Source();heist29Muted=mute;
                heist29Chime=Resources.Load<AudioClip>("Heist29/Chime");
                heist29Ping=Resources.Load<AudioClip>("Heist29/Ping");
                heist29Coin=Resources.Load<AudioClip>("Heist29/Coin");
                heist29Heave=Resources.Load<AudioClip>("Heist29/Heave");
                heist29Shower=Resources.Load<AudioClip>("Heist29/Rain");
                heist29Board=Heist29Markings(true);heist29Lines=Heist29Markings(false);
            }catch(System.Exception e){Debug.LogException(e);Heist29Fault(e);}
        }
        void Heist29LotDispose(){
            Destroy(heist29Lot);Destroy(heist29Load);
            Destroy(heist29Lines);Destroy(heist29Board);Destroy(heist29Ink);Destroy(heist29Paint);
        }
        static GameObject Heist29Part(Transform parent,Mesh mesh,Material ink){
            var go=new GameObject(mesh.name);
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=ink;
            return go;
        }
        // One batch of short strips and stencils. Coordinates run east and south, so U cross V points up.
        Mesh Heist29Markings(bool board){
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float l,float bottom,float r,float top){
                int k=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                uv.Add(new Vector2(l,bottom));uv.Add(new Vector2(r,bottom));uv.Add(new Vector2(r,top));uv.Add(new Vector2(l,top));
                t.Add(k);t.Add(k+1);t.Add(k+2);t.Add(k);t.Add(k+2);t.Add(k+3);
            }
            Vector3 Point(float a,float b)=>data.World(P.At(a,b),.027f);
            void Stripe(float a,float b,bool across){
                float x=across?1:.085f,y=across?.085f:1;
                Quad(Point(a,b),Point(a+x,b),Point(a+x,b+y),Point(a,b+y),.5f,.025f,.5f,.025f);
            }
            if(board){
                for(int s=-1;s<=1;s+=2)
                    Quad(new Vector3(-.23f*s,.191f,.251f*s),new Vector3(.23f*s,.191f,.251f*s),
                         new Vector3(.23f*s,.931f,.052f*s),new Vector3(-.23f*s,.931f,.052f*s),.498f,.202f,.002f,.998f);
            }else{
                for(int row=0;row<4;row++){
                    int b=row*5+(row<2?-13:-7);
                    for(int col=0;col<=6;col++){
                        float a=3+2.5f*col;
                        for(int z=0;z<5;z++)Stripe(a-.0425f,b+z,false);
                        if(col==6)continue;
                        int n=row*6+col;
                        float x=(n%4)*.25f,y=1-(n/4)*.15625f;
                        float mid=b+(row%2==0?1:4),side=row%2==0?1:-1;
                        a+=1.25f;
                        Quad(Point(a-side*.49f,mid-side*.33f),Point(a+side*.49f,mid-side*.33f),
                             Point(a+side*.49f,mid+side*.33f),Point(a-side*.49f,mid+side*.33f),x+.005f,y-.005f,x+.245f,y-.151f);
                    }
                    if(row%2==0)for(int j=0;j<15;j++)Stripe(3+j,b+4.96f,true);
                }
            }
            var mesh=new Mesh{vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices,name=board?"Blaine":"Bays"};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
        GameObject Heist29Cabinet(Transform parent){
            var box=Heist29Part(parent,heist29Meter,heist29Ink);
            Heist29Part(box.transform,heist29Refund,heist29Ink).SetActive(!Heist29MarkII);
            Heist29Part(box.transform,heist29Speech,heist29Ink).SetActive(false);
            return box;
        }
        void Heist29Display(Transform box,bool speaks){
            var button=box.GetChild(0).gameObject;
            if(button.activeSelf==Heist29MarkII)button.SetActive(!Heist29MarkII);
            var screen=box.GetChild(1).gameObject;
            if(screen.activeSelf!=speaks)screen.SetActive(speaks);
        }
        void Heist29BuildLot(){
            heist29Lot=new GameObject("Blaine Boutique Parking");
            var root=heist29Lot.transform;root.SetParent(missions13Root,false);
            Heist29Part(root,heist29Lines,heist29Paint).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            for(int i=0;i<4;i++){
                var prop=Heist29Part(root,heist29Prop[i],heist29Finish[i]);
                float yaw=WorldData.Heading(i==1?P.V:-P.V)*Mathf.Rad2Deg;
                prop.transform.SetPositionAndRotation(data.World(P.Props[i]),Quaternion.Euler(0,yaw,0));
                if(i==1)Heist29Part(prop.transform,heist29Board,heist29Ink);
                // Stand the crate at side-table height, above Solid8's .4 m step-over threshold.
                if(i==3)prop.transform.localScale=new Vector3(1.4f,2.2f,1.4f);
                if(i==0||i==3){
                    var block=new MaterialPropertyBlock();
                    block.SetVector("_BaseMap_ST",new Vector4(0,0,.75f,i==0?.68f:.86f));
                    prop.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                }
            }
            heist29Spare=Heist29Cabinet(root);
            heist29Spare.transform.SetPositionAndRotation(data.World(P.Machine),Quaternion.Euler(0,WorldData.Heading(P.U)*Mathf.Rad2Deg,0));
            heist29Gate=Heist29Part(root,heist29Boom,heist29Ink);
            Heist29PoseArm(heist29Gate.transform,0,0);
        }
        void Heist29Vicinity(float distance,bool job){
            if(!heist29Lot&&distance<300*300)Heist29BuildLot();
            if(!heist29Lot)return;
            if(distance>350*350){Destroy(heist29Lot);heist29Lot=null;return;}
            bool spare=!job&&Heist29Available;
            if(heist29Spare.activeSelf!=spare)heist29Spare.SetActive(spare);
            if(spare)Heist29Display(heist29Spare.transform,false);
            if(heist29Gate.activeSelf==job)heist29Gate.SetActive(!job);
        }
        Missions13Body Heist29Thing(string model){
            if(model!="arm"&&model!="paybox")return null;
            var body=new Missions13Body{root=new GameObject(model)};
            body.root.transform.SetParent(missions13Root,false);
            if(!Valley.Headless&&heist29Lines){
                if(model=="arm")Heist29Part(body.root.transform,heist29Boom,heist29Ink);
                else Heist29Cabinet(body.root.transform);
            }
            return body;
        }
        A13.Step Heist29Current=>missions13.Now!=null&&missions13.StepIndex>=0?missions13.Now.Steps[missions13.StepIndex]:null;
        bool Heist29Passes(Missions13Actor a)=>a.model=="arm"&&Heist29Current?.Open==a.id;
        void Heist29Play(AudioClip clip,Vector3 at,float volume=1){
            if(mute||!clip)return;
            heist29Sound.transform.position=at;
            heist29Sound.PlayOneShot(clip,volume);
        }
        void Heist29PoseArm(Transform arm,float lift,float fall){
            // Imported FBX X points left in Unity. Rotate about the hub on the west post.
            float dir=Mathf.Sign(heist29Boom.bounds.center.x);
            var yaw=Quaternion.Euler(0,WorldData.Heading(dir>0?-P.V:P.V)*Mathf.Rad2Deg,0);
            arm.SetPositionAndRotation(data.World(P.Props[0],Mathf.Lerp(.94f,.13f,fall*fall)),
                yaw*Quaternion.Euler(0,fall*16,dir*lift*88));
        }
        void Heist29Barrier(Missions13Actor a,float dt){
            if(a.body!=heist29ArmBody||!a.down){
                if(a.body!=heist29ArmBody)heist29Lift=0;
                heist29ArmBody=a.body;heist29Broken=false;heist29Fall=0;
            }
            if(a.down&&!heist29Broken){
                heist29Broken=true;Heist29Play(heist29Ping,data.World(P.Gate,1));
            }
            float oldLift76=heist29Lift;
            heist29Lift=Mathf.MoveTowards(heist29Lift,!a.down&&Heist29Passes(a)?1:0,dt*(a.down?3:1));
            if(!a.down&&a.body.root.activeSelf&&oldLift76!=heist29Lift&&(oldLift76==0||oldLift76==1))Fx76("gate",data.World(P.Gate,1));
            if(a.down)heist29Fall=Mathf.Min(1,heist29Fall+dt/.4f);
            // The ordinary mission pose tips every struck thing backwards. Keep our own hinge instead.
            if(!a.body.root.activeSelf)return;
            var root=a.body.root.transform;
            root.SetPositionAndRotation(data.World(P.Gate),Quaternion.identity);
            Heist29PoseArm(root.GetChild(0),heist29Lift,heist29Fall);
        }
        void Heist29Spill(Transform box,int count,float size=.055f,float life=1.5f){
            Vector3 at=box.TransformPoint(0,.68f,.33f);
            bool bright=size>.1f;   // the payout shows in the dark
            for(int i=0;i<count;i++){
                Vector3 v=box.forward*2+Vector3.up*1.65f+Missions13Scatter()*1.45f;
                Missions13Bit13(at,v,size,life+Missions13Rand(),bright?new Color(.6f,.63f,.68f):new Color(.83f,.87f,.92f),bright,9.81f);
            }
        }
        void Heist29Box(Missions13Actor a,A13.Step step,bool speaks,float dt){
            var box=a.body.root.transform.GetChild(0);
            Heist29Display(box,speaks);
            if(a.body!=heist29BoxBody){
                heist29BoxBody=a.body;heist29Knocked=false;heist29Rock=0;heist29Caught=missions13.Catches;
            }
            bool caught=missions13.Catches>heist29Caught;
            if(caught||a.down&&!heist29Knocked)Heist29Play(heist29Heave,box.position);
            heist29Knocked=a.down;heist29Caught=missions13.Catches;
            float tilt=0;
            if(!a.down&&!caught&&step?.Looks?.At==a.id&&missions13.Posted!=0){
                float hold=missions13.Holding;
                float next=heist29Rock+dt*(.85f+.6f*hold);
                if(heist29Rock==0||next>=1)Heist29Play(heist29Heave,box.position,.28f+.7f*hold);
                heist29Rock=Mathf.Repeat(next,1);
                tilt=Mathf.Sin(heist29Rock*2*Mathf.PI)*(3+10*hold);
            }else heist29Rock=0;
            box.localRotation=Quaternion.Euler(0,0,tilt);
            box.localPosition=Vector3.up*(a.down?.21f:Mathf.Abs(Mathf.Sin(tilt*Mathf.Deg2Rad))*.29f);
            if(step?.Pour!=a.id||heist29Pour>=6||dt<=0)return;
            if(heist29Pour==0){
                heist29Rain.transform.position=box.position;
                heist29Rain.clip=heist29Shower;heist29Rain.Play();
            }
            heist29Pour=Mathf.Min(6,heist29Pour+dt);
            int coins=(int)(heist29Pour*60);
            Heist29Spill(box,coins-heist29Coins,.11f,5);heist29Coins=coins;   // big, and they lie there: seen from 5 m
        }
        // The payout: a lamp over the machine, and whoever stands near on foot turns to it.
        Light heist29Glow;
        void Heist29Show(int actor){
            var a=missions13Actors[actor];
            if(!a.here)return;
            if(!heist29Glow){
                var lamp=new GameObject("Change payout light");lamp.transform.SetParent(missions13Root,false);
                heist29Glow=lamp.AddComponent<Light>();heist29Glow.type=LightType.Point;heist29Glow.shadows=LightShadows.None;
                heist29Glow.range=11;heist29Glow.color=new Color(1,.86f,.6f);heist29Glow.intensity=LampLight(8000);
            }
            var front=new Vector2(Mathf.Sin(a.facing),Mathf.Cos(a.facing));
            heist29Glow.transform.position=data.World(a.at+front,2.3f);heist29Glow.enabled=true;
            var v=a.at-player;
            if(walking&&v.sqrMagnitude<20*20&&v.sqrMagnitude>1){heading=bodyAngle=WorldData.Heading(v)+.3f;gaze=0;}
        }
        void Heist29Bed(bool loaded,bool speaks,float dt){
            // Ask for the same rider as Missions13ShowRider, including when a guest has the wheel.
            if(loaded)for(int i=0;i<missions13.Now.Actors.Length;i++){
                var a=missions13Actors[i];
                if(!a.here||a.order!=A13.Order.Bed||missions13.Now.Actors[i].Id!="candido"
                   ||!Heist29Carrier(i,out var at,out var turn,out int shape))continue;
                if(!heist29Load)heist29Load=Heist29Cabinet(missions13Root);
                var box=heist29Load.transform;
                var top=Missions13Of(shape);
                box.SetPositionAndRotation(at+turn*new Vector3(0,top.back,top.backZ+.6f),
                    turn*Quaternion.Euler(0,180,2.4f*Mathf.Sin(missions13SwayClock*7)));
                Heist29Display(box,speaks);
                heist29Clink-=dt;
                if(missions13.Cargo<heist29Loss){
                    Heist29Spill(box,Mathf.Clamp(Mathf.CeilToInt((heist29Loss-missions13.Cargo)*100),1,24));
                    if(heist29Clink<=0){Heist29Play(heist29Coin,box.position);heist29Clink=.3f;}
                }
                heist29Loss=missions13.Cargo;
                return;
            }
            if(heist29Load){Destroy(heist29Load);heist29Load=null;}
            heist29Loss=-1;
        }
        void Heist29LotLate(float dt){
            if(Valley.Headless||!heist29Lines)return;
            try{
                var e=missions13;
                bool job=e.Now?.Id=="change_job";
                float distance=(player-P.Centre).sqrMagnitude;
                if(heist29Lot||distance<300*300)Heist29Vicinity(distance,job);
                if(heist29Muted!=mute)heist29Sound.mute=heist29Rain.mute=heist29Muted=mute;
                if(!job&&e.Now?.Id!="change_case"&&heist29Last==null&&!heist29Load)return;
                var step=job||e.Now?.Id=="change_case"?Heist29Current:null;
                if(step!=heist29Last){
                    heist29Last=step;heist29Pour=heist29Coins=0;
                    if(heist29Rain.isPlaying)heist29Rain.Stop();
                    if(heist29Glow)heist29Glow.enabled=false;
                    if(step!=null&&step.Pour>=0)Heist29Show(step.Pour);
                }
                bool speaks=step!=null&&Missions13Speaking("The machine");
                bool chime=speaks&&!heist29Talking||job&&e.Shouts>heist29Calls;
                heist29Talking=speaks;
                Vector3 source=default;
                if(step!=null)for(int i=0;i<e.Now.Actors.Length;i++){
                    var a=missions13Actors[i];
                    if(!a.here||a.body==null)continue;
                    if(a.model=="arm")Heist29Barrier(a,dt);
                    if(a.model=="paybox"){
                        Heist29Box(a,step,speaks,dt);
                        source=data.World(a.at,1);
                    }
                }
                Heist29Bed(job&&e.Cargo>=0,speaks,dt);
                if(heist29Load){
                    source=heist29Load.transform.position;
                    if(e.Hush>heist29Hush+1&&heist29Hush>=0&&e.Shouts==heist29Calls)Heist29Play(heist29Coin,source);
                }
                heist29Hush=e.Hush;heist29Calls=e.Shouts;
                if(chime)Heist29Play(heist29Chime,source);
            }catch(System.Exception e){Heist29Fault(e);}
        }
    }

    public sealed partial class Neighborhood
    {
        internal void Heist29Poles(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            for(int i=0;i<P.Props.Length;i++){
                var p=P.Props[i];
                if(WorldData.Cell(p)!=key)continue;
                float y=Data.Height(p);
                Solid8Circle(w,into,Solid8Source.Prop,p,P.Radius[i],y-.15f,y+P.Height[i],.22f);
            }
        }
    }
}
