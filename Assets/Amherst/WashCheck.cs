#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        public void GarageVisitWash(int site,float setback=8){
            if(!ClubHatchAvailable||ClubHatchSession!=this||(uint)site>=washSites.Length)return;
            StartCoroutine(WashVisit(washSites[site],setback));
        }
        IEnumerator WashVisit(WashSite site,float setback){
            ClubHatchBusy=true;
            try{
                var heading=site.yaw*Mathf.Deg2Rad;
                var start=site.point-WorldData.Direction(heading)*setback;
                ParkPhysics();
                yield return PreparePlace31(start,site.name);
                bool borrowed=garageParts.Slot<0;
                if(borrowed)GarageReturnCar();
                Place(start,heading);
                if(borrowed)GarageFitAtStart();
                ClubFreshStart();P1Resume();Engage();
                // A visible test layer in the disposable garage only.
                washDust[WashIdentity]=1;washDone=false;washLastLevel=-1;
                if(FleetOwn78||street13Other)washScuffs[WashIdentity]=new Vector3(.94f,.52f,0);
                WashRub(WashIdentity);
                Tell(site.name+"   /   Stop beneath the yellow arch",3);
            }finally{ClubHatchBusy=false;}
        }
        public bool WashTestActive=>washRunning!=null;
        public bool WashTestDone=>washDone;
        public float WashTestTime=>washClock;
        public string WashTestInfo(int site){
            var s=washSites[site];
            return $"available={WashAvailable} car={Body21} position={player} delta={player-s.point} height={chassis.position.y-data.Height(s.point):F2} velocity={chassis.linearVelocity.magnitude:F2} align={Vector3.Dot(chassis.transform.forward,Quaternion.Euler(0,s.yaw,0)*Vector3.forward):F2} input={GameOwnsInput} age={washClock:F2} dirt={washLastLevel} arch={s.root!=null} ready={ready} window={window16} page={page}";
        }
        public void WashTestSetup(int site){
            var s=washSites[site];
            if(!GetComponent<WashDrive>()||!s.root||!s.jets||s.shell.vertexCount<30||!s.jets.GetComponent<ParticleSystemRenderer>().sharedMaterial||
                !s.root.GetComponentInChildren<MeshRenderer>().sharedMaterial||washLastLevel<1||!washSpots[0].gameObject.activeInHierarchy)
                throw new Exception("Missing wash setup "+WashTestInfo(site));
            if(!washRubs[0]||!washRubs[0].gameObject.activeInHierarchy)throw new Exception("No rub");
            var damage=Wreck31Get(new Wreck31Car(Wreck31Active,default,Quaternion.identity)).damage;
            damage.engine=.2f;damage.wheel[0]=1;damage.left=.21f;
            washTestDamage=damage.Save();
        }
        // The wash must clear actual visible light marks without flattening dents.
        public bool WashMeshReady(){
            if(!crash8Built){Crash8Build();Crash8Shape();}
            var body=Crash8Prepare(touring?1:0);
            if(body==null||!body.dent177Weld.IsCompleted||crash8Busy!=null)return false;
            var nose=new Vector3(0,.56f,body.dent177.solver.bounds.max.z);
            var hit=Vector3.zero;
            foreach(var p in body.parts)if(p.paint)for(int i=0;i<p.rest.Length;i++){
                var point=body.dent177.points[p.dent177Start+i];
                if(point.z>1.35f&&(point-nose).sqrMagnitude<(hit-nose).sqrMagnitude)hit=point;
            }
            Crash8Scar(chassis.position+chassis.rotation*hit,chassis.rotation*Vector3.right);
            return true;
        }
        public bool WashMeshPainted(bool clean){
            if(crash8ScrapeQueued||crash8Busy!=null||dent177Scheduled)return false;
            var body=crash8Bodies[touring?1:0];
            int marks=0,deep=0;
            var uv=new System.Collections.Generic.List<Vector4>();
            foreach(var p in body.parts){
                if(!p.paint||!p.moved)continue;
                p.filter.sharedMesh.GetUVs(0,uv);
                for(int i=0;i<uv.Count;i++){
                    if(uv[i].w>.58f||uv[i].z>0){deep++;continue;}
                    if(uv[i].w>0)marks++;
                }
                if(!clean&&deep==0&&p.dent201Shown.Length>=2){
                    // Guard two vertices on this disposable copy, one gouged and one bent.
                    p.dent201Shown[0].w=.93f;p.dent201Shown[1].z=.5f;p.dent201Shown[1].w=.34f;
                    p.copy.SetVertexBufferData(p.dent201Shown,0,0,p.dent201Shown.Length,3);
                    deep+=2;
                }
            }
            Debug.Log($"WASH UV clean={clean} light={marks} protected={deep}");
            return deep>=2&&(clean?marks==0:marks>2);
        }
        public float WashDistance(int site)=>Vector2.Distance(player,washSites[site].point);
        public float WashSpeed=>chassis.linearVelocity.magnitude;
        public void WashFrame(int site,bool detail=false){
            if(Valley.Headless)return;
            if(auditTarget==null)lens.targetTexture=auditTarget=TestPicture(1280,720);
            var s=washSites[site];
            if(!s.root)return;
            if(detail){
                HoldCamera(chassis.transform.TransformPoint(new Vector3(2.04f,1.19f,-3.69f)),
                    chassis.transform.TransformPoint(new Vector3(.33f,.71f,-.42f)),39);
                return;
            }
            HoldCamera(s.root.TransformPoint(new Vector3(2.85f,1.79f,-10.55f)),
                s.root.TransformPoint(new Vector3(0,2.1f,-.45f)),48);
        }
        public void WashShot(int site,string phase){
            if(Valley.Headless||!auditTarget)return;
            var image=CaptureView();
            try{
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Environment.GetEnvironmentVariable("AMHERST_OUTPUT"),$"wash-{site}-{phase}.png"),image.EncodeToPNG());
            }finally{Destroy(image);}
        }
        public void WashFleetResult(int site){
            if(!washDone||washRunning!=null||washLastLevel!=0||washScuffs.ContainsKey(WashIdentity)||
                washDust.ContainsKey(WashIdentity)||washSites[site].jets.isPlaying)
                throw new Exception("Fleet wash failed "+WashTestInfo(site));
        }
        string washTestDamage;
        public void WashTestResult(int site,bool completed){
            var s=washSites[site];
            if(washRunning!=null||washDone!=completed||washDust.ContainsKey(WashIdentity)==completed||
                washSpots[0].gameObject.activeSelf==completed||washRubs[0].gameObject.activeSelf==completed||
                Wreck31Current?.Save()!=washTestDamage||s.jets.isPlaying)
                throw new Exception("Incorrect wash result "+WashTestInfo(site)+" damage "+Wreck31Current?.Save()+" before "+washTestDamage);
        }
    }
}
#endif
