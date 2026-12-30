#include "Assets/Amherst/Paint133Common.hlsl"

bool personal = Paint133Kind == 2;
bool sheet = Paint133Kind == 1;
bool rally = Paint133Kind == 4;
bool lamp = Paint133Kind == 3;
bool wheel = width < 0 || Coords.x < -.5;
bool repair = Coords.x * BaseMap.texelSize.z < -.48;
float2 uv = float2(abs(Coords.x),Coords.y);
float3 color = SAMPLE_TEXTURE2D(BaseMap.tex,BaseMap.samplerstate,uv).rgb * BaseColor.rgb;
float4 mask = SAMPLE_TEXTURE2D(MetallicGlossMap.tex,MetallicGlossMap.samplerstate,uv);
float2 coat = SAMPLE_TEXTURE2D(ClearCoatMap.tex,ClearCoatMap.samplerstate,uv).rg;
float3 bulb = SAMPLE_TEXTURE2D(EmissionMap.tex,EmissionMap.samplerstate,uv).rgb;
float cell = uv.x * BaseMap.texelSize.z;
bool painted = !wheel && (personal || (!sheet && !lamp && cell < 3));
OutBaseColor = color;
OutMetallic = (personal || lamp) ? Metallic : mask.r;
OutOcclusion = personal ? SAMPLE_TEXTURE2D(OcclusionMap.tex,OcclusionMap.samplerstate,uv).g : lamp ? 1 : mask.g;
OutSmoothness = Smoothness * ((personal || lamp) ? 1 : mask.a);
OutCoatMask = 0;
OutCoatSmoothness = .92;
OutEmission = (lamp ? float3(1,1,1) : bulb) * EmissionColor.rgb;
float3 normal = n;

if (painted)
{
    // Broad differences survive the mip where individual flakes disappear.
    float batch = frac(seed * 7.1 + width * 5.2 + Paint133Shape.z * 1.9);
    float faded = saturate((.12 - seed) * 17);
    float panel = repair && seed > .87 ? saturate((484-d2)/228) : 0;
    float luma = dot(color,float3(.22,.69,.09));
    float metal = max(OutMetallic, (.06 + .19 * batch) * saturate(luma*4));
    float flake = (grain.b - .5) * detail * (.11 + metal);
    float3 enamel = lerp(color, luma * .87 + .073, faded * .39);
    enamel = lerp(enamel, color * float3(.78,.86,.95) + .006, panel);
    enamel *= 1 + flake * .66;
    float side = saturate((abs(p.x)/width - .48) * 2.6);
    float rear = saturate((-p.z / halfLength - .62) * 3.6);
    float axle = p.z > Paint133Shape.z - 1.15 ? Paint133Shape.z : Paint133Shape.w;
    float wake = saturate(1 - abs(p.z - axle + .51) * 1.62) * side;
    float low = saturate(1.24 - p.y * (1.62 / max(.86,Paint133State.z)));
    float height = low + wake * saturate(1.2 - p.y) + rear * saturate(1.48 - p.y) * .48;
    float dust = film.x * saturate(height + .045);
    float mottling = SAMPLE_TEXTURE2D(Paint133Grain.tex,Paint133Grain.samplerstate,grainUV * .095).a;
    float spray = saturate(.93 + (mottling - .5)*1.15 + (grain.a - .5)*detail*1.45);
    float grime = saturate(dust * spray * 1.23);
    float3 soil = lerp(float3(.24,.187,.129),float3(.105,.068,.039),saturate(film.x*.65 + wet*.64));
    OutBaseColor = lerp(enamel,soil,grime) * (1 - wet * low * .32);
    OutMetallic = saturate(metal * (1 + flake - faded*.36) * (1-grime));
    OutSmoothness = saturate(OutSmoothness + flake * .24 + wet * .12 - grime * .22);
    float coverage = personal ? ClearCoatMask : rally ? .78 : coat.x;
    float gloss = personal ? ClearCoatSmoothness : rally ? .91 : coat.y;
    OutCoatMask = saturate(coverage * (1 - grime*.85 - faded*.52) * (.86 + .23*batch) + wet*.19);
    OutCoatSmoothness = saturate(gloss - .09 * batch - faded*.23 - grime*.31 + panel*.05 + wet*.065);
    // The flake scatters the highlight even in paint too dark to show a color change.
    float3 facet = float3(grain.ba-.5,grain.b-grain.a);
    normal += deltaN * .39 + (facet - n*dot(n,facet)) * (.024*metal*detail);
}
else if (wheel)
{
    float r = length(p.yz) / (width < 0 ? max(.1,halfLength) : .34);
    if (Coords.x < 0)
    {
        // Brushed annulus inside the rim, with a recessed hub.
        float ring = smoothstep(.24,.29,r) * (1-smoothstep(.47,.49,r));
        float steel = .065 + ring*(.22 + detail*(.026*sin(325*r) + .035*(grain.b-.5)));
        OutBaseColor = steel * float3(1,.98,.95);
        OutOcclusion = .66;
        OutMetallic = .75;
        OutSmoothness = .42 + .17*ring;
        OutEmission = 0;
    }
    else if (r > .68 && n.x > .12 && max(color.r,max(color.g,color.b)) < .105)
    {
        float ridge = sin(r*202) * saturate(1-abs(r-.85)*8) * detail;
        float rib = saturate(1-abs(r-.86)*17) * detail;
        float groove = rib * sin(atan2(p.y,p.z)*104);
        normal.yz += p.yz * (.42*ridge + .22*groove);
        OutBaseColor = color*(1+.18*ridge+.11*groove) + .004;
        OutSmoothness = .29 + wet*.25 + ridge*.06;
        OutMetallic = 0;
    }
}
else if (lamp || (sheet ? max(bulb.r,max(bulb.g,bulb.b))>.008 : cell > BaseMap.texelSize.z-3))
{
    // Lens ribs interrupt the reflector, leaving the existing lamp switch in charge.
    float2 dish = frac(float2(abs(p.x)*7,p.y*8)+.5)-.5;
    float bowl = lerp(.54,saturate(1-3.7*dot(dish,dish)),saturate((900-d2)/650));
    float ribs = sin(p.x*241) * detail;
    OutBaseColor = color * (.64 + .51*bowl + .11*ribs);
    OutEmission *= .74 + .45*bowl + .1*ribs;
    OutSmoothness = .64;
    OutMetallic = .56;
    OutCoatMask = .94;
    OutCoatSmoothness = .965;
    normal.xy += detail * (.24*dish + float2(.038*ribs,0));
}
OutNormalWS = TransformObjectToWorldNormal(normal);

