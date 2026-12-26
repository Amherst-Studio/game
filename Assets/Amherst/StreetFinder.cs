using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        bool typing;
        string query="";
        Stop pin,previewPin;
        const int PinId=16;
        const string HallName="Amherst Town Hall";
        const string CrossName="Eastman crossing";
        const string MarketName="Cushman Market & Café";
        const string JeffreyName="Jeffrey Lane loop";
        const string GarageName="Campus Center Garage";
        const string HadleyDeck="North Hadley bridge",RockyDeck="Rocky Hill bridge",UnderDeck="Route 116 underpass";
        const string RotaryName="Triangle roundabout";
        const string KendrickName="Kendrick Place";
        const string VillageStop="Village Park";
        const string CourtStop="Courtyard at 497";
        const string GroveStop="Grove at 497";
        const string EastCourtStop="East Court at 497";
        const string Waterfall="Puffer’s Pond waterfall";
        struct StreetResult {
            public string name;
            public int rank;
            public Vector2 point,approach;
            public float meters;
        }
        readonly List<StreetResult> results=new List<StreetResult>();
        Stop Destination(int id)=>id==PinId?pin:data.stops[id];
        static string CompactName(string s)=>s.Replace(" Street"," St").Replace(" Avenue"," Ave")
            .Replace(" Road"," Rd").Replace(" Drive"," Dr").Replace(" Lane"," Ln");
        static int Rank(string name,string term){
            if(string.IsNullOrEmpty(name))return -1;
            if(string.Equals(name,term,StringComparison.OrdinalIgnoreCase))return 0;
            int i=name.IndexOf(term,StringComparison.OrdinalIgnoreCase);
            if(i<0)i=CompactName(name).IndexOf(term,StringComparison.OrdinalIgnoreCase);
            return i<0?-1:i+1;
        }
        // Same-name streets can be many miles apart. Pick the closest matching
        // block per spelling. Junction queries require a shared map vertex,
        // so two roads on different bridge levels do not imply a turn.
        void SearchStreets(){
            results.Clear();
            int split=query.IndexOfAny(new[]{'&','@'});
            if(query.Trim().StartsWith("Cushman Market",StringComparison.OrdinalIgnoreCase))split=-1;
            string first=(split<0?query:query.Substring(0,split)).Trim();
            if(first.Length==0)return;
            var best=new Dictionary<string,StreetResult>(StringComparer.OrdinalIgnoreCase);
            if(split<0){
                string term=first.Replace("'","").Replace("’","");
                FindFronts(term,best);
                void Span(string name,Vector2 site,Vector2 direction){
                    if(term.Length<3||name.IndexOf(term,StringComparison.OrdinalIgnoreCase)<0)return;
                    best[name]=new StreetResult{name=name,point=site,rank=0,
                        meters=Vector2.Distance(player,site),approach=direction*10};
                }
                foreach(var site in CollegeRow)Span(site.name,site.road,site.dir);
                foreach(var lot in ParkingStops)Span(lot.name,lot.at,lot.axis);
                Span(VillageStop,new Vector2(-58.8f,-505f),new Vector2(.15f,-1f));
                Span(CourtStop,new Vector2(136.8f,-507f),Vector2.left);
                Span(GroveStop,new Vector2(160.45f,-399.7f),new Vector2(.192f,-.981f));
                Span(EastCourtStop,new Vector2(160.44f,-478.28f),Vector2.left);
                Span(JeffreyName,new Vector2(-826.9f,3317.7f),Vector2.left);
                Span(GarageName,new Vector2(-1231.2f,-159.65f),new Vector2(.98f,-.2f));
                Span(HadleyDeck,new Vector2(-2024,639.6f),Vector2.left);
                Span(RockyDeck,new Vector2(-2338,1831.1f),Vector2.right);
                Span(UnderDeck,new Vector2(-2130.6f,554.8f),Vector2.up);
                if(term.Length>=3&&(RotaryName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                    "Rotary".Equals(term,StringComparison.OrdinalIgnoreCase))){
                    var spot=new Vector2(-352.43f,904);
                    best[RotaryName]=new StreetResult{name=RotaryName,point=spot,rank=0,
                        meters=Vector2.Distance(player,spot),approach=Vector2.up*10};
                }
                if(term.Length>=3&&(KendrickName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                    "57 East Pleasant Street".StartsWith(term,StringComparison.OrdinalIgnoreCase))){
                    var spot=new Vector2(-360.1f,980);
                    best[KendrickName]=new StreetResult{name=KendrickName,point=spot,rank=0,
                        meters=Vector2.Distance(player,spot),approach=Vector2.up*10};
                }
                if(term.Length>=3&&(MarketName.Replace("é","e").IndexOf(term.Replace("é","e"),StringComparison.OrdinalIgnoreCase)>=0
                    ||"491 Pine Street".IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)){
                    var spot=new Vector2(564.5f,-2556.12f);
                    best[MarketName]=new StreetResult{name=MarketName,point=spot,meters=Vector2.Distance(player,spot),
                        rank=0,approach=Vector2.right*10};
                }
                if(term.Length>=3&&(CrossName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                    "Eastman crosswalk".Equals(term,StringComparison.OrdinalIgnoreCase))){
                    var spot=new Vector2(-52.62f,-919.55f);
                    best[CrossName]=new StreetResult{name=CrossName,point=spot,meters=Vector2.Distance(player,spot),
                        rank=term.Length<8?2:0,approach=Vector2.down*10};
                }
                if(term.Length>=3&&("Puffers Pond waterfall Mill Street bridge".IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0
                    ||"Falls".Equals(term,StringComparison.OrdinalIgnoreCase))){
                    var spot=new Vector2(-390.35f,-2849.8f);
                    best[Waterfall]=new StreetResult{name=Waterfall,point=spot,rank=0,meters=Vector2.Distance(player,spot),approach=Vector2.down*10};
                }
                if(term.Length>=3&&(HallName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0
                    ||"North Common".IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0
                    ||"Clock Tower".IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)){
                    var spot=new Vector2(-329.29f,1608.839f);
                    best[HallName]=new StreetResult{name=HallName,point=spot,rank=0,
                        meters=Vector2.Distance(player,spot),approach=Vector2.up*10};
                }
                foreach(var r in data.roads){
                    int rank=Rank(r.name,first);
                    if(rank<0||r.points.Length<2)continue;
                    int mid=r.points.Length/2;
                    var where=(r.points[mid]+r.points[mid-1])*.5f;
                    float distance=Vector2.Distance(player,where);
                    if(best.TryGetValue(r.name,out var prev)&&prev.meters<=distance)continue;
                    best[r.name]=new StreetResult{name=r.name,point=where,meters=distance,rank=rank};
                }
            }else{
                string second=query.Substring(split+1).Trim();
                var nodes=new Dictionary<Vector2,List<(Road road,int i,int rank)>>();
                foreach(var r in data.roads){
                    int rank=Rank(r.name,first);
                    if(rank<0)continue;
                    for(int i=0;i<r.points.Length;i++){
                        var p=r.points[i];
                        if(!nodes.TryGetValue(p,out var list))nodes[p]=list=new List<(Road,int,int)>();
                        list.Add((r,i,rank));
                    }
                }
                foreach(var cross in data.roads){
                    int match=Rank(cross.name,second);
                    if(match<0)continue;
                    foreach(var center in cross.points){
                        if(!nodes.TryGetValue(center,out var legs))continue;
                        foreach(var leg in legs){
                            if(leg.road.name==cross.name)continue;
                            string label=CompactName(leg.road.name)+" & "+CompactName(cross.name);
                            // Stop outside the junction. Walk back up to 30 m
                            // on the first street, obeying its direction.
                            for(int step=-1;step<=1;step+=2){
                                if(data.controls.direction[leg.road.id]==step)continue;
                                var poly=leg.road.points;
                                var point=center;float left=30;
                                for(int i=leg.i+step;i>=0&&i<poly.Length&&left>0;i+=step){
                                    var start=point;
                                    point=Vector2.MoveTowards(start,poly[i],left);
                                    left-=Vector2.Distance(start,point);
                                    if(Vector2.Distance(poly[i],point)>.001f)break;
                                }
                                if(left>19)continue;
                                float distance=Vector2.Distance(player,point);
                                if(best.TryGetValue(label,out var prev)&&prev.meters<=distance)continue;
                                best[label]=new StreetResult{name=label,point=point,approach=center-point,
                                    meters=distance,rank=leg.rank+match};
                            }
                        }
                    }
                }
            }
            results.AddRange(best.Values);
            results.Sort((a,b)=>a.rank==b.rank?a.meters.CompareTo(b.meters):a.rank.CompareTo(b.rank));
        }
        void Listen(char c){
            if(!typing||page!=1)return;
            if(c=='\b'&&query.Length>0)query=query.Substring(0,query.Length-1);
            else if(!char.IsControl(c)&&query.Length<64)query+=c;
            else return;
            SearchStreets();
        }
        void CloseSearch(){query="";typing=false;results.Clear();}
        void FindStreet(StreetResult r){
            previewPin=data.Pin(r.point,r.name);
            if(r.approach.sqrMagnitude>1f){
                var dir=Direction(previewPin.heading);
                if(Vector2.Dot(dir,r.approach)<0)dir=-dir;
                previewPin.heading=Heading(dir);
                previewPin.approach=true;
                previewPin.area="Intersection";
                previewPin.note="Arrive on the first street, facing the intersection. Reverse the street names to approach from the other road.";
                var front=FrontByName(r.name);
                if(front!=null){previewPin.laneStop=true;previewPin.area=front.street;previewPin.note=front.note;}
                if(r.name==HallName){
                    previewPin.area="Boltwood Avenue";
                    previewPin.note="Town Hall is on your left. Walk up the stone steps or head right across the plaza to North Common.";
                }
                if(r.name==CrossName){
                    previewPin.laneStop=true;previewPin.area="East Pleasant Street";
                    previewPin.note="Press F to get out. Walk up the right sidewalk to the yellow button and press X. Look across the road for WALK.";
                }
                if(r.name==MarketName){
                    previewPin.area="491 Pine Street";previewPin.laneStop=true;
                    previewPin.note="Look for the blue shop beside the tracks. The café terrace faces the railroad.";
                }
                if(r.name==GarageName){
                    previewPin.area="Campus Center Way";previewPin.laneStop=true;
                    previewPin.note="Continue east on Campus Center Way. Look right just past the crosswalk for the concrete screens and blue parking sign.";
                }
                if(r.name==HadleyDeck||r.name==RockyDeck||r.name==UnderDeck){
                    previewPin.area=r.name==UnderDeck?"Route 116":r.name==HadleyDeck?"North Hadley Road":"Rocky Hill Road";
                    previewPin.laneStop=true;
                    previewPin.note=r.name==UnderDeck?"Follow Route 116 south beneath North Hadley Road.":"Continue straight over Route 116. Look over the rails to see the bypass below.";
                }
                if(r.name==RotaryName||r.name==KendrickName){
                    previewPin.area="East Pleasant Street";previewPin.laneStop=true;
                    previewPin.note=r.name==RotaryName?"Yield at the circle. Follow the park edge for downtown or continue around for Triangle Street.":"Look left for the silver corner above the glass storefronts. Kendrick Park is across the street.";
                }
                if(QuadStop(r.name) is QuadPlace campus){
                    previewPin.area="Amherst College";previewPin.laneStop=true;
                    previewPin.note=campus.note;
                }
                var parking=ParkingStop(r.name);
                if(parking!=null){
                    previewPin.area=parking.area;previewPin.laneStop=true;
                    previewPin.note=parking.note;
                }
                if(r.name==GroveStop){
                    previewPin.area="497 East Pleasant Street";previewPin.laneStop=true;
                    previewPin.note="Step out with F. Cross the lot to the path along the homes. The three entrances are on the east side, the wooden decks around back.";
                }
                if(r.name==EastCourtStop){
                    previewPin.area="497 East Pleasant Street";previewPin.laneStop=true;
                    previewPin.note="Press F to step out. Follow the path south with the houses on your right. Take the middle walk to the red door.";
                }
                if(r.name==CourtStop){
                    previewPin.area="497 East Pleasant Street";previewPin.laneStop=true;
                    previewPin.note="Press F to step out. Cross toward the path just beyond the parked cars. Follow the fork past the three doors to the rear decks.";
                }
                if(r.name==VillageStop){
                    previewPin.area="East Pleasant Street";previewPin.laneStop=true;
                    previewPin.note="Look right for the entrance at 497. Walk past the bus stop or follow the path east through the trees.";
                }
                if(r.name==JeffreyName){
                    previewPin.area="Jeffrey Lane";previewPin.laneStop=true;
                    previewPin.note="Follow the road west. Take a slow lap around the grassy island and head back down the street.";
                }
                if(r.name==Waterfall){
                    previewPin.area="Mill Street bridge";
                    previewPin.note="The falls are on your right as you head north. Walk to the east railing for a view across the river.";
                }
            }
            Select(PinId,true);CloseSearch();
        }
        void SearchBox(){
            var box=new Rect(23,72,338,37);
            Fill(box.x,box.y,box.width,box.height,typing?Milk:Glass);
            string tail=query.Length>32?"…"+query.Substring(query.Length-31):query;
            Text(typing?tail+"|":"Find a place, street or intersection",34,box.y,315,box.height,
                typing&&tail.Length<26?17:15,typing?Ink:Muted);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none)||Pad16.Field("Find a place",box))typing=true;
            if(!typing)return;
            if(Button("×",new Rect(320,72,41,37)))CloseSearch();
            if(!typing||query.Length==0)return;
            Fill(19,112,346,H-150,Ink);
            if(results.Count==0)Text("No match. Try two streets joined by &",35,135,310,37,16,Milk);
            for(int i=0;i<Mathf.Min((int)((H-151)/46),results.Count);i++){
                var r=results[i];
                var line=new Rect(23,116+i*46,338,44);
                if(line.Contains(Event.current.mousePosition))Fill(line.x,line.y,line.width,line.height,Gold);
                bool over=line.Contains(Event.current.mousePosition);
                Text(r.name,35,line.y,316,25,r.name.Length>33?15:17,over?Ink:Milk,bold);
                Text((QuadStop(r.name)!=null?"Amherst College":ParkingStop(r.name)?.area??(r.name==JeffreyName?"Jeffrey Lane":r.name==CrossName?"East Pleasant St":r.name==HallName?"North Common":r.name==MarketName?"491 Pine Street":r.name==RotaryName||r.name==KendrickName?"East Pleasant St":r.name==Waterfall?"Mill Street bridge":FrontByName(r.name)?.street??(r.approach.sqrMagnitude>1?"Intersection":"Street")))+"    ·    "+DistanceText(r.meters)+" away",
                    35,line.y+22,310,20,14,over?Ink:Mint);
                if(GUI.Button(line,GUIContent.none,GUIStyle.none)||Pad16.Press(r.name,line)){FindStreet(r);break;}
            }
        }
    }
}
