Shader "EyesOnTheLight/StormSea"
{
    Properties
    {
        _DeepColor ("Deep blue green", Color) = (0.012, 0.065, 0.085, 1)
        _CrestColor ("Light through crests", Color) = (0.065, 0.28, 0.30, 1)
        _FoamColor ("Whitecaps", Color) = (0.68, 0.82, 0.84, 1)
        [Normal] _DetailNormalA ("Idyllic detail normal 01", 2D) = "bump" {}
        [Normal] _DetailNormalB ("Idyllic detail normal 02", 2D) = "bump" {}
        _DetailScale ("Detail tiling per metre", Float) = 0.17
        _DetailStrength ("Detail normal strength", Range(0, 1)) = 0.24
        _Smoothness ("Specular smoothness", Range(0, 1)) = 0.85
        [HideInInspector] _StormSeaIntensity ("Intensity", Float) = 1
        [HideInInspector] _StormSeaWave0 ("Wave 0", Vector) = (1, 0, 0, 52)
        [HideInInspector] _StormSeaWave1 ("Wave 1", Vector) = (1, 0, 0, 31)
        [HideInInspector] _StormSeaWave2 ("Wave 2", Vector) = (1, 0, 0, 18)
        [HideInInspector] _StormSeaWave3 ("Wave 3", Vector) = (1, 0, 0, 10)
        [HideInInspector] _StormSeaWave4 ("Wave 4", Vector) = (1, 0, 0, 6)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _CrestColor, _FoamColor;
                float4 _StormSeaWave0, _StormSeaWave1, _StormSeaWave2, _StormSeaWave3, _StormSeaWave4;
                float _StormSeaIntensity, _DetailScale;
                half _DetailStrength, _Smoothness;
            CBUFFER_END
            TEXTURE2D(_DetailNormalA); SAMPLER(sampler_DetailNormalA);
            TEXTURE2D(_DetailNormalB); SAMPLER(sampler_DetailNormalB);
            #include "StormSeaWaves.hlsl"
            #include "BoatHullClip.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 sea : TEXCOORD2; // height, compression, fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 normal;
                float height, compression;
                StormSeaSurface(TransformObjectToWorld(input.positionOS.xyz), output.positionWS, normal, height, compression);
                output.normalWS = normal;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.sea = half3(height, compression, ComputeFogFactor(output.positionCS.z));
                return output;
            }
            half FoamNoise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float4 h = frac(sin(float4(dot(cell, float2(127.1, 311.7)),
                    dot(cell + float2(1, 0), float2(127.1, 311.7)),
                    dot(cell + float2(0, 1), float2(127.1, 311.7)),
                    dot(cell + 1, float2(127.1, 311.7)))) * 43758.5453);
                return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipBoatInterior(input.positionWS);
                float time = StormSeaClock();
                float2 uv = input.positionWS.xz * _DetailScale;
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalA, sampler_DetailNormalA,
                    uv + time * float2(0.021, 0.014)), _DetailStrength);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalB, sampler_DetailNormalB,
                    uv * 1.73 + time * float2(-0.018, 0.026)), _DetailStrength);
                half3 normal = normalize(input.normalWS);
                half3 tangent = normalize(half3(normal.y, -normal.x, 0));
                half3 bitangent = cross(tangent, normal);
                half2 detail = (a.xy + b.xy) * 0.5;
                normal = normalize(normal + tangent * detail.x + bitangent * detail.y);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(normal, view)), 5.0);
                half crest = smoothstep(-0.4, 1.4, input.sea.x);
                half3 albedo = lerp(_DeepColor.rgb, _CrestColor.rgb, crest);
                half noise = FoamNoise(input.positionWS.xz * 1.6 + time * float2(-0.14, 0.1));
                half slope = 1.0 - saturate(input.normalWS.y);
                half foam = smoothstep(0.16, 0.37, input.sea.y + slope * 0.7)
                    * smoothstep(0.25, 1.1, input.sea.x) * smoothstep(0.25, 0.68, noise);
                albedo = lerp(albedo, _FoamColor.rgb, foam);
                Light light = GetMainLight(); // StormLightning flashes this same directional light.
                half ndl = saturate(dot(normal, light.direction));
                half3 halfDirection = SafeNormalize(light.direction + view);
                half exponent = exp2(4.0 + _Smoothness * 7.0);
                half specular = pow(saturate(dot(normal, halfDirection)), exponent) * (1.0 - foam * 0.8);
                half3 sky = half3(0.08, 0.15, 0.22) + SampleSH(normal);
                half3 color = albedo * (SampleSH(normal) + 0.10 + light.color * (0.2 + ndl * 0.8));
                color += sky * fresnel * (1.0 - foam * 0.7);
                color += light.color * specular * (0.25 + fresnel * 2.0);
                return half4(MixFog(color, input.sea.z), 1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
