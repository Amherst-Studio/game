using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Shared by the joined Arms29 display code and the standalone asset probe.
    public sealed partial class Homecoming
    {
        const string Wheels32Path="Props32Wheels/";
        struct Wheels32Piece
        {
            public Mesh mesh;
            public Matrix4x4 local;
            public string part;
        }

        readonly Dictionary<string,Wheels32Piece[][]> wheels32Models=new();
        Material wheels32Found;
        bool wheels32MaterialChecked;

        void Wheels32Clear(){
            wheels32Models.Clear();
            wheels32Found=null;
            wheels32MaterialChecked=false;
        }

        // A partial import must never leave a gun without its visible moving parts.
        static HashSet<string> Wheels32Parts(string name,int level){
            var parts=new HashSet<string>(StringComparer.Ordinal){"Body"};
            if(level!=0)return parts;
            switch(name){
                case "shotgun":parts.Add("Barrels");break;
                case "revolver":parts.Add("Cylinder");parts.Add("Hammer");parts.Add("Trigger");break;
                case "rifle":parts.Add("Bolt");parts.Add("Trigger");break;
                case "carbine":case "smg":parts.Add("Bolt");parts.Add("Magazine");parts.Add("Trigger");break;
            }
            return parts;
        }

        Wheels32Piece[][] Wheels32Load(string name){
            if(Valley.Headless||string.IsNullOrEmpty(name))return null;
            if(wheels32Models.TryGetValue(name,out var cached))return cached;
            wheels32Models.Add(name,null);
            if(!wheels32MaterialChecked){
                wheels32MaterialChecked=true;
                wheels32Found=Resources.Load<Material>(Wheels32Path+"Found");
                if(!wheels32Found)Debug.LogError("Missing Props32Wheels/Found material");
            }
            if(!wheels32Found)return null;
            var model=Resources.Load<GameObject>(Wheels32Path+name);
            if(model){
                var root=model.transform.worldToLocalMatrix;
                var filters=model.GetComponentsInChildren<MeshFilter>(true);
                var levels=new Wheels32Piece[3][];
                for(int level=0;level<3;level++){
                    var pieces=new List<Wheels32Piece>();
                    string suffix="_LOD"+level;
                    var required=Wheels32Parts(name,level);
                    foreach(var filter in filters){
                        var mesh=filter.sharedMesh;
                        if(!mesh)continue;
                        string id=mesh.name;
                        if(!id.StartsWith(name+"_",StringComparison.Ordinal)||!id.EndsWith(suffix,StringComparison.Ordinal))continue;
                        string part=id.Substring(0,id.Length-suffix.Length);
                        if(part==name)part="Body";
                        else part=part.Substring(name.Length+1);
                        if(mesh.subMeshCount!=1||mesh.vertexCount==0||!required.Remove(part)){
                            pieces.Clear();
                            break;
                        }
                        pieces.Add(new Wheels32Piece{mesh=mesh,local=root*filter.transform.localToWorldMatrix,part=part});
                    }
                    if(required.Count!=0||pieces.Count==0)break;
                    levels[level]=pieces.ToArray();
                }
                if(levels[2]!=null)return wheels32Models[name]=levels;
            }
            Debug.LogError("Missing or incomplete Props32Wheels/"+name);
            return null;
        }
    }
}
