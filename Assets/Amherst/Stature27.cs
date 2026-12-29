using UnityEngine;

namespace Amherst
{
    // How tall people are: metres from the soles of the shoes to the crown, hair left out.
    // "Made" is the body before this; "stands" is what is wanted now.
    public static class Stature27
    {
        // The hero is resized when imported (Editor/HeroHeight27.cs), so everything that reads his bones follows.
        // Measured as the game stands him on the pavement (-height27Probe): 3.7 cm under the 1.873 m of the mesh.
        public const float Hero=1.78f,HeroMade=1.836f;
        public const float HeroImport=Hero/HeroMade;
        // A smaller body sits this much further forward and higher for each part of its height it lost,
        // so that the hands still reach the wheel and the eyes see over it.
        public const float SeatForward=.8f,SeatUp=.6f;
        internal static Vector3 SeatShift(float size)=>new Vector3(0,SeatUp,SeatForward)*(1-size);
        // Townspeople are scaled where they are made. Men average 1.78 m and women 1.65 m; each then keeps
        // the crowd's own spread (.91 to 1.075). All four women stand alike before it: less would put someone under 1.50 m.
        static readonly (string name,float made,float stands)[] bodies={
            ("Aoi",1.800f,1.760f),("Bo",1.824f,1.770f),("Jorge",1.881f,1.800f),("Omari",1.861f,1.800f),("Walter",1.796f,1.770f),
            ("Grace",1.583f,1.650f),("Sunita",1.766f,1.650f),("Vivian",1.809f,1.650f),("Zuri",1.816f,1.650f)
        };
        // The factor for one body by the name of its prefab. 1 for the hero and anyone not listed (Danny keeps his 6 ft 4).
        public static float Of(string name){
            foreach(var b in bodies)if(b.name==name)return b.stands/b.made;
            return 1;
        }
        // For a body posed with its full skeleton and not scaled as a whole by the crowd: the factor sits on the model under it.
        internal static void Fit(People20Rig rig,string name){
            float size=Of(name);
            if(size!=1)rig.animator.transform.localScale=Vector3.one*size;
        }
        // The hero in the private clothes comes from another repository, which may still hold him at his old size.
        // His hips against those of the hero in Git say by how much, so that body, seat and stride agree.
        internal static void FitHero(People20Rig rig,People20Rig sized){
            float size=Hips(sized)/Hips(rig);
            if(Mathf.Abs(size-1)>1e-4f)rig.animator.transform.localScale=Vector3.one*size;
        }
        static float Hips(People20Rig rig){
            foreach(var t in rig.animator.GetComponentsInChildren<Transform>(true))if(t.name=="pelvis")return t.localPosition.magnitude;
            throw new System.InvalidOperationException("no pelvis in "+rig.name);
        }
        internal static float Worn(People20Rig rig)=>rig.animator.transform.localScale.y;
    }
}
