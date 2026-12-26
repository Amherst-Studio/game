using System;
using System.IO;
using Amherst.Activities;
using UnityEngine;

namespace Amherst
{
    // Station book, daily order, and the clock that finds the song under a given second.
    static class Radio15Talk
    {
        public const float Radio15HostSeconds=4f;
        public const uint Radio15Seed=0x51A71E15u;

        public sealed class Radio15Track
        {
            public string File="",Title="",By="",Caption="",Path="";
            public float Seconds=180f;
            public bool Have,Failed;
        }

        public sealed class Radio15Station
        {
            public string Id="",Name="",Tag="";
            public Color Dial=new Color(.68f,.765f,.77f);
            public Radio15Track[] Tracks=Array.Empty<Radio15Track>();
            public string[] Host=Array.Empty<string>();
            public int[] Live=Array.Empty<int>();
            public int[] Order=Array.Empty<int>();
            public int LiveCount;
            public double Clock;
            public bool OnDial;
        }

        public static bool Radio15Read(string text,out Radio15Station[] stations,out string fault){
            stations=Array.Empty<Radio15Station>();fault="";
            try{
                if(string.IsNullOrEmpty(text)){fault="empty";return false;}
                var root=Json.Read(text,"music.json");
                if(root==null||root.Map==null){fault="not an object";return false;}
                var list=root["stations"];
                if(list==null||list.List==null){fault="no stations";return false;}
                int n=list.List.Count;
                var made=new Radio15Station[n];
                for(int i=0;i<n;i++){
                    var j=list.List[i];
                    if(j==null||j.Map==null){fault="station "+i;return false;}
                    var st=new Radio15Station();
                    st.Id=Radio15Text(j,"id");
                    st.Name=Radio15Text(j,"name");
                    if(st.Name.Length==0)st.Name=st.Id;
                    st.Tag=Radio15Text(j,"tag");
                    var dial=j["dial"];
                    if(dial!=null&&dial.List!=null&&dial.List.Count>=3
                        &&dial.List[0].IsNumber&&dial.List[1].IsNumber&&dial.List[2].IsNumber)
                        st.Dial=new Color((float)dial.List[0].Number,(float)dial.List[1].Number,(float)dial.List[2].Number);
                    var tracks=j["tracks"];
                    int tn=tracks!=null&&tracks.List!=null?tracks.List.Count:0;
                    st.Tracks=tn==0?Array.Empty<Radio15Track>():new Radio15Track[tn];
                    for(int t=0;t<tn;t++){
                        var tj=tracks.List[t];
                        var tr=new Radio15Track();
                        if(tj!=null&&tj.Map!=null){
                            tr.File=Radio15Text(tj,"file");
                            tr.Title=Radio15Text(tj,"title");
                            tr.By=Radio15Text(tj,"by");
                            var sec=tj["seconds"];
                            if(sec!=null&&sec.IsNumber&&sec.Number>0.05)tr.Seconds=(float)sec.Number;
                            tr.Caption=tr.By.Length==0?tr.Title:tr.Title+" by "+tr.By;
                        }
                        st.Tracks[t]=tr;
                    }
                    var host=j["host"];
                    int hn=host!=null&&host.List!=null?host.List.Count:0;
                    st.Host=hn==0?Array.Empty<string>():new string[hn];
                    for(int h=0;h<hn;h++){
                        var hj=host.List[h];
                        st.Host[h]=hj!=null&&hj.Text!=null?hj.Text:"";
                    }
                    made[i]=st;
                }
                stations=made;return true;
            }catch(Exception e){
                fault=e.GetType().Name;
                stations=Array.Empty<Radio15Station>();
                return false;
            }
        }

        public static void Radio15FindFiles(Radio15Station[] stations,string folder){
            if(stations==null)return;
            for(int i=0;i<stations.Length;i++){
                var st=stations[i];
                int n=0;
                for(int t=0;t<st.Tracks.Length;t++){
                    var tr=st.Tracks[t];
                    tr.Have=false;tr.Path="";
                    if(string.IsNullOrEmpty(tr.File)||!Radio15AudioName(tr.File))continue;
                    string path=Path.Combine(folder,tr.File);
                    tr.Path=path;
                    try{tr.Have=File.Exists(path);}catch{tr.Have=false;}
                    if(tr.Have)n++;
                }
                st.Live=n==0?Array.Empty<int>():new int[n];
                st.Order=n==0?Array.Empty<int>():new int[n];
                int w=0;
                for(int t=0;t<st.Tracks.Length;t++)if(st.Tracks[t].Have)st.Live[w++]=t;
                st.LiveCount=n;
                st.OnDial=n>0;
            }
        }

