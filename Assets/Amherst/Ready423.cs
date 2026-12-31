#if ENABLE_MONO && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine;

namespace Amherst
{
    // A Mono build compiles a method the first time it is called, in the middle of that frame: a large
    // one takes several milliseconds. Compile them on a thread of their own while the game
    // loads. An IL2CPP build has nothing left to compile, so this is only here for Mono.
    static class Ready423
    {
        static volatile bool stop;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin(){
#if AMHERST_TESTS
            if(Valley.Has("-coldCode423"))return;
#endif
            if(Valley.Headless)return;
            // Compiling a method also runs the static constructor of its class. Those may use Unity, which only the main
            // thread may do: run the two big ones here and leave out every other class that has one.
            RuntimeHelpers.RunClassConstructor(typeof(Homecoming).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(Neighborhood).TypeHandle);
            Application.quitting+=()=>stop=true;
            new Thread(Work){IsBackground=true,Priority=System.Threading.ThreadPriority.BelowNormal,Name="Ready423"}.Start();
        }
        static void Work(){
            long began=System.Diagnostics.Stopwatch.GetTimestamp();
            int done=0,left=0,failed=0;
#if AMHERST_TESTS
            var slow=new List<(double ms,string name)>();
#endif
            const BindingFlags all=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
            Type[] types;
            try{types=typeof(Homecoming).Assembly.GetTypes();}
            catch(ReflectionTypeLoadException e){types=e.Types;}
            var order=new List<Type>(types.Length+2){typeof(Homecoming),typeof(Neighborhood)};
            foreach(var t in types)if(t!=null&&t!=typeof(Homecoming)&&t!=typeof(Neighborhood))order.Add(t);
            for(int i=0;i<order.Count&&!stop;i++){
                var type=order[i];
                if(type.IsInterface||type.ContainsGenericParameters||i>1&&type.TypeInitializer!=null){left++;continue;}
                foreach(var method in type.GetMethods(all)){
                    if(stop)return;
                    if(method.IsAbstract||method.ContainsGenericParameters||(method.Attributes&MethodAttributes.PinvokeImpl)!=0||
                        (method.GetMethodImplementationFlags()&(MethodImplAttributes.InternalCall|MethodImplAttributes.Runtime))!=0)continue;
#if AMHERST_TESTS
                    long at=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                    // PrepareMethod does nothing in Unity's Mono. Asking for the address compiles the method.
                    try{method.MethodHandle.GetFunctionPointer();done++;}
                    catch(Exception){failed++;}
#if AMHERST_TESTS
                    double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-at)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    if(ms>2)slow.Add((ms,type.Name+"."+method.Name));
#endif
                }
            }
#if AMHERST_TESTS
            slow.Sort((a,b)=>b.ms.CompareTo(a.ms));
            for(int i=0;i<slow.Count&&i<40;i++)Debug.Log(FormattableString.Invariant($"AMHERST ready423 slow {slow[i].ms:F1} ms {slow[i].name}"));
            Debug.Log(FormattableString.Invariant($"AMHERST ready423 {done} methods in {(System.Diagnostics.Stopwatch.GetTimestamp()-began)/(double)System.Diagnostics.Stopwatch.Frequency:F1} s, {failed} failed, {left} classes left out"));
#endif
        }
    }
}
#endif
