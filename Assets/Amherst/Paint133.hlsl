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
// Derivatives stay outside the branches: neighboring pixels may take different ones.
float3 step201 = fwidth(p), turn201 = fwidth(n);
// The moon uses the same directional light at a fraction of the sun's intensity.
float day152 = saturate((_MainLightPosition.y - .15) * 2) * saturate(_MainLightColor.g - .2) * (1 - wet);

if (painted)
{
    // A two-component stock UV can arrive with an implicit w of one.
    UNITY_BRANCH if (Coords.z > 0 || (Coords.w > 0 && Coords.w < .9999))
    {
        float fade201 = smoothstep(.625,1.0,detail);
        UNITY_BRANCH if (fade201 > 0)
        {
            float3 face201 = abs(n);
            bool top201 = face201.y > max(face201.x,face201.z);
            bool end201 = !top201 && face201.z > face201.x;
            float along201 = end201 ? p.x : p.z;
            float across201 = top201 ? p.x : p.y;
            float pixel201 = max(.0001,top201 ? step201.x : step201.y);
            // A slow drift keeps adjacent cuts together as they cross a panel.
            float lane201 = (across201 + .003*sin(11*along201 + 3*across201) + .018*along201)*125;
            float row201 = floor(lane201);
            float4 rand201 = frac((row201+413)*float4(.1031,.11369,.13787,.1099));
            rand201 += dot(rand201,rand201.wzxy + 33.33);
            rand201 = frac((rand201.xxyz+rand201.yzzw)*rand201.zywx);
            float offset201 = abs(frac(lane201)-.25-.5*rand201.x)*.008;
            float radius201 = .0005 + .001*rand201.y;
            float aa201 = .5*pixel201;
            float cut201 = saturate((radius201+aa201-offset201)/pixel201)
                         - saturate((aa201-radius201-offset201)/pixel201);
            // Bunches of cuts with bare paint between them, closer together at the contact.
            float pack201 = frac(sin(floor(row201/7)*78.233)*43758.5453);
            float keep201 = saturate((.6*(rand201.w+pack201)+.35*Coords.w-.915)*4);
            float run201 = along201*(.8+2.2*rand201.z)+rand201.x;
            float taper201 = 1-smoothstep(.08,.46,abs(frac(run201)-.5));
            // Interpolate noise in meters so the edge never traces a mesh triangle.
            float2 q201 = float2(along201,across201)*float2(24,57);
            float2 cell201 = floor(q201);
            float2 u201 = smoothstep(0,1,frac(q201));
            float4 hash201 = frac(dot(cell201,float2(.1031,.13787))+float4(0,.1031,.13787,.24097));
            hash201 = frac(hash201*(hash201+31.7)*19.19);
            float2 rows201 = lerp(hash201.xz,hash201.yw,u201.x);
            float noise201 = lerp(rows201.x,rows201.y,u201.y);
            float rub201 = smoothstep(.045,.58,Coords.w + (noise201-.5)*.32) * saturate(Coords.w*10);
            float depth201 = taper201*(.35+.65*rand201.y)*rub201;
            // Most cuts only haze the clear coat. The deep ones reach the primer.
            float gouge201 = cut201*keep201*smoothstep(.09,.46,depth201)*lerp(.3,1,smoothstep(.4,.75,depth201));
            float bare201 = smoothstep(.78,.95,Coords.w)*smoothstep(.55,.85,depth201);
            // Normal change per meter isolates tight bends from the flat center.
            float curve201 = length(turn201)/max(.0001,length(step201));
            float fold201 = smoothstep(3,10,curve201)*smoothstep(.18,.76,Coords.z);
            float chip201 = fold201*smoothstep(.68,.94,noise201)*smoothstep(.52,.86,grain.a);
            float exposed201 = max(gouge201,chip201)*fade201;
            float3 primer201 = float3(.26,.27,.28)*(.8+.35*noise201);
            color = lerp(color,lerp(primer201,float3(.52,.55,.57),bare201),exposed201);
            OutMetallic = lerp(OutMetallic,bare201,exposed201);
            OutSmoothness *= 1 - fade201*(.24*rub201+.34*max(gouge201,chip201));
        }
    }
    float faded = saturate((.12 - seed) * 17);
    float panel = repair && seed > .87 ? saturate((484-d2)/228) : 0;
    float luma = dot(color,float3(.22,.69,.09));
    // The finish owns the flakes. A solid enamel has only the dielectric reflection.
    float metal = OutMetallic;
    float flake = (grain.b - .5) * detail * metal;
    float3 enamel = lerp(color, luma * .87 + .073, faded * .39);
    enamel = lerp(enamel, color * float3(.78,.86,.95) + .006, panel);
    // Roll off pale finishes without clipping the baked shading between panels.
    float pale152 = saturate((luma - .44) / .56);
    float dark152 = saturate(metal * 12) * (1 - smoothstep(.08,.20,luma)) * day152;
    enamel *= (1 - .34 * pale152) * (1 - .30 * dark152) * (1 + flake * .66);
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
    float coverage = personal ? ClearCoatMask : rally ? 1 : coat.x;
    float gloss = personal ? ClearCoatSmoothness : rally ? .94 : coat.y;
    // Give the direct sun lobe enough width to survive a pixel on curved panels.
    gloss = lerp(gloss,min(gloss,.865),day152);
    OutSmoothness = lerp(OutSmoothness,.77,dark152 * (1-grime));
    OutCoatMask = lerp(coverage,1,wet*.32) * (1 - grime*.88) * (1 - faded*.43);
    OutCoatSmoothness = saturate(lerp(gloss,.985,wet) - faded*.18 - grime*.42 - panel*.025);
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
    else if (r > .68 && max(color.r,max(color.g,color.b)) < .105)
    {
        float ridge = sin(r*202) * saturate(1-abs(r-.85)*8) * detail;
        float rib = saturate(1-abs(r-.86)*17) * detail;
        float groove = rib * sin(atan2(p.y,p.z)*104);
        normal.yz += p.yz * (.42*ridge + .22*groove);
        OutBaseColor = (.02 + .01*saturate(color*12))*(1+.12*ridge+.08*groove);
        OutSmoothness = .23 + wet*.25 + ridge*.06;
        OutMetallic = 0;
    }
    else if (mask.r > .5)
    {
        OutMetallic = max(mask.r,.82);
        OutSmoothness = .74 + .08*wet;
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
    OutSmoothness = .72;
    OutMetallic = .36;
    OutCoatMask = 1;
    OutCoatSmoothness = .98;
    normal.xy += detail * (.035*dish + float2(.008*ribs,0));
}
else if (mask.r > .88 && mask.a > .8)
{
    OutMetallic = 1;
    OutSmoothness = .975;
}
else if (mask.r < .1 && mask.a < .55)
{
    OutSmoothness = clamp(mask.a,.32,.46) + wet*.19;
}
OutNormalWS = TransformObjectToWorldNormal(normal);
if (painted)
{
    // Occlude indirect light below the skyline without dimming the sun glint.
    float reflected152 = reflect(-SafeNormalize(camDelta),OutNormalWS).y;
    float ground152 = 1 - smoothstep(-.055,.085,reflected152);
    OutOcclusion *= 1 - .64 * ground152 * day152;
}
// Detached skins retain the original outward normals and paint on the outside.
if (Paint133State.w > 0 && dot(OutNormalWS,camDelta) < 0)
{
    OutNormalWS = -OutNormalWS;
    OutBaseColor = float3(.055,.062,.069);
    OutMetallic = .72;
    OutSmoothness = .34;
    OutCoatMask = 0;
    OutOcclusion = 1;
    OutEmission = 0;
}

