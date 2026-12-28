using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// The nine found weapons as they are seen: our own shapes (Arms29Models), or the Asset Store art where
// somebody has restored it to Resources/Arms29 (never in Git). Lying, on a rack, and in the hand.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Arms29Piece { public Mesh mesh;public Material first,second;public Matrix4x4 local;public string name; }

        readonly Arms29Piece[][] arms29Pieces=new Arms29Piece[Arms29.Count*2][];   // near, far
        readonly List<Object> arms29Made=new();
        readonly Material[] arms29Paints=new Material[6];
        readonly Material[] arms29PackMats=new Material[Arms29.Count];
        readonly Street20Props arms29HandProps=new();

        partial void Arms29ArtStart(){}
        partial void Arms29ArtDispose(){
            arms29HandProps.Dispose();
            foreach(var o in arms29Made)if(o)Destroy(o);
            arms29Made.Clear();
            System.Array.Clear(arms29Pieces,0,arms29Pieces.Length);
            System.Array.Clear(arms29Paints,0,arms29Paints.Length);
            System.Array.Clear(arms29PackMats,0,arms29PackMats.Length);
        }

        // 'at' is the pose of the right hand: muzzle or head along its forward, top along its up.
        // 'work' 0..1: barrels broken open, cylinder swung out, bolt drawn, magazine out.
        partial void Arms29ArtPut(Street20Props into,int row,Matrix4x4 at,float work,bool far){
            if(row==1){if(knife20Mesh)into.Put(knife20Mesh,knife20Brass,at,knife20Steel,cast:!far);return;}
            if(row==7){into.Put(guns27Mesh,guns27Steel,at,guns27Grip,cast:!far);return;}
            if(row<=0||row>=Arms29.Count)return;
            var pieces=arms29Pieces[row*2+(far?1:0)]??Arms29Load(row,far);
            for(int i=0;i<pieces.Length;i++){
                ref readonly var p=ref pieces[i];
                var pose=work>0&&p.name!="Body"?at*Arms29Moved(row,p.name,Mathf.Clamp01(work))*p.local:at*p.local;
                into.Put(p.mesh,p.first,pose,p.second,cast:!far);
            }
        }

        static Matrix4x4 Arms29Moved(int row,string part,float work){
            var hinge=Arms29Models.Of[row].hinge;
            Matrix4x4 About(Quaternion turn)=>Matrix4x4.Translate(hinge)*Matrix4x4.Rotate(turn)*Matrix4x4.Translate(-hinge);
            switch(part){
                case "Barrels":return About(Quaternion.Euler(35*work,0,0));
                case "Cylinder":return About(Quaternion.Euler(0,0,80*work));
                case "Magazine":return Matrix4x4.Translate(new Vector3(0,-.2f*work,0));
                case "Bolt":
                    // The rifle's turns up first, then comes back. The other one only slides.
                    return row==10?Matrix4x4.Translate(new Vector3(0,0,-.08f*Mathf.Clamp01(work*2-1)))*About(Quaternion.Euler(0,0,60*Mathf.Clamp01(work*2)))
                        :Matrix4x4.Translate(new Vector3(0,0,-.045f*work));
                default:return Matrix4x4.identity;
            }
        }

        Arms29Piece[] Arms29Load(int row,bool far){
            var found=Arms29Pack(row,far);
            bool pack=found!=null;
            if(!pack)found=Arms29Own(row,far);
            if(!far)Debug.Log($"AMHERST arms29 art: {Arms29.Rows[row].art} {(pack?"from Resources/Arms29":"own shape")}");
            return arms29Pieces[row*2+(far?1:0)]=found;
        }

        Material Arms29Paint(Arms29Models.Paint paint){
            int i=(int)paint;
            if(arms29Paints[i])return arms29Paints[i];
            var c=Arms29Models.Paints[i];
            var m=Street13Paint(new Color(c[0],c[1],c[2]),c[4]);
            if(m){m.SetFloat("_Metallic",c[3]);arms29Made.Add(m);}
            return arms29Paints[i]=m;
        }

        Arms29Piece[] Arms29Own(int row,bool far){
            var parts=Arms29Models.Make(row,far);
            if(parts==null)return System.Array.Empty<Arms29Piece>();
            var list=new Arms29Piece[parts.Count];
            for(int i=0;i<parts.Count;i++){
                var part=parts[i];
                var mesh=new Mesh{name="Arms29 "+Arms29.Rows[row].art+" "+part.name,vertexBufferTarget=LitMesh.Vertices,indexBufferTarget=LitMesh.Indices};
                mesh.SetVertices(part.v);mesh.subMeshCount=2;mesh.SetTriangles(part.a,0);mesh.SetTriangles(part.b,1);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                arms29Made.Add(mesh);
                list[i]=new Arms29Piece{mesh=mesh,name=part.name,local=Matrix4x4.identity,
                    first=Arms29Paint(Arms29Models.Of[row].a),second=Arms29Paint(Arms29Models.Of[row].b)};
            }
            return list;
        }

        // Null where the restored art is not there.
        Arms29Piece[] Arms29Pack(int row,bool far){
            string name="Arms29/arms29_"+Arms29.Rows[row].art;
            var model=Resources.Load<GameObject>(far?name+"_far":name);
            var color=model?Resources.Load<Texture2D>(name+"_color"):null;
            if(!color)return null;
            var material=arms29PackMats[row];
            if(!material){
                material=Valley.NewMaterial("Lit");
                if(!material)return null;
                arms29Made.Add(material);arms29PackMats[row]=material;
                material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",color);
                var normal=Resources.Load<Texture2D>(name+"_normal");
                if(normal){material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");}
                var mask=Resources.Load<Texture2D>(name+"_mask");   // R metal, G occlusion, A smoothness
                if(mask){
                    material.SetTexture("_MetallicGlossMap",mask);material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    material.SetTexture("_OcclusionMap",mask);material.EnableKeyword("_OCCLUSIONMAP");
                    material.SetFloat("_Smoothness",1);
                }
            }
            var root=model.transform.worldToLocalMatrix;
            var filters=model.GetComponentsInChildren<MeshFilter>(true);
            var list=new Arms29Piece[filters.Length];
            for(int i=0;i<filters.Length;i++)
                list[i]=new Arms29Piece{mesh=filters[i].sharedMesh,first=material,
                    name=far?"Body":filters[i].name,local=root*filters[i].transform.localToWorldMatrix};
            return list;
        }

        // ------------------------------------------------------------ in the hand, carried (not aimed)
        // The found weapon the player has drawn. Called after the bodies are posed.
        void Arms29HandLate(float dt){
            int row=arms29Held;
            bool shown=row>1&&row!=7&&!(row==2&&street13Bat)&&Arms29Owns(row)&&Arms29CanHold&&!Guns27Out&&!Knife20Drawn
                &&walker!=null&&walker.gameObject.activeSelf&&activePerson!=null;
            if(shown&&dt<=0)return;   // time stands still: what was drawn last stays
            if(shown){
                var carried=walker.position-arms29CarriedAt;
                float run=Mathf.Clamp01((new Vector2(carried.x,carried.z).magnitude/dt-2)/2);
                arms29CarriedAt=walker.position;
                Arms29ArtCarry(arms29HandProps,activePerson,row,run,0);
            }
            arms29HandProps.Finish();
        }
        Vector3 arms29CarriedAt;

        // Any character: the weapon of 'row' held ready, on top of whatever the body is doing.
        // Long guns take their place first and both hands go to them; the rest sit in the right palm.
        void Arms29ArtCarry(Street20Props into,CastRig rig,int row,float run,float work){
            if(rig==null||rig.right==null||rig.right.wrist==null)return;
            var body=rig.body;var f=body.forward;var r=body.right;var up=Vector3.up;
            Vector3 aim,origin;
            bool longGun=Arms29.Rows[row].hands==Arms29.Grip.Apart;
            if(longGun){
                float scale=rig.WorldSize;
                origin=rig.pelvis.position+(r*.14f+f*.20f+up*.10f)*scale;
                aim=Vector3.Lerp(f*.45f-up*.55f-r*.70f,f*.40f+up*.60f-r*.69f,run).normalized;
                Arms29Reach(rig.right,origin,r-up*1.2f);
                var left=origin+Quaternion.LookRotation(aim,up)*Arms29Models.Of[row].left;
                Arms29Reach(rig.left,left,-r-up*1.2f);
                Arms29Curl(rig.left,1,aim);Arms29Curl(rig.right,2,aim);
            }else{
                aim=(Arms29.Rows[row].kind==2?f*.55f-up*.83f:f*.8f+up*.45f).normalized;
                Arms29Curl(rig.right,Arms29.Rows[row].kind==2?2:1,aim);
                origin=Arms29Palm(rig.right);
            }
            Arms29ArtPut(into,row,Matrix4x4.TRS(origin,Quaternion.LookRotation(aim,up),Vector3.one),work,false);
        }

        // Three quarters of the way from the wrist to the middle knuckle.
        static Vector3 Arms29Palm(BodySide hand){
            var knuckle=hand.digits[2,0];
            return knuckle!=null?Vector3.Lerp(hand.wrist.position,knuckle.position,.75f):hand.wrist.position;
        }
        // Twice: turning the arm moves the palm against the wrist.
        static void Arms29Reach(BodySide hand,Vector3 palm,Vector3 elbow){
            for(int i=0;i<2;i++)Reach(hand.upper,hand.lower,hand.wrist,palm-(Arms29Palm(hand)-hand.wrist.position),elbow);
        }
        static void Arms29Curl(BodySide hand,int from,Vector3 along){
            var index=hand.digits[1,0];var little=hand.digits[4,0];
            if(index==null||little==null||(index.position-little.position).sqrMagnitude<=1e-6f)return;
            var across=(index.position-little.position).normalized;
            for(int i=from;i<=4;i++){
                var curl=Quaternion.AngleAxis(-48*hand.sign,across);
                for(int j=0;j<=2;j++){var joint=hand.digits[i,j];if(joint!=null)joint.rotation=curl*joint.rotation;}
            }
        }
    }
}
