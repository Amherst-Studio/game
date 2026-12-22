using UnityEngine;
using System.IO;

namespace Amherst {
    // One plane per surveyed array. Elevation and tilt come directly from
    // the steelwork bake. No raycasts, temporary colliders or per-drop IO.
    internal sealed class SolarShelter {
        readonly struct Panel {
            internal readonly float x,z,dx,dz,c,s,h,u,v;
            internal Panel(BinaryReader r){
                x=r.ReadSingle();z=r.ReadSingle();dx=.5f*r.ReadSingle();dz=.5f*r.ReadSingle();
                float a=r.ReadSingle();c=Mathf.Cos(a);s=Mathf.Sin(a);
                h=r.ReadSingle()+4.18f;u=r.ReadSingle();v=r.ReadSingle();
            }
            internal float Above(float east,float south,float margin){
                float X=east-x,Z=south-z,a=X*c+Z*s,b=Z*c-X*s;
                if(Mathf.Abs(a)>dx+margin||Mathf.Abs(b)>dz+margin)return float.PositiveInfinity;
                float h0=h+a*u+b*v;
                // Feather the chase camera under the beams before reaching
                // the leading edge. The player's roof is still visible.
                return h0+Mathf.Max(0,Mathf.Max(Mathf.Abs(a)-dx,Mathf.Abs(b)-dz))*.43f;
            }
        }
        readonly Panel[] panels,near;
        int n;
        internal SolarShelter(string root){
            using var r=new BinaryReader(File.OpenRead(Path.Combine(root,"shelter.bin")));
            long size=r.BaseStream.Length;
            if(size<32||size%32!=0||size>4096*32)throw new InvalidDataException("Solar roof directory");
            panels=new Panel[size/32];near=new Panel[panels.Length];
            for(int i=0;i<panels.Length;i++)panels[i]=new Panel(r);
        }
        internal float CameraHeight(Vector2 at,float desired){
            if(at.x> -290||at.x< -1830||at.y>1250||at.y< -1210)return desired;
            foreach(var roof in panels){
                if(Mathf.Abs(at.x-roof.x)>68||Mathf.Abs(at.y-roof.z)>68)continue;
                desired=Mathf.Min(desired,roof.Above(at.x,at.y,6)-.98f);
            }
            return desired;
        }
        internal void Near(Vector3 eye){
            n=0;
            foreach(var roof in panels){
                float X=eye.x-roof.x,Z=-eye.z-roof.z;
                if(Mathf.Abs(X*roof.c+Z*roof.s)<roof.dx+27 && Mathf.Abs(Z*roof.c-X*roof.s)<roof.dz+27)
                    near[n++]=roof;
            }
        }
        internal bool Dry(Vector3 world){
            for(int i=0;i<n;i++) {
                float h=near[i].Above(world.x,-world.z,0);
                if(h<float.PositiveInfinity&&world.y<h)return true;
            }
            return false;
        }
    }
}
