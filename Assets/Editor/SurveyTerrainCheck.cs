using System;
using UnityEngine;
using UnityEditor;

namespace Amherst {
    public static class SurveyTerrainCheck {
        [MenuItem("Amherst/Verify survey terrain contacts")]
        public static void Run(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Run in edit mode");
            // A nonplanar grid across a negative cell boundary exposes flipped rows and diagonals.
            var left=new Vector3[49*49];
            var right=new Vector3[49*49];
            for(int j=0;j<49;j++)for(int i=0;i<49;i++){
                Vector3 Point(int x)=>new Vector3(x*3-288,-30+((x*7+j*3+x*j)%17)*.25f,144-j*3);
                left[j*49+i]=Point(i);
                right[j*49+i]=Point(i+48);
            }
            CheckPair(left,right);
            var south=new Vector3[left.Length];
            var north=new Vector3[left.Length];
            for(int j=0;j<49;j++)for(int i=0;i<49;i++){
                Vector3 Swap(Vector3 v)=>new Vector3(-v.z,v.y,-v.x);
                north[j*49+i]=Swap(left[i*49+j]);
                south[j*49+i]=Swap(right[i*49+j]);
            }
            CheckPair(north,south,true);
        }

        public static void CheckPair(Vector3[] west,Vector3[] east,bool northSouth=false){
            var a=new GameObject("West survey check"){hideFlags=HideFlags.HideAndDontSave};
            var b=new GameObject("East survey check"){hideFlags=HideFlags.HideAndDontSave};
            try{
                var left=new SurveyTerrain(west).Attach(a);
                var right=new SurveyTerrain(east).Attach(b);
                Physics.SyncTransforms();
                float worst=0;
                int count=0;
                float Sample(TerrainCollider tile,Vector3 p){
                    if(!tile.Raycast(new Ray(p+Vector3.up*10,Vector3.down),out var hit,20))
                        throw new InvalidOperationException($"Missing ground at {p}");
                    float error=Mathf.Abs(hit.point.y-p.y);
                    if(!(error<=.003f))throw new InvalidOperationException($"Height error {error:F5} m at {p}");
                    worst=Mathf.Max(worst,error);
                    count++;
                    return hit.point.y;
                }
                void Check(TerrainCollider tile,Vector3[] points){
                    for(int j=0;j<48;j++)for(int i=0;i<48;i++){
                        int k=j*49+i;
                        var diagonal=points[k+1]+points[k+49];
                        Sample(tile,(points[k]*2+diagonal)*.25f);
                        Sample(tile,(points[k+50]*2+diagonal)*.25f);
                    }
                    for(int j=0;j<64;j++)for(int i=0;i<64;i++){
                        if(i<48&&j<48)continue;
                        var ray=new Ray(tile.transform.position+new Vector3(3*i+1.5f,tile.terrainData.size.y+5,3*j+1.5f),Vector3.down);
                        if(tile.Raycast(ray,out _,tile.terrainData.size.y+10))
                            throw new InvalidOperationException("Padded terrain overlaps its neighbour");
                    }
                }
                Check(left,west);
                Check(right,east);
                for(int j=0;j<48;j++){
                    int along=northSouth?1:49, across=northSouth?49:1;
                    int k=j*along, border=k+48*across;
                    var mid=(west[border]+west[border+along])*.5f;
                    if(mid!=(east[k]+east[k+along])*.5f)throw new InvalidOperationException("Unmatched source border");
                    // Probe the shared line itself, then just inside each adjacent triangle.
                    var ray=new Ray(mid+Vector3.up*10,Vector3.down);
                    Sample(left.Raycast(ray,out _,20)?left:right,mid);
                    Sample(left,mid+(west[border+along-across]-west[border+along])*(1f/256));
                    Sample(right,mid+(east[k+across]-east[k])*(1f/256));
                }
                Debug.Log($"AMHERST terrain verified {count} rays, 3584 masked quads, max error {worst:F6} m");
            }finally{
                Dispose(a);Dispose(b);
            }
        }
        static void Dispose(GameObject go){
            var data=go.GetComponent<TerrainCollider>()?.terrainData;
            UnityEngine.Object.DestroyImmediate(go);
            if(data!=null)UnityEngine.Object.DestroyImmediate(data);
        }
    }
}
