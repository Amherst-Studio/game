using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        const int FoamN=WaterField.N, FoamRoom=900;
        const float FoamDx=WaterField.Dx;
        readonly System.Random foamRng=new System.Random(1829);
        ParticleSystem foamPS;
        ParticleSystem.Particle[] foamDrops;
        Vector2 foamOrigin;
        float foamDue,foamTime;
        bool foamMesh,foamMissing;
        float FoamRand()=>(float)foamRng.NextDouble();

        Texture2D waterFroth;
        // Seamless, broken rafts of bubbles. The falls keep their streaked sheet.
        Texture2D FrothMap(){
            if(waterFroth)return waterFroth;
            const int side=256;
            var random=new System.Random(7138);
            var pixels=new Color32[side*side];
            float R()=>(float)random.NextDouble();
            for(int i=0;i<260;i++){
                float x=R()*side,y=R()*side;
                float size=2+R()*12;
                for(int k=0;k<36;k++){
                    float a=x+(R()-R())*size*2,b=y+(R()-R())*size;
                    float r=.6f+R()*R()*3.8f;
                    int reach=Mathf.CeilToInt(r);
                    for(int j=(int)b-reach;j<=b+reach;j++)
                    for(int l=(int)a-reach;l<=a+reach;l++){
                        float d=((l-a)*(l-a)+(j-b)*(j-b))/(r*r);
                        if(d>1)continue;
                        int t=(l&255)+(j&255)*side;
                        byte v=(byte)(255*Mathf.Clamp01((1-d)*3)*Mathf.Min(1,.5f+d));
                        if(v>pixels[t].a)pixels[t]=new Color32(v,v,v,v);
                    }
                }
            }
            waterFroth=new Texture2D(side,side,TextureFormat.RGBA32,true,true){
                name="River bubbles",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            waterFroth.SetPixels32(pixels);waterFroth.Apply(true,true);
            return waterFroth;
        }

        void MakeFoam(){
            var ink=Resources.Load<Material>("Spray18/TyreSpray");
            if(!ink||!ink.shader||!ink.shader.isSupported){
                Debug.LogError("AMHERST missing or unsupported Spray18/TyreSpray");
                foamMissing=true;return;
            }
            var go=new GameObject("Water foam");
            go.SetActive(false);go.transform.SetParent(transform,false);
            foamPS=go.AddComponent<ParticleSystem>();
            var main=foamPS.main;
            main.playOnAwake=false;main.loop=true;main.maxParticles=FoamRoom;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.scalingMode=ParticleSystemScalingMode.Local;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            main.startSpeed=0;main.gravityModifier=0;main.startSize3D=true;
            var emission=foamPS.emission;emission.enabled=false;
            var shape=foamPS.shape;shape.enabled=false;
            var fade=foamPS.colorOverLifetime;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.09f),
                      new GradientAlphaKey(.76f,.48f),new GradientAlphaKey(0,1)});
            fade.enabled=true;fade.color=g;
            var look=go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial=ink;look.sortingOrder=1;
            look.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;look.receiveShadows=false;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",Color.white);
            props.SetVector("_CameraFadeParams",new Vector4(0,10,0,0));
            var sheet=foamPS.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesY=4;
            sheet.animation=ParticleSystemAnimationType.SingleRow;
            sheet.rowMode=ParticleSystemAnimationRowMode.Random;
            props.SetVector("_SoftParticleFadeParams",new Vector4(0,100,0,0));
            look.SetPropertyBlock(props);
            // Flat bubbles if the spray material has no alpha texture to mask a quad.
            foamMesh=!ink.mainTexture||ink.mainTexture.width<=2;
            look.renderMode=foamMesh?ParticleSystemRenderMode.Mesh:ParticleSystemRenderMode.HorizontalBillboard;
            if(foamMesh)look.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            foamDrops=new ParticleSystem.Particle[FoamRoom];
            go.SetActive(true);foamPS.Play(false);
        }

        static int FoamCell(WaterField f,Vector2 p){
            Vector2 q=(p-f.origin)/FoamDx;
            int x=Mathf.RoundToInt(q.x),z=Mathf.RoundToInt(q.y);
            if(x<1||x>=FoamN-1||z<1||z>=FoamN-1)return -1;
            int i=x+z*FoamN;
            return f.depth[i]>0&&!f.solid[i]?i:-1;
        }
        Vector3 FoamPoint(Vector2 p)=>new Vector3(p.x,WaterY(p)+.014f,-p.y);

        void WaterFoam(WaterField field,float dt){
            if(Valley.Headless||foamMissing)return;
            if(field==null){
                if(foamPS)foamPS.Clear(false);
                foamDue=-1;return;
            }
            bool reset=!foamPS||foamDue<0||(field.origin-foamOrigin).sqrMagnitude>16||dt>.5f;
            if(!foamPS){MakeFoam();if(!foamPS)return;}
            foamOrigin=field.origin;
            if(!foamPS.isPlaying)foamPS.Play(false);
            if(reset){foamPS.Clear(false);foamDue=0;}
            dt=Mathf.Clamp(dt,0,.15f);
            int live=foamPS.GetParticles(foamDrops),count=0;
            for(int j=0;j<live;j++){
                var drop=foamDrops[j];
                Vector2 p=new Vector2(drop.position.x,-drop.position.z);
                int i=FoamCell(field,p);
                if(i<0)continue;
                float spin=(drop.randomSeed%101)*.02f-1;
                Vector2 v=field.flow[i]*(.38f+.14f*spin);
                v+=new Vector2(.022f*spin,.014f*Mathf.Sin(foamTime+spin*4));
                Vector2 step=Vector2.ClampMagnitude(v,.7f)*dt;
                if(FoamCell(field,p+step)<0){
                    // Split the raft sideways at a stone instead of sinking into it.
                    step=new Vector2(-step.y,step.x)*(spin<0?-.65f:.65f);
                }
                if(FoamCell(field,p+step)>=0)p+=step;
                drop.position=FoamPoint(p);
                foamDrops[count++]=drop;
            }
            foamTime+=dt;foamDue+=dt;
            if(reset||foamDue>=.12f)count=AddWaterFoam(field,count,reset);
            foamPS.SetParticles(foamDrops,count);
        }

        // The disturbance leaves short-lived bubbles on both sides of the shoe.
        // Reuse the shore particles so they ride the crest and drift away with it.
        void ShoeFoam(Vector2 at,Vector2 direction,float force){
            if(!foamPS)return;
            Vector2 d=direction.sqrMagnitude>.01f?direction.normalized:Vector2.right;
            var side=new Vector2(-d.y,d.x);
            for(int i=0;i<22+40*force;i++){
                Vector2 p=at+d*((FoamRand()-.5f)*.46f)+side*((i%2==0?-1:1)*(.08f+.19f*FoamRand()));
                if(FoamCell(waterField,p)<0)continue;
                float size=.019f+.066f*FoamRand()*force;
                foamPS.Emit(new ParticleSystem.EmitParams{
                    position=FoamPoint(p),startSize3D=new Vector3(size,.73f*size,size),
                    startColor=new Color(.94f,.97f,1,.88f),rotation=360*FoamRand(),
                    startLifetime=.23f+.64f*FoamRand()},1);
            }
        }

        int AddWaterFoam(WaterField field,int count,bool reset){
            float seconds=reset ? .85f:foamDue;foamDue=0;
            int first=foamRng.Next(1,FoamN-1);
            for(int row=0;row<FoamN-2&&count<FoamRoom;row++){
                int z=1+(first+row)%(FoamN-2);
                for(int x=1;x<FoamN-1&&count<FoamRoom;x++){
                    int i=z*FoamN+x;
                    if(field.depth[i]<=0||field.solid[i])continue;
                    for(int side=0;side<4;side++){
                        int offset=side==0?1:side==1?-1:side==2?FoamN:-FoamN;
                        bool rock=field.solid[i+offset];
                        if(!rock&&(field.depth[i+offset]>0||count>FoamRoom*2/5))continue;
                        Vector2 n=side<2?new Vector2(offset,0):new Vector2(0,offset/FoamN);
                        Vector2 p=field.origin+new Vector2(x,z)*FoamDx;
                        Vector2 flow=field.flow[i];
                        // The simulation may already have turned the nearest current along the wall.
                        float hit=Mathf.Max(0,Vector2.Dot(n,flow));
                        if(!field.solid[i-offset]&&field.depth[i-offset]>0)
                            hit=Mathf.Max(hit,.85f*Vector2.Dot(n,field.flow[i-offset]));
                        float pool=Mathf.PerlinNoise(p.x*1.34f+foamTime*.16f,p.y*1.34f);
                        float rate=rock ? 1.2f+4.1f*hit+.72f*flow.magnitude:.14f+.65f*hit+.26f*flow.magnitude;
                        if(FoamRand()>seconds*rate*(.06f+6.8f*pool*pool*pool))continue;
                        Vector2 along=new Vector2(-n.y,n.x);
                        p+=along*((FoamRand()-.5f)*FoamDx)-n*(FoamRand()*.09f);
                        int group=foamRng.Next(4,rock?13:9);
                        for(int k=0;k<group&&count<FoamRoom;k++){
                            Vector2 q=p+along*((FoamRand()-.5f)*.24f)+n*((FoamRand()-.5f)*.095f);
                            if(FoamCell(field,q)<0)continue;
                            float size=.022f+.105f*FoamRand()*FoamRand(),width=size*(.45f+.5f*FoamRand());
                            float life=.75f+FoamRand()*1.45f,angle=360*FoamRand();
                            foamDrops[count++]=new ParticleSystem.Particle{
                                position=FoamPoint(q),randomSeed=(uint)foamRng.Next(1,int.MaxValue),
                                startLifetime=life,remainingLifetime=life*(reset ? .35f+.5f*FoamRand():1),
                                startColor=new Color(.94f,.99f,1,.63f+.37f*FoamRand()),
                                startSize3D=foamMesh?new Vector3(size,.012f,width):new Vector3(size,width,size),
                                rotation3D=foamMesh?new Vector3(0,angle,0):new Vector3(0,0,angle)};
                        }
                    }
                }
            }
            return count;
        }
    }
}
