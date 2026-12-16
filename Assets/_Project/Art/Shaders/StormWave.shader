Shader "EyesOnTheLight/StormWave"
{
    Properties
    {
        _DeepColor ("Deep blue green", Color) = (0.008, 0.023, 0.035, 1)
        _CrestColor ("Light through crests", Color) = (0.025, 0.082, 0.095, 1)
        _FoamColor ("Whitecaps", Color) = (0.65, 0.73, 0.74, 1)
        [Normal] _DetailNormalA ("Legacy unused normal 01", 2D) = "bump" {}
        [Normal] _DetailNormalB ("Legacy unused normal 02", 2D) = "bump" {}
        _DetailScale ("Detail tiling per metre", Float) = 0.17
        _DetailStrength ("Detail normal strength", Range(0, 1)) = 0.10
        _Smoothness ("Specular smoothness", Range(0, 1)) = 0.85
        _FoamAmount ("Crest foam", Range(0, 1)) = 0.85
        _WobbleAmplitude ("Surface wobble (metres)", Range(0, 0.012)) = 0.012
        _RollAmplitude ("Lip roll (metres)", Range(0, 0.009)) = 0.009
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
                half _DetailStrength, _Smoothness, _FoamAmount, _WobbleAmplitude, _RollAmplitude;
            CBUFFER_END
            TEXTURE2D(_DetailNormalA); SAMPLER(sampler_DetailNormalA);
            TEXTURE2D(_DetailNormalB); SAMPLER(sampler_DetailNormalB);
            #include "StormSeaWaves.hlsl"
            float4 _SeaHeights;
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 sea : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half3 tangentWS : TEXCOORD4;
                half2 water : TEXCOORD5;
                half4 seaSurface : TEXCOORD6;
                half compression : TEXCOORD7;
                half crestHeight : TEXCOORD8;
                float foamX : TEXCOORD9; // metres along the wave times the authored pattern scale
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float time = StormSeaClock();
                float3 p = input.positionOS.xyz;
                float attachment = input.color.r;
                float height = input.uv.x < 0.5 ? lerp(_SeaHeights.x, _SeaHeights.y, input.uv.x * 2.0)
                    : lerp(_SeaHeights.y, _SeaHeights.z, input.uv.x * 2.0 - 1.0);
                float3 world = TransformObjectToWorld(p), rest = world;
                float3 seaPosition, seaNormal;
                float seaHeight, compression;
                // Match the sea at this actual XZ, including the broad back, rather than only at the root.
                // Inversion is per vertex; the fragment shader receives interpolated sea lighting data.
                for (int iteration = 0; iteration < 4; iteration++)
                {
                    StormSeaSurface(rest, seaPosition, seaNormal, seaHeight, compression);
                    rest.xz += world.xz - seaPosition.xz;
                }
                StormSeaSurface(rest, seaPosition, seaNormal, seaHeight, compression);
                // The CPU samples retain a fallback when there is no active spectrum (asset preview).
                height = _StormSeaWave0.z > 0 ? seaHeight + _SeaHeights.w - TransformObjectToWorld(float3(0,0,0)).y : height;
                p.y += height * attachment;
                // Pin the duck bottom and z extrema. The curl rolls gently inside its judged footprint.
                p.y += _WobbleAmplitude * input.color.b * sin(p.x * 1.3 + time * 1.6);
                p.z += _RollAmplitude * input.color.b * saturate((0.4 - abs(p.z)) / 0.05) * sin(time * 0.8 + p.x * 0.9);
                output.positionWS = TransformObjectToWorld(p);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                output.uv = input.uv;
                output.water = input.color.ga;
                output.seaSurface = half4(seaNormal, seaHeight);
                output.compression = compression;
                output.crestHeight = input.color.b;
                output.foamX = input.positionOS.x * input.color.g;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.sea = half3(output.positionWS.y - (height + TransformObjectToWorld(float3(0, 0, 0)).y),
                    attachment, ComputeFogFactor(output.positionCS.z));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal=normalize(input.normalWS);
                half3 view=GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Lifted above the near-black sea so that the hazard reads without lightning.
                half3 body=lerp(_DeepColor.rgb*1.5,_CrestColor.rgb*1.7,input.crestHeight);
                // Foam and flow lines are drawn per pixel from metres along the wave (q) and the profile
                // coordinate t: crest 0.29, lip tip 0.47, roof 0.65, foot 1. Mirrors build_08c_waves_v3.py.
                float q=input.foamX, t=input.uv.y;
                float scallop=abs(sin(q*3.1+0.6*sin(q*1.3))), small=abs(sin(q*7.3+1.0+0.5*sin(q*2.1)));
                float finger=pow(1.0-scallop,1.6)*(0.55+0.45*sin(q*1.7+0.4)), smallFinger=(1.0-small)*(1.0-small);
                float w=max(fwidth(t),0.0015);
                half cap=smoothstep(-w,w,t-(0.235-0.035*scallop-0.012*small))
                    *smoothstep(-w,w,(0.345+0.10*finger+0.035*smallFinger)-t);
                half lipEdge=smoothstep(-w,w,t-(0.452-0.022*(1.0-scallop)))*smoothstep(-w,w,0.50-t);
                float above=input.sea.x, aw=max(fwidth(above),0.01);
                half foot=1.0-smoothstep(-aw,aw,above-(0.07+0.05*sin(q*5.0+sin(q*2.0)+StormSeaClock()*1.5)));
                half foam=max(max(cap,lipEdge),foot)*_FoamAmount;
                half stripe=smoothstep(0.80,0.93,cos(q*9.0+1.2*sin(q*2.2)+t*2.0))*smoothstep(0.30,0.36,t)*(1.0-smoothstep(0.93,0.99,t));
                body=lerp(body,_CrestColor.rgb*2.6,stripe*0.6);
                Light light=GetMainLight();
                half shapeLight=0.62+0.38*saturate(dot(normal,normalize(half3(-0.3,0.8,-0.5))));
                half3 color=body*(0.7+light.color*0.35)*shapeLight;
                color+=light.color*pow(1.0-abs(dot(normal,view)),4.0)*0.035;
                color=lerp(color,_FoamColor.rgb*(0.78+light.color*0.22)*shapeLight,foam);
                return half4(MixFog(color,input.sea.z),1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
