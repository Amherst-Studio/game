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
            public List<Mesh> cuts;
            public Shelter28Stump stump;public GameObject go;public Rigidbody body;
            public Vector3 foot,dir;public float height,rest,age;public bool down,knocked;
        }
        readonly List<Shelter28Falling> shelter28Trunks=new List<Shelter28Falling>(4);
        readonly Dictionary<Shelter28Stump,GameObject> shelter28Cuts=new Dictionary<Shelter28Stump,GameObject>();
        readonly Dictionary<int,GameObject> shelter28LogViews=new Dictionary<int,GameObject>();
        readonly List<GameObject> shelter28Planks=new List<GameObject>();
        GameObject shelter28Root,shelter28AxeThere,shelter28AxeHeld,shelter28HammerHeld;
        Material shelter28Pale;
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
        // A model's size in its own space, measured once: logs and tools are laid every frame.
        readonly Dictionary<GameObject,Bounds> shelter28Sizes=new Dictionary<GameObject,Bounds>();
        Bounds Shelter28Size(GameObject go){
            if(shelter28Sizes.TryGetValue(go,out var b))return b;
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            return shelter28Sizes[go]=Shelter28View.Measure(go,go.transform);
        }
        // Lays a model with its longest side along 'along', its middle at 'at'. The pivot of the models is not assumed.
        void Shelter28Lay(GameObject go,Vector3 at,Vector3 along){
            if(!go)return;
            var b=Shelter28Size(go);
            var scale=go.transform.localScale;
            var size=Vector3.Scale(b.size,scale);
            var axis=size.x>=size.y&&size.x>=size.z?Vector3.right:size.y>=size.z?Vector3.up:Vector3.forward;
            var turn=Quaternion.FromToRotation(axis,along);
            go.transform.SetPositionAndRotation(at-turn*Vector3.Scale(b.center,scale),turn);
        }
        float Shelter28Thick(GameObject go){
            var size=Vector3.Scale(Shelter28Size(go).size,go.transform.localScale);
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
            Shelter28MakeSaw();
            foreach(var c in shelter28Root.GetComponentsInChildren<Collider>(true))if(c.transform.root==shelter28Root.transform&&c.gameObject.name.EndsWith("in hand",StringComparison.Ordinal))Destroy(c);
            foreach(var held in new[]{shelter28AxeHeld,shelter28HammerHeld})foreach(var c in held.GetComponentsInChildren<Collider>(true))Destroy(c);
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
            // Felled before we came, or in woods that were not loaded: the trunk lies there already, to be cut up.
            foreach(var stump in shelter28State.stumps)if(!stump.cut&&!shelter28Trunks.Exists(t=>t.stump==stump))Shelter28StandIn(stump);
            // Cut into logs: the lying trunk goes.
            for(int i=shelter28Trunks.Count-1;i>=0;i--)if(shelter28Trunks[i].stump.cut){Shelter28Release(shelter28Trunks[i]);shelter28Trunks.RemoveAt(i);}
            foreach(var mark in shelter28Marks)mark.go.SetActive(false);
            int index=0;
            foreach(var hit in shelter28State.notches){
                var map=new Vector2(hit.x,-hit.z);
                if(!town.Shelter28Nearest(map,.2f,out var stem)||(stem.c-map).sqrMagnitude>.003f)continue;
                Shelter28Notch(index,stem,new Vector2(-Mathf.Sin(hit.dir),-Mathf.Cos(hit.dir)),hit.points/(float)Shelter28Blows);
                if(index<shelter28Marks.Count)index++;
            }
        }
        // A lying trunk made of two logs, where the cut will leave them (Shelter28Apply, 4).
        void Shelter28StandIn(Shelter28Stump stump){
            var map=new Vector2(stump.x,-stump.z);
            var dir=new Vector3(Mathf.Sin(stump.dir),0,-Mathf.Cos(stump.dir));
            var go=new GameObject("Felled tree");go.transform.SetParent(shelter28Root.transform,false);
            for(int k=0;k<2;k++){
                var log=Shelter28Make(shelter28Kit.log,"Log");log.transform.SetParent(go.transform,true);
                Shelter28Lay(log,Shelter28Ground(map+new Vector2(Mathf.Sin(stump.dir),Mathf.Cos(stump.dir))*(2.2f+2.6f*k),.2f),dir);
            }
            shelter28Trunks.Add(new Shelter28Falling{stump=stump,go=go,foot=Shelter28Ground(map,.3f),dir=dir,height=8,rest=90,down=true,knocked=true});
        }
        void Shelter28Topple(Shelter28Stump stump,Solid8Shape tree){
            town.Fix126RememberCut(tree);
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
            var cuts=new List<Mesh>();
            foreach(var filter in shape.GetComponentsInChildren<MeshFilter>(true)){
                bool wood=whole?filter.name.StartsWith("Wood_",StringComparison.Ordinal):filter.sharedMesh==mesh;
                if(!wood)continue;
                var local=filter.transform.InverseTransformPoint(Shelter28Ground(tree.c,.85f));
                Shelter28Slice(filter,local.y,cuts);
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
            shelter28Trunks.Add(new Shelter28Falling{stump=stump,go=go,cuts=cuts,body=body,foot=foot,dir=dir,height=h,rest=rest});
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
        static bool Shed133Beside(Vector2 d,Vector2 u,float height,float reach){
            float along=Mathf.Clamp(Vector2.Dot(d,u),.5f,height*.8f);
            return (d-u*along).sqrMagnitude<reach*reach;
        }
        Shelter28Stump Shelter28Lying(float reach){
            foreach(var t in shelter28Trunks){
                if(!t.down||t.stump.cut)continue;
                var at=Shelter28Ground(player);
                var d=new Vector2(at.x-t.foot.x,at.z-t.foot.z);var u=new Vector2(t.dir.x,t.dir.z);
                if(Shed133Beside(d,u,t.height,reach))return t.stump;
            }
            return null;
        }
        static void Shelter28Release(Shelter28Falling t){
            if(t.cuts!=null)foreach(var mesh in t.cuts)Destroy(mesh);
            if(t.go)Destroy(t.go);
        }
        Material Shelter28EndGrain(){
            if(!shelter28Pale){
                shelter28Pale=Valley.NewMaterial("Lit");
                shelter28Pale.SetColor("_BaseColor",new Color(.78f,.6f,.36f));
                shelter28Pale.SetFloat("_Smoothness",.1f);
            }
            return shelter28Pale;
        }
        // Cut only the falling instance, including every wood LOD and its shadow caster.
        // Keep the bark UVs across the cut and give the fresh end its own flat normals.
        void Shelter28Slice(MeshFilter filter,float y,List<Mesh> cuts){
            var source=filter.sharedMesh;
            if(source.bounds.min.y>=y)return;
            if(!source.isReadable){Debug.LogError("Shelter28: reimport unreadable wood "+source.name);return;}
            var v=new List<Vector3>();var uv=new List<Vector2>();var n=new List<Vector3>();var tangent=new List<Vector4>();
            source.GetVertices(v);source.GetUVs(0,uv);source.GetNormals(n);source.GetTangents(tangent);
            int groups=source.subMeshCount;
            var faces=new List<int>[groups+1];var rim=new List<int>();var poly=new int[4];
            int Cross(int a,int b){
                float t=(y-v[a].y)/(v[b].y-v[a].y);
                if(uv.Count!=0)uv.Add(Vector2.Lerp(uv[a],uv[b],t));
                if(n.Count!=0)n.Add(Vector3.Lerp(n[a],n[b],t).normalized);
                if(tangent.Count!=0)tangent.Add(Vector4.Lerp(tangent[a],tangent[b],t));
                v.Add(Vector3.Lerp(v[a],v[b],t));return v.Count-1;
            }
            for(int j=0;j<groups;j++){
                var tri=source.GetTriangles(j);var dst=faces[j]=new List<int>(tri.Length);
                for(int i=0;i<tri.Length;i+=3){
                    int count=0,a=tri[i+2];
                    for(int k=0;k<3;k++){
                        int b=tri[i+k];
                        if((v[a].y>=y)!=(v[b].y>=y)){
                            int edge=Cross(a,b);poly[count++]=edge;rim.Add(edge);
                        }
                        if(v[b].y>=y)poly[count++]=b;
                        a=b;
                    }
                    for(int k=2;k<count;k++){dst.Add(poly[0]);dst.Add(poly[k-1]);dst.Add(poly[k]);}
                }
            }
            if(rim.Count==0){if(source.bounds.max.y<=y)filter.gameObject.SetActive(false);return;}
            var centre=Vector3.zero;foreach(int index in rim)centre+=v[index];centre/=rim.Count;
            var cap=faces[groups]=new List<int>();
            int End(Vector3 point){
                if(uv.Count!=0)uv.Add(new Vector2(point.x,point.z));
                if(n.Count!=0)n.Add(Vector3.down);
                if(tangent.Count!=0)tangent.Add(new Vector4(1,0,0,1));
                v.Add(point);return v.Count-1;
            }
            int hub=End(centre);
            for(int i=0;i<rim.Count;i+=2){
                int a=End(v[rim[i]]),b=End(v[rim[i+1]]);
                if(Vector3.Cross(v[a]-centre,v[b]-centre).y>0)(a,b)=(b,a);
                cap.Add(hub);cap.Add(a);cap.Add(b);
            }
            var cut=new Mesh{name="Felled "+source.name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            cuts.Add(cut);cut.SetVertices(v);
            if(n.Count!=0)cut.SetNormals(n);
            if(uv.Count!=0)cut.SetUVs(0,uv);
            if(tangent.Count!=0)cut.SetTangents(tangent);
            cut.subMeshCount=groups+1;
            for(int i=0;i<=groups;i++)cut.SetTriangles(faces[i],i,false);
            cut.RecalculateBounds();filter.sharedMesh=cut;
            var renderer=filter.GetComponent<MeshRenderer>();var paints=renderer.sharedMaterials;
            Array.Resize(ref paints,groups+1);paints[groups]=Shelter28EndGrain();renderer.sharedMaterials=paints;
        }

        // A horizontal section of the actual near wood, in metres facing the worker.
        // Interpolate the near intersection at each column of the notch, including on leaning stems.
        readonly List<Vector2> shelter28Section=new List<Vector2>();
        readonly List<Vector3> shelter28Vertices=new List<Vector3>();
        readonly List<int> shelter28Indices=new List<int>();
        Mesh shelter28WoodMesh;
        bool Shelter28Bark(Solid8Shape tree,Vector2 toward,out Vector3 contact,out float width,out Quaternion turn){
            var mesh=town.Shelter28Wood(tree,out var pose,out _);
            var root=Shelter28Ground(tree.c,.85f);
            contact=root;width=0;
            turn=Quaternion.LookRotation(new Vector3(toward.x,0,-toward.y),Vector3.up);
            if(!mesh||!mesh.isReadable)return false;
            if(shelter28WoodMesh!=mesh){
                mesh.GetVertices(shelter28Vertices);mesh.GetTriangles(shelter28Indices,0);
                shelter28WoodMesh=mesh;
            }
            float y=pose.inverse.MultiplyPoint3x4(root).y;
            var toFace=Matrix4x4.TRS(root,turn,Vector3.one).inverse*pose;
            var section=shelter28Section;section.Clear();
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            var tri=shelter28Indices;
            for(int i=0;i<tri.Count;i+=3){
                var a=shelter28Vertices[tri[i+2]];
                for(int k=0;k<3;k++){
                    var b=shelter28Vertices[tri[i+k]];
                    if((a.y<y)!=(b.y<y)){
                        var q=toFace.MultiplyPoint3x4(Vector3.Lerp(a,b,(y-a.y)/(b.y-a.y)));
                        section.Add(new Vector2(q.x,q.z));lo=Mathf.Min(lo,q.x);hi=Mathf.Max(hi,q.x);
                    }
                    a=b;
                }
            }
            if(section.Count==0)return false;
            float x=(lo+hi)*.5f,z=Shelter28Surface(x);
            if(float.IsNegativeInfinity(z))return false;
            width=hi-lo;
            contact=root+turn*new Vector3(x,0,z);return true;
        }
        float Shelter28Surface(float x){
            float z=float.NegativeInfinity;
            for(int i=0;i<shelter28Section.Count;i+=2){
                var a=shelter28Section[i];var b=shelter28Section[i+1];
                if((a.x<x)==(b.x<x))continue;
                z=Mathf.Max(z,Mathf.Lerp(a.y,b.y,(x-a.x)/(b.x-a.x)));
            }
            return z;
        }

        sealed class Shelter28Mark {
            public GameObject go;public Mesh wedge;public Vector3 bark;public float width;
            public readonly Vector3[] vertices=new Vector3[27];
        }
        readonly List<Shelter28Mark> shelter28Marks=new List<Shelter28Mark>();
        void Shelter28Notch(int index,Solid8Shape tree,Vector2 toward,float part){
            if(!Shelter28Bark(tree,toward,out var contact,out float width,out var turn))return;
            if(index==shelter28Marks.Count){
                var go=new GameObject("Notch");go.transform.SetParent(shelter28Root.transform,false);
                var mesh=new Mesh{name="Bark cut"};
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=Shelter28EndGrain();
                var made=new Shelter28Mark{go=go,wedge=mesh};shelter28Marks.Add(made);
                mesh.vertices=made.vertices;
                var triangles=new List<int>();
                for(int i=0;i<8;i++)for(int j=0;j<2;j++){
                    int k=i*3+j;triangles.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+4});
                }
                mesh.SetTriangles(triangles,0);
            }
            var mark=shelter28Marks[index];
            mark.go.transform.SetPositionAndRotation(contact,turn);mark.bark=contact;mark.width=width;
            var mid=Quaternion.Inverse(turn)*(contact-Shelter28Ground(tree.c,.85f));
            for(int i=0;i<=8;i++){
                float t=(i-4)*.25f,x=t*width*(.21f+.16f*part);
                float z=Shelter28Surface(mid.x+x)-mid.z;
                if(float.IsNegativeInfinity(z))z=-.02f;
                float h=(.034f+.075f*part)*(1-.8f*t*t);
                mark.vertices[3*i]=new Vector3(x,-h,z-.005f);
                mark.vertices[3*i+1]=new Vector3(x,0,z+.006f-.009f*t*t*t*t);
                mark.vertices[3*i+2]=new Vector3(x,h,z-.005f);
            }
            mark.wedge.vertices=mark.vertices;mark.wedge.RecalculateBounds();mark.wedge.RecalculateNormals();
            mark.go.SetActive(true);
        }

        void Shelter28Unshow(){
            if(shelter28Painting){Hud.Paint-=Shelter28Paint;shelter28Painting=false;}
            foreach(var t in shelter28Trunks)Shelter28Release(t);
            shelter28Trunks.Clear();shelter28Cuts.Clear();shelter28LogViews.Clear();shelter28Planks.Clear();shelter28Sizes.Clear();
            Array.Clear(shelter28Tools,0,shelter28Tools.Length);
            Shelter28DropSaw();
            if(shelter28Root)Destroy(shelter28Root);
            foreach(var mark in shelter28Marks)Destroy(mark.wedge);
            shelter28Marks.Clear();
            if(shelter28Pale)Destroy(shelter28Pale);
        }

        // ------------------------------------------------------------ display
        void Shelter28Paint(){
            if(page!=0||cleanFrame||!Shelter28Afoot||!shelter28Near||shelter28View==null||up14)return;
            if((player-shelter28Site.centre).sqrMagnitude>Shelter28Woods*Shelter28Woods*1.3f)return;
            var layer=Hud.Layer("shelter28");
            var shade=new Color(.018f,.03f,.044f,.86f);
            var gold=new Color(1,.745f,.234f);var milk=new Color(1,.956f,.838f);
            float w=Hud.W,h=Hud.H;
            if(shelter28Goal.Length>0){
                var size=Hud.Measure(shelter28Goal,15,true);
                layer.Block(w*.5f-size.x*.5f-14,66,size.x+28,30,4,shade);
                layer.Word(shelter28Goal,w*.5f-size.x*.5f,66,size.x+4,30,15,milk,"heavy");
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

        // Keep the sound indices shared with guests.
        static readonly string[] shelterSounds76={"chop","saw","nail","wood","swish","passed","tree","fall_grass"};
        void Shelter28Play(int kind,Vector3 at){
            if(kind==5)Ui76("passed");
            else Fx76(shelterSounds76[kind],at,kind==7?1:.8f);
        }

        // ------------------------------------------------------------ co-op: the host holds the state
        // Message C16Shelter: 0 the state (host), 9 found it (as an action), 10 a sound, 11 it is finished (host).
        float shelter28NetClock;int shelter28Sent=-1;bool shelter28WasGuest,shelter28Heard;
        void Shelter28Net(float dt){
            if(coop16Client||shelter28View==null)return;
            if(!town.Shed133Ready)for(int i=1;i<coop16Guests.Length;i++){
                if(!Coop16Player(i,out var at,out _)||(at-shelter28Site.centre).sqrMagnitude>Shelter28Far*Shelter28Far)continue;
                town.Shed133Warm(shelter28Site.centre,Shelter28Woods);
                break;
            }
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
        // The sound of this player's own work, here and for the others.
        void Shelter28Sound(int kind){
            Shelter28Play(kind,walker.position);
            if(!coop16On)return;
            var w=Coop16Begin16(C16Shelter);w.Byte(10);w.Byte(Coop16Me);w.Byte(kind);w.F32(player.x);w.F32(player.y);Coop16Send(w,false);
        }
        internal int Shelter28Heard10;               // for the checks: sounds of the others
        void Shelter28Noise(int from,Net16Reader r){
            int who=r.Byte(),kind=r.Byte();
            var at=new Vector2(r.F32(-20000,30000),r.F32(-20000,30000));
            if(!Coop29Done(r,kind<=4&&Coop29PlayerSeat(who)))return;
            if(!coop16Client){
                var g=coop16Guests[from];
                if(who!=from||!g.heard||(at-g.map).sqrMagnitude>12*12||!g.server130Sound.Take(Coop16Now))return;
                var w=Coop16Begin16(C16Shelter);w.Byte(10);w.Byte(who);w.Byte(kind);w.F32(at.x);w.F32(at.y);
                coop16.SendAll(w.Data,w.Length,false,from);
            }
            if(coop16ServerOn||(at-player).sqrMagnitude>70*70)return;
            Shelter28Heard10++;
            Shelter28Play(kind,Shelter28Ground(at,1));
        }
        void Shelter28Hear(int from,Net16Reader r){
            int what=r.Byte();
            if(shelter28View==null)return;
            if(what==10){Shelter28Noise(from,r);return;}
            if(coop16Client){
                if(what==11){
                    if(!Shelter28PaidHere){Shelter28PaidHere=true;Shelter28PayOut();}
                    return;
                }
                if(what!=0)return;
                int length=r.U16();
                if(!r.Ok||length!=r.Left||length>Net16Session.MaxMessage-8){r.Ok=false;return;}
                var read=JsonUtility.FromJson<Shelter28State>(Encoding.UTF8.GetString(r.Data,r.At,length));
                r.At+=length;
                if(read?.placed==null)return;
                read.notches??=new List<Shelter28Notching>();
                if(!shelter28Heard){
                    // The host's woods, not ours: everything is set up afresh, with no falling for what was felled before.
                    shelter28Heard=true;
                    Shelter28Dispose();shelter28State=read;Shelter28Setup();
                    return;
                }
                // The host did not give us that log, or somebody else has it.
                if(shelter28Carry>=0){
                    var mine=read.logs.Find(q=>q.id==shelter28Carry);
                    if(mine==null||mine.by>=0&&mine.by!=Coop16Me||mine.by<0&&Time.unscaledTime>shelter28CarryAt+2){
                        shelter28Carry=-1;shelter28Pace=1;
                        if(shelter28Doing==Shelter28Job.Saw)shelter28Doing=Shelter28Job.None;
                        if(mine!=null&&mine.by>=0)Tell("Someone else has that log.",3);
                    }
                }
                if(JsonUtility.ToJson(shelter28State)==JsonUtility.ToJson(read))return;
                // Keep the stump objects: the same stem is the same stump.
                for(int i=0;i<read.stumps.Count;i++){
                    var had=shelter28State.stumps.Find(q=>q.x==read.stumps[i].x&&q.z==read.stumps[i].z);
                    if(had!=null){had.cut=read.stumps[i].cut;read.stumps[i]=had;}
                }
                shelter28State=read;shelter28Version++;
            }else{
                float a=r.F32(0,1000000),b=r.F32(-20000,30000),c=r.F32(-20000,30000);
                if(!Coop29Done(r,coop16.ReliableId>=0&&what>=1&&what<=9&&a==(int)a&&
                    (what!=2||a==1||a==2)&&(what!=7&&what!=8||b==0||b==1)))return;
                if(!coop16Guests[from].server130Build.Take(Coop16Now))return;
                if(!Shelter28May(what,(int)a,ref b,ref c,from))return;
                Shelter28Apply(what,a,b,c,from);
            }
        }
        internal bool Shed133JobTree(Vector2 p)=>(p-shelter28Site.centre).sqrMagnitude<=Shelter28Woods*Shelter28Woods&&!shelter28Site.Cleared(p);
        bool Shed133OwnAx(Coop16Guest guest){
            if(guest.pose.held!=Arms29.Rows[Shelter28Ax].wire||
               (guest.flags&(F16Walking|F16Riding|F16Down|F16Indoors))!=F16Walking||Shelter28NextTask()<0)return false;
            var stems=town.Shed133Stems;
            for(int i=0;i<stems.Count;i++){
                var tree=stems[i];
                var d=guest.map-tree.at;
                float reach=1.3f+tree.radius;
                if(d.sqrMagnitude<reach*reach&&!Shelter28Gone(tree.at))return true;
                foreach(var stump in shelter28State.stumps){
                    if(stump.cut||Mathf.Abs(stump.x-tree.at.x)>=.05f||Mathf.Abs(stump.z+tree.at.y)>=.05f)continue;
                    // Rejoining replaces a fallen tree with an eight-meter trunk.
                    var u=new Vector2(Mathf.Sin(stump.dir),Mathf.Cos(stump.dir));
                    if(Shed133Beside(d,u,Mathf.Max(8,tree.height),1.7f))return true;
                }
            }
            return false;
        }
        // A guest may only do what they are standing near (with room for a late message).
        bool Shelter28May(int what,int id,ref float b,ref float c,int from){
            var g=coop16Guests[from];
            if(g==null||!g.heard)return false;
            var at=g.map;
            bool Near(Vector2 p,float reach)=>(p-at).sqrMagnitude<reach*reach;
            var log=Shelter28FindLog(id);
            switch(what){
                case 1:return Near(Shelter28AxeSpot,5)||Shed133OwnAx(g);
                case 2:{
                    var stem=new Vector2(b,-c);
                    // Only canonical tree positions may add lasting cuts to the world.
                    if(!shelter28State.axe||!Near(stem,6)||shelter28State.stumps.Count>=128)return false;
                    var stems=town.Shed133Stems;
                    for(int i=0;i<stems.Count;i++){
                        var p=stems[i].at;
                        if((p-stem).sqrMagnitude>.003f||!Near(p,6)||Shelter28Gone(p))continue;
                        b=p.x;c=-p.y;return true;
                    }
                    return false;
                }
                case 3:
                    if(log==null||!Near(new Vector2(log.x,log.z),5))return false;
                    foreach(var held in shelter28State.logs)if(held.by==from&&held.id!=id)return false;
                    return true;
                case 4:return Near(new Vector2(b,-c),30);        // a trunk is long
                case 5:
                    if(log==null)return false;
                    // Carried away by a jump across the map: it stays where it was picked up.
                    if(!Near(new Vector2(b,c),8)){b=log.x;c=log.z;}
                    return true;
                case 6:return Near(Shelter28Horse,6);
                case 7:case 8:return shelter28Site.Inside(at,6);
                case 9:return Near(shelter28Site.centre,30);
            }
            return false;
        }
        // Joining a friend: what is in one's hands is put down at home first, and one's own shelter is set aside.
        void Shelter28Join(){
            var log=Shelter28FindLog(shelter28Carry);
            if(log!=null){log.by=-1;log.x=player.x;log.z=player.y;shelter28Version++;}
            shelter28Strike=0;shelter28Chopped=9;shelter28Carry=-1;shelter28Pace=1;shelter28Doing=Shelter28Job.None;shelter28Aim=null;shelter28Points=0;shelter28Seat=-1;
            shelter28Met=shelter28Busy=shelter28Heard=false;
            if(shelter28View==null)return;
            Shelter28Save();
            shelter28Own=JsonUtility.FromJson<Shelter28State>(JsonUtility.ToJson(shelter28State));
            shelter28WasGuest=true;
        }
        // A guest has left: what they carried lies where they stood.
        void Shelter28Left(int id){
            var g=coop16Guests[id];
            foreach(var log in shelter28State.logs)if(log.by==id){
                log.by=-1;
                if(g!=null&&g.heard){log.x=g.map.x;log.z=g.map.y;}
                shelter28Version++;
            }
        }
        // Back in one's own game: one's own shelter again.
        void Shelter28Home(){
            shelter28Sent=-1;shelter28Heard=false;
            if(!shelter28WasGuest){
                // The session we hosted is over: nobody else holds a log any more.
                foreach(var log in shelter28State.logs)if(log.by>0){log.by=-1;shelter28Version++;}
                return;
            }
            shelter28WasGuest=false;
            if(shelter28View==null)return;
            var own=shelter28Own??new Shelter28State();
            Shelter28Dispose();
            foreach(var log in own.logs)log.by=-1;
            shelter28State=own;shelter28Own=null;shelter28Carry=-1;shelter28Pace=1;shelter28Doing=Shelter28Job.None;shelter28Met=false;
            Shelter28Setup();
        }

        // ------------------------------------------------------------ the dedicated server holds it like a host
        void Shelter28ServerTick(float dt){
            if(shelter28View==null){if(!shelter28Told)Shelter28Setup();return;}
            Shelter28Net(dt);
        }
        void Shelter28ServerWrite(Valley.Store store){
            if(shelter28View!=null)store.SetString("shelter28",JsonUtility.ToJson(shelter28State));
        }
        void Shelter28ServerRead(Valley.Store store){
            if(!store.Has("shelter28"))return;
            Shelter28State read=null;
            try{read=JsonUtility.FromJson<Shelter28State>(store.GetString("shelter28"));}
            catch(ArgumentException e){Debug.LogWarning("AMHERST shelter28 server save unreadable: "+e.Message);}
            if(read?.placed==null)return;
            Shelter28Setup();
            if(shelter28View==null)return;
            shelter28State=read;read.notches??=new List<Shelter28Notching>();
            foreach(var log in read.logs)log.by=-1;
            foreach(var stump in read.stumps.ToArray())if(!stump.cut)Shelter28Apply(4,0,stump.x,stump.z,0);
            town.Shelter28ClearAll(Shelter28Gone);
            shelter28Version++;
            Debug.Log($"AMHERST shelter28 server: parts {read.placed.Count} stumps {read.stumps.Count} boards {read.boards}");
        }

        // ------------------------------------------------------------ the map on the phone
        void Shelter28MapMark(){
            if(shelter28View==null)return;
            var p=i5aView.Project(shelter28Site.centre);
            if(!i5aView.Inside(p,-8))return;
            I5aDot(p,7,new Color(.55f,.78f,.4f),Shelter28Built?"Gazebo in the woods. Repaired, allegedly.":"Broken gazebo. Axe included.");
        }
    }
}
