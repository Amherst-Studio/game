using System.Globalization;
using UnityEngine;

// Forty hidden finds in five sets of eight, placed from roads, water, campus and houses.
namespace Amherst
{
    public sealed partial class Side15Host
    {
        const int Side15FindCount=40;
        static readonly string[] Side15SetName={"Parks","Roofs","Ponds","Campus corners","Overlooks"};
        static readonly int[] Side15SetPay={80,120,100,140,160};

        readonly Vector2[] side15FindAt=new Vector2[Side15FindCount];
        readonly float[] side15FindLift=new float[Side15FindCount];
        readonly byte[] side15FindSet=new byte[Side15FindCount];
        bool side15FindsReady;
        float side15FindSpin;
        int side15FindNear=-1;

        // Keep the slot with its building even when that block has streamed out.
        string Roof126Save(){
            var fields=new string[24];
            for(int i=0;i<8;i++){
                var at=side15FindAt[8+i];
                fields[i*3]=at.x.ToString("R",CultureInfo.InvariantCulture);
                fields[i*3+1]=at.y.ToString("R",CultureInfo.InvariantCulture);
                fields[i*3+2]=side15FindLift[8+i].ToString("R",CultureInfo.InvariantCulture);
            }
            return string.Join(",",fields);
        }
        void Roof126Load(string saved){
            var fields=saved.Split(',');
            if(fields.Length!=24)return;
            var values=new float[24];
            for(int i=0;i<values.Length;i++)
                if(!float.TryParse(fields[i],NumberStyles.Float,CultureInfo.InvariantCulture,out values[i])||
                    !float.IsFinite(values[i])||i%3==2&&values[i]<=0)return;
            for(int i=0;i<8;i++){
                side15FindAt[8+i]=new Vector2(values[i*3],values[i*3+1]);
                side15FindLift[8+i]=values[i*3+2];
            }
        }

        void Side15FindsStart(Homecoming game){
            Side15PlaceFinds(game);
        }

        void Side15PlaceFinds(Homecoming game){
            var data=game.TownData;
            bool roofs=side15FindLift[8]>0;
            for(int i=0;i<Side15FindCount;i++){
                side15FindSet[i]=(byte)(i/8);
                if(roofs&&side15FindSet[i]==1)continue;
                side15FindLift[i]=1.1f;
                side15FindAt[i]=new Vector2(i*17,-i*13);
            }
            if(data==null){side15FindsReady=true;return;}
            Side15FillParks(game,data);
            if(!roofs)Side15FillRoofs(game,data);
            Side15FillPonds(data);
            Side15FillCampus(game,data);
            Side15FillOverlooks(data);
            side15FindsReady=true;
        }

        void Side15FillParks(Homecoming game,WorldData data){
            int got=0;
            for(int k=0;k<240&&got<8;k++){
                float ang=Valley.Hash01(k,401)*Mathf.PI*2;
                float rad=80+Valley.Hash01(k,409)*900;
                var p=new Vector2(Mathf.Sin(ang)*rad,Mathf.Cos(ang)*rad*-1+200);
                if(game.TownView!=null&&game.Side15Resident(p)){
                    if(game.GroundKind(p,false)!=Valley.Ground.Grass&&game.GroundKind(p,false)!=Valley.Ground.Forest)continue;
                    if(game.TownView.InBuilding(p))continue;
                    if(game.RoadNear(p,out var parkRoad)&&parkRoad.distance<parkRoad.width+3)continue;
                }else{
                    if(game.RoadNear(p,out var road)&&road.distance<road.width+4)continue;
                }
                if(!Side15FindFar(0,got,p,40))continue;
                side15FindAt[got]=p;side15FindLift[got]=1.05f;got++;
            }
            Side15FindFallback(data,0,got,new Vector2(-200,-600));
        }

        void Side15FillRoofs(Homecoming game,WorldData data){
            int got=0;
            var town=game.TownView;
            if(town!=null){
                for(int cx=-8;cx<=8&&got<8;cx++)for(int cz=-10;cz<=8&&got<8;cz++){
                    var cell=new Vector2Int(cx,cz);
                    var houses=town.Houses(cell);
                    if(houses==null)continue;
                    for(int h=0;h<houses.Count&&got<8;h++){
                        var house=houses[h];
                        if(house==null)continue;
                        var p=house.center;
                        if(!Side15FindFar(8,got,p,35))continue;
                        side15FindAt[8+got]=p;
                        side15FindLift[8+got]=4.6f;
                        got++;
                    }
                }
            }
            // Houses stream in later; seed from road-side points until a roof is known.
            Side15FindFallback(data,8,got,new Vector2(-380,1560));
            for(int i=0;i<8;i++)if(side15FindLift[8+i]<2)side15FindLift[8+i]=3.8f;
        }

