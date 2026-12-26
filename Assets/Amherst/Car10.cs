using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Amherst {
    // Traffic car pictures. -nocar10 draws them as before.
    public sealed partial class Neighborhood {
        public struct Car10Pose { public Matrix4x4 objectToWorld,prevObjectToWorld; }
        // The picture harness puts its own cars on the road in place of the traffic.
        internal List<PassingCar> car10Feed;
        internal void Car10Draw(bool off,int level){fleet.car10Off=off;fleet.car10Level=level;}
        internal string Car10Stats=>FormattableString.Invariant(
            $"submissions {fleet.car10Draws} triangles {fleet.car10Triangles} shown {fleet.near}/{fleet.middle}/{fleet.far} moving {fleet.rolling} match {fleet.car10Ticks*1000.0/System.Diagnostics.Stopwatch.Frequency:F3} ms");
        sealed partial class StreetFleet {
            // Test switches: draw every car by the old rules, or at one detail level.
            public bool car10Off=Valley.Has("-nocar10");
            public int car10Level=-1;
            struct Car10Seen { public int shape,color;public float travel;public bool taken;public Matrix4x4 pose;public Motion18 motion; }
            Car10Seen[] car10Was=new Car10Seen[192],car10Now=new Car10Seen[192];
            int car10Before,car10Count,car10Frame=-1;
            public int car10Draws,car10Triangles;
            public long car10Ticks;
            void Car10Count(Mesh mesh,int instances){car10Draws++;car10Triangles+=(int)(mesh.GetIndexCount(0)/3)*instances;}
            void Car10Turn(){
                car10Draws=car10Triangles=0;car10Ticks=0;
                if(Time.frameCount!=car10Frame){
                    // Cars unseen for a frame must not be matched with a stale pose.
                    bool next=Time.frameCount==car10Frame+1;
                    var spare=car10Was;car10Was=car10Now;car10Now=spare;car10Before=next?car10Count:0;
                    car10Frame=Time.frameCount;
                }
                for(int i=0;i<car10Before;i++)car10Was[i].taken=false;
                car10Count=0;
            }
            // The fleet list carries no identity: the nearest car of the same body and colour a moment ago is the same car.
            void Car10Previous(int shape,int color,Matrix4x4 pose,float travel,ref Matrix4x4 was,ref float rolled,ref Motion18 before,ref Motion18 motion){
                long began=System.Diagnostics.Stopwatch.GetTimestamp();
                int best=-1;float nearest=9;
                for(int i=0;i<car10Before;i++){
                    if(car10Was[i].taken||car10Was[i].shape!=shape||car10Was[i].color!=color)continue;
                    float x=car10Was[i].pose.m03-pose.m03,y=car10Was[i].pose.m13-pose.m13,z=car10Was[i].pose.m23-pose.m23;
                    float d=x*x+y*y+z*z;
                    if(d<nearest){nearest=d;best=i;}
                }
                if(best>=0){car10Was[best].taken=true;was=car10Was[best].pose;rolled=car10Was[best].travel;before=motion=car10Was[best].motion;}
                Motion18Now(shape,in pose,ref motion);
                if(best<0)before=motion;
                if(car10Count<car10Now.Length)car10Now[car10Count++]=new Car10Seen{shape=shape,color=color,pose=pose,travel=travel,motion=motion};
                car10Ticks+=System.Diagnostics.Stopwatch.GetTimestamp()-began;
            }
            // The paint material ships with its motion vector pass switched off.
            void Car10Motion(){
                if(!car10Off||Valley.Has("-car10Probe"))foreach(var paint in colors)paint.SetShaderPassEnabled("MOTIONVECTORS",true);
            }
            // Repaired body shells (StreamingAssets/Car10/shells.bytes): trim tucked under the paint and unholed far bodies.
            void Car10Shells(int entries){
                bool probe=Valley.Has("-car10Probe");
                string path=Path.Combine(Application.streamingAssetsPath,"Car10/shells.bytes");
                if((car10Off&&!probe)||!File.Exists(path))return;
                using(var input=new BinaryReader(File.OpenRead(path))){
                    if(input.ReadUInt32()!=0x30314143||input.ReadInt32()!=entries)throw new InvalidDataException("Unknown car shell file");
                    for(int count=input.ReadInt32();count>0;count--){
                        int shape=input.ReadInt32(),level=input.ReadInt32();
                        var made=Import(input,entries,false,"Car10 "+shape+" / "+level,level==0);
                        for(int set=0;set<2;set++){
                            var q=parts[set*Shapes*Levels+shape*Levels+level];
                            if(probe)q.was=q.shell;
                            q.shell=made;
                        }
                    }
                }
            }
        }
    }
}
