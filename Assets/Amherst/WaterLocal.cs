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
            public Vector3[] points;
            public int[] order;
            public void Close(){
                patch?.Restore();
                patch=null;points=null;order=null;
            }
        }
        readonly List<WaterSheet> waterSheets=new();
        readonly WaterField waterField=new();
        const int WN=WaterField.N;
        const float WD=WaterField.Dx;
        readonly float[] waterStage=new float[WN*WN];
        Vector2 waterCentre,waterTouch;
        float waterDebt,waterTouched=-10;
        bool waterRunning,waterDirty,waterDriven;
        float waterSettle;
        int waterFrame=-1;

        void WaterRegister(GameObject face,Vector2 velocity,bool fort=false){
            if(Valley.Headless)return;
            var filter=face.GetComponent<MeshFilter>();
            waterSheets.Add(new WaterSheet{filter=filter,bounds=filter.sharedMesh.bounds,velocity=velocity,fort=fort});
            waterDirty=true;
        }
        void WaterRelease(){
            foreach(var s in waterSheets)s.Close();
            waterSheets.Clear();
            ReleaseWaterParticles();
            if(waterFroth)Destroy(waterFroth);
        }

        // Rasterize just the 16 m window, respecting original triangle cuts and
        // UVs. River UV.v is accumulated downstream distance in six-metre units.
        void WaterRaster(WaterSheet sheet){
            var vertices=sheet.points;
            var triangles=sheet.order;
            var origin=waterField.origin;
            var hi=origin+Vector2.one*((WN-1)*WD);
            for(int t=0;t<triangles.Length;t+=3){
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
                    if(d<=.008f||d<waterField.depth[k])continue;
                    waterStage[k]=h;
                    waterField.depth[k]=d;
                    waterField.flow[k]=speed;
                }
            }
        }

        void WaterFocus(Vector2 p){
            var centre=new Vector2(Mathf.Round(p.x*.5f)*2,Mathf.Round(p.y*.5f)*2);
            if(!waterDirty&&centre==waterCentre)return;
            waterDirty=false;waterCentre=centre;
            bool any=false;
            for(int k=waterSheets.Count-1;k>=0;k--){
                var s=waterSheets[k];
                if(!s.filter){s.Close();waterSheets.RemoveAt(k);continue;}
                var b=s.bounds;
                if(Mathf.Abs(b.center.x-centre.x)>b.extents.x+8||Mathf.Abs(b.center.z+centre.y)>b.extents.z+8||
                   !s.filter.gameObject.activeInHierarchy){s.Close();continue;}
                any=true;
                if(s.patch==null){
                    var m=s.filter.sharedMesh;
                    s.points=m.vertices;s.order=m.triangles;
                    s.patch=new WaterPatch(s.filter,s.points,m.uv,s.order);
                }
                s.patch.Focus(centre);
            }
            if(waterRunning&&!any){
                WaterFoam(null,0);
                waterField.Rest();
                waterDebt=waterSettle=0;
            }
            waterRunning=any;
            if(!any)return;
            var origin=centre-Vector2.one*(WD*(WN-1)*.5f);
            if((waterField.origin-origin).sqrMagnitude>16)ClearWaterParticles();
            waterField.Shift(origin);
            System.Array.Clear(waterField.depth,0,waterStage.Length);
            System.Array.Clear(waterField.solid,0,waterStage.Length);
            System.Array.Clear(waterField.flow,0,waterStage.Length);
            foreach(var s in waterSheets)if(s.patch!=null)WaterRaster(s);
            WaterObstacles();
            waterDriven=false;
            for(int k=0;k<waterStage.Length;k++){
                if(!waterField.solid[k]||waterField.flow[k].sqrMagnitude==0)continue;
                waterDriven=true;
                break;
            }
        }

        float WaterY(Vector2 p){
            Vector2 q=(p-waterField.origin)/WD;
            int i=Mathf.Clamp(Mathf.RoundToInt(q.x),0,WN-1);
            int j=Mathf.Clamp(Mathf.RoundToInt(q.y),0,WN-1);
            return waterStage[j*WN+i]+waterField.Sample(p);
        }

        internal void WaterWade(Vector2 left,Vector2 right,Vector2 delta){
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
                if(!waterRunning||(p-waterCentre).sqrMagnitude>9)WaterFocus(p);
            }
            if(waterRunning){
                waterSettle=5;
                if(waterField.Kick(ref p,direction,power)) ShoeFoam(p,direction,power);
            }
        }
        void WaterUpdate(Camera cam){
            if(waterFrame==Time.frameCount)return;
            waterFrame=Time.frameCount;
            var eye=cam.transform.position;var dir=cam.transform.forward;
            var focus=new Vector2(eye.x,-eye.z)+new Vector2(dir.x,-dir.z)*3.8f;
            if(Time.time-waterTouched<1.4f&&(focus-waterTouch).sqrMagnitude<225)focus=waterTouch;
            WaterFocus(focus);
            if(!waterRunning)return;
            const float step=1f/60;
            // A still pond needs no solver or mesh uploads until disturbed.
            if(waterDriven||waterSettle>0){
                if(waterDriven)waterSettle=5;
                waterDebt=Mathf.Min(waterDebt+Time.deltaTime,4*step);
                while(waterDebt>=step){
                    waterField.Step(step);waterDebt-=step;
                    waterSettle-=step;
                }
                if(waterSettle<=0)waterField.Rest();
                foreach(var sheet in waterSheets)sheet.patch?.Apply(waterField);
            }
            WaterFoam(waterField,Time.deltaTime);
        }
    }
}
