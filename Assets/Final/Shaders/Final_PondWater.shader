// 연못 물 셰이더: 평면 반사 그림(_FinalPondReflection)을 화면 좌표로 읽어 수면에 입힘
//   색 = lerp(물 색, 반사, 프레넬) + 달빛 반사광(Blinn-Phong)
//   프레넬 F = F0 + (1 − F0)(1 − N·V)^5 : 비스듬히 볼수록 반사가 강해짐
//   수면의 잔물결(메시 법선)만큼 반사를 화면에서 살짝 밀어 일렁이게 함
Shader "CG/Final_PondWater"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.015, 0.03, 0.09, 1)
        _ReflectionStrength ("Reflection Strength", Range(0, 2)) = 1.0
        _F0 ("Base Reflectivity", Range(0, 1)) = 0.12
        _Distortion ("Ripple Distortion", Range(0, 0.2)) = 0.05
        _SpecPower ("Moon Glint Power", Range(8, 512)) = 220
        _SpecStrength ("Moon Glint Strength", Range(0, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_FinalPondReflection);
            SAMPLER(sampler_FinalPondReflection);

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float _ReflectionStrength;
                float _F0;
                float _Distortion;
                float _SpecPower;
                float _SpecStrength;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);

                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                uv.x += N.x * _Distortion;     // 물결 방향으로 반사를 밀어 일렁이게 함
                uv.y += N.z * _Distortion * 0.5;
                float3 reflection = SAMPLE_TEXTURE2D(_FinalPondReflection, sampler_FinalPondReflection, uv).rgb;

                float fresnel = _F0 + (1.0 - _F0) * pow(1.0 - saturate(dot(N, V)), 5.0);
                float3 color = lerp(_DeepColor.rgb, reflection * _ReflectionStrength, saturate(fresnel * 3.0 + 0.25));

                Light light = GetMainLight();
                float3 H = normalize(light.direction + V);
                color += light.color * pow(saturate(dot(N, H)), _SpecPower) * _SpecStrength;
                return float4(color, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS); return o; }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
