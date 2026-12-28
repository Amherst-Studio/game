using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial class Neighbor { public Matrix4x4 pose22; }
        Manners22Vehicles vehicles22;
        Mesh unit22;
        enum Lens22 { Amber, Red, Blue, White, Tail, Coat, Hand }
        readonly Material[] lamps22=new Material[7];
        Props22 signals22;
        AudioSource wail22;
        AudioClip sound22;
        int drawnSignals22;
        // The fleet's head/tail points are inside the reflectors. Longitudinal
        // surface at the outboard edge, measured on the near shells in Cars18 order.
        static readonly float[] frontSkin22={1.958f,2.178f,1.703f,2.411f,2.322f,1.984f,2.385f,2.363f,1.932f,1.933f,2.385f,2.832f,2.297f};
        static readonly float[] rearSkin22={-1.925f,-2.362f,-1.714f,-2.605f,-2.36f,-1.926f,-2.425f,-2.447f,-2.059f,-2.058f,-2.425f,-2.786f,-2.259f};

        partial void ClearManners22(){
            MannersEmpty22();
            System.Array.Clear(nearby22,0,nearby22.Length);
            if(Valley.Headless || coop16ServerOn)return;
            if(wail22!=null){wail22.Stop();wail22.volume=0;}
            if(vehicles22!=null)return;
            vehicles22=new Manners22Vehicles();
            unit22=Street13Box();
            signals22=new Props22("Manners22 signals",PoolCars*10,false,false);
            void Make(Lens22 k,Color color,float nits){
                var m=nits>0?Street13Glow(color,nits):Street13Paint(color,.35f);
                lamps22[(int)k]=m;
            }
            Make(Lens22.Amber,new Color(1,.32f,.012f),12800);
            Make(Lens22.Red,new Color(1,.022f,.008f),9300);
            Make(Lens22.Blue,new Color(.04f,.15f,1),12000);
            Make(Lens22.White,new Color(1,.95f,.82f),15200);
            Make(Lens22.Tail,new Color(.8f,.022f,.006f),780);
            Make(Lens22.Coat,new Color(.14f,.23f,.35f),0);
            Make(Lens22.Hand,new Color(.65f,.42f,.26f),0);
            // TrafficStart precedes AudioStart. Check the switch here and
            // the running mixer when setting the level each frame.
            if(!Valley.Failed(Valley.Sys.Audio))Siren22();
        }
        // Independent of the wanted level and police mixer. Integral cycles at
        // the loop seam. Only the closest call owns this voice.
        void Siren22(){
            const int rate=22050;
            var samples=new float[rate*3];
            double phase=0;
            for(int i=0;i<samples.Length;i++){
                double t=i/(double)rate;
                phase+=(850-210*System.Math.Cos(t*(2*System.Math.PI/3)))/rate;
                double a=phase*2*System.Math.PI;
                samples[i]=(float)(.49*System.Math.Sin(a)+.11*System.Math.Sin(2*a)+.052*System.Math.Sin(3*a));
            }
            sound22=AudioClip.Create("Approaching call",samples.Length,1,rate,false);
            sound22.SetData(samples,0);
            var go=new GameObject("Traffic siren");
            go.transform.SetParent(transform,false);
            wail22=go.AddComponent<AudioSource>();
            wail22.playOnAwake=false;wail22.loop=true;wail22.clip=sound22;wail22.volume=0;
        }
        partial void ReleaseManners22(){
            MannersEmpty22();
            if(wail22!=null){wail22.Stop();Destroy(wail22.gameObject);}
            if(sound22!=null)Destroy(sound22);
            if(unit22!=null)Destroy(unit22);
            foreach(var ink in lamps22)if(ink)Destroy(ink);
            signals22?.Dispose();signals22=null;
            vehicles22?.Dispose();vehicles22=null;
        }
        bool LooseService22(int flags){
            if(!mannersLive22 || vehicles22==null || (flags&2)==0)return false;
            int role=(flags>>4)&7;
            return role==(int)Job22.Bus || role==(int)Job22.Fire || role==(int)Job22.Tractor;
        }
        void Put22(Lens22 kind,in Matrix4x4 pose,Vector3 point,Vector3 size){
            var ink=lamps22[(int)kind];
            if(ink)signals22.Next(unit22,ink,pose*Matrix4x4.TRS(point,Quaternion.identity,size));
        }
        static bool Lit22(float age)=>age<.34f || Mathf.Repeat(age,2f/3)<.34f;
        void LampsFor22(Neighbor c,float clock,float scale){
            ref var m=ref c.manners22;
            bool blink=m.blink!=0 && Lit22(m.signalAge);
            bool flash=m.flash>.43f || m.flash>0 && m.flash<.23f;
            bool service=m.Special;
            if(!blink && !flash && !m.Priority && !service && m.arm<=0)return;
            var pose=c.pose22;
            var head=Cars18.Heads[c.type];var tail=Cars18.Tails[c.type];
            if(m.job==Job22.Tractor)tail.z=-2.49f;
            bool dark=Valley.Night>.12f || Valley.Rain>.18f;
            for(int s=-1;s<=1;s+=2){
                if(blink && (m.blink==3 || m.blink==(s<0?1:2))){
                    bool tractor=m.job==Job22.Tractor;
                    var front=new Vector3((head.x+(tractor?.057f:service?.145f:.048f))*s,head.y,service?head.z+.015f:frontSkin22[c.type]);
                    var rear=new Vector3((tail.x+(tractor?.066f:service?.12f:.048f))*s,tail.y,service?tail.z-.02f:rearSkin22[c.type]);
                    if(c.ride14 && body14!=null){
                        front=body14.turnFront;rear=body14.turnRear;front.x*=s;rear.x*=s;
                    }
                    Put22(Lens22.Amber,pose,front,new Vector3(.123f,.096f,.09f)*scale);
                    Put22(Lens22.Amber,pose,rear,new Vector3(.122f,.102f,.093f)*scale);
                    drawnSignals22+=2;
                }
                if(flash || service && dark){
                    var p=new Vector3(head.x*s,head.y,head.z+.039f);
                    Put22(Lens22.White,pose,p,new Vector3(.24f,.131f,.094f)*(flash?1.35f:1)*scale);
                }
                if(service && (c.braking || dark)){
                    var p=new Vector3(tail.x*s,tail.y,tail.z-.014f);
                    Put22(c.braking?Lens22.Red:Lens22.Tail,pose,p,new Vector3(.185f,.12f,.043f)*scale);
                }
            }
            bool red=Mathf.Repeat(clock*3.25f,1)<.5f;
            if(m.Priority){
                if(m.job==Job22.Police){
                    var lights=Cars18.Body(c.type).flash;
                    if(lights!=null)foreach(var lens in lights){
                        if(lens.kind=="white" || (lens.kind=="red")!=red)continue;
                        Put22(red?Lens22.Red:Lens22.Blue,pose,Cars18.V(lens.at),new Vector3(.21f,.085f,.274f)*scale);
                    }
                }else if(m.job==Job22.Fire){
                    vehicles22.FireFlash(signals22,pose,red,lamps22[(int)(red?Lens22.Red:Lens22.White)]);
                    Put22(Lens22.Red,pose,new Vector3(red?.77f:-.77f,2.08f,-2.764f),new Vector3(.18f,.13f,.064f)*scale);
                }else{
                    Put22(red?Lens22.Red:Lens22.White,pose,new Vector3(red?-.62f:.62f,2.237f,.28f),new Vector3(.34f,.117f,.27f)*scale);
                    Put22(red?Lens22.White:Lens22.Red,pose,new Vector3(red?.50f:-.50f,2.02f,-2.092f),new Vector3(.23f,.125f,.055f)*scale);
                }
            }
            if(m.job==Job22.Tractor && red)
                Put22(Lens22.Amber,pose,new Vector3(0,2.44f,-.35f),new Vector3(.16f,.11f,.16f)*scale);
            if(m.arm>0 && m.job==Job22.Car && c.speed<.8f)Wave22(c);
        }
        void Wave22(Neighbor c){
            // The elbow stays on the driver's sill, a single palm-up appeal.
            var body=Cars18.Body(c.type);
            float u=1-c.manners22.arm/1.45f;
            float reach=Mathf.Sin(Mathf.PI*u);
            var elbow=new Vector3(-body.width+.15f-.21f*reach,body.height*.673f,body.Seat.z+.1f);
            var arm=c.pose22*Matrix4x4.TRS(elbow,Quaternion.Euler(15,0,30+42*reach+8*Mathf.Sin(u*13)),Vector3.one);
            Put22(Lens22.Coat,arm,new Vector3(0,.155f,0),new Vector3(.094f,.31f,.096f));
            Put22(Lens22.Hand,arm,new Vector3(0,.365f,0),new Vector3(.082f,.119f,.057f));
        }

        // Use the exact matrix handed to the fleet, before other systems append
        // parked cars, race opponents and co-op guests to town.passing.
        void LateManners22(float dt){
            if(!mannersLive22 || vehicles22==null || Valley.Headless)return;
            long mark=StartCost22();
            vehicles22.seated30=bus30Seat!=null?bus30Uid:-1;
            vehicles22.Begin();drawnSignals22=0;
            MissionBuses56(dt);
            float nearest=250*250;Neighbor call=null;
            for(int i=0;i<traffic.Count && !hiddenTraffic;i++){
                var c=traffic[i];
                ref var m=ref c.manners22;
                if(c.duty22!=Duty22.None && c.duty22!=Duty22.Mail || !m.Special && !m.Priority && m.blink==0 && m.flash<=0 && m.arm<=0)continue;
                Vector3 world=c.pose22.GetColumn(3);
                float d=(world-Valley.CamPos).sqrMagnitude;
                if(m.Priority && c.crash8==0 && d<nearest){call=c;nearest=d;}
                if(d>=225*225 || !Valley.Visible(world+Vector3.up,4.5f))continue;
                // The through-stream can spawn at 230 m in open sight.
                float scale=d<175*175?1:Mathf.SmoothStep(1,0,Mathf.InverseLerp(175,225,Mathf.Sqrt(d)));
                var saved=c.pose22;
                if(scale<1 && m.Special)c.pose22=saved*Matrix4x4.Scale(Vector3.one*scale);
                if(m.Special)vehicles22.Add(c.uid,(int)m.job,c.pose22,c.traveled,m.door);
                if(c.crash8==0)LampsFor22(c,town.RoadTime,m.Special?1:scale);
                c.pose22=saved;
            }
            if(coop16Client && coop16CarsHeard && !hiddenTraffic)for(int i=0;i<coop16CarCount;i++){
                ref var loose=ref coop16Cars[i];
                if(LooseService22(loose.flags) && Valley.Visible(loose.at,4.5f))
                    vehicles22.Add(loose.uid,(loose.flags>>4)&7,Matrix4x4.TRS(loose.at,loose.turn,Vector3.one),0,0);
            }
            if(bus30Taken&&street13Other&&!walking)
                vehicles22.Add(-30,2,Matrix4x4.TRS(car.position,car.rotation,Vector3.one),street13Travel,0);
            foreach(var slot in parkedNear)if(slot.bus30)
                vehicles22.Add(-100-(slot.map.GetHashCode()&0xffff),2,slot.pose,0,0);
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                var guest=coop16Guests[i];
                if(i==Coop16Me||!guest.here||!guest.heard||!Bus30Driver(guest))continue;
                var turn=Quaternion.Euler(guest.pitch,guest.yaw*Mathf.Rad2Deg,guest.roll);
                vehicles22.Add(-40-i,2,Matrix4x4.TRS(guest.at,turn,Vector3.one),guest.travel,0);
            }
            vehicles22.Draw();
            signals22.End();
            if(wail22!=null){
                float volume=0;
                if(call!=null && !Valley.Muted && !Valley.Paused && On(Valley.Sys.Audio)){
                    float distance=Mathf.Sqrt(nearest);
                    volume=.41f*MixBus.AmbienceVolume*Mathf.InverseLerp(235,145,distance)/(1+distance/33);
                    Vector3 delta=(Vector3)call.pose22.GetColumn(3)-Valley.CamPos;
                    wail22.panStereo=.82f*Vector3.Dot(delta.normalized,lens.transform.right);
                    wail22.pitch=call.manners22.job==Job22.Fire?.84f:call.manners22.job==Job22.Police?1.12f:1;
                }
                wail22.volume=Valley.Muted || Valley.Paused?0:Mathf.MoveTowards(wail22.volume,volume,dt*1.25f);
                if(wail22.volume>0 && !wail22.isPlaying)wail22.Play();
                if(wail22.volume==0 && wail22.isPlaying)wail22.Stop();
            }
            EndCost22(mark);
        }
    }
}
