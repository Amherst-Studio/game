// Leaves and bark of the new plants. Vertex colour (sqrt stored, ambient occlusion already in it) times a tint
// from the place; neighbouring levels of detail dissolve into each other in a screen-space dither; and, as with
// the old leaves, what crowds the lens or hides the walking character dissolves too (TownLeafCut in TownUrp.hlsl).
void TownBend(inout TownMesh input)
{
    float3 origin = TransformObjectToWorld(float3(0, 0, 0));
    float2 at = floor(origin.xz * 4.0);
    float tint = lerp(0.85, 1.1, frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5453)) * (1.0 + _Flora13Lift);
    input.color.rgb = input.color.rgb * input.color.rgb * tint;
    // Alpha carries the dissolve: positive while coming in, negative while going out, 1 when whole.
    float d = length(origin - GetCameraPositionWS()), keep = 1.0;
    // The coming level fills in before the switch distance and the old one leaves after it, so that one of the two
    // is always whole and the crown never thins to a speckle.
    if (_Flora13Band.x > 0) keep = saturate((d - _Flora13Band.x) / max(_Flora13Band.z, 0.01) + 1.0);
    if (_Flora13Band.y > 0)
    {
        float gone = saturate((d - _Flora13Band.y) / max(_Flora13Band.w, 0.01));
        if (gone > 0) keep = -max(gone, 0.001);
    }
    input.color.a = keep;
}

TownSurf TownSurface(TownPixel input, bool front, float3 view)
{
    // One still pattern in every pass, so that the depth passes and the lit pass keep the same pixels.
    float fade = input.color.a;
    if (fade < 0.999)
    {
        float n = InterleavedGradientNoise(input.positionCS.xy, 0);
        clip(fade >= 0 ? fade - n - 0.0001 : n + fade);
    }
    TownLeafCut(input);
    TownSurf s = TownStock(input, front);
    s.albedo *= input.color.rgb;
    float light = dot(s.albedo, float3(0.2126, 0.7152, 0.0722)), room = _Flora13Ceil.y - _Flora13Ceil.x;
    if (room > 0 && light > _Flora13Ceil.x)
        s.albedo *= (_Flora13Ceil.x + room * (1.0 - exp(-(light - _Flora13Ceil.x) / room))) / light;
    s.mirror *= _Flora13Ceil.z;
#if defined(TOWN_FORWARD)
    // A card seen from the side its normal points away from would mirror the low sun at full strength and turn
    // near white. Lean the normal to the viewer: against the sun it is then simply a backlit leaf.
    float facing = dot(s.normal, view);
    if (facing < _Flora13Ceil.w)
        s.normal = normalize(s.normal + view * (_Flora13Ceil.w - facing));
#endif
    return s;
}