        public static int Radio15Dial(Radio15Station[] stations,int[] live){
            int n=0;
            if(stations==null||live==null)return 0;
            for(int i=0;i<stations.Length&&n<live.Length;i++)
                if(stations[i]!=null&&stations[i].OnDial)live[n++]=i;
            return n;
        }

        public static void Radio15Shuffle(Radio15Station st,int day){
            if(st==null||st.LiveCount<=0)return;
            int n=st.LiveCount;
            for(int i=0;i<n;i++)st.Order[i]=st.Live[i];
            uint s=Valley.Hash(Radio15Seed^unchecked((uint)day)*0x9E3779B9u^Valley.Hash(Radio15IdHash(st.Id)));
            for(int i=n-1;i>0;i--){
                s=Valley.Hash(s+(uint)i+1u);
                int j=(int)(s%(uint)(i+1));
                int tmp=st.Order[i];st.Order[i]=st.Order[j];st.Order[j]=tmp;
            }
            if(n>1&&st.Order[0]==st.Order[n-1]){
                int tmp=st.Order[0];st.Order[0]=st.Order[1];st.Order[1]=tmp;
            }
        }

        public static double Radio15Cycle(Radio15Station st){
            if(st==null||st.LiveCount<=0)return 0;
            double t=0;
            for(int i=0;i<st.LiveCount;i++)t+=Radio15Len(st.Tracks[st.Order[i]]);
            return t;
        }

        public static void Radio15Locate(Radio15Station st,double time,out int slot,out int track,out float local){
            slot=0;track=-1;local=0;
            if(st==null||st.LiveCount<=0)return;
            double cycle=Radio15Cycle(st);
            if(cycle<=0)return;
            if(time<0)time=0;
            time-=cycle*Math.Floor(time/cycle);
            for(int i=0;i<st.LiveCount;i++){
                int tr=st.Order[i];
                float len=Radio15Len(st.Tracks[tr]);
                if(time<len||i==st.LiveCount-1){
                    slot=i;track=tr;local=(float)Math.Max(0,Math.Min(time,len));
                    return;
                }
                time-=len;
            }
        }

        public static void Radio15LocateLens(float[] seconds,int n,double time,out int song,out float local){
            song=0;local=0;
            if(seconds==null||n<=0)return;
            double cycle=0;
            for(int i=0;i<n;i++)cycle+=Radio15Span(seconds[i]);
            if(cycle<=0)return;
            if(time<0)time=0;
            time-=cycle*Math.Floor(time/cycle);
            for(int i=0;i<n;i++){
                float len=Radio15Span(seconds[i]);
                if(time<len||i==n-1){song=i;local=(float)Math.Max(0,Math.Min(time,len));return;}
                time-=len;
            }
        }

        public static bool Radio15NoRepeat(int[] order,int n,int songs){
            if(order==null||n<=0||songs<=0)return n<=1;
            int prev=-1;
            for(int i=0;i<songs;i++){
                int s=order[i%n];
                if(n>1&&s==prev)return false;
                prev=s;
            }
            return true;
        }

        public static string Radio15HostLine(Radio15Station st,int slot){
            if(st==null||st.Host==null||st.Host.Length==0)return "";
            int i=slot<0?0:slot%st.Host.Length;
            return st.Host[i]??"";
        }

        public static int Radio15Day(){
            if(Valley.Testing)return 1;
            var now=DateTime.Now;
            return now.Year*1000+now.DayOfYear;
        }

        public static bool Radio15AudioName(string file){
            if(string.IsNullOrEmpty(file))return false;
            return file.EndsWith(".ogg",StringComparison.OrdinalIgnoreCase)
                ||file.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase);
        }

        static float Radio15Len(Radio15Track tr)=>Radio15Span(tr==null?0:tr.Seconds);
        static float Radio15Span(float s)=>s>0.05f?s:0.05f;
        static string Radio15Text(Json j,string key){
            var v=j[key];
            return v!=null&&v.Text!=null?v.Text:"";
        }
        static uint Radio15IdHash(string id){
            uint h=2166136261u;
            if(id==null)return h;
            for(int i=0;i<id.Length;i++){h^=id[i];h*=16777619u;}
            return h;
        }
    }
}
