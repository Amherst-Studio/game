using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Amherst
{
    public sealed partial class Shops15Host
    {
        internal static Shops15Host Show15Live=>shops15Live;
        internal void Show15Open(int index)=>Shops15Open(index);
    }

    public sealed partial class Homecoming
    {
        RenderTexture auditTarget;
        // Opt-in local acceptance run. Never change the player's save or photo library.
        string TestFolder=>Environment.GetEnvironmentVariable("AMHERST_OUTPUT")??Path.Combine(Application.temporaryCachePath,"AmherstPlayCheck");

        readonly HashSet<Key> castTaps = new HashSet<Key>();
        readonly HashSet<Key> castHeld = new HashSet<Key>();

        IEnumerator CastKey(Key key){
            Require(testing&&page==0&&!cleanFrame,"cast controls in gameplay");
            castTaps.Add(key);
            yield return null;
            castTaps.Remove(key);
        }
    }
}
