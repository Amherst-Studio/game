using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Each rigid section follows the vertical guide, quarter bend and overhead track.
        // One box represents the part still hanging across the opening.
        sealed class MechanicDoor
        {
            const int Count=10;
            const float Radius=.32f;
            readonly Transform root;
            readonly Transform[] panels=new Transform[Count];
            readonly BoxCollider opening;
            readonly Mesh panel;
            readonly float height;
            bool requested;
            internal float travel {get;private set;}
            internal bool Clear=>!opening.enabled;
            internal MechanicDoor(Homecoming game,MechanicBay bay){
                root=new GameObject(bay.shop+" • Sectional door").transform;
                var door=game.data.World(bay.At(0,.06f));
                if(bay.Dealer)door.y=game.town.Floor78;
                root.position=door-Vector3.up*.16f;
                root.rotation=Quaternion.LookRotation(new Vector3(bay.In.x,0,-bay.In.y));
                height=bay.height+.16f;
                float span=bay.width+.04f,h=height/Count;
                var face=new Live23.Shape();
                face.Box(Vector3.zero,new(span,h,.048f),Live23.Ink.Grey);
                face.Box(new(0,.008f,-.028f),new(span-.056f,h-.048f,.022f),Live23.Ink.White);
                face.Box(new(0,-h*.45f,-.029f),new(span,h*.09f,.023f),Live23.Ink.Black);
                panel=face.Mesh("Insulated shutter section");
                var finish=Resources.Load<Material>(Props32Path+"Circuit");
                if(bay.Annex)BuildAnnex(bay,finish);
                for(int i=0;i<Count;i++){
                    var t=panels[i]=Node78(root,"Panel",Vector3.zero);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=panel;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
                }
                opening=root.gameObject.AddComponent<BoxCollider>();
                opening.size=new Vector3(bay.width,height,.09f);
                Pose();
            }
            void Pose(){
                float bottom=travel*(height+Radius*Mathf.PI*.5f);
                for(int i=0;i<Count;i++){
                    float s=bottom+(i+.5f)*height/Count-height+Radius;
                    float turn=Mathf.Clamp(s/Radius,0,Mathf.PI*.5f);
                    float y=height-Radius+Mathf.Min(s,0)+Radius*Mathf.Sin(turn);
                    float z=Radius*(1-Mathf.Cos(turn))+Mathf.Max(0,s-Radius*Mathf.PI*.5f);
                    panels[i].SetLocalPositionAndRotation(new(0,y,z),Quaternion.Euler(turn*Mathf.Rad2Deg,0,0));
                }
                opening.enabled=bottom<height-.08f;
                if(!opening.enabled)return;
                opening.center=new Vector3(0,(height+bottom)*.5f,0);
                opening.size=new Vector3(opening.size.x,height-bottom,.09f);
            }
            internal void Tick(MechanicBay bay,Vector2 local,float speed){
                // The safety zone includes both bumpers even when reversing or stopped astride the sill.
                float lead=Mathf.Max(bay.approach-.65f,Mathf.Min(23,4+speed*1.35f));
                if(Mathf.Abs(local.x)<5&&local.y>=-lead&&local.y<bay.depth+2)requested=true;
                else if(Mathf.Abs(local.x)>6||local.y< -bay.approach||local.y>bay.depth+4)requested=false;
                float next=Mathf.MoveTowards(travel,requested?1:0,Time.deltaTime*(requested?1.08f:.68f));
                if(travel==next)return;
                travel=next;Pose();
            }
            // The historic shop and two mixed-use lots keep their existing buildings.
            // This detached annex sits on the adjoining yard and uses the dealer's atlas.
            Mesh annex;
            void BuildAnnex(MechanicBay site,Material finish){
                var shop=new Live23.Shape();
                const Live23.Ink dark=Live23.Ink.Black,white=Live23.Ink.White,grey=Live23.Ink.Grey,
                    safety=Live23.Ink.Yellow,red=Live23.Ink.Red;
                var accent=site.id=="east-street"?Live23.Ink.Blue:site.id=="pine-hill"?Live23.Ink.Green:red;
                void Box(float x,float y,float z,float w,float h,float d,Live23.Ink ink)=>
                    shop.Box(new(x,y,z),new(w,h,d),ink);
                float end=site.depth+1;
                Box(0,4.82f,end/2,9.08f,.28f,end+.65f,dark);
                Box(0,4.65f,end/2,8.88f,.12f,end+.42f,grey);
                Box(0,1.68f,end,8.8f,5.9f,.22f,white);
                Box(0,3.98f,0,8.8f,1.25f,.29f,accent);
                Box(0,4.53f,-.17f,8.95f,.12f,.3f,white);
                Box(0,3.45f,-.18f,8.85f,.09f,.23f,dark);
                shop.Words(site.id=="east-street"?"Z AUTO REPAIR":site.id=="pine-hill"?"BUDGET AUTO REPAIR":"SOUTH PROSPECT AUTO",
                    new(0,3.98f,-.16f),7.85f,.52f,white);
                foreach(int side in new[]{-1,1}){
                    float x=4.3f*side;
                    Box(x,1.68f,end/2,.22f,5.9f,end,white);
                    Box(x,0,end/2,.26f,2.4f,end,accent);
                    Box(x,1.25f,end/2,.27f,.1f,end,dark);
                    Box(x,2.64f,0,.21f,3.9f,.43f,dark);
                    Box(3.12f*side,1.01f,0,2.4f,4.7f,.22f,grey);
                    Box(3.12f*side,.07f,-.13f,2.4f,2.12f,.11f,accent);
                    for(int i=0;i<20;i++)Box(x+side*.123f,2.86f,.35f+.51f*i,.06f,3.32f,.043f,grey);
                    Box(1.98f*side,1.62f,0,.12f,3.56f,.4f,dark);
                    Box(2.13f*side,.45f,-.46f,.14f,1.52f,.14f,safety);
                    for(int i=0;i<2;i++)Box(2.13f*side,.85f+.21f*i,-.46f,.15f,.08f,.15f,dark);
                    Box(side*3.09f,2.12f,-.15f,1.57f,1.26f,.12f,white);
                    for(int i=-1;i<2;i++)Box(side*3.09f+.49f*i,2.12f,-.22f,.44f,1.09f,.04f,Live23.Ink.Blue);
                    Box(side*3.09f,2.44f,-.25f,1.5f,.045f,.04f,white);
                    // Two-post lift, work lamps and steel plinths.
                    Box(side*2.02f,1.67f,4.45f,.3f,3.8f,.42f,Live23.Ink.Blue);
                    Box(side*2.02f,.13f,4.45f,.46f,.6f,.6f,safety);
                    Box(side*2.02f,2.22f,4.22f,.13f,1.93f,.06f,dark);
                    for(int i=0;i<3;i++)Box(side*2.05f,4.43f,3.9f+i*2.6f,2.53f,.17f,.26f,white);
                }
                Box(0,.05f,end-.13f,8.6f,2.4f,.1f,accent);
                Box(0,1.31f,end-.14f,8.6f,.11f,.11f,safety);
                Box(0,2.41f,end-.15f,2.95f,1.19f,.09f,dark);
                shop.Words("SERVICE",new(0,2.41f,end-.21f),2.47f,.4f,white);
                for(int i=-1;i<=1;i++){
                    Box(i*1.17f,.36f,end-.62f,1.14f,1.6f,.83f,red);
                    for(int j=0;j<5;j++)Box(i*1.17f,.23f+.18f*j,end-1.05f,1.08f,.04f,.05f,grey);
                }
                Box(0,1.21f,end-.63f,3.64f,.1f,.94f,dark);
                var shell=Node78(root,"Service annex",new(0,.16f,-.06f));
                annex=shop.Mesh("Service annex");
                shell.gameObject.AddComponent<MeshFilter>().sharedMesh=annex;
                shell.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            }
            internal void Dispose(){
                if(panel)Object.Destroy(panel);
                if(annex)Object.Destroy(annex);
                if(root)Object.Destroy(root.gameObject);
            }
        }
        MechanicDoor serviceDoor;
        MechanicDoor[] doors;
        void StreamDoors(){
            var sites=MechanicBay.All;
            doors??=new MechanicDoor[sites.Length];
            float nearest=float.PositiveInfinity;
            MechanicBay closest=null;
            serviceDoor=null;
            for(int i=0;i<sites.Length;i++){
                var site=sites[i];
                float d=(player-site.Door).sqrMagnitude;
                if(d>200*200){
                    doors[i]?.Dispose();doors[i]=null;continue;
                }
                var door=doors[i]??=new MechanicDoor(this,site);
                door.Tick(site,site.Local(player),chassis.linearVelocity.magnitude);
                if(d<nearest&&d<70*70){closest=site;nearest=d;serviceDoor=door;}
            }
            if(closest!=bay){MechanicClearRoom();bay=closest;}
        }
    }
}
