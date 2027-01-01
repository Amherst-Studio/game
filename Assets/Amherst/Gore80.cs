using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        int gore80,markNext80,bodyNext80,playerHit80;
        internal static float fearUntil80;
        bool live80;
        GameObject root80;
        Material wet80,dry80,bone80,stain80,faded80;
        ParticleSystem spray80;
        Texture2D drop80,puddle80;
        Material sprayInk80;

        static Texture2D MaskTexture80(bool pool){
            int n=pool?128:32;
            var map=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(2*x+1f)/n-1,v=(2*y+1f)/n-1;
                float r=Mathf.Sqrt(u*u+v*v),a=Mathf.Atan2(v,u);
                float edge=pool?.78f+.075f*Mathf.Sin(5*a)+.055f*Mathf.Sin(9*a)+.03f*Mathf.Sin(23*a)+.025f*Valley.Hash01(x,y):.88f;
                float alpha=Mathf.SmoothStep(0,1,(edge-r)*(pool?23:3));
                map.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            map.Apply(true,pool);return map;
        }
        float until80,track80;
        Vector3 tire80;
        sealed partial class Street13Officer { internal int impact80; }
        partial class Folk { internal int impact80; }

        void SetGore80(int mode){
            gore80=mode;settingsStamp74=-1;
            U4Save.Set("gore80",mode.ToString());U4Save.Flush();
            if(!root80)return;
            foreach(var b in bodies80)Clear80(b);
            foreach(var p in parts80)Park80(p);
            if(mode==2){
                foreach(var m in marks80)Hide80(m);
                spray80.Clear();fearUntil80=track80=0;live80=false;
            }
        }

        // A downed person has no walking pace. Send height, severity, bearing and struck side.
        static int Code80(float speed,Vector3 velocity,Vector3 right=default){
            int step=speed<11?0:speed<=21?1:speed<=25?2:speed<=29?3:speed<=33?4:5;
            if(step==0)return 0;
            int sector=Mathf.RoundToInt(Mathf.Atan2(velocity.x,velocity.z)*4/Mathf.PI)&7;
            return step*16+sector*2+(Vector3.Dot(velocity,right)<0?1:0);
        }
        static Vector3 Way80(int code){
            float a=(code&14)*Mathf.PI/8;
            return new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
        }
        void FolkHit80(Folk f,float speed,Vector3 velocity,bool car=false,bool high=false){
            var forward=Direction(f.heading);
            f.impact80=Guns27Kept(f)?0:Code80(speed,velocity,new Vector3(-forward.y,0,-forward.x));
            if(f.impact80==0)return;
            if(car)SirenCall505(f.map,false);
            if(high)f.impact80|=128;
            if(!root80||gore80==2)return;
            Hit80(f.rag,f.id,f.impact80,car);
        }
        void AirContact80(HeliState73 h){
            if(!folkReady||gore80==2&&!coop16On)return;
            var inv=Quaternion.Inverse(h.rot73);
            for(int i=0;i<folks.Length;i++){
                var f=folks[i];
                if(!f.alive||f.rag!=null||f.coop29Down>0||Guns27Dead(f)||(f.map-Flat73(h.pos73)).sqrMagnitude>32)continue;
                var p=inv*(data.World(f.map,f.lift)-h.pos73);
                float radius=Mathf.Sqrt(p.x*p.x+p.z*p.z);
                bool rotor=radius<5.26f&&p.y<1.49f&&p.y+1.78f*f.scale>1.49f;
                if(!rotor&&(Mathf.Abs(p.x)>1.25f||Mathf.Abs(p.z)>2.32f||p.y+1.78f*f.scale< -1))continue;
                var v=h.velocity73+(rotor?h.rot73*new Vector3(p.z,0,-p.x)*(12*Mathf.PI):Vector3.zero);
                float speed=(v-new Vector3(f.vel.x,0,-f.vel.y)).magnitude;
                if(speed<=Rag10HitSpeed||!Rag10Hit(i,Vector3.ClampMagnitude(v*.45f,12),speed))continue;
                FolkHit80(f,speed,v,false,rotor);
                Guns27Harm(i,Guns27CarHarm(speed),false,default,"runover");
            }
        }
        void PlayerHit80(float speed,Vector3 velocity){
            if(m10Doll==null||traveler==Danny14||Switch30Protected)return;
            playerHit80=Code80(speed,velocity,walker.right);
            Hit80(m10Doll,traveler,playerHit80,false);
            if(playerHit80>=32&&(gore80!=2||coop16On)&&street13On){
                Street13Hurt(1000,"runover");
                if(street13Health<=0)Street13Begin(1);
            }
        }

        sealed class Mark80 {
            internal Transform node80;
            internal MeshRenderer draw80;
            internal DecalProjector decal80;
            internal bool projected80,dried80;
            internal float life80,size80,growth80;
            internal bool car80,ground80,track80,pool80,glass80;
        }
        readonly Mark80[] marks80=new Mark80[96];
        Mesh blot80;
        static Mesh Blot80(){
            const int n=32;
            var v=new Vector3[n+1];var t=new int[n*3];
            for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n,r=.38f+.12f*Valley.Hash01(i,805);
                v[i+1]=new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
                t[i*3+1]=i+1;t[i*3+2]=(i+1)%n+1;
            }
            var mesh=new Mesh{vertices=v,triangles=t};mesh.RecalculateNormals();return mesh;
        }
        Material Lit80(Color color,float gloss){
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",gloss);m.SetFloat("_Cull",0);
            return m;
        }
        void Init80(){
            root80=new GameObject("Impact detail");fearUntil80=0;
            wet80=Lit80(new Color(.31f,.018f,.024f),.34f);     // glossier, a rough cut mirrors the sky white
            dry80=Lit80(new Color(.15f,.036f,.025f),.19f);
            bone80=Lit80(new Color(.57f,.36f,.24f),.35f);
            blot80=Blot80();
            var ink=Resources.Load<Material>("Marks18/Marks18Look");
            stain80=new Material(ink){enableInstancing=true};faded80=new Material(ink){enableInstancing=true};
            puddle80=MaskTexture80(true);
            stain80.SetTexture("_BaseMap",puddle80);faded80.SetTexture("_BaseMap",puddle80);
            stain80.SetFloat("_DrawOrder",5);faded80.SetFloat("_DrawOrder",4);
            stain80.SetFloat("_Smoothness",.88f);faded80.SetFloat("_Smoothness",.12f);
            stain80.SetColor("_BaseColor",new Color(.23f,.012f,.014f));faded80.SetColor("_BaseColor",new Color(.13f,.026f,.016f));
            for(int i=0;i<marks80.Length;i++){
                var go=new GameObject("Stain");go.transform.SetParent(root80.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=blot80;
                var draw=go.AddComponent<MeshRenderer>();draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                marks80[i]=new Mark80{node80=go.transform,draw80=draw,decal80=go.AddComponent<DecalProjector>()};
            }
            spray80=root80.AddComponent<ParticleSystem>();spray80.Stop();
            var main=spray80.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=1;main.maxParticles=384;main.loop=false;main.playOnAwake=false;
            var emission=spray80.emission;emission.enabled=false;
            var shape=spray80.shape;shape.enabled=false;
            drop80=MaskTexture80(false);
            sprayInk80=Lit80(new Color(.48f,.015f,.026f),.68f);
            sprayInk80.SetTexture("_BaseMap",drop80);
            // Cut out, not blended: the player build has no see-through variant of a material made at run time.
            sprayInk80.SetFloat("_AlphaClip",1);sprayInk80.SetFloat("_Cutoff",.45f);
            sprayInk80.EnableKeyword("_ALPHATEST_ON");
            sprayInk80.SetOverrideTag("RenderType","TransparentCutout");sprayInk80.renderQueue=2450;
            var draw80=root80.GetComponent<ParticleSystemRenderer>();
            draw80.sharedMaterial=sprayInk80;draw80.renderMode=ParticleSystemRenderMode.Stretch;
            draw80.freeformStretching=true;draw80.lengthScale=1;draw80.velocityScale=.0035f;
            InitCuts80();
        }
        void Dispose80(){
            if(!root80)return;
            foreach(var b in bodies80)Clear80(b);
            foreach(var m in marks80)Hide80(m);
            DisposeCuts80();Destroy(drop80);Destroy(puddle80);Destroy(sprayInk80);Destroy(root80);Destroy(blot80);Destroy(stain80);Destroy(faded80);Destroy(wet80);Destroy(dry80);Destroy(bone80);
            live80=false;
        }
        void Hide80(Mark80 m){
            m.life80=0;
            if(!m.node80)return;
            m.node80.gameObject.SetActive(false);m.node80.SetParent(root80.transform,false);
        }
        void MarkAt80(Vector3 pos,Vector3 normal,float size,float stretch=1,Transform follow=null,bool car=false,bool pool=false,bool track=false,Vector3 slide=default,bool glass=false){
            // Road droplets must not evict a persistent stain on a car.
            int slot=markNext80;
            for(int k=0;k<marks80.Length;k++){
                int pick=(slot+k)%marks80.Length;
                if(marks80[pick].life80<=0||!marks80[pick].car80&&(!marks80[pick].pool80||marks80[pick].life80<170)){slot=pick;break;}
            }
            var m=marks80[slot];markNext80=(slot+1)%marks80.Length;
            if(!m.node80)return;
            var t=m.node80;t.gameObject.SetActive(false);t.SetParent(root80.transform,false);
            t.SetPositionAndRotation(pos+normal*.009f,Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,track?chassis.rotation.eulerAngles.y:markNext80*137,0));
            if(slide.sqrMagnitude>.001f)t.rotation=Quaternion.LookRotation(slide,normal);
            m.size80=size;m.growth80=pool?.12f:1;m.car80=car;m.ground80=!follow&&normal.y>.7f;m.track80=track;m.pool80=pool;
            t.localScale=new Vector3(size,1,size*stretch)*m.growth80;
            m.projected80=!car&&Marks18.Live;m.dried80=false;
            m.draw80.enabled=!m.projected80;m.decal80.enabled=m.projected80;
            if(m.projected80){
                var decal=m.decal80;
                decal.uvScale=Vector2.one;decal.uvBias=Vector2.zero;
                // The projector compares squared half-cosines at 40 and 65 degrees.
                decal.startAngleFade=2.46f;decal.endAngleFade=15;
                float depth=follow?.21f:.09f;
                t.SetPositionAndRotation(pos+normal*(follow?.09f:.038f),Quaternion.LookRotation(-normal,t.forward));
                t.localScale=Vector3.one;
                decal.size=new Vector3(size*m.growth80,size*stretch*m.growth80,depth);
                decal.pivot=new Vector3(0,0,depth*.5f);decal.drawDistance=75;
                decal.material=stain80;decal.fadeFactor=1;
            }
            if(follow)t.SetParent(follow,true);
            m.glass80=glass;m.life80=glass?20:180;m.draw80.sharedMaterial=wet80;t.gameObject.SetActive(true);live80=true;
        }
        void Road80(Vector3 pos,float size,bool pool=false,bool track=false,Vector3 slide=default){
            var kind=GroundKind(Move10Map(pos));
            if(kind==Valley.Ground.Water)return;
            pos.y=Rag10Ground(pos);
            bool grass=kind==Valley.Ground.Grass||kind==Valley.Ground.Forest;
            if(pool){
                // A painted curb may have no collider. Limit spread at the first step.
                float limit=size*.64f;
                for(int i=0;i<12;i++){
                    var ray=Quaternion.Euler(0,i*30,0)*Vector3.forward;
                    for(float d=.1f;d<limit;d+=.1f){
                        if(Mathf.Abs(Rag10Ground(pos+ray*d)-pos.y)<.065f)continue;
                        limit=d;break;
                    }
                }
                size=limit/.64f;
            }
            if(grass)pos.y+=.022f;
            MarkAt80(pos,Vector3.up,grass?size*.58f:size,track?3:slide!=default?4:1.28f,null,false,pool,track,slide);
        }
        void Burst80(Vector3 at,Vector3 direction,int count,Vector3 carried=default){
            live80=true;until80=Valley.Time+1;
            for(int j=0;j<count;j++){
                float u=Valley.Hash01(j,81),v=Valley.Hash01(j,82),w=Valley.Hash01(j,83);
                bool fine=count>=20&&j%3==0;
                var scatter=new Vector3(u-.5f,w-.22f,v-.5f)*(fine?4.2f:3.1f);
                spray80.Emit(new ParticleSystem.EmitParams{
                    position=at+scatter*.015f,velocity=carried*(fine?.66f:.88f+.23f*w)+direction*(.6f+v*2)+scatter,
                    startLifetime=fine?.14f+.13f*v:.28f+.4f*u,startSize=fine?.006f+.009f*w:.012f+.033f*w*w},1);
            }
        }
        void Wound80(Vector3 at,Vector3 dir,bool shot){
            if(!root80||gore80==2)return;
            Burst80(at,dir,shot?14:4);Fx76("gore_light",at,shot?.8f:.45f);
            if(shot&&Physics.Raycast(at+dir*.38f,dir,out var h,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&!h.rigidbody&&Mathf.Abs(h.normal.y)<.65f)
                MarkAt80(h.point,h.normal,.29f,1.55f);
        }
        void Clean80(){
            if(!root80)return;
            foreach(var m in marks80)if(m.car80&&m.life80>0)Hide80(m);
        }
        // Cache points on the actual pane. The chassis collider stops at hood height.
        // On sloped glass, wide rows leave gaps large enough for a forearm.
        const int Columns80=25,Rows80=25;
        const float Base80=.92f,Pitch80=.02f,Across80=.05f;
        sealed class Pane80 {
            internal readonly Vector3[] points=new Vector3[Columns80*Rows80],normals=new Vector3[Columns80*Rows80];
        }
        static readonly Pane80[] fleetPane80=new Pane80[Cars18.Count];
        internal static void FleetPane80(int id,Vector3[] vertices,int[] tri){
            SamplePane80(fleetPane80[id]=new Pane80(),vertices,tri,Matrix4x4.identity);
        }
        static void SamplePane80(Pane80 pane,Vector3[] vertices,int[] tri,Matrix4x4 toBody){
            for(int i=0;i<tri.Length;i+=3){
                var a=toBody.MultiplyPoint3x4(vertices[tri[i]]);
                var b=toBody.MultiplyPoint3x4(vertices[tri[i+1]]);
                var c=toBody.MultiplyPoint3x4(vertices[tri[i+2]]);
                var n=Vector3.Cross(b-a,c-a).normalized;
                if(n.z<0)n=-n;
                if(n.z<.2f||n.y<.2f||a.z+b.z+c.z<.3f)continue;
                var plane=new Plane(n,a);
                for(int j=0;j<pane.points.Length;j++){
                    var ray=new Ray(new Vector3((j%Columns80-Columns80/2)*Across80,Base80+j/Columns80*Pitch80,0),Vector3.forward);
                    if(!plane.Raycast(ray,out float d)||d<.1f||d>1.5f)continue;
                    var p=ray.GetPoint(d);
                    float u=Vector3.Dot(Vector3.Cross(b-a,p-a),n);
                    float v=Vector3.Dot(Vector3.Cross(c-b,p-b),n);
                    float w=Vector3.Dot(Vector3.Cross(a-c,p-c),n);
                    if(Mathf.Min(u,Mathf.Min(v,w))<0&&Mathf.Max(u,Mathf.Max(v,w))>0)continue;
                    pane.points[j]=p;pane.normals[j]=n;
                }
            }
        }
        Vector3 glassFrom80;
        Quaternion glassTurn80;
        Pane80 DrivenPane80(out Transform root){
            bool fleet=Taken18;
            var body=fleet?null:crash8Bodies[touring?1:0];
            root=fleet?car:body?.root;
            return fleet?fleetPane80[DrivenShape56]:body?.pane80;
        }
        void GlassContact80(){
            var pane=DrivenPane80(out var root);
            if(pane==null||!root||!root.gameObject.activeInHierarchy)return;
            var origin=chassis.position;
            var rotation=chassis.rotation;
            var inverse=Quaternion.Inverse(rotation);
            foreach(var b in bodies80){
                if(b.glass80||b.rag80==null||!b.rag80.loose||b.age80>.8f||b.code80<32||b.code80>=96)continue;
                var doll=b.rag80.doll;
                if(doll==null||(doll.now[0]-origin).sqrMagnitude>16)continue;
                for(int k=0;k<doll.count;k++){
                    var shape=doll.shape[k];
                    var bounds=shape.bounds;
                    bounds.Expand(.06f);
                    var local=inverse*(bounds.center-origin);
                    // Express both ends of the pane's travel in the current collider pose.
                    var turn=doll.nowTurn[k]*Quaternion.Inverse(doll.wasTurn[k]);
                    var start=doll.now[k]+turn*(glassFrom80-doll.was[k]);
                    var facing=turn*glassTurn80;
                    var before=Quaternion.Inverse(facing)*(bounds.center-start);
                    var radius=Vector3.one*bounds.extents.magnitude;
                    var lo=Vector3.Min(before,local)-radius;
                    var hi=Vector3.Max(before,local)+radius;
                    if(lo.z>1.5f||hi.z<.1f||lo.x>.6f||hi.x<-.6f)continue;
                    int first=Mathf.Max(0,Mathf.CeilToInt((lo.y-Base80)/Pitch80));
                    int last=Mathf.Min(Rows80-1,Mathf.FloorToInt((hi.y-Base80)/Pitch80));
                    int left=Mathf.Max(0,Mathf.CeilToInt(lo.x/Across80)+Columns80/2);
                    int right=Mathf.Min(Columns80-1,Mathf.FloorToInt(hi.x/Across80)+Columns80/2);
                    for(int y=first;y<=last&&!b.glass80;y++)for(int x=left;x<=right;x++){
                        int j=y*Columns80+x;
                        var sample=pane.points[j];
                        if(sample.z==0||sample.z<lo.z||sample.z>hi.z)continue;
                        var point=origin+rotation*sample;
                        if(!bounds.Contains(point)||(shape.ClosestPoint(point)-point).sqrMagnitude>.0009f){
                            var from=start+facing*sample;
                            var path=point-from;
                            var ray=new Ray(from,path);
                            float length=path.magnitude;
                            if(!bounds.IntersectRay(ray,out float entry)||entry>length||!shape.Raycast(ray,out _,length))continue;
                        }
#if AMHERST_TESTS
                        if(glassVictim98?.rag==b.rag80)touched98=true;
#endif
                        b.glass80=true;
                        // Face the seat so the glass reflection doesn't cover the drops.
                        for(int i=0;i<5;i++){
                            int row=i==0?y:Mathf.Clamp(y+4*(i%3-1),0,Rows80-1);
                            int at=row*Columns80+x+(x>=Columns80/2?-2*i:2*i);
                            if(pane.points[at].z==0)continue;
                            MarkAt80(root.TransformPoint(pane.points[at]),-root.TransformDirection(pane.normals[at]),
                                .021f+.024f*Valley.Hash01(i,83),1.4f,root,true,glass:true);
                        }
                        Fx76("gore_glass",point);
                        break;
                    }
                    if(b.glass80)break;
                }
            }
        }
        void Splash80(){
            if(!chassis)return;
            Clean80();
            var t=chassis.transform;
            for(int i=0;i<19;i++){
                var at=t.TransformPoint(new Vector3((Valley.Hash01(i,89)-.5f)*1.48f,2.4f,.42f+1.65f*Valley.Hash01(i,90)));
                if(Physics.Raycast(at,-t.up,out var hit,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.rigidbody==chassis)
                    MarkAt80(hit.point,hit.normal,.08f+.22f*Valley.Hash01(i,91),1.7f,t,true);
            }
            foreach(var body in crash8Bodies){
                if(body==null||!body.root||!body.root.gameObject.activeInHierarchy)continue;
                int paint=0;
                foreach(var part in body.parts){
                    if(!part.paint)continue;
                    var tri=part.triangles;
                    for(int k=0;k<tri.Length&&k<3000&&paint<10;k+=9){
                        var a=part.rest[tri[k]];var b=part.rest[tri[k+1]];var c=part.rest[tri[k+2]];
                        var p=part.toBody.MultiplyPoint3x4((a+b+c)/3);
                        if(p.z<.2f||Mathf.Abs(p.x)>.8f)continue;
                        var n=part.toBody.MultiplyVector(Vector3.Cross(b-a,c-a)).normalized;
                        if(n.z<.2f&&n.y<.6f)continue;
                        int j=paint++;
                        MarkAt80(body.root.TransformPoint(p),body.root.TransformDirection(n),.045f+.09f*Valley.Hash01(j,83),1.65f,body.root,true);
                    }
                }
            }
        }
#if AMHERST_TESTS
        internal long tickPeak80,tickTotal80;
        internal int tickCount80;
#endif
        void Tick80(float dt){
#if AMHERST_TESTS
            long begin80=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            live80=Valley.Time<until80;
            TickCuts80(dt);
            float wash=Valley.Rain*dt*24;
            bool tires=chassis&&chassis.linearVelocity.sqrMagnitude>1;
            Vector3 hub=chassis?chassis.position:default;
            bool washCar80=chassis&&(GroundKind(Move10Map(hub))==Valley.Ground.Water||
                (Move10Map(hub)-new Vector2(-406.51f,1300f)).sqrMagnitude<9);
            foreach(var m in marks80){
                if(m.life80<=0)continue;
                if(!m.node80){m.life80=0;continue;}
                m.life80-=wash+(m.car80&&!m.glass80?0:dt);
                if(m.life80<=0||m.car80&&(!chassis||!m.node80.parent||washCar80)){Hide80(m);continue;}
                live80=true;
                if(m.life80<60&&!m.dried80&&!m.glass80){
                    m.dried80=true;
                    if(m.projected80)m.decal80.material=faded80;else m.draw80.sharedMaterial=dry80;
                }
                if(m.growth80<1){
                    float next=Mathf.Min(1,m.growth80+.32f*dt);
                    if(m.projected80)m.decal80.size=new Vector3(m.size80*next,m.size80*next*1.28f,.09f);
                    else m.node80.localScale*=next/m.growth80;
                    m.growth80=next;
                }
                if(m.life80<8){
                    if(m.projected80)m.decal80.fadeFactor=m.life80*.125f;
                    else m.node80.localScale*=Mathf.Max(0,1-dt/m.life80);
                }
                if(tires&&m.ground80&&!m.track80&&m.life80>120&&(m.node80.position-hub).sqrMagnitude<6){
                    var p=chassis.transform.InverseTransformPoint(m.node80.position);
                    if(Mathf.Abs(Mathf.Abs(p.x)-.81f)<m.size80*m.growth80*.45f+.1f&&Mathf.Abs(p.z)<1.5f){
                        track80=2;tire80=new Vector3(Mathf.Sign(p.x)*.81f,0,-1.4f);
                    }
                }
            }
            if(track80>0&&tires){
                var p=chassis.transform.TransformPoint(tire80);
                if((p-lastTire80).sqrMagnitude>.12f){Road80(p,.14f,false,true);lastTire80=p;track80-=.35f;}
            }
#if AMHERST_TESTS
            long ticks80=System.Diagnostics.Stopwatch.GetTimestamp()-begin80;
            tickTotal80+=ticks80;tickCount80++;tickPeak80=System.Math.Max(tickPeak80,ticks80);
#endif
        }
        Vector3 lastTire80;
    }
}
