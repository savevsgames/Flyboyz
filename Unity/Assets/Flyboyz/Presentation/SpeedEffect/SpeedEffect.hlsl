#ifndef FLYBOYZ_SPEED_EFFECT_INCLUDED
#define FLYBOYZ_SPEED_EFFECT_INCLUDED

// Works on view rays (x right, y up, z forward, scaled so z is 1). Sliding a ray along the travel direction
// gives the streak that real motion would leave: outward from the vanishing point when he flies ahead,
// straight across when he flies sideways.

#define SHARP_AREAS 4
#define BLUR_SAMPLES 16
#define SPEED_TWO_PI 6.2831853

float4 _SpeedTravel;             // xyz direction of travel in view space, w effect amount from 0 to 1
float4 _SpeedViewSize;           // xy tangent of half the field of view, z tangent per pixel, w seconds
float4 _SpeedSharp[SHARP_AREAS]; // xy centre, z radius that stays sharp, w radius of full effect. w 0 is unused
float4 _SpeedLook;               // x blur length, y line opacity, z share of line slots in use
float4 _SpeedLineColor;
float4 _SpeedInkColor;

float2 RayToUv(float2 ray) { return ray / _SpeedViewSize.xy * 0.5 + 0.5; }

// 0 inside a sharp area, 1 well outside all of them.
float Openness(float2 ray)
{
    float open = 1.0;
    for (int i = 0; i < SHARP_AREAS; i++)
    {
        if (_SpeedSharp[i].w > 0.0)
        {
            open *= smoothstep(_SpeedSharp[i].z, _SpeedSharp[i].w, length(ray - _SpeedSharp[i].xy));
        }
    }
    return open;
}

float SpeedHash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float3 SpeedBlur(float2 ray, float2 pixel, float open)
{
    // Streaks across the screen hide more than streaks toward its edges, so they are shorter.
    float span = 1.6 * _SpeedLook.x * open * _SpeedTravel.w * lerp(0.6, 1.0, abs(_SpeedTravel.z));
    // Shifts the samples a little per pixel, so few of them still read as a smooth smear.
    float jitter = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
    float3 sum = float3(0.0, 0.0, 0.0);
    float total = 0.0;
    for (int i = 0; i < BLUR_SAMPLES; i++)
    {
        float along = (float(i) + jitter) / float(BLUR_SAMPLES) * 2.0 - 1.0;
        float t = along * 0.5 * span;
        float3 moved = float3(ray, 1.0) + _SpeedTravel.xyz * t;
        float2 at = moved.xy / max(moved.z, 0.1);
        float2 uv = RayToUv(at);
        // Sharp areas give almost nothing, so he leaves no ghost in the blur beside him.
        float weight = Openness(at) + 0.001;
        // Fades each streak at both ends. Equal weights turn every floor line into a hard-edged band.
        // The streak is 1.6 times longer to look as strong.
        float bell = 1.0 - along * along;
        weight *= bell * bell;
        weight *= (uv.x >= 0.0 && uv.x <= 1.0 && uv.y >= 0.0 && uv.y <= 1.0) ? 1.0 : 0.0;
        sum += SpeedScene(uv) * weight;
        total += weight;
    }
    return total > 0.0 ? sum / total : SpeedScene(RayToUv(ray));
}

// Returns coverage in x and how much of it is dark ink in y.
float2 SpeedLineLayer(float around, float pixelAround, float edge, float layer, float slots)
{
    float x = around * slots;
    float slot = floor(x);
    float age = _SpeedViewSize.w * 5.0 + SpeedHash(float3(slot, layer, 7.0));
    float life = floor(age);
    float phase = frac(age);
    float3 seed = float3(slot, life, layer);
    if (SpeedHash(seed) > _SpeedLook.z * _SpeedTravel.w)
    {
        return float2(0.0, 0.0);
    }

    // Starts as a point and widens toward the edge of the screen. It slides outward as it ages.
    float tip = lerp(0.35, 0.8, SpeedHash(seed + 11.0)) + phase * 0.35;
    float taper = saturate((edge - tip) / 0.7);
    float halfWidth = lerp(0.08, 0.3, SpeedHash(seed + 23.0)) * taper;
    float centre = lerp(0.35, 0.65, SpeedHash(seed + 37.0));
    float cover = saturate((halfWidth - abs(frac(x) - centre)) / max(pixelAround * slots, 1e-4) + 0.5);
    cover *= step(0.001, taper) * (1.0 - phase * phase);
    return float2(cover, step(SpeedHash(seed + 41.0), 0.3));
}

float4 SpeedEffect(float2 uv, float2 pixel)
{
    float2 ray = (uv * 2.0 - 1.0) * _SpeedViewSize.xy;
    float open = Openness(ray);
    float3 color = SpeedBlur(ray, pixel, open);

    // The angle around the line of travel, so every line points along it.
    float3 travel = _SpeedTravel.xyz;
    float3 helper = abs(travel.y) < 0.8 ? float3(0.0, 1.0, 0.0) : float3(0.0, 0.0, 1.0);
    float3 side = normalize(cross(helper, travel));
    float3 up = cross(travel, side);
    float2 across = float2(dot(float3(ray, 1.0), side), dot(float3(ray, 1.0), up));
    float around = atan2(across.y, across.x) / SPEED_TWO_PI + 0.5;
    float pixelAround = _SpeedViewSize.z / max(length(across), 0.01) / SPEED_TWO_PI;
    float edge = length(uv * 2.0 - 1.0);

    for (int layer = 0; layer < 2; layer++)
    {
        float2 mark = SpeedLineLayer(around, pixelAround, edge, float(layer), layer == 0 ? 72.0 : 130.0);
        float3 paint = lerp(_SpeedLineColor.rgb, _SpeedInkColor.rgb, mark.y);
        color = lerp(color, paint, mark.x * open * _SpeedLook.y * _SpeedTravel.w);
    }
    return float4(color, 1.0);
}

#endif
