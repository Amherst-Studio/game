// Standalone regression. Compile with Assets/Amherst/OuterRoads.cs and
// UnityEngine.CoreModule.dll. Only the tile storage is supplied here.
using System;
using UnityEngine;

namespace Amherst {
    static class Aprons { public const int Side=290; }
    static class WorldData {
        public const int Pixels=288;
        public static Vector2 Origin(Vector2Int p)=>new Vector2(p.x*144,p.y*144);
        public sealed class Tile {
            public Vector2Int cell;
            public byte[] pixels=new byte[Pixels*Pixels*4],ground=new byte[Aprons.Side*Aprons.Side*4];
        }
    }

    static class OuterRoadsTests {
        static void Check(bool ok,string what){
            if(!ok)throw new Exception(what);
        }

        static void Main(){
            var t=new WorldData.Tile{cell=new Vector2Int(-8,-5)};
            int Pixel(int x,int y)=>4*(WorldData.Pixels*y+x);
            int Survey(int x,int y)=>4*(Aprons.Side*(y+1)+x+1);
            void Set(int x,int y,byte r=158,byte g=148,byte b=109,byte alpha=5){
                int i=Pixel(x,y),k=Survey(x,y);
                t.pixels[i]=r;t.pixels[i+1]=g;t.pixels[i+2]=b;t.pixels[i+3]=alpha;
                t.ground[k]=255;t.ground[k+3]=255;
            }
            var local=new Vector2(107.351f,36.0255f);
            Check(!OuterRoads.Includes(t.cell,local),"campus must stay excluded");
            Set(214,72); // Recorded drive 818 sample with a mixed tint.
            Set(206,65,146,155,67);
            Set(221,74);
            Set(205,65);Set(222,74);Set(206,64);Set(221,75);
            Set(214,73,146,155,67,2);Set(214,71,alpha:4);
            Set(212,70,114,110,102);
            for(int j=0;j<4;j++){
                Set(210+j,72);
                t.ground[Survey(210+j,72)+j]=(byte)(j==0?254:j==3?127:128);
            }
            var expected=(byte[])t.pixels.Clone();
            var survey=(byte[])t.ground.Clone();
            t.cell=new Vector2Int(-7,-5);
            OuterRoads.MatchPaving(t);
            Check(t.pixels.AsSpan().SequenceEqual(expected),"adjacent campus tile");
            t.cell=new Vector2Int(-8,-5);
            foreach(int i in new[]{Pixel(214,72),Pixel(206,65),Pixel(221,74)}){
                expected[i]=76;expected[i+1]=77;expected[i+2]=78;
            }
            OuterRoads.MatchPaving(t);
            OuterRoads.MatchPaving(t);
            Check(t.pixels.AsSpan().SequenceEqual(expected),"unexpected drive or campus change");
            Check(t.ground.AsSpan().SequenceEqual(survey),"survey changed");
            t.cell=new Vector2Int(-7,-6);
            Set(214,72);Set(216,72,146,155,67);
            OuterRoads.MatchPaving(t);
            Check(t.pixels[Pixel(214,72)]==158&&t.pixels[Pixel(216,72)]==76,"ordinary paving");
            Console.WriteLine("Drive 818 and campus exclusions passed.");
        }
    }
}