        void Side15FillPonds(WorldData data){
            int got=0;
            if(data.lakes!=null){
                for(int k=0;k<300&&got<8;k++){
                    float x=-1800+Valley.Hash01(k,521)*2200;
                    float y=-3600+Valley.Hash01(k,523)*1800;
                    var p=new Vector2(x,y);
                    float d=data.lakes.Distance(p);
                    if(d<-2||d>14)continue;
                    if(!Side15FindFar(16,got,p,50))continue;
                    side15FindAt[16+got]=p;side15FindLift[16+got]=1.2f;got++;
                }
            }
            Side15FindFallback(data,16,got,new Vector2(-355,-2857));
        }

        void Side15FillCampus(Homecoming game,WorldData data){
            int got=0;
            var home=new Vector2(-1155,83);
            for(int k=0;k<200&&got<8;k++){
                var p=home+new Vector2((Valley.Hash01(k,601)-.5f)*700,(Valley.Hash01(k,607)-.5f)*700);
                if(game.DistrictOf(p)!=Valley.District.Campus)continue;
                if(data.roads!=null){
                    bool corner=false;
                    int step=Mathf.Max(1,data.roads.Length/80);
                    for(int r=k%step;r<data.roads.Length&&!corner;r+=step){
                        var road=data.roads[r];
                        if(road==null||road.points==null||road.points.Length<3)continue;
                        for(int i=1;i<road.points.Length-1;i++){
                            if((road.points[i]-p).sqrMagnitude>55*55)continue;
                            float a=WorldData.Heading(road.points[i]-road.points[i-1]);
                            float b=WorldData.Heading(road.points[i+1]-road.points[i]);
                            if(Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,b*Mathf.Rad2Deg))>28){p=road.points[i];corner=true;break;}
                        }
                    }
                    if(!corner)continue;
                }
                if(!Side15FindFar(24,got,p,40))continue;
                side15FindAt[24+got]=p;side15FindLift[24+got]=1.15f;got++;
            }
            Side15FindFallback(data,24,got,home);
        }

        void Side15FillOverlooks(WorldData data){
            int got=0;
            for(int k=0;k<180&&got<8;k++){
                int r=data.roads==null||data.roads.Length==0?0:Valley.HashInt(k+70,data.roads.Length);
                if(data.roads==null||data.roads.Length==0)break;
                var road=data.roads[r];
                if(road==null||road.points==null||road.points.Length<2)continue;
                var p=road.points[Valley.HashInt(k+3,road.points.Length)];
                float h=data.Height(p);
                float away=data.Height(p+new Vector2(18,0));
                if(h-away<1.4f&&h<40)continue;
                if(!Side15FindFar(32,got,p,55))continue;
                side15FindAt[32+got]=p;side15FindLift[32+got]=1.3f;got++;
            }
            Side15FindFallback(data,32,got,new Vector2(662,-1016));
        }

        bool Side15FindFar(int baseIndex,int got,Vector2 p,float gap){
            for(int i=0;i<got;i++)if((side15FindAt[baseIndex+i]-p).sqrMagnitude<gap*gap)return false;
            for(int i=0;i<baseIndex;i++)if((side15FindAt[i]-p).sqrMagnitude<25*25)return false;
            return true;
        }

        void Side15FindFallback(WorldData data,int baseIndex,int got,Vector2 home){
            int salt=baseIndex+3;
            while(got<8&&salt<60){
                Vector2 p=home;
                if(data.roads!=null&&data.roads.Length>0){
                    var road=data.roads[Valley.HashInt(salt*11+baseIndex,data.roads.Length)];
                    if(road!=null&&road.points!=null&&road.points.Length>0)
                        p=road.points[Valley.HashInt(salt,road.points.Length)];
                }
                p+=new Vector2((Valley.Hash01(salt,baseIndex)-.5f)*30,(Valley.Hash01(salt,baseIndex+2)-.5f)*30);
                salt++;
                if(!Side15FindFar(baseIndex,got,p,20))continue;
                side15FindAt[baseIndex+got]=p;
                got++;
            }
        }

        void Side15FindsTick(Homecoming game,float dt){
            if(!side15FindsReady)return;
            side15FindSpin+= (Valley.Paused?Valley.RealDt:dt)*70;
            // Roofs: if houses were not resident at start, claim them as cells appear.
            if(game.TownView!=null)Side15FindsCatchRoofs(game);
            var me=game.Side15Player;
            side15FindNear=-1;
            for(int i=0;i<Side15FindCount;i++){
                if(side15FindBit[i]!=0)continue;
                float reach=side15FindSet[i]==1?7.2f:game.Side15Walking?2.6f:3.6f;
                float dx=me.x-side15FindAt[i].x,dy=me.y-side15FindAt[i].y;
                if(dx*dx+dy*dy>reach*reach)continue;
                // Roof finds sit high; still collected from the ground beside the house.
                side15FindNear=i;
                Side15CollectFind(game,i);
                break;
            }
        }

        void Side15FindsCatchRoofs(Homecoming game){
            int have=0;
            for(int i=0;i<8;i++)if(side15FindBit[8+i]!=0||side15FindLift[8+i]>4.2f)have++;
            if(have>=8)return;
            var town=game.TownView;
            var cell=WorldData.Cell(game.Side15Player);
            for(int ox=-1;ox<=1;ox++)for(int oz=-1;oz<=1;oz++){
                var houses=town.Houses(cell+new Vector2Int(ox,oz));
                if(houses==null)continue;
                for(int h=0;h<houses.Count;h++){
                    var house=houses[h];
                    if(house==null)continue;
                    int slot=-1;
                    for(int i=0;i<8;i++)if(side15FindBit[8+i]==0&&side15FindLift[8+i]<4.2f){slot=i;break;}
                    if(slot<0)return;
                    bool used=false;
                    for(int i=0;i<8;i++)if((side15FindAt[8+i]-house.center).sqrMagnitude<20*20)used=true;
                    if(used)continue;
                    side15FindAt[8+slot]=house.center;
                    side15FindLift[8+slot]=4.6f;
                }
            }
        }

        void Side15CollectFind(Homecoming game,int i){
            side15FindBit[i]=1;
            side15FindsFound=Side15Count(side15FindBit);
            Homecoming.Ui76("step");
            int set=side15FindSet[i];
            int have=0;
            for(int k=0;k<8;k++)if(side15FindBit[set*8+k]!=0)have++;
            game.Side15Tell(Side15SetName[set]+"  "+have+" / 8");
            if(have>=8&&side15SetPaid[set]==0){
                side15SetPaid[set]=1;
                int pay=Side15SetPay[set];
                Side15Pay(game,pay,"finds");
                game.Side15Tell(Side15SetName[set]+" complete   $"+pay);
            }
        }

        readonly Mesh[,] finds32=new Mesh[5,2];

        void LoadFinds32(){
            if(Valley.Headless)return;
            const string folder="Props32Races/";
            var source=Resources.Load<Material>(folder+"Finds");
            side15Glow=Valley.NewMaterial("LitEmissive");
            if(!source||!side15Glow){
                Debug.LogError("Missing hidden find material");
                return;
            }
            side15Glow.CopyPropertiesFromMaterial(source);
            LitGlow.Set(side15Glow,new Color(1,.69f,.32f)*1950);
            string[] names={"Lunchbox","Vane","Decoy","Handbell","Spyglass"};
            for(int i=0;i<names.Length;i++){
                string name=names[i];
                foreach(var mesh in Resources.LoadAll<Mesh>(folder+name)){
                    if(mesh.name==name+"_LOD0")finds32[i,0]=mesh;
                    if(mesh.name==name+"_LOD1")finds32[i,1]=mesh;
                }
                if(!finds32[i,0]||!finds32[i,1])Debug.LogError("Missing find "+name);
            }
        }

        void DrawFind32(int set,Vector3 at,Quaternion turn,bool far){
            var mesh=finds32[set,far?1:0];
            if(!mesh||!side15Glow)return;
            // The authored origin is the foot. Spin about the pickup center as before.
            Side15Put(mesh,side15Glow,Matrix4x4.TRS(at-turn*mesh.bounds.center,turn,Vector3.one));
        }

        void Side15DrawFinds(){
            if(!side15FindsReady||side15Game==null||side15Game.TownData==null)return;
            var data=side15Game.TownData;
            var me=Valley.PlayerMap;
#if AMHERST_TESTS
            if(find32Preview>=0){
                DrawFind32(find32Preview,Find32PreviewPoint(),Quaternion.Euler(0,155,0),false);
                return;
            }
#endif
            for(int i=0;i<Side15FindCount;i++){
                if(side15FindBit[i]!=0)continue;
                if((side15FindAt[i]-me).sqrMagnitude>90*90)continue;
                var at=data.World(side15FindAt[i],side15FindLift[i]+Mathf.Sin(Valley.Time*2.2f+i)*.08f);
                if(!Valley.Visible(at,2))continue;
                var rot=Quaternion.Euler(18,side15FindSpin+i*17,12);
                DrawFind32(side15FindSet[i],at,rot,(side15FindAt[i]-me).sqrMagnitude>16*16);
            }
        }
    }
}
