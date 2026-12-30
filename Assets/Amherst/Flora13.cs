using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Which tree or shrub stands where. They stand in for the generated ones at draw time: every record keeps its pose,
// height, trunk collision and seed. The plants themselves are in Trees18.cs.
namespace Amherst {
    public sealed partial class Neighborhood {
        // Models 0..7 are trees, 8..13 shrubs. Tree.model13 is the model plus one; 0 keeps the old mesh.
        internal const int Hedge13=9,Evergreen13=10,Rhodo13=11,Burning13=12,Hydrangea13=13,Bare13=14;
        const int Trees13=8;
        static bool plants13;
        const float HandHomeX=662,HandHomeZ=1016,HandHomeKeep=40;

        // Which tree stands for an old crown. Pure function of the place, so read jobs may call it.
        static byte Pick13(int species,float x,float z,int trim){
            if(!plants13||species<0||species>=18)return 0;
            // Lifted pines (YardTrees.cs).
            if(trim>8&&species>=15)return (byte)7;
            float h=Valley.Hash01(x,z,1301);
            int sugar=Valley.Hash01(x,z,1302)<.5f?0:1;
            if(species>=15)return (byte)((h<.58f?6:7)+1);
            const int oak=2,red=3,birch=4,elm=5;
            if(species>=9){
                // The Common and the older streets round it (world z is north).
                float cx=x+380,cz=z+1650;
                if(cx*cx+cz*cz<520*520)return (byte)((h<.46f?elm:h<.8f?sugar:h<.9f?red:oak)+1);
                return (byte)((h<.45f?sugar:h<.69f?oak:h<.9f?red:elm)+1);
            }
            // Birch comes in small groups.
            if(Mathf.PerlinNoise(x*.047f+19.3f,z*.047f+71.7f)>.68f&&h<.75f)return birch+1;
            return (byte)((h<.34f?sugar:h<.62f?oak:h<.94f?red:elm)+1);
        }

        static byte Shrub13(int shrub,float x,float z)=>
            plants13&&(x-HandHomeX)*(x-HandHomeX)+(z-HandHomeZ)*(z-HandHomeZ)>=HandHomeKeep*HandHomeKeep?(byte)shrub:(byte)0;
        // Columns of the fallen-leaf colours (YardCover.cs) for the new trees; 15 and up are needles.
        static readonly int[] LeafFamily13={4,4,2,4,1,3,15,16};

        void LoadFlora13(){
            plants13=false;
            Shader.SetGlobalFloat("_TreeSway",1);
            try{LoadTrees18();plants13=true;}
            catch(Exception e){Debug.LogError("AMHERST plants13 disabled: "+e.Message);}
        }
        void Flora13Release(){
            plants13=false;
            if(woods156Templates)Destroy(woods156Templates);
            foreach(var material in woods156Materials)Destroy(material);
            woods156Materials.Clear();
        }
        void Flora13Clear(){
            if(plants13)foreach(var k in kinds18)k.far.Clear();
        }
        // From GatherGrove, for every record that has a new model.
        void Flora13Add(in Tree tree,Matrix4x4 m,float d,float dx,float dz,float range,Grove21 kept=null,int n=0){
            int k=tree.model13;
            if(k<=Trees13){Tree18(tree,m,range,kept,n);return;}
            float grown=1;
            if(tree.brushRange>0){
                grown=Mathf.Clamp01(k==Bare13?(95-Mathf.Sqrt(d))/25:(tree.brushRange-Mathf.Sqrt(d))/49);
                if(grown<=0)return;
            }
            if(m.m11!=tree.pose.m11)kept=null;       // already smaller: not the pose that is remembered
            // The hedge and shrubs round houses were sunk for the old leaf cards' sake.
            if(tree.species<18)m.m13+=.06f;
            // Planted yard fronds carry the final prefab transform. Wild fronds
            // and existing tree-based shrubs still use thicket substitution.
            // Keep mapped roots and yard fits intact. Wild brush varies in small colonies.
            if(k==Evergreen13&&!tree.yardRoot&&tree.species>=18){
                float stand=Valley.Hash01(Mathf.FloorToInt(m.m03*.25f),Mathf.FloorToInt(m.m23*.25f));
                if(stand<.29f)k=Rhodo13;
                else if(stand<.48f)k=Burning13;
            }
            Shrub18(k,tree.species>=18?3+tree.species-18:tree.species%3,m,grown,d,kept,n,
                fitted:tree.yardRoot&&tree.species>=18,
                wild:!tree.yardRoot&&tree.model13==Evergreen13&&tree.brushRange==157);
        }
        // Foundation beds (YardCover.cs): kind 0..2 is the house's own shrub.
        void Flora13Bed(int brush,Vector2 p,in Matrix4x4 m,float d){
            int k=brush==0?Hydrangea13:brush==1?Rhodo13:Evergreen13;
            if(Campus10.Lawn(Data,p))k=brush==1?Evergreen13:Burning13;
            var pose=m;pose.m13+=.03f;
            Shrub18(k,brush,pose,1,d);
        }
        void Flora13Draw(){
            if(plants13)Trees18Draw();
        }
    }
}
