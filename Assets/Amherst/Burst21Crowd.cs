using System.Diagnostics;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Amherst
{
    internal sealed partial class FolkWalks
    {
        // Only the original map has pixels. Emit continuous horizontal strips
        // of public paving directly, without a second coverage or height field.
        const int Side=WorldData.Pixels,Page=Side+2;
        [BurstCompile]
        struct Survey : IJob
        {
            [ReadOnly] public NativeArray<byte> ground,field,land;
            [ReadOnly] public NativeArray<float> linear;
            public NativeList<int3> strips;
            public void Execute(){
                for(int y=0;y<Side;y++)for(int x=0;x<Side;x++){
                    if(!Public(x,y))continue;
                    int first=x;
                    while(++x<Side&&Public(x,y)){}
                    strips.Add(new int3(first,x,y));
                }
            }
            bool Public(int x,int y){
                int k=4*((y+1)*Page+x+1);
                // Groundwork's authority channel supersedes the old survey.
                // Asphalt by itself is never a pedestrian connection.
                if(ground.Length!=0&&ground[k+3]>=128){
                    if(ground[k+1]>=128)return true;
                    if(ground[k]>=128)return false;
                }else if(field.Length!=0){
                    if(field[k+3]>=124)return true;
                    if(field[k+2]>=124)return false;
                }
                if(land.Length==0)return false;
                int i=4*(y*Side+x);
                return Paved(linear[land[i]],linear[land[i+1]],linear[land[i+2]]);
            }
        }
        static bool Paved(float r,float g,float b){
            float a=(r-.61f)*(r-.61f)+(g-.462f)*(g-.462f)+(b-.266f)*(b-.266f);
            float d=(r-.395f)*(r-.395f)+(g-.318f)*(g-.318f)+(b-.201f)*(b-.201f);
            return a<.122f*.122f||d<.089f*.089f;
        }
        static readonly float[] Linear=LinearTable();
        static float[] LinearTable(){
            var table=new float[256];
            for(int i=0;i<table.Length;i++)table[i]=Mathf.GammaToLinearSpace(i/255f);
            return table;
        }
        public static bool Footpath(Color32 c)=>Paved(Linear[c.r],Linear[c.g],Linear[c.b]);

        Survey survey;
        JobHandle handle;
        static void Snapshot(ref NativeArray<byte> page,byte[] source,int side){
            int count=4*side*side;
            if(source==null||source.Length<count)count=0;
            if(!page.IsCreated||page.Length!=count)Burst21.Renew(ref page,count,NativeArrayOptions.UninitializedMemory);
            if(count>0)NativeArray<byte>.Copy(source,0,page,0,count);
        }
        void StartSurvey(WorldData.Tile tile){
            // Reuse snapshots after Complete. Streaming can recycle every managed
            // input while the job runs.
            Snapshot(ref survey.ground,tile.ground,Page);
            Snapshot(ref survey.field,tile.walkField,Page);
            Snapshot(ref survey.land,tile.pixels,Side);
            if(!survey.linear.IsCreated)survey.linear=new NativeArray<float>(Linear,Allocator.Persistent);
            if(!survey.strips.IsCreated)survey.strips=new NativeList<int3>(512,Allocator.Persistent);
            else survey.strips.Clear();
#if AMHERST_TESTS
            if(!Burst21.On){survey.Execute();return;}
#endif
            handle=survey.Schedule();
            JobHandle.ScheduleBatchedJobs();
        }
        void EndSurvey(){
            handle.Complete();
            handle=default;
            if(survey.strips.IsCreated)survey.strips.Dispose();
            Burst21.Free(ref survey.linear);
            Burst21.Free(ref survey.land);
            Burst21.Free(ref survey.field);
            Burst21.Free(ref survey.ground);
            survey=default;
        }

#if AMHERST_TESTS
        // Compare direct C# execution against the scheduled Burst job, through
        // two real native builds. Sample every original probe position and
        // compare the spawn list as well. No rounding tolerance for mismatches.
        internal int Compare21(Vector2Int key,out int walkable,out int edges,out double before,out double after){
            bool was=Burst21.On;
            walkable=edges=0;before=after=0;
            if(!game.TownView.Resident(key))return -1;
            var origin=WorldData.Origin(key);
            int Coverage(int index){
                var p=origin+new Vector2(index%Side+.5f,index/Side+.5f)*.5f;
                int kind=Kind(p);
                return kind==None?0:kind+4*Mathf.RoundToInt(100*Lift(p));
            }
            try{
                BuildNow(key);
                Burst21.On=false;
                var clock=Stopwatch.StartNew();
                BuildNow(key);
                before=clock.Elapsed.TotalMilliseconds;
                var old=Get(key);
                var samples=new int[Side*Side];
                for(int i=0;i<samples.Length;i++){
                    samples[i]=Coverage(i);
                    if(samples[i]!=0)walkable++;
                }
                Burst21.On=true;
                clock.Restart();
                BuildNow(key);
                after=clock.Elapsed.TotalMilliseconds;
                var made=Get(key);
                int wrong=Mathf.Abs(made.spots.Count-old.spots.Count);
                for(int i=0;i<Mathf.Min(made.spots.Count,old.spots.Count);i++)
                    if(made.spots[i]!=old.spots[i])wrong++;
                for(int i=0;i<samples.Length;i++)if(Coverage(i)!=samples[i])wrong++;
                return wrong;
            }finally{Burst21.On=was;}
        }
#endif
    }
}
