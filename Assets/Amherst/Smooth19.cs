using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The player's car between two physics steps.
//   Physics moves the car in steps of 10 ms, a picture is shown every 8 to 40 ms. Drawing the last finished step makes
//   the car and the road jump by up to one step (27 cm at 60 mph). So the car and the camera are drawn between the last
//   two steps, by the time that is left over. This is what Rigidbody.interpolation does; Unity only does it by itself
//   when it runs the steps, and here the game runs them (Physics.Simulate). Rag dolls do the same (rag10Alpha).
//   Picture only: driving, collisions and the map use the real step. -nosmooth19 is off, for comparison.
//   -amherstTest -detail -shakeTest [-shakeStops x,y;x,y]   how evenly car and camera move at the owner's frame times.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly bool smooth19Off=Valley.Has("-nosmooth19");
        Vector3 smooth19Was;Quaternion smooth19Turned=Quaternion.identity;float smooth19Nose;bool smooth19Kept,smooth19In;
        Vector2 smooth19Player;float smooth19Heading;Vector3 smooth19At;Quaternion smooth19Rot;

        // Before each physics step.
        void Smooth19Keep(){smooth19Was=chassis.position;smooth19Turned=chassis.rotation;smooth19Nose=heading;smooth19Kept=true;}
        // Around everything that places the car and the camera for the picture.
        void Smooth19Begin(){
            smooth19In=false;
            if(!motoring){smooth19Kept=false;return;}
            if(smooth19Off||!smooth19Kept||walking)return;
            Vector3 now=chassis.position;
            if((now-smooth19Was).sqrMagnitude>.8f*.8f)return;         // put somewhere else, not driven
            float t=Mathf.Clamp01(bankedTime/Step);
            smooth19Player=player;smooth19Heading=heading;
            smooth19At=Vector3.Lerp(smooth19Was,now,t);smooth19Rot=Quaternion.Slerp(smooth19Turned,chassis.rotation,t);
            player=new Vector2(smooth19At.x,-smooth19At.z);heading=smooth19Nose+Angle(smooth19Nose,heading)*t;
            smooth19In=true;
        }
        void Smooth19End(){if(smooth19In){player=smooth19Player;heading=smooth19Heading;smooth19In=false;}}
        void Smooth19Car(){
            if(smooth19In)car.SetPositionAndRotation(smooth19At,smooth19Rot);
            else car.SetPositionAndRotation(chassis.position,chassis.rotation);
        }
        // A wheel is placed by physics on the real step; carry it to the drawn body.
        void Smooth19Wheel(ref Vector3 at,ref Quaternion turn){
            if(!smooth19In)return;
            var back=smooth19Rot*Quaternion.Inverse(chassis.rotation);
            at=smooth19At+back*(at-chassis.position);turn=back*turn;
        }

        // -shakeReal: in the window at the real pace of the screen (needs -gfxPace), with the car's own clock.
        IEnumerator Shake19Test(){
            bool real=Valley.Has("-shakeReal");var shown=new List<float>();var moved=new List<float>();float before=0;int late=0;
            mute=true;yield return Settle(60);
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
                float dt=real?ride19Dt:Time.deltaTime,v=chassis.linearVelocity.magnitude;
                Vector3 at=car.position,look=lens.transform.position;Vector2 seen=lens.WorldToViewportPoint(at);seen=new Vector2(seen.x*1920,seen.y*1080);
                bool good=motoring&&v>6&&Mathf.Abs(v-vWas)<.35f&&crash8Quake<.004f;
                run=good?run+1:0;
                if(run>3){
                    float due=.5f*(v+vWas)*dt;Vector3 ahead=chassis.linearVelocity.normalized;
                    road.Add(Mathf.Abs(Vector3.Dot(at-carWas,ahead)-due)*100);eye.Add(Mathf.Abs(Vector3.Dot(look-eyeWas,ahead)-due)*100);
                    var jump=seen-2*seen1+seen2;frame.Add(new Vector2(Mathf.Abs(jump.x),Mathf.Abs(jump.y)));
                    apart.Add(Vector2.Distance(player,new Vector2(chassis.position.x,-chassis.position.z))*100);
                }
                float gone=(float)(updateStart-lastUpdate)*1000;
                if(real&&i>600){shown.Add(gone);moved.Add(ride19Dt*1000);if(Mathf.Abs(gone-before)>4)late++;}
                before=gone;carWas=at;eyeWas=look;vWas=v;seen2=seen1;seen1=seen;
            }
            Time.captureDeltaTime=0;testThrottle=false;
            float At(List<float> l,float q){if(l.Count==0)return -1;var c=new List<float>(l);c.Sort();return c[Mathf.Min(c.Count-1,(int)(c.Count*q))];}
            if(real)Debug.Log(FormattableString.Invariant($"AMHERST shake pace: sync {QualitySettings.vSyncCount} at {pace17Hz:F0} Hz, picture every {At(shown,.05f):F1} {At(shown,.5f):F1} {At(shown,.95f):F1} {At(shown,1):F1} ms (5 %, half, 95 %, worst), {100f*late/Mathf.Max(1,shown.Count):F0} % uneven; the world moved by {At(moved,.05f):F1} {At(moved,.5f):F1} {At(moved,.95f):F1} ms, streets {Valley.Quality:F2}"));
            var x=frame.ConvertAll(p=>p.x);var y=frame.ConvertAll(p=>p.y);
            Debug.Log(FormattableString.Invariant($"AMHERST shake result: {road.Count} pictures, smoothing {(smooth19Off?"off":"on")}. Uneven steps, cm (half, 95 %, worst): car {At(road,.5f):F1} {At(road,.95f):F1} {At(road,1):F1}, camera {At(eye,.5f):F1} {At(eye,.95f):F1} {At(eye,1):F1}. Car on the screen, pixels: sideways {At(x,.5f):F1} {At(x,.95f):F1} {At(x,1):F1}, up and down {At(y,.5f):F1} {At(y,.95f):F1} {At(y,1):F1}. Map behind body, cm: {At(apart,.95f):F1} {At(apart,1):F1}"));
            Debug.Log("AMHERST shake "+(road.Count>300&&At(road,.95f)<4&&At(eye,.95f)<6?"PASS":"FAIL")+" even motion");
        }
    }
}
