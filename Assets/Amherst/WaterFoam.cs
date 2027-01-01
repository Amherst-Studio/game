using UnityEngine;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        const int FoamN=WaterField.N, FoamRoom=1600, CrestRoom=960;
        const float FoamDx=WaterField.Dx;
        readonly System.Random foamRng=new System.Random(1829);
        ParticleSystem foamPS, waterCrest;
        Material waterInk;
        ParticleSystem.MinMaxGradient waterFade;
        float foamDue,foamTime;
        int water140FoamRow,water140FoamLeft;
        float water140FoamInterval;
        bool foamMissing;
        float foamTravel;
        float FoamRand()=>(float)foamRng.NextDouble();

        Texture2D waterFroth, waterFlecks;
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
            // The surface repeats seamlessly. The particle atlas needs a transparent
            // gutter around each of its 4 x 4 tiles so its quads never show.
            const int tile=side/4;
            for(int y=0;y<side;y++)
            for(int x=0;x<side;x++){
                float u=((x%tile)+.5f)*2/tile-1, v=((y%tile)+.5f)*2/tile-1;
                int i=x+y*side;
                pixels[i].a=(byte)(pixels[i].a*Mathf.SmoothStep(0,1,1.3f-1.68f*(u*u+v*v)));
            }
            waterFlecks=new Texture2D(side,side,TextureFormat.RGBA32,true,true){
                name="Foam atlas",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            waterFlecks.SetPixels32(pixels);waterFlecks.Apply(true,true);
            return waterFroth;
        }

        static int FoamCell(WaterField f,Vector2 p){
            Vector2 q=(p-f.origin)/FoamDx;
            int x=Mathf.RoundToInt(q.x),z=Mathf.RoundToInt(q.y);
            if(x<1||x>=FoamN-1||z<1||z>=FoamN-1)return -1;
            int i=x+z*FoamN;
            return f.depth[i]>0&&!f.solid[i]?i:-1;
        }
        Vector3 FoamPoint(Vector2 p)=>new Vector3(p.x,WaterY(p)+.014f,-p.y);

        static Color WaterLight(float alpha)
        {
            float light = Mathf.Lerp(1,.29f,Valley.Night);
            return new Color(.91f*light,.96f*light,light,alpha);
        }

        bool EnsureWaterFoam()
        {
            if (foamPS) return true;
            if (Valley.Headless || foamMissing) return false;
            waterInk = Resources.Load<Material>("Spray18/Rain");
            if (!waterInk || !waterInk.shader || !waterInk.shader.isSupported)
            {
                Debug.LogError("AMHERST water needs the Spray18/Rain material");
                foamMissing = true;
                return false;
            }
            FrothMap();
            waterFade = Spray18.Fade(0,.15f, .09f,1, .47f,.72f, 1,0);
            foamPS = WaterEmitter("Current foam", transform, FoamRoom, true);
            var main = foamPS.main;
            main.startSize3D = true;
            var noise = foamPS.noise;
            noise.enabled = true;
            noise.separateAxes = true;
            noise.strengthX = .055f;
            noise.strengthY = 0;
            noise.strengthZ = .055f;
            noise.frequency = 2.3f;
            noise.scrollSpeed = .28f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var size = foamPS.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.66f,1,1.28f));
            // A short-lived layer stays on the wet edge while the longer-lived
            // patches are carried downstream. Keep their emission budgets separate.
            waterCrest = WaterEmitter("Obstacle crest", transform, CrestRoom, true);
            var crest = waterCrest.main;
            crest.startSize3D = true;
            crest.startLifetime = new ParticleSystem.MinMaxCurve(.24f,.4f);
            waterCrest.gameObject.SetActive(true);
            waterCrest.Play(false);
            foamPS.gameObject.SetActive(true);
            foamPS.Play(false);
            return true;
        }

        void ReleaseWaterParticles()
        {
            if (waterFlecks) Destroy(waterFlecks);
            if (foamPS) Destroy(foamPS.gameObject);
            if (waterCrest) Destroy(waterCrest.gameObject);
            if (waterFan) Destroy(waterFan.gameObject);
            if (waterPlane) Destroy(waterPlane.gameObject);
        }

        void ClearWaterParticles()
        {
            if (foamPS) foamPS.Clear(false);
            if (waterCrest) waterCrest.Clear(false);
            if (waterFan) waterFan.Clear(true);
            foamDue = foamTravel = 0;
            water140FoamLeft=0;
        }

        // Sample the river at birth. World-space velocity, noise and fade are
        // handled by Unity even after the actor and camera have moved on.
        void FoamDrift(Vector2 p, Vector2 velocity, float span, float life, float alpha)
        {
            if (FoamCell(waterField,p) < 0) return;
            foamPS.Emit(new ParticleSystem.EmitParams{
                position=FoamPoint(p),
                velocity=new Vector3(velocity.x,0,-velocity.y),
                startSize3D=new Vector3(span,span*(.46f+.51f*FoamRand()),span),
                startLifetime=life, startColor=WaterLight(alpha)
            },1);
        }

        void ShoeFoam(Vector2 p, Vector2 direction, float force)
        {
            KickSpray(p,direction,force);
            int i = FoamCell(waterField,p);
            if (!foamPS || i < 0 || force <= 0) return;
            var d = direction.normalized;
            var side = new Vector2(-d.y,d.x);
            for (int j=0;j<6+force*9;j++)
            {
                var outwards = side * ((j&1)==0 ? -1 : 1);
                var at = p + outwards*(.055f+.07f*FoamRand()) + d*(FoamRand()-.5f)*.23f;
                var jet = outwards*(.13f+.37f*force) + d*(FoamRand()-.35f)*force;
                FoamDrift(at,waterField.Current(i)*.62f+jet,.067f+.095f*FoamRand(),.27f+.33f*FoamRand(),.48f);
            }
        }

        void WaterWake(Vector2 left, Vector2 right, Vector2 delta)
        {
            if (!foamPS || delta.sqrMagnitude < 1e-9f) return;
            foamTravel += Mathf.Min(.14f,delta.magnitude);
            if (foamTravel < .052f) return;
            var d = delta.normalized;
            var side = new Vector2(-d.y,d.x);
            while (foamTravel >= .052f)
            {
                foamTravel -= .052f;
                for (int j=0;j<2;j++)
                {
                    var edge = j==0 ? -side : side;
                    var p = (j==0 ? left : right) - foamTravel*d + edge*(.056f+.04f*FoamRand());
                    int i = FoamCell(waterField,p);
                    if (i < 0) continue;
                    FoamDrift(p,waterField.Current(i)*.65f+.16f*edge,.073f+.053f*FoamRand(),.28f+.27f*FoamRand(),.45f);
                }
            }
        }

        void WaterFoam(WaterField field,float dt)
        {
            if (field==null) { ClearWaterParticles(); return; }
            if (!EnsureWaterFoam()) return;
            foamTime += dt;
            foamDue += Mathf.Min(dt,.14f);
            if(water140FoamLeft==0){
                if(foamDue<.085f)return;
                water140FoamInterval=foamDue;
                foamDue=0;
                water140FoamRow=foamRng.Next(1,FoamN-1);
                water140FoamLeft=FoamN-2;
            }
            float elapsed=water140FoamInterval;
            int space = FoamRoom - foamPS.particleCount;
            int crestSpace = CrestRoom - waterCrest.particleCount;
            // Resume a busy bank next frame without emitting the same row twice.
            double until=Time.realtimeSinceStartupAsDouble+.00028;
            while(water140FoamLeft>0)
            {
                if(space<=160&&crestSpace<=0){water140FoamLeft=0;break;}
                if(Time.realtimeSinceStartupAsDouble>=until)return;
                int z=water140FoamRow;
                water140FoamRow=1+z%(FoamN-2);
                water140FoamLeft--;
                for (int x=1;x<FoamN-1 && (space>160 || crestSpace>0);x++)
                {
                    int i=z*FoamN+x;
                    if (field.depth[i]<=0 || field.solid[i]) continue;
                    for (int side=0;side<4;side++)
                    {
                        int offset=side==0?1:side==1?-1:side==2?FoamN:-FoamN;
                        bool obstacle=field.solid[i+offset];
                        if (!obstacle && (field.depth[i+offset]>0 || space<FoamRoom/2)) continue;
                        Vector2 n=side<2?new Vector2(offset,0):new Vector2(0,offset/FoamN);
                        Vector2 p=field.origin+new Vector2(x,z)*FoamDx;
                        Vector2 flow=field.Current(i);
                        float speed=flow.magnitude;
                        if (speed<.08f) continue;
                        Vector2 tangent=new Vector2(-n.y,n.x);
                        float normal=Vector2.Dot(flow,n);
                        float hit=Mathf.Max(0,normal);
                        float slide=Vector2.Dot(flow,tangent);
                        if (obstacle && crestSpace>0 && speed>.24f)
                        {
                            // A face lies halfway between its fluid and solid nodes.
                            // Use the wet node's height, even right on the boundary.
                            Vector2 lip=p+n*(FoamDx*.43f)+tangent*((FoamRand()-.5f)*FoamDx);
                            Vector2 carry=tangent*(slide*.65f+(FoamRand()-.5f)*hit)-n*(.055f+hit*.09f);
                            float width=.18f+FoamRand()*.12f;
                            float strength=Mathf.Clamp01(.5f*speed+.55f*Mathf.Abs(normal));
                            waterCrest.Emit(new ParticleSystem.EmitParams{
                                position=new Vector3(lip.x,WaterY(p)+.014f,-lip.y),
                                velocity=new Vector3(carry.x,0,-carry.y),
                                startSize3D=new Vector3(width,.063f+.078f*strength,width),
                                rotation=(side<2?90:0)+FoamRand()*23-11,
                                startColor=WaterLight(.44f+.37f*strength)
                            },1);
                            crestSpace--;
                        }
                        if (space<165) continue;
                        float rate=obstacle ? 2.7f*speed+5*hit : .43f*speed+1.28f*hit;
                        float pool=Mathf.PerlinNoise(p.x*1.62f+foamTime*.26f,p.y*1.62f);
                        if (FoamRand()>elapsed*rate*(.28f+2.6f*pool*pool)) continue;
                        // Surface flow slides down the wall. At the nose it divides
                        // into two streams. Leave the lee open for drifting bubbles.
                        int group=obstacle ? 3 : 2;
                        for (int k=0;k<group;k++)
                        {
                            float along=slide + hit*((k&1)==0 ? .66f : -.66f);
                            Vector2 v=tangent*along + n*(Mathf.Min(0,normal)-.12f*speed);
                            Vector2 at=p+tangent*((FoamRand()-.5f)*.175f)-n*(FoamRand()*.095f);
                            float life=obstacle ? .53f+FoamRand()*.95f : .46f+FoamRand()*.42f;
                            FoamDrift(at,v*(.57f+.47f*FoamRand()),.083f+.15f*FoamRand(),life,obstacle?.58f:.44f);
                            space--;
                        }
                    }
                }
            }
        }
    }
}
