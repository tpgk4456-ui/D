Shader "EyesOnTheLight/StormWave"
{
    Properties
    {
        _DeepColor ("Deep blue green", Color) = (0.012, 0.065, 0.085, 1)
        _CrestColor ("Light through crests", Color) = (0.065, 0.28, 0.30, 1)
        _FoamColor ("Whitecaps", Color) = (0.68, 0.82, 0.84, 1)
        [Normal] _DetailNormalA ("Idyllic detail normal 01", 2D) = "bump" {}
        [Normal] _DetailNormalB ("Idyllic detail normal 02", 2D) = "bump" {}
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
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.sea = half3(output.positionWS.y - (height + TransformObjectToWorld(float3(0, 0, 0)).y),
                    attachment, ComputeFogFactor(output.positionCS.z));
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
            // The identical scrolling normal layers and lighting terms used by StormSea.
            half2 SeaRipples(float2 uv, float time)
            {
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalA, sampler_DetailNormalA,
                    uv + time * float2(0.021, 0.014)), _DetailStrength);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalB, sampler_DetailNormalB,
                    uv * 1.73 + time * float2(-0.018, 0.026)), _DetailStrength);
                return (a.xy + b.xy) * 0.5;
            }
            half3 WaterLighting(half3 albedo, half3 normal, half3 view, half foam, Light light)
            {
                half fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(normal, view)), 5.0);
                half ndl = saturate(dot(normal, light.direction));
                half3 halfDirection = SafeNormalize(light.direction + view);
                half exponent = exp2(4.0 + _Smoothness * 7.0);
                half specular = pow(saturate(dot(normal, halfDirection)), exponent) * (1.0 - foam * 0.8);
                half3 sky = half3(0.08, 0.15, 0.22) + SampleSH(normal);
                half3 color = albedo * (SampleSH(normal) + 0.10 + light.color * (0.2 + ndl * 0.8));
                color += sky * fresnel * (1.0 - foam * 0.7);
                color += light.color * specular * (0.25 + fresnel * 2.0);
                return color;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float time = StormSeaClock();
                half3 seaNormal = normalize(input.seaSurface.xyz);
                half seaHeight = input.seaSurface.w;
                half contact = 1.0 - smoothstep(0.08, 0.65, abs(input.sea.x));
                half3 geometricNormal = normalize(input.normalWS);
                // Unfold vertical faces into the same world-scale ripple field, avoiding
                // the stretched columns produced by projecting XZ onto a steep sheet.
                float steep = 1.0 - abs(geometricNormal.y);
                half2 seaDetail = SeaRipples(input.positionWS.xz * _DetailScale, time);
                float2 faceUV = float2(dot(input.positionWS.xz, normalize(input.tangentWS.xz)), input.positionWS.y);
                half2 faceDetail = SeaRipples(faceUV * _DetailScale, time);
                half2 detail = lerp(seaDetail, faceDetail, steep * steep * (1.0 - contact));
                half3 seaTangent = normalize(half3(seaNormal.y, -seaNormal.x, 0));
                half3 seaDetailNormal = normalize(seaNormal + seaTangent * detail.x
                    + cross(seaTangent, seaNormal) * detail.y);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 normal = normalize(lerp(input.normalWS, seaNormal, contact));
                normal *= dot(normal, view) < 0 ? -1 : 1;
                half3 tangent = normalize(lerp(input.tangentWS, seaTangent, contact));
                normal = normalize(normal + tangent * detail.x + cross(tangent, normal) * detail.y);

                half crest = smoothstep(-0.4, 1.4, seaHeight);
                half thin = input.water.y * (1.0 - contact);
                half3 albedo = lerp(_DeepColor.rgb, _CrestColor.rgb, crest);
                Light light = GetMainLight();
                // Use the sea's exact lighting equation and world-scale ripple field.
                // A lifted sheet retains the surrounding water's reflection normal while
                // its bend introduces the curl's moving glossy highlights.
                float3 seaPoint = input.positionWS - float3(0, input.sea.x, 0);
                half3 seaView = GetWorldSpaceNormalizeViewDir(seaPoint);
                half3 reflectionBase = normalize(lerp(half3(0, 1, 0), seaNormal, .07)
                    + normal * .025 * (1.0 - contact));
                half3 reflectionNormal = normalize(reflectionBase + seaTangent * detail.x
                    + cross(seaTangent, reflectionBase) * detail.y);
                half3 color = WaterLighting(albedo, reflectionNormal, seaView, 0, light);
                // Keep the curved sheet in the sea's exposure range, retaining ripple
                // contrast rather than clamping every shaded pixel to a white floor.
                color *= lerp(1.075, 1.0, contact);
                // The curl's true normal supplies the same tight directional highlight
                // as StormSea, in addition to the surrounding water's sky reflection.
                half faceFresnel = .04 + .96 * pow(1.0 - saturate(dot(normal, view)), 5.0);
                half faceSpecular = pow(saturate(dot(normal, SafeNormalize(light.direction + view))),
                    exp2(4.0 + _Smoothness * 7.0));
                color += light.color * faceSpecular * (.25 + faceFresnel * 2.0) * (1.0 - contact);
                half upper = smoothstep(.45, .95, input.water.y) * (1.0 - contact);
                color *= lerp(half3(1, 1, 1), half3(.82, 1.04, .95), .5 * (1.0 - contact));
                // Only the very thin returning lip transmits a little storm teal light.
                half transmission = upper * .025 * pow(1.0 - abs(dot(normal, view)), 2.0);
                color += half3(.025, .13, .12) * transmission;

                // Profile UV: crest at 24/96, returning tip at 48/96. The old broad
                // vertex foam channel also covered the outer roll; do not use it as a mask.
                half grain = FoamNoise(float2(input.uv.x * 620, input.uv.y * 420) + time * float2(-.25, .18));
                half broken = smoothstep(.32, .58, grain);
                float crestWidth = max(.0045, fwidth(input.uv.y));
                float tipWidth = max(.0065, fwidth(input.uv.y));
                half ridgeEdge = 1.0 - smoothstep(crestWidth * .3, crestWidth, abs(input.uv.y - .25));
                half tipEdge = 1.0 - smoothstep(tipWidth * .3, tipWidth, abs(input.uv.y - .5));
                // The ridge UV also crosses the tapered shoulders. Foam there formed
                // the diagonal dashed "seam"; require a high, upward crest instead.
                half ridge = ridgeEdge * smoothstep(.94, .985, input.crestHeight)
                    * smoothstep(.90, .98, geometricNormal.y);
                half lip = tipEdge * smoothstep(.70, .95, input.water.y)
                    * smoothstep(.35, .65, input.crestHeight);
                half lipFoam = (ridge + lip * .6) * broken * input.water.x * _FoamAmount;
                half shoreNoise = FoamNoise(input.positionWS.xz * 1.6 + time * float2(-.14, .1));
                half waterline = (1.0 - smoothstep(.04, .22, abs(input.sea.x))) * input.sea.y
                    * smoothstep(.64, .84, FoamNoise(input.positionWS.xz * 15 + time * .15)) * .28;
                half seaFoam = smoothstep(.16, .37, input.compression + (1.0 - saturate(seaNormal.y)) * .7)
                    * smoothstep(.25, 1.1, seaHeight) * smoothstep(.25, .68, shoreNoise);
                half foam = saturate(lipFoam + waterline);
                // Sea whitecaps are inherited only at the join, never across the back slope.
                half3 join = WaterLighting(lerp(albedo, _FoamColor.rgb, seaFoam), seaDetailNormal, seaView, seaFoam, light);
                color = lerp(color, join, contact);
                if (input.uv.y < 0) foam = 1; // Existing spray mesh, unchanged.
                half3 foamLit = lerp(_FoamColor.rgb, half3(1, 1, 1), .35) * (SampleSH(seaNormal) + .1 + light.color * .85);
                color = lerp(color, max(color, foamLit), foam);
                return half4(MixFog(color, input.sea.z), 1);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
