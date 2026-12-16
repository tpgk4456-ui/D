Shader "EyesOnTheLight/HazardGroundMarker"
{
    Properties
    {
        _Kind("Circle / lane / wall", Float) = 0
        _Size("World size", Vector) = (4.7,4.7,0,0)
        _Radius("Strike radius", Float) = 2.2
        _Progress("Warning progress", Range(0,1)) = 0
        _Flash("Strike flash", Range(0,1)) = 0
        _Direction("Flow direction", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Name "WhiteWarning"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Size;
                float _Kind, _Radius, _Progress, _Flash, _Direction;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = (input.uv - 0.5) * _Size.xy;
                float alpha;
                if (_Kind < 0.5)
                {
                    float r = length(p), aa = max(fwidth(r), 0.012);
                    float outer = 1 - smoothstep(0.035, 0.035 + aa, abs(r - _Radius));
                    float inner = (1 - smoothstep(0.022, 0.022 + aa, abs(r - _Radius * 0.65))) * 0.65;
                    float fill = (1 - smoothstep(max(0, _Radius * _Progress - 0.16), _Radius * _Progress + 0.001, r)) * 0.20;
                    float angle = atan2(p.y, p.x) - _Time.y * 0.18;
                    float ticks = step(0.91, cos(angle * 16)) * (1 - smoothstep(0.04, 0.04 + aa, abs(r - _Radius * 1.035)));
                    alpha = saturate(max(max(outer, inner), max(fill, ticks * 0.7)) + _Flash * step(r, _Radius));
                }
                else if (_Kind < 1.5)
                {
                    float edge = 1 - smoothstep(0.035, 0.07, abs(abs(p.y) - 2));
                    float chevron = 1 - smoothstep(0.035, 0.08, abs(frac((p.x * _Direction - _Time.y * 1.5 - abs(p.y) * 0.6) / 2) - 0.5));
                    alpha = max(edge, chevron * 0.22 * step(abs(p.y), 1.75));
                }
                else alpha = 1 - smoothstep(0.04, 0.08, abs(p.y));
                return half4(1.8, 1.8, 1.8, alpha);
            }
            ENDHLSL
        }
    }
}
