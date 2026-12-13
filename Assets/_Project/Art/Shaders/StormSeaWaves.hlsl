#ifndef EYES_STORM_SEA_WAVES_INCLUDED
#define EYES_STORM_SEA_WAVES_INCLUDED
// Spectrum/intensity are supplied by StormSea.cs in UnityPerMaterial.
// Globals follow the moving boat/rig. A negative override uses Unity's time.
float4 _StormSeaCalm; // world x,z, fully calm radius, minimum amplitude fraction
float _StormSeaCalmOuterRadius; // full storm beyond this XZ distance; zero inner radius disables shelter
float _StormSeaTime;

float StormSeaClock() { return _StormSeaTime >= 0.0 ? _StormSeaTime : _Time.y; }

void StormSeaWave(float4 wave, float2 restXZ, float time,
    inout float3 offset, inout float3 dx, inout float3 dz)
{
    float k = 6.28318530718 / wave.w;
    float phase = k * dot(wave.xy, restXZ) - sqrt(9.81 * k) * time;
    float s, c;
    sincos(phase, s, c);
    float a = wave.z / k;
    offset += float3(wave.x * a * c, a * s, wave.y * a * c);
    float3 derivative = float3(-wave.x * wave.z * s, wave.z * c, -wave.y * wave.z * s);
    dx += derivative * wave.x;
    dz += derivative * wave.y;
}

void StormSeaSurface(float3 restWS, out float3 positionWS, out float3 normalWS,
    out float height, out float compression)
{
    float3 offset = 0, dx = 0, dz = 0;
    float time = StormSeaClock();
    StormSeaWave(_StormSeaWave0, restWS.xz, time, offset, dx, dz);
    StormSeaWave(_StormSeaWave1, restWS.xz, time, offset, dx, dz);
    StormSeaWave(_StormSeaWave2, restWS.xz, time, offset, dx, dz);
    StormSeaWave(_StormSeaWave3, restWS.xz, time, offset, dx, dz);
    StormSeaWave(_StormSeaWave4, restWS.xz, time, offset, dx, dz);
    float scale = _StormSeaIntensity;
    float2 gradient = 0;
    if (_StormSeaCalm.z > 0.0)
    {
        float2 delta = restWS.xz - _StormSeaCalm.xy;
        float distance = length(delta);
        float falloff = max(0.001, _StormSeaCalmOuterRadius - _StormSeaCalm.z);
        float t = saturate((distance - _StormSeaCalm.z) / falloff);
        scale *= lerp(_StormSeaCalm.w, 1.0, t * t * (3.0 - 2.0 * t));
        gradient = delta / max(distance, 0.0001) *
            (_StormSeaIntensity * (1.0 - _StormSeaCalm.w) * 6.0 * t * (1.0 - t) / falloff);
    }
    positionWS = restWS + offset * scale;
    float3 tangentX = float3(1, 0, 0) + dx * scale + offset * gradient.x;
    float3 tangentZ = float3(0, 0, 1) + dz * scale + offset * gradient.y;
    normalWS = normalize(cross(tangentZ, tangentX));
    height = offset.y * scale;
    compression = saturate(1.0 - (tangentX.x * tangentZ.z - tangentZ.x * tangentX.z));
}
#endif
