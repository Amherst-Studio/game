// Leaf cards of the old trees: the stock surface, dissolving near the lens (TownLeafCut in TownUrp.hlsl).
TownSurf TownSurface(TownPixel input, bool front, float3 view)
{
    TownLeafCut(input);
    return TownStock(input,front);
}
