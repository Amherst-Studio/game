# Native effects

Unity 6000.7, URP 17.7. The material templates remain in Resources. Existing material paths and GUIDs are unchanged.

| Surface | Unity shader | Visual and runtime changes |
| --- | --- | --- |
| Puffers (StillWater) | Lit, opaque, double-sided | Pond depth colours and scrolling detail normals with stronger ripples in rain. Open water uses a deep tint. Unity reflections replace the tree reflection model. Individual rain rings are gone and the spillway edge now follows the mesh. |
| Drive10Puff | Particles/Unlit, alpha | Smoke, dust and spray keep their motion, size, tint and distance fade. Each card rotates a baked noise pattern instead of animating noise per pixel. |
| Drive10Skid | Particles/Unlit, multiply | Tinted marks still darken and fade from 60 to 150 seconds. Tread repeats every four metres. The existing surface lift remains without shader depth bias. |
| CarLampGlow | Particles/Unlit, additive | Camera-facing cards retain direction, minimum size, pull and fog attenuation, including crash hazards. |
| CarLampPool | Particles/Unlit, multiply | A multiplier above white brightens road detail through beam and tail masks. Slices follow the existing road and bridge samples. Fog is sampled at each slice centre. |
| NightGlow | Particles/Unlit, additive | Separate batches draw camera-facing halos and sloped pools. Shop and porch halos use the same falloff. |
| HomeSpill | Particles/Unlit, additive | Wall and terrain-aligned soft patches approximate the depth projection and reflected gain. These can cross edges or miss steps and raised porches. |
| TireShade and FieldWire | Unlit, alpha | Black masks retain the contact shadow and diamond mesh. Mip filtering replaces analytic wire coverage. |
| FolkTint | Lit, opaque and cutout | CPU tinting preserves clothing regions, hair, skin and facial details. A separate hair template keeps the cutout variant. Smoothness is uniform per material. |
| Unlit, UnlitTransparent and UnlitAdditive | Unlit | Opaque, alpha and additive templates use the native base colour and texture properties. |

Checked shader GUIDs, properties, keywords and blend factors against Unity Graphics 6000.7/staging. Removed four obsolete Metal warm-up entries. No new Metal capture was possible. Static checks covered C# syntax, material data, retired GUIDs and patch application.

Unity was unavailable. Compilation, player variant retention and visual parity remain unverified. Check the spillway in rain, contact shadows, skids and beams on slopes, and porch edges at dusk. Profile the startup atlas conversion and per-frame mesh uploads on target hardware.
