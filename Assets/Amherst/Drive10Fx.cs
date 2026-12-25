using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // Skid marks, tyre smoke, dust and spray from the real slip of each wheel. Fixed pools:
    // one ring mesh for the marks, three instanced billboard sets. -nomarks and -nopuffs.
    public sealed partial class Homecoming
    {
        const int Drive10Quads=3072,Drive10Puffs=220;
        [StructLayout(LayoutKind.Sequential)]
        struct Drive10Vertex { public Vector3 at;public Color32 tint;public Vector2 uv;public float born; }
        struct Drive10Trail { public Vector3 left,right,at;public float run;public byte strength;public bool live; }
        struct Drive10Puff { public Vector3 at,velocity;public float life,span,size,alpha; }
        Drive10Vertex[] drive10Verts;
        Mesh drive10Marks,drive10Quad;
        Material drive10Skid;
        readonly Material[] drive10Inks=new Material[3];   // smoke, dust, spray
        readonly Drive10Trail[] drive10Trails=new Drive10Trail[4];
        readonly Drive10Puff[] drive10Bits=new Drive10Puff[3*Drive10Puffs];
        readonly Matrix4x4[] drive10Poses=new Matrix4x4[Drive10Puffs];
        readonly int[] drive10NextPuff=new int[3];
        readonly float[] drive10Owed=new float[12];
        int drive10Head,drive10From,drive10Dirty,drive10Laid,drive10Seed,drive10Alive;
        bool drive10FxBuilt,drive10FxFailed;
        long drive10LateTicks,drive10LateWorst;int drive10LateCount;

        bool Drive10FxReady(){
            if(drive10FxBuilt)return !drive10FxFailed;
            drive10FxBuilt=true;
            drive10Skid=Valley.NewMaterial("Drive10Skid");
            for(int i=0;i<3;i++){drive10Inks[i]=Valley.NewMaterial("Drive10Puff");drive10Inks[i].enableInstancing=true;}
            if(!drive10Skid||drive10Skid.shader.name!="Amherst/Fx/Drive10Skid"||drive10Inks[0].shader.name!="Amherst/Fx/Drive10Puff"){
                UnityEngine.Debug.LogWarning("AMHERST drive10 effects missing their shaders");drive10FxFailed=true;return false;
            }
            drive10Verts=new Drive10Vertex[Drive10Quads*4];
            drive10Marks=new Mesh{name="Skid marks"};
            drive10Marks.MarkDynamic();
            drive10Marks.SetVertexBufferParams(drive10Verts.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,1));
            drive10Marks.SetVertexBufferData(drive10Verts,0,0,drive10Verts.Length);
            var index=new int[Drive10Quads*6];
            for(int q=0;q<Drive10Quads;q++){
                int v=q*4,n=q*6;
                index[n]=v;index[n+1]=v+2;index[n+2]=v+1;index[n+3]=v+1;index[n+4]=v+2;index[n+5]=v+3;
            }
            drive10Marks.SetIndexBufferParams(index.Length,IndexFormat.UInt32);
            drive10Marks.SetIndexBufferData(index,0,0,index.Length);
            drive10Marks.subMeshCount=1;
            drive10Marks.SetSubMesh(0,new SubMeshDescriptor(0,index.Length),MeshUpdateFlags.DontRecalculateBounds);
            drive10Marks.bounds=new Bounds(Vector3.zero,Vector3.one*90000);
            drive10Quad=new Mesh{name="Puff card",vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0)},
                triangles=new[]{0,1,2,0,2,3}};
            drive10Quad.bounds=new Bounds(Vector3.zero,Vector3.one*4);
            return true;
        }
        // Lays a ribbon behind each sliding wheel. Called at the physics rate; a quad every 30 cm.
        void Drive10Mark(){
            if(Valley.Off("marks")||!Drive10FxReady())return;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                ref var trail=ref drive10Trails[i];
                float strength=0;
                Color32 tint=default;
                if(w.grounded){
                    bool soft=w.surface!=Drive10Surface.Asphalt;
                    float speedOver=Mathf.Abs(w.vx)+Mathf.Abs(w.vy);
                    float slid=Mathf.Clamp01((w.slideSpeed-1.4f)/5)*Mathf.Clamp01(w.load/2500);
                    if(w.surface==Drive10Surface.Asphalt){strength=slid*(1-.7f*drive10Wetness);tint=new Color32(38,37,40,255);}
                    else if(w.surface==Drive10Surface.Grass){strength=Mathf.Max(slid*1.4f,speedOver>2?.16f:0);tint=new Color32(96,66,40,255);}
                    else {strength=Mathf.Max(slid,speedOver>2?.14f:0);tint=new Color32(140,122,100,255);}
                    if(!soft&&strength<.06f)strength=0;
                }
                if(strength<=0){trail.live=false;continue;}
                var at=w.point+w.normal*.012f;
                var side=w.right*.115f;
                // Across the direction of travel, so a sideways slide lays a broad band.
                var travel=chassis.GetPointVelocity(w.point);travel=Vector3.ProjectOnPlane(travel,w.normal);
                if(travel.sqrMagnitude>1){
                    var across=Vector3.Cross(w.normal,travel.normalized);
                    float wide=Mathf.Lerp(.115f,.19f,1-Mathf.Abs(Vector3.Dot(travel.normalized,w.forward)));
                    side=across*(Vector3.Dot(across,w.right)<0?-wide:wide);
                }
                byte alpha=(byte)(255*Mathf.Clamp01(strength));
                if(!trail.live||(at-trail.at).sqrMagnitude>4){
                    trail.live=true;trail.at=at;trail.left=at-side;trail.right=at+side;trail.strength=0;trail.run=0;
                    continue;
                }
                float far=(at-trail.at).magnitude;
                if(far<.3f)continue;
                int v=drive10Head*4;
                float born=Valley.Time,run=trail.run+far;
                var from=tint;from.a=trail.strength;var to=tint;to.a=alpha;
                Vector3 left=at-side,right=at+side;
                drive10Verts[v]=new Drive10Vertex{at=trail.left,tint=from,uv=new Vector2(0,trail.run),born=born};
                drive10Verts[v+1]=new Drive10Vertex{at=trail.right,tint=from,uv=new Vector2(1,trail.run),born=born};
                drive10Verts[v+2]=new Drive10Vertex{at=left,tint=to,uv=new Vector2(0,run),born=born};
                drive10Verts[v+3]=new Drive10Vertex{at=right,tint=to,uv=new Vector2(1,run),born=born};
                trail.at=at;trail.left=left;trail.right=right;trail.strength=alpha;trail.run=run;
                drive10Head=(drive10Head+1)%Drive10Quads;
                drive10Dirty=Mathf.Min(drive10Dirty+1,Drive10Quads);drive10Laid++;
            }
        }
        float Drive10Random()=>Valley.Hash01(++drive10Seed,41);
        void Drive10Emit(int kind,int wheel,float rate,float dt,Vector3 at,Vector3 velocity,float size,float life,float alpha){
            int slot=kind*4+wheel;
            drive10Owed[slot]=Mathf.Min(drive10Owed[slot]+rate*dt,3);
            while(drive10Owed[slot]>=1){
                drive10Owed[slot]-=1;
                int i=kind*Drive10Puffs+(drive10NextPuff[kind]=(drive10NextPuff[kind]+1)%Drive10Puffs);
                var scatter=new Vector3(Drive10Random()-.5f,Drive10Random()*.6f,Drive10Random()-.5f);
                drive10Bits[i]=new Drive10Puff{at=at+scatter*.2f,velocity=velocity+scatter*1.3f,life=life,span=life,
                    size=size*(.7f+.6f*Drive10Random()),alpha=alpha};
            }
        }
        void Drive10Late(float dt){
            if(!Drive10On||Valley.Classic||tires[0]==null)return;
            long began=Stopwatch.GetTimestamp();
            bool live=motoring&&!walking;
            // The sound and the other systems read the real slip.
            if(live)for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                float quiet=Mathf.Clamp01((w.slideSpeed-1)/1.2f);    // no squeal from a tyre that barely moves
                Valley.WheelSlipForward[i]=w.slip.x*quiet;Valley.WheelSlipSide[i]=w.slip.y*quiet;
                Valley.WheelSlip[i]=Mathf.Sqrt(w.slip.x*w.slip.x+w.slip.y*w.slip.y)*quiet;
            }else for(int i=0;i<4;i++)drive10Trails[i].live=false;
            if(Drive10FxReady()){
                if(live&&dt>0&&!Valley.Off("puffs"))Drive10Sources(dt);
                Drive10Upload();
                Drive10Draw(dt);
            }
            long spent=Stopwatch.GetTimestamp()-began;
            drive10LateTicks+=spent;drive10LateCount++;if(drive10LateCount>30&&spent>drive10LateWorst)drive10LateWorst=spent;
        }
        void Drive10Sources(float dt){
            var carried=chassis.linearVelocity;
            float v=carried.magnitude;
            for(int i=0;i<4;i++){
                ref var w=ref drive10Wheels[i];
                if(!w.grounded)continue;
                var at=w.point+w.normal*.18f;
                float spin=w.omega*tires[i].radius-w.vx;
                // Spun-up rubber is thrown back, a sliding tyre's smoke stays behind it.
                var thrown=carried*.12f-w.forward*Mathf.Clamp(spin,-6,6)*.25f+Vector3.up*.5f;
                if(w.surface==Drive10Surface.Asphalt){
                    float heat=Mathf.Clamp01((w.power-9000)/30000)*(1-drive10Wetness);
                    if(heat>0)Drive10Emit(0,i,12+30*heat,dt,at,thrown,.3f+.2f*heat,1.1f+heat,.16f+.2f*heat);
                    if(drive10Wetness>.3f&&v>7&&i>=2)
                        Drive10Emit(2,i,Mathf.Min(34,v*1.4f),dt,at-w.forward*.35f,carried*.45f+Vector3.up*(.6f+v*.04f),.22f,.55f,.2f*drive10Wetness);
                }else{
                    float stir=Mathf.Clamp01((v-3)/15)+Mathf.Clamp01((w.slideSpeed-1)/5);
                    float dry=1-.85f*drive10Wetness;
                    if(stir>.05f)Drive10Emit(1,i,(w.surface==Drive10Surface.Grass?5:16)*stir,dt,at,thrown+carried*.15f,.35f,1.2f,
                        (w.surface==Drive10Surface.Grass?.18f:.34f)*dry);
                }
            }
        }
        void Drive10Upload(){
            if(drive10Dirty>0){
                const MeshUpdateFlags keep=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                int count=drive10Dirty,first=drive10From;
                if(count>=Drive10Quads)drive10Marks.SetVertexBufferData(drive10Verts,0,0,drive10Verts.Length,0,keep);
                else{
                    int head=Mathf.Min(count,Drive10Quads-first);
                    drive10Marks.SetVertexBufferData(drive10Verts,first*4,first*4,head*4,0,keep);
                    if(count>head)drive10Marks.SetVertexBufferData(drive10Verts,0,0,(count-head)*4,0,keep);
                }
                drive10Dirty=0;
            }
            drive10From=drive10Head;
        }
        void Drive10Draw(float dt){
            var bounds=new Bounds(lens.transform.position,Vector3.one*900);
            if(drive10Laid>0){
                drive10Skid.SetFloat("_Drive10Now",Valley.Time);
                var marks=new RenderParams(drive10Skid){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,worldBounds=bounds};
                Graphics.RenderMesh(marks,drive10Marks,0,Matrix4x4.identity);
            }
            float night=Mathf.Clamp01(Valley.Night);
            drive10Alive=0;
            for(int kind=0;kind<3;kind++){
                int n=0;
                for(int k=0;k<Drive10Puffs;k++){
                    ref var bit=ref drive10Bits[kind*Drive10Puffs+k];
                    if(bit.life<=0)continue;
                    bit.life-=dt;
                    if(bit.life<=0)continue;
                    bit.velocity*=Mathf.Exp(-dt*(kind==2?1.2f:2.2f));
                    bit.velocity.y+=(kind==0?1.1f:kind==1?.3f:-5f)*dt;
                    bit.at+=bit.velocity*dt;
                    float age=1-bit.life/bit.span;
                    float size=bit.size*(1+age*(kind==2?1.6f:3.2f));
                    float alpha=bit.alpha*Mathf.Clamp01(age*7)*(1-age)*(1-age*.3f);
                    var pose=Matrix4x4.identity;
                    pose.m00=size;pose.m11=alpha+.0001f;pose.m22=1;
                    pose.m03=bit.at.x;pose.m13=bit.at.y;pose.m23=bit.at.z;
                    drive10Poses[n++]=pose;
                }
                if(n==0)continue;
                drive10Alive+=n;
                var tint=kind==0?new Color(.62f,.62f,.64f):kind==1?new Color(.36f,.29f,.2f):new Color(.5f,.56f,.62f);
                drive10Inks[kind].SetColor("_Tint",tint*Mathf.Lerp(1,.1f,night));
                var rp=new RenderParams(drive10Inks[kind]){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,worldBounds=bounds};
                Graphics.RenderMeshInstanced(rp,drive10Quad,0,drive10Poses,n);
            }
        }
        void Drive10Dispose(){
            if(drive10Marks)Destroy(drive10Marks);
            if(drive10Quad)Destroy(drive10Quad);
            if(drive10Skid)Destroy(drive10Skid);
            foreach(var m in drive10Inks)if(m)Destroy(m);
        }
    }
}
