using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Amherst.Net16;

// What the shelter game shows and sounds like, and how it travels in co-op (Shelter28.cs holds the game).
namespace Amherst {
    public sealed partial class Homecoming {
        sealed class Shelter28Falling{
            public Shelter28Stump stump;public GameObject go;public Rigidbody body;
            public Vector3 foot,dir;public float height,rest,age;public bool down,knocked;
        }
        readonly List<Shelter28Falling> shelter28Trunks=new List<Shelter28Falling>(4);
        readonly Dictionary<Shelter28Stump,GameObject> shelter28Cuts=new Dictionary<Shelter28Stump,GameObject>();
        readonly Dictionary<int,GameObject> shelter28LogViews=new Dictionary<int,GameObject>();
        readonly List<GameObject> shelter28Planks=new List<GameObject>();
        GameObject shelter28Root,shelter28AxeThere,shelter28AxeHeld,shelter28HammerHeld,shelter28NotchGo;
        Mesh shelter28Wedge;Material shelter28Pale;
        AudioSource shelter28Speaker;AudioClip[] shelter28Clips;
        bool shelter28Painting;

        internal int Shelter28Standing{get{int n=0;foreach(var t in shelter28Trunks)if(!t.down)n++;return n;}}
        internal int Shelter28Felled=>shelter28State.stumps.Count;

