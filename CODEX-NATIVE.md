# Moving the small surfaces to Unity's own shaders

Unity 6000.7.0f1, URP 17.7, no HDRP. The owner wants every surface on Unity's own shaders.
Order of choice: 1. built-in URP shader (Lit, SimpleLit, Unlit, Particles, Nature/SpeedTree8), 2. Shader Graph,
3. hand-written only if neither can do it, with the reason.

There is no Unity in the cloud. Read the URP source for the exact property names, keywords and render states
(github.com/Unity-Technologies/Graphics, matching version) and set them the way Unity's own material editor does.

Rules
- Touch only the files of your job. Other people are changing the houses, ground, glass and lights right now.
- Keep the look: colours, size, transparency, movement, light through leaves.
- Change the scripts that set the old property names. Delete an old shader and its .meta when nothing uses it.
- Materials loaded with Resources.Load keep their file name and GUID.
- A shader that is only found by name at run time must be kept in the build: use a material in Resources.
- The repository is public: no names of people, addresses or keys.
- Write REPORT-<job>.md: what each surface uses now, what looks different, what you could not check.
