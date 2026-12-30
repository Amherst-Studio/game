using System.Runtime.InteropServices;
using Unity.Jobs;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        // One moving surface field for all visible sheets. WorldData and swim
        // tests keep the mean stage, so waves never change a bridge or shoreline.
        sealed class WaterSheet {
            public MeshFilter filter;
            public Bounds bounds;
            public Vector2 velocity;
            public bool fort;
            public WaterPatch patch;
            internal Mesh original;
            internal bool live,wet140;
        }
        readonly List<WaterSheet> waterSheets=new();
        readonly WaterField waterField=new();
        const int WN=WaterField.N;
        const float WD=WaterField.Dx;
        readonly float[] waterStage=new float[WN*WN];
        Vector2 waterCentre,waterTouch;
        float waterDebt,waterTouched=-10;
        bool waterRunning,waterDriven;
        float waterSettle;
        int waterFrame=-1;

        void WaterRegister(GameObject face,Vector2 velocity,bool fort=false){
            if(Valley.Headless)return;
            var filter=face.GetComponent<MeshFilter>();
            waterSheets.Add(new WaterSheet{filter=filter,bounds=filter.sharedMesh.bounds,velocity=velocity,fort=fort});
        }
        LiveReach reach;
        bool reachChecked;
        internal void ReachStrike(Vector2 point,Vector2 along,float power){
            if(Valley.Headless||!WaterNearby(point))return;
            if(!reachChecked){reachChecked=true;reach=LiveReach.Create();}
            reach?.Strike(waterField,point,along,power);
        }
        void WaterRelease(){
            if(water140Pending&&!water140Done)water140Job.Complete();
            reach?.Release();reach=null;reachChecked=false;
            if(water140Owner.IsAllocated)water140Owner.Free();
            foreach(var s in waterSheets)Water140Close(s);
            foreach(var patch in water140Pool)patch.Release140();
            water140Pool.Clear();
            waterSheets.Clear();
            ReleaseWaterParticles();
            if(waterFroth)Destroy(waterFroth);
        }

        // Rasterize just the 16 m window, respecting original triangle cuts and
        // UVs. River UV.v is accumulated downstream distance in six-metre units.
        void WaterRaster(WaterSheet sheet,WaterField waterField,float[] waterStage){
            sheet.wet140=false;
            var vertices=sheet.patch.positions;
            var triangles=sheet.patch.triangles;
            var origin=waterField.origin;
            var hi=origin+Vector2.one*((WN-1)*WD);
            for(int t=0;t<triangles.Count;t+=3){
                var a=vertices[triangles[t]];var b=vertices[triangles[t+1]];var c=vertices[triangles[t+2]];
                var low=Vector3.Min(a,Vector3.Min(b,c));var high=Vector3.Max(a,Vector3.Max(b,c));
                if(high.x<origin.x||low.x>hi.x||-low.z<origin.y||-high.z>hi.y)continue;
                Vector2 u=new Vector2(b.x-a.x,a.z-b.z),v=new Vector2(c.x-a.x,a.z-c.z);
                float det=u.x*v.y-u.y*v.x;
                if(Mathf.Abs(det)<1e-7f)continue;
                int x0=Mathf.Max(0,Mathf.CeilToInt((low.x-origin.x)/WD));
                int x1=Mathf.Min(WN-1,Mathf.FloorToInt((high.x-origin.x)/WD));
                int y0=Mathf.Max(0,Mathf.CeilToInt((-high.z-origin.y)/WD));
                int y1=Mathf.Min(WN-1,Mathf.FloorToInt((-low.z-origin.y)/WD));
                var speed=sheet.velocity;
                if(sheet.fort){
                    var ka=Vector2Int.RoundToInt(new Vector2(a.x,-a.z)/3);
                    float start=fortGrid[ka].uv.y;
                    float du=fortGrid[Vector2Int.RoundToInt(new Vector2(b.x,-b.z)/3)].uv.y-start;
                    float dv=fortGrid[Vector2Int.RoundToInt(new Vector2(c.x,-c.z)/3)].uv.y-start;
                    speed=(new Vector2(du*v.y-dv*u.y,dv*u.x-du*v.x)/det).normalized*.74f;
                }
                // The Connecticut, sloped tributaries and Wyola brooks carry
                // elevation instead of flow UVs. Flat pools stay at rest.
                else if(speed==Vector2.zero&&(a.y!=b.y||a.y!=c.y)){
                    float du=a.y-b.y,dv=a.y-c.y;
                    var downhill=new Vector2(du*v.y-dv*u.y,dv*u.x-du*v.x)/det;
                    speed=downhill.normalized*Mathf.Clamp(.45f+downhill.magnitude*15,.45f,1.4f);
                }
                for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++){
                    Vector2 p=origin+new Vector2(i,j)*WD;
                    float x=p.x-a.x,y=p.y+a.z;
                    float f=(x*v.y-y*v.x)/det,g=(u.x*y-u.y*x)/det;
                    if(f<-.0001f||g<-.0001f||f+g>1.0001f)continue;
                    float h=a.y+(b.y-a.y)*f+(c.y-a.y)*g;
                    int k=j*WN+i;
                    float d=h-(sheet.fort?FortGround(p):Data.Height(p));
                    if(d<=.008f)continue;
                    sheet.wet140=true;
                    if(d<waterField.depth[k])continue;
                    waterStage[k]=h;
                    waterField.depth[k]=d;
                    waterField.flow[k]=speed;
                }
            }
        }

        // Only the job touches staging until Complete. The live field remains
        // available to feet and spray even when a lake triangle takes several frames.
        sealed class Water140Work {
            internal LiveReach.Snapshot reach;
            internal readonly WaterField field=new();
            internal readonly float[] stage=new float[WN*WN];
            internal readonly List<WaterSheet> sheets=new();
            internal Vector2 centre;
            internal bool rebuild,rest;
            internal int steps;
            internal double raster,refine,solve,waves;
        }
        struct Water140Job : IJob {
            internal GCHandle owner;
            public void Execute()=>((Neighborhood)owner.Target).Water140Prepare();
        }
        const float Water140Step=1f/60;
        Water140Work water140Work;
        GCHandle water140Owner;
        JobHandle water140Job;
        bool water140Preparing,water140Pending,water140Done;
        int water140Upload,water140Channel;
        const double Water140Budget=.00065;
        readonly Stack<WaterPatch> water140Pool=new();
        readonly List<(Vector2 p,Vector2 delta,float power)> water140Inputs=new(64);
        partial void Water140Begin();
        partial void Water140End();
        partial void Water140Mark(string part);
        partial void Water140Record(double raster,double refine,double solve,double waves);
        partial void Water140Clock(ref double stamp,ref double elapsed);

        void Water140Prepare(){
            var w=water140Work;
            var field=w.field;
            double stamp=0,unused=0;
            Water140Clock(ref stamp,ref unused);
            for(int i=0;i<w.steps;i++)field.Step(Water140Step);
            if(w.rest)field.Rest();
            Water140Clock(ref stamp,ref w.solve);
            if(w.rebuild){
                field.Shift(w.centre-Vector2.one*(WD*(WN-1)*.5f));
                System.Array.Clear(field.depth,0,w.stage.Length);
                System.Array.Clear(field.solid,0,w.stage.Length);
                System.Array.Clear(field.flow,0,w.stage.Length);
                foreach(var s in w.sheets)WaterRaster(s,field,w.stage);
                Water140Clock(ref stamp,ref w.raster);
                foreach(var s in w.sheets)if(s.wet140)s.patch.Focus(w.centre);
                Water140Clock(ref stamp,ref w.refine);
            }else w.raster=w.refine=0;
            foreach(var s in w.sheets)if(s.wet140)s.patch.Waves140(field,w.reach);
            Water140Clock(ref stamp,ref w.waves);
        }

        void Water140Close(WaterSheet s){
            if(s.patch==null)return;
            if(s.filter&&s.original)s.filter.sharedMesh=s.original;
            water140Pool.Push(s.patch);
            s.patch=null;s.live=false;
        }

        void Water140Stop(){
            foreach(var s in waterSheets)Water140Close(s);
            if(waterRunning){
                WaterFoam(null,0);
                waterField.Rest();
            }
            water140Preparing=waterRunning=waterDriven=false;
            waterDebt=waterSettle=0;
            water140Inputs.Clear();
        }

        // Test against each sheet's actual elevation, including below the surface.
        static bool Water140Near(WaterSheet s,Vector2 centre,float height){
            var b=s.bounds;
            return Mathf.Abs(b.center.y-height)<=b.extents.y+24 &&
                Mathf.Abs(b.center.x-centre.x)<=b.extents.x+8 &&
                Mathf.Abs(b.center.z+centre.y)<=b.extents.z+8 &&
                s.filter && s.filter.gameObject.activeInHierarchy;
        }

        void Water140Start(Vector2 centre,float height,double start){
            bool rebuild=!waterRunning||centre!=waterCentre;
            bool any=false;
            for(int i=waterSheets.Count-1;i>=0;i--){
                var s=waterSheets[i];
                bool near=Water140Near(s,centre,height);
                any|=near;
                if(near!=s.live)rebuild=true;
                // Spread native lifetime checks for distant streamed sheets.
                if(!near&&(s.live||((i+waterFrame)&31)==0)&&!s.filter){
                    Water140Close(s);waterSheets.RemoveAt(i);
                }
            }
            Water140Mark("water-bounds");
            if(!any){
                if(waterRunning||water140Preparing||water140Inputs.Count!=0)Water140Stop();
                return;
            }
            if(!rebuild&&water140Inputs.Count!=0){
                // A contact outside the camera window cannot start a remote build.
                water140Inputs.Clear();
            }
            if(!rebuild&&waterDebt<Water140Step)return;
            if(water140Work==null){
                water140Work=new Water140Work();
                water140Owner=GCHandle.Alloc(this);
            }
            var w=water140Work;
            water140Preparing=true;
            w.sheets.Clear();
            foreach(var s in waterSheets){
                if(!Water140Near(s,centre,height))continue;
                if(s.patch==null){
                    s.original=s.filter.sharedMesh;
                    s.patch=water140Pool.Count==0?new WaterPatch():water140Pool.Pop();
                    s.patch.Read140(s.original);
                    Water140Mark("water-read");
                    if(Time.realtimeSinceStartupAsDouble-start>Water140Budget)return;
                }
                w.sheets.Add(s);
            }
            Water140Mark("water-read");
            w.centre=centre;w.rebuild=rebuild;
            w.field.CopyWater140(waterField,true);
            w.steps=Mathf.Min(4,(int)(waterDebt/Water140Step));
            waterDebt-=w.steps*Water140Step;
            waterSettle-=w.steps*Water140Step;
            w.rest=waterSettle<=0;
            water140Preparing=false;
            water140Upload=water140Channel=0;
            reach?.Capture(ref w.reach);
            water140Pending=true;water140Done=false;
            water140Job=new Water140Job{owner=water140Owner}.Schedule();
            Water140Mark("water-schedule");
        }

        bool Water140Take(Vector2 focus,float height,double start){
            if(!water140Done){
                if(!water140Job.IsCompleted){
                    Water140Mark("water-poll");
                    return false;
                }
                water140Job.Complete();
                water140Done=true;
            }
            var w=water140Work;
            Water140Mark("water-complete");
            bool valid=(focus-w.centre).sqrMagnitude<64;
            foreach(var s in w.sheets)valid&=Water140Near(s,w.centre,height);
            if(!valid){
                water140Pending=false;
                Water140Stop();
                return true;
            }
            while(water140Upload<w.sheets.Count){
                var sheet=w.sheets[water140Upload];
                if(!sheet.wet140||sheet.patch.Upload140(w.rebuild,water140Channel++)){
                    water140Upload++;
                    water140Channel=0;
                }
                Water140Mark("water-upload");
                if(Time.realtimeSinceStartupAsDouble-start>Water140Budget)return false;
            }
            water140Pending=false;
            Water140Record(w.raster,w.refine,w.solve,w.waves);
            if(w.rebuild){
                foreach(var s in waterSheets)s.live=false;
                foreach(var s in w.sheets){
                    if(s.wet140)s.patch.Publish140(s.filter,s.bounds);
                    else s.filter.sharedMesh=s.original;
                    s.live=true;
                }
                foreach(var s in waterSheets)if(!s.live)Water140Close(s);
                if((waterField.origin-w.field.origin).sqrMagnitude>16)ClearWaterParticles();
                waterCentre=w.centre;
                System.Array.Copy(w.stage,waterStage,waterStage.Length);
            }
            waterField.CopyWater140(w.field,w.rebuild);
            Water140Mark("water-publish");
            if(w.rebuild){
                WaterObstacles();
                waterDriven=false;
                for(int k=0;k<waterStage.Length;k++){
                    if(!waterField.solid[k]||waterField.flow[k].sqrMagnitude==0)continue;
                    waterDriven=true;
                    break;
                }
                Water140Mark("water-obstacles");
            }
            waterRunning=true;
            // Contacts since the snapshot already made their spray on the live grid.
            foreach(var input in water140Inputs){
                var p=input.p;
                if(input.power<0)waterField.Push(p,input.delta);
                else waterField.Kick(ref p,input.delta,input.power);
            }
            water140Inputs.Clear();
            Water140Mark("water-contacts");
            return true;
        }

        float WaterY(Vector2 p){
            Vector2 q=(p-waterField.origin)/WD;
            int i=Mathf.Clamp(Mathf.RoundToInt(q.x),0,WN-1);
            int j=Mathf.Clamp(Mathf.RoundToInt(q.y),0,WN-1);
            return waterStage[j*WN+i]+waterField.Sample(p);
        }

        internal void WaterWade(Vector2 left,Vector2 right,Vector2 delta){
            if(Valley.Headless)return;
            if(water140Pending||!waterRunning){
                water140Inputs.Add((left,delta,-1));
                water140Inputs.Add((right,delta,-1));
                waterSettle=5;
            }
            if(!waterRunning)return;
            waterSettle=5;
            waterField.Push(left,delta);
            waterField.Push(right,delta);
            WaterWake(left,right,delta);
        }

        internal bool WaterNearby(Vector2 p)=>waterRunning&&
            Mathf.Abs(p.x-waterCentre.x)<8&&Mathf.Abs(p.y-waterCentre.y)<8;

        internal void WaterKick(Vector2 p,Vector2 direction,float power,bool nearby=false){
            if(Valley.Headless)return;
            // Only the local player can move the camera's water window.
            if(nearby){
                if(!WaterNearby(p))return;
            }else{
                waterTouch=p;waterTouched=Time.time;
            }
            if((water140Pending||!WaterNearby(p))&&power>0){
                water140Inputs.Add((p,direction,power));
                waterSettle=5;
            }
            if(waterRunning){
                waterSettle=5;
                if(waterField.Kick(ref p,direction,power)) ShoeFoam(p,direction,power);
            }
        }
        void WaterUpdate(Camera cam){
            if(Valley.Headless||waterFrame==Time.frameCount)return;
            waterFrame=Time.frameCount;
            reach?.Step(Time.deltaTime);
            Water140Begin();
            Water140Draw(cam);
            Water140End();
        }

        void Water140Draw(Camera cam){
            var eye=cam.transform.position;var dir=cam.transform.forward;
            var focus=new Vector2(eye.x,-eye.z)+new Vector2(dir.x,-dir.z)*3.8f;
            if(Time.time-waterTouched<1.4f&&(focus-waterTouch).sqrMagnitude<225)focus=waterTouch;
            double start=Time.realtimeSinceStartupAsDouble;
            var centre=new Vector2(Mathf.Round(focus.x*.5f)*2,Mathf.Round(focus.y*.5f)*2);
            if(waterDriven)waterSettle=5;
            if(waterSettle>0)waterDebt=Mathf.Min(waterDebt+Time.deltaTime,4*Water140Step);
            Water140Mark("water-focus");
            if((!water140Pending||Water140Take(focus,eye.y,start))&&
                Time.realtimeSinceStartupAsDouble-start<Water140Budget)Water140Start(centre,eye.y,start);
            if(waterRunning&&Time.realtimeSinceStartupAsDouble-start<Water140Budget){
                WaterFoam(waterField,Time.deltaTime);
                Water140Mark("water-foam");
            }
        }
    }
}
