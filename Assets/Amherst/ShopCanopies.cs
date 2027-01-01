using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    sealed partial class FabricReader {
        // The sign exporter pairs a narrow bracket with its down-facing shade.
        // Preserve unrelated boxes, including any replacement data with a different fit.
        bool Shops12Canopy(List<FabricVertex> verts,List<uint> into,int baseVertex,
                           Vector3 at,Shops12Box arm,Shops12Box box){
            if(box.slot!=1||arm.slot!=1||arm.gate!=box.gate||
               box.colour.r!=42||box.colour.g!=45||box.colour.b!=47||
               (arm.along-box.along).sqrMagnitude>1e-8f||
               Mathf.Abs(box.along.sqrMagnitude-1)>.0001f||
               (arm.half-new Vector3(.015f,.015f,.18f)).sqrMagnitude>1e-8f||
               (box.half-new Vector3(.09f,.05f,.08f)).sqrMagnitude>1e-8f)return false;
            var right=new Vector3(box.along.x,0,box.along.y);
            var ahead=new Vector3(box.along.y,0,-box.along.x);
            if((box.at-arm.at-ahead*.20f+Vector3.up*.055f).sqrMagnitude>1e-8f)return false;

            int enamel=Shops12Colour(box.colour);
            int rim=Shops12Colour(new Color32(85,87,83,255));
            int gasket=Shops12Colour(new Color32(27,31,30,255));
            int lens=Shops12Colour(new Color32(204,196,169,255));
            // Progress down from the bracket, around the rolled lip and back up
            // the inside of the recess. One closed mesh in the existing metal draw.
            Vector3 Corner(int i,float x,float z,float y)=>
                at+right*(i==1||i==2?x:-x)+ahead*(i>=2?z:-z)+Vector3.up*y;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int colour){
                uint start=(uint)(baseVertex+verts.Count);
                var n=Vector3.Cross(b-a,d-a).normalized;
                sbyte Pack(float v)=>(sbyte)Mathf.RoundToInt(v*127);
                sbyte nx=Pack(n.x),ny=Pack(n.y),nz=Pack(n.z);
                float width=(b-a).magnitude,height=(d-a).magnitude;
                verts.Add(FabricVertex.Make(a,nx,ny,nz,colour,Vector2.zero));
                verts.Add(FabricVertex.Make(b,nx,ny,nz,colour,new Vector2(width,0)));
                verts.Add(FabricVertex.Make(c,nx,ny,nz,colour,new Vector2(width,height)));
                verts.Add(FabricVertex.Make(d,nx,ny,nz,colour,new Vector2(0,height)));
                into.Add(start);into.Add(start+1);into.Add(start+2);
                into.Add(start);into.Add(start+2);into.Add(start+3);
            }
            float x=.045f,z=.04f,y=.05f;
            Vector3 Point(int i)=>Corner(i,x,z,y);
            Face(Point(0),Point(1),Point(2),Point(3),enamel);
            void Band(float w,float depth,float level,int colour){
                for(int i=0;i<4;i++){
                    int j=(i+1)&3;
                    Face(Point(i),Corner(i,w,depth,level),Corner(j,w,depth,level),Point(j),colour);
                }
                x=w;z=depth;y=level;
            }
            Band(.045f,.040f,.033f,gasket);
            Band(.084f,.074f,-.019f,enamel);
            Band(.090f,.080f,-.025f,rim);
            Band(.090f,.080f,-.050f,enamel);
            Band(.071f,.061f,-.050f,rim);
            Band(.071f,.061f,-.041f,gasket);
            Band(.066f,.056f,-.045f,lens);
            Face(Point(3),Point(2),Point(1),Point(0),lens);
            return true;
        }
    }
}
