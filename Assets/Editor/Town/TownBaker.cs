using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

// Turns the map data into normal Unity assets: meshes, materials, prefabs and one scene per 144 m cell (URP.md).
// Every part of the town (buildings, land, roads, trees, props) is one class that implements ITownPart; the baker finds
// them by itself. Nothing in here runs in the game.
//   Unity -batchmode -quit -projectPath <project> -executeMethod Amherst.Town.TownBaker.Run -cells 4:7,5:7 [-parts Buildings,Land]
namespace Amherst.Town
{
    public interface ITownPart {
        string Name { get; }
        int Order { get; }                 // land 0, roads 10, buildings 20, trees 30, props 40
        void Bake(CellBake cell);
    }

    // One cell while it is being made. Map space: x east, y SOUTH. World: (x, height, -y).
    public sealed class CellBake {
        public Vector2Int Cell;
        public WorldData Data;
        public WorldData.Tile Tile;
        public Transform Root;             // stands at the cell's origin; everything goes under Root/<part name>
        public string Folder;              // assets of this cell
        public Vector3 Origin;
        internal TownAssets Assets;

        public Transform Group(string name){
            var found=Root.Find(name);
            if(found)return found;
            var go=new GameObject(name){isStatic=false};go.transform.SetParent(Root,false);return go.transform;
        }
        // Saves a mesh that belongs to this cell only. Vertices are relative to Origin.
        public Mesh Save(Mesh mesh,string name)=>Assets.Mesh(mesh,Folder+"/"+name+".asset");
        // A mesh, material or prefab used by many cells: made once, then the same asset is given back.
        public Mesh SharedMesh(string key,Func<Mesh> make)=>Assets.Shared("Meshes",key,".asset",make);
        public Material SharedMaterial(string key,Func<Material> make)=>Assets.Shared("Materials",key,".mat",make);
        public GameObject SharedPrefab(string key,Func<GameObject> make)=>Assets.Prefab(key,make);
        public GameObject Place(GameObject prefab,Transform under,Vector3 world,Quaternion turn,Vector3 scale){
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,under);
            go.transform.SetPositionAndRotation(world,turn);go.transform.localScale=scale;return go;
        }
        public GameObject Show(Mesh mesh,Transform under,string name,params Material[] materials){
            var go=new GameObject(name);go.transform.SetParent(under,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;return go;
        }
    }

    internal sealed class TownAssets {
        internal const string Home="Assets/Town";
        readonly Dictionary<string,UnityEngine.Object> made=new Dictionary<string,UnityEngine.Object>();
        internal long Bytes;internal int Count;
        internal static void Folder(string path){
            if(AssetDatabase.IsValidFolder(path))return;
            var up=Path.GetDirectoryName(path).Replace('\\','/');Folder(up);AssetDatabase.CreateFolder(up,Path.GetFileName(path));
        }
        static string Clean(string key)=>string.Concat(key.Select(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'?c:'_'));
        internal Mesh Mesh(Mesh mesh,string path){
            Folder(Path.GetDirectoryName(path).Replace('\\','/'));AssetDatabase.CreateAsset(mesh,path);Count++;return mesh;
        }
        internal T Shared<T>(string kind,string key,string end,Func<T> make) where T:UnityEngine.Object {
            var path=Home+"/Shared/"+kind+"/"+Clean(key)+end;
            if(made.TryGetValue(path,out var old))return (T)old;
            Folder(Home+"/Shared/"+kind);
            var asset=make();AssetDatabase.CreateAsset(asset,path);made[path]=asset;Count++;return asset;
        }
        internal GameObject Prefab(string key,Func<GameObject> make){
            var path=Home+"/Shared/Prefabs/"+Clean(key)+".prefab";
            if(made.TryGetValue(path,out var old))return (GameObject)old;
            Folder(Home+"/Shared/Prefabs");
            var go=make();var saved=PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);
            made[path]=saved;Count++;return saved;
        }
    }

    public static class TownBaker {
        public static string ScenePath(Vector2Int c)=>TownAssets.Home+"/Cells/"+c.x+"_"+c.y+"/Cell_"+c.x+"_"+c.y+".unity";
        static string Argument(string name){
            var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0&&i+1<a.Length?a[i+1]:null;
        }
        public static void Run(){
            try{
                var cells=(Argument("-cells")??throw new ArgumentException("-cells x:y,x:y is missing")).Split(',')
                    .Select(s=>s.Split(':')).Select(p=>new Vector2Int(int.Parse(p[0]),int.Parse(p[1]))).ToArray();
                Bake(cells,Argument("-parts")?.Split(','));
                if(Application.isBatchMode)EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);Debug.Log("AMHERST bake FAILED");if(Application.isBatchMode)EditorApplication.Exit(1);}
        }
        public static void Bake(Vector2Int[] cells,string[] only=null){
            var parts=TypeCache.GetTypesDerivedFrom<ITownPart>().Where(t=>!t.IsAbstract).Select(t=>(ITownPart)Activator.CreateInstance(t))
                .Where(p=>only==null||only.Contains(p.Name)).OrderBy(p=>p.Order).ToArray();
            Debug.Log("AMHERST bake parts: "+string.Join(", ",parts.Select(p=>p.Name)));
            var root=Path.Combine(Application.streamingAssetsPath,"Amherst");
            var data=new WorldData(root,Resources.Load<TextAsset>("RoadRules").text);
            var assets=new TownAssets();
            foreach(var cell in cells){
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var corner=WorldData.Origin(cell);
                var bake=new CellBake{Cell=cell,Data=data,Tile=data.Read(cell),Assets=assets,Origin=new Vector3(corner.x,0,-corner.y),
                    Folder=TownAssets.Home+"/Cells/"+cell.x+"_"+cell.y};
                var go=new GameObject("Cell "+cell.x+" "+cell.y);go.transform.position=bake.Origin;bake.Root=go.transform;
                if(AssetDatabase.IsValidFolder(bake.Folder))AssetDatabase.DeleteAsset(bake.Folder);
                TownAssets.Folder(bake.Folder);
                foreach(var part in parts){
                    var watch=Stopwatch.StartNew();int before=assets.Count;
                    part.Bake(bake);
                    var made=bake.Root.GetComponentsInChildren<MeshRenderer>();
                    Debug.Log(FormattableString.Invariant($"AMHERST bake {cell.x}:{cell.y} {part.Name}: {watch.Elapsed.TotalSeconds:F1} s, {assets.Count-before} new assets, {made.Length} renderers so far"));
                }
                EditorSceneManager.SaveScene(scene,ScenePath(cell));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("AMHERST bake Succeeded: "+cells.Length+" cells, "+assets.Count+" assets");
        }
    }
}
