// Keep stations synchronized with HullWaterMask.HalfWidth; only the S1 lake uses this include.
float4x4 _WorldToHull;
float _HullMaskEnabled;
void ClipBoatInterior(float3 positionWS)
{
    float3 p = mul(_WorldToHull, float4(positionWS, 1)).xyz;
    float width = p.z < -5.15 ? lerp(0.08, 0.17, saturate((p.z + 5.25) / 0.1))
        : p.z < -4.38 ? lerp(0.17, 1.01, saturate((p.z + 5.15) / 0.77))
        : p.z < -3.2 ? lerp(1.01, 1.46, saturate((p.z + 4.38) / 1.18))
        : p.z < -1.65 ? lerp(1.46, 1.72, saturate((p.z + 3.2) / 1.55))
        : p.z < 0 ? lerp(1.72, 1.8, saturate((p.z + 1.65) / 1.65))
        : p.z < 1.7 ? lerp(1.8, 1.63, saturate(p.z / 1.7))
        : p.z < 3.25 ? lerp(1.63, 1.26, saturate((p.z - 1.7) / 1.55))
        : p.z < 4.42 ? lerp(1.26, 0.66, saturate((p.z - 3.25) / 1.17))
        : p.z < 5.25 ? lerp(0.66, 0.095, saturate((p.z - 4.42) / 0.83))
        : lerp(0.095, 0.04, saturate((p.z - 5.25) / 0.1));
    // HullWaterMask.HullFloor == -2; deliberately no upper clipping limit.
    if (_HullMaskEnabled > 0.5 && p.z >= -5.25 && p.z <= 5.35 && p.y >= -2)
        clip(abs(p.x) - width);
}
