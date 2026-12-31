using System.Collections.Generic;
using UnityEngine;

namespace Amherst {
    // Normal framing must not engage the wall slide, which holds a world bearing through turns.
    public sealed partial class Homecoming {
        const bool noSlide=false;
        float slideTurn,slideSide,slideLift,goalSide,heldBearing,lastBehind;
        float shoulder32,blocked32,clear32,runPhase32,run32;
        bool preferLeft32;
        bool slid,seeded;
        bool slideHidden,boxedIn;
        float floorLift;
        readonly List<WorldData.Footprint> slideWalls=new List<WorldData.Footprint>(64);
        readonly List<Vector3> slidePosts=new List<Vector3>(64);
        static readonly float[] slideTurns={0,.35f,-.35f,.7f,-.7f,1.05f,-1.05f,1.45f,-1.45f,1.9f,-1.9f,2.5f,-2.5f,3.14f,-3.14f};
        static readonly float[] slideSides={0,.35f,-.35f,.6f,-.6f};
        const float Comfort=2.3f,Outlook=9;

        void ResetSlide(){
            shoulder32=blocked32=clear32=runPhase32=run32=0;preferLeft32=false;
            slideTurn=slideSide=slideLift=goalSide=0;slid=seeded=false;slideHidden=boxedIn=false;floorLift=0;steady=false;
        }
        bool ShoulderOpen32(Vector2 step,Vector2 back,float range,float straight){
            return ShoulderFree(anchorMap278+step)&&ShoulderFree(anchorMap278+step*.5f)
                &&Room(anchorMap278+step,back,range)>=straight-.15f;
        }
        float ShoulderWish32(float dt,Vector2 lateral,Vector2 back,float range,float straight){
            float step=.42f*(stroll33==ViewClose?.8f:stroll33==ViewFar?1.2f:1);
            bool right=ShoulderOpen32(-step*lateral,back,range,straight);
            blocked32=right?0:blocked32+dt;
            clear32=right?clear32+dt:0;
            if(blocked32>=.3f)preferLeft32=true;
            if(clear32>=1)preferLeft32=false;
            if(!preferLeft32)return right?-step:0;
            return ShoulderOpen32(step*lateral,back,range,straight)?step:0;
        }
        void LeafCutOff(){Shader.SetGlobalVector("_AmherstLeafCut",Vector4.zero);}
        static Vector2 Swing(Vector2 v,float a){
            float c=Mathf.Cos(a),s=Mathf.Sin(a);
            return new Vector2(v.x*c-v.y*s,v.x*s+v.y*c);
        }
        // How far the camera can stand from this shoulder in this direction.
        float Room(Vector2 pivot,Vector2 back,float range){
            foreach(var h in slideWalls)if(!h.low)range=town.CameraHit(h,pivot,back,range,true);
            return range;
        }
        bool ShoulderFree(Vector2 at){
            foreach(var h in slideWalls)if(!h.low&&h.Contains(at,.13f,true))return false;
            return true;
        }
        // Footprints stop short of shop fronts, bays and pilasters. A choice whose line of sight passes
        // that close to a building is likely to have it standing in front of the traveler.
        bool Cornered(Vector2 camera){
            var to=anchorMap278-camera;
            float len=to.magnitude;
            for(float d=0;d<len-.9f;d+=.2f){
                var at=camera+to*(d/len);
                foreach(var h in slideWalls)if(!h.low&&h.Contains(at,.45f,true))return true;
            }
            return false;
        }
        // A thin trunk or post between the traveler and the lens. It does not stop the camera (that would
        // snap on every pole walked past); it only makes another side the better one.
        bool Screened(Vector2 pivot,Vector2 back,float range){
            var to=back*range;
            float len=Mathf.Max(to.sqrMagnitude,.0001f);
            foreach(var p in slidePosts){
                var at=new Vector2(p.x,p.y)-pivot;
                float t=Mathf.Clamp01(Vector2.Dot(at,to)/len);
                if(t<.12f)continue;
                if((at-to*t).sqrMagnitude<(p.z+.22f)*(p.z+.22f))return true;
            }
            return false;
        }
        static float Bearing(Vector2 v)=>Mathf.Atan2(v.y,v.x);
        static float Around(float a)=>Mathf.Repeat(a+Mathf.PI,Mathf.PI*2)-Mathf.PI;
        static Vector2 Toward(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        // The least room met while swinging the lens from one bearing through an angle.
        float Passage(float from,float turn,float range){
            float least=range;
            int n=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(turn)/.25f));
            for(int i=1;i<=n;i++)least=Mathf.Min(least,Room(anchorMap278,Toward(from+turn*i/n),range));
            return least;
        }
        // The way round to a bearing: the short one unless it runs through a wall and the long one does not.
        float Way(float from,float to,float range,out float least){
            float near=Around(to-from);
            least=Passage(from,near,range);
            if(least>=.9f||Mathf.Abs(near)<.6f)return near;
            float far=near>0?near-Mathf.PI*2:near+Mathf.PI*2;
            float other=Passage(from,far,range);
            if(other<=least+.3f)return near;
            least=other;return far;
        }
        // The camera holds a direction in the world while it is slid, so turning the traveler does not
        // drag the lens through the wall beside them; it follows again once the way back is clear.
        void SlideCamera(float dt,float range,bool onFoot,ref Vector2 pivot,ref Vector2 offset,out float tight){
            tight=0;
            town.NearObstacles(anchorMap278,Mathf.Max(range+1.6f,Outlook+1),slideWalls,slidePosts);
            float behind=Bearing(-offset);
            bool jump=dt>=.5f;
            if(!slid||jump)heldBearing=jump||!seeded?behind:lastBehind;
            lastBehind=behind;seeded=true;
            float straight=Room(anchorMap278,Toward(behind),range);
            float wanted=Mathf.Min(range,slid?Comfort+.25f:Comfort);
            bool clear=straight>=wanted&&!Screened(anchorMap278,Toward(behind),straight);
            float goal=behind,path=range;
            if(clear&&slid&&!jump)Way(heldBearing,behind,range,out path);
            if(clear&&path>=Mathf.Min(1.1f,straight)){goalSide=0;boxedIn=false;}
            else{
                float best=float.NegativeInfinity,bestSide=0,freest=0;
                float held=Around(heldBearing-behind);
                // Boxed into a recess: the direction that matters is the one the picture looks.
                bool recess=straight<1.1f;
                for(int k=-1;k<slideTurns.Length;k++){
                    // First the direction already in hand, then the fixed spread around straight behind.
                    float turn=k<0?held:slideTurns[k];
                    var dir=Toward(behind+turn);
                    var across=new Vector2(-dir.y,dir.x);
                    float way=0;
                    if(k>=0&&!jump&&Room(anchorMap278,dir,range)>.7f){
                        Way(heldBearing,behind+turn,range,out float least);
                        if(least<.9f)way=-1.8f;
                    }
                    float open=Room(anchorMap278,-dir,Outlook)/Outlook;
                    foreach(float side in slideSides){
                        var at=anchorMap278+across*side;
                        if(side!=0&&(!ShoulderFree(at)||!ShoulderFree(anchorMap278+across*(side*.5f))))continue;
                        float room=Room(at,dir,range);
                        freest=Mathf.Max(freest,room);
                        float score=Mathf.Min(room,Comfort)/Comfort*3.4f+way
                            -(recess?.25f:.45f)*Mathf.Abs(turn)-(recess?.2f:.9f)*Mathf.Max(0,Mathf.Abs(turn)-1.6f)-.3f*Mathf.Abs(side)
                            // Looking out counts only from a spot with room to see the traveler.
                            +(recess?3.6f:.5f)*open*Mathf.Clamp01(room-.5f);
                        if(Screened(at,dir,room))score-=.7f;
                        if(Cornered(at+dir*room))score-=1.1f;
                        // Stay with the choice in hand unless another is clearly better.
                        if(k<0)score+=.35f;
                        if(score>best){best=score;goal=behind+turn;bestSide=side;}
                    }
                }
                goalSide=bestSide;
                // Under .7 m in every direction: nowhere for the lens to go.
                boxedIn=freest<.7f;
            }
            if(jump){heldBearing=goal;slideSide=goalSide;}
            else{
                float turn=Way(heldBearing,goal,range,out _);
                heldBearing+=Mathf.Clamp(turn*(1-Mathf.Exp(-dt*5)),-dt*3.2f,dt*3.2f);
                slideSide=Mathf.MoveTowards(slideSide,goalSide,dt*1.5f);
            }
            slideTurn=Around(heldBearing-behind);
            slid=Mathf.Abs(slideTurn)>.004f||Mathf.Abs(slideSide)>.004f;
            if(!slid){slideTurn=slideSide=0;heldBearing=behind;}
            else offset=-Toward(heldBearing);
            // Never step the shoulder into a wall on the way.
            var lateral=new Vector2(offset.y,-offset.x);
            // Close has some lift even in open space. Only excess lift means a squeeze.
            float baseline=Mathf.Clamp01((Comfort-.1f-range)/1.3f);
            float centerLift=Mathf.Clamp01((Comfort-.1f-Mathf.Min(footDistance,straight))/1.3f);
            bool free=onFoot&&!slid&&Mathf.Max(slideLift,centerLift)<=baseline+.05f;
            float wish=free?ShoulderWish32(dt,lateral,-offset,range,straight):0;
            if(!free){blocked32=clear32=0;preferLeft32=false;}
            shoulder32=jump?wish:Mathf.MoveTowards(shoulder32,wish,dt*1.2f);
            float reach=slideSide+(free?shoulder32:0);
            for(int i=0;i<3&&reach!=0&&!ShoulderFree(anchorMap278+lateral*reach);i++)reach*=.5f;
            if(reach!=0&&!ShoulderFree(anchorMap278+lateral*reach))reach=0;
            pivot=anchorMap278+lateral*reach;
            float left=Mathf.Min(footDistance,Room(pivot,-offset,range));
            float want=Mathf.Clamp01((Comfort-.1f-left)/1.3f);
            slideLift=jump?want:Mathf.Lerp(slideLift,want,1-Mathf.Exp(-dt*7));
            if(slideLift<.002f)slideLift=0;
            tight=slideLift;
        }
        // Rise over the shoulder, and keep at least 1.1 m between lens and head where height allows it.
        void OverShoulder(float dt,float range,float tight,ref Vector3 eye){
            float head=anchor278.y+(1.62f*PlayerSize);
            float lift=tight*.66f;
            float flat=Vector2.Distance(new Vector2(eye.x,-eye.z),anchorMap278);
            // Standing off to one side must not make the arm longer than the walls and porches allow.
            if(flat>range&&range>.1f){
                float k=range/flat;
                eye.x=anchorMap278.x+(eye.x-anchorMap278.x)*k;eye.z=-anchorMap278.y+(eye.z+anchorMap278.y)*k;flat=range;
            }
            if(flat<1.1f){
                float need=head+Mathf.Sqrt(1.21f-flat*flat)-eye.y;
                lift=Mathf.Max(lift,Mathf.Min(1,need));
            }
            // Stay under a porch ceiling.
            if(town.FabricFloor(new Vector2(eye.x,-eye.z),float.MinValue)>float.MinValue)lift=Mathf.Min(lift,.35f);
            eye.y+=Mathf.Max(0,lift);
        }
        bool steady;
        Vector3 anchor278,previousFeet278;
        Vector2 flatSpeed278;
        float riseSpeed278;
        Vector2 anchorMap278=>Move10Map(anchor278);

