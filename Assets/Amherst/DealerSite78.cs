using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    static class DealerLot78
    {
        internal static readonly Vector2 Center78=new(-1641,2737.5f);
        // Leave the two forecourt bays and the path from the door clear.
        internal static bool Reserved78(Vector2 p)=>MechanicBay.Reserved(p)||Homecoming.Reserve124(p)||Mathf.Abs(p.x+1641)<8.6f&&Mathf.Abs(p.y-2727.5f)<3.4f;
        internal static bool NearPlants124(Vector2 center,float radius){
            float reach=radius+30;
            if((center-Center78).sqrMagnitude<reach*reach)return true;
            foreach(var shop in Homecoming.dealers124)
                if((shop.center-center).sqrMagnitude<reach*reach)return true;
            return false;
        }
        // The clerk can face any clear side of the desk. Leave room for the customer too.
        internal static bool ClearPlants124(Vector2 p)=>Homecoming.Reserve124(p,5f)||
            Mathf.Abs(p.x-Center78.x)<11&&Mathf.Abs(p.y-(Center78.y-3.5f))<12;
        internal static bool Inside78(Vector2 p)=>Mathf.Abs(p.x+1641)<8.6f&&Mathf.Abs(p.y-2737.5f)<6.6f;
        internal static bool Blocked78(Vector2 p,float margin,bool leaving){
            if(Homecoming.Block124(p,margin))return true;
            if((p-Center78).sqrMagnitude>225)return false;
            if(!leaving&&!Homecoming.DealerOpen78&&Mathf.Abs(p.x+1643.6f)<1.2f+margin&&Mathf.Abs(p.y-2730.9f)<.1f+margin)return true;
            for(int i=0;i<(Homecoming.DealerOpen78?3:2);i++){
                var d=p-Homecoming.DisplayAt78(i);
                float a=Angle78(i)*Mathf.Deg2Rad;
                float c=Mathf.Cos(a),s=Mathf.Sin(a);
                if(Mathf.Abs(d.x*c+d.y*s)<1+margin&&Mathf.Abs(d.y*c-d.x*s)<(i==2?2.45f:2.15f)+margin)return true;
            }
            return false;
        }
        internal static float Angle78(int i)=>i==0?14:i==1?-14:0;
        internal static void Walls78(WorldData.Tile tile){
            void Wall78(float x,float z,float width,float depth,bool low=false){
                tile.houses.Add(new WorldData.Footprint{center=Center78+new Vector2(x,-z),
                    half=new Vector2(width,depth)*.5f,cos=1,poly=System.Array.Empty<Vector2>(),low=low,tall=low?1:4.6f});
            }
            Wall78(-8.5f,0,.2f,13.2f);Wall78(8.5f,0,.2f,13.2f);
            Wall78(0,-6.5f,17.2f,.2f);Wall78(3,0,.16f,13);
            Wall78(-6.2f,6.5f,4.8f,.2f);Wall78(1.12f,6.5f,5.04f,.2f);
            Wall78(8.28f,6.5f,.64f,.2f);
            foreach(float x in new[]{3.83f,7.77f})Wall78(x,0,.35f,.65f);
        }
    }

    sealed partial class FabricData
    {
        internal FabricBuilding dealer78;
        // Only the generic survey shell at 398 can have its front opened.
        void LocateDealer78(){
            foreach(var b in buildings){
                if(b.left||((b.lo+b.hi)*.5f-DealerLot78.Center78).sqrMagnitude>9)continue;
                var size=b.hi-b.lo;
                if(size.x<15||size.x>24||size.y<11||size.y>21||!b.Holds(DealerLot78.Center78,0))continue;
                if(dealer78!=null){dealer78=null;break;}
                dealer78=b;
            }
            if(dealer78==null){Debug.LogError("Dealer78 expected one surveyed shop at 398 Northampton Rd");return;}
            dealer78.left=true;
            Debug.Log($"Dealer78 matched survey {dealer78.lo} to {dealer78.hi}");
        }
    }

    public sealed partial class Neighborhood
    {
        internal bool DealerFound78=>fabric?.dealer78!=null;
        internal Matrix4x4 lotCar78;
        internal int lotPaint78;
        internal bool leaving78;
        internal bool Approach78(Vector2 p)=>Mathf.Abs(p.x+1643.6f)<1.3f&&p.y>=2728.9f&&p.y<=2730.9f;
        internal float ApronHeight78(float t){
            var p=new Vector2(-1643.6f,2728.9f+2*t);
            return Mathf.Lerp(Data.Height(p)+.018f,Floor78,t);
        }
        float floor78=float.NaN;
        internal float Floor78{
            get{
                if(float.IsNaN(floor78)){
                    float h=Data.Height(DealerLot78.Center78);
                    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
                        h=Mathf.Max(h,Data.Height(DealerLot78.Center78+new Vector2(i*8.4f,j*6.4f)));
                    floor78=h+.035f;
                }
                return floor78;
            }
        }
    }

    public sealed partial class Homecoming
    {
        internal static bool DealerOpen78=>Valley.Hour>=9&&Valley.Hour<18;
        internal static readonly Vector2 Desk78=new(-1643.6f,2740.7f),Delivery78=new(-1647,2727);
        internal static Vector2 DisplayAt78(int i)=>i==0?new(-1646.7f,2736.1f):i==1?new(-1640.5f,2736.1f):new(-1631.6f,2727);
        internal Transform DisplayBody78(int i)=>Original124(i)?show78[i]:OfferAt124(i).body;
        readonly Transform[] show78=new Transform[3];
        readonly Material[] coats78=new Material[2];
        readonly bool[] charred78=new bool[2];
        readonly Transform[] hubs78=new Transform[8];
        readonly int[] flats78=new int[2];
        readonly List<MeshRenderer>[] panels78={new(),new()};
        readonly List<Object> ownedSite78=new();
        readonly Doors18.Swing swing78=new();
        readonly Neighborhood.Open18 openV878=new();
        Transform site78,shutters78,lot78,sales78;
        CastRig seller78;
        Folk9Library.Set clips78;
        int resetDay78=-1;
        bool wasOpen78;
        Material atlas78;
        Wreck31Car DisplayTarget78(int i){
            var p=DisplayAt78(i);
            var at=i==2?data.World(p,0):new Vector3(p.x,town.Floor78,-p.y);
            return new Wreck31Car(Wreck31Park(p),at,Quaternion.Euler(0,DealerLot78.Angle78(i),0),i==2?Cars18.Muscle:-1);
        }
        void DisplayDoor78(int index,int side,float open){
            if(open<=0||index==2)swing78.Stop();
            openV878.on=index==2&&open>0;
            if(index<0||open<=0||!show78[index])return;
            if(index<2)swing78.Pose(show78[index],index==0?doors18Coupe:doors18GT,index==0?62:56,side,open);
            else{
                openV878.at=show78[2].position;
                var parts=Cars18.Body(Cars18.Muscle).pieces;
                for(int i=0;i<parts.Length&&i<openV878.door.Length;i++)
                    openV878.door[i]=parts[i].part==(side==0?"door_fl":"door_fr")?open:0;
            }
        }
        void RepaintDisplay78(int index,int color){
            if(index==2){town.lotPaint78=color;return;}
            var coat=coats78[index];if(!coat)return;
            ColorUtility.TryParseHtmlString("#"+finishes[color],out var tint);
            coat.SetColor("_BaseColor",tint);Flaked18(coat,color);
        }
        // Share the garage's uploaded meshes, but never its live damage or paint.
        void Stock78(int i){
            var target=DisplayTarget78(i);
            var original=i==0?coachwork[14]:finish[11];
            var coat=coats78[i]=new Material(original);
            ownedSite78.Add(coat);RepaintDisplay78(i,stockPaint78[i]);
            var body=show78[i]=CopyBody78(i,site78,coat,hubs78,i*4,panels78[i]);
            body.SetPositionAndRotation(target.at,target.turn);
            Collider78(body,1.95f,4.3f);
        }
        Transform CopyBody78(int i,Transform parent,Material coat,Transform[] hubs,int first,List<MeshRenderer> panels){
            var source=i==0?coupe:concept;
            var original=i==0?coachwork[14]:finish[11];
            var body=Instantiate(source,parent,false);
            var damage=crash8Bodies[1-i];
            if(damage!=null)foreach(var part in damage.parts){
                if(part.filter.transform.parent!=source)continue;
                var child=body.GetChild(part.filter.transform.GetSiblingIndex());
                child.GetComponent<MeshFilter>().sharedMesh=part.stock;
                child.GetComponent<MeshRenderer>().sharedMaterials=part.materials;
            }
            for(int w=0;w<4;w++){
                var hub=hubs[first+w]=body.GetChild((i==0?coupeWheels[w]:rims[w]).GetSiblingIndex());
                var fixedHub=i==0?coupeCarriers[w]:gtCarriers[w];
                var rest=Quaternion.Euler(0,i==1&&w<2?30:0,0);
                hub.localScale=Vector3.one;
                hub.SetLocalPositionAndRotation(i==0?sockets[w]:Original(w),rest);
                if(fixedHub)body.GetChild(fixedHub.GetSiblingIndex()).SetLocalPositionAndRotation(hub.localPosition,rest);
            }
            body.GetComponentsInChildren(true,panels);
            foreach(var view in panels){
                view.AisleLight(false); // A copy of the player model may come from downstairs.
                view.forceRenderingOff=false;view.SetPropertyBlock(null);
                if(view.name.StartsWith("Crash8"))view.gameObject.SetActive(false);
                if(view.sharedMaterial==original)view.sharedMaterial=coat;
            }
            body.gameObject.SetActive(true);return body;
        }
        static void Collider78(Transform body,float width,float length){
            var collider=body.gameObject.AddComponent<BoxCollider>();
            collider.center=Vector3.up*.72f;collider.size=new Vector3(width,1.22f,length);
        }
        static Transform Node78(Transform parent,string name,Vector3 local){
            var node=new GameObject(name).transform;node.SetParent(parent,false);node.localPosition=local;return node;
        }
        Transform Surface78(Live23.Shape shape,string name,Transform parent,Material material=null){
            var t=Node78(parent,name,Vector3.zero);
            var mesh=shape.Mesh(name);ownedSite78.Add(mesh);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material?material:atlas78;
            return t;
        }
        void Dealer126Showroom(Lot124 lot,int step){
            var center=DealerLot78.Center78;
            Vector3 Floor(float x,float z)=>new(center.x+x,town.Floor78+.003f,-center.y+z);
            Vector3 Apron(float x,float z)=>data.World(new Vector2(center.x+x,center.y-z));
            Transform prop;
            switch(step){
                case 0:prop=Props124.Place(Props124.Kind.Lamp,Apron(-8.32f,12.47f),180);break;
                case 1:prop=Props124.Place(Props124.Kind.Lamp,Apron(3.68f,12.47f),180);break;
                case 2:
                    var left=Apron(-8.32f,12.47f);
                    var right=Apron(3.68f,12.47f);
                    var rope=prop=Props124.Place(Props124.Kind.Flags,(left+right)*.5f+Vector3.up*6,0);
                    rope.rotation=Quaternion.FromToRotation(Vector3.right,(right-left).normalized);
                    rope.localScale=new Vector3((right-left).magnitude/12,1,1);
                    break;
                case 3:prop=Props124.Place(Props124.Kind.Dancer,Apron(-5.94f,7.26f),180);break;
                case 4:prop=Props124.Place(Props124.Kind.Feather,Apron(-8.08f,7.24f),180);break;
                case 5:prop=Props124.Place(Props124.Kind.Brochures,Floor(-.65f,-3.39f),180);break;
                case 6:prop=Props124.Place(Props124.Kind.Chair,Floor(-7.84f,-4.15f),-90);break;
                case 7:prop=Props124.Place(Props124.Kind.Chair,Floor(-7.84f,-5.04f),-90);break;
                case 8:prop=Props124.Place(Props124.Kind.KeyBox,Floor(-2.6f,-6.29f)+Vector3.up*1.53f,180);break;
                case 9:prop=Props124.Place(Props124.Kind.Tires,Floor(7.73f,4.67f),0);break;
                case 10:prop=Props124.Place(Props124.Kind.Bucket,Floor(3.74f,4.96f),180);break;
                case 11:prop=Props124.Place(Props124.Kind.Used,Apron(-.62f,7.32f),181);break;
                default:prop=Props124.Place(Props124.Kind.Desk,Floor(-2.6f,-3.2f),180);break;
            }
            lot.dealer126Props.Add(prop);
        }
        void Shop78(){
            const Live23.Ink grey=Live23.Ink.Grey,white=Live23.Ink.White,red=Live23.Ink.Red,black=Live23.Ink.Black;
            atlas78=Resources.Load<Material>(Props32Path+"Circuit");
            site78=new GameObject("Zbylut Motor Works").transform;
            site78.position=new Vector3(-1641,town.Floor78,-2737.5f);
            var shell=new Live23.Shape();
            void Box78(float x,float y,float z,float w,float h,float d,Live23.Ink ink=white)=>
                shell.Box(new(x,y,z),new(w,h,d),ink);
            Box78(0,-.69f,0,17.2f,1.36f,13.2f,grey);
            for(int i=0;i<8;i++){
                Vector3 Edge78(float x,float t)=>new(x,town.ApronHeight78(t)-town.Floor78,8.6f-2*t);
                float near=i/8f,far=(i+1)/8f;
                shell.Flat(Edge78(-3.9f,near),Edge78(-1.3f,near),Edge78(-1.3f,far),Edge78(-3.9f,far),grey);
            }
            Box78(-2.7f,-.01f,0,11.5f,.02f,13,white);
            for(int i=-8;i<3;i++)Box78(i,.001f,0,.009f,.002f,13,grey);
            for(int i=-6;i<=6;i++)Box78(-2.7f,.001f,i,11.4f,.002f,.009f,grey);
            Box78(0,4.36f,0,17.27f,.26f,13.3f,grey);
            Box78(0,4.56f,6.61f,17.33f,.14f,.26f,black);
            Box78(0,2.14f,-6.5f,17.2f,4.3f,.2f);
            foreach(float x in new[]{-8.5f,8.5f,3f})Box78(x,2.14f,0,.2f,4.3f,13);
            Box78(0,3.88f,6.49f,17.2f,1.29f,.27f,black);
            Box78(0,3.29f,6.65f,17.2f,.072f,.08f,red);
            Box78(-6.2f,.13f,6.5f,4.8f,.26f,.2f,grey);
            Box78(.8f,.13f,6.5f,4.4f,.26f,.2f,grey);
            var glass=new Live23.Shape();
            glass.Box(new(-6.2f,1.74f,6.5f),new(4.8f,3,.025f),white);
            glass.Box(new(.8f,1.74f,6.5f),new(4.4f,3,.025f),white);
            foreach(float x in new[]{-8.5f,-6.2f,-3.8f,-1.4f,.8f,3f,8.5f})
                Box78(x,1.63f,6.5f,.105f,3.26f,.19f,black);
            Box78(-2.7f,2.77f,6.5f,11.6f,.07f,.15f,black);
            Box78(-2.6f,3.02f,6.5f,2.4f,.45f,.12f,black);
            // The two-post lift stands behind the service door.
            foreach(int side in new[]{-1,1}){
                float x=5.8f+side*1.97f;
                Box78(x,1.87f,0,.34f,3.74f,.4f,red);
                Box78(x,.06f,0,.64f,.12f,.7f,black);
                Box78(x-side*.21f,1.1f,0,.16f,1,.28f,grey);
                Box78(x-side*.23f,.09f,0,.42f,.15f,.27f,black);
                Box78(x-side*.32f,.09f,0,.29f,.15f,3.8f,Live23.Ink.Yellow);
            }
            Box78(5.8f,3.76f,0,3.54f,.24f,.43f,red);
            Box78(5.8f,.58f,-5.96f,4.5f,1.16f,.78f,red);
            for(int i=1;i<=5;i++)Box78(5.8f,.19f*i,-5.55f,4.3f,.033f,.035f,black);
            Box78(3.35f,1.64f,6.5f,.58f,3.28f,.2f);
            Box78(8.25f,1.64f,6.5f,.58f,3.28f,.2f);
            Surface78(shell,"Sales and service",site78);
            var pane=Valley.NewMaterial("LitTransparent");ownedSite78.Add(pane);
            pane.SetColor("_BaseColor",new Color(.59f,.78f,.83f,.085f));pane.SetFloat("_Smoothness",.92f);
            Surface78(glass,"Plate glass",site78,pane);
            var sign=new Live23.Shape();
            sign.Words("ZBYLUT MOTOR WORKS",new(2.7f,4.11f,-6.66f),9.8f,.51f,white);
            sign.Words("EUROPEAN",new(2.7f,3.57f,-6.66f),5,.29f,white);
            sign.Words("398   9 AM - 6 PM",new(2.6f,3.02f,-6.58f),2.18f,.18f,white);
            sign.Words("SERVICE",new(-5.8f,3.88f,-6.66f),3.8f,.32f,white);
            Surface78(sign,"Northampton Road",site78).localRotation=Quaternion.Euler(0,180,0);
            var gate=new Live23.Shape();
            for(int i=0;i<16;i++){
                float y=.1f+i*.204f;
                if(i<14)gate.Box(new(-2.6f,y,6.5f),new(2.43f,.195f,.12f),grey);
                if(i%2==0)gate.Box(new(-2.7f,y,6.56f),new(11.5f,.043f,.042f),black);
            }
            shutters78=Surface78(gate,"Security shutters",site78);
            var lock78=shutters78.gameObject.AddComponent<BoxCollider>();
            lock78.center=new(-2.6f,1.39f,6.5f);lock78.size=new(2.4f,2.78f,.12f);
            var lamps=new Live23.Shape();
            foreach(float x in new[]{-5.7f,.5f,-2.6f,5.8f}){
                var mid=new Vector3(x,4.19f,x==-2.6f?-3.45f:1.4f);
                lamps.Box(mid,new(2.2f,.05f,.32f),white);
                Light78(mid-Vector3.up*.28f,Quaternion.Euler(90,0,0),7800,7);
            }
            for(int i=0;i<4;i++){
                float x=-6+i*4;
                lamps.Box(new(x,4.55f,7.26f),new(.62f,.07f,.21f),white);
                Light78(new(x,4.52f,7.24f),Quaternion.Euler(50,180,0),1400,3.6f);
            }
            var lit=Valley.NewMaterial("LitEmissive");ownedSite78.Add(lit);
            LitGlow.Set(lit,new Color(3500,3400,3150));Surface78(lamps,"Strip lights",site78,lit);
            lot78=Node78(site78,"Forecourt",Vector3.zero);
            show78[2]=Node78(lot78,"Pioneer V8",Vector3.zero);
            show78[2].position=data.World(DisplayAt78(2),0);Collider78(show78[2],1.96f,4.86f);
            Neighborhood.peers52.Add(openV878);
            town.lotPaint78=stockPaint78[2];
            sales78=Node78(site78,"Sales desk",Vector3.zero);
            if(folk9On&&folk9Library!=null){
                int body=People20Body(78,false);
                seller78=new CastRig(folk9Prefabs[body],sales78,body);
                seller78.body.gameObject.SetActive(true);seller78.person.Wear(2);
                clips78=folk9Library.sets[folk9Female[body]];
            }
        }
        void Light78(Vector3 point,Quaternion rotation,float power,float range){
            var t=Node78(site78,"Downlight",point);t.localRotation=rotation;
            var light=t.gameObject.AddComponent<Light>().TownLight();
            light.type=LightType.Spot;light.range=range;light.shadows=LightShadows.None;
            light.spotAngle=108;light.innerSpotAngle=68;light.color=new Color(1,.95f,.86f);
            light.intensity=LampLight(power);
        }
        void DealerSiteTick78(){
            LotsTick124();
            if(town==null||!town.DealerFound78)return;
            bool open=DealerOpen78;
            if(!coop16Client&&(resetDay78!=missions13Day||open&&!wasOpen78)){
                resetDay78=missions13Day;
                for(int i=0;i<3;i++)Wreck31Forget(Wreck31Park(DisplayAt78(i)));
            }
            wasOpen78=open;
            if(Valley.Headless||coop16ServerOn)return;
            float distance=(player-DealerLot78.Center78).sqrMagnitude;
            bool near=distance<400*400;
            if(site78&&site78.gameObject.activeSelf!=near){
                site78.gameObject.SetActive(near);
                if(!near){town.leaving78=false;town.lotCar78=default;swing78.Stop();openV878.on=false;}
            }
            if(!near)return;
            bool built=!site78;
            if(built)Shop78();
            // Let people already inside leave before locking the door.
            town.leaving78=!open&&(DealerLot78.Inside78(player)||town.leaving78&&town.Approach78(player)&&player.y>2730.25f);
            bool closed=!open&&!town.leaving78;
            bool serving=open&&distance<55*55;
            if(shutters78.gameObject.activeSelf!=closed)shutters78.gameObject.SetActive(closed);
            if(lot78.gameObject.activeSelf!=open)lot78.gameObject.SetActive(open);
            if(sales78.gameObject.activeSelf!=serving)sales78.gameObject.SetActive(serving);
            town.lotCar78=open?show78[2].localToWorldMatrix:default;
            if(built)return;
            if(!show78[0])Stock78(0);
            else if(!show78[1])Stock78(1);
            for(int i=0;i<2;i++)if(show78[i]){
                var damage=Wreck31At(Wreck31Park(DisplayAt78(i)));
                int flat=damage?.DriveFlats??0;
                if(flats78[i]!=flat){
                    flats78[i]=flat;
                    for(int w=0;w<4;w++)hubs78[4*i+w].localScale=(flat&(1<<w))!=0?new Vector3(1.05f,.74f,.74f):Vector3.one;
                }
                bool burnt=damage?.exploded==true;
                if(burnt!=charred78[i])Wreck31Char(panels78[i],charred78[i]=burnt);
            }
            if(seller78!=null&&serving){
                var at=site78.position+new Vector3(-2.6f,0,-4.15f);
                bool close=(player-Desk78).sqrMagnitude<12;
                RaceSteps59(seller78,at,close?WorldData.Heading(player-Move10Map(at)):0,Valley.Time,Time.deltaTime,
                    clips78[close?"gestic_talk_relaxed_01":"idle_neutral_01"],0);
            }
        }
        void DealerSiteDispose78(){
            foreach(var lot in lots124)if(lot?.root)Destroy(lot.root.gameObject);
            swing78.Stop();Neighborhood.peers52.Remove(openV878);
            if(site78)Destroy(site78.gameObject);
            foreach(var resource in ownedSite78)if(resource)Destroy(resource);
        }
    }
}
