using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    // Brass from the same cylinder often lands together. Keep a single clink per contact batch.
    internal sealed class Cases76 : MonoBehaviour
    {
        readonly List<ParticleCollisionEvent> contacts76=new(64);
        ParticleSystem cases76;
        void Awake()=>cases76=GetComponent<ParticleSystem>();
        void OnParticleCollision(GameObject other){
            if(cases76.GetCollisionEvents(other,contacts76)>0)
                Homecoming.Fx76("shell",contacts76[0].intersection,.55f);
        }
    }
}
