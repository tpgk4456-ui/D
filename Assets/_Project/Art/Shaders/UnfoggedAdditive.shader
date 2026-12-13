// Decorative light only: preserve the distant halo/column and both sides of the flat lightning FBX.
Shader "EyesOnTheLight/UnfoggedAdditive"
{
    Properties
    {
        [MainTexture] _BaseMap ("Gradient", 2D) = "white" {}
        [MainColor] [HDR] _BaseColor ("Glow", Color) = (1, 1, 1, 1)
        _VertexColor ("Use sRGB Vertex RGB (ignore encoded lighting alpha)", Float) = 0
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 5
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 0
        [HideInInspector] _ZWrite ("Depth Write", Float) = 0
        [HideInInspector] _ZTest ("Depth Test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "UnfoggedGlow"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _VertexColor;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = lerp(half3(1, 1, 1), SRGBToLinear(input.color.rgb), _VertexColor);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 gradient = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                // No fog variant/MixFog: the light must remain visible through the storm.
                return half4(gradient.rgb * input.color * _BaseColor.rgb, gradient.a * _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
