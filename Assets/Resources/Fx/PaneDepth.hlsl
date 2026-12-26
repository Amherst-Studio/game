#ifndef AMHERST_PANEDEPTH_INCLUDED
#define AMHERST_PANEDEPTH_INCLUDED

// Move only the rendered surface along the sight line. Keep the same silhouette in every pass.
void PaneDepth_float(float3 PositionOS, out float3 Biased)
{
    float3 world = TransformObjectToWorld(PositionOS);
    float3 ray = _WorldSpaceCameraPos - world;
    float distanceToEye = max(length(ray), .05);
    Biased = TransformWorldToObject(world + ray * (min(.006 + .0007 * distanceToEye, .12) / distanceToEye));
}

// A constant fractional shift is affine, so TownRoom can recover the exact
// world point after interpolation, even on long triangles spanning many rooms.
void TownDepth_float(float3 PositionOS, out float3 Biased)
{
    float3 world=TransformObjectToWorld(PositionOS);
    Biased=TransformWorldToObject(lerp(world,_WorldSpaceCameraPos,.001));
}

#endif
