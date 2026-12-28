using System.Collections.Generic;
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
            public Light lamp;          // the lantern of the raft and of the rails
            public Vector2 at;
            public Vector3 top,boxTop;
            public Quaternion turn;
            public bool live,hinted,closed,shown,lidSet;
            public void Hide(){
                set.Finish();weapon.Finish();lid.Finish();
                if(lamp)lamp.enabled=false;
                live=hinted=closed=shown=lidSet=false;
            }
            public void Dispose(){set.Dispose();weapon.Dispose();lid.Dispose();if(lamp)Destroy(lamp.gameObject);}
        }

        Material arms29Oak,arms29Iron,arms29Canvas,arms29Stone,arms29Straw,arms29Plank,arms29Tie,arms29Bark,arms29Glow;
        Mesh arms29Cube,arms29CrateMesh;
        Material arms29CrateSkin;

        // A box of length, height and depth one, every face with the whole picture: wood that shows its grain.
        static Mesh Arms29Cube(){
            var v=new List<Vector3>(24);var uv=new List<Vector2>(24);var t=new List<int>(36);
            for(int face=0;face<6;face++){
                Vector3 n=face<2?Vector3.right:face<4?Vector3.up:Vector3.forward;
                if(face%2==1)n=-n;
                var a=new Vector3(n.y,n.z,n.x);var b=Vector3.Cross(n,a);
                int at=v.Count;
                v.Add((n-a-b)*.5f);v.Add((n+a-b)*.5f);v.Add((n+a+b)*.5f);v.Add((n-a+b)*.5f);
                // The picture's length along the box's width.
                bool turned=Mathf.Abs(a.x)<.5f&&Mathf.Abs(b.x)>.5f;
                for(int k=0;k<4;k++){
                    float along=k==1||k==2?1:0,across=k>=2?1:0;
                    uv.Add(turned?new Vector2(across,along):new Vector2(along,across));
                }
                t.Add(at);t.Add(at+1);t.Add(at+2);t.Add(at);t.Add(at+2);t.Add(at+3);
            }
            var m=new Mesh{name="Arms29 board",vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return m;
        }
        static Material Arms29Grained(string picture,Color tint,float smooth){
            var m=Street13Paint(tint,smooth);
            var map=Resources.Load<Texture2D>(picture);
            if(m&&map){m.SetTexture("_BaseMap",map);m.SetTextureScale("_BaseMap",new Vector2(1,1));}
            return m;
        }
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
            // Where the hint says it is: on the hay, the seat of a stand, the ties, a bench or a stump.
            bool hay=s.id=="G01",seat=s.id=="G03"||s.id=="G04"||s.id=="T22",ties=s.id=="T06"||s.id=="G06",
                stump=s.row==5||s.id=="G07"||s.id=="T15",stone=s.id=="T14"||s.id=="T16"||s.id=="T03";
            if(hay||ties||stone)top=high+(ties?.46f:hay?.52f:.44f);
            else if(seat||stump)top=high+.55f;
            scene.at=p;scene.top=new Vector3(p.x,top,-p.y);
            if(!arms29Oak){
                arms29Oak=Arms29Grained("Rooms19/grain",new Color(.42f,.25f,.13f),.2f);
                arms29Plank=Arms29Grained("Rooms19/boards",new Color(.66f,.47f,.28f),.2f);
                arms29Tie=Arms29Grained("Rooms19/grain",new Color(.22f,.15f,.11f),.12f);
                arms29Bark=Arms29Grained("Bark",new Color(.75f,.66f,.55f),.08f);
                arms29Iron=Street13Paint(new Color(.19f,.21f,.22f),.55f);
                arms29Canvas=Arms29Grained("Rooms19/weave",new Color(.3f,.42f,.3f),.12f);
                arms29Stone=Arms29Grained("Rooms19/concrete",new Color(.62f,.6f,.55f),.1f);
                arms29Straw=Arms29Grained("Rooms19/weave",new Color(.95f,.76f,.34f),.08f);
                arms29Glow=Street13Paint(new Color(1,.72f,.32f),.4f);
                if(arms29Glow){arms29Glow.EnableKeyword("_EMISSION");arms29Glow.SetColor("_EmissionColor",new Color(3.2f,2,0.8f));}
                arms29Cube=Arms29Cube();
                var model=Resources.Load<GameObject>("Props29/Crate/Crate");
                if(model){
                    var part=model.GetComponentInChildren<MeshFilter>();
                    arms29CrateMesh=part.sharedMesh;arms29CrateSkin=Resources.Load<Material>("Props29/Crate/Crate");
                }
            }
            var oak=arms29Oak;var plank=arms29Plank;var iron=arms29Iron;var bark=arms29Bark;
            var green=arms29Canvas;var straw=arms29Straw;var tie=arms29Tie;var rock=arms29Stone;
            void Part(Material m,float x,float y,float z,float w,float h,float d,float tilt=0,float yaw=0){
                scene.set.Put(arms29Cube,m,Matrix4x4.TRS(new Vector3(p.x,floor,-p.y)+turn*new Vector3(x,y,z),
                    turn*Quaternion.Euler(0,yaw,tilt),new Vector3(w,h,d)),cast:true);
            }
            float Base(float x,float z)=>s.raft?0:Arms29Ground(Map(x,z))-floor;
            void Post(Material m,float x,float z,float w,float end,float d){
                float start=Base(x,z)-.07f;
                Part(m,x,(start+end)*.5f,z,w,end-start,d);
            }
            // The town's own crate, at the size asked for; its foot at y.
            void Crate(float x,float z,float y,float w,float h,float d){
                if(!arms29CrateMesh){Part(oak,x,y+h*.5f,z,w,h,d);return;}
                var box=arms29CrateMesh.bounds;
                var size=new Vector3(w/box.size.x,h/box.size.y,d/box.size.z);
                var foot=new Vector3(p.x,floor,-p.y)+turn*new Vector3(x,y,z);
                scene.set.Put(arms29CrateMesh,arms29CrateSkin,Matrix4x4.TRS(foot,turn,size)*
                    Matrix4x4.Translate(-new Vector3(box.center.x,box.min.y,box.center.z)),cast:true);
            }
            // A round stick from corners of boxes: three of them turned about its own length.
            void Log(float x,float y,float z,float length,float thick,float yaw,float tilt){
                var at=new Vector3(p.x,floor,-p.y)+turn*new Vector3(x,y,z);
                var way=turn*Quaternion.Euler(0,yaw,tilt);
                for(int k=0;k<3;k++)scene.set.Put(arms29Cube,bark,
                    Matrix4x4.TRS(at,way*Quaternion.Euler(k*60,0,0),new Vector3(length,thick,thick*.56f)),cast:true);
            }
            void Bale(float x,float y,float z,float yaw){
                Part(straw,x,y+.22f,z,1.05f,.44f,.55f,0,yaw);
                for(int n=-1;n<=1;n+=2)Part(oak,x+n*.28f,y+.22f,z,.02f,.455f,.565f,0,yaw);
            }
            void Lantern(float x,float y,float z){
                Part(arms29Glow,x,y+.11f,z,.09f,.14f,.09f);
                Part(iron,x,y+.02f,z,.14f,.04f,.14f);Part(iron,x,y+.2f,z,.14f,.035f,.14f);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)Part(iron,x+a*.055f,y+.11f,z+b*.055f,.012f,.18f,.012f);
                Part(iron,x,y+.25f,z,.07f,.05f,.012f);
                if(!scene.lamp){
                    scene.lamp=new GameObject("Arms29 lantern").AddComponent<Light>();
                    scene.lamp.transform.SetParent(transform,false);
                    scene.lamp.type=LightType.Point;scene.lamp.color=new Color(1,.7f,.36f);
                    scene.lamp.range=5;scene.lamp.intensity=4;scene.lamp.shadows=LightShadows.None;
                }
                scene.lamp.transform.position=new Vector3(p.x,floor,-p.y)+turn*new Vector3(x,y+.3f,z);
                scene.lamp.enabled=true;
            }
            float t=top-floor;
            if(s.raft){
                for(int k=-3;k<=3;k++)Part(k%2==0?oak:plank,0,.06f,k*.22f,2.35f,.25f,.215f);
                Crate(0,0,.185f,1.34f,t-.185f,.69f);
                for(int n=-1;n<=1;n+=2)Part(straw,n*.57f,.19f,0,.05f,.04f,1.56f);
                Lantern(.95f,.19f,-.5f);
            }else if(s.id=="G05"){
                Part(oak,0,.55f,0,2.5f,.14f,1.16f);
                Crate(0,0,.62f,.81f,t-.62f,.53f);
                Crate(-.87f,.16f,.62f,.59f,.53f,.61f);
                for(int n=-1;n<=1;n+=2){
                    Part(iron,n*.86f,.34f,0,.12f,.13f,1.53f);
                    Part(plank,n*.86f,.46f,0,.18f,.19f,1.02f);
                    for(int side=-1;side<=1;side+=2){
                        bool broken=n==1&&side==-1;
                        float x=n*.86f,z=side*.7f,y=Base(x,z)+.34f;
                        for(int k=0;k<(broken?5:8);k++){
                            float a=k*Mathf.PI/4;
                            Part(iron,x+.315f*Mathf.Cos(a),y+.315f*Mathf.Sin(a),z,.05f,.27f,.09f,k*45);
                            if(k%2==0)Part(oak,x+.15f*Mathf.Cos(a),y+.15f*Mathf.Sin(a),z,.31f,.04f,.055f,k*45);
                        }
                        if(broken)Post(oak,x,z,.18f,.33f,.18f);
                    }
                }
            }else if(hay){
                // Bales against one another, the gun across the lowest.
                Bale(0,Base(0,0),0,0);Bale(-.28f,Base(0,.56f),.56f,4);Bale(.55f,Base(.55f,.56f),.56f,-7);
                Bale(.1f,Base(0,.56f)+.44f,.57f,2);
                for(int k=0;k<14;k++){
                    float x=-1+(k*37%20)*.1f,z=-.5f-(k*53%9)*.07f;
                    Part(straw,x,Base(x,z)+.012f,z,.26f,.012f,.02f,0,k*49);
                }
            }else if(seat){
                // The seat of a hunter's stand, its back and its ladder.
                for(int a=-1;a<=1;a+=2){Post(oak,a*.6f,-.18f,.1f,t-.05f,.1f);Post(oak,a*.6f,.22f,.1f,t+.7f,.1f);}
                for(int k=-1;k<=1;k++)Part(plank,0,t-.03f,k*.15f,1.4f,.05f,.14f);
                for(int k=1;k<=2;k++)Part(plank,0,t+.22f*k+.12f,.26f,1.4f,.13f,.04f);
                if(s.id!="T22"){
                    for(int a=-1;a<=1;a+=2){Post(bark,a*.43f,1.05f,.09f,2.6f,.09f);}
                    for(int k=1;k<=7;k++)Part(oak,0,Base(0,1.05f)+.34f*k,1.05f,.95f,.06f,.08f);
                }
            }else if(ties){
                // Old sleepers, two courses crossed.
                for(int k=-1;k<=1;k++)Part(tie,k*.55f,Base(k*.55f,0)+.11f,0,.24f,.22f,1.5f,0,k*5);
                for(int k=-1;k<=1;k+=2)Part(tie,0,t-.1f,k*.16f,2.1f,.2f,.27f,0,k*2);
                for(int k=0;k<5;k++)Part(iron,-.8f+k*.39f,t+.02f,.24f,.035f,.07f,.035f,0,k*31);
                if(s.id=="G06")Lantern(-.85f,t,.12f);
            }else if(stone){
                for(int k=-1;k<=1;k++)Part(rock,k*.5f,Base(k*.5f,0)+(t-Base(k*.5f,0))*.5f-.02f,0,.48f,t-Base(k*.5f,0),.6f,0,k*7);
            }else if(stump){
                for(int k=0;k<4;k++)Part(bark,0,(t-.1f)*.5f,0,.52f,t+.06f,.36f,0,k*45);
                Part(plank,0,t-.025f,0,.66f,.05f,.48f,0,12);
            }else{
                // A joiner's bench: a thick top on four legs, a shelf under it.
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)Post(oak,a*.6f,b*.23f,.09f,t-.08f,.09f);
                Part(plank,0,t-.045f,0,1.5f,.09f,.66f);
                Part(oak,0,t-.14f,0,1.34f,.1f,.56f);
                Part(plank,0,.3f,0,1.3f,.04f,.5f);
                if(s.row>=Arms29.FirstGun||s.row==3)Crate(-.34f,0,.32f,.45f,.32f,.4f);
            }

            switch(s.id){
                case "T02":case "T04":case "T13":
                    for(int k=0;k<6;k++){
                        float z=.85f+(k%3)*.2f;
                        Log(-.26f,Base(-.26f,z)+.09f+(k/3)*.17f,z,1.5f,.19f,s.id=="T04"?k*6:0,0);
                    }
                    if(s.id=="T02")Part(green,-.26f,Base(-.26f,1.05f)+.38f,1.05f,1.7f,.04f,.55f);
                    if(s.id=="T13")for(int k=0;k<5;k++)Part(iron,-.7f+k*.13f,Base(-.7f,1)+.44f,1,.04f,.08f,.24f,0,k*24);
                    break;
                case "T03":
                    for(int k=0;k<9;k++){
                        float x=-1.3f+.5f*Mathf.Cos(k*.698f),z=1+.5f*Mathf.Sin(k*.698f);
                        Part(rock,x,Base(x,z)+.07f,z,.3f,.17f,.22f,0,k*40);
                    }
                    for(int k=0;k<3;k++)Log(-1.3f,Base(-1.3f,1)+.08f+k*.03f,1,.62f,.09f,k*60,0);
                    break;
                case "T07":case "T09":case "T10":case "T11":
                    for(int k=0;k<3;k++)Part(plank,0,Base(0,1.2f)+.05f+.07f*k,1.2f,2.35f,.06f,.46f,0,k*3);
                    if(s.id=="T09"){
                        for(int k=0;k<4;k++)Post(plank,k-.5f,2,.11f,2.4f,.11f);
                        Part(plank,1,2.4f,2,3.1f,.11f,.11f);
                    }
                    break;
                case "T08":
                    Post(iron,-1.2f,.4f,.83f,1.44f,.46f);
                    Part(iron,-1.98f,.72f,-.02f,.06f,1.4f,.8f,0,-35);break;
                case "T15":
                    for(int k=0;k<3;k++)Post(bark,k*1.8f-1.8f,1,.17f,k==1?1.65f:1,.17f);
                    break;
                case "T17":
                    Crate(-1.2f,.6f,Base(-1.2f,.6f),.7f,.5f,.6f);Crate(-1.2f,.6f,Base(-1.2f,.6f)+.5f,.62f,.45f,.55f);
                    break;
                case "T22":
                    Part(straw,.45f,t+.05f,.1f,.1f,.1f,.1f,0,22);break;
                case "G01":
                    for(int n=-1;n<=1;n+=2){
                        Post(plank,n*4,0,.2f,3,6);
                        Part(oak,n*2,3.48f,0,4.4f,.17f,6.4f,-n*14);
                        for(int k=-1;k<=1;k++)Post(oak,n*3.87f,k*2.9f,.17f,3,.17f);
                    }
                    Post(plank,0,3,8,3,.2f);
                    break;
                case "G02":
                    Post(plank,-1.6f,.5f,.2f,2.3f,3);
                    Post(oak,0,2,3.4f,1.84f,.17f);
                    Part(oak,0,1.6f,.6f,3.7f,.15f,3.3f,-24);
                    Crate(1.1f,.7f,Base(1.1f,.7f),.6f,.5f,.6f);break;
                case "G07":
                    // Branches leaning into one another: a blind.
                    for(int k=-6;k<=6;k++){
                        float x=k*.19f,z=.75f+.08f*(k&1);
                        Log(x,Base(x,z)+.55f,z,1.35f+.1f*(k%3),.06f,0,90+(k%2==0?17:-13));
                    }
                    Log(0,Base(0,.75f)+.8f,.72f,2.6f,.08f,0,2);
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
                for(int n=-1;n<=1;n+=2)Part(plank,x+n*.26f,y+.22f,z,.06f,.49f,.53f);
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
                    Arms29Put(scene.weapon,row,Matrix4x4.TRS(at,scene.turn*Quaternion.LookRotation(Vector3.right,Vector3.forward),Vector3.one),0,d>144);
                    float pulse=.75f+.45f*Mathf.Sin(Valley.Time*9);
                    scene.weapon.Put(knife20GlintMesh,knife20GlintMat,Matrix4x4.TRS(scene.top+Vector3.up*(arms29Width[row]+.015f),
                        Quaternion.Euler(Valley.Time*120,Valley.Time*180,0),Vector3.one*(.045f*pulse)),receive:false);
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
            Destroy(arms29Plank);Destroy(arms29Tie);Destroy(arms29Bark);Destroy(arms29Glow);Destroy(arms29Cube);
        }
    }
}
