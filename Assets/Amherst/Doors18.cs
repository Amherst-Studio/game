using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    // The doors of the player's own two cars. Their models came as one body, with the doors as loose pieces in it;
    // StreamingAssets/Cars18/doors.bytes (town/vehicles/doors.py of the workspace) names the triangles of each door.
    // They go to the end of the index list, and the mesh gets three more ranges: a shut car is drawn as it always was,
    // by range 0; only while a door moves, body and doors are drawn apart. -nodoors18 leaves the doors shut.
    static class Doors18
    {
        const int Body=1;
        public const int Left=2,Ranges=4;
        sealed class Entry {public int triangles;public int[][] runs=new int[2][];}
        static Dictionary<string,Entry> table;
        static Dictionary<string,Entry> Table{get{
            if(table!=null)return table;
            table=new Dictionary<string,Entry>();
            var path=Path.Combine(Application.streamingAssetsPath,"Cars18/doors.bytes");
            if(Valley.Has("-nodoors18")||!File.Exists(path))return table;
            using(var r=new BinaryReader(File.OpenRead(path))){
                if(r.ReadUInt32()!=0x52383144)throw new InvalidDataException("Unknown door list");
                for(int n=r.ReadInt32();n>0;n--){
                    var name=Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32()));
                    var e=new Entry{triangles=r.ReadInt32()};
                    for(int s=0;s<2;s++){e.runs[s]=new int[r.ReadInt32()*2];for(int i=0;i<e.runs[s].Length;i++)e.runs[s][i]=r.ReadInt32();}
                    table.Add(name,e);
                }
            }
            return table;
        }}
        // Body first, then the left door, then the right one.
        public static void Sort(string part,int[] ids){
            if(!Table.TryGetValue(part,out var e))return;
            if(e.triangles*3!=ids.Length){Debug.LogError("AMHERST doors18: the list is of another model, doors stay shut: "+part);Table.Remove(part);return;}
            var side=new byte[e.triangles];
            for(int s=0;s<2;s++)for(int i=0;i<e.runs[s].Length;i+=2)for(int k=0;k<e.runs[s][i+1];k++)side[e.runs[s][i]+k]=(byte)(s+1);
            var from=(int[])ids.Clone();int at=0;
            for(int s=0;s<3;s++)for(int t=0;t<side.Length;t++)if(side[t]==s){ids[at++]=from[t*3];ids[at++]=from[t*3+1];ids[at++]=from[t*3+2];}
        }
        public static void Split(Mesh mesh,string part){
            if(!Table.TryGetValue(part,out var e))return;
            int Count(int s){int n=0;for(int i=1;i<e.runs[s].Length;i+=2)n+=e.runs[s][i];return n*3;}
            int all=e.triangles*3,left=Count(0),right=Count(1),body=all-left-right;
            mesh.SetSubMeshes(new[]{new SubMeshDescriptor(0,all),new SubMeshDescriptor(0,body),new SubMeshDescriptor(body,left),new SubMeshDescriptor(body+left,right)});
        }

        // One car whose door is moving.
        internal sealed class Swing
        {
            readonly List<MeshRenderer> views=new List<MeshRenderer>();
            readonly List<MeshFilter> filters=new List<MeshFilter>();
            readonly List<Renderer> others=new List<Renderer>();
            Transform root;Matrix4x4 was,wasTurn;bool had;
            public bool On=>root!=null;
            // Called every frame; side 0 left, 1 right, open 0 to 1.
            public void Draw(Transform body,Vector3 hinge,float angle,int side,float open){
                if(body!=root||open<=0)Stop();
                if(open<=0||!body||!body.gameObject.activeInHierarchy)return;
                if(root==null)Start(body);
                if(side==0)hinge.x=-hinge.x;
                var turn=Matrix4x4.TRS(hinge,Quaternion.AngleAxis((side==0?angle:-angle)*open,Vector3.up),Vector3.one)*Matrix4x4.Translate(-hinge);
                var now=body.localToWorldMatrix;
                if(!had){was=now;wasTurn=turn;had=true;}
                for(int i=0;i<views.Count;i++){
                    var v=views[i];if(!v||!filters[i])continue;
                    var mesh=filters[i].sharedMesh;
                    var how=new RenderParams(v.sharedMaterial){layer=v.gameObject.layer,renderingLayerMask=v.renderingLayerMask,shadowCastingMode=v.shadowCastingMode,
                        receiveShadows=v.receiveShadows,motionVectorMode=MotionVectorGenerationMode.Object,lightProbeUsage=LightProbeUsage.Off,reflectionProbeUsage=v.reflectionProbeUsage};
                    Graphics.RenderMesh(how,mesh,Body,now,was);
                    for(int s=0;s<2;s++)if(s==side)Graphics.RenderMesh(how,mesh,Left+s,now*turn,was*wasTurn);else Graphics.RenderMesh(how,mesh,Left+s,now,was);
                }
                was=now;wasTurn=turn;
            }
            void Start(Transform body){
                root=body;had=false;
                foreach(Transform child in body){
                    var view=child.GetComponent<MeshRenderer>();var filter=child.GetComponent<MeshFilter>();
                    if(!view||!filter||!filter.sharedMesh||view.forceRenderingOff)continue;
                    if(filter.sharedMesh.subMeshCount==Ranges){views.Add(view);filters.Add(filter);view.forceRenderingOff=true;}
                    // Scratches lie on the shut door: not to be left hanging in the air.
                    else if(child.name.StartsWith("Crash8 scrapes")){others.Add(view);view.forceRenderingOff=true;}
                }
            }
            public void Stop(){
                if(root==null)return;
                foreach(var v in views)if(v)v.forceRenderingOff=false;
                foreach(var v in others)if(v)v.forceRenderingOff=false;
                views.Clear();filters.Clear();others.Clear();root=null;
            }
        }
    }

    public sealed partial class Homecoming
    {
        readonly Doors18.Swing doors18=new Doors18.Swing();
        float doors18Open;int doors18Side;               // set by the boarding (Board18.cs)
        // Front pins of the doors, right side; and how far they open.
        static readonly Vector3 doors18Coupe=new Vector3(.86f,0,.86f),doors18GT=new Vector3(.98f,0,.95f);
        // After the body has its lean for this frame.
        void Doors18Late(){
            if(doors18Open<=0&&!doors18.On)return;
            doors18.Draw(touring?coupe:concept,touring?doors18Coupe:doors18GT,touring?62:56,doors18Side,doors18Open);
        }
    }
}
