using System;
using UnityEngine;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The world raster predates the final boundary of driveway 1094.
        // Sample the grass on the same row in the upload copy, leaving the
        // serialized survey, alpha, physics, placement and traction untouched.
        ushort[] bendEdge;
        void ReadBendEdge(){
            var data=Resources.Load<TextAsset>("BendEdge");
            var raw=data.bytes;
            if(raw.Length!=536 || BitConverter.ToInt32(raw,0)!=0x31304542)
                throw new System.IO.InvalidDataException("Cherry Lane drive boundary");
            bendEdge=new ushort[266];
            Buffer.BlockCopy(raw,4,bendEdge,0,532);
            Resources.UnloadAsset(data);
        }
        byte[] FitBendEdge(WorldData.Tile tile){
            if(tile.cell.x!=4 || tile.cell.y!=-8 || tile.pixels==null)return tile.pixels;
            var pixels=(byte[])tile.pixels.Clone();
            for(int i=0;i<bendEdge.Length;i+=2){
                int at=bendEdge[i],donor=bendEdge[i+1];
                if(at/288!=donor/288 || donor<=at || donor-at>4 || pixels[4*donor]!=111||pixels[4*donor+1]!=139||pixels[4*donor+2]!=67)
                    throw new System.IO.InvalidDataException("Stale Cherry grass sample");
                for(int c=0;c<3;c++)pixels[4*at+c]=pixels[4*donor+c];
            }
            return pixels;
        }
    }
}
