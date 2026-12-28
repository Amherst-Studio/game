using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// The nine found weapons as they are seen: our own shapes (Arms29Models) and nothing else, no bought
// packs (owner, Dec 27). Lying, on a rack, and in the hand.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Arms29Piece { public Mesh mesh;public Material first,second;public Matrix4x4 local;public string name; }

        readonly Arms29Piece[][] arms29Pieces=new Arms29Piece[Arms29.Count*2][];   // near, far
        readonly List<Object> arms29Made=new();
        readonly Material[] arms29Paints=new Material[6];

        partial void Arms29ArtStart(){}
        partial void Arms29ArtDispose(){
            foreach(var o in arms29Made)if(o)Destroy(o);
            arms29Made.Clear();
            System.Array.Clear(arms29Pieces,0,arms29Pieces.Length);
            System.Array.Clear(arms29Paints,0,arms29Paints.Length);
        }

        // 'at' is the pose of the right hand: muzzle or head along its forward, top along its up.
        // 'work' 0..1: the share of a reload that is gone, 0 at rest. The parts are out from .2 to .8.
        partial void Arms29ArtPut(Street20Props into,int row,Matrix4x4 at,float work,bool far){
            if(row==1){if(knife20Mesh)into.Put(knife20Mesh,knife20Brass,at,knife20Steel,cast:!far);return;}
            if(row==7){into.Put(guns27Mesh,guns27Steel,at,guns27Grip,cast:!far);return;}
            if(row<=0||row>=Arms29.Count)return;
            var pieces=arms29Pieces[row*2+(far?1:0)]??Arms29Load(row,far);
            float open=Mathf.Clamp01((Mathf.Min(work,1-work)-.1f)*10);
            for(int i=0;i<pieces.Length;i++){
                ref readonly var p=ref pieces[i];
                var pose=open>0&&p.name!="Body"?at*Arms29Moved(row,p.name,open)*p.local:at*p.local;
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
            var found=Arms29Own(row,far);
            if(!far)Debug.Log($"AMHERST arms29 art: {Arms29.Rows[row].art} own shape");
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

    }
}
