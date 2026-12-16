// Radial sampling adapted from Edward Diconi's MIT UnityURP-RadialBlurShader (2026),
// with original credits to Nithink / G2 Studios. See Assets/ThirdParty/RadialBlur/LICENSE.
// Drop and trail construction below is original project code, written from scratch.
Shader "EyesOnTheLight/StormLens"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "StormLens"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Blit.hlsl supplies UNITY_VERTEX_INPUT_INSTANCE_ID, UNITY_VERTEX_OUTPUT_STEREO,
            // UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO and TEXTURE2D_X(_BlitTexture).
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            float4 _StormLens; // rain, rush, deterministic time, blur samples
            float2 Hash(float2 p)
            { return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3)))) * 43758.5453); }
            // One layer of sparse drops. Most cells stay empty and every drop moves to a new random place
            // after it dries, so no rows or columns form. Returns uv offset (xy), light (z).
            float3 Drops(float2 uv, float aspect, float2 cells, float density, float2 size, float rate, float slideAmount, float salt, float edge)
            {
                float2 grid = uv * float2(cells.x * aspect, cells.y) + salt * 7.31;
                float2 cell = floor(grid), local = frac(grid);
                float2 seed = Hash(cell + salt);
                float clock = _StormLens.z * rate * (0.6 + seed.y) + seed.x * 41.0;
                float age = frac(clock);
                float2 a = Hash(cell + floor(clock) * 3.17 + salt * 1.7), b = Hash(a * 91.7 + salt);
                if (a.x > density * lerp(0.25, 1.0, edge)) return 0;
                // Work in units of the cell width so drops stay round in tall cells.
                float tall = cells.x / cells.y;
                float r = lerp(size.x, size.y, b.x * b.x);
                float slide = slideAmount * step(0.45, b.y) * smoothstep(0.45, 0.95, age) * (tall * 0.5);
                float2 centre = float2(lerp(r, 1.0 - r, a.y), lerp(tall * 0.5 + r, tall - r, frac(b.y * 7.7)));
                if (slideAmount <= 0.0) centre.y = lerp(r, tall - r, frac(b.y * 7.7));
                float2 p = float2(local.x, local.y * tall);
                float2 d = (p - centre + float2(0, slide)) / r;
                d.x *= 1.0 + 0.18 * sin(a.y * 40.0 + d.y * 1.5); // uneven, not a perfect disc
                d.y *= d.y > 0 ? 0.82 : 1.0;
                float life = smoothstep(0.0, 0.06, age) * (1.0 - smoothstep(0.88, 1.0, age));
                float dist = length(d), body = (1.0 - smoothstep(0.82, 1.0, dist)) * life;
                // A drop is a tiny lens: it shows the scene upside down and magnified.
                float2 toUv = r / float2(cells.x * aspect, cells.x);
                float3 result = float3(-d * toUv * 5.0 * body, 0);
                float glint = 1.0 - smoothstep(0.10, 0.34, length(d - float2(-0.36, 0.42)));
                float lowerGlow = smoothstep(0.45, 0.95, dist) * saturate(-d.y) * 0.35;
                float darkRim = smoothstep(0.62, 1.0, dist) * saturate(d.y + 0.35) * 0.22;
                result.z = body * (glint * 0.75 + lowerGlow - darkRim);
                float2 t = p - centre;
                float trail = (1.0 - smoothstep(r * 0.12, r * 0.34, abs(t.x))) * step(-slide, t.y) * step(t.y, 0.0)
                    * saturate((t.y + slide) > 0 ? 1.0 - (t.y + slide) / max(slide, 0.001) : 0) * life * step(0.001, slide);
                result.x += trail * t.x * 0.02; result.z += trail * 0.07;
                return result;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 centred = uv - 0.5;
                float aspect = _ScreenParams.x / max(1.0, _ScreenParams.y);
                float radius = length(centred * float2(aspect,1));
                float edge = smoothstep(0.22,0.68,radius);
                // Screen UV only: both eyes get exactly the same drops, seed and clock.
                float visibility = _StormLens.x * lerp(0.35,1.0,edge);
                float3 drops = Drops(uv,aspect,float2(30,30),0.15,float2(0.10,0.24),0.11,0.0,3.0,edge)
                    + Drops(uv,aspect,float2(9,4.5),0.22,float2(0.10,0.21),0.10,1.0,11.0,edge);
                float2 sampleUV = saturate(uv + drops.xy * visibility);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,sampleUV);
                // Jittered radial samples: thin bright rain smears instead of splitting into parallel copies.
                float blur = _StormLens.y * edge * 0.038;
                [branch] if (_StormLens.y > 0.0001)
                {
                    float jitter = InterleavedGradientNoise(uv * _ScreenParams.xy, 0);
                    int count = (int)clamp(_StormLens.w, 1.0, 8.0);
                    half3 sum = 0;
                    [loop] for (int i=0;i<count;i++)
                        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,
                            saturate(sampleUV-centred*(blur*((i+jitter)/count))),0).rgb;
                    color.rgb = sum / count;
                }
                float angle = atan2(centred.y,centred.x);
                float streak = pow(saturate(sin(angle*93.0+sin(angle*17.0)*4.0)),28.0)
                    * smoothstep(0.42,0.76,radius) * (0.5+0.5*sin(radius*62.0-_StormLens.z*23.0));
                color.rgb += half3(0.19,0.25,0.29) * streak * _StormLens.y * 0.2;
                // Water catches sky light; scaled by the scene so it never glows in the dark.
                color.rgb = max(0, color.rgb + drops.z * visibility * (0.16 + color.rgb * 0.9));
                return color;
            }
            ENDHLSL
        }
    }
}
