using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        Solid8World.CellShapes arms29BarnCell;
        partial void Arms29Walls(Solid8World w,Vector2Int key,Solid8World.CellShapes into){
            var p=Homecoming.Arms29Barn;
            if(WorldData.Cell(p)!=key)return;
            arms29BarnCell=into;
            var left=p+new Vector2(-4,-3);
            var right=p+new Vector2(4,-3);
            Solid8Wall(w,into,Solid8Source.Building,left,right,.1f,3,.23f);
            Solid8Wall(w,into,Solid8Source.Building,left,left+Vector2.up*6,.1f,3,.23f);
            Solid8Wall(w,into,Solid8Source.Building,right,right+Vector2.up*6,.1f,3,.23f);
        }

        // Solid8Gather returns before the hook for worker-built cells. Add the same
        // three walls once, after publication, never to a worker's unfinished list.
        internal void Arms29Published(Solid8World w,Vector2Int key){
            if(w!=null&&w.cells.TryGetValue(key,out var cell)&&cell.work!=null&&cell!=arms29BarnCell)
                Arms29Walls(w,key,cell);
        }
    }

    public sealed partial class Homecoming
    {
        sealed class Arms29Scene
        {
            public readonly Street20Props set=new(),weapon=new(),lid=new();
            public Vector2 at;
            public Vector3 top,boxTop;
            public Quaternion turn;
            public bool live,hinted,closed,shown,lidSet;
            public void Hide(){
                set.Finish();weapon.Finish();lid.Finish();
                live=hinted=closed=shown=lidSet=false;
            }
            public void Dispose(){set.Dispose();weapon.Dispose();lid.Dispose();}
        }

        Material arms29Oak,arms29Iron,arms29Canvas,arms29Stone,arms29Straw;
        // Width of the art laid on its side, and grip to centre along local +Z.
        static readonly float[] arms29Width={0,0,.064f,.035f,.021f,.034f,.111f,0,.035f,.063f,.059f,.055f};
        static readonly float[] arms29Centre={0,0,.25f,.10f,.15f,.21f,.17f,0,.09f,.27f,.27f,.05f};

        float Arms29Ground(Vector2 p)=>data.Height(p)+town.WalkLift(p);

        bool Arms29Build(Arms29Scene scene,Arms29Site s){
            var p=s.point;
            if(s.snap){
                if(SidewalkNear(p,out var walk)&&!town.Blocked(walk,.3f))p=walk;
                else if(town.Blocked(p,.3f))return false;
            }
            float floor=Arms29Ground(p);
            if(s.raft){
                if(!town.Swim21Surface(p,out floor)||floor-data.Height(p)<Swim21Float)return false;
            }else if(town.Swim21Surface(p,out var surface)&&surface>floor)return false;

            // Level surface on independently grounded feet. Sample all four corners,
            // including both axes on a cross-slope, before placing any props.
            // On the north ridge run the long edge along the contour.
            var turn=scene.turn=Quaternion.Euler(0,s.id=="G04"?-45:0,0);
            Vector2 Map(float x,float z){
                var v=turn*new Vector3(x,0,z);
                return p+new Vector2(v.x,-v.z);
            }
            float low=floor,high=floor;
            if(!s.raft)for(int k=0;k<4;k++){
                float h=Arms29Ground(Map((k&1)==0?-.65f:.65f,(k&2)==0?-.32f:.32f));
                low=Mathf.Min(low,h);high=Mathf.Max(high,h);
            }
            if(high-low>.38f)return false;
            float top=Mathf.Clamp(floor+.92f,high+.61f,low+1.03f);
            scene.at=p;scene.top=new Vector3(p.x,top,-p.y);
            if(!arms29Oak){
                arms29Oak=Street13Paint(new Color(.31f,.17f,.09f),.2f);
                arms29Iron=Street13Paint(new Color(.19f,.21f,.22f),.55f);
                arms29Canvas=Street13Paint(new Color(.24f,.34f,.24f),.15f);
                arms29Stone=Street13Paint(new Color(.47f,.45f,.41f),.12f);
                arms29Straw=Street13Paint(new Color(.78f,.60f,.31f),.22f);
            }
            var wood=street13Wood;var oak=arms29Oak;var iron=arms29Iron;
            var stone=arms29Stone;var green=arms29Canvas;var straw=arms29Straw;
            void Part(Material m,float x,float y,float z,float w,float h,float d,float tilt=0,float yaw=0){
                scene.set.Put(street13BoxMesh,m,Matrix4x4.TRS(new Vector3(p.x,floor,-p.y)+turn*new Vector3(x,y,z),
                    turn*Quaternion.Euler(0,yaw,tilt),new Vector3(w,h,d)),cast:true);
            }
            float Base(float x,float z)=>s.raft?0:Arms29Ground(Map(x,z))-floor;
            void Post(Material m,float x,float z,float w,float end,float d){
                float start=Base(x,z)-.07f;
                Part(m,x,(start+end)*.5f,z,w,end-start,d);
            }
            void Crate(float x,float z,float y,float w,float h,float d){
                Part(oak,x,y+h*.5f,z,w,h,d);
                for(int n=-1;n<=1;n+=2){
                    Part(wood,x+n*(w*.5f-.06f),y+h*.5f,z,.08f,h+.01f,d+.025f);
                    Part(wood,x,y+h*(.5f+n*.39f),z,w+.02f,.05f,d+.02f);
                }
            }
            void Chair(float x,float z){
                float y=Base(x,z)+.43f;
                for(int n=-1;n<=1;n+=2){
                    Post(iron,x+n*.22f,z,.045f,y,.44f);
                    Part(iron,x+n*.22f,y+.21f,z+.2f,.04f,.48f,.04f);
                }
                Part(green,x,y,z,.52f,.055f,.46f);
                Part(green,x,y+.35f,z+.2f,.49f,.22f,.045f);
            }
            float t=top-floor;
            if(s.raft){
                for(int k=-3;k<=3;k++)Part(k%2==0?oak:wood,0,.06f,k*.22f,2.35f,.25f,.215f);
                Crate(0,0,.185f,1.34f,t-.185f,.69f);
                for(int n=-1;n<=1;n+=2)Part(straw,n*.57f,.18f,0,.05f,.04f,1.56f);
            }else if(s.id=="G05"){
                Part(oak,0,.55f,0,2.5f,.14f,1.16f);
                Crate(0,0,.62f,.81f,t-.62f,.53f);
                Crate(-.87f,.16f,.62f,.59f,.53f,.61f);
                for(int n=-1;n<=1;n+=2){
                    Part(iron,n*.86f,.34f,0,.12f,.13f,1.53f);
                    Part(wood,n*.86f,.46f,0,.18f,.19f,1.02f);
                    for(int side=-1;side<=1;side+=2){
                        bool broken=n==1&&side==-1;
                        float x=n*.86f,z=side*.7f,y=Base(x,z)+.34f;
                        for(int k=0;k<(broken?5:8);k++){
                            float a=k*Mathf.PI/4;
                            Part(iron,x+.315f*Mathf.Cos(a),y+.315f*Mathf.Sin(a),z,.05f,.27f,.09f,k*45);
                            if(k%2==0)Part(wood,x+.15f*Mathf.Cos(a),y+.15f*Mathf.Sin(a),z,.31f,.04f,.055f,k*45);
                        }
                        if(broken)Post(oak,x,z,.18f,.33f,.18f);
                    }
                }
            }else if(s.row==5){
                for(int k=0;k<3;k++)Part(oak,0,(t-.1f)*.5f,0,.59f,t+.06f,.4f,0,k*60);
                Part(wood,0,t-.025f,0,.67f,.05f,.51f);
            }else{
                // The pale cap gives the dark metal a continuous silhouette in grass.
                for(int n=-1;n<=1;n+=2)Post(oak,n*.53f,0,.14f,t-.06f,.56f);
                if(s.row!=3)Crate(0,0,.22f,1.1f,t-.29f,.54f);
                Part(wood,0,t-.035f,0,1.36f,.07f,.64f);
            }

            switch(s.id){
                case "T02":case "T04":case "T06":case "T13":
                    for(int k=0;k<5;k++){
                        float z=1+(k%3)*.23f;
                        Part(k%2==0?oak:wood,-.26f,Base(-.26f,z)+.09f+(k/3)*.19f,z,1.65f,.2f,.21f,0,s.id=="T04"?k*6:0);
                    }
                    if(s.id=="T02")Part(green,-.26f,Base(-.26f,1.1f)+.41f,1.1f,1.8f,.06f,.53f);
                    if(s.id=="T13")for(int k=0;k<5;k++)Part(iron,-.7f+k*.13f,Base(-.7f,1)+.44f,1,.04f,.08f,.24f,0,k*24);
                    if(s.id=="T06")Post(iron,-1.6f,1,.6f,1.18f,.45f);
                    if(s.id=="T04")Part(iron,-1.53f,Base(-1.53f,0)+.23f,0,.76f,.46f,.46f,0,23);
                    break;
                case "T03":case "T14":case "T16":
                    for(int k=0;k<9;k++){
                        float x=-1.3f+.66f*Mathf.Cos(k*.698f),z=1+.66f*Mathf.Sin(k*.698f);
                        float h=s.id=="T03"?.17f:.32f+.12f*(k%3);
                        Part(stone,x,Base(x,z)+h*.45f,z,.43f,h,.31f,0,k*40);
                    }
                    if(s.id=="T03")Chair(.9f,1);
                    break;
                case "T07":case "T09":case "T10":case "T11":
                    for(int n=-1;n<=1;n+=2){
                        Post(wood,n*.88f,1,.1f,1,.12f);
                        Post(wood,n*.88f,1.4f,.1f,1,.12f);
                    }
                    for(int k=0;k<3;k++)Part(k==1?oak:wood,0,1.04f+.08f*k,1.2f,2.35f,.08f,.46f,k==2&&s.id=="T07"?4:0);
                    if(s.id=="T09")for(int k=0;k<4;k++)Post(wood,k-.5f,2,.11f,2.4f,.11f);
                    if(s.id=="T10")Post(street13Blue,-1.55f,.5f,.57f,.82f,.55f);
                    break;
                case "T08":
                    Post(iron,-1,1,.83f,1.44f,.46f);
                    Part(stone,-1.58f,.72f,.47f,.83f,1.4f,.05f,0,-55);break;
                case "T15":
                    for(int k=0;k<3;k++)Post(wood,k*1.8f-1.8f,1,.17f,k==1?1.65f:1,.17f);
                    break;
                case "T17":
                    for(int k=0;k<2;k++)Crate(-1,1,Base(-1,1)+k*.48f,.77f,.48f,.6f);
                    break;
                case "T22":
                    Chair(-1,.94f);Chair(1,.94f);
                    Part(straw,.5f,t+.05f,.16f,.1f,.1f,.1f,0,22);break;
                case "G01":
                    for(int n=-1;n<=1;n+=2){
                        Post(oak,n*4,0,.2f,3,6);
                        Part(wood,n*2,3.48f,0,4.4f,.17f,6.4f,-n*14);
                        for(int k=-1;k<=1;k++)Post(wood,n*3.87f,k*2.9f,.17f,3,.17f);
                    }
                    Post(oak,0,3,8,3,.2f);
                    for(int k=0;k<3;k++)Post(straw,-2,1.9f-k*.87f,1.51f,k==0?1.38f:.73f,.85f);
                    break;
                case "G02":
                    Post(oak,-1.6f,.5f,.2f,2.3f,3);
                    Post(wood,0,2,3.4f,1.84f,.17f);
                    Part(oak,0,1.6f,.6f,3.7f,.15f,3.3f,-24);break;
                case "G03":case "G04":
                    for(int n=-1;n<=1;n+=2){
                        Post(oak,n*.43f,1,.11f,3.7f,.11f);
                        Post(wood,n*.43f,1.85f,.13f,3.7f,.13f);
                    }
                    for(int k=1;k<=10;k++)Part(wood,0,.34f*k,1,.86f,.065f,.09f);
                    Part(oak,0,3.77f,1.42f,1.6f,.14f,1.5f);
                    Part(wood,0,4,1.78f,1,.36f,.45f);
                    if(s.id=="G04")Post(oak,-1,1,.48f,.38f,.46f);
                    break;
                case "G07":
                    for(int k=-4;k<=4;k++)Post(k%2==0?green:oak,k*.31f,1,.22f,1.23f+.1f*(k%3),.17f);
                    break;
            }
            if(s.slot>=0){
                var offset=Quaternion.Inverse(turn)*new Vector3(s.box.x-p.x,0,p.y-s.box.y);
                float x=offset.x,z=offset.z,y=Arms29Ground(s.box)-floor;
                // Short skids bear on the slope even at the downhill corners.
                for(int n=-1;n<=1;n+=2){
                    float foot=x+n*.27f;
                    float baseY=Mathf.Min(Arms29Ground(Map(foot,z-.22f)),Arms29Ground(Map(foot,z+.22f)))-floor-.03f;
                    if(baseY<y)Part(oak,foot,(baseY+y)*.5f,z,.09f,y-baseY+.02f,.47f);
                }
                scene.boxTop=new Vector3(s.box.x,floor+y+.48f,-s.box.y);
                Part(green,x,y+.22f,z,.74f,.45f,.5f);
                Part(iron,x,y+.45f,z,.75f,.04f,.51f);
                for(int n=-1;n<=1;n+=2)Part(wood,x+n*.26f,y+.22f,z,.06f,.49f,.53f);
            }
            scene.set.Finish();scene.live=true;
            return true;
        }

        partial void Arms29PlacesLate(float dt){
            for(int j=0;j<arms29Nearby;j++){
                int i=arms29Near[j];
                ref readonly var s=ref arms29Sites[i];
                var scene=arms29Scenes[i];
                if(s.id=="G01")town.Arms29Published(solid8,WorldData.Cell(s.point));
                if(s.slot>=0){
                    bool closed=arms29Until[Arms29.PlaceCount+s.slot]<=arms29Played;
                    if(!scene.lidSet||closed!=scene.closed){
                        scene.lidSet=true;
                        scene.closed=closed;
                        var at=scene.boxTop+(closed?Vector3.up*.035f:scene.turn*new Vector3(0,.25f,.28f));
                        scene.lid.Put(street13BoxMesh,arms29Canvas,Matrix4x4.TRS(at,scene.turn*Quaternion.Euler(closed?0:85,0,0),new Vector3(.79f,.07f,.57f)),cast:true);
                        for(int k=-1;k<=1;k+=2)scene.lid.Put(street13BoxMesh,arms29Iron,
                            Matrix4x4.TRS(at+scene.turn*new Vector3(k*.26f,closed?.04f:0,closed?0:.04f),scene.turn,new Vector3(.05f,.015f,.05f)));
                        scene.lid.Finish();
                    }
                }
                float d=(player-scene.at).sqrMagnitude;
                bool show=d<=3600&&Arms29Available(i,Valley.Hour);
                if(show){
                    int row=s.row;
                    var at=scene.top+Vector3.up*(arms29Width[row]*.5f)-scene.turn*Vector3.right*arms29Centre[row];
                    Arms29ArtPut(scene.weapon,row,Matrix4x4.TRS(at,scene.turn*Quaternion.LookRotation(Vector3.right,Vector3.forward),Vector3.one),0,d>144);
                    float pulse=.75f+.45f*Mathf.Sin(Valley.Time*9);
                    scene.weapon.Put(knife20GlintMesh,knife20GlintMat,Matrix4x4.TRS(scene.top+Vector3.up*(arms29Width[row]+.015f),
                        Quaternion.Euler(Valley.Time*120,Valley.Time*180,0),Vector3.one*(.045f*pulse)),receive:false);
                    if(s.id=="G06")scene.weapon.Put(street13BoxMesh,knife20GlintMat,Matrix4x4.TRS(scene.top+new Vector3(-.54f,.04f,0),Quaternion.identity,new Vector3(.08f,.08f,.08f)));
                }
                if(show||scene.shown)scene.weapon.Finish();
                scene.shown=show;
            }
        }

        partial void Arms29PlacesDispose(){
            for(int i=0;i<arms29Scenes.Length;i++){
                arms29Scenes[i]?.Dispose();arms29Scenes[i]=null;
            }
            arms29Nearby=0;arms29NextScan=0;
            Destroy(arms29Oak);Destroy(arms29Iron);Destroy(arms29Canvas);Destroy(arms29Stone);Destroy(arms29Straw);
        }
    }
}
