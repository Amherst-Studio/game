#if AMHERST_TESTS
using System.Collections;
using System.IO;
using UnityEngine;
using S=Amherst.Deform124Solver;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // C16Where already carries a stamp and two floats. Each half fits exactly.
        uint?[,] dent234Reports;
        int dent234Uploads,dent242Faults;
        string dent242Exchange;
        Deform129Step dent242PeakStep;
        double dent242PeakCost;
        void Dent242Peak(){
            dent242PeakStep=Deform129Step.Dispatch;
            dent242PeakCost=fix132DispatchTicks*1000.0/System.Diagnostics.Stopwatch.Frequency;
            if(deform129Start!=Time.frameCount)return;
            for(int i=0;i<(int)Deform129Step.Count;i++){
                double ms=deform129Times[0,i];
                if(i==(int)Deform129Step.Dispatch)ms+=fix132DispatchTicks*1000.0/System.Diagnostics.Stopwatch.Frequency;
                if(ms>dent242PeakCost){dent242PeakCost=ms;dent242PeakStep=(Deform129Step)i;}
            }
        }
        // Both players and the optional server share the test machine. Keep the captures with the shots.
        static string Dent242Path(uint id)=>Path.Combine(Path.GetTempPath(),$"dent242-{id:X8}.bin");
        bool Dent242Compare(uint? first,uint? second,out string numbers){
            numbers="missing shell report";
            if(!first.HasValue||!second.HasValue)return false;
            string a=Dent242Path(first.Value),b=Dent242Path(second.Value);
            if(a==b||!File.Exists(a)||!File.Exists(b))return false;
            using var x=new BinaryReader(File.OpenRead(a));
            using var y=new BinaryReader(File.OpenRead(b));
            double sum=0,max=0;
            int count=0;
            numbers="different panel layout";
            while(true){
                int panel=x.ReadInt32();
                if(panel!=y.ReadInt32())return false;
                if(panel<0)break;
                int n=x.ReadInt32();
                if(n!=y.ReadInt32())return false;
                for(int i=0;i<n;i++){
                    double dx=x.ReadSingle()-y.ReadSingle(),dy=x.ReadSingle()-y.ReadSingle(),dz=x.ReadSingle()-y.ReadSingle();
                    double mm=1000*System.Math.Sqrt(dx*dx+dy*dy+dz*dz);
                    sum+=mm;max=System.Math.Max(max,mm);count++;
                }
            }
            int host=x.ReadInt32(),guest=y.ReadInt32();
            numbers=$"vertices={count} largestMm={max:F6} meanMm={sum/System.Math.Max(count,1):F6} scrape={host}/{guest}";
            return count>0&&max<=2&&host>0&&System.Math.Abs(host-guest)*20<=host;
        }
        long dent234Target;
        bool dent234WrongCar;
        void Dent234Hear(int from,int stamp,Vector2 halves){
            if((uint)stamp<dent234Reports.GetLength(1))
                dent234Reports[from,stamp]=(uint)halves.x|((uint)halves.y<<16);
        }
        void Dent234Send(int stamp,uint hash){
            var w=Coop16Begin16(C16Probe);
            w.Byte(C16Where);w.I32(stamp);w.F32(hash&65535);w.F32(hash>>16);
            Coop16Send(w);
            dent234Reports[Coop16Me,stamp]=hash;
        }
        void Dent234Log(string line,string trace,LogType type){
            if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert||line.Contains("Connection lost"))dent242Faults++;
            if(line.IndexOf("invalid upload vertices",System.StringComparison.OrdinalIgnoreCase)>=0)dent234Uploads++;
        }
        static uint Dent234Mix(uint hash,int value)=>unchecked((hash^(uint)value)*16777619u);
        static Deform124Patch Dent234Hit(int hit,Bounds box)=>S.Case(hit==0?1:hit==1?0:5,box);

        Transform Dent234Root(int seat,int model){
            if(seat==Coop16Me)return Crash8BodyRoot(model);
            var g=coop16Guests[seat];
            return g.shell&&g.shellCoupe==(model==1)&&g.deform124Model&&
                g.deform124Model.IsChildOf(g.shell)?g.deform124Model:null;
        }
        bool Dent234Ready(int seat,int model){
            if(Wreck31Own(seat)!=Wreck31Own(seat,model==1))return false;
            if(seat!=Coop16Me&&(coop16Guests[seat].flags&F16Walking)!=0)return false;
            if(coop16ServerOn)return true;
            var root=Dent234Root(seat,model);
            return root&&root.gameObject.activeInHierarchy;
        }
        bool Dent234Stock(int seat,int model){
            if(Deform124Busy||Wreck31At(Wreck31Own(seat,model==1))!=null)return false;
            if(coop16ServerOn)return true;
            var root=Dent234Root(seat,model);
            if(!root||!root.gameObject.activeInHierarchy)return false;
            var stock=crash8Bodies[model];
            foreach(var p in stock.parts){
                if(!p.filter||p.filter.transform.parent!=stock.root)continue;
                int i=p.filter.transform.GetSiblingIndex();
                if(i>=root.childCount||!root.GetChild(i).TryGetComponent<MeshFilter>(out var f)||f.sharedMesh!=p.stock)return false;
                if(seat==Coop16Me&&p.paint&&!p.skin.Dent208Verify(true,out _,out _))return false;
            }
            return true;
        }
        // Check the uploaded streams on the car the player sees, including the cut index buffer.
        uint Dent234Mesh(Crash8Shape_ body,Bounds box,int hit,string label){
            int moved=0,paint=0,remote=0,rejected=0;
            bool valid=true;
            string path=Path.Combine(TestFolder,label.Replace(' ','-')+"-"+Coop16Me+".bin");
            using var output=new BinaryWriter(File.Create(path));
            var point=Dent234Hit(hit<0?1:hit,box).a.point;
            foreach(var p in body.parts){
                rejected+=p.skin.Dent156Rejected;
                if(p.skin.Deform129Mismatch(p.copy)>=0){valid=false;continue;}
                if(!p.paint||!p.view||!p.view.enabled||p.view.forceRenderingOff||!p.view.gameObject.activeInHierarchy)continue;
                if(!p.filter||p.filter.sharedMesh!=p.copy||!p.filter.transform.IsChildOf(body.root)){valid=false;continue;}
                valid&=p.skin.Dent208Verify(false,out _,out _);
                using var snapshot=Mesh.AcquireReadOnlyMeshData(p.filter.sharedMesh);
                var data=snapshot[0];
                var positions=data.GetVertexData<Vector3>(0);
                var uv=data.GetVertexData<Vector4>(p.skin.Deform129Tangents?3:2);
                var indices=data.GetIndexData<int>();
                output.Write(p.filter.transform.GetSiblingIndex());output.Write(positions.Length);
                for(int i=0;i<positions.Length;i++){
                    var atBody=p.toBody.MultiplyPoint3x4(positions[i]);
                    output.Write(atBody.x);output.Write(atBody.y);output.Write(atBody.z);
                    if(uv[i].w<=0)continue;
                    var at=p.toBody.MultiplyPoint3x4(p.rest[i]);
                    bool near=false;
                    for(int k=0;k<=hit;k++){
                        var d=at-Dent234Hit(k,box).a.point;
                        float axis=k==0?d.z:d.x;
                        if(d.sqrMagnitude-.62f*axis*axis<=.51f*.51f)near=true;
                    }
                    if(hit>=0&&!near)remote++;
                    if((at-point).sqrMagnitude<.51f*.51f)paint++;
                }
                for(int i=0;i<indices.Length;i+=3){
                    int j=indices[i];
                    if(j==indices[i+1]||j==indices[i+2]||indices[i+1]==indices[i+2])continue;
                    for(int k=i;k<i+3;k++){
                        j=indices[k];
                        if((p.toBody.MultiplyPoint3x4(p.rest[j])-point).sqrMagnitude<1&&
                            (positions[j]-p.rest[j]).sqrMagnitude>.000004f)moved++;
                    }
                }
            }
            Coop16Check(valid&&rejected==0&&moved>0&&remote==0&&paint>0,label+" visible shell",
                $"movedCorners={moved} scrape={paint} outside={remote} rejected={rejected}");
            output.Write(-1);output.Write(paint);output.Close();
            uint id=unchecked((uint)System.Guid.NewGuid().GetHashCode());
            string exchange=Dent242Path(id);
            File.Copy(path,exchange);
            dent242Exchange=exchange;
            return id;
        }

        void Dent234Read(int seat,int model,int hit,int stamp,string label){
            long key=Wreck31Own(seat,model==1);
            wreck31.TryGetValue(key,out var record);
            var state=record?.deform124;
            var bytes=record?.damage.deform124;
            if(state==null||bytes?.Length!=Deform124Bytes||Deform124Busy){
                Coop16Check(false,label+" missing completed dent");return;
            }
            uint hash=2166136261;
            double sum=0,largest=0;
            for(int i=0;i<S.Count*6;i+=6){
                int square=0;
                for(int j=i;j<i+6;j+=2){
                    int mm=(short)(bytes[j]|bytes[j+1]<<8);
                    square+=mm*mm;hash=Dent234Mix(hash,mm);
                }
                double length=System.Math.Sqrt(square);
                sum+=length;largest=System.Math.Max(largest,length);
            }
            int parts=record.damage.deform124Parts,loose=state.dent234Loose;
            int count=state.dent234Accepted;
            bool ok=count==hit+1&&largest>0&&parts==(bytes[^2]|bytes[^1]<<8);
            if(hit>=0){
                int drops=parts&(S.LeftMirror|S.RightMirror|S.DropL126|S.DropR126);
                ok&=(parts&(S.LeftMirror|S.RightMirror))==S.LeftMirror&&loose==drops;
            }
            if(hit==0){
                int mirrors=0;
                foreach(var piece in deform126Loose)
                    if(piece?.dent154MirrorOwner==state&&piece.life>0&&piece.rigid.gameObject.activeInHierarchy)mirrors++;
                ok&=mirrors==1;
            }
            Coop16Check(ok,label,$"key={key} hits={count} sumMm={sum:F2} maxMm={largest:F2} hash={hash:X8} parts={parts:X4} loose={loose:X4}");
            Dent234Send(stamp,Dent234Mix(Dent234Mix(Dent234Mix(hash,count),parts),loose));
            if(coop16ServerOn)return;
            var body=state.shape;
            if(!state.ready||body==null||!body.root||body.root!=Dent234Root(seat,model)||!body.root.gameObject.activeInHierarchy){
                Coop16Check(false,label+" wrong shell");return;
            }
            Dent234Send(stamp+1,Dent234Mesh(body,state.bounds,hit,label));
        }

        IEnumerator Dent234Photo(int seat,int model,int hit,bool lead){
            var root=Dent234Root(seat,model);
            if(!root){Coop16Check(false,"dent234 missing picture subject");yield break;}
            var aim=root.TransformPoint(hit==0?new Vector3(-.55f,.72f,.1f):new Vector3(0,.61f,1.7f));
            var eye=aim+root.rotation*(hit==0?new Vector3(-4.6f,1.1f,.75f):new Vector3(-1.2f,1.15f,3.65f));
            string name="dentpair234-"+(lead?"host-":"guest-")+(model==0?"gt-":"coupe-")+(hit==0?"side":"front");
            cleanFrame=true;
            HoldCamera(eye,aim,36);CutHistory();
            yield return Settle(5);
            yield return Crash8Shot(TestFolder,name,eye,aim);
            ReleaseCamera();cleanFrame=false;
        }

        IEnumerator DentPair234(bool lead){
            dent234Reports=new uint?[coop16Guests.Length,28];
            dent242Faults=dent234Uploads=0;dent234WrongCar=false;
            Application.logMessageReceived+=Dent234Log;
            bool trio=coop16ServerOn||coop16Duo>0;
            int first=trio?1:0,second=first+1,stage=1,stamp=0;
            if(!coop16ServerOn){
                Directory.CreateDirectory(TestFolder);
                page=0;trafficNone=crash8Scripted=crash8NoParked=true;cleanFrame=false;
                for(int i=0;i<2;i++)if(!Owned78(i))Grant124(i,0,0);
            }
            crash8DentWorst=0;
            Deform129Trace();
            try{
                for(int model=0;model<2;model++){
                    bool coupeNow=model==1;
                    string title="dent234 "+(coupeNow?"coupe":"gt");
                    long key=Wreck31Own(first,coupeNow);
                    if(!coop16ServerOn){
                        SelectVehicle(coupeNow);
                        Coop16OnRoad(coop16Town+(Coop16Me==first?Vector2.zero:Vector2.right*600),0);
                        if(!crash8Built)Crash8Build();else Crash8Shape();
                        Crash8Prepare(model);
                        yield return Settle(12);
                    }
                    yield return Coop16Stage(++stage,60);
                    if(!coop16Client){
                        if(model==0){
                            Wreck31Forget(Wreck31Own(first,true));
                            Wreck31Forget(Wreck31Own(second,true));
                        }
                        Wreck31Forget(key);Wreck31Forget(Wreck31Own(second,coupeNow));
                        yield return Coop16Until(()=>Wreck31Own(first)==key&&
                            (coop16Guests[second].map-(coop16ServerOn?coop16Guests[first].map:player)).sqrMagnitude>300*300,12);
                        Coop16Check(coop16Waited,title+" guest out of range");
                        // Seed only the authority. The guest must get the shape from the join packets.
                        var target=coop16ServerOn?new Wreck31Car(key,coop16Guests[first].at,Quaternion.identity):Wreck31Here();
                        var record=Wreck31Get(target);
                        Deform124Queue(record,Dent234Hit(1,Deform124Bounds(target)));
                        yield return Deform124Wait();
                        Wreck31Send(record);Deform124SendSnapshot(record);
                    }
                    yield return Coop16Until(()=>Wreck31At(key)?.deform124!=null&&!Deform124Busy,20);
                    Coop16Check(coop16Waited,title+" snapshot before approach");
                    yield return Coop16Stage(++stage,45);
                    if(Coop16Me==second)Coop16OnRoad(coop16Town,12);
                    yield return Coop16Until(()=>Dent234Ready(first,model)&&Dent234Ready(second,model)&&!Deform124Busy,25);
                    Coop16Check(coop16Waited,title+" both cars present");
                    yield return Coop16Stage(++stage,45);

                    for(int run=-1;run<2;run++){
                        int seat=run<=0?first:second,other=seat==first?second:first;
                        key=Wreck31Own(seat,coupeNow);
                        string owner=title+(run<0?" snapshot":run==0?" host":" guest");
                        for(int hit=run<0?-1:0;hit<(run<0?0:3);hit++){
                            string label=owner+(hit<0?"":hit==0?" side":hit==1?" front":" rear");
                            dent234Target=key;
                            if(hit>=0){
                                // Let the driver's latest stationary pose clear the host's impact cooldown.
                                yield return Coop16Wait(.25f);
                                yield return Coop16Stage(++stage,40);
                                if(Coop16Me==seat){
                                    var c=Wreck31Here();
                                    var patch=Dent234Hit(hit,Deform124Bounds(c));
                                    var h=patch.a;
                                    var point=c.at+c.turn*h.point;
                                    var normal=c.turn*h.inward;
                                    Coop16Check(c.key==key,label+" driver");
                                    if(coop16Client)Wreck31RequestImpact(point,h.dv,normal,Wreck31Post,patch);
                                    else Wreck31Crash(c,point,h.dv,seat,normal,Wreck31Post,patch);
                                }
                            }
                            yield return Coop16Until(()=>wreck31.TryGetValue(key,out var record)&&
                                record.deform124?.dent234Accepted>=hit+1&&!Deform124Busy&&
                                (coop16ServerOn||record.deform124.ready),20);
                            Dent234Read(seat,model,hit,stamp,label);
                            Coop16Check(!dent234WrongCar&&Dent234Stock(other,model)&&Wreck31At(Wreck31Own(first,!coupeNow))==null&&
                                Wreck31At(Wreck31Own(second,!coupeNow))==null,label+" other cars unchanged");
                            yield return Coop16Stage(++stage,60);
                            // Reliable reports precede the stage packet on each connection.
                            var expected=dent234Reports[first,stamp];
                            bool shell=Dent242Compare(dent234Reports[first,stamp+1],dent234Reports[second,stamp+1],out string numbers);
                            Coop16Check(expected.HasValue&&expected==dent234Reports[second,stamp]&&
                                (!trio||expected==dent234Reports[0,stamp])&&shell,
                                label+" same hits, nodes, parts and shell",numbers);
                            stamp+=2;
                            if(run==0&&hit<2&&!coop16ServerOn)yield return Dent234Photo(seat,model,hit,lead);
                            yield return Coop16Stage(++stage,40);
                            if(dent242Exchange!=null){File.Delete(dent242Exchange);dent242Exchange=null;}
                        }
                        dent234Target=0;
                        var before=wreck31.TryGetValue(key,out var damaged)?damaged.deform124:null;
                        if(Coop16Me==seat)Coop16Check(Wreck31Repair(),owner+" repair requested");
                        yield return Coop16Until(()=>Wreck31At(key)==null&&!Deform124Busy,12);
                        bool cleared=before!=null;
                        foreach(var piece in deform126Loose)
                            if(piece?.dent154MirrorOwner==before&&piece!=null&&piece.life>0)cleared=false;
                        Coop16Check(coop16Waited&&cleared&&Dent234Stock(seat,model)&&Dent234Stock(other,model),owner+" repair restored stock");
                        yield return Coop16Stage(++stage,45);
                    }
                }
                yield return Coop16Wait(.6f);
                Coop16Check(dent234Uploads==0&&dent242Faults==0,"dent234 upload and runtime errors",$"uploads={dent234Uploads} faults={dent242Faults}");
                Debug.Log($"AMHERST dent234 main thread peakMs={crash8DentWorst:F4} step={dent242PeakStep} stepMs={dent242PeakCost:F4}");
            }finally{
                Application.logMessageReceived-=Dent234Log;
                if(dent242Exchange!=null){File.Delete(dent242Exchange);dent242Exchange=null;}
                deform129Tracing=false;
                dent234Reports=null;
                if(!coop16ServerOn){ReleaseCamera();cleanFrame=crash8Scripted=false;}
            }
        }
    }
}
#endif
