using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    // These records travel with the near page. Only its reader writes them before
    // publication, only the main thread afterwards. No Unity objects on the reader.
    internal enum FrontKind22 { Flue, Window, Porch, Flag, Workshop, Drive, Laundry, Rake, Hose, Shop, Banner, Board, Table, Vent }
    internal struct FrontSite22 {
        internal FrontKind22 kind;
        internal Vector3 at,face;
        internal float roll,width,height,close;
        internal byte rank;
        // Presentation state. The window and shop schedules themselves are stateless.
        internal bool shown;
        internal float glow,hold,flip;
        internal Vector3 normal;
        internal byte attempt;
        // Retained until this near page leaves. A shop has a board, four
        // digits and a turning word. Other sites need at most two pieces.
        internal Props22.Slot main,second,tens,ones,minute,word;
        internal float drawnScale,drawnFade,drawnFlip;
        internal void Hide(){
            if(drawnScale==0)return;
            main?.Show(false);second?.Show(false);tens?.Show(false);
            ones?.Show(false);minute?.Show(false);word?.Show(false);
            drawnScale=0;
        }
        internal bool Ground=>kind==FrontKind22.Drive||kind==FrontKind22.Laundry||kind==FrontKind22.Rake||
                              kind==FrontKind22.Hose||kind==FrontKind22.Board||kind==FrontKind22.Table;
        internal bool Open(float hour)=>hour>=7&&hour<close;
        internal bool Home(float hour)=>hour<6.4f+roll*2.3f||hour>=16.1f+roll*2.7f;
        internal Vector2 Map=>new Vector2(at.x,-at.z);
        // Fabric readers run off-thread. Only the main thread disables and logs.
        internal static readonly bool Enabled=!Valley.Classic;
        internal static Exception failure;
        internal static bool Reading=>Enabled&&System.Threading.Volatile.Read(ref failure)==null;
        internal static void Fail(Exception error)=>System.Threading.Interlocked.CompareExchange(ref failure,error,null);
    }

    sealed partial class FabricBuilt {
        internal List<FrontSite22> fronts22;
        internal void AddFront22(FrontKind22 kind,Vector3 at,Vector3 face,float roll,float width=1,float height=1,float close=0,byte rank=0){
            (fronts22??=new List<FrontSite22>(64)).Add(new FrontSite22{
                kind=kind,at=at,face=face,roll=roll,width=width,height=height,close=close,rank=rank});
        }
    }

    sealed partial class FabricReader {
        // Called before HomePiece, so homeDoors identifies precisely the same first
        // door as NightHomes. Kit +X is right when looking IN, -Z is out.
        void FrontKit22(FabricBuilt built,FabricKit kit,int building,float[] datum,in Matrix4x4 pose){
            float ground=datum[building];
            string name=kit.name;
            bool door=name.StartsWith("door_",StringComparison.Ordinal);
            bool window=name.StartsWith("win_dh_",StringComparison.Ordinal)&&name!="win_dh_pair";
            bool garage=name=="garage_one"||name=="garage_two";
            bool chimney=name=="chimney_brick"||name=="chimney_wide"||name=="chimney_metal";
            if(!door&&!window&&!garage&&!chimney&&name!="storefront_door")return;
            Vector3 foot=pose.GetColumn(3),right=pose.GetColumn(0),face=pose.MultiplyVector(Vector3.back).normalized;
            var cell=built.cell;
            float pick=Valley.Hash01(foot.x,foot.z,220);
            float house=Valley.Hash01(cell.x*7919+cell.y*104729,building+222);
            float width=kit.width*right.magnitude,height=kit.height*pose.m11;
            if(chimney){
                if(house>.58f)return;
                var mouth=name=="chimney_wide"?new Vector3(.30f,1.82f,0):Vector3.up*(name=="chimney_metal"?1.35f:1.90f);
                built.AddFront22(FrontKind22.Flue,pose.MultiplyPoint3x4(mouth),face,pick);
            }else if(window){
                if(pick>.32f||height<.85f||foot.y-ground>4.9f)return;
                var centre=foot+Vector3.up*(height*.5f);
                var local=centre-new Vector3(cell.x*144+72,0,-(cell.y*144+72));
                byte rank=HomeHours.Rank(HomeHouse(cell,building),HomeWindow(cell,local,centre.y-ground));
                // Keep light within the lower sash. Both LODs have glass no
                // farther out than 55 mm. Stay inside the rails and stiles.
                built.AddFront22(FrontKind22.Window,foot+face*.059f+Vector3.up*(height*.25f),face,
                    Valley.Hash01(foot.x,foot.z,221),width*.82f,height*.39f,rank:rank);
            }else if(door){
                if(foot.y-ground>=2.6f||homeDoors.Contains(building))return;
                var lamp=foot+right.normalized*(width*.5f+.24f)+Vector3.up*2.02f+face*.16f;
                built.AddFront22(FrontKind22.Porch,lamp,face,pick,rank:(byte)(Valley.Hash01(cell.x*31+cell.y*977,building+11)*255));
                if(name=="door_patio")return;
                if(Valley.Hash01(foot.x,foot.z,224)<.21f)built.AddFront22(FrontKind22.Flag,foot-right.normalized*(width*.5f+.29f)+Vector3.up*2.27f,face,pick);
                if(house<.84f){
                    var kind=house<.23f?FrontKind22.Laundry:house<.59f?FrontKind22.Rake:FrontKind22.Hose;
                    built.AddFront22(kind,foot,face,pick);
                }
            }else if(garage){
                FrontGarage22(built,foot,face,width,height,house);
            }else{
                FrontShop22(ref built.fronts22,pose.MultiplyPoint3x4(new Vector3(.45f,1.58f,-.047f)),face,22,false,
                    Mathf.Min(right.magnitude,pose.m11),foot+Vector3.up*(height-.1f));
            }
        }

        static void FrontGarage22(FabricBuilt built,Vector3 foot,Vector3 face,float width,float height,float house){
            // Some pages contain both a flat door and the matching detailed kit.
            if(built.fronts22!=null)foreach(var s in built.fronts22)
                if((s.kind==FrontKind22.Workshop||s.kind==FrontKind22.Drive)&&(s.at-foot).sqrMagnitude<.09f)return;
            float pick=Valley.Hash01(foot.x,foot.z,220);
            if(house<.34f)built.AddFront22(FrontKind22.Workshop,foot,face,pick,width,height);
            else if(house<.91f)built.AddFront22(FrontKind22.Drive,foot,face,pick,width);
        }

        // Later town exports fold these pieces into the shell. Read their
        // original face runs once here, before grouping by paint loses them.
        // pack.py winds a quad as BL, TR, BR, BL, TL, TR.
        void FrontShell22(FabricBuilt built,int slot,int building,float ground,int first,int count){
            bool paint=set.slots[slot]=="paint";
            if(!paint&&set.slots[slot]!="metal")return;
            var v=built.vertices;var ix=built.indices;
            var cell=built.cell;
            var origin=new Vector3(cell.x*144+72,0,-(cell.y*144+72));
            float house=Valley.Hash01(cell.x*7919+cell.y*104729,building+222);
            for(int t=first;t+5<first+count;t+=3){
                if(ix[t]!=ix[t+3]||ix[t+1]!=ix[t+5])continue;
                var a=v[(int)ix[t]];
                var b=v[(int)ix[t+1]].position;
                int up=(sbyte)(a.normal>>8);
                if(up==127&&house<.58f&&a.position.y-ground>4){
                    // detail.chimney emits either a 23 cm dark throat, 7 cm
                    // below the lip, or an 18 cm metal top.
                    var c=set.palette[FabricVertex.Colour(a.at)];
                    int rgb=c.r<<16|c.g<<8|c.b;
                    if(rgb!=(paint?0x2a2725:0x77797c)||Mathf.Abs((b-a.position).magnitude-(paint?.32527f:.25456f))>.015f)continue;
                    var at=origin+(a.position+b)*.5f+Vector3.up*(paint?.07f:0);
                    built.AddFront22(FrontKind22.Flue,at,Vector3.forward,Valley.Hash01(at.x,at.z,220));
                    continue;
                }
                // walls.garage emits the casing immediately before the door.
                // Check both rectangles including the common threshold.
                if(!paint||up!=0||t<first+6||Mathf.Abs(a.position.y-ground)>1.6f)continue;
                float height=b.y-a.position.y;
                if(height<1.77f||height>2.12f||ix[t-6]!=ix[t-3]||ix[t-5]!=ix[t-1])continue;
                var br=v[(int)ix[t+2]].position;
                float width=(br-a.position).magnitude;
                if(!(width>=2.19f&&width<=2.47f||width>=4.39f&&width<=4.92f)||Mathf.Abs(br.y-a.position.y)>.01f)continue;
                var frame=v[(int)ix[t-6]];
                var far=v[(int)ix[t-4]].position;
                if(frame.normal!=a.normal||Mathf.Abs(v[(int)ix[t-5]].position.y-b.y-.09f)>.012f||
                    Mathf.Abs((far-frame.position).magnitude-width-.18f)>.016f||
                    (frame.position+far-a.position-br).sqrMagnitude>.0016f)continue;
                // The older kits also leave two flat rectangles behind them.
                // Only a shell door has detail.garage_door's 11 cm header.
                bool lintel=false;
                for(int j=t+42;j<=t+180&&j+5<first+count;j+=3){
                    var low=v[(int)ix[j]].position;
                    if(Mathf.Abs(low.y-b.y)>.01f)continue;
                    var edge=v[(int)ix[j+1]].position-low;
                    if(Mathf.Abs(edge.y-.11f)>.01f)continue;
                    edge.y=0;
                    if(Mathf.Abs(edge.magnitude-width)<.017f){lintel=true;break;}
                }
                if(!lintel)continue;
                var face=new Vector3((sbyte)a.normal,0,(sbyte)(a.normal>>16)).normalized;
                FrontGarage22(built,origin+(a.position+br)*.5f,face,width,height,house);
            }
        }

        // Shop rooms use this exact cut-off in Glass18Shop. Read the chosen
        // pane, never an average of the room's walls or the centre of its name.
        static void FrontRoom22(FabricBuilt built,Shops12Group group,int kind,int seed,Vector3 shift){
            if(!built.near||group.b-group.a<1.5f)return;
            Shops12Pane best=null;
            foreach(var p in group.panes)
                if(p.b-p.a>=.82f&&(best==null||p.b-p.a>best.b-best.a))best=p;
            if(best==null)return;
            float close=kind==0?23.5f:kind==3?23:kind==5?18:seed==15?20:21.75f+Mathf.Repeat(seed*.29f,1)*1.75f;
            var centre=new Vector3(built.cell.x*144+72,0,-(built.cell.y*144+72))-shift;
            var xz=best.t*(best.a+.46f)+best.n*(best.o+.025f);
            var face=new Vector3(best.n.x,0,best.n.y);
            var at=centre+new Vector3(xz.x,Mathf.Clamp(group.low+1.02f,best.low+.36f,best.high-.36f),xz.y);
            var top=at;top.y=centre.y+best.high-.14f;
            FrontShop22(ref built.fronts22,at,face,close,kind==3,1,top);
        }
        internal static void FrontShop22(ref List<FrontSite22> sites,Vector3 at,Vector3 face,float close,bool food,float scale,Vector3 top){
            sites??=new List<FrontSite22>(16);
            foreach(var s in sites)if(s.kind==FrontKind22.Shop&&(s.at-at).sqrMagnitude<2.2f*2.2f)return;
            float pick=Valley.Hash01(at.x,at.z,223);
            var site=new FrontSite22{kind=FrontKind22.Shop,at=at,face=face,roll=pick,width=scale,close=close};
            sites.Add(site);
            if(food||pick<.43f&&top.y-at.y>1.08f){
                site.kind=food?FrontKind22.Vent:FrontKind22.Banner;site.at=top;sites.Add(site);
            }
            if(food||pick<.72f){
                site.kind=food?FrontKind22.Table:FrontKind22.Board;site.at=at;sites.Add(site);
            }
        }
    }

    public sealed partial class Neighborhood {
        // The original downtown windows have no Fabric rooms. Use the actual
        // span of a vertical glass face in NightTown's slot, while the tile
        // still owns its surface buffers. UV y measures height above the sill.
        internal long frontAttachTicks22;
        internal int frontAttachCount22;
        List<FrontSite22> FrontGlass22(SurfaceBuffers src){
            long start=frontTiming22?System.Diagnostics.Stopwatch.GetTimestamp():0;
            List<FrontSite22> sites=null;
            var ix=src.groups[9];
            for(int t=0;t+2<ix.Count;t+=3){
                int i=ix[t];
                var uv=src.uv[i];
                if(uv.x<1000||uv.x>=3000&&uv.x<4000)continue;
                var face=src.normals[i];
                if(Mathf.Abs(face.y)>.03f||face.sqrMagnitude<.9f)continue;
                face.y=0;face.Normalize();
                Vector3 a=src.vertices[i],b=src.vertices[ix[t+1]],c=src.vertices[ix[t+2]];
                float floor=a.y-uv.y,lo=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),hi=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                if(lo>floor+1.4f||hi<floor+1.72f||hi-lo<.85f)continue;
                var axis=Vector3.Cross(face,Vector3.up);
                float u=Vector3.Dot(b-a,axis),v=Vector3.Dot(c-a,axis);
                float left=Mathf.Min(0,Mathf.Min(u,v)),right=Mathf.Max(0,Mathf.Max(u,v));
                if(right-left<.78f)continue;
                var at=a+axis*((left+right)*.5f)+face*.035f;
                at.y=Mathf.Clamp(floor+1.5f,lo+.2f,hi-.2f);
                bool food=false;
                foreach(var shop in Shops15Places.All)
                    if(shop.kind==Shops15Places.Food&&(FrontMap22(at)-shop.door).sqrMagnitude<4*4){food=true;break;}
                var top=at;top.y=hi-.14f;
                FabricReader.FrontShop22(ref sites,at,face,ShopCloses((int)(uv.x%1000)),food&&top.y-at.y>.48f,1,top);
            }
            if(frontTiming22){
                frontAttachTicks22+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                frontAttachCount22++;
            }
            return sites;
        }
    }
}
