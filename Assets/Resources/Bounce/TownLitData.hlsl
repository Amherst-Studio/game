// The stock Lit surface, then the world-space bounce (ValleyBounce.hlsl).
#define GetSurfaceAndBuiltinData TownStockSurface
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData
#include "Assets/Resources/Bounce/ValleyBounce.hlsl"

void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    TownStockSurface(input, V, posInput, surfaceData, builtinData);
    ValleyBounceApply(input, surfaceData, builtinData);
}
