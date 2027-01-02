using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Amherst {
    public sealed partial class Neighborhood {
        // The picture harness puts its own cars on the road in place of traffic.
        internal List<PassingCar> car10Feed;
#if AMHERST_TESTS
        internal string Car10Stats=>FormattableString.Invariant(
            $"mesh parts {fleet.car10Parts} estimated triangles {fleet.car10Triangles} shown {fleet.near}/{fleet.middle}/{fleet.far} moving {fleet.rolling} match {fleet.car10Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency:F3} ms");
#endif
        sealed partial class StreetFleet {
            const int TrafficHistory18=192;
            struct Car10Seen {
                public int shape,color,id,lease;
                public bool taken;
                public Vector3 at;
                public Motion18 motion;
                public TrafficView18 view;
            }
            Car10Seen[] car10Was=new Car10Seen[TrafficHistory18],car10Now=new Car10Seen[TrafficHistory18];
            int car10Before,car10Count,car10Frame=-1,trafficLeases18,trafficIdleCount18;
            readonly List<TrafficView18> trafficViews18=new();
            readonly Stack<TrafficView18>[] trafficIdle18=new Stack<TrafficView18>[Shapes];
#if AMHERST_TESTS
            public int car10Parts,car10Triangles;
            public long car10Ticks;
#endif

            sealed class TrafficView18 {
                public readonly Transform root,body;
                public readonly LODGroup group;
                public readonly LOD[] levels=new LOD[Levels];
                public readonly MeshFilter[] forms=new MeshFilter[Levels];
                public readonly MeshRenderer[] shells=new MeshRenderer[Levels],panes=new MeshRenderer[Levels];
                readonly Transform[] hubs=new Transform[4],wheels=new Transform[4];
                public readonly int shape;
                public MeshRenderer cabin;
                public int lease;
                public float adjust=-1f;
                public bool used,continuous,cabinShown;
                public (int finish,EntityId dent,bool open,bool wreck,bool shadows,bool aisle,bool continuous) appearance=(-1,default,false,false,false,false,false);

                internal TrafficView18(StreetFleet fleet,int shape){
                    this.shape=shape;
                    root=Child(fleet.Home18,"Traffic car");
                    root.gameObject.SetActive(false);
                    body=Child(root,"Body");
                    for(int k=0;k<hubs.Length;k++){
                        hubs[k]=Child(root,"Hub");
                        wheels[k]=Child(hubs[k],"Wheel");
                    }
                    for(int i=0;i<Levels;i++){
                        var parts=fleet.parts[shape*Levels+i];
                        var renderers=new List<Renderer>(6);
                        var shell=shells[i]=Doors18.Stand(body,parts.shell,ShadowCastingMode.Off,
                            fleet.FinishSlots18(parts.shell,fleet.colors[0],fleet.trims[0]));
                        forms[i]=shell.GetComponent<MeshFilter>();
                        renderers.Add(shell);
                        if(parts.windows.vertexCount>1){
                            panes[i]=Doors18.Stand(body,parts.windows,ShadowCastingMode.Off,fleet.glass);
                            renderers.Add(panes[i]);
                        }
                        var alloy=parts.sheet?fleet.trims[0]:parts.alloy??fleet.paint165Alloy;
                        foreach(var wheel in wheels)renderers.Add(Doors18.Stand(wheel,parts.tire,ShadowCastingMode.Off,alloy));
                        levels[i]=new LOD(0,renderers.ToArray());
                    }
                    group=root.gameObject.AddComponent<LODGroup>();
                    group.fadeMode=LODFadeMode.None;
                }
                static Transform Child(Transform parent,string name){
                    var child=new GameObject(name).transform;
                    child.SetParent(parent,false);
                    return child;
                }
                public void Pose(in Matrix4x4 pose,in Matrix4x4 shell){
                    root.SetPositionAndRotation(pose.GetPosition(),pose.rotation);
                    var scale=pose.lossyScale;
                    if(root.localScale!=scale)root.localScale=scale;
                    body.SetPositionAndRotation(shell.GetPosition(),shell.rotation);
                }
                public void Wheel(int index,Vector3 center,Quaternion spin,Vector3 scale){
                    var hub=hubs[index];
                    if(hub.localPosition!=center)hub.localPosition=center;
                    if(hub.localScale!=scale)hub.localScale=scale;
                    wheels[index].localRotation=spin;
                }
            }

#if AMHERST_TESTS
            void Car10Count(Mesh mesh,int instances,int part=0){car10Parts+=instances;car10Triangles+=(int)(mesh.GetIndexCount(part)/3)*instances;}
#endif
            void Car10Turn(){
#if AMHERST_TESTS
                car10Parts=car10Triangles=0;car10Ticks=0;
#endif
                if(Time.frameCount!=car10Frame){
                    // A vehicle unseen for a frame has no continuous pose.
                    bool next=Time.frameCount==car10Frame+1;
                    (car10Was,car10Now)=(car10Now,car10Was);
                    car10Before=next?car10Count:0;
                    car10Frame=Time.frameCount;
                }
                for(int i=0;i<car10Before;i++)car10Was[i].taken=false;
                foreach(var view in trafficViews18){view.used=false;view.cabinShown=false;}
                car10Count=0;
            }

            // Known IDs follow their car through paint changes. Legacy and test feeds without an ID
            // keep the nearest matching shape and paint, within the original three-metre reach.
            Car10Seen FindTraffic18(int shape,int color,int id,Vector3 at){
#if AMHERST_TESTS
                long began=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                int best=-1;float nearest=9f;
                for(int i=0;i<car10Before;i++){
                    ref var old=ref car10Was[i];
                    if(old.taken||old.shape!=shape||old.id!=id||(id==0&&old.color!=color))continue;
                    float d=(old.at-at).sqrMagnitude;
                    if(d<nearest){nearest=d;best=i;}
                }
#if AMHERST_TESTS
                car10Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
#endif
                if(best<0)return default;
                car10Was[best].taken=true;
                return car10Was[best];
            }

            TrafficView18 Traffic18(int shape,in Car10Seen prior){
                var view=prior.view;
                if(view!=null&&view.lease==prior.lease&&!view.used&&view.root&&view.root.gameObject.activeSelf){
                    view.continuous=view.used=true;
                    return view;
                }
                var idle=trafficIdle18[shape];
                if(idle!=null&&idle.Count>0){
                    view=idle.Pop();
                    trafficIdleCount18--;
                }else view=new TrafficView18(this,shape);
                view.lease=++trafficLeases18;
                view.used=true;
                view.continuous=false;
                trafficViews18.Add(view);
                return view;
            }

            void RememberTraffic18(int shape,int color,int id,Vector3 at,in Motion18 motion,TrafficView18 view){
                if(car10Count<car10Now.Length)
                    car10Now[car10Count++]=new Car10Seen{shape=shape,color=color,id=id,at=at,motion=motion,view=view,lease=view?.lease??0};
            }

            void TrafficFinish18(TrafficView18 view,float adjust,int finish,int state,Mesh dent,bool open,bool wreck,bool shadows,bool aisle){
                if(view.adjust!=adjust){
                    view.adjust=adjust;
                    view.levels[0].screenRelativeTransitionHeight=Solid18.Share(MovingNear+adjust);
                    view.levels[1].screenRelativeTransitionHeight=Solid18.Share(MovingMiddle+adjust);
                    view.levels[2].screenRelativeTransitionHeight=Solid18.Share(FleetReach);
                    view.group.SetLODs(view.levels);
                    // The same one-metre reference as the other streamed LODGroups.
                    view.group.size=1f;
                    view.group.localReferencePoint=Vector3.zero;
                }
                if(wreck)dent=null;
                var appearance=(finish,dent?dent.GetEntityId():default,open,wreck,shadows,aisle,view.continuous);
                if(view.appearance==appearance)return;
                view.appearance=appearance;
                for(int i=0;i<Levels;i++){
                    var shell=view.shells[i];
                    var pane=view.panes[i];
                    var form=view.forms[i];
                    var mesh=dent?dent:parts[view.shape*Levels+i].shell;
                    if(form.sharedMesh!=mesh)form.sharedMesh=mesh;
                    shell.sharedMaterials=FinishSlots18(mesh,wreck?wreck31Char:colors[finish],wreck?wreck31Char:trims[state]);
                    shell.enabled=!open;
                    if(pane)pane.enabled=!open&&!wreck;
                    foreach(var renderer in view.levels[i].renderers){
                        bool casts=renderer!=pane&&(shadows||(renderer==shell&&dent));
                        var shadowMode=casts?ShadowCastingMode.On:ShadowCastingMode.Off;
                        if(renderer.shadowCastingMode!=shadowMode)renderer.shadowCastingMode=shadowMode;
                        renderer.AisleLight(aisle);
                        if(renderer!=pane)Doors18.Moves((MeshRenderer)renderer,view.continuous);
                    }
                }
            }

            void FinishTraffic18(){
                // Return unseen views after matching so the first appearance never uses an unrelated previous pose.
                int kept=0;
                for(int i=0;i<trafficViews18.Count;i++){
                    var view=trafficViews18[i];
                    if(view.used){
                        trafficViews18[kept++]=view;
                        if(view.cabin&&view.cabin.enabled!=view.cabinShown)view.cabin.enabled=view.cabinShown;
                        if(!view.root.gameObject.activeSelf)view.root.gameObject.SetActive(true);
                        continue;
                    }
                    view.root.gameObject.SetActive(false);
                    if(trafficIdleCount18>=TrafficHistory18){UnityEngine.Object.Destroy(view.root.gameObject);continue;}
                    (trafficIdle18[view.shape]??=new Stack<TrafficView18>()).Push(view);
                    trafficIdleCount18++;
                }
                trafficViews18.RemoveRange(kept,trafficViews18.Count-kept);
            }

#if AMHERST_TESTS
            void CountTraffic18(Parts level,Mesh dent,bool open,bool wreck){
                if(!open){
                    var mesh=dent&&!wreck?dent:level.shell;
                    for(int i=0;i<mesh.subMeshCount;i++)Car10Count(mesh,1,i);
                    if(!wreck&&level.windows.vertexCount>1)Car10Count(level.windows,1);
                }
                Car10Count(level.tire,4);
            }
#endif

            // The paint material ships with its motion vector pass switched off.
            void Car10Motion(){
                foreach(var paint in colors)if(paint)paint.SetShaderPassEnabled("MOTIONVECTORS",true);
            }
        }
    }
}
