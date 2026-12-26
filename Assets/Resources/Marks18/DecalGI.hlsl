#ifndef AMHERST_DECAL_GI_INCLUDED
#define AMHERST_DECAL_GI_INCLUDED
// URP 17.7: with bounced light on (_SCREEN_SPACE_IRRADIANCE) ShaderPassDecal.hlsl reads SAMPLE_GI, which asks
// IsSurfaceTypeTransparent(), but the decal pass does not include the file that defines it, so the pass does not compile.
// A mark lies on the opaque ground, and the bounced light stored for its pixel is the light of that ground: not transparent.
// Take this node out when Unity defines the function for decals.
#if defined(_SCREEN_SPACE_IRRADIANCE) && !defined(UNIVERSAL_SURFACE_TYPE_TRANSPARENT_INCLUDED)
bool IsSurfaceTypeTransparent(){return false;}
#endif
void DecalGI_float(float Alpha,out float Out){Out=Alpha;}
void DecalGI_half(half Alpha,out half Out){Out=Alpha;}
#endif
