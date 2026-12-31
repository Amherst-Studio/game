using System;
using System.Collections.Generic;
using System.IO;
using Amherst;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace AmherstEditor
{
    // Separate batch Editor, -executeMethod AmherstEditor.StreetEvidenceCheck.Run
    [InitializeOnLoad]
    public static class StreetEvidenceCheck
    {
        const string Key="Amherst.StreetEvidenceCheck";
        static double deadline;
        static int frames;
        static bool downtown;
        static StreetEvidenceCheck(){
            if(SessionState.GetBool(Key,false))Watch();
        }
        static void Watch(){
            deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update-=Tick;
            EditorApplication.update+=Tick;
        }
        static void Require(bool ok,string message){
            if(!ok)throw new InvalidDataException(message);
        }
        public static void CheckData(){
            var read=Resources.Load<TextAsset>("RoadRules").text;
            var rules=JObject.Parse(read);
            var controls=new Streets(Path.Combine(Application.streamingAssetsPath,"Amherst"),read);
            var index=JObject.Parse(Resources.Load<TextAsset>("streetSignsIndex").text);
            var atlas=Resources.Load<Texture2D>("streetSigns");
            var extra=Resources.Load<Texture2D>("StreetExtra");
            Require(atlas&&extra&&extra.width==64*extra.height,"Sign textures missing or wrong aspect ratio");
            var slots=new HashSet<int>();
            foreach(var entry in index.Properties()){
                var slot=(int)entry.Value;
                Require(slot>=0&&slot<1040&&slots.Add(slot),"Bad street sign slot "+entry.Name);
            }
            int signs=0,bars=0;
            foreach(JArray row in rules["signs"]){
                for(int i=6;i<8;i++)Require(index[(string)row[i]]!=null,"Missing label "+row[i]);
                signs++;
            }
            foreach(JArray row in rules["bars"]){
                var p=Streets.ReadPair(row,0);
                var district=controls.Get(WorldData.Cell(p));
                Require(district!=null&&district.bars.Exists(a=>a.point==p&&a.kind==(int)row[5]&&a.source==(long)row[9]),"Lost control "+bars);
                bars++;
            }
            var data=JObject.Parse(Resources.Load<TextAsset>("StreetFixtures").text);
            var ids=new HashSet<long>();
            var positions=new HashSet<Vector2>();
            int benches=0,hydrants=0;
            foreach(var item in data["items"]){
                long id=(long)item["id"];
                var p=new Vector2((float)item["x"],(float)item["z"]);
                Require(id>0&&ids.Add(id)&&positions.Add(p)&&float.IsFinite(p.x)&&float.IsFinite(p.y),"Invalid or duplicate fixture "+id);
                if((string)item["kind"]=="bench")benches++;
                else if((string)item["kind"]=="hydrant")hydrants++;
                else throw new InvalidDataException("Unexpected fixture "+id);
            }
            Require(benches>0&&hydrants>0&&signs>0&&bars>0,"Missing street records");
            Debug.Log($"AMHERST STREET data PASS signs={signs} slots={slots.Count} controls={bars} benches={benches} hydrants={hydrants}");
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use a batch Editor");
            CheckData();
            SessionState.SetBool(Key,true);
            Watch();
            ClubHatchDrive.Start(ClubHatchBuild.Current());
        }
        static void Tick(){
            try{
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Street streaming timeout");
                if(!EditorApplication.isPlaying)return;
                var game=Homecoming.ClubHatchSession;
                if(!game||!game.ClubHatchReady||game.ClubHatchBusy)return;
                if(++frames%60!=0)return;
                int count=game.CheckStreetEvidence(out int cells,out int benches,out int hydrants);
                if(cells<3||(downtown?benches:hydrants)==0){
                    if(frames%600==0)Debug.Log($"AMHERST STREET waiting cells={cells} fixtures={count}");
                    return;
                }
                if(!downtown){
                    Debug.Log($"AMHERST STREET start PASS cells={cells} matched={count} benches={benches} hydrants={hydrants}");
                    downtown=true;
                    game.VisitStreetEvidenceDowntown();
                    return;
                }
                Debug.Log($"AMHERST STREET play PASS downtown cells={cells} matched={count} benches={benches} hydrants={hydrants}");
                Finish(0);
            }catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void Finish(int code){
            SessionState.EraseBool(Key);
            EditorApplication.update-=Tick;
            EditorApplication.Exit(code);
        }
    }
}
