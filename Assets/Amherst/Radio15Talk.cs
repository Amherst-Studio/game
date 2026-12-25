using UnityEngine;

namespace Amherst
{
    // Station names, dial colours, track titles, host lines and jingle motifs.
    // All of it is original to this game.
    static class Radio15Talk
    {
        public const int Radio15Stations=6,Radio15Tracks=4,Radio15Off=-1;
        public static readonly string[] Radio15StationName={
            "Golden Pier","Brickline","Violet Grid","Elm Porch","Low Tide","Quad Drift"};
        public static readonly string[] Radio15StationTag={
            "west coast funk","boom bap","night drive synth","indie porch rock","slow soul","campus ambient and jungle"};
        public static readonly Color[] Radio15Dial={
            new Color(.93f,.62f,.18f),new Color(.78f,.36f,.24f),new Color(.70f,.48f,.98f),
            new Color(.36f,.78f,.62f),new Color(.86f,.64f,.42f),new Color(.48f,.70f,.96f)};
        public static readonly string[][] Radio15Title={
            new[]{"Harbour Lights","Lowrider Sunday","Palm and Chrome","Night Market Bounce"},
            new[]{"Dust on the Needle","Fourth Floor Cipher","Cardboard Kings","After the Last Bus"},
            new[]{"Neon Overpass","Midnight Toll","Glass Highway","Static Horizon"},
            new[]{"Screen Door Summer","Borrowed Amp","County Line Kids","Two Coats of Rain"},
            new[]{"Slow Room","Honey in the Key","After Closing","Velvet Stair"},
            new[]{"Library After Hours","Stairwell Jungle","Fog on the Quad","Basement Break"}};
        public static readonly string[][] Radio15Host={
            new[]{
                "Golden Pier, rolling slow past the harbour lights.",
                "Keep the windows down. That was Lowrider Sunday.",
                "Chrome still warm. Palm and Chrome, just now.",
                "Night market bounce, then we ease into the next one."},
            new[]{
                "Brickline. Dust on the needle, and we are not wiping it off.",
                "Fourth floor cipher, coming back around.",
                "Cardboard kings hold the corner. Stay with us.",
                "Last bus already gone. Brickline keeps the light on."},
            new[]{
                "Violet Grid. Neon overpass, no destination required.",
                "Midnight toll paid. The grid stays open.",
                "Glass highway, long and empty. Drive it.",
                "Static on the horizon. Violet Grid, still transmitting."},
            new[]{
                "Elm Porch. Screen door summer, one more time.",
                "Borrowed amp, still humming. Thanks for sitting with it.",
                "County line kids, heading home the long way.",
                "Two coats of rain, then something drier."},
            new[]{
                "Low Tide. Slow room, lights low.",
                "Honey in the key. Let it settle.",
                "After closing, the floor is ours.",
                "Velvet stair, one step at a time."},
            new[]{
                "Quad Drift. Library after hours, keep it quiet.",
                "Stairwell jungle, then back to the fog.",
                "Fog on the quad. Walk it slow.",
                "Basement break, then the stacks again."}};
        // Semitone offsets from A3 for the short station ident.
        public static readonly int[][] Radio15JingleNotes={
            new[]{0,3,7,10,7,12},
            new[]{0,0,7,5,3,0},
            new[]{0,7,12,10,7,15},
            new[]{0,4,7,4,9,7},
            new[]{0,3,5,7,5,3},
            new[]{0,2,7,9,7,14}};
        public const float Radio15JingleSeconds=2.35f;

        public static string Radio15TitleOf(int station,int track){
            if((uint)station>=Radio15Stations||(uint)track>=Radio15Tracks)return "";
            return Radio15Title[station][track];
        }
        public static string Radio15HostOf(int station,int track){
            if((uint)station>=Radio15Stations)return "";
            int i=track<0?0:track%Radio15Tracks;
            return Radio15Host[station][i];
        }
        public static string Radio15LineNow(int station,int track,bool jingle){
            if(station<0)return "Radio off";
            if(jingle)return Radio15HostOf(station,track);
            return Radio15TitleOf(station,track);
        }
    }
}
