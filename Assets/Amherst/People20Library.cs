using System;
using UnityEngine;

namespace Amherst
{
    // Who lives here and how they move: MetaHuman bodies and Epic's animations as
    // Unity Humanoid assets. Editor/People20Build.cs writes it to Resources/People20.
    // Epic's files are not in Git, so neither is that folder.
    public sealed class People20Library : ScriptableObject
    {
        [Serializable] public struct Grip {
            public bool left;
            public int first,last;
            public float side,depth;
        }
        [Serializable] public sealed class Clip {
            public string name;
            public int gender;               // 0 male, 1 female, 2 both
            public AnimationClip clip;
            public float cycle;              // metres per stride, 0 for clips that stay put
            public int strides=1;            // strides in one pass of a loop
            public float offset;             // where the left foot first lands, 0..1
            public float[] stride;           // strides taken at each moment
            public byte[] contact;           // bit 0 left foot down, bit 1 right, evenly spaced
            public string measurement;
            public float[] turn,forward,up;
            public float height,exitPhase;
            public int shelf;
            public Grip[] hands;
            public float[] travel;           // metres covered so far at the same moments
        }
        [Serializable] public sealed class Person {
            public string name;
            public bool female;
            public GameObject prefab;
            public float back;           // from the chest bone to the surface of the back, in metres
            public float front,shoulder; // to the chest and to the top of the shoulders where a strap lies
            public Material[] looks;         // civilian outfits
        }
        public Clip[] clips;
        public Person hero;
        public Person[] people;
        public float humanScale=1;           // of the body the clips were measured on
    }
}