        // ------------------------------------------------------------ things on the ground
        GameObject Shelter28Make(GameObject from,string name){
            if(!from)return new GameObject(name);
            var go=Instantiate(from,shelter28Root.transform,false);
            go.name=name;go.SetActive(true);
            return go;
        }
        // Lays a model with its longest side along 'along', its middle at 'at'. The pivot of the models is not assumed.
        static void Shelter28Lay(GameObject go,Vector3 at,Vector3 along){
            if(!go)return;
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var b=Shelter28View.Measure(go,go.transform);
            var scale=go.transform.localScale;
            var size=Vector3.Scale(b.size,scale);
            var axis=size.x>=size.y&&size.x>=size.z?Vector3.right:size.y>=size.z?Vector3.up:Vector3.forward;
            var turn=Quaternion.FromToRotation(axis,along);
            go.transform.SetPositionAndRotation(at-turn*Vector3.Scale(b.center,scale),turn);
        }
        static float Shelter28Thick(GameObject go){
            var size=Vector3.Scale(Shelter28View.Measure(go,go.transform).size,go.transform.localScale);
            return Mathf.Min(size.x,Mathf.Min(size.y,size.z));
        }
        Vector3 Shelter28Ground(Vector2 map,float lift=0)=>data.World(map,lift);
        // A model stood on the ground at a map point.
        void Shelter28Stand(GameObject go,Vector2 map,float yaw,float wide=0){
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,yaw,0));
            var b=Shelter28View.Measure(go,shelter28Root.transform);
            if(wide>0&&b.size.x>.01f){
                float k=wide/Mathf.Max(b.size.x,b.size.z);
                go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(k,1,k));
                b=Shelter28View.Measure(go,shelter28Root.transform);
            }
            go.transform.position=Shelter28Ground(map)-new Vector3(b.center.x,b.min.y+.03f,b.center.z);
        }

        void Shelter28Props(){
            shelter28Root=new GameObject("Woods shelter things");
            float yaw=shelter28Site.turn.eulerAngles.y;
            var horse=Shelter28Make(shelter28Kit.sawhorse,"Sawhorse");
            Shelter28Stand(horse,Shelter28Horse,yaw);
            var block=Shelter28Make(shelter28Kit.stump,"Axe stump");
            Shelter28Stand(block,Shelter28AxeSpot,0,.5f);
            float top=Shelter28View.Measure(block,shelter28Root.transform).max.y;
            shelter28AxeThere=Shelter28Make(shelter28Kit.axe,"Axe in the stump");
            Shelter28Lay(shelter28AxeThere,new Vector3(Shelter28AxeSpot.x,top+.31f,-Shelter28AxeSpot.y),new Vector3(.35f,-1,.15f).normalized);
            shelter28AxeHeld=Shelter28Make(shelter28Kit.axe,"Axe in hand");
            shelter28HammerHeld=Shelter28Make(shelter28Kit.hammer,"Hammer in hand");
            shelter28AxeHeld.SetActive(false);shelter28HammerHeld.SetActive(false);
            foreach(var c in shelter28Root.GetComponentsInChildren<Collider>(true))if(c.transform.root==shelter28Root.transform&&c.gameObject.name.EndsWith("in hand",StringComparison.Ordinal))Destroy(c);
            foreach(var held in new[]{shelter28AxeHeld,shelter28HammerHeld})foreach(var c in held.GetComponentsInChildren<Collider>(true))Destroy(c);
            var go=new GameObject("shelter28 sound");go.transform.SetParent(shelter28Root.transform,false);
            shelter28Speaker=go.AddComponent<AudioSource>();
            shelter28Speaker.playOnAwake=false;shelter28Speaker.spatialBlend=.7f;shelter28Speaker.rolloffMode=AudioRolloffMode.Linear;
            shelter28Speaker.minDistance=4;shelter28Speaker.maxDistance=70;shelter28Speaker.dopplerLevel=0;
            if(!shelter28Painting){Hud.Paint+=Shelter28Paint;shelter28Painting=true;}
        }
        void Shelter28Things(){
            var s=shelter28State;
            shelter28AxeThere.SetActive(!s.axe);
            var keep=new HashSet<int>();
            foreach(var log in s.logs){
                keep.Add(log.id);
                if(!shelter28LogViews.TryGetValue(log.id,out var go))shelter28LogViews[log.id]=go=Shelter28Make(shelter28Kit.log,"Log");
                go.SetActive(log.by<0);
                if(log.by>=0)continue;
                var p=new Vector2(log.x,log.z);
                float a=log.yaw*Mathf.Deg2Rad;
                Shelter28Lay(go,Shelter28Ground(p,.16f),new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a)));
            }
            var old=new List<int>();
            foreach(var pair in shelter28LogViews)if(!keep.Contains(pair.Key)){Destroy(pair.Value);old.Add(pair.Key);}
            foreach(int id in old)shelter28LogViews.Remove(id);
            // Sawn boards, stacked beside the sawhorse.
            int want=Mathf.Min(40,s.boards);
            while(shelter28Planks.Count<want)shelter28Planks.Add(Shelter28Make(shelter28Kit.board,"Board"));
            var side=shelter28Site.turn*Vector3.right;var front=shelter28Site.turn*Vector3.forward;
            var stack=Shelter28Ground(shelter28Site.Map(Shelter28Site.Half+1.5f,-.6f));
            for(int i=0;i<shelter28Planks.Count;i++){
                shelter28Planks[i].SetActive(i<want);
                if(i<want)Shelter28Lay(shelter28Planks[i],stack+side*((i%5)*.19f-.38f)+Vector3.up*(.04f+i/5*.045f),front);
            }
        }

        // ------------------------------------------------------------ felled trees
        void Shelter28Stumps(bool first){
            foreach(var stump in shelter28State.stumps){
                if(shelter28Cuts.ContainsKey(stump))continue;
                var map=new Vector2(stump.x,-stump.z);
                var standing=town.Shelter28Nearest(map,.2f,out var tree)&&(tree.c-map).sqrMagnitude<.01f?tree:null;
                float wide=standing!=null?standing.r*2.3f:.45f;
                var root=Shelter28Make(shelter28Kit.stump,"Stump");
                Shelter28Stand(root,map,stump.dir*57,wide);
                shelter28Cuts[stump]=root;
                if(standing!=null){
                    if(first)town.Shelter28ClearAll(p=>(p-map).sqrMagnitude<.003f);
                    else Shelter28Topple(stump,standing);
                }
            }
            // Cut into logs: the lying trunk goes.
            for(int i=shelter28Trunks.Count-1;i>=0;i--)if(shelter28Trunks[i].stump.cut){Destroy(shelter28Trunks[i].go);shelter28Trunks.RemoveAt(i);}
            if(shelter28NotchGo)shelter28NotchGo.SetActive(false);
        }
        void Shelter28Topple(Shelter28Stump stump,Solid8Shape tree){
            if(!town.Solid8Hide(tree,out var mesh,out var bark,out var crown,out var leaves,out var drawn,out var whole))return;
            var foot=Shelter28Ground(tree.c,.3f);
            var go=new GameObject("Felled tree"){layer=Solid8DebrisLayer};
            go.transform.position=foot;
            var shape=new GameObject("Shape").transform;
            var scale=new Vector3(drawn.GetColumn(0).magnitude,drawn.GetColumn(1).magnitude,drawn.GetColumn(2).magnitude);
            shape.SetPositionAndRotation(drawn.GetColumn(3),Quaternion.LookRotation(drawn.GetColumn(2),drawn.GetColumn(1)));
            shape.localScale=scale;shape.SetParent(go.transform,true);
            if(whole){
                var still=new MaterialPropertyBlock();still.SetFloat("_Tree",-1);
                var copy=Instantiate(whole,shape,false);
                foreach(var r in copy.GetComponentsInChildren<Renderer>())r.SetPropertyBlock(still);
            }else foreach(var (part,paint) in new[]{(mesh,bark),(crown,leaves)}){
                if(!part)continue;
                var child=new GameObject("Part");child.transform.SetParent(shape,false);
                child.AddComponent<MeshFilter>().sharedMesh=part;
                var renderer=child.AddComponent<MeshRenderer>();
                var all=new Material[part.subMeshCount];
                for(int i=0;i<all.Length;i++)all[i]=paint;
                renderer.sharedMaterials=all;
            }
            float h=Mathf.Max(3,tree.y1-tree.y0-.4f);
            var dir=new Vector3(Mathf.Sin(stump.dir),0,-Mathf.Cos(stump.dir));
            // It comes to rest where the slope under its upper half is.
            float along=h*.65f;
            float drop=data.Height(tree.c+new Vector2(dir.x,-dir.z)*along)+.35f-foot.y;
            float rest=Mathf.Clamp(90-Mathf.Atan2(drop,along)*Mathf.Rad2Deg,60,125);
            var body=go.AddComponent<Rigidbody>();
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.mass=200;body.angularDamping=.05f;body.linearDamping=0;
            body.automaticCenterOfMass=false;body.centerOfMass=Vector3.up*h*.45f;
            body.automaticInertiaTensor=false;body.inertiaTensor=new Vector3(1,.05f,1)*(body.mass*h*h*.3f);
            var hinge=go.AddComponent<HingeJoint>();
            hinge.anchor=Vector3.zero;hinge.axis=Vector3.Cross(Vector3.up,dir).normalized;
            body.angularVelocity=hinge.axis*.22f;
            shelter28Trunks.Add(new Shelter28Falling{stump=stump,go=go,body=body,foot=foot,dir=dir,height=h,rest=rest});
            Shelter28Play(6,foot+Vector3.up);
        }
        void Shelter28Fall(float dt){
            foreach(var t in shelter28Trunks){
                if(t.down)continue;
                t.age+=dt;
                float angle=Vector3.Angle(t.go.transform.up,Vector3.up);
                if(!t.knocked&&angle>35&&walking){
                    var at=Shelter28Ground(player);
                    var d=new Vector2(at.x-t.foot.x,at.z-t.foot.z);var u=new Vector2(t.dir.x,t.dir.z);
                    float along=Vector2.Dot(d,u);
                    if(along>.8f&&along<t.height*Mathf.Sin(angle*Mathf.Deg2Rad)&&(d-u*along).magnitude<.9f){t.knocked=true;Shelter28Knock();}
                }
                if(angle<t.rest&&t.age<7)continue;
                t.down=true;
                Destroy(t.go.GetComponent<HingeJoint>());
                t.body.isKinematic=true;
                t.go.transform.rotation=Quaternion.AngleAxis(t.rest,Vector3.Cross(Vector3.up,t.dir).normalized);
                Shelter28Play(7,t.foot+t.dir*t.height*.5f);
            }
        }
        // The trunk on the ground close enough to cut up.
        Shelter28Stump Shelter28Lying(float reach){
            foreach(var t in shelter28Trunks){
                if(!t.down||t.stump.cut)continue;
                var at=Shelter28Ground(player);
                var d=new Vector2(at.x-t.foot.x,at.z-t.foot.z);var u=new Vector2(t.dir.x,t.dir.z);
                float along=Mathf.Clamp(Vector2.Dot(d,u),.5f,t.height*.8f);
                if((d-u*along).magnitude<reach)return t.stump;
            }
            return null;
        }
        // The notch: a pale wedge in the bark on the side the blows come from, deeper with each.
        void Shelter28Notch(Solid8Shape tree,float part){
            if(!shelter28NotchGo){
                shelter28Wedge=new Mesh{name="Notch",
                    vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.3f,.5f,.25f),new Vector3(.3f,.5f,.25f),new Vector3(-.3f,-.5f,.25f),new Vector3(.3f,-.5f,.25f)},
                    triangles=new[]{0,2,1,1,2,3,0,1,4,1,5,4,0,4,2,1,3,5}};
                shelter28Wedge.RecalculateNormals();
                shelter28Pale=Valley.NewMaterial("Lit");
                if(shelter28Pale){shelter28Pale.SetColor("_BaseColor",new Color(.78f,.6f,.36f));shelter28Pale.SetFloat("_Smoothness",.1f);shelter28Pale.SetFloat("_Cull",0);}
                shelter28NotchGo=new GameObject("Notch");shelter28NotchGo.transform.SetParent(shelter28Root.transform,false);
                shelter28NotchGo.AddComponent<MeshFilter>().sharedMesh=shelter28Wedge;
                shelter28NotchGo.AddComponent<MeshRenderer>().sharedMaterial=shelter28Pale;
            }
            var toward=(player-tree.c).normalized;
            var d=new Vector3(toward.x,0,-toward.y);
            var t=shelter28NotchGo.transform;
            t.SetPositionAndRotation(Shelter28Ground(tree.c,.85f)+d*(tree.r*1.04f),Quaternion.LookRotation(-d,Vector3.up));
            t.localScale=new Vector3(tree.r*1.5f,.06f+.18f*Mathf.Clamp01(part),Mathf.Max(.04f,tree.r*Mathf.Clamp01(part)));
            shelter28NotchGo.SetActive(true);
        }

        // ------------------------------------------------------------ the player, after the camera
        void Shelter28Late(float dt){
            if(shelter28View==null||!shelter28Near)return;
            var s=shelter28State;
            bool shown=walking&&walker&&walker.gameObject.activeSelf&&!Move10Limp&&activePerson!=null;
            bool sit=shelter28Doing==Shelter28Job.Sit;
            if(shown&&sit&&folk9Library!=null&&folk9Travelers[traveler]!=null){
                var seat=shelter28Site.World(shelter28Seats[shelter28Seat],0,-Shelter28Site.Deep+.42f);
                walker.SetPositionAndRotation(seat,shelter28Site.turn);
                var body=folk9Travelers[traveler];
                var clip=folk9Library.sets[body.gender]["sit_chair_idle_look_around"];
                folk9Me.Begin();folk9Me.Add(clip,Mathf.Repeat(shelter28Clock/clip.length,1),1);folk9Me.Apply(body);
            }
            bool carrying=shelter28Carry>=0;
            bool sawing=shelter28Doing==Shelter28Job.Saw,hammering=shelter28Doing==Shelter28Job.Hammer;
            var axe=shelter28AxeHeld;var hammer=shelter28HammerHeld;
            bool holdAxe=shown&&s.axe&&!carrying&&!sit&&!sawing&&!hammering&&Shelter28NextTask()>=0;
            axe.SetActive(holdAxe);hammer.SetActive(shown&&hammering);
            if(shown&&(holdAxe||hammering||sawing)){
                if(shelter28Since<Shelter28Swing)Street13Arm(activePerson,sawing?1:4,shelter28Since/Shelter28Swing);
                else if(sawing)Street13Arm(activePerson,1,.5f+.35f*shelter28Side);
                var hand=activePerson.right.wrist;
                var body=walker.forward;
                if(holdAxe)Shelter28Lay(axe,hand.position+body*.12f+Vector3.down*.12f,(Vector3.down+body*.8f).normalized);
                if(hammering)Shelter28Lay(hammer,hand.position+body*.1f,(Vector3.up+body*.7f).normalized);
            }
            // The log on the shoulder, or on the sawhorse.
            if(carrying&&shelter28LogViews.TryGetValue(shelter28Carry,out var log)){
                log.SetActive(true);
                if(sawing){
                    var horse=Shelter28Ground(Shelter28Horse);
                    Shelter28Lay(log,horse+Vector3.up*.97f+shelter28Site.turn*Vector3.right*(shelter28Side*.02f),shelter28Site.turn*Vector3.forward);
                }else if(walker)Shelter28Lay(log,walker.position+Vector3.up*1.55f+walker.right*.2f,walker.forward);
            }
            if(sit&&lens&&!walker.gameObject.activeSelf)lens.transform.position+=Vector3.down*.45f;
        }
        void Shelter28Unshow(){
            if(shelter28Painting){Hud.Paint-=Shelter28Paint;shelter28Painting=false;}
            foreach(var t in shelter28Trunks)if(t.go)Destroy(t.go);
            shelter28Trunks.Clear();shelter28Cuts.Clear();shelter28LogViews.Clear();shelter28Planks.Clear();
            if(shelter28Root)Destroy(shelter28Root);
            shelter28NotchGo=null;
            if(shelter28Wedge)Destroy(shelter28Wedge);if(shelter28Pale)Destroy(shelter28Pale);
            if(shelter28Clips!=null)foreach(var c in shelter28Clips)Destroy(c);
            shelter28Clips=null;
        }

        // ------------------------------------------------------------ display
        void Shelter28Paint(){
            if(page!=0||cleanFrame||!walking||!shelter28Near||shelter28View==null||up14)return;
            if((player-shelter28Site.centre).sqrMagnitude>Shelter28Woods*Shelter28Woods*1.3f)return;
            var layer=Hud.Layer("shelter28");
            var shade=new Color(.018f,.03f,.044f,.86f);
            var gold=new Color(1,.745f,.234f);var milk=new Color(1,.956f,.838f);
            float w=Hud.W,h=Hud.H;
            if(shelter28Goal.Length>0){
                var size=Hud.Measure(shelter28Goal,15,true);
                layer.Block(w*.5f-size.x*.5f-14,18,size.x+28,30,4,shade);
                layer.Word(shelter28Goal,w*.5f-size.x*.5f,18,size.x+4,30,15,milk,"heavy");
            }
            if(shelter28Prompt.Length>0){
                var size=Hud.Measure(shelter28Prompt,18,true);
                layer.Block(w*.5f-size.x*.5f-16,h-142,size.x+32,36,4,shade);
                layer.Word(shelter28Prompt,w*.5f-size.x*.5f,h-142,size.x+4,36,18,gold,"heavy");
            }
            if(shelter28Doing!=Shelter28Job.Hammer)return;
            const float wide=320;
            float x=w*.5f-wide*.5f,y=h-176;
            layer.Block(x-6,y-6,wide+12,26,4,shade);
            layer.Block(x+wide*(.5f-Shelter28Zone),y,wide*Shelter28Zone*2,14,2,new Color(.35f,.75f,.5f,.9f));
            layer.Block(x+wide*shelter28Mark-3,y-4,6,22,2,milk);
        }

        // ------------------------------------------------------------ sounds, made here: the project has no recordings of these
        // 0 chop, 1 saw, 2 nail, 3 log, 4 miss, 5 done, 6 crack, 7 crash
        void Shelter28Play(int kind,Vector3 at){
            if(!shelter28Speaker||AudioSettings.outputSampleRate<=0||Valley.Muted)return;
            shelter28Clips??=new[]{
                Shelter28Clip("chop",.22f,(t,n,low)=>(low*1.6f+Mathf.Sin(t*2*Mathf.PI*150)*.7f)*Mathf.Exp(-t*26)+n*Mathf.Exp(-t*140)*.6f),
                Shelter28Clip("saw",.28f,(t,n,low)=>(n-low)*.45f*Mathf.Sin(Mathf.PI*t/.28f)*(.6f+.4f*Mathf.Sin(t*2*Mathf.PI*55))),
                Shelter28Clip("nail",.2f,(t,n,low)=>Mathf.Sin(t*2*Mathf.PI*1750)*Mathf.Exp(-t*38)*.35f+low*Mathf.Exp(-t*45)*1.4f),
                Shelter28Clip("log",.3f,(t,n,low)=>(Mathf.Sin(t*2*Mathf.PI*(110-90*t))*.8f+low)*Mathf.Exp(-t*18)),
                Shelter28Clip("miss",.16f,(t,n,low)=>low*Mathf.Exp(-t*30)*1.5f),
                Shelter28Clip("done",.9f,(t,n,low)=>Mathf.Sin(t*2*Mathf.PI*(t<.25f?523:t<.5f?659:784))*.3f*Mathf.Exp(-(t%.25f)*7)*(1-t/.9f)),
                Shelter28Clip("crack",.7f,(t,n,low)=>n*(Mathf.Exp(-t*30)+(Mathf.Sin(t*71)>.93f?.7f:0)*Mathf.Exp(-t*4))*.8f),
                Shelter28Clip("crash",1.6f,(t,n,low)=>low*2.2f*Mathf.Exp(-t*3.5f)+(n-low)*.35f*Mathf.Exp(-t*2.2f)*Mathf.Min(1,t*12))
            };
            shelter28Speaker.transform.position=at;
            shelter28Speaker.PlayOneShot(shelter28Clips[kind],kind==7?1:.8f);
        }
        static AudioClip Shelter28Clip(string name,float seconds,Func<float,float,float,float> wave){
            const int rate=22050;
            var samples=new float[(int)(rate*seconds)];
            var random=new System.Random(name.Length*97+samples.Length);
            float low=0;
            for(int i=0;i<samples.Length;i++){
                float n=(float)random.NextDouble()*2-1;
                low+=(n-low)*.12f;
                samples[i]=Mathf.Clamp(wave(i/(float)rate,n,low),-1,1);
            }
            var clip=AudioClip.Create("shelter28 "+name,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        // ------------------------------------------------------------ co-op: the host holds the state
        float shelter28NetClock;int shelter28Sent=-1;bool shelter28WasGuest;
        void Shelter28Net(float dt){
            if(coop16Client)return;
            // Whoever left while carrying a log has dropped it.
            foreach(var log in shelter28State.logs)if(log.by>0&&!Coop16Player(log.by,out _,out _)){log.by=-1;shelter28Version++;}
            shelter28NetClock-=dt;
            if(shelter28Sent==shelter28Version&&shelter28NetClock>0)return;
            shelter28Sent=shelter28Version;shelter28NetClock=1.5f;
            var text=Encoding.UTF8.GetBytes(JsonUtility.ToJson(shelter28State));
            if(text.Length>Net16Session.MaxMessage-8||text.Length>ushort.MaxValue)return;
            var w=Coop16Begin16(C16Shelter);w.Byte(0);w.U16(text.Length);w.Bytes(text,0,text.Length);Coop16Send(w);
        }
        void Shelter28Ask(int what,float a,float b,float c){
            var w=Coop16Begin16(C16Shelter);w.Byte(what);w.F32(a);w.F32(b);w.F32(c);Coop16Send(w);
        }
        void Shelter28Hear(int from,Net16Reader r){
            int what=r.Byte();
            if(shelter28View==null){r.Ok=true;return;}
            if(coop16Client){
                if(what!=0)return;
                var bytes=new byte[r.U16()];
                for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)r.Byte();
                if(!r.Ok)return;
                var read=JsonUtility.FromJson<Shelter28State>(Encoding.UTF8.GetString(bytes));
                if(read?.placed==null)return;
                string now=JsonUtility.ToJson(shelter28State),next=JsonUtility.ToJson(read);
                if(now==next)return;
                if(!shelter28WasGuest){
                    shelter28WasGuest=true;shelter28Own=shelter28State;
                    // The host's woods, not ours: no falling for what was felled before we came.
                    shelter28Shown=-1;
                }
                // Keep the stump objects: the same stem is the same stump.
                for(int i=0;i<read.stumps.Count;i++){
                    var had=shelter28State.stumps.Find(q=>q.x==read.stumps[i].x&&q.z==read.stumps[i].z);
                    if(had!=null){had.cut=read.stumps[i].cut;read.stumps[i]=had;}
                }
                shelter28State=read;shelter28Version++;
                if(shelter28Carry>=0&&Shelter28FindLog(shelter28Carry)==null)shelter28Carry=-1;
            }else{
                float a=r.F32(),b=r.F32(-20000,30000),c=r.F32(-20000,30000);
                if(!r.Ok||what<1||what>8)return;
                Shelter28Apply(what,a,b,c,from);
            }
        }
        // Back in one's own game: one's own shelter again.
        void Shelter28Home(){
            shelter28Sent=-1;
            if(!shelter28WasGuest)return;
            shelter28WasGuest=false;
            if(shelter28View==null)return;
            var own=shelter28Own??new Shelter28State();
            Shelter28Dispose();
            shelter28State=own;shelter28Own=null;shelter28Carry=-1;shelter28Doing=Shelter28Job.None;
            Shelter28Setup();
        }

        // ------------------------------------------------------------ the map on the phone
        void Shelter28MapMark(){
            if(shelter28View==null)return;
            var p=i5aView.Project(shelter28Site.centre);
            if(!i5aView.Inside(p,-8))return;
            I5aDot(p,7,new Color(.55f,.78f,.4f),Shelter28Built?"Woods shelter. Repaired, allegedly.":"Broken shelter. Axe included.");
        }
    }
}
