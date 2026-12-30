using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Paint133Trail {
            internal int key;
            internal Vector2 at;
            internal float time,wash,dirt;
        }
        // Keep four cars per bucket so a nearby car survives traffic reordering.
        readonly Paint133Trail[] paint133Trails=new Paint133Trail[2048];
        float paint133Wash;
        internal static float Paint133Soil(float dirt,float meters,float loose,float wash)=>
            Mathf.Clamp01(dirt+meters*loose*.0035f-wash*.009f);

        float Paint133Ground(Vector2 p){
            if(Rally21.On&&town.Rally21Drawn(p,out var stage))return stage.soil==Rally21Soil.Mud?2:1;
            var tile=town.Tile(p);
            if(tile==null)return 0;
            if(RuralGround.IsLoose(tile,p-WorldData.Origin(tile.cell)))return 1;
            var c=tile.At(p);
            return c.r>c.g&&LooseGround(p,c)?.75f:0;
        }

        internal Vector4 Paint133Film(int key,uint style,Vector3 position,bool moving,float cowl){
            float seed=(style>>24)/255f;
            float baseDust=(style>>16&255)/255f;
            baseDust=.045f+.52f*baseDust*baseDust;
            var p=new Vector2(position.x,-position.z);
            float dust=baseDust;
            if(coop16On){
                // The wire has no road history. Late joiners see the same finish at this spot.
                if(moving)dust+=Paint133Ground(p)*.24f;
                dust=Mathf.Clamp01(dust*(1-.48f*rain));
            }else{
                int start=(int)(style&511)*4,slot=start;
                for(int i=start;i<start+4;i++){
                    if(paint133Trails[i].key==key){slot=i;break;}
                    if(paint133Trails[i].time<paint133Trails[slot].time)slot=i;
                }
                ref var t=ref paint133Trails[slot];
                float now=Valley.Time;
                if(t.key!=key)t=new Paint133Trail{key=key,time=now,at=p,wash=paint133Wash,dirt=baseDust};
                if(now-t.time>=.18f){
                    float distance=moving?Vector2.Distance(p,t.at):0;
                    // A warp or a recycled traffic ID cannot throw up a mile of dirt.
                    if(distance>18||now-t.time>1)distance=0;
                    t.dirt=Paint133Soil(t.dirt,distance,distance>.08f?Paint133Ground(p):0,paint133Wash-t.wash);
                    t.at=p;t.time=now;t.wash=paint133Wash;
                }
                dust=t.dirt;
            }
#if AMHERST_TESTS
            if(paint133Override>=0)dust=paint133Override;
#endif
            return new Vector4(dust,seed,cowl,0);
        }

        void Paint133Sport(Material coat,Material pane,int seat,int model,Vector3 position,bool moving){
            int key=3000+seat*2+model;
            var film=Paint133Film(key,Cars128Kit.Style(key),position,moving,model==0?.93f:.86f);
            var shape=Paint133.Sport(model);
            if(coat){coat.SetVector(Paint133.State,film);coat.SetVector(Paint133.Shape,shape);}
            if(pane){pane.SetVector(Paint133.State,film);pane.SetVector(Paint133.Shape,shape);}
        }

        int paint133Frame=-1;
        internal void Paint133Garage(){
            if(Valley.Headless||paint133Frame==Valley.Frame)return;
            paint133Frame=Valley.Frame;
            paint133Wash+=rain*Valley.Dt;
            if(car&&!street13Other&&!missions13Lent&&!FleetOwn78){
                var body=touring?coupe:concept;
                if(body&&body.gameObject.activeInHierarchy&&(touring?coachwork:finish).TryGetValue(touring?14:11,out var coat))
                    Paint133Sport(coat,windshield,Coop16Me,touring?0:1,body.position,!walking);
            }
            if(coop16Guests!=null)foreach(var g in coop16Guests)
                if(g!=null&&g.shell&&g.shell.gameObject.activeInHierarchy&&g.coat)
                    Paint133Sport(g.coat,g.coop29Glass,g.coop29Id,g.shellCoupe?0:1,g.shell.position,(g.flags&F16Walking)==0);
        }
    }

    internal sealed partial class Cars128Kit
    {
        static void Paint133Plate(byte[] pixels){
            // A stamped lower lip catches light below the seven registration cells.
            for(int row=0;row<2;row++)for(int y=47;y<56;y++)for(int x=0;x<512;x++){
                int at=((511-row*56-y)*512+x)*4;
                int shade=y==53?14:y>=54?-36:-(int)(Style(at)&7);
                for(int c=0;c<3;c++)pixels[at+c]=(byte)Mathf.Clamp(pixels[at+c]+shade,0,255);
            }
            // These three cutouts have opaque spoke gaps. Expose the steel in those gaps.
            for(int style=0;style<3;style++)for(int y=0;y<170;y++)for(int x=0;x<170;x++){
                float dx=x-84.5f,dy=y-84.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
                if(r<26||r>60)continue;
                int at=((511-210-y)*512+style*170+x)*4;
                if(pixels[at]>43)continue;
                float brush=59+5*Mathf.Sin(r*2.3f)+8*dy/r;
                float shade=Mathf.Clamp01((44-pixels[at])*.08f)*Mathf.Clamp01((60-r)*.55f);
                for(int c=0;c<3;c++)pixels[at+c]=(byte)Mathf.Lerp(pixels[at+c],brush-c,shade);
            }
        }
    }

    internal static class Paint133
    {
        internal static readonly int State=Shader.PropertyToID("_Paint133State"),Shape=Shader.PropertyToID("_Paint133Shape"),
            Rows=Shader.PropertyToID("_Paint133Rows"),Grain=Shader.PropertyToID("_Paint133Grain"),
            Wet=Shader.PropertyToID("_Paint133Wet"),Kind=Shader.PropertyToID("_Paint133Kind");
        // Bottom edge of the windshield in body space, in Cars18 order.
        internal static readonly float[] Cowl={1.04f,.93f,.96f,1.20f,.89f,1.03f,1.37f,.92f,.87f,.87f,1.37f,1.37f,.96f,
            .89f,.79f,1.21f,1.08f,1.32f,.92f};
        internal static Vector4 Sport(int model)=>model==0?new Vector4(.94f,2.24f,1.324f,-1.326f):new Vector4(1.05f,2.32f,1.486f,-1.313f);
        internal static Vector4 Dimensions(int id){
            var b=Cars18.Body(id);
            return new Vector4(b.width,b.length,b.front,b.back);
        }
        // Loaded through saved materials. Without one that asks for instancing the build drops
        // that variant, and every batched car is invisible.
        static Shader paint133Body,paint133Pane;
        internal static Material Surface(Material source,int kind,bool glass=false){
#if AMHERST_TESTS
            // Measure the stock material on the same meshes and instance batches.
            if(!glass&&Homecoming.Gloss152Without=="paint"){
                source.enableInstancing=true;
                return source;
            }
#endif
            if(glass){
                if(!paint133Pane)paint133Pane=Resources.Load<Material>("Paint133Pane").shader;
                source.shader=paint133Pane;
            }else{
                if(!paint133Body)paint133Body=Resources.Load<Material>("Paint133Body").shader;
                source.shader=paint133Body;
            }
#if AMHERST_TESTS
            // Remove pane overdraw on both instanced and individual cars.
            if(glass&&Homecoming.Gloss152Without=="glass"){
                var mode=new UnityEngine.Rendering.ShaderTagId("LightMode");
                for(int i=0;i<source.passCount;i++){
                    string pass=source.shader.FindPassTagValue(i,mode).name;
                    if(!string.IsNullOrEmpty(pass))source.SetShaderPassEnabled(pass,false);
                }
            }
#endif
            source.SetFloat(Kind,kind);
            source.enableInstancing=true;
            return source;
        }
    }

    public sealed partial class Neighborhood
    {
        sealed partial class StreetFleet
        {
            // One texel per instance in mixed batches. Single cars use a uniform directly.
            readonly Color32[] paint133Pixels=new Color32[256*32];
            readonly MaterialPropertyBlock paint133Block=new MaterialPropertyBlock();
            Texture2D paint133Rows;
            int paint133Used;
            bool paint133Changed;
            float paint133Wet=-1;

            IEnumerable<bool> Paint133Prepare(){
                paint133Rows=Keep(new Texture2D(256,32,TextureFormat.RGBA32,false,true){
                    name="Fleet film",filterMode=FilterMode.Point});
                Shader.SetGlobalTexture(Paint133.Rows,paint133Rows);
                const int size=128;
                var grain=Keep(new Texture2D(size,size,TextureFormat.RGBA32,true,true){
                    name="Flake and beads",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat});
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++){
                    for(int x=0;x<size;x++){
                        int i=y*size+x;
                        uint h=Cars128Kit.Style(i+683);
                        pixels[i]=new Color32(128,128,(byte)(h&255),(byte)((h>>8)&255));
                    }
                    if(y%32==31)yield return true;
                }
                // Wrapped cap slopes share the flake tile. Neutral mips lose the small highlights.
                for(int i=1;i<=360;i++){
                    uint h=Cars128Kit.Style(i);
                    int u=(int)(h&127),v=(int)(h>>8&127);
                    float radius=1.1f+2.6f*Mathf.Pow((h>>16)/65535f,4);
                    for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
                        float r=(x*x+y*y)/(radius*radius);
                        if(r>=1)continue;
                        int j=((v+y)&127)*size+((u+x)&127);
                        float slope=116*Mathf.Clamp01((1-r)*4)/radius;
                        pixels[j].r=(byte)(128+x*slope);pixels[j].g=(byte)(128+y*slope);
                    }
                }
                grain.SetPixels32(pixels);grain.Apply(true,true);
                Shader.SetGlobalTexture(Paint133.Grain,grain);
                yield return true;
            }

            void Paint133Begin(){
                paint133Used=0;
                if(paint133Wet!=Valley.Wet)Shader.SetGlobalFloat(Paint133.Wet,paint133Wet=Valley.Wet);
                Homecoming.Game?.Paint133Garage();
            }
            void Paint133End(){
                if(!paint133Changed)return;
                paint133Changed=false;
                paint133Rows.SetPixelData(paint133Pixels,0);
                paint133Rows.Apply(false,false);
            }
            MaterialPropertyBlock Paint133Batch(int id,int count,bool wheel,bool lot){
                var shape=Paint133.Dimensions(id);
                if(wheel)shape=new Vector4(-1,sizes[id].radius,0,0);
                var state=new Vector4(.19f,.5f,Paint133.Cowl[id],0);
                bool mixed=count>1&&!wheel&&paint133Rows&&paint133Used+count<=paint133Pixels.Length;
                if(!wheel){
                    if(mixed)state.w=-1-paint133Used;
                    for(int i=0;i<(mixed?count:1);i++){
                        Vector4 film;
                        if(lot){
                            var m=matrices[i];
                            int key=Homecoming.Cars128Park(new Vector2(m.m03,-m.m23));
                            film=Homecoming.Game.Paint133Film(key,Cars128Kit.Style(key),m.GetPosition(),false,state.z);
                        }else film=poses[i].paint133Film;
                        if(mixed){
                            Color32 pixel=new Color(film.x,film.y,0,1);
                            var previous=paint133Pixels[paint133Used];
                            paint133Changed|=pixel.r!=previous.r||pixel.g!=previous.g||previous.a==0;
                            paint133Pixels[paint133Used++]=pixel;
                        }
                        else state=film;
                    }
                }
                paint133Block.Clear();
                paint133Block.SetVector(Paint133.Shape,shape);
                paint133Block.SetVector(Paint133.State,state);
                return paint133Block;
            }
            void Paint133View(MeshRenderer view,int id,Vector4 film,MaterialPropertyBlock block=null,int index=-1){
                if(block==null){block=paint133Block;block.Clear();}
                block.SetVector(Paint133.Shape,Paint133.Dimensions(id));
                block.SetVector(Paint133.State,film);
                if(index<0)view.SetPropertyBlock(block);
                else view.SetPropertyBlock(block,index);
            }
        }
    }
}
