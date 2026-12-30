using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Amherst {
    // Traffic car pictures.
    public sealed partial class Neighborhood {
        public struct Car10Pose { public Matrix4x4 objectToWorld,prevObjectToWorld; internal Vector4 paint133Film; }
        // The picture harness puts its own cars on the road in place of the traffic.
        internal List<PassingCar> car10Feed;
        internal string Car10Stats=>FormattableString.Invariant(
            $"submissions {fleet.car10Draws} triangles {fleet.car10Triangles} shown {fleet.near}/{fleet.middle}/{fleet.far} moving {fleet.rolling} match {fleet.car10Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency:F3} ms");
        sealed partial class StreetFleet {
            // The probe can request one detail level.
            public int car10Level=-1;
            struct Car10Seen {
                internal int key,shape,lod;
                internal float blur129Travel;
                internal bool taken;
                internal Matrix4x4 pose,body;
                internal Motion18 motion;
            }
            Matrix4x4[] blur129Old=new Matrix4x4[192*4],blur129New=new Matrix4x4[192*4];
            Car10Seen[] car10Was=new Car10Seen[192],car10Now=new Car10Seen[192];
            int car10Before,car10Count,car10Frame=-1;
            public int car10Draws,car10Triangles;
            public long car10Ticks;
            void Car10Count(Mesh mesh,int instances,int part=0){car10Draws++;car10Triangles+=(int)(mesh.GetIndexCount(part)/3)*instances;}
            void Car10Turn(){
                car10Draws=car10Triangles=0;car10Ticks=0;
                if(Time.frameCount!=car10Frame){
                    // Cars unseen for a frame must not be matched with a stale pose.
                    bool next=Time.frameCount==car10Frame+1;
                    (blur129Old,blur129New)=(blur129New,blur129Old);
                    var spare=car10Was;car10Was=car10Now;car10Now=spare;car10Before=next?car10Count:0;
                    car10Frame=Time.frameCount;
                }
                for(int i=0;i<car10Before;i++)car10Was[i].taken=false;
                car10Count=0;
            }
            // Follow the vehicle ID through sorting, braking and paint changes.
            int Car10Previous(int shape,int key,int lod,in Matrix4x4 pose,ref Motion18 motion,float? rack79,out int slot,bool loose129){
                long began=System.Diagnostics.Stopwatch.GetTimestamp();
                int best=-1;
                if(key!=0)for(int i=0;i<car10Before;i++){
                    ref var old=ref car10Was[i];
                    if(old.key!=key||old.taken||old.shape!=shape)continue;
                    if((pose.GetPosition()-old.pose.GetPosition()).sqrMagnitude<16){
                        old.taken=true;
                        if(!loose129)motion=old.motion;
                        if(!Blur129.cut&&old.lod==lod)best=i;
                    }
                    break;
                }
                if(!loose129)Motion18Now(shape,in pose,ref motion);
                if(rack79.HasValue)motion.steer=rack79.Value*Mathf.Rad2Deg;
                slot=car10Count<car10Now.Length?car10Count++:-1;
                if(slot>=0)car10Now[slot]=new Car10Seen{shape=shape,key=key,lod=lod,pose=pose,motion=motion};
                car10Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
                return best;
            }
            // The paint material ships with its motion vector pass switched off.
            void Car10Motion(){
                foreach(var paint in colors)Blur129.MaterialPass(paint);
                foreach(var trim in trims)Blur129.MaterialPass(trim);
            }
        }
    }
}
