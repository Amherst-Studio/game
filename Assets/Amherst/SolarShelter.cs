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
            internal float Above(float east,float south){
                float X=east-x,Z=south-z,a=X*c+Z*s,b=Z*c-X*s;
                if(Mathf.Abs(a)>dx||Mathf.Abs(b)>dz)return float.PositiveInfinity;
                return h+a*u+b*v;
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
                float h=near[i].Above(world.x,-world.z);
                if(h<float.PositiveInfinity&&world.y<h)return true;
            }
            return false;
        }
    }
}
