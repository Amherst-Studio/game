using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst
{
    public sealed partial class Neighborhood
    {
        internal bool ShapeProbePlant(MeshRenderer view)=>reeds && view.sharedMaterial==reeds;
    }

    public sealed partial class Homecoming
    {
        IEnumerator ShapeProbe(){
            var stops=new (string name,Vector2 point,float bearing)[]{
                ("downtown",new Vector2(-367,1601),-1.1f),
                ("campus",new Vector2(-567,13),-1.1f),
                ("homes",new Vector2(-713,1797),2f),
                ("loop",player,heading),
                ("north",new Vector2(97,-2067),1.5f),
                ("east",new Vector2(705,-1035),Mathf.PI),
                ("porch",new Vector2(662,-1730),Mathf.PI),
                ("bank",new Vector2(-179,-2921),0)
            };
            var views=new List<MeshRenderer>();
            using var file=new StreamWriter(Path.Combine(TestFolder,"shapes.csv"));
            file.WriteLine("place,object,mesh,vertices,indices,bounds,hash,matrix,materials,enabled");
            foreach(var stop in stops){
                Place(stop.point,stop.bearing);
                int last=-1,tiles=-1,enabledCount=-1;
                double since=Time.realtimeSinceStartupAsDouble;
                do{
                    yield return null;
                    town.GetComponentsInChildren(true,views);
                    int on=0;
                    foreach(var view in views)if(view.enabled&&view.gameObject.activeInHierarchy)on++;
                    if(town.Queued!=0||last!=views.Count||tiles!=town.LiveCount||enabledCount!=on)
                        since=Time.realtimeSinceStartupAsDouble;
                    last=views.Count;tiles=town.LiveCount;enabledCount=on;
                }while(Time.realtimeSinceStartupAsDouble-since<2);
                if(stop.name=="downtown"){
                    var handles=new List<ProfilerRecorderHandle>();
                    ProfilerRecorderHandle.GetAvailable(handles);
                    Debug.Log($"AMHERST shape profiler handles={handles.Count}");
                    foreach(var h in handles){
                        string stat=ProfilerRecorderHandle.GetDescription(h).Name;
                        if(stat.IndexOf("draw",StringComparison.OrdinalIgnoreCase)>=0||
                           stat.IndexOf("mesh",StringComparison.OrdinalIgnoreCase)>=0)
                            Debug.Log("AMHERST shape counter "+stat);
                    }
                }
                var meshes=new Dictionary<Mesh,string>();
                int rows=0;
                foreach(var view in views){
                    if(town.ShapeProbePlant(view))continue;
                    var mesh=view.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
                    string geometry=",0,0,,";
                    if(mesh){
                        if(!meshes.TryGetValue(mesh,out geometry))
                            meshes.Add(mesh,geometry=ShapeGeometry(mesh));
                    }else if(view.enabled)throw new InvalidDataException("Missing town mesh on "+view.name);
                    var matrix=view.localToWorldMatrix;
                    var cells=new string[16];
                    for(int i=0;i<16;i++)cells[i]=Math.Round(matrix[i],3).ToString("0.000",CultureInfo.InvariantCulture);
                    var materials=Array.ConvertAll(view.sharedMaterials,m=>m?m.name:"");
                    file.WriteLine($"{stop.name},{ShapeQuote(view.name)},{geometry},{string.Join(" ",cells)},{ShapeQuote(string.Join("|",materials))},{view.enabled}");
                    rows++;
                }
                file.Flush();
                Debug.Log($"AMHERST shape {stop.name} rows={rows} uniqueMeshes={meshes.Count} tiles={tiles} queue={town.Queued}");
            }
            Debug.Log("AMHERST shape complete");
        }

        static string ShapeQuote(string value)=>"\""+value.Replace("\"","\"\"")+"\"";

        // Town meshes discard their CPU copy. Read only position words and the
        // used index ranges, ignoring lighting attributes and buffer padding.
        static string ShapeGeometry(Mesh mesh){
            const VertexAttribute pos=VertexAttribute.Position;
            ulong hash=14695981039346656037UL;
            void Add(uint word)=>hash=unchecked((hash^word)*1099511628211UL);
            int count=0;
            if(mesh.vertexCount>0){
                if(mesh.GetVertexAttributeFormat(pos)!=VertexAttributeFormat.Float32||mesh.GetVertexAttributeDimension(pos)!=3)
                    throw new InvalidDataException("Unexpected town vertex format on "+mesh.name);
                int stream=mesh.GetVertexAttributeStream(pos);
                int stride=mesh.GetVertexBufferStride(stream)/4,offset=mesh.GetVertexAttributeOffset(pos)/4;
                using var vb=mesh.GetVertexBuffer(stream);
                var vertices=AsyncGPUReadback.Request(vb);
                vertices.WaitForCompletion();
                if(vertices.hasError)throw new InvalidDataException("Vertex read failed on "+mesh.name);
                var words=vertices.GetData<uint>();
                for(int v=0;v<mesh.vertexCount;v++){
                    int i=v*stride+offset;
                    Add(words[i]);Add(words[i+1]);Add(words[i+2]);
                }
                for(int s=0;s<mesh.subMeshCount;s++)count+=checked((int)mesh.GetIndexCount(s));
                if(count>0){
                    using var ib=mesh.GetIndexBuffer();
                    var indices=AsyncGPUReadback.Request(ib);
                    indices.WaitForCompletion();
                    if(indices.hasError)throw new InvalidDataException("Index read failed on "+mesh.name);
                    var small=indices.GetData<ushort>();
                    bool wide=mesh.indexFormat==IndexFormat.UInt32;
                    var large=wide?indices.GetData<uint>():default;
                    for(int s=0;s<mesh.subMeshCount;s++){
                        var part=mesh.GetSubMesh(s);
                        Add((uint)part.topology);Add((uint)part.indexCount);
                        for(int i=part.indexStart;i<part.indexStart+part.indexCount;i++)
                            Add((wide?large[i]:small[i])+(uint)part.baseVertex);
                    }
                }
            }
            var b=mesh.bounds;
            return FormattableString.Invariant($"{ShapeQuote(mesh.name)},{mesh.vertexCount},{count},{b.center.x:R} {b.center.y:R} {b.center.z:R} {b.size.x:R} {b.size.y:R} {b.size.z:R},{hash:x16}");
        }
    }
}