        // Track world travel separately from the animated skeleton and the boom.
        void SteadyCamera(float dt,ref Vector3 feet){
            var target=Move10Map(feet);
            if(!steady&&m10CamBlend<=0||dt>=.5f||(feet-previousFeet278).sqrMagnitude>9){
                anchor278=feet;
                flatSpeed278=default;riseSpeed278=0;
                seeded=slid=false;
            }else if(dt>0){
                var at=Vector2.SmoothDamp(anchorMap278,target,ref flatSpeed278,.12f,Mathf.Infinity,dt);
                at=target+Vector2.ClampMagnitude(at-target,.35f);
                float y=Mathf.SmoothDamp(anchor278.y,feet.y,ref riseSpeed278,.25f,Mathf.Infinity,dt);
                anchor278=new Vector3(at.x,y,-at.y);
            }
            previousFeet278=feet;steady=true;feet=anchor278;
        }

        // A lagging shoulder can round a corner later than the feet.
        Vector3 SafeEye278(Vector3 eye){
            var at=Move10Map(eye);
            Vector2 delta=at-player;
            float length=delta.magnitude;
            if(length<.001f)return eye;
            var dir=delta/length;
            float limit=town.CameraRange(player,dir,length,true);
            limit=Store30.CameraRange(player,dir,limit);
            limit=GalleryRange(player,dir,length,limit);
            limit=Neighborhood.RidgeRange(player,dir,length,limit);
            limit=Neighborhood.EastRange(player,dir,length,limit);
            if(limit<length){
                at=player+dir*Mathf.Max(0,limit);
                eye.x=at.x;eye.z=-at.y;
            }
            return eye;
        }

