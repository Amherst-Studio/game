using UnityEngine;

namespace Amherst
{
    sealed partial class Rooms19Host
    {
#if ENABLE_MONO
        // Compile the first occupied storefront without opening a door or spawning guests.
        internal void Flight259Door(System.Action<System.Delegate> compile){
            compile((System.Action)PreparePassages);
            compile((System.Action<Rooms19Live>)Seat);
            compile((System.Func<Transform,Vector3,Vector3,float,float,bool,Doorway>)Doorway.Create);
            compile((System.Func<Doorway>)gameObject.AddComponent<Doorway>);
            compile((System.Func<HingeJoint>)gameObject.AddComponent<HingeJoint>);
        }
#endif

        // Wait for the destination tile and leave upload frames free.
        void Awake()=>StartCoroutine(Flight259Aprons());
        System.Collections.IEnumerator Flight259Aprons(){
            while(!failed){
                yield return null;
                if(!game||!game.Flying44||game.Flight259Busy||doors==null)continue;
                Flight259WarmApron();
            }
        }
        void Flight259WarmApron(){
#if AMHERST_TESTS
            long scan=Load13.Begin();
#endif
            var focus=game.Flight259DoorFocus;
            for(int i=0;i<doors.Length;i++)for(int d=0;d<doors[i].Length;d++){
                if(aprons!=null&&aprons[i]!=null&&aprons[i][d]>0)continue;
                var at=doors[i][d];
                if((focus-at).sqrMagnitude>LoadAt*LoadAt||!game.Rooms19Resident(at))continue;
#if AMHERST_TESTS
                Load13.Next(Load13.Flight259Scan,ref scan);
#endif
                ApronLength(i,d);
#if AMHERST_TESTS
                Load13.End(Load13.Flight259Apron,scan);
#endif
                return;
            }
#if AMHERST_TESTS
            Load13.End(Load13.Flight259Scan,scan);
#endif
        }
    }
}
