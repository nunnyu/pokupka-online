// The sick world effects, used by Lit. WorldLook sets the strengths, 0 turns an effect off.
#ifndef POKUPKA_SICKNESS_INCLUDED
#define POKUPKA_SICKNESS_INCLUDED

float _Veins;
half4 _VeinTint; // what the surface under a vein is multiplied by
half4 _RotColor;
float4 _VeinShape; // width, concentration, pulse speed, rot
float4 _VeinRange; // distance from the middle where veins start, and where they are at full strength
float _Breathing;

static const half3 k_Luma = half3(0.2126, 0.7152, 0.0722);

float Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1) * 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

// Smooth random value from 0 to 1.
float Noise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3 - 2 * f);
    float4 near = float4(Hash(i), Hash(i + float3(1, 0, 0)), Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)));
    float4 far = float4(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)));
    float4 z = lerp(near, far, f.z);
    float2 y = lerp(z.xy, z.zw, f.y);
    return lerp(y.x, y.y, f.x);
}

// Walls and props slowly swell. Only moves what you see, colliders stay put. The ground (y = 0) never moves, so clicks stay accurate.
float3 Breathe(float3 p)
{
    if (_Breathing > 0)
    {
        float breath = sin(_Time.y * 1.6 + dot(p.xz, float2(0.35, 0.27)));
        float fromMiddle = lerp(0.5, 1, smoothstep(2, 16, length(p.xz)));
        float3 direction = float3(Noise(p * 0.7), Noise(p * 0.7 + 17), Noise(p * 0.7 + 43)) * 2 - 1;
        p += direction * breath * 0.35 * fromMiddle * saturate(p.y * 0.8) * _Breathing;
    }
    return p;
}

// Veins that darken the surface under them and patches of rot, both spread with distance from the middle of the world.
half3 ApplyVeins(half3 color, float3 p)
{
    if (_Veins <= 0)
    {
        return color;
    }
    float fromMiddle = length(p.xz);
    float raggedEdge = (Noise(p * 0.35) - 0.5) * min(_VeinRange.y, 9);
    float spread = _Veins * smoothstep(_VeinRange.x, _VeinRange.y, fromMiddle + raggedEdge);

    float3 q = floor(p * 14) / 14; // chunky, like the textures
    q += (Noise(q * 1.3) - 0.5) * 0.9;
    float concentration = _VeinShape.y;
    // Packing veins closer would also make them thinner, so the width scales along to cancel that out.
    float width = min(_VeinShape.x * concentration, 0.95);
    float big = smoothstep(1 - width, 1 - width * 0.5, 1 - abs(Noise(q * 0.75 * concentration) * 2 - 1));
    float small = smoothstep(1 - width, 1 - width * 0.4, 1 - abs(Noise(q * 1.9 * concentration + 40) * 2 - 1));
    // Hard edges, so a vein is solid instead of half see-through.
    float vein = smoothstep(0.4, 0.6, max(big, small) * saturate(spread * 2.2));
    float rot = smoothstep(0.52, 0.7, Noise(q * 0.8 + 90)) * spread * _VeinShape.w;
    // The pulse only ever fades veins out. At speed 0 there is none, so every vein is fully visible.
    float fade = 0.5 + 0.5 * sin(_Time.y * _VeinShape.z - fromMiddle * 0.9);
    vein *= 1 - 0.7 * fade * saturate(_VeinShape.z);

    color = lerp(color, dot(color, k_Luma) * _RotColor.rgb, rot);
    return lerp(color, color * _VeinTint.rgb, vein);
}

#endif
