Shader "EyesOnTheLight/TyphoonSky"
{
    Properties
    {
        _Exposure ("Lightning exposure", Range(0,2)) = 1
        _BaseColor ("Cloud tint", Color) = (0.018,0.025,0.037,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            ZWrite Off Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 direction:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.positionCS.z=UNITY_RAW_FAR_CLIP_VALUE*output.positionCS.w;
                output.direction=input.positionOS.xyz;
                return output;
            }
            float Hash(float3 p)
            { p=frac(p*0.1031); p+=dot(p,p.yzx+33.33); return frac((p.x+p.y)*p.z); }
            float Cloud(float3 p)
            {
                float3 c=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(lerp(Hash(c),Hash(c+float3(1,0,0)),f.x),
                    lerp(Hash(c+float3(0,1,0)),Hash(c+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(Hash(c+float3(0,0,1)),Hash(c+float3(1,0,1)),f.x),
                    lerp(Hash(c+float3(0,1,1)),Hash(c+1),f.x),f.y),f.z);
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d=normalize(input.direction);
                // 3D direction noise: no longitude seam, UVs or polar division.
                float angle=_Time.y*0.006+d.y*1.4;
                float s=sin(angle), c=cos(angle);
                float3 p=float3(d.x*c-d.z*s,d.y,d.x*s+d.z*c)*3.5;
                float mass=Cloud(p)*0.62+Cloud(p*2.1+7.3)*0.28+Cloud(p*4.1)*0.10;
                half cloud=smoothstep(0.24,0.77,mass);
                half horizon=pow(1-abs(d.y),6.0);
                half3 color=_BaseColor.rgb*(0.35+cloud*0.85)+half3(0.003,0.004,0.005)*horizon;
                // StormLightning animates _Exposure on a private material, including its pulses.
                color+=half3(0.025,0.033,0.044)*max(0,_Exposure-1)*cloud*cloud;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
