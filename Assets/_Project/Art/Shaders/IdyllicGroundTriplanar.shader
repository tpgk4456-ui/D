// S0 ground has vertex colours but no reliable UVs or tangents. All projections,
// including normal-map detail, use world space and work with XR single-pass instancing.
Shader "EyesOnTheLight/IdyllicGroundTriplanar"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _TextureScale ("Repeats Per World Metre", Float) = 0.2
        _NormalStrength ("Normal Strength", Range(0,1)) = 0.6
        [Enum(Terrain,0,Beach,1,Rock,2,Dirt,3)] _SurfaceMode ("Ground Surface", Float) = 0
        _BlendNoiseScale ("Blend Noise Repeats Per Metre", Float) = 0.035
        _FlatShadingStrength ("Geometric Lighting Strength", Range(0,1)) = 0.25
        _VertexTintStrength ("Vertex Brightness Tint", Range(0,0.05)) = 0.025
        _SandAlbedo ("Sand Albedo", 2D) = "white" {}
        [Normal] _SandNormal ("Sand Normal", 2D) = "bump" {}
        _GrassAlbedo ("Grass Albedo", 2D) = "white" {}
        [Normal] _GrassNormal ("Grass Normal", 2D) = "bump" {}
        _ForestAlbedo ("Forest Albedo", 2D) = "white" {}
        [Normal] _ForestNormal ("Forest Normal", 2D) = "bump" {}
        _DirtAlbedo ("Dirt Albedo", 2D) = "white" {}
        [Normal] _DirtNormal ("Dirt Normal", 2D) = "bump" {}
        _RockAlbedo ("Rock Albedo", 2D) = "white" {}
        [Normal] _RockNormal ("Rock Normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        // Identical buffer layout in all passes for the SRP Batcher.
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _TextureScale;
            half _NormalStrength;
            half _VertexTintStrength;
            float _SurfaceMode;
            float _BlendNoiseScale;
            half _FlatShadingStrength;
        CBUFFER_END
        TEXTURE2D(_SandAlbedo); SAMPLER(sampler_SandAlbedo);
        // Each map owns its sampler: DepthNormals strips all albedo reads, so sharing
        // sampler_SandAlbedo there left an orphan sampler and failed Unity's DX11 import.
        TEXTURE2D(_SandNormal); SAMPLER(sampler_SandNormal);
        TEXTURE2D(_GrassAlbedo); SAMPLER(sampler_GrassAlbedo);
        TEXTURE2D(_GrassNormal); SAMPLER(sampler_GrassNormal);
        TEXTURE2D(_ForestAlbedo); SAMPLER(sampler_ForestAlbedo);
        TEXTURE2D(_ForestNormal); SAMPLER(sampler_ForestNormal);
        TEXTURE2D(_DirtAlbedo); SAMPLER(sampler_DirtAlbedo);
        TEXTURE2D(_DirtNormal); SAMPLER(sampler_DirtNormal);
        TEXTURE2D(_RockAlbedo); SAMPLER(sampler_RockAlbedo);
        TEXTURE2D(_RockNormal); SAMPLER(sampler_RockNormal);

        struct GroundAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct GroundVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 color : COLOR;
            half fog : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        GroundVaryings GroundVert(GroundAttributes input)
        {
            GroundVaryings output = (GroundVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.color = input.color;
            output.fog = ComputeFogFactor(position.positionCS.z);
            return output;
        }

        struct GroundLayer { half3 albedo; half3 normalWS; };
        GroundLayer GroundTriplanar(TEXTURE2D_PARAM(albedoMap, albedoSampler),
            TEXTURE2D_PARAM(normalMap, normalSampler), float3 positionWS, half3 normalWS)
        {
            float3 p = positionWS * _TextureScale;
            half3 weights = pow(abs(normalWS), 4.0);
            weights /= max(dot(weights, half3(1,1,1)), 0.0001h);
            half3 axisSign = half3(normalWS.x < 0 ? -1 : 1,
                normalWS.y < 0 ? -1 : 1, normalWS.z < 0 ? -1 : 1);
            float2 uvX = p.zy * float2(-axisSign.x, 1);
            float2 uvY = p.xz * float2(1, -axisSign.y);
            float2 uvZ = p.xy * float2(axisSign.z, 1);
            GroundLayer layer;
            layer.albedo = SAMPLE_TEXTURE2D(albedoMap, albedoSampler, uvX).rgb * weights.x
                + SAMPLE_TEXTURE2D(albedoMap, albedoSampler, uvY).rgb * weights.y
                + SAMPLE_TEXTURE2D(albedoMap, albedoSampler, uvZ).rgb * weights.z;
            half3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(normalMap, normalSampler, uvX), _NormalStrength);
            half3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(normalMap, normalSampler, uvY), _NormalStrength);
            half3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(normalMap, normalSampler, uvZ), _NormalStrength);
            // Perturb in each projection's world tangent frame. A flat normal map returns
            // the geometric normal on every slope; no imported tangent/UV data is needed.
            half3 detail = half3(0, nx.y, -axisSign.x * nx.x) * weights.x
                + half3(ny.x, 0, -axisSign.y * ny.y) * weights.y
                + half3(axisSign.z * nz.x, nz.y, 0) * weights.z;
            layer.normalWS = normalize(normalWS + detail);
            return layer;
        }

        float GroundHash(float2 cell)
        {
            float3 p = frac(float3(cell.xyx) * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float GroundNoise(float2 position)
        {
            float2 cell = floor(position);
            float2 t = frac(position);
            // Quintic interpolation keeps both value and slope continuous at cell edges.
            t = t * t * t * (t * (t * 6 - 15) + 10);
            return lerp(lerp(GroundHash(cell), GroundHash(cell + float2(1,0)), t.x),
                lerp(GroundHash(cell + float2(0,1)), GroundHash(cell + float2(1,1)), t.x), t.y);
        }

        GroundLayer GroundSurface(GroundVaryings input)
        {
            half3 n = normalize(input.normalWS);
            // Terrain layer choice never uses the old per-face colours. Broad 28 m
            // world-space variation flows continuously across triangles and mesh seams.
            half forest = smoothstep(0.38, 0.78, GroundNoise(input.positionWS.xz * _BlendNoiseScale)) * 0.65h;
            half dirt = smoothstep(0.58, 0.90, GroundNoise(input.positionWS.xz * _BlendNoiseScale * 0.77 + 41.7)) * 0.22h;
            half grass = (1 - forest) * (1 - dirt);
            forest *= 1 - dirt;
            half sand = 0;
            // Only steep slopes expose rock, with a soft band around normal.y = .55.
            half rock = 1 - smoothstep(0.45h, 0.65h, n.y);
            if (_SurfaceMode > 0.5 && _SurfaceMode < 1.5)
            {
                // Sand dominates the beach. Height eases into grass only on its raised
                // inland bank; the low walkable sand and the lake-facing edge stay sandy.
                half inland = smoothstep(0.12, 0.9, input.positionWS.y);
                grass = inland;
                sand = 1 - inland;
                forest = 0; dirt = 0;
                rock *= inland;
            }
            else if (_SurfaceMode > 1.5 && _SurfaceMode < 2.5)
                rock = 1;
            else if (_SurfaceMode > 2.5)
            {
                grass = 0; forest = 0; dirt = 1; rock = 0;
            }
            half level = 1 - rock;
            // Generated render-only meshes interpolate normals across split vertices.
            // Retain some geometric relief but soften any remaining coarse facets.
            half3 lightingNormal = normalize(lerp(half3(0,1,0), n, lerp(_FlatShadingStrength, 1, rock)));
            GroundLayer s = GroundTriplanar(TEXTURE2D_ARGS(_SandAlbedo, sampler_SandAlbedo),
                TEXTURE2D_ARGS(_SandNormal, sampler_SandNormal), input.positionWS, lightingNormal);
            GroundLayer g = GroundTriplanar(TEXTURE2D_ARGS(_GrassAlbedo, sampler_GrassAlbedo),
                TEXTURE2D_ARGS(_GrassNormal, sampler_GrassNormal), input.positionWS, lightingNormal);
            GroundLayer f = GroundTriplanar(TEXTURE2D_ARGS(_ForestAlbedo, sampler_ForestAlbedo),
                TEXTURE2D_ARGS(_ForestNormal, sampler_ForestNormal), input.positionWS, lightingNormal);
            GroundLayer d = GroundTriplanar(TEXTURE2D_ARGS(_DirtAlbedo, sampler_DirtAlbedo),
                TEXTURE2D_ARGS(_DirtNormal, sampler_DirtNormal), input.positionWS, lightingNormal);
            GroundLayer r = GroundTriplanar(TEXTURE2D_ARGS(_RockAlbedo, sampler_RockAlbedo),
                TEXTURE2D_ARGS(_RockNormal, sampler_RockNormal), input.positionWS, lightingNormal);
            GroundLayer result;
            half brightness = dot(input.color.rgb, half3(0.2126,0.7152,0.0722));
            result.albedo = ((s.albedo * sand + g.albedo * grass + f.albedo * forest + d.albedo * dirt) * level + r.albedo * rock)
                * lerp(1.0h, brightness, min(_VertexTintStrength, 0.05h)) * _Tint.rgb;
            result.normalWS = normalize((s.normalWS * sand + g.normalWS * grass + f.normalWS * forest + d.normalWS * dirt) * level + r.normalWS * rock);
            return result;
        }

        half4 GroundFrag(GroundVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            GroundLayer surface = GroundSurface(input);
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
            #else
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
            Light mainLight = GetMainLight(shadowCoord);
            half diffuse = saturate(dot(surface.normalWS, mainLight.direction))
                * mainLight.shadowAttenuation * mainLight.distanceAttenuation;
            half3 lit = surface.albedo * (SampleSH(surface.normalWS) + mainLight.color * diffuse);
            return half4(MixFog(lit, input.fog), 1);
        }
        half4 GroundDepth(GroundVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return 0;
        }
        half4 GroundDepthNormals(GroundVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half3 normalWS = GroundSurface(input).normalWS;
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormal = PackNormalOctQuadEncode(normalWS);
                return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
            #else
                return half4(normalWS, 0);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroundVert
            #pragma fragment GroundFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroundVert
            #pragma fragment GroundDepth
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroundVert
            #pragma fragment GroundDepthNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
