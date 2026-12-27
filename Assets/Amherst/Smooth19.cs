using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Project the interpolated chassis onto the map only while placing
        // the visible car and camera. Rules retain the completed physics pose.
        void P1Draw(float dt){
            if(!motoring||walking){Pose(dt);Board18Doors();CameraHooks(dt);return;}
            var map=player;
            float bearing=heading;
            var t=chassis.transform;
            player=new Vector2(t.position.x,-t.position.z);
            var dir=t.forward;
            if(dir.x*dir.x+dir.z*dir.z>=.1f)heading=Mathf.Atan2(dir.x,dir.z);
            try{Pose(dt);Board18Doors();CameraHooks(dt);}
            finally{player=map;heading=bearing;}
        }

#if AMHERST_TESTS
        // Where Unity reports a wheel, measured from the physics pose and from the smoothed Transform,
        // and where the drawn wheel sits on the drawn car. On an even road all but the springs stands still.
        readonly List<Vector3>[] wheel19={new List<Vector3>(),new List<Vector3>(),new List<Vector3>()};
        void Wheel19Look(){
            var t=chassis.transform;
            tires[0].GetWorldPose(out var hub,out _);
            wheel19[0].Add(Quaternion.Inverse(chassis.rotation)*(hub-chassis.position));
            wheel19[1].Add(Quaternion.Inverse(t.rotation)*(hub-t.position));
            // A street car is drawn in one go: how far it stands from the body, and its spring.
            wheel19[2].Add(street13Other?Quaternion.Inverse(t.rotation)*(street13Drawn-t.position)+Vector3.up*street13Lift[0]:
                Quaternion.Inverse(car.rotation)*((touring?coupeWheels[0]:rims[0]).position-car.position));
        }
        bool Wheel19Report(){
            string[] name={"from the physics pose","from the smoothed Transform","drawn wheel on the drawn car"};
            float worst=0;
            for(int k=0;k<3;k++){
                Vector3 low=Vector3.one*9,high=Vector3.one*-9;
                foreach(var p in wheel19[k]){low=Vector3.Min(low,p);high=Vector3.Max(high,p);}
                var d=(high-low)*100;worst=Mathf.Max(d.x,d.z);
                Debug.Log(FormattableString.Invariant($"AMHERST wheel moves, cm, {name[k]}: across {d.x:F2}, up {d.y:F2}, along {d.z:F2} in {wheel19[k].Count} pictures"));
            }
            return worst<1;
        }

        IEnumerator Shake19Test(){
            bool real=Valley.Has("-shakeReal");var shown=new List<float>();var moved=new List<float>();float before=0;int late=0;
            mute=true;yield return Settle(60);
            if(int.TryParse(Gfx15Word("-shakeCar"),out int body))Course18Take(body);
            var stops=(Gfx15Word("-shakeStops")??"-385,1700;-300,300;900,250").Split(';');
            Vector2 Spot(int k){var w=stops[k].Split(',');return data.Snap(new Vector2(float.Parse(w[0],CultureInfo.InvariantCulture),float.Parse(w[1],CultureInfo.InvariantCulture)));}
            var line=new List<Vector2>();var here=Spot(0);
            for(int s=1;s<stops.Length;s++){var way=data.Route(here,data.Pin(Spot(s),"shake"));if(way.Count==0)continue;var guided=new GuidedPath(here,way);line.AddRange(guided.points);here=line[line.Count-1];}
            if(line.Count<3){Debug.Log("AMHERST shake FAILED: no path");yield break;}
            Place(line[0],WorldData.Heading(line[1]-line[0]));yield return Settle(30);
            page=0;testLine=line;testVertex=0;testThrottle=true;
            // Multiples of a 120 Hz refresh, as in a recorded evening drive: mean 29 ms, now and then 42.
            int[] beats={3,4,3,4,4,3,5,3,3,4,3,4,2,4,3,5};
            var road=new List<float>();var eye=new List<float>();var frame=new List<Vector2>();var apart=new List<float>();
            Vector3 carWas=default,eyeWas=default;float vWas=0;Vector2 seen1=default,seen2=default;int run=0;
            for(int i=0;i<1500;i++){
                if(!real)Time.captureDeltaTime=beats[i%beats.Length]/120f;
                yield return null;
                float dt=Time.deltaTime,v=chassis.linearVelocity.magnitude;
                Vector3 at=street13Other?street13Drawn:car.position,look=lens.transform.position;Vector2 seen=lens.WorldToViewportPoint(at);seen=new Vector2(seen.x*1920,seen.y*1080);
                bool good=motoring&&v>6&&Mathf.Abs(v-vWas)<.35f;
                if(motoring&&v>6)Wheel19Look();
                run=good?run+1:0;
                if(run>3){
                    float due=.5f*(v+vWas)*dt;Vector3 ahead=chassis.linearVelocity.normalized;
                    road.Add(Mathf.Abs(Vector3.Dot(at-carWas,ahead)-due)*100);eye.Add(Mathf.Abs(Vector3.Dot(look-eyeWas,ahead)-due)*100);
                    var jump=seen-2*seen1+seen2;frame.Add(new Vector2(Mathf.Abs(jump.x),Mathf.Abs(jump.y)));
                    apart.Add(Vector2.Distance(player,new Vector2(chassis.position.x,-chassis.position.z))*100);
                }
                float gone=(float)(updateStart-lastUpdate)*1000;
                if(real&&i>600){shown.Add(gone);moved.Add(dt*1000);if(Mathf.Abs(gone-before)>4)late++;}
                before=gone;carWas=at;eyeWas=look;vWas=v;seen2=seen1;seen1=seen;
            }
            Time.captureDeltaTime=0;testThrottle=false;
            float At(List<float> l,float q){if(l.Count==0)return -1;var c=new List<float>(l);c.Sort();return c[Mathf.Min(c.Count-1,(int)(c.Count*q))];}
            if(real)Debug.Log(FormattableString.Invariant($"AMHERST shake pace: sync {QualitySettings.vSyncCount} at {pace17Hz:F0} Hz, picture every {At(shown,.05f):F1} {At(shown,.5f):F1} {At(shown,.95f):F1} {At(shown,1):F1} ms (5 %, half, 95 %, worst), {100f*late/Mathf.Max(1,shown.Count):F0} % uneven; the world moved by {At(moved,.05f):F1} {At(moved,.5f):F1} {At(moved,.95f):F1} ms, streets {Valley.Quality:F2}"));
            var x=frame.ConvertAll(p=>p.x);var y=frame.ConvertAll(p=>p.y);
            Debug.Log(FormattableString.Invariant($"AMHERST shake result: {road.Count} pictures, interpolation {chassis.interpolation}. Uneven steps, cm (half, 95 %, worst): car {At(road,.5f):F1} {At(road,.95f):F1} {At(road,1):F1}, camera {At(eye,.5f):F1} {At(eye,.95f):F1} {At(eye,1):F1}. Car on the screen, pixels: sideways {At(x,.5f):F1} {At(x,.95f):F1} {At(x,1):F1}, up and down {At(y,.5f):F1} {At(y,.95f):F1} {At(y,1):F1}. Map behind body, cm: {At(apart,.95f):F1} {At(apart,1):F1}"));
            bool still=Wheel19Report();
            Debug.Log("AMHERST shake "+(road.Count>300&&At(road,.95f)<4&&At(eye,.95f)<6&&still?"PASS":"FAIL")+" even motion");
        }
#endif
    }
}
