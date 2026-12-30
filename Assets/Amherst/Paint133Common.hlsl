// Shared inputs to the two Lit graphs. A negative offset addresses a mixed draw.
float2 film = Paint133State.xy;
#if defined(UNITY_INSTANCING_ENABLED)
if (Paint133State.w < 0)
{
    uint slot133 = (uint)(-1 - Paint133State.w) + unity_InstanceID;
    float2 uv133 = (float2(slot133 & 255u, slot133 >> 8u) + 0.5) / float2(256,32);
    film = SAMPLE_TEXTURE2D_LOD(Paint133Rows.tex, Paint133Rows.samplerstate, uv133, 0).rg;
}
#endif
float3 p = LocalPos;
float3 n = LocalN;
float wet = saturate(Paint133Wet);
float seed = film.y;
float width = Paint133Shape.x;
float halfLength = Paint133Shape.y;
float3 camDelta = GetCameraPositionWS() - TransformObjectToWorld(p);
float d2 = dot(camDelta,camDelta);
float detail = saturate((144 - d2) / 128);
// Oblique projection stays attached through steering and door movement.
float2 grainUV = float2(p.x + p.z * .73, p.y + p.z * .41 - p.x * .29) + seed * 7;
float4 grain = SAMPLE_TEXTURE2D(Paint133Grain.tex,Paint133Grain.samplerstate,grainUV * 2.6);
float2 beads = (grain.rg - .502) * (detail * wet);
float3 bump = float3(beads.x - beads.y*.29,beads.y,dot(beads,float2(.73,.41)));
float3 deltaN = bump - n * dot(n,bump);

