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
        Vector2 i5aLastPlayer,i5aDrag;
        List<Vector2> i5aLastPreview,i5aLastMission;
        int i5aMarkCount;
        bool i5aMapMissing;
        string i5aAreaName;
        float i5aAreaDistance;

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
            i5aAreaName=null;
            i5aDestination=i2Root.Q<Label>("destination");
            i5aNote=i2Root.Q<Label>("note");
            i5aView=default;
            i5aRoute.generateVisualContent+=I5aDrawRoutes;
            i5aViewport.RegisterCallback<PointerDownEvent>(ev=>{
                int row=Hit31(ev.localPosition);
                if(row>=0&&ev.button==0){
                    Route31(marks31[row]);CloseSearch();ev.StopPropagation();page=0;return;
                }
                if(ev.button==1){
                    Radar15.PinMap31(this,mapCenter+((Vector2)ev.localPosition-i5aView.mid)/zoom);
                    previewPin=data.Pin(mapCenter+((Vector2)ev.localPosition-i5aView.mid)/zoom,"Custom stop");
                    Select(PinId,false);MenuCue76("waypoint");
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
                var icon=new UiButton(()=>{Select(id,false);MenuCue76("move");}){text=(i+1).ToString(),focusable=false};
                i5aPlaces.Add(icon);
            }
            I5aFinderOpen();
            I2Bind("out",()=>zoom=Mathf.Max(.019f,zoom/1.45f));
            I2Bind("in",()=>zoom=Mathf.Min(1.25f,zoom*1.45f));
            I2Bind("fit",()=>Select(selection,true));
            i5aRouteButton=I2Bind("route-to",()=>{pin=previewPin;Navigate(selection);MenuCue76("waypoint");page=0;});
            I2Bind("go",()=>{pin=previewPin;Jump(selection);Save();});
            I2Bind("ride",I5aRide);
            i5aRouteButton.Focus();
            Pad30Open();
            MapOpen31();
        }
        void I5aRide(){
            if(summon124Active){page=0;Tell("Wait for your delivery first.");return;}
            if(Coop16Riding||aboard14){page=0;MenuCue76("error");Tell("Get out of the passenger seat to start a guided ride");return;}
            if(walking){
                player=lastPose=parked;heading=parkedHeading;floor=parkFloor;walking=false;
                town.Stream(player,true);street=town.Street(player,floor);
            }
            pin=previewPin;Navigate(selection);MenuCue76("waypoint");
            if(target>=0)GuidedRide(true);
            page=0;
        }

        void I5aMapUpdate(){
            var size=i5aViewport.contentRect.size;
            if(!(size.x>0&&size.y>0))return;
            Collect31();
            bool pad=Pad30Update();
            I5aFinderUpdate(size.y);
            if(!pad){
                I5aText(i5aMapHint,Pad16.Text("{Pause} BACK"));
                I5aText(i5aInstructions,Pad16.Text("{Primary} Route to marker    /    {Secondary} Drop pin"));
                var stop=selection==PinId?previewPin:data.stops[selection];
                if(stop.area!=i5aAreaName||tripLength!=i5aAreaDistance){
                    i5aAreaName=stop.area;i5aAreaDistance=tripLength;
                    I5aText(i5aArea,stop.area.ToUpperInvariant()+"    /    "+DistanceText(tripLength));
                }
                I5aText(i5aDestination,stop.name);
                i5aDestination.style.fontSize=stop.name.Length>31?21:29;
                I5aText(i5aNote,Pad16.Text(stop.note));
            }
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
            var shown=pad?(target<0?null:route):preview;
            if(moved||shown!=i5aLastPreview||mission!=i5aLastMission||player!=i5aLastPlayer){
                i5aLastPlayer=player;
                i5aLastPreview=shown;
                i5aLastMission=mission;
                i5aRoute.MarkDirtyRepaint();
            }
            for(int i=0;i<data.stops.Length;i++){
                var icon=i5aPlaces[i];
                var p=i5aView.Project(data.stops[i].position);
                I5aShow(icon,(pad30Group==0||pad30Group==1)&&i5aView.Inside(p));
                bool selected=(pad?target:selection)==i;
                float r=selected?18:13;
                icon.style.left=p.x-r;
                icon.style.top=p.y-r;
                icon.style.width=icon.style.height=r*2;
                icon.style.backgroundColor=selected?Gold:(visited&(1<<i))!=0?Mint:Milk;
            }
            I5aMapMarks();
            MapDraw31();
        }

        void I5aDrawRoutes(MeshGenerationContext context){
            var painter=context.painter2D;
            void Path(List<Vector2> points,float width,Color color){
                if(points==null||points.Count==0)return;
                painter.strokeColor=color;
                painter.lineWidth=width;
                painter.BeginPath();
                painter.MoveTo(i5aView.Project(i5aLastPlayer));
                int start=points==route?next:0;
                for(int i=start;i<points.Count;i++)painter.LineTo(i5aView.Project(points[i]));
                painter.Stroke();
            }
            Path(i5aLastPreview,3,Gold);
            Path(i5aLastMission,4,Mint);
            Factions28MapOutline(painter);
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
            if(pad30Active&&target==PinId&&!Pin31(pin.position))I5aDot(view.Project(pin.position),7,Gold);
            else if(!pad30Active&&selection==PinId&&!Pin31(previewPin.position))I5aDot(view.Project(previewPin.position),7,Gold);
            if(Upgrades20.On){
                if(!coop16On)foreach(var bay in MechanicBay.All){
                    var shop=view.Project(bay.At(0,-4));
                    if(view.Inside(shop,8))I5aDot(shop,6,Gold,bay.shop+"  /  Mechanic");
                }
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
                    if(rideCar14!=null&&(ride14.Wanted||summon124Active)&&!aboard14){
                        var p=view.Project(rideCar14.lane);
                        if(view.Inside(p,12)){
                            I5aMark(p,12.5f,Milk);
                            I5aMark(p,11,summon124Active?AppColor14[4]:friend14.paint.grayscale>.6f?friend14.tint:friend14.paint);
                            I5aMark(p,11*.72f,Color.white,Icons14.Car);
                        }
                    }
                }
            }
            Factions28Map(in view);
            if(coop16On)for(int i=0;i<coop16Guests.Length;i++){
                if(!Coop16Player(i,out var position,out var color))continue;
                var p=view.Project(position);
                if(view.Inside(p))I5aDot(p,6,color,coop16Guests[i].name);
            }
            for(int i=i5aMarkCount;i<i5aMarks.childCount;i++)I5aShow(i5aMarks[i],false);
        }

    }
}