        // Keep the room's doorway and ceiling tests authoritative.
        void RoomEye278(float dt){
            var feet=walker.position;
            SteadyCamera(dt,ref feet);
            var live=rooms19Room;
            var room=live.room;
            var view=lens.transform;
            // Use the full boom's angle even when a wall shortens the room view.
            if(walker.gameObject.activeSelf){
                float down=Mathf.Atan2(.7f+pitch*.28f,3)*Mathf.Rad2Deg;
                view.rotation=Quaternion.Euler(down,yaw*Mathf.Rad2Deg,0);
            }
            var start=view.position;
            var end=start+(feet-walker.position);
            for(int i=1;i<=8;i++){
                var point=Vector3.Lerp(start,end,i*.125f);
                var at=room.Local(Move10Map(point));
                if(!room.Airy(at.x,at.y,point.y-live.floorY))break;
                view.position=point;
            }
        }
        // For the sweep test: the lens stands inside a building footprint.
        internal bool LensInWall(){
            var at=new Vector2(lens.transform.position.x,-lens.transform.position.z);
            foreach(var h in slideWalls)if(!h.low&&h.Contains(at,0,true))return true;
            return false;
        }
        // Chairs, bins, pumpkins and the like are solid: whoever stands in one is eased out of it.
        readonly List<KerbsideProps.Hit> bumps=new List<KerbsideProps.Hit>(16);
        void PropPush(){
            bumps.Clear();KerbsideProps.Near(player,.3f,bumps);
            foreach(var hit in bumps){
                float reach=hit.radius+.28f;
                var away=player-hit.position;
                float gap=away.magnitude;
                if(gap>=reach)continue;
                var to=hit.position+(gap>.01f?away/gap:-WorldData.Direction(heading))*reach;
                if(!town.Blocked(to,.2f))player=to;
            }
        }
        // Too close with no direction free: hide the traveler rather than fill the screen
        // with a shoulder. Then dissolve the leaves standing between the lens and the chest.
        void FinishWalkCamera(float dt){
            var eye=lens.transform.position;
            var head=walker.position+Vector3.up*(1.62f*PlayerSize);
            float gap=Vector3.Distance(eye,head);
            slideHidden=boxedIn&&gap<(slideHidden?1.35f:1.2f);
            if(slideHidden)walker.gameObject.SetActive(false);
            if(walker.gameObject.activeSelf){
                var chest=walker.position+Vector3.up*1.15f;
                Shader.SetGlobalVector("_AmherstLeafCut",new Vector4(chest.x,chest.y,chest.z,1));
            }
        }
        // For the shot log: what the walking camera settled on.
        internal string SlideReport(){
            var eye=lens.transform.position;
            float gap=walker?Vector3.Distance(eye,walker.position+Vector3.up*(1.62f*PlayerSize)):0;
            return System.FormattableString.Invariant(
                $"turn {slideTurn:F2} side {slideSide:F2} shoulder32 {shoulder32:F3} lift {slideLift:F2} range {footDistance:F2} headGap {gap:F2} hidden {(slideHidden?1:0)} player {player.x:F1},{player.y:F1} posts {slidePosts.Count} walls {slideWalls.Count}");
        }
    }
    public sealed partial class Neighborhood {
        // Footprints, trunks and posts near the walking camera, gathered once a frame.
        internal void NearObstacles(Vector2 p,float reach,List<WorldData.Footprint> walls,List<Vector3> posts){
            walls.Clear();posts.Clear();
            var lo=p-Vector2.one*reach;var hi=p+Vector2.one*reach;
            foreach(var b in active.Values){
                if(b.lower.x>hi.x||b.upper.x<lo.x||b.lower.y>hi.y||b.upper.y<lo.y)continue;
                foreach(var h in b.tile.houses){
                    float c=Mathf.Abs(h.cos),s=Mathf.Abs(h.sin);
                    if(Mathf.Abs(h.center.x-p.x)>c*h.half.x+s*h.half.y+reach||
                       Mathf.Abs(h.center.y-p.y)>s*h.half.x+c*h.half.y+reach)continue;
                    walls.Add(h);
                }
            }
            var cell=WorldData.Cell(p);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                var key=cell+new Vector2Int(i,j);
                if(active.TryGetValue(key,out var block))foreach(var tree in block.grove){
                    if(tree.brushRange>0)continue;
                    var m=tree.pose;
                    float dx=m.m03-p.x,dz=-m.m23-p.y;
                    if(dx*dx+dz*dz>reach*reach||m.m11<.35f)continue;
                    posts.Add(new Vector3(m.m03,-m.m23,.24f*Mathf.Max(.4f,Mathf.Sqrt(m.m00*m.m00+m.m20*m.m20))));
                }
                if(clearances.TryGetValue(key,out var lines))foreach(var line in lines){
                    if(line.wire||line.d.sqrMagnitude>0||(line.a-p).sqrMagnitude>reach*reach)continue;
                    posts.Add(new Vector3(line.a.x,line.a.y,.16f));
                }
                // Porch posts and columns are kit pieces, not footprints.
                if(fabric==null||!fabricLive.TryGetValue(key,out var live)||!live.nearShown||live.groups==null)continue;
                foreach(var group in live.groups){
                    var name=fabric.kits[group.kit].name;
                    bool column=name.StartsWith("column_",System.StringComparison.Ordinal);
                    if(!column&&!name.StartsWith("post_",System.StringComparison.Ordinal))continue;
                    foreach(var m in group.poses){
                        float dx=m.m03-p.x,dz=-m.m23-p.y;
                        if(dx*dx+dz*dz<reach*reach)posts.Add(new Vector3(m.m03,-m.m23,column?.24f:.1f));
                    }
                }
            }
        }
    }
}
