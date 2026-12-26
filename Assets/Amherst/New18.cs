namespace Amherst
{
    // One switch for each part of the shader work (workspace issues 108 to 120). Everything is on in the game.
    //   -gfxTune grass18=0                   starts without the new grass
    //   -gfxTry "old:@grass18=0;@glass18=0"  the bench shows the same view with and without
    // Ask New18.On(...) where the new way starts, each time and not only once, so the bench can switch while it runs.
    // The switch and the old way are deleted together when the owner has accepted the new look.
    static class New18
    {
        public const string Shade="shade18",      // 108 ordinary sky light when bounced light is off
            Grass="grass18",                      // 109
            Under="under18",                      // 110 ferns, clover, nettles
            Contact="contact18",                  // 111 screen space ambient occlusion
            Glass="glass18",                      // 112
            Hedge="hedge18",                      // 113
            Sky="sky18",                          // 114
            Wet="wet18",                          // 115
            Water="water18",                      // 116
            Marks="marks18",                      // 117 decals
            Solid="solid18",                      // 118 ordinary MeshRenderers
            Spray="spray18",                      // 119 rain, smoke, sparks
            Bright="bright18";                    // 120 exposure and lamps
        public static bool On(string part)=>G15.Get(part,1)>.5f;
    }
}
