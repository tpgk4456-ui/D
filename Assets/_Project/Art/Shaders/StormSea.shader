Shader "EyesOnTheLight/StormSea"
{
    Properties
    {
        _DeepColor ("Deep blue green", Color) = (0.008, 0.023, 0.035, 1)
        _CrestColor ("Light through crests", Color) = (0.025, 0.082, 0.095, 1)
        _FoamColor ("Whitecaps", Color) = (0.65, 0.73, 0.74, 1)
        [Normal] _DetailNormalA ("Legacy unused normal 01", 2D) = "bump" {}
        [Normal] _DetailNormalB ("Legacy unused normal 02", 2D) = "bump" {}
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
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ClipBoatInterior(input.positionWS);
                half3 normal=normalize(input.normalWS);
                half3 view=GetWorldSpaceNormalizeViewDir(input.positionWS);
                half band=smoothstep(-0.55,0.0,input.sea.x)*0.35+smoothstep(0.55,1.15,input.sea.x)*0.65;
                half slope=1.0-saturate(normal.y);
                half3 albedo=lerp(_DeepColor.rgb,_CrestColor.rgb,band);
                float flow=sin(input.positionWS.x*0.7+input.positionWS.z*0.23);
                half foam=smoothstep(0.23,0.33,input.sea.y+slope*0.5)*smoothstep(0.78,1.25,input.sea.x)*smoothstep(-0.1,0.3,flow);
                Light light=GetMainLight();
                half rim=pow(1.0-saturate(dot(normal,view)),4.0);
                half3 color=albedo*(0.7+light.color*0.35)+light.color*rim*0.028;
                color=lerp(color,_FoamColor.rgb*(0.68+light.color*0.25),foam);
                return half4(MixFog(color,input.sea.z),1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
