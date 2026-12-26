using UnityEngine;

namespace Amherst
{
    // How far a body leans and dips, from the numbers of its row (Tune18.cs, Vehicles13/VehicleTables.cs):
    // height of the weight over the track decides the roll, the sag on its springs a little more. One rule
    // for the player's car, traffic, police and race rivals, so a new body type needs nothing here.
    // Picture only, apart from the last part (a tall car thrown into a bend). -nolean20 gives the old sway.
    public struct Lean20
    {
        public float rollPerG;           // degrees at a steady 0.8 g
        public float pitchPerMs2;        // degrees per m/s² of braking or pulling away
        public float half,reach;         // half track and half wheelbase, m
        public float drop;               // how far the low side may sink into the arches, m
        public float height;             // weight over the road, scaled to a 1.6 m track, m

        public const float Steady=7.848f;    // 0.8 g
        public const float Stiffness=15,Damping=.46f;
        public static bool Off=Valley.Has("-nolean20")||Valley.Off("lean20");     // the probe flips it for its "before" pictures

        // lift: the body set higher (or lower) than the row, m. roll: what stiffer or softer springs leave of the lean.
        public static Lean20 Of(VehicleTable row,float lift=0,float roll=1){
            var sockets=row.Sockets;
            float half=Mathf.Abs(sockets[0].X),reach=Mathf.Abs(sockets[0].Z-sockets[2].Z)*.5f;
            float high=(row.Com.Y+lift)*.8f/Mathf.Max(.5f,half);
            float springs=2*(row.Spring[0]+row.Spring[1]);
            float soft=Mathf.Clamp(Mathf.Pow(row.Mass/Mathf.Max(1,springs)/.011f,.2f),.85f,1.12f);
            return new Lean20{
                rollPerG=Mathf.Min(9,Table(high)*soft*roll),
                pitchPerMs2=Mathf.Clamp((row.Com.Y+lift)/(2*reach)*1.5f*roll,.12f,.5f),
                half=half,reach=reach,drop=Mathf.Max(.03f,.075f+Mathf.Min(0,lift)),height=high};
        }
        // Degrees at 0.8 g by height of the weight: a sports car 3, a sedan 5, pickup, van and SUV 7 to 8.
        static readonly Vector2[] table={new Vector2(.2f,2.4f),new Vector2(.32f,2.8f),new Vector2(.376f,3.1f),
            new Vector2(.56f,5f),new Vector2(.65f,7.2f),new Vector2(.72f,7.5f),new Vector2(.85f,8f),new Vector2(1.4f,8.4f)};
        static float Table(float h){
            if(h<=table[0].x)return table[0].y;
            for(int i=1;i<table.Length;i++)if(h<=table[i].x)
                return Mathf.Lerp(table[i-1].y,table[i].y,(h-table[i-1].x)/(table[i].x-table[i-1].x));
            return table[table.Length-1].y;
        }
        public bool Known=>half>0;
        // Where the lean is heading. side: speed times turning rate, m/s², positive to the right (roof goes left,
        // a positive angle). Walking pace in town stays small.
        public float RollFor(float side,float speed){
            float pace=Mathf.Lerp(.3f,1,Mathf.InverseLerp(6,15,Mathf.Abs(speed)));
            return rollPerG*Mathf.Clamp(side/Steady,-1.3f,1.3f)*pace;
        }
        public float PitchFor(float accel)=>Mathf.Clamp(accel*pitchPerMs2,-4,2.4f);
        public static void Spring(ref float value,ref float rate,float target,float step){
            rate+=(Stiffness*Stiffness*(target-value)-2*Damping*Stiffness*rate)*step;
            value+=rate*step;
        }
        // The body turned about an axis at wheel height, raised just enough that the low side sinks no further
        // than the arches take: the outer wheels go up into them, the inner ones hang out.
        public Vector3 Place(Vector3 local,float pitch,float roll){
            var turn=Quaternion.Euler(-pitch,0,roll);
            var pivot=new Vector3(0,.37f,0);
            float sink=half*Mathf.Abs(Mathf.Sin(roll*Mathf.Deg2Rad))+reach*Mathf.Abs(Mathf.Sin(pitch*Mathf.Deg2Rad));
            return pivot+turn*(local-pivot)+Vector3.up*Mathf.Max(0,sink-drop);
        }
    }
}
