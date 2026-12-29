// Offline adapter for the paving part of GroundCut.Classify. Built by road32.py.
#if AMHERST_TESTS
using System;
using System.IO;
using System.Numerics;
using System.Collections.Generic;
using Vector2Int=System.ValueTuple<int,int>;

namespace Amherst {
    static class Aprons { public const int Side=290; }
    static class Gardens { public const int Side=146; }
    // KERB
    class WorldData {
        public Road[] roads;
        public class Road { public Vector2[] points; public float[] widths; public bool dirt; }
        public static float HalfRoad(Road road,int i,float t)=>Mathf.Lerp(road.widths[i-1],road.widths[i],t)*.5f;
    }
    static class Mathf {
        public static float GammaToLinearSpace(float x)=>x<=.04045f?x/12.92f:MathF.Pow((x+.055f)/1.055f,2.4f);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float Clamp01(float x)=>Math.Clamp(x,0,1);
        public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
        public static float Sqrt(float x)=>MathF.Sqrt(x);
        public static float Max(float x,float y)=>Math.Max(x,y);
        public static float Min(float x,float y)=>Math.Min(x,y);
        public static int Max(int x,int y)=>Math.Max(x,y);
        public static int Min(int x,int y)=>Math.Min(x,y);
        public static float Abs(float x)=>Math.Abs(x);
        public static int FloorToInt(float x)=>(int)Math.Floor(x);
    }
    partial class GroundCut {
        readonly float[] prior=new float[289*289],bare=new float[289*289];
        // CLASSIFIER
        // RuralGround excludes dirt lanes and their one-meter margins from inferred parking.
        static byte[] Dirt(WorldData data,Vector2 origin){
            var near=Kerb17.Index(data);
            byte[] loose=null;
            for(int j=0;j<Side;j+=32)for(int i=0;i<Side;i+=32){
                var key=new Vector2Int((int)(origin.X+i*.5f)/16,(int)(origin.Y+j*.5f)/16);
                if(!near.TryGetValue(key,out var segments)||!segments.Exists(hit=>hit.road.dirt))continue;
                loose??=new byte[Side*Side];
                for(int z=j;z<Math.Min(Side,j+32);z++)for(int x=i;x<Math.Min(Side,i+32);x++){
                    var p=origin+new Vector2(x*.5f,z*.5f);
                    float best=float.PositiveInfinity;
                    byte mark=0;
                    foreach(var (road,n) in segments){
                        float d=Kerb17.Away(p,road.points[n-1],road.points[n],out float t);
                        if(d>=best)continue;
                        best=d;
                        float gap=d-WorldData.HalfRoad(road,n,t);
                        mark=(byte)(!road.dirt||gap>1?0:gap>0?1:128);
                    }
                    loose[z*Side+x]=mark;
                }
            }
            return loose;
        }
        static byte[] Page(BinaryReader r){
            int size=r.ReadInt32();
            return size==0?null:r.ReadBytes(size);
        }
        float At(float[] field,Vector2 local){
            int x=(int)local.X,z=(int)local.Y,k=z*Side+x;
            float u=local.X-x,v=local.Y-z;
            return u+v<=1?field[k]*(1-u-v)+field[k+1]*u+field[k+Side]*v:
                field[k+1]*(1-v)+field[k+Side]*(1-u)+field[k+Side+1]*(u+v-1);
        }
        static void Main(){
            using var r=new BinaryReader(Console.OpenStandardInput());
            using var w=new BinaryWriter(Console.OpenStandardOutput());
            var cut=new GroundCut();
            var roads=new WorldData.Road[r.ReadInt32()];
            for(int i=0;i<roads.Length;i++){
                int n=r.ReadInt32();
                var road=roads[i]=new WorldData.Road{points=new Vector2[n],widths=new float[n],dirt=r.ReadBoolean()};
                for(int j=0;j<n;j++){
                    road.points[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    road.widths[j]=r.ReadSingle();
                }
            }
            var data=new WorldData{roads=roads};
            while(r.ReadBoolean()){
                var origin=new Vector2(r.ReadInt32(),r.ReadInt32());
                var s=new Sources{pixels=Page(r),survey=Page(r),lots=Page(r),walks=Page(r),
                                  mown=Page(r),shoulder=Page(r),loose=Dirt(data,origin)};
                cut.Classify(s,origin);
                if(cut.hasLots32)cut.TrimLots32(data,origin);
                int count=r.ReadInt32();
                if(count==0){
                    foreach(var f in new[]{cut.prior,cut.a,cut.c,cut.g,cut.bare})
                        w.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(f.AsSpan()));
                }else{
                    double before=0,after=0;
                    for(int i=0;i<count;i++){
                        var p=new Vector2(r.ReadSingle(),r.ReadSingle());
                        float meters=r.ReadSingle();
                        if(cut.At(cut.bare,p)>0||cut.At(cut.c,p)>0||cut.At(cut.g,p)>0)continue;
                        if(cut.At(cut.prior,p)>0)before+=meters;
                        if(cut.At(cut.a,p)>0)after+=meters;
                    }
                    w.Write(before);w.Write(after);
                }
                w.Flush();
            }
        }
    }
}
#endif
