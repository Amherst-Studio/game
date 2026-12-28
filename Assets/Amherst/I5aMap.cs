using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UiButton=UnityEngine.UIElements.Button;
using A13=Amherst.Activities;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        VisualElement i5aViewport,i5aRoute,i5aPlaces,i5aMarks,i5aCursor;
        Image i5aAtlas;
        Label i5aMapHint,i5aInstructions,i5aArea,i5aDestination,i5aNote;
        UiButton i5aRouteButton;
        Valley.MapView i5aView;
        Vector2 i5aLastPlayer,i5aDrag,i5aLastCursor;
        List<Vector2> i5aLastPreview,i5aLastMission;
        int i5aMarkCount;
        bool i5aMapMissing;

        void I5aMapOpen(){
            if(!atlas||!central){
                if(!i5aMapMissing)Debug.LogError("Missing map texture in Resources. Check PioneerValley and Central.");
                i5aMapMissing=true;
                page=0;
                return;
            }
            i5aViewport=i2Root.Q("viewport");
            i5aAtlas=i2Root.Q<Image>("atlas");
            i5aAtlas.scaleMode=ScaleMode.StretchToFill;
            Lake27MapSheet();
            i5aRoute=i2Root.Q("route");
            i5aPlaces=i2Root.Q("places");
            i5aMarks=i2Root.Q("marks");
            i5aCursor=i2Root.Q("cursor");
            i5aMapHint=i2Root.Q<Label>("map-close");
            i5aInstructions=i2Root.Q<Label>("instructions");
            i5aArea=i2Root.Q<Label>("area");
            i5aDestination=i2Root.Q<Label>("destination");
            i5aNote=i2Root.Q<Label>("note");
            i5aView=default;
            i5aRoute.generateVisualContent+=I5aDrawRoutes;
            i5aViewport.RegisterCallback<PointerDownEvent>(ev=>{
                if(ev.button==1){
                    previewPin=data.Pin(mapCenter+((Vector2)ev.localPosition-i5aView.mid)/zoom,"Custom stop");
                    Select(PinId,false);
                    CloseSearch();
                }else if(ev.button!=0||ev.target!=i5aViewport)return;
                i5aDrag=ev.localPosition;
                i5aViewport.CapturePointer(ev.pointerId);
            });
            i5aViewport.RegisterCallback<PointerMoveEvent>(ev=>{
                if(!i5aViewport.HasPointerCapture(ev.pointerId))return;
                Vector2 point=ev.localPosition;
                Pad16Pan((point-i5aDrag)/zoom);
                i5aDrag=point;
            });
            i5aViewport.RegisterCallback<PointerUpEvent>(ev=>i5aViewport.ReleasePointer(ev.pointerId));
            i5aViewport.RegisterCallback<WheelEvent>(ev=>{
                float old=zoom;
                Pad16ZoomBy(ev.delta.y);
                Pad16Pan((ev.localMousePosition-i5aView.mid)*(1/zoom-1/old));
            });
            for(int i=0;i<data.stops.Length;i++){
                int id=i;
                var icon=new UiButton(()=>Select(id,false)){text=(i+1).ToString(),focusable=false};
                i5aPlaces.Add(icon);
            }
            I5aFinderOpen();
            I2Bind("out",()=>zoom=Mathf.Max(.019f,zoom/1.45f));
            I2Bind("in",()=>zoom=Mathf.Min(1.25f,zoom*1.45f));
            I2Bind("fit",()=>Select(selection,true));
            i5aRouteButton=I2Bind("route-to",()=>{pin=previewPin;Navigate(selection);page=0;});
            I2Bind("go",()=>{pin=previewPin;Jump(selection);Save();});
            I2Bind("ride",()=>{
                if(walking){player=parked;heading=parkedHeading;walking=false;town.Stream(player,true);}
                pin=previewPin;Navigate(selection);GuidedRide();page=0;
            });
            i5aRouteButton.Focus();
            i5aLastCursor=i4Cursor;
            // Stick drives the cursor. Keep directional focus moves for the D-pad.
            i2Root.RegisterCallback<NavigationMoveEvent>(ev=>{
                if(!Pad16.UsingPad||i5aEditing!=null)return;
                var host=Pad16.Host;
                if(Actions.Vector(host.pad16Southpaw?Cmd.Look:Cmd.Move).magnitude>host.pad16Dead)
                    ev.StopPropagation();
            },TrickleDown.TrickleDown);
        }

        void I5aMapUpdate(){
            var size=i5aViewport.contentRect.size;
            if(!(size.x>0&&size.y>0))return;
            bool pad=Pad16.UsingPad&&i5aEditing==null;
            I5aShow(i5aCursor,pad);
            if(pad){
                I4MapPad(Pad16.Host,Time.unscaledDeltaTime);
                Vector2 cursor=i4Cursor;
                i5aCursor.style.left=cursor.x-7;
                i5aCursor.style.top=cursor.y-7;
                if(cursor!=i5aLastCursor){
                    i5aLastCursor=cursor;
                    var hit=i2Root.panel.Pick(i2Root.LocalToWorld(cursor));
                    var button=hit as UiButton??hit?.GetFirstAncestorOfType<UiButton>();
                    if(button!=null&&button.focusable)button.Focus();
                    else if(i5aFinder.worldBound.Contains(i2Root.LocalToWorld(cursor)))i5aFinder.Focus();
                }
            }
            I5aFinderUpdate(size.y);
            I5aText(i5aMapHint,Pad16.Text("M   CLOSE"));
            I5aText(i5aInstructions,Pad16.Text("Drag to pan    /    Scroll to zoom    /    Right-click to pin"));
            var stop=selection==PinId?previewPin:data.stops[selection];
            I5aText(i5aArea,stop.area.ToUpperInvariant()+"    /    "+DistanceText(tripLength));
            I5aText(i5aDestination,stop.name);
            i5aDestination.style.fontSize=stop.name.Length>31?21:29;
            I5aText(i5aNote,Pad16.Text(stop.note));

            bool moved=i5aView.center!=mapCenter||i5aView.zoom!=zoom||i5aView.mid!=size*.5f;
            if(moved){
                i5aView=new Valley.MapView(size*.5f,mapCenter,zoom,size.x,size.y,false);
                var min=mapCenter-i5aView.mid/zoom;
                var max=mapCenter+i5aView.mid/zoom;
                bool detail=min.x>=-4608&&min.y>=-5184&&max.x<=5632&&max.y<=5056;
                var origin=detail?new Vector2(-4608,-5184):new Vector2(-10800,-9300);
                var extent=detail?new Vector2(10240,10240):new Vector2(32768,23440);
                i5aAtlas.image=detail?central:atlas;
                var corner=i5aView.Project(origin);
                i5aAtlas.style.left=corner.x;
                i5aAtlas.style.top=corner.y;
                i5aAtlas.style.width=extent.x*zoom;
                i5aAtlas.style.height=extent.y*zoom;
                Lake27MapPlace();
            }
            var mission=valleyOn&&On(Valley.Sys.Missions)&&missions13!=null?missions13Route:null;
            if(moved||preview!=i5aLastPreview||mission!=i5aLastMission||player!=i5aLastPlayer){
                i5aLastPlayer=player;
                i5aLastPreview=preview;
                i5aLastMission=mission;
                i5aRoute.MarkDirtyRepaint();
            }
            for(int i=0;i<data.stops.Length;i++){
                var icon=i5aPlaces[i];
                var p=i5aView.Project(data.stops[i].position);
                I5aShow(icon,i5aView.Inside(p));
                float r=selection==i?18:13;
                icon.style.left=p.x-r;
                icon.style.top=p.y-r;
                icon.style.width=icon.style.height=r*2;
                icon.style.backgroundColor=selection==i?Gold:(visited&(1<<i))!=0?Mint:Milk;
            }
            I5aMapMarks();
        }

        void I5aDrawRoutes(MeshGenerationContext context){
            var painter=context.painter2D;
            void Path(List<Vector2> points,float width,Color color){
                if(points==null||points.Count==0)return;
                painter.strokeColor=color;
                painter.lineWidth=width;
                painter.BeginPath();
                painter.MoveTo(i5aView.Project(i5aLastPlayer));
                foreach(var point in points)painter.LineTo(i5aView.Project(point));
                painter.Stroke();
            }
            Path(i5aLastPreview,3,Gold);
            Path(i5aLastMission,4,Mint);
        }

        // Reuse icon layers as goals enter and leave the visible rectangle.
        void I5aMark(Vector2 p,float radius,Color color,Texture2D texture=null,string caption=null){
            if(i5aMarkCount==i5aMarks.childCount){
                var icon=new Image{pickingMode=PickingMode.Ignore};
                icon.AddToClassList("mark");
                icon.Add(new Label("!"){pickingMode=PickingMode.Ignore});
                icon.Add(new Label{pickingMode=PickingMode.Ignore});
                icon[1].AddToClassList("marker-title");
                i5aMarks.Add(icon);
            }
            var image=(Image)i5aMarks[i5aMarkCount++];
            I5aShow(image,true);
            image.image=texture?texture:dot;
            image.tintColor=color;
            image.style.left=p.x-radius;
            image.style.top=p.y-radius;
            image.style.width=image.style.height=radius*2;
            I5aShow(image[0],caption!=null);
            I5aShow(image[1],caption!=null);
            if(caption!=null)I5aText((Label)image[1],caption);
        }
        void I5aDot(Vector2 p,float r,Color color,string caption=null){
            I5aMark(p,r+2,Ink);
            I5aMark(p,r,color,null,caption);
        }
        float Facing31=>walking&&!onFootView?bodyAngle:heading;      // the arrow of both maps
        void I5aMapMarks(){
            i5aMarkCount=0;
            var view=i5aView;
            if(Switch30Lives!=null)for(int i=0;i<CandidoRoster;i++){
                if(i==traveler)continue;
                var dot=view.Project(Switch30Lives[i].map);
                if(view.Inside(dot,-8))I5aDot(dot,7,new Color(.32f,.85f,.78f),Switch30Name(i));
            }
            if(selection==PinId)I5aDot(view.Project(previewPin.position),7,Gold);
            var mark=view.Project(player);
            if(view.Inside(mark,12)){
                var arrow=arrows[Mathf.RoundToInt(Mathf.Repeat(Facing31*Mathf.Rad2Deg,360)/5)%arrows.Length];
                I5aMark(mark,14,Ink,arrow);
                I5aMark(mark,10,Mint,arrow);
            }
            if(Upgrades20.On){
                var tuning=view.Project(Shops15Places.Tuning);
                if(view.Inside(tuning,8))I5aDot(tuning,5,Gold,Tuning20Name);
            }
            if(valleyOn){
                if(On(Valley.Sys.Play)&&street13On&&!aboard14&&street13Stars!=0){
                    if(street13Searching)for(int i=0;i<64;i++){
                        var p=view.Project(street13LastSeen+WorldData.Direction(i*Mathf.PI/32)*Street13Sight);
                        if(view.Inside(p))I5aMark(p,3,new Color(.95f,.35f,.3f,.9f));
                    }
                    bool red=Mathf.Repeat(Time.unscaledTime*2.5f,1)<.5f;
                    foreach(var c in street13Cops){
                        if(c==null||!c.on)continue;
                        var p=view.Project(c.map);
                        if(view.Inside(p))I5aDot(p,6,red?new Color(1,.2f,.15f):new Color(.25f,.45f,1));
                    }
                }
                if(On(Valley.Sys.Play))Heat21Map(in view);
                if(On(Valley.Sys.Errands)&&live14){
                    if(meetAt14!=null){
                        var p=view.Project(meet14);
                        if(view.Inside(p,8)){I5aMark(p,10,Milk);I5aMark(p,7.5f,Red14);}
                    }
                    if(rideCar14!=null&&ride14.Wanted&&!aboard14){
                        var p=view.Project(rideCar14.lane);
                        if(view.Inside(p,12)){
                            I5aMark(p,12.5f,Milk);
                            I5aMark(p,11,friend14.paint.grayscale>.6f?friend14.tint:friend14.paint);
                            I5aMark(p,11*.72f,Color.white,Icons14.Car);
                        }
                    }
                }
                if(On(Valley.Sys.Missions)&&missions13!=null)I5aGoals();
                Events16Host.Events16Marks(events16MapSpots);
                Events16MapDrawn=0;
                foreach(var spot in events16MapSpots){
                    var p=view.Project(spot);
                    if(!view.Inside(p,-6))continue;
                    I5aDot(p,7,Gold);
                    Events16MapDrawn++;
                }
            }
            for(int i=0,n=Icons21;i<n;i++){                  // rally stages (Rally21Event.cs)
                var p=view.Project(Icon21(i));
                if(view.Inside(p,-6))I5aDot(p,7,Rally21Event.Orange,event21.IconName(i));
            }
            Map23(in view);            // the circuit (Live23.cs)
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                if(!Coop16Player(i,out var position,out var color))continue;
                var p=view.Project(position);
                if(view.Inside(p))I5aDot(p,6,color);
            }
            for(int i=i5aMarkCount;i<i5aMarks.childCount;i++)I5aShow(i5aMarks[i],false);
        }
        void I5aGoals(){
            if(missions13.State==A13.State.Idle){
                if(CandidoMapVisible){
                    var cvs=i5aView.Project(CandidoSpot);
                    if(i5aView.Inside(cvs,-8))I5aDot(cvs,9,Gold,"?  A man yelling at the CVS");
                }
                for(int i=0;i<missions13HasStart.Length;i++){
                    if(!missions13HasStart[i]||!Missions13Waiting(i))continue;
                    var p=i5aView.Project(missions13Starts[i]);
                    if(!i5aView.Inside(p,-8))continue;
                    var activity=missions13Book.Activities[i];
                    I5aDot(p,9,Gold,activity.Texts[activity.Title]);
                }
                return;
            }
            for(int i=0;i<missions13.MarkerCount;i++){
                var m=missions13.Markers[i];
                var p=i5aView.Project(new Vector2(m.X,m.Y));
                if(i5aView.Inside(p,-6))I5aDot(p,7,m.Kind==A13.Mark.Person||m.Kind==A13.Mark.Vehicle?Mint:m.Kind==A13.Mark.Next?Muted:Gold);
            }
        }
    }
}
