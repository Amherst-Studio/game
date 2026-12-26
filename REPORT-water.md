# Water and wetness

- Ponds, reservoirs, Mill River and its tailwater use transparent URP Lit with a gently scrolling, world-aligned normal map. Rain strengthens the ripples. The upper pond mesh clips at the weir.
- The falling sheet uses transparent Lit with faster flow along the survey UVs. The negative-distance faces use URP Particles/Unlit for drifting spray.
- Shower uses Particles/Unlit with a tapered texture, distance fade and night tint. The original motion, shelter checks and wet-street switch remain.
- Fx/WetSheen keeps its material GUID and uses additive Particles/Unlit on terrain-following strips. These can clip or float over slopes and raised paving. They approximate the old depth-projected puddles.
- Water now shows the actual bed through a uniform tint. The old depth gradient, simulated tree reflections, individual rain rings and procedural foam are gone. Transparent water no longer writes opaque depth.

Checked the Unity Graphics 6000.7/staging shader and material editor sources, C# syntax, texture references and shader states. Removed obsolete warmup entries. Unity and generated river data were unavailable. Editor compilation, build variants, spray coverage, shoreline seams, lighting, transparency sorting and frame cost remain unverified.
